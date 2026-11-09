# Review 202 — VK authorization-page acceptance

Date: 6 November 2026

## Result

The Review 201 VK token-exchange correction is live on the **staging** backend. Public `/healthz` and `/readyz` returned healthy staging responses. A fresh VK sign-in attempt from the connected realme (installed game v237) opened `id.vk.ru` in Yandex Browser and displayed VK's generic “Ошибка загрузки” page before consent or callback. No credentials were entered and no game account was linked. The guest progress remained intact.

The same generic error was reproduced in isolated desktop Chrome with the public client ID and a **dummy** state and PKCE challenge. In that browser run, the initial `/authorize` document and VK's authorization JavaScript, CSS, and manifest returned HTTP 200; there was no recorded network error for those requests. This means the page loaded enough to render its own error, but **does not identify** whether the cause is VK application configuration, a request rule, a provider service issue, or a later script failure. The temporary network log was not copied into the project because it contains full request URLs.

The installed v240 LDPlayer build has VK sign-in disabled under its separate online configuration, so it is not a live provider acceptance device. The realme result is the relevant device observation.

## Evidence and safe handling

- `Verification/Evidence/Review202/VkAuthorizeRealme.png`: physical-device VK error screen, no credentials or authorization code.
- `Verification/Evidence/Review202/VkAuthorizeDesktopDummy.png`: isolated Chrome error with dummy OAuth values.
- Review 201: staging deploy guard, backup, source marker and service checks.
- The [VK Web SDK auth implementation](https://github.com/VKCOM/vkid-web-sdk/blob/master/src/auth/auth.ts) is the primary reference for authorization and exchange parameter placement. The current backend token exchange matches its query/form split. The earlier full SDK-shaped browser diagnostic also failed before callback.

The existing provider escalation at `Release/RuStore/VK_AUTH_PROVIDER_ESCALATION134.txt` now includes this fresh device and desktop evidence. It is a **draft** and has not been sent. Ask VK ID support for a provider-side error or incident identifier and a check of the public app ID, Web OAuth activation and exact registered redirect. Do not transmit a live authorization URL, state, verifier, code, token, or account password.

## Acceptance still open

A completed physical-device VK consent → HTTPS callback → backend exchange → linked-account status → app restart is required to mark sign-in working. No client or provider code was changed in this review because the observed failure occurs before the callback and the precise cause is not established.

Review 203 subsequently extracted VK's hidden console error: `invalid_request: redirect_uri is missing or invalid`. The game supplies the intended URI, which VK rejects for client 54867814. See `203_VK_REDIRECT_REJECTION_REVIEW.md` for the sanitized Android request fields and browser diagnostic.
