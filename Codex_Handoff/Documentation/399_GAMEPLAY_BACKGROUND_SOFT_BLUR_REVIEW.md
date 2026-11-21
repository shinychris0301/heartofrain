# Subtle gameplay background blur (review 399)

The gameplay backdrop has a dedicated soft-blur material. Its normalized 3 × 3 Gaussian sampling uses a 2.25-source-pixel spacing, gently softening the timber-village scenery. The original `Gameplay_Backdrop_Murom398.png`, its importer and GUID are unchanged.

`M47/Runtime/GameplayUIAssets.cs` exposes `backdropShader`. Both `M47/GameplayUIAssets.asset` and the active `M48/M48GameplayUIAssets.asset` reference `M47/Art/GameplayBackdropSoftBlur399.shader`, GUID `3df641632be842ada830f0537dc5a98c`. `GameplayScreen` creates one material for the background SpriteRenderer and disposes it on destruction. Older UI assets without this binding retain the normal sprite material.

The filter runs in the backdrop's existing draw with nine texture samples. It adds no screen-capture pass, render texture or CPU image readback. Board art, gems, obstacles, particle/effect materials, text and controls keep their original render paths. No level rule, settlement, input target, layout, palette or inventory behavior was edited. This is a rendering effect; no replacement raster image was generated.

The established signed-preview pipeline uses E: workspaces, Gradle, temporary files, logs and APKs. Android preview evidence is in `Verification/Evidence/GoldenHeart/Review399/Comparison.html`; source/build hashes are recorded in `AssetProvenance.json`.

## Signed preview and native checks

`E:\HOTR_BuildTemp\Review399\GoldenHeart_0.9.170_337_MuromSoftBlurPreview.apk` is 243,513,902 bytes, SHA-256 `E36A942E9ADB83072B7887B0A37F5324A9170D768742FDC692EAFEB0EA974A1D`. The native build report records `PASS_DIRECT_LIVE293`, version `0.9.170` / code `337`, custom release signing and zero build errors/warnings. The existing wrapper verified the release certificate, read its approved protected signing input and scrubbed generated signing plaintext after the build. This is a visual preview, without a new RuStore version or submission.

The separate `GoldenHeartFresh371` LDPlayer instance at 720 × 1600 passes Level 1 opening, a legal Heart/Sun swap and settled fall/refill with moves 30→29, and Settings. Filtered Unity/shader/Android fatal output returned zero error matches. The primary emulator was not controlled.

`BlurMeasurements.json` compares the same opening in native screenshots. Mean absolute luminance Laplacian energy in a fixed timber-window background region changed from 44.2367 to 13.7453. The sampled move-counter text, top-row tile region and booster hammer icon have zero mean absolute RGB difference from the prior build, confirming that the blur is scoped to scenery. This image analysis reads the screenshots without modifying them; it is not a CPU/GPU performance benchmark.

The same APK installed successfully in place on the realme after it returned to the game's Home screen. The updated Home retained Level 18, chapter progress 17/50, the displayed 85.9K coin balance and 4/5 lives. After an interrupted USB connection was restored, the physical Level 18 capture confirmed the background softening around its irregular board; gems, obstacles, HUD, text and footer controls remain sharp. Settings also renders sharply over the dimmed blurred scene. Game-process-filtered Unity/shader/Android fatal output returned zero error matches.

`Phone_Home.png`, `Phone_Gameplay.png` and `Phone_Settings.png` record the physical follow-up. The phone is left paused in Level 18 Settings with 30 moves, 35 spirits and 45 violets remaining. No move or inventory item was used in this physical follow-up; no payment or reward claim was made. `NativeChecks.json` records both the emulator and physical checks. Owner aesthetic review remains open; physical blur rendering is verified.

## Village playground artwork (review 474)

The shared gameplay sprite now uses the supplied `playground.png` at 941 × 1672. The imported PNG matches the source byte for byte. Both gameplay UI assets continue to reference the same importer GUID and soft-blur material.

Unity 2022.3.62f3 passed 18 native Play Mode checks with zero errors. A separate Level 4 render at 390 × 844 used the gameplay camera and portrait projection, showing the village above the board and the path below. This was an Editor verification. [Portrait capture](../../Verification/Evidence/GoldenHeart/Review474/Gameplay_Backdrop_Portrait.png) · [Smoke test](../../Verification/Evidence/GoldenHeart/Review474/Play_Smoke.json) · [Level 4 checks](../../Verification/Evidence/GoldenHeart/Review474/Gameplay_Backdrop_Portrait_Checks.json)
