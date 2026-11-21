# Raised gameplay booster panels (review 393)

The owner subsequently requested a separate deep blue for the quantity badges. That badge-only change is documented in `394_DEEP_BLUE_BOOSTER_BADGE_REVIEW.md`; this review's captures show the preceding rim-blue badge.

The previous footer panel did not match the supplied reference's construction. Its face was flat, the solid blue frame was too thick, and the legacy outline included a badge-shaped extension that merged with the quantity badge. The new implementation uses the reference's rounded raised face, narrow rim, beveled inset, upper reflection and lower depth, while retaining the owner's approved yellow face and single blue rim/badge palette. The reference's green face, gold rim and red badge have not been adopted as a palette change.

`Verification/Evidence/GoldenHeart/Review393/Comparison.html` shows the previous panel and the installed replacement, with footer crops and expandable full screenshots from LDPlayer and realme.

## Implementation

- `Unity/Assets/HeartOfTheRain/M47/Art/GameplayRaisedControls393.shader` and `.meta` add a rounded shape rendered by the UI shader with resolution-aware edge smoothing. The face has a yellow bevel and shallow reflection; the rim and separate circular quantity badge share the approved blue. No bitmap panel texture was added. Settings retains its existing blue circular appearance.
- `M47/Runtime/GameplayHUD.cs` stops creating the legacy `Booster_Outline` image. Each booster is a 134 × 134 control at 140-unit intervals, with centered artwork in a 96-unit slot and a separate 42-unit circular count badge overlapping the lower right. The selected face remains distinct. Live inventory labels, callbacks, disabled/pressed behavior and runtime material cleanup are preserved. The existing sprites remain the fallback when no footer shader is assigned.
- `M47/GameplayUIAssets.asset` and the active full-app `M48/M48GameplayUIAssets.asset` bind the new shader, GUID `58a02ce38f2b4c17886972fe69bbc415`. Earlier sprite/shader assets and their GUIDs are retained. This changes the booster panel component only; the footer tray remains absent.

## Native verification

The signed full-app preview is `E:\HOTR_BuildTemp\Review393\GoldenHeart_0.9.170_337_RaisedBoosterPreview.apk`, SHA-256 `8DD70C8A0D9AA9792886157B39E0B52064EFBA03355B633C7FEE3469A5570A47`, 243,499,302 bytes. Unity's `Native.json` reports `PASS_DIRECT_LIVE293`, zero errors/warnings, version `0.9.170`/code `337`, and custom release signing. This reuses the existing visual-preview version; a new RuStore release was not requested or submitted. All build, temp, Gradle and APK paths are on E:. Generated Gradle signing plaintext was scrubbed after the build.

- LDPlayer, 900 × 1600: the installed full app displayed Level 9 and the new footer. An empty Hammer opened the existing 300-coin offer; Cancel closed it without a purchase. Settings opened from the footer. Filtered Unity/shader/fatal logs returned zero errors.
- Realme, 720 × 1600: the signed update installed in place with the Level 18 Home profile and wallet display retained. Entered Level 18 without pre-level boosters. All four footer panels and quantity badges (3, 3, 3, 2) fit the physical screen without clipping. Selecting and deselecting Hammer changed the selected face and helper text without consuming stock or a board move. Settings opened. The board remained at 30 moves and goals 35/45; it was left paused. Filtered Unity/shader/fatal logs returned zero errors.

This was a scoped rendering and interaction check. Paid transactions, advertising and full-level balance were not exercised. The owner's visual acceptance of the redesign remains open.
