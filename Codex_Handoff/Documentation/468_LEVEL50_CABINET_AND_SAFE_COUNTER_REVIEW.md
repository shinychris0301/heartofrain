# Level 50 cabinet and Safe counter

The Level 50 Safe generated a cabinet through the shared obstacle builder, but its board definition still selected the legacy cabinet rules. Level 50 now selects the same color-selective cabinet used on earlier reviewed boards. Its first hit opens the cabinet. The four bulbs use Leaf, Water Drop, Heart, and Sun tiles, and a matching contact collects its bulb. The cabinet clears after all four bulbs are collected. The open frame, tinted lamps, and collection art use the existing assets.

The Safe still takes 10 Hearts, 14 Leaves, and 12 Suns. Its revised badge shows the required tile and remaining count at the center of the Safe. The badge changes at contact and disappears when the Safe opens. The board retains its 24 moves, 83 playable cells, 55 falling eggs, top-entry refill, 12 coins, four bulbs, and 79 floor targets. The purple floor stays hidden behind the locked Safe. The Review 467 and earlier definitions remain recoverable by hash.

Unity passed 785 checks, including the asset chain used by the main game, all 36 Safe contacts, the cabinet's four tinted positions, wrong and repeated color contacts, each bulb collection, archived saves, and a 10-move clear with 14 left. One bottom-right cell temporarily waited for a refill path after move 7. The completed board had no vacancies.

The realme cleared all four objectives in 10 moves and passed retry. The 2,849 audited frames showed all three centered Safe badge phases, four distinct cabinet lamps and flights, and floor coverage after the Safe opened. There were zero badge, cabinet, HUD, floor, material, bounds, or runtime faults. The signed APK hash matched the installed app. The phone is open at a fresh Level 50 for manual play, and the superseded test app was removed.

The 795 saved-definition checks and 6,791 Level 25 vault regression checks passed. Campaign validation passed all 50 openings and the Level 49 and 50 replays. The existing replay fixtures for Levels 21, 28 and 36 still stop at their opening check.

The checked-in backend catalog still lists the older 44-move Level 50 with different objectives. Server-connected attempts are versioned by the catalog and their saved configuration hash. This review updates the local Unity definition and test build. A server-connected release requires the matching catalog and replay worker.

- [Signed Level 50 test APK](E:/HOTR_BuildTemp/Review468/GoldenHeart_GameplayReview468Final.apk)
- [Open cabinet on the phone](../../Verification/Evidence/GoldenHeart/Review468/Phone/OpenColoredCabinet.png)
- [Sun lock on the phone](../../Verification/Evidence/GoldenHeart/Review468/Phone/YellowLock.png)
- [Phone verification](../../Verification/Evidence/GoldenHeart/Review468/Phone/DeviceChecks.json)
- [Unity verification](../../Verification/Evidence/GoldenHeart/Review468/NativeChecks.json)
- [Checked replay](../../Verification/Evidence/GoldenHeart/Review468/CheckedReplay.json)
