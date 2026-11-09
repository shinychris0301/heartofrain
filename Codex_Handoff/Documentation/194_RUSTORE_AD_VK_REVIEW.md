# Review 194 — RuStore post-sale status, rewarded ads, VK sign-in

Date: 5 November 2026

## RuStore refund claim

The installed `ru.rustore.pay` 11.1.0 client exposes `CancelTwoStepPurchase` for an unconfirmed two-step hold. It does not expose `DeletePurchase` or a method that refunds a completed one-step purchase. `DeletePurchase` belongs to the old BillingClient API and is not a safe substitute. No purchase was cancelled or refunded during this review. The existing direct purchase coordinator continues to query `GetPurchase`, quarantine `REFUNDED`/`REVERSED` observations, and avoid silently subtracting already-spent currency. A real sandbox refund test remains dependent on RuStore Console/support; the Console test-payment history currently returns a load error on desktop and phone (review 167).

Sources: [Pay 11.1.0](https://www.rustore.ru/help/en/sdk/pay/unity/11-1-0), [legacy BillingClient 2.2.1](https://www.rustore.ru/help/en/sdk/payments/unity/history/2-2-1).

## VK sign-in

The client already had a VK PKCE session, browser authorization, status polling, account linking, and explicit completion path. The status button incorrectly reopened the browser for a pending session. It now only checks status; a separate `Open VK authorization` button resumes the browser when the pending URL passes the existing safe-URL check. The disabled Google row is preserved. Backend token exchange now follows the VK Web SDK's URL-query context and form-body code layout, and uses the current `id.vk.ru` origin without redirects. No authorization code, token, or verifier is logged.

Backend simulated-provider tests: 54 passed. Unity 2022 Editor: `PASS_NATIVE_VK_SIGNIN102`, 808 checks/45 layouts. The provider's real consent page previously returned a generic error before reaching our callback, so live sign-in and account linking are **not** accepted. The backend change is local and has **not** been deployed to the VPS. Continue the provider escalation in `Release/RuStore/VK_AUTH_PROVIDER_ESCALATION134.txt` and test the whole callback/link flow after VK resolves the consent-page error.

Source: [VK ID Web SDK authentication exchange](https://github.com/VKCOM/vkid-web-sdk/blob/master/src/auth/auth.ts).

## Yandex rewarded ads

The existing rewarded flow had previously delivered a 400-coin reward once on a physical device (review 143), with duplicate grants blocked by the local reward ledger. The current isolated Android emulator cannot initialize its direct wallet: Unity identity requests report `Cannot connect to destination host` even though an Android shell `curl` to `/readyz` returns HTTP 200. Ads must remain unavailable until the wallet is ready; this is an emulator/network or Unity transport gap, not proof of a Yandex SDK failure.

Shop's unavailable direct-wallet card was a dead end. It now shows the existing safe status retry action, without opening an ad or granting coins while the wallet is unready. Unity Editor rewarded-policy verification passed 22 checks, including duplicate credit, ten-minute cooldown, three-per-local-day cap, and inert server-mode retry. The final signed sandbox Android v230 build passed with zero errors and three existing vendor warnings. On the isolated emulator, Shop showed the Russian retry card; the v229 predecessor's Retry tap left the 0-coin wallet unchanged. A real rewarded impression and grant were **not** completed with this candidate. See `Verification/Evidence/Review194/ShopV230.png`.

## Remaining acceptance

Update: review 195 completed one current genuine rewarded-video run on the realme with visible credit and restart persistence. The remaining live ad cases are early close, subsequent same-day claims and day reset.

1. Run VK consent, callback, and account-link tests on a real device after the provider-side authorization error is fixed; deploy and verify the backend token-exchange change before that run.
2. Run a current rewarded impression on a device with a ready wallet, including 400-coin once-only delivery, cooldown, daily cap, ad cancellation, and restart recovery.
3. Have RuStore expose or perform a sandbox refund through Console/support; then verify the existing post-sale `GetPurchase` audit with the real provider status.
