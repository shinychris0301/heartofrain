# Review 144 — Android device icon R6

## Finding

The installed v152 launcher resource used the complete opaque square icon as a bitmap inside an inset adaptive foreground, with a flat sapphire color behind it. Android applies its launcher mask to adaptive foreground and background separately, so that extra inset reduced the visible gem. The supplied R6 ZIP instead contains a 512×512 opaque square, a 432×432 transparent foreground, a 432×432 opaque background, and three 48 px preview images. Its README is treated as integration guidance; the user's requested two-layer icon is the design decision.

## Integration

- Replaced the pixels of `App_Icon_R1.png` with the R6 square image while preserving its Unity GUID (`d809573cb92a25b4cb63a1cef14a9572`) and startup/legacy references. The historical file name remains for binding stability.
- Added the supplied 432 px foreground and background as separate Unity textures with new `.meta` files. The foreground keeps alpha, and both retain full source resolution.
- Bound every Android Adaptive Player Settings slot to foreground then background. The Round and Legacy fallback slots use the R6 square icon. The native postprocessor copies the three approved PNGs separately and writes a direct two-layer adaptive XML; it no longer nests the square icon in an adaptive foreground or adds a second launcher inset. The black startup screen still uses the square icon, and the Unity loading screen and first-run routing are unchanged.
- The 48 px previews were reviewed but not imported as runtime assets. The 1254 px source is retained at `Release/RuStore/Art/Store_Icon_Source_R6.png` for later store-listing work; this review did not change the published RuStore listing.

Android's adaptive icon contract uses independent 108 dp foreground and background layers; masks can clip their outer area. See [Android adaptive icon guidance](https://developer.android.com/develop/ui/compose/system/icon_design_adaptive) and [Unity's Android icon API](https://docs.unity3d.com/cn/6000.0/ScriptReference/Android.AndroidPlatformIconKind.Adaptive.html).

## Verification

- Package audit: R6 square 512×512 opaque; foreground 432×432 with alpha 0–255; background 432×432 opaque. The foreground's nontransparent bounds are x=57–379 and y=55–375; water may enter the maskable area, while the central gem remains legible in the supplied previews.
- Unity 6000.3.27f1 isolated Editor `Startup99Verification.Run`: **33 passed**, including Player Settings layer order, foreground import, byte-for-byte source copies, native adaptive XML, startup theme, and preserved activity/permissions. `LaunchSetup.ConfigureIcons` also ran in that isolated Editor with a successful exit and retained all six foreground/background slot bindings. Receipt: `Verification/Evidence/Review144/StartupTest/Startup99.json`.
- Signed, non-development Android v153 build: **0 errors, 2 deprecation warnings** because Unity 6 still reports configured Round and Legacy fallback slots as deprecated. APK SHA-256: `3343F83C2D047348573B6D53CF3C25A9CB0D0E2DB8B88A4959F2BF1EBDD5BEB0`; release certificate SHA-256 remains `7257537A5B329CC5B018D93299D748404432C1B49F1B2388444AB843A4BA170D`.
- APK inspection: manifest icon `res/pe.xml` is adaptive, with background resource `hotr_icon_background_r6` and foreground resource `hotr_icon_foreground_r6`. Extracted native resources are in `Verification/Evidence/Review144/ApkResources/`; the foreground retains transparency.
- Installed v153 over v152 on the connected realme RMX3938 without clearing app data. The app drawer capture `Verification/Evidence/Review144/Realme153DrawerIcon.png` shows the new icon at native launcher size with no obvious hard clipping of the gem or primary water arc. Tapping that icon launched `com.heartoftherain.game`; Home then loaded (`Realme153App.png`). The second similarly named icon belongs to the separately installed `com.heartoftherain.review98` test app, confirmed by tapping it; that older package was not modified. The tested launcher uses a rounded-square mask.

## Limits

The ZIP's circular 48 px preview was inspected, but a second physical launcher with a circular mask was not available in this review. v153 is a signed sandbox/test candidate, not the submitted first-moderation APK or a production release. The two Unity warnings are deprecation notices for fallback icon slots; they do not affect the API 26+ adaptive icon used by this package.
