# RuStore release candidate 0.9.138 (305)

APK: [HeartOfTheRain_DirectLive305.apk](Builds/HeartOfTheRain_DirectLive305.apk) for `com.heartoftherain.game`.

| Field | Verified value |
| --- | --- |
| Version name / code | `0.9.138` / `305` |
| APK size | 331,950,180 bytes (8,760,196 bytes / 2.57% below signed v298) |
| APK SHA-256 | `a9c48ee39a804f2cb40a023e332674d6fdadbc91de84e2729a95bc26c6e85457` |
| Release certificate SHA-256 | `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` |
| Build receipt | `Verification/Evidence/Release305/Native.json`: 0 errors, 0 warnings, non-development, production payments enabled, sandbox off |

The candidate was built from the last signed v298 production snapshot in `.verification-cache/Live293/Game` with the Level 50 frontier fix and 13 Android decorative texture import overrides. It retains the v298 Journey repair, production payment and ad configuration, and original release signing certificate. The unfinished local gameplay revisions after v298 were not folded into this release snapshot or deployed to the backend. See [review 284](../../Codex_Handoff/Documentation/284_LEVEL50_FRONTIER_AND_RELEASE_SIZE_REVIEW.md) for source and test scope.

After a first clear of Level 50, Home displays **Level 51** and shows the notice **“A new version will be released soon”** after the reward celebration. Tapping Level 51 reopens that notice; no Level 51 attempt can start and Level 50 is not silently replayed. Existing profile storage keeps `currentLevel` capped at 50 until playable Level 51 ships, preserving compatibility with the current backend.

The signed APK installed in place on LDPlayer over code 304 and retained Level 8 progress. Home, Shop, Journey, profile banners, Rankings, start-level modal and a gameplay opening rendered; no Unity or AndroidRuntime errors appeared in filtered logs. The Level 50 notice, close control, and first-clear sequence were verified by 19 native state/UI checks in both the main project and the release snapshot, but were **not visually observed on a Level 50 Android profile**. No physical phone, live payment, or commercial ad transaction was used in this release check. A RuStore Console upload still needs confirmation that code 305 exceeds its highest accepted version code.
