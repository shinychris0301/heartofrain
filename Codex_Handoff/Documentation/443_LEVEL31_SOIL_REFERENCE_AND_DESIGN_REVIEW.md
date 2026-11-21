# Level31 soil reference and design review

18 November 2026. Owner approved Level30 Review442 D, then requested a redesign because the Level31 obstacle differed from the reference and did not align. Status: **IN_REVIEW on LDPlayer**, final B. No physical phone was connected. Stop at Level31 pending owner review.

The reference is a 9-column, 9-row mask with 69 active cells (top-to-bottom widths 5/7/9/9/9/9/9/7/5), 17 moves, and 45 soil cells under the tiles. It is terrain, not a blocking body. Decoded the clean pre-introduction frame at encoded 24.15 seconds and mapped all 69 ordinary colors. Retained the mask, seed58331, moves and target; removed five copied event-granted powers. Only Leaf1, Heart2, Sun4 and Drop5 are regular tiles. Reference's aided three-action clear is not an unaided difficulty comparison.

Root causes were per-cell art with visible repetition, an overly orange/flat first preview, delayed soil updates at the end of power sequences, and missing direct-tool terrain clearing. New original R2 surface and icon use built-in image_gen; exact prompts and paths are recorded. The connected mesh draws only external contours and maps the texture once over the board. The material shifts the rendered surface toward natural brown. The objective and introduction show the new icon. Old artwork/GUIDs remain for historical and later unreviewed definitions.

New Level31 uses soilClearVersion443=1. Ordinary matches, powers and Hammer/Axe/Ram contacts clear soil at their actual model contact times. Atlas leaves the terrain unchanged. Four spinning, downward-moving crumbs per cleared cell last 0.8 seconds and fade after 0.52 seconds. Effects do not award rewards. The existing localized introduction is readable for seven seconds; the reference has an intro card, not a forced swipe. Other levels remain on existing rules. Exact prior Level31 JSON/config/checkpoints, including its five powers, remain recoverable through HOTR_LegacyLevels443. The existing earlier343 version remains supported.

Native Unity2022.3.62f3: 1,564 assertions / four GPU samples passed. Verified all opening colors, 45 connected targets, first match 43 remaining, tool stock/move accounting, contact timing, finite moving crumbs, cleared holes, no internal seams, HUD ordering, both playback compilers, full clear, and exact checkpoint parity against an untimed control with the same opening. Checked clear: seven actions / ten moves left, 45 unique clear events and 12 normally-created powers. Regressions passed: Level30 2932, Level29 2021, Level28 3103, Level24 2494, Level22 1588, Ram model1063, Ram tutorial1235, SavedDefinitions795, Introduction755. Approved Level30 JSON hash is unchanged.

Final B Android build uses the established qualified Unity6 clone with zero errors/warnings. Runtime/data/PNG source and clone bytes match; Unity-generated metadata differences retain the same GUIDs and critical import settings. Build guards/settings restore by exact hash. Workspaces, logs, caches and APK are on E:.

LDPlayer (dedicated emulator-5560): 4,238 audited frames, 650 crumb frames, actual Android outside-mask rejection and first normal swipe, remaining six actions through normal-speed GameplayScreen handlers, full clear and retry. Zero runtime/errors/exceptions, text, terrain, material, bounds or HUD faults. Verified installed final hash. Left a fresh manual Level31 with 17 moves, 45 soil, zero powers/accepted actions and tool stock3; no automatic play or timeout. Superseded emulator QA442 report archived before exact package uninstall. Main installed app/profile and hosted catalog were untouched.

Limits: no physical-device test; not wholly manual or human difficulty certification. Reference later RNG/refill/cascade parity remains unverified. Main-app pre-level modal, settlement, celebration, ads, payments and hosted deployment are outside this isolated preview. Earlier Review426 tutorial gaps remain open. Level32 not started.

Changed source: Level31 JSON; BoardModel; BoosterRulesPure; BoardPresentation/M46AtlasBank/new SoilPresentation443; GameplayScreen/CoveredFloorVisual255/new ConnectedSoil443 and shader; ObstacleIntroductionRules; VersionedLevel117; verification fixtures; new R2 soil art/meta and exact legacy JSON/meta. Tools: Verification/Tools/Review443.

APK: E:/HOTR_BuildTemp/Review443/GoldenHeart_GameplayReview443B.apk. Package: com.heartoftherain.review443. SHA-256: 87dafc4a4809b8edebf73e946d4911be5933cca6517547f8255d3cbff1955b8d.

Evidence: Verification/Evidence/GoldenHeart/Review443/Comparison.html, Findings.json, NativeChecks.json, LDPlayer/DeviceChecks.json, LDPlayer/InstalledReceipt.json, SourceCloneParity.json, DataDiff.json, ArtPrompts.json, ArtValidation.json and Reference/Observations.json.

18 November 2026 follow-up: owner approved Level31 Review443 B and authorized Level32. Approved definition/APK hashes are frozen in Review444/Approved31.json. Level31 JSON remains unchanged.
