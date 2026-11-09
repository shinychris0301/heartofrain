# Review 201 — VK provider deployment readiness

Date: 6 November 2026

## Scope and current result

Review 194 corrected the VK ID token exchange to match VK's Web SDK: the authorization code is the form body, while the client, redirect, verifier, device, state and grant type are query parameters. It also changed the provider origin to `id.vk.ru`. The guarded staging-only deployment at `Release/RuStore/WindowsVps/Deploy201VkProvider.ps1` was applied successfully to the Windows VPS on 6 November.

The project-side request and account-link lifecycle is covered by 54 passing simulated-provider tests (`tests.test_provider_identity89` and `tests.test_vk_signin102`). This proves the local HTTP shape and state handling; it does not prove VK accepted the live app. The VPS source and service checks below establish only the staging deployment.

## Deployment guard

Run `-Check` in elevated PowerShell on the Windows VPS first. It requires the running `HOTRStaging` service, staging/nonproduction `/healthz`, ready `/readyz`, and exactly the two old source blocks expected in `vk_provider.py`. It reports the current SHA-256 and changes no files. The apply mode backs up the source, restarts the service, checks Python syntax, readiness and the callback route, and restores the backup if a check fails. It does not change VK credentials or player data.

The local PowerShell parser accepted the script. An exact-block check found both expected old blocks once in the repository baseline, and both replacement blocks once in the current local source. `git diff --check` passed for the backend source and deployment script.

## External gate

The VPS connection initially timed out, then recovered. The host's SSH key matched the owner-provided fingerprint, but the saved client key was rejected, so management used the signed-in RDP desktop. RDP drive redirection was unavailable; the deployment script was transferred as exact bytes through the RDP clipboard and verified on the VPS by SHA-256 before execution.

The live `-Check` passed against the old source and a healthy staging service. Two initial apply attempts restored the old source. The second exposed a deployment-script bug: PowerShell treats the typed `-Check` switch and a local `$check` readiness variable as the same case-insensitive name. Assigning the HTTP response threw `ArgumentTransformationMetadataException`, so the script falsely reported failed readiness. Public `/healthz` and `/readyz` remained healthy after rollback. The corrected script uses `$readyResponse`; its local reproduction, AST check, and parser check passed.

The corrected script's local and transferred VPS SHA-256 matched (`D6BE4F8A12981DD57A2582C0E41B968559D7B16E14E0A07BF27CEB5FE3981973`). Its VPS `-Check` passed against the old source SHA-256 `95A4534CB59D6C630BB83E0EE62F25DF9E3E9BE0F0F6DC38FA39EEF15BC7A135`. Apply then reported `DEPLOY PASS` with backup under `C:\ProgramData\HeartOfTheRain\Review201Backup\20261106075229`. The staging service restarted, the new source contains `VK_ORIGIN = 'https://id.vk.ru'` and the query-based exchange, and public `/healthz` and `/readyz` returned healthy staging responses. The public callback route returned HTTP 400 without required parameters, confirming reachability only. Live VK acceptance remains open.

The earlier real-device error appeared on VK's consent page **before** our callback. Updating the token exchange cannot by itself repair that earlier step. A full Web SDK-shaped diagnostic URL also produced the provider's generic error, so an authorization-URL rewrite is not justified by current evidence. `Release/RuStore/VK_AUTH_PROVIDER_ESCALATION134.txt` contains the specific provider question; it has not been sent.

## Guarded VPS commands for a future recheck

If the deployment must be repeated, run these from elevated PowerShell in an RDP session **with the E: drive redirected**. The actual deployment used a hash-verified clipboard transfer because drive redirection was unavailable.

```powershell
$source = '\\tsclient\E\Projects\Heart_of_the_Rain\Release\RuStore\WindowsVps\Deploy201VkProvider.ps1'
$target = 'C:\Apps\HeartOfTheRain\Deploy201VkProvider.ps1'
Copy-Item -LiteralPath $source -Destination $target
if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne 'D6BE4F8A12981DD57A2582C0E41B968559D7B16E14E0A07BF27CEB5FE3981973') { throw 'Deployment script hash mismatch' }
powershell -ExecutionPolicy Bypass -File $target -Check
```

On this deployed VPS, the script now reports `VK provider update already present; no files changed.` Only after `CHECK PASS` on an old-source instance and the displayed source hash are reviewed, run:

```powershell
powershell -ExecutionPolicy Bypass -File 'C:\Apps\HeartOfTheRain\Deploy201VkProvider.ps1'
```

Do not send a VK code, token, verifier, password or full authorization URL in chat or logs.
