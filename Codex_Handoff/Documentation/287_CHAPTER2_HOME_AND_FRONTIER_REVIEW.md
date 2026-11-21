# Chapter 2 Home artwork and Chapter 1 frontier

The existing `Chapter02_Chamber.png` Journey image is now the Home background once the saved Chapter 1 completion reaches 50/50. The Home asset references that same sprite GUID; no duplicate artwork or new story content was added. Before that boundary, Home retains its approved Chapter 1 image and viewport variants. Profile and event backdrops that read `HomePage.ProfileBackground` follow the selected chapter image. Explicit review overrides still work.

The Level 51 button still opens the unavailable-content notice. Its title is now the localized **Chapter Complete**, and the approved body says **A new version will be released soon**. The title was moved into the blue header band after the first installed layout overlapped the gold edge.

Verification:

- Native Unity 2022 main-project and Unity 6 release-snapshot frontier checks: **27/27 each**. They cover the 49/50 and 50/50 art boundary, asset binding, override reset, first-clear settlement, Level 51 gate and notice localization.
- Signed production-config Android candidate `0.9.145` / code `312` passed build, manifest and release-certificate checks with zero Unity errors or warnings. SHA-256: `243be53bbc94eb3760c6b8601350c8bfbff85468c04dde0b9d268f18e94ad8df`.
- Installed over the previous LDPlayer build without clearing data. `Verification/Evidence/Review287/LDPlayer312_Chapter2Home.png` shows the Chapter 2 chamber, 50/50 and Level 51 after app restart; `LDPlayer312_ChapterNotice.png` shows the title and body inside the panel. The temporary completed-chapter profile was then removed. Both original emulator profile files were restored and checked by SHA-256; `LDPlayer312_RestoredChapter1B.png` shows the original Level 8, 7/50 and 300 coins with Chapter 1 artwork.

The Android visual check used a controlled saved-profile fixture. It verifies the post-completion screen and Level 51 tap, while the native settlement test verifies the first-clear state transition. A natural Level 50 Android playthrough and physical-phone Chapter 2 display have not been exercised. The real phone was not connected for this review. The candidate has not been uploaded to RuStore.
