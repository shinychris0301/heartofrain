# Review 155 — Storybook D app icon

3 November 2026.

## Package and integration

`Heart_of_the_Rain_Storybook_D_App_Icon_R3.zip` passed ZIP CRC validation. It contains an opaque 512×512 square icon, a transparent 432×432 adaptive foreground, an opaque 432×432 adaptive background, legacy density variants, a 1254×1254 master, and previews. The foreground's nontransparent bounds are x=45–386 and y=45–386. The Unity-ready foreground/background PNGs match the ZIP's Android drawable PNGs byte-for-byte.

The project already generates its own native Android launcher XML and binds the Unity adaptive slots. I replaced the bytes of these established assets while retaining their `.meta` GUIDs and Player Settings references:

- `App/Launch/Art/App_Icon_R1.png`: Storybook D 512 px square. Its historical filename is retained for startup and legacy binding stability.
- `App/Launch/Art/App_Icon_Adaptive_Foreground_R6.png`: Storybook D transparent foreground. The historical filename and GUID are retained.
- `App/Launch/Art/App_Icon_Adaptive_Background_R6.png`: Storybook D opaque sapphire background. The historical filename and GUID are retained.

The new master and store square are staged at `Release/RuStore/Art/Storybook_D_Master_R3.png` and `Storybook_D_Store_512_R3.png`. The supplied `Android/res` density files and XML are reference alternatives; importing them alongside this project's generated resources would create duplicate launcher definitions. The RuStore listing has not been updated by this source change.

`Startup99Verification` now checks the approved PNG hashes, dimensions, stable GUIDs, Unity adaptive layer order, generated Android XML, source-to-resource copies, and preserved launch activity. The launch camera, logo screen, first-run routing, and game data are unchanged.

## Verification

- Isolated Unity 6000.3.27f1 native Editor startup fixture: **PASS, 36 checks**. [Receipt](../../Verification/Evidence/Review155/StartupTest/Startup99.json).
- Signed non-development Android direct-sandbox v167: **zero build errors and zero build warnings**. APK SHA-256 `7cabd99ee9fc9cbbdce9ca14ec06cb9f068143c76bf2150a674de4a11060bb20`. Its generated native resources contain the exact Storybook D square, foreground and background bytes, and the two-layer adaptive XML. The APK remains at `C:\HOTR_Direct140\DirectSandbox04\Game\Builds\Review167\HeartOfTheRain_DirectSandbox167.apk`.
- Installed v167 over v166 on the connected realme RMX3938. The [app-drawer capture](../../Verification/Evidence/Review155/Realme167DrawerIcon2.png) shows Ivan, Mila, and the central wardstone legible inside the rounded-square mask, without obvious hard clipping of the faces or stone. Tapping that icon launched `com.heartoftherain.game`, and the [Home capture](../../Verification/Evidence/Review155/Realme167Home.png) retained Level 13, 3,150 coins and 5/5 lives. No fatal or null-reference exception appeared in the sampled launch log.
- The similarly named older icon beside it belongs to an already installed separate QA package, not another icon resource of `com.heartoftherain.game`.

## Remaining acceptance

A physical circular-mask launcher was not available for this review; the package's circular preview is not a substitute for an installed-device capture. The new 512 px store image is staged locally and still needs a separate RuStore listing update if it is approved for publication. v167 is a signed sandbox candidate, not a production submission.
