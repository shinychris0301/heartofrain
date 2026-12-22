# Hinged vault release

On level 55, the sixth ordinary move of the original 67,335 seed opened the 5 × 6 vault in Unity 2022.3.62f3. The board produced 18 coins, ten crates and two carts. The one visible quota badge disappeared as the doors folded. [Closed](Level055-Closed.webp) · [Folding](Level055-Folding.webp) · [Revealed](Level055-Revealed.webp)

The fixture sampled both leaves during 16 frames of the opening. The frame mesh stayed fixed. Both leaves retained their full height and had 63.0% of their closed width at 0.209 seconds. The calculated pivot drift was below 0.000002 board cells. The first sampled frame with the vault fully hidden was at 0.574 seconds, after the 0.560-second animation ended. [Native measurements and source hashes](Verification.json)

The existing level 15 and 20 GPU regressions also cleared their normal unaided routes. Level 15 revealed 20 coins and three emeralds during the 12-move route. Level 20 revealed 35 coins and 19 spirit boxes during the 13-move route. Each compiled playback contained 34 opening frames. [Level 15 payload](Level015-Revealed.webp) · [Level 20 folding doors](Level020-Folding.webp)

To repeat the level 55 check, set `HOTR_VAULT_REPLAY55` to `Verification/Campaign/Chapter2Reference/Level55Review/Native/CurrentReplays.json` using an absolute path, set `HOTR_CHAPTER_TWO_CAPTURE_OUTPUT` to an E: output directory, and run `HeartOfTheRain.Verification.ChapterTwoDraftVerification.CheckHingedVaultMotion` in a Unity 2022.3.62f3 batch editor with graphics. [Native run files](<E:/HOTR_BuildTemp/VaultFootprints/Hinged>)
