# Review 203 — specific VK authorization failure

Date: 6 November 2026

## Finding

VK ID's authorization page reports **`invalid_request: redirect_uri is missing or invalid`** in its browser console. Its visible page replaces that specific message with “Error loading” / “Ошибка загрузки”. This is the concrete cause of the current pre-consent failure. It occurs before any redirect or backend token exchange, so the staging token-exchange patch cannot correct it.

The connected realme's installed v237 game sent:

- `client_id`: `54867814`
- `redirect_uri`: `https://api.novamind-it.ru/v1/identity/vk/callback`
- `response_type`: `code`; `code_challenge_method`: `s256`
- Nonempty state and PKCE challenge. Their values were not stored.

`Verification/Evidence/Review203/ActualGameAuthFields.json` was derived from the active Android browser intent; it contains only public fields and presence flags. An isolated desktop Chrome DevTools run using the same public client ID and callback with **dummy** state/PKCE values captured VK's `message` and `code` properties in `VkSdkShape.json`. A version with the extra fields used by VK's Web SDK returned the same error. `VkBaseDomain.json` shows that a base-domain redirect did not pass either. The authorization document and core VK assets returned HTTP 200. `Verification/Tools/Review203/DiagnoseVkPage.mjs` is the reproducible browser-only diagnostic; it strips URL queries and does not print cookies or response bodies.

The request includes `redirect_uri`, so “missing” does not describe the request we sent. **VK rejects the specified callback for application 54867814.** The private VK ID application configuration is not visible from the project, so the remaining distinction is whether the trusted redirect was not saved/activated for this exact application, was entered under another platform/application, or the supplied application ID is not the intended Web client. The owner previously reported that the Web app and redirect were active; a redacted console capture is needed to reconcile that report with VK's response.

## Corrective action

In the **VK ID developer console**, open application `54867814` (not the RuStore tester page). Verify the Web platform, base domain `api.novamind-it.ru`, and the trusted redirect URL **exactly** `https://api.novamind-it.ru/v1/identity/vk/callback`, including HTTPS and path; save/activate the configuration. If those values are already present in the correct application, send the now-updated `Release/RuStore/VK_AUTH_PROVIDER_ESCALATION134.txt` to VK ID support through an authorized channel, asking why their page rejects this URI. Do not substitute a guessed callback in code: the backend callback and token exchange must use the same registered URI.

The primary [VK Web SDK authorization implementation](https://github.com/VKCOM/vkid-web-sdk/blob/master/src/auth/auth.ts) sends the configured redirect URL with the client ID. This review's conclusion is based on the observed VK console error and the sanitized Android intent, not on the generic page text alone.

## Acceptance

After VK accepts the URL, the consent page must render on a real device; then complete consent → HTTPS callback → backend exchange → linked-account status → app restart. No VK credentials, authorization codes, state, PKCE verifiers, or live URLs should be committed or pasted into chat. No production code was changed in this review.
