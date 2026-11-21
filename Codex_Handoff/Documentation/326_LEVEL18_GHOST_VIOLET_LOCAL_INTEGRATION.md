# Level 18 Ghost and Violet local integration — review 326

## Source and decision

The retained Match Villains Level 18 opening in `Verification/Evidence/MatchVillains237/ADBBlueStacks/NativeCampaign/Levels/L018.json` shows nine columns, eleven rows, 75 active cells, 30 moves, 45 violet obstacles, 20 Spirit Boxes and goals of 45 violets and 35 spirits. Its top five rows have nine cells; the six lower rows have five. The reference's recorded clear used ten accepted actions. This is one recorded run, not a human difficulty measure or a complete behavior specification.

The local Level 18 candidate keeps our game's art and mechanics. It uses the observed mask and obstacle placement. It was activated only after the isolated phone gameplay check passed. The former crate/gate Level 18 and its exact graphics are retained in `Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels326/` for saved attempts. The gate introduction moves to Level 19, its first appearance in the active local campaign.

## Evidence

- Unity 2022 focused candidate and integrated checks: `Verification/Evidence/Review326/Level18Candidate.json` and `Level18Integrated.json`; each reports a 14-action unaided clear, zero remaining goals and no vacant settled cells.
- Unity 2022 campaign, saved-attempt, graphics-guard and obstacle-introduction checks: `Verification/Evidence/Review326/CampaignRegression.json`, `VersionedLevels117.json`, `GraphicsGuard117.json` and `ObstacleIntroduction98.json`; all pass.
- A separate-package Android preview ran on realme RMX3938. `Verification/Evidence/Review326/Android/realme/Review326_DeviceChecks.json` reports 14 accepted actions, win with 16 moves left, both goals zero, zero vacant cells and zero managed errors. Opening, impact and terminal captures are in the same folder. The preview was a development build, not a signed RuStore release.

## Scope and remaining work

The active local campaign is reference-informed through Level 18. Levels 19-50 retain their earlier authored designs and still need sequential review and integration. Level 19's recorded opening has five gray vertical pillars and 33 Spirit Boxes; their phase and hit behavior are not established from the opening alone. Do not replace it from appearance alone. The hosted catalog/worker and production APK were not changed in this review. Human playtesting, reference difficulty calibration and release validation remain open.
