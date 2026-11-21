# Murom gameplay backdrop (review 398)

The shared gameplay background now follows the supplied Chapter 1 setting: log houses with carved timber surrounds, a wooden gate and palisade, a village well, birch/rowan foliage and a small distant round-domed church. The previous stone arcade, steeple and estate lanterns have been replaced. Clear blue daylight, pale ground and the open central board area remain the approved visual direction. This is story-led Murom fantasy based on the supplied art, rather than a dated historical reconstruction.

## Asset and integration

The new asset is `Unity/Assets/HeartOfTheRain/M47/Art/Gameplay_Backdrop_Murom398.png`, 948 × 1659, 2,835,394 bytes, SHA-256 `545A98C495736D3A5F661F238DCF9111B825B589107B60734623AF86652B4B46`. It was created with the built-in image generation tool using the previous gameplay backdrop as the composition target and `App/Home/Art/Chapter01_GoldenHeart.png` as the architecture/style reference. The exact final prompt is saved in `Verification/Evidence/GoldenHeart/Review398/ArtworkPrompt.txt`.

Its new GUID is `905f414e3f7e484faacb103db002b72a`. Both `M47/GameplayUIAssets.asset` and the active full-app `M48/M48GameplayUIAssets.asset` bind it at `Gameplay_Backdrop`. Existing art GUIDs are preserved. The importer retains the prior 2048 maximum texture size, sRGB, no mipmaps, non-readable texture, bilinear filtering, clamp wrapping and Android compression settings. The source retains Unity 2022-compatible metadata; the existing Android build pipeline serializes additional Unity 6 sprite metadata without changing those effective settings. The PNG and both UI asset hashes match the build workspace; `AssetProvenance.json` records this check.

This replaces the existing shared gameplay environment for the currently authored Chapter 1 levels. A distinct Chapter 2 gameplay environment and Levels 51–100 remain separate work. Cell geometry, the recent 95% regular tile scale, powers, obstacles, effects, header/footer styling, model rules and settlements were not edited.

## Signed Android preview

The signed full-app visual preview is `E:\HOTR_BuildTemp\Review398\GoldenHeart_0.9.170_337_MuromBackdropPreview.apk`, 243,511,568 bytes, SHA-256 `02E9F7B9F6FCE0773062450327208C35AAFB2A93435AA9B832341A8FBEFA59C6`. `SignedPreview/Native.json` reports `PASS_DIRECT_LIVE293`, version `0.9.170` / code `337`, custom release signing, zero build errors and zero build warnings. The wrapper verified the existing release certificate. This is the established visual-preview version, without a RuStore version bump or submission.

Build workspaces, Gradle, temporary files, logs and APK are on E:. The approved wrapper reads the protected signing input from the Windows profile; generated signing plaintext was scrubbed after the build.

## Native verification

The signed APK installed successfully over the existing dedicated `GoldenHeartFresh371` LDPlayer profile at 720 × 1600. Home retained its original Chapter 1 artwork and 1,250-coin balance. Starting Level 1 showed the same 30 moves and 45 crates, with the timber houses, gate and well visible between the HUD and board. The board, tile inset, boosters and header/footer retain their approved presentation.

A top-row Heart/Sun swap created a vertical Sun match, reduced moves from 30 to 29, and completed fall/refill. Opening Settings dimmed the new backdrop normally. Filtered Unity, shader and Android fatal output returned zero error matches. The separate emulator is paused in Level 1 Settings; no booster, reward claim or payment was used. The primary emulator was not controlled.

After the owner made the realme available, the same signed APK installed successfully in place. Home retained Level 18, chapter progress 17/50, the displayed 85.9K coin balance and 5/5 lives. The original Home artwork also remained intact. Opening Level 18 without pre-level boosters showed the new timber-village background around its irregular 9-column/11-row board, with 30 moves, 35 spirits and 45 violets.

A Sun/Water swap near the bottom of the board settled through match/cascade/refill, reducing moves to 29 and the violet goal to 41. A Rain Seeker appeared from the match; footer stocks remained 3/3/3/2. Settings rendered and dimmed the new background correctly. Game-process-filtered Unity/shader/Android fatal output returned zero error matches. The phone is paused in Level 18 Settings with 29 moves, 35 spirits and 41 violets remaining. No inventory booster was spent, reward claimed or payment submitted. `PhoneNativeChecks.json` and the `Phone_*.png` captures record this physical follow-up.

Android rendering and input evidence is in `Verification/Evidence/GoldenHeart/Review398/Comparison.html`, `Gameplay.png`, `Gameplay_AfterSwap.png`, `Settings.png` and `NativeChecks.json`. This is a scoped environment check; it does not establish full-campaign balance or provider advertisement/payment behavior. Owner aesthetic review remains open.
