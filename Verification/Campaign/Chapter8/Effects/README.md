# Chapter 8 Color Vault effects

Unity 2022.3.62f3 captured the three Color Vaults on the reference-aligned levels 370 and 395 from GameplayScreen at 720 × 1600. The recorder replayed the winning standard-seed route for each board in both motion settings. The manifest records the SHA-256 of both routes, both level definitions and each image. [Capture manifest](Capture.json) · [Winning replays](../WinningReplays.zip) · [Unity recorder](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterEightEffectReview.cs)

Quota updates light the rim of the counter so the tile and number stay readable. The renderer draws one pulse per vault when several tiles count together. On the final quota, the lock flashes and throws painted wood splinters and brass fittings outward as the contents appear. Standard motion shows ten fragments. Reduced motion shows four with less travel. [Vault effects](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ReferenceVaultPanels.cs) · [Board playback](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/BoardPresentation.cs) · [Artwork binding](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/M46AtlasBank.cs) · [GameplayScreen binding](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs)

| Vault | Quota update | Final unlock |
| --- | --- | --- |
| 370, nine-column lower door | [Before](Vault370-0-0-BeforeQuota.webp) · [During](Vault370-0-0-Quota.webp) · Reduced motion [before](Vault370-0-0-BeforeQuota-ReducedMotion.webp) and [during](Vault370-0-0-Quota-ReducedMotion.webp) | [Standard](Vault370-0-0-Release.webp) · [Reduced motion](Vault370-0-0-Release-ReducedMotion.webp) |
| 395, upper red door | [Before](Vault395-4-3-BeforeQuota.webp) · [During](Vault395-4-3-Quota.webp) · Reduced motion [before](Vault395-4-3-BeforeQuota-ReducedMotion.webp) and [during](Vault395-4-3-Quota-ReducedMotion.webp) | [Standard](Vault395-4-3-Release.webp) · [Reduced motion](Vault395-4-3-Release-ReducedMotion.webp) |
| 395, lower yellow/red door | [Before](Vault395-4-0-BeforeQuota.webp) · [During](Vault395-4-0-Quota.webp) · Reduced motion [before](Vault395-4-0-BeforeQuota-ReducedMotion.webp) and [during](Vault395-4-0-Quota-ReducedMotion.webp) | [Standard](Vault395-4-0-Release.webp) · [Reduced motion](Vault395-4-0-Release-ReducedMotion.webp) |

The six quota samples brightened 617–679 pixels beyond the counter. At release, the recorder checked debris on both sides of each door and confirmed that the paid vault left the board. On level 370 the brass fittings break from near the outer edges of the nine-column door as the Knight, Coin and Coil chamber opens. Each exported WebP preserves the RGB pixels of its Unity capture.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/StormBellStudy/run_review.ps1 -Stage VaultEffects
./.venv/Scripts/python -B Verification/Campaign/StormBellStudy/package_effects.py --vaults
```
