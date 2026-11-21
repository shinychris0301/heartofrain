# Review 284: Level 50 frontier and release size

## Behavior

`PlayerProfileHost` projects a completed Level 50 save as Level 51 on Home, without writing an unsupported Level 51 to the profile or server. `HomeLevelFlow` intercepts Level 51 before indexing the 50 authored boards. The notice says **“A new version will be released soon”**; it appears after the Level 50 reward reveal and reopens when the Level 51 Start Level button is tapped. `LevelCompleteSession` preserves Level 51 as the display milestone while the model refuses to reserve an unreleased attempt. English, Spanish, French, German and Russian text is in `LocaleCatalog`.

## Size and performance investigation

The signed v298 APK inventory showed large RGBA32 decorative textures, including three 2,172 × 724 profile banners and two 1,024 × 1,536 celebration illustrations. Review 284 applies Android ETC2 imports to a fixed, GUID-checked list of 13 large decorative sprites. It keeps the PNG source, existing GUIDs, Home backgrounds, clarity-guarded UI artwork, tiles and animation sheets untouched. The same policy is in the main Unity source and the isolated release snapshot. The signed v305 APK is **331,950,180 bytes**, down **8,760,196 bytes (2.57%)** from v298. Packaged uncompressed data fell by 13,625,056 bytes. ETC2 also lowers imported GPU texture storage for the selected art; a sustained FPS or cold-start improvement has **not** been established by this test.

The [v298 inventory](../../Verification/Evidence/Review284/Apk298Inventory.json), [v305 inventory](../../Verification/Evidence/Review284/Apk305Inventory.json), and [texture-policy report](../../Verification/Evidence/Review284/CompressionMain.json) support those measurements. Further APK reductions would need a separate visual assessment of the clarity-guarded images and animation data, which are the remaining major contributors.

## Tests and limits

- Main Unity 2022.3.62f3 native campaign baseline: **535 passed, 0 failed**, including 50 authored openings and recorded clears (`Verification/Evidence/Review284/NativeMain/Native_Checks.json`).
- Level 50/profile test: **19 passed** in both the main Unity project and the Unity 6 release snapshot. It checks wording in English/Russian, native popup text and close control, first-clear settlement, idempotent replay, Home Level 51 label and rejection of a Level 51 attempt (`Verification/Evidence/Review284/FrontierUIFinalMain.json`, `FrontierUIFinalRelease.json`).
- Signed Android build: `Verification/Evidence/Release305/Native.json` reports 0 errors and 0 warnings. APK hash, package, version, production/sandbox flags and release certificate were verified by the build wrapper.
- LDPlayer installed the exact signed APK in place over code 304. Captures in `Verification/Evidence/Review284/Runtime305` show Home, Shop, Journey, profile banners, Rankings, start modal and Level 8 gameplay at 900 × 1600. A board swipe produced “No match,” confirming input reached the model. Filtered `AndroidRuntime` and Unity error logs were empty. A cold activity launch measured 1,456 ms with `am start -W`; this is **activity launch time, not time until Home is usable**.

The Level 50 popup itself was not rendered on an Android profile that had completed Level 50, so its final visual layout and celebration timing remain a device acceptance check. No physical phone was connected during this pass. No live purchase or ad was triggered. The release snapshot deliberately excludes local post-v298 level redesigns and does not update the hosted level catalog; those require their own rollout and saved-attempt compatibility review.
