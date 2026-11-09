# 209 — VK ID Android client correction

## Cause

The running Unity client has been opening a VK ID **web** authorization URL. Its backend configuration required the game's HTTPS `/v1/identity/vk/callback` URL. The owner confirmed VK ID application `54867814` is registered as a **native Android** application with its release SHA-1. VK rejected that web redirect before the consent page.

VK ID Android SDK 2.7.3 does still use a redirect internally: `vk54867814://vk.ru/blank.html`. It is SDK-managed and is **not** the game's HTTPS web callback. Its authorization-code callback supports a backend-owned PKCE challenge. For its `/oauth2/auth` code exchange, the backend sends this matching native URI, plus the saved verifier, state, and SDK-provided device ID. Removing every `redirect_uri` parameter from the exchange would contradict the SDK implementation.

## Changes

- Added an explicit `android` authorization mode. It rejects an HTTPS web callback, returns a state and PKCE challenge to the authenticated player, and sends no web `authorizeUrl`.
- Added an authenticated native-code handoff. It accepts a code only for the originating player's unexpired flow. Existing VK user-info verification, one-time state transition, account ownership, and explicit existing-account confirmation remain in force. The web callback returns 404 in Android mode.
- Added a Unity bridge to VK ID Android SDK 2.7.3. The SDK owns its custom-scheme redirect and returns only an authorization code and device ID. Unity posts them to the backend; it does not save or log them. Link and sign-in use their existing durable flow journals.
- Added generated-Gradle wiring for VK's Maven repository, SDK dependency and Android manifest placeholders. The build reads the protected key only from `HOTR_VK_ID_ANDROID_CLIENT_SECRET`; source control contains no key. `HOTR_VK_ID_ANDROID_ENABLED=1` requires a nonempty key. Without that flag, the native bridge refuses to start.
- Retained `web` as the default mode for existing test fixtures and deployed builds until a coordinated native release. Existing web flows keep their configuration fingerprint.

## Checks

- Backend web/sign-in/native focused suite: 57 tests passed. Native tests cover owner mismatch, incorrect state, duplicate submission, cancellation, no web callback, and sign-in preparation without granting a session.
- Unity 2022.3.62f3 batch import/compile completed successfully.
- The Java bridge compiled against the official SDK AAR. An isolated Android Gradle 9.3.1 probe then compiled the bridge with SDK 2.7.3 and AndroidX Activity 1.9.2, assembled an 11.7 MB debug probe APK, and merged the app manifest with the bridge activity, VK SDK auth and redirect activities, and the native `vk54867814` scheme. This is an integration probe, **not** the Unity game APK.

## Activation and remaining acceptance

1. In VK ID Console, confirm application `54867814` lists Android package `com.heartoftherain.game` and the **release** signing SHA-1. Retrieve the VK ID protected key (`client_secret`); do not place it in the repository, chat, or logs. The SDK embeds it in app metadata, so it must be treated as extractable from a distributed APK.
2. In the same PowerShell session that starts the Unity Android build, run `$secret = Read-Host 'VK ID protected key' -AsSecureString`; then `$env:HOTR_VK_ID_ANDROID_CLIENT_SECRET = [System.Net.NetworkCredential]::new('', $secret).Password`; then `$env:HOTR_VK_ID_ANDROID_ENABLED = '1'`. Do not print either variable. Close the shell after building.
3. Update the staging backend manifest's `vk` block to `{"enabled":true,"clientId":"54867814","redirectUri":"","mode":"android"}` and deploy the matching backend source. First test sign-in and account linking against staging using a signed internal Android APK. Coordinate the backend switch with the APK: an old web client cannot complete native mode.
4. Only after that, build a signed update, verify the merged manifest has the SDK activity and `vk54867814` callback, and test real consent, cancellation, restart/retry, link to current guest, existing-account confirmation, wrong-device attempt, and account persistence on a physical phone. Publish only after those checks.

No backend deployment, signed APK, live VK consent, or production account link is claimed by this review. The current live build remains on the old web path until activation.
