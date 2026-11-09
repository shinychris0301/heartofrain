# Journey story reader and bottom dock (review 191)

**Superseded by review 192.** The v223 experiment below hid the global dock in the reader. The owner clarified that the blue band above the tab bar should be removed while keeping navigation visible. Review 192 restores the dock and corrects the scroll viewport and render order.

The Story reader retained the global bottom navigation dock. Its cream panel continued behind the dock, leaving the tops of the green Back/Next buttons visible above the decoration and obscuring the rest of the controls. This was the apparent green area between the floral edges; the shared `TA_Background` itself has a blue center.

`JourneyLayout.Chrome` now adds the global dock only in the Journey archive. The reader keeps its existing top Close button and uses the available height for its scroll viewport. The archive still shows the normal dock, and the existing story, chapter progress and button actions are unchanged. The shared painted backdrop and its sprite GUID remain as in review 190.

Verification:

- Unity 2022 `JourneyReview.Validate` passed shared background, reader control, no-dock and scroll-reach checks at 360×640, 900×1600 and 960×540. Log: `.verification-cache/FontOptionF/JourneyDock191_Reader.log`.
- Signed direct-sandbox Android v223 built with zero errors and three existing vendor warnings. Build report: `C:\HOTR_Direct140\DirectSandbox04\Verification\Review223\Native.json`.
- v223 was installed on the separate `HOTR_Fresh151` LDPlayer instance. At 900×1600, the reader's complete panel and Back/Next buttons are visible. At 360×640, the buttons remain visible after scrolling and no dock covers them. Closing the reader returns to the archive with its dock. Filtered `AndroidRuntime`/`Unity` error logcat was empty. See `Verification/Evidence/JourneyDock191/Comparison.html`.

The original LDPlayer instance with an active level was left untouched. A physical-phone capture remains open. An intermediate v222 layout merely shortened the viewport and still clipped the cream panel; it was superseded by v223.
