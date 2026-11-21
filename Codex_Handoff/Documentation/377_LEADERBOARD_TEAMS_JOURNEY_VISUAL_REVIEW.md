# Review 377 — Rankings tabs, Teams chat, Journey chapter cards

## Changes

- Replaced the Rankings' dark segmented track and the interim stretched button treatment with one light connected three-section bar. The active section has its own raised turquoise face. World/Region has a smaller connected switch. Both use four small procedural nine-sliced sprites, so the design scales without new bitmap artwork.
- Removed Chat/Mail tabs from the member Teams page. Chat is the primary view; Mail remains reachable through Team Info so existing messages and rewards are not stranded. Removed the Find/Create segmented strip for nonmembers. Create and Find are separate setup actions.
- Darkened locked Journey chapter artwork with a black overlay inside its existing rounded mask. The lock remains above the veil and is larger. Reduced the unlocked card's bottom shade from 172 to 130 layout units and made it partially transparent.

## Verification

- Unity 2022.3.62f3 Rankings parity: `PASS_NATIVE_LEADERBOARD118`, 979 checks, including 360×640 and 390×844 layouts, navigation, regional controls, bounds, rank ordering, and visual bindings. [Report](../../Verification/Evidence/GoldenHeart/Review376/Leaderboard/Native/LeaderboardParity118/LeaderboardParity118.json).
- Unity 2022.3.62f3 Teams functional: `PASS_NATIVE_TEAMS_CHAT_HELP_FUNCTIONAL110`, 675 checks. It covers the chat-first route, no segmented bars in member/discovery/create states, secondary Mail, and read/write guards. [Report](../../Verification/Evidence/GoldenHeart/Review376/Teams/Native/TeamsChatHelp110_Functional.json).
- Unity 2022.3.62f3 Journey asset/layout validation completed successfully, including locked and unlocked card layering and full-screen Story layout. [Log](../../Verification/Evidence/GoldenHeart/Review374/Unity2022_Journey.log).
- Signed Android version `0.9.168` / code `335`, package `com.heartoftherain.game`, certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`, APK SHA-256 `b1ab991e3f3f3c01ce2374949377fa45e1d1dc2c40cd87c439e38cc932c90689`, 243,416,750 bytes, zero build warnings. [Build receipt](../../Verification/Evidence/GoldenHeart/Review377/Native.json) and [APK](../../Release/RuStore/Builds/GoldenHeart_0.9.168_335.apk).
- LDPlayer installed code 335 and captured [Rankings](../../Verification/Evidence/GoldenHeart/Review377/LDPlayer_Rankings.png), [Team discovery](../../Verification/Evidence/GoldenHeart/Review377/LDPlayer_TeamsDiscovery.png), [Team Create](../../Verification/Evidence/GoldenHeart/Review377/LDPlayer_TeamCreate.png), and [locked Journey Chapter 2](../../Verification/Evidence/GoldenHeart/Review377/LDPlayer_Journey_Locked.png). Create and Find returned between the two Teams screens. AndroidRuntime and Unity error-filtered logcat returned no entries during these navigation checks.

## Limits

The emulator account is not a team member, so the member chat's final appearance was checked through Unity layout/function checks, not an Android member screenshot. The broader legacy Teams visual suite still flags small font bearings and produces gray offscreen captures in this editor environment; its functional checks are reported separately. No chat message, mail reward, purchase, or ad transaction was submitted. The realme was running other apps during the final build and has not yet received code 335. RuStore upload was not requested.

Automatic approval review rejected deleting two superseded local APKs (reason: `blocked by policy`), so those files remain on E:.
