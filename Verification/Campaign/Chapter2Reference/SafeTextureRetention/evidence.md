# Reference Safe texture retention

23 November 2026. Actual Unity 2022.3.62f3 GameplayScreen, graphics enabled, 720 × 1600. The same authored Level 55 and verified route were used before and after the renderer fix. Both isolated Editor processes exited 0. No model rules, level definitions, seeds, route actions or artwork were changed.

The [before opening screenshot](Before/Level55SafeOpening.png) has exposed payload and a center glint but no wooden frame or doors. The [after screenshot](After/Level55SafeOpening.png) shows the current wooden frame and folding doors at the same seventh action, with 14 moves remaining. Both closed opening screenshots retain the approved artwork: [before](Before/Level55.png), [after](After/Level55.png).

The live [before diagnostics](Before/Level55SafeTexture.json) rule out an expired animation or disabled mesh at readback: Safe age 0.13654 seconds, active/visible frame and both doors, alpha 1, and a paused clock of 18.77430 unchanged from before the screenshot. The Safe texture's managed Unity wrapper remained truthy; a null texture was **not** observed. However, `HOTR_Safe416/Safe` disappears from the atlas bank at action 4 and stays absent through the photographed action 7. Its last recorded cache age before eviction was 6.06053 seconds, above the two-second eligibility threshold. This is recorded native cache eviction, not an inference from screenshot timing.

The reference body registration and direct Safe mesh use the same resource. The live renderer skips the sprite fallback, so direct mesh drawing never refreshes the bank's LRU use time. An over-budget idle cache pass could therefore unload artwork still used by the Safe's material.

`GameplayScreen.Load` now retains the existing reference Safe texture with `M46AtlasBank.RetainExternalTexture`. Reference connected flowers also retain their already-loaded flower material texture because that resource is shared with the bank in the same way. Grass-bed and Emerald mesh textures do not share these bank entries. The change is limited to reference Chapter 2; legacy Chapter 1 loading and artwork remain unchanged. No duplicate texture, replacement artwork or larger cache budget was introduced.

The [after diagnostics](After/Level55SafeTexture.json) show the Safe resource still cached and explicitly retained after 18.72344 seconds without a bank use. Readback occurs at Safe age 0.13521 with all three meshes active, visible, textured and alpha 1. The bank contains 151,875,504 texture bytes, exceeding its unchanged 134,217,728-byte budget. The native assertion passed:

`PASS_REFERENCE_SAFE_TEXTURE_RETENTION_AND_OPENING_READBACK`

Logs: [before](Before/Unity.log), [after](After/Unity.log). The evidence establishes cache eviction and resulting lost rendering through a controlled before/after capture; it does not claim that the managed texture wrapper became null.

The verification-only `ChapterTwoSafeTextureDiagnostics` helper reads renderer, pause/clock, material, cache and retention state without reloading resources or injecting cache pressure. Enable it with `HOTR_SAFE_TEXTURE_DIAGNOSTIC_OUTPUT`; set `HOTR_SAFE_TEXTURE_EXPECT_RETAINED=1` to require retention through the paused screenshot readback. The normal fifty-level artwork capture also checks retention for every reference Safe and flower material. Its current complete report is maintained separately in [UpdatedArtGameplayScreen.json](../../Chapter2Draft/ReferenceParity/UpdatedArtGameplayScreen.json).

Targeted PNGs were written under `.runtime/Chapter2Reference/Safe55Diagnostic/`, then copied here; the full fifty-level screenshots were not overwritten. The targeted capture's temporary artwork report was replaced with the exact pre-run fifty-level backup on exit.
