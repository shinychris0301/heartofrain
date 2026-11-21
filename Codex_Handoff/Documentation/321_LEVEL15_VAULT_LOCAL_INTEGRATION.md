# Review 321 — Level 15 vault, local gameplay

## Scope and evidence

The retained Match Villains Level 15 opening shows 9 columns, 11 rows, 89 active cells, 35 moves, 27 crates in a six-row staircase, a 7×5 lower enclosure, and goals of 3 Emerald actors, 20 coins, 27 crates, and 84 floor cells. Its recorded clear used 26 accepted actions and had 9 moves left. The recording establishes the opening and visible reveal, but it does not expose exact lock quotas, crate durability, refill weights, or scoring. This review adapts those visible structures to Heart of the Rain's model.

The local active [Level 15](../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L015.json) now has that opening. The new wide vault reveals a horizontal five-cell Emerald bar, two four-cell vertical Emerald pillars, and 20 center coins. The lock uses the existing red/green Safe color collection rule. Five initial floral cells can spread to the other 84 active cells. The prior Level 15 JSON (SHA-256 `c21f3eef813072bd7df886afb094c1b8dfe12714e7ae6b2be341971d877ca46c`) and its 606×734 art bindings are retained in `HOTR_LegacyLevels321` for exact-hash saved attempts. The active JSON SHA-256 is `4f12224178e0bea9878c110d914c789d7272b9eb0eb55cc32f2cabd932383d0c`.

The wide vault is an original blue/gold Slavic floral sprite derived from the existing Heart of the Rain Safe. It is bound as `vaultWideLocked` with a 7-cell canvas and a centered five-row pose. The image was created with the imagegen skill using the existing Safe as a visual reference, then placed at `Gameplay/Art/Review321/Resources/HOTR_Level15/Vault_7x5.png` with its Unity `.meta`. It is not Match Villains artwork.

## Tests

- Unity 2022 native active Level 15 check: 9×11, 89 cells, 27 crates, 35 vault cells, 13 opening legal swaps, 20 coins and three Emerald roots at reveal, 606×734 generated surface/mask, correct wide-vault draw pose, checkpoint restore, rejection of a wide vault without its reveal, and a clear in 12 actions with 23 moves left. [Result](../../Verification/Evidence/Review321/Level15Integrated.json).
- Existing Level 10 Safe clear and 20-coin variant pass; all 50 campaign openings and retained replays pass; 569 exact-hash saved-attempt checks pass, including the previous Level 15; graphics build guard passes 36 checks. See [evidence](../../Verification/Evidence/Review321/).
- The isolated Unity 6000.3.27f1 Android development APK `com.heartoftherain.integration321` built with zero errors and two legacy-icon deprecation warnings. LDPlayer ran the actual `GameplayScreen` and cleared in 12 accepted actions. The report records zero empty cells, Unity errors, or exceptions, and all four goals at zero. The [build receipt](../../Verification/Evidence/Review321/Android/BuildReceipt.json), [device report](../../Verification/Evidence/Review321/Android/DeviceChecks.json), and [equal-size comparison](../../Verification/Evidence/Review321/Comparison.html) are retained. The APK's tested runtime level fields match the locally active JSON; the latter adds only metadata fields omitted by the Android preview JSON.

## Limits and next gate

The automated Heart of the Rain clear is much faster than the recorded reference clear (12 versus 26 accepted actions). This is a balance signal, not proof that a player will clear in 12 moves. The exact hidden reference rules and human difficulty are unverified. The isolated Android scene does not test Home navigation, a saved live profile, a physical phone, hosted versioned reservations, or a signed production release. The backend catalog, VPS, release snapshot, and RuStore app were not changed. Review human Level 15 play and balance, then perform the guarded catalog/worker/release sequence before shipping it.

Automatic approval review rejected deletion of the generated Android clone's Unity `Library` with “blocked by policy.” The owner removed that exact cache in File Explorer. Verification confirms it is gone, the isolated APK and curated evidence remain, and E: has 24.66 GiB free.
