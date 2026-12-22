# Golden Heart 0.9.232 (421) release verification

The follow-up screen-by-screen audit reproduced two defects on the signed build. Chapter 7 story pages lose their illustration after level 300, and Profile hides device-only progress statistics. [Android audit and screenshots](VisualAudit/README.md)

## Campaign playtest

The live Unity GameplayScreen took all **300 levels** to a result through real game controls driven by an automated player. It followed guided openings and chose later actions from the visible board. The run logged no engine, HUD or settlement errors. Its 79 wins and 221 move-limit losses are one attempt per board. A separate set of verified winning routes covered every level. [Levels 1–150 and opening gallery](FirstHalf/Gallery.html) · [Levels 151–300 and opening gallery](Player151_300/Gallery.html)

| Levels | Visible-play wins in 50 attempts | Verified winning replays |
| --- | ---: | ---: |
| 1–50 | 36 | 50 |
| 51–100 | 19 | 50 |
| 101–150 | 6 | 50 |
| 151–200 | 8 | 150 |
| 201–250 | 4 | 150 |
| 251–300 | 6 | 150 |

The 600 winning replays used the original move allowances and survived per-move checkpoint restores. An additional two retained Android gesture recordings for levels 249 and 250 were replayed in Unity. Human completion rates remain unmeasured. Levels 252, 264, 271, 283 and 291 remain priorities for human difficulty feedback, and level 269 has a recorded last-move win. [First-half winning receipts](FirstHalf/WinningRouteChecks.json) · [Second-half player receipts](Player151_300/Results.json) · [Winning replays for levels 151–300](../PlayerPass151_300/Regression/README.md)

## Obstacle and app checks

The Chapter 6 audit checked all 50 opening layouts, 4,288 playable cells, 162 images and ten retained source videos. Focused playback verified the three Linen Sprout hits, falls, reveals and finite refills, including the level 291 reel sequence. Vault panels retained the required tile and count, and the level 282 Turtle and Orb witness reached a normal move-limit result. Golden Heart keeps its own visual treatment. Refill colors and individual Rocket orientations can differ from the reference, and the retained Chapter 4 source coverage is incomplete. [Current obstacle evidence](Player151_300/Evidence.json) · [Vault comparisons](../VaultFootprints/README.md)

Unity also checked the startup gift, shared rewards, chapter handoffs, recovery, Continue and Retry, targeting, profile transactions and the main menu bindings. The import validator now recognizes the two approved Ram and Atlas texture bindings by GUID. [App checks and fix](App/README.md) · [Five Golden Seekers](../DoubleGoldenSeeker/README.md)

## Signed Android candidate

Golden Heart 0.9.232 (421) is signed with the existing production certificate for `com.heartoftherain.game`. The independent audit matched 426 staged runtime files to the current source, verified all 300 serialized level definitions and their catalog order, and checked the winter loading binding and the five-seeker combination in the APK. The production package targets Android API 36, supports arm64 from API 26 and passed the 16 KiB alignment checks. [Signed APK](../../../Release/RuStore/Builds/GoldenHeart_0.9.232_421.apk) · [Package audit](PackageAudit.json)

The established Android release toolchain exported and compiled the current Unity player. Gradle could not resolve dependencies, so the APK was assembled with that export and the verified Android app layer from build 417. The recovery audit checked 1,323 unchanged Android entries, and the large Gradle export was removed after signing and verification. [Build receipt](Build.json) · [Packaging recovery](AndroidPackageRecovery.json)

LDPlayer slot 1 upgraded from 420 to 421 in place. The installed APK matched the signed file byte for byte and the saved profile, preferences and ledger files matched before launch. The installed app opened levels 261 and 295 through Home and their level previews. A swipe on 261 reduced the move counter from 40 to 39. Level 295 displayed the Leaf and Heart requirements on its two gold vaults. The original level 151 profile was restored and reopened. [Upgrade receipt](Install.json) · [Android play receipt](Android/PlaySmoke.json) · [Level 261 swipe](Android/FirstGesture261.webp) · [Level 295 vaults](Android/Opening295.webp)

The local RuStore handoff contains the signed APK, Russian release notes, four screenshots from installed build 421, and checksums. The public listing showed 0.9.213 on 9 December 2026. Version-code availability and moderation are pending in RuStore Console. [Upload ZIP](../../../Release/RuStore/Upload/0.9.232-421.zip) · [Packet receipt](RuStorePacket.json) · [Public listing check](App/PublicListing.json)
