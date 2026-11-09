# Journey header parity (review 193)

The Journey archive and story reader still drew the legacy opaque `HeaderBar` above the shared village backdrop. Its divider lines and diamond, 92-unit header height, and legacy title placement made Journey visibly different from Shop and Teams. The painted background was already bound to the same `TA_Background` sprite; the extra bar covered it.

Journey now renders that shared background through the header, places the title at the Shop/Teams title bounds (y 22, height 43, size 29), and uses the approved Rubik 800 TextMeshPro heading asset. The story close button stays in the upper right. The viewport starts at y 62, so the first chapter or story panel clears the title while preserving the foreground navigation and scroll behavior from review 192. No sprite GUIDs, chapter art, masks, text, progression, or navigation actions changed.

Verification:

- Unity 2022.3.62f3 `JourneyReview.Validate` passed at 360×640, 900×1600, and 960×540 in archive and reader states. `RunFontStage` passed 3,725 checks across 40 language, size, and story cases. Logs: `.verification-cache/FontOptionF/JourneyHeader193_Validate.log` and `JourneyHeader193_Font.log`.
- Signed direct-sandbox Android v228 built with zero errors and three existing Yandex dummy-client warnings. Build report: `C:\HOTR_Direct140\DirectSandbox04\Verification\Review228\Native.json`; APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox228.apk`.
- v228 was installed on the isolated `emulator-5556` LDPlayer instance. Archive and reader were captured at 360×640 and 900×1600. At both sizes the title sits over the village backdrop like the Shop/Teams headers, the first card clears the header, and the close button returns to the archive. Filtered `AndroidRuntime`/`Unity` error logcat was empty. See `Verification/Evidence/JourneyHeader193/Comparison.html`.

This is LDPlayer visual verification; a physical-phone capture was not made for this change. The main emulator's active game was left untouched.
