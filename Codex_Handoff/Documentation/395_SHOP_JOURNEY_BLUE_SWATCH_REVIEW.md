# Shop and Journey blue gradient (review 395)

The owner supplied a blue gradient for all Shop buttons and product-panel headers, and for Journey chapter headers and level-range panels. These surfaces now use the same color endpoints: top `#0EABF0`, bottom `#0461BA`. The inline swatch has no local source file or supplied numeric values, so these are visual approximations. Gold trim, bevels, text, dimensions and the illustrated backgrounds are retained.

## Implementation

- `Unity/Assets/HeartOfTheRain/App/Shop/Runtime/ShopButtonSkin.cs` uses the shared blue gradient for primary and secondary actions. Disabled buttons keep a muted blue state. This covers offer and coin buttons, checkout/retry/defer actions, the video reward action and its consent controls through the existing common Shop skin.
- `App/Shop/Runtime/ShopPage.cs` applies the same blue enamel to Special/Mega header strips, carousel arrow art when present, and the Shop detail close disc. Its separate white X remains readable.
- `App/Journey/Runtime/JourneyPage.cs` applies blue enamel to every chapter plaque and level-range plate, for both open and locked cards. Chapter locks and artwork overlays keep their existing behavior.
- `App/Home/Runtime/BlueSwatch395.cs`, `BlueSwatchGradient395.cs` and `App/Home/Resources/HOTR_BlueSwatch395.shader`, with their `.meta` files, provide the shared endpoints and material. The mesh effect supplies gradient coordinates from the displayed image height. The first preview used texture UVs, which produced a seam across nine-sliced ribbons; the final build uses continuous UI coordinates. The shader selectively recolors blue/teal paint, plus red paint on the scoped close button, retaining gold and dark contour pixels. Existing image GUIDs are preserved.

## Native verification

The final signed full-app preview is `E:\HOTR_BuildTemp\Review395Final\GoldenHeart_0.9.170_337_ShopJourneyBlueFinal.apk`, SHA-256 `3FBDF5F1E527A9265E5F8EB1F7B4326900FD8355E859215A13E6BA6FD6624A25`, 243,506,664 bytes. `Verification/Evidence/GoldenHeart/Review395Final/SignedPreview/Native.json` reports `PASS_DIRECT_LIVE293`, version `0.9.170`/code `337`, custom signing, zero errors and zero warnings. This is a visual preview using the existing test version; it was not submitted to RuStore. All project/build/cache/log/APK paths remain on E:, and generated signing plaintext was scrubbed after the build.

The existing separate LDPlayer instance `GoldenHeartFresh371` was started at 720 × 1600 (`emulator-5560`, also `127.0.0.1:5561`) because the phone and primary emulator were showing other apps. Before and after captures use its same Level 1 / 1,250-coin profile. The final APK installed in place.

- Shop: inspected the blue video action, Special and Mega headers, offer buttons and all six visible coin rows. Opened an offer detail and closed it through the recolored close control; its Retry action is also blue. No payment or ad was submitted. RuStore is signed out in this separate instance, so a live quoted Buy state was not exercised through the provider.
- Journey: inspected the first chapter plaque and Levels 1–50 plate, scrolled to the locked Chapter 2 card, and inspected its plaque and Levels 51–100 plate. The gradient is continuous across both sizes; existing labels remain legible. Scrolling and page navigation work.
- Filtered Unity/shader/Android fatal logs returned zero errors. The phone and primary emulator were not modified during this pass. Physical-device rendering remains open.

Evidence: `Verification/Evidence/GoldenHeart/Review395Final/Comparison.html`, `Shop.png`, `Shop_Coins.png`, `Shop_Detail.png`, `Journey.png`, and `Journey_Locked.png`. The same-profile before captures are `Review395/Shop_Before.png` and `Journey_Before.png`. The superseded first preview remains under `Review395`; the corrected final preview is under `Review395Final`.
