# Level 73 Orchard Lattice

The current reference-aligned revision has 79 eggs, two upright bottles and three horizontal Rockets. [Current Unity opening](../Screenshots/Level73.png) · [Current verification](../ReferenceReview073_100/README.md)

## Archived Build073A review

Build073A used an 86-cell board with 18 moves. Egg banks framed two open refill columns. Two crosswise Syrup Bottles sat one above the other, and a vertical Rocket below them could hit both. The goals were 49 eggs, two bottles and 86 floor cells. [Archived layout](AuthoredLayout.json) | [Build073A level definition](Android/Build073A/FrozenNativeInputs/C02_L073.json)

Each bottle shows three glass lights at the start. One light goes out with each hit. The third hit breaks the bottle, sends syrup along its row and starts floor coverage beneath its two cells. [Approved bottle visuals](../Level072DeviceReview/ClusteredPlacementReview/SyrupFinishReview/Visual/DurabilityAndBreakReview.png) | [Source inputs](SourceManifest.json)

Unity passed 1,689 model checks and 1,347 GameplayScreen checks. The three routes cleared in 5, 6 and 4 moves and exercised egg falls and refill, all three bottle hits, both syrup rows and all 86 floor cells. The 20 approved Level 72 checkpoints also matched. [Model results](Native/NativeReceipt.json) | [Unity graphics](Visual/GraphicsManifest.json)

Android Build073A matched all 15 Unity checkpoints during touch play. Four installed openings matched all 86 playable cells and four cutouts. The emulator is open on the fresh 18-move board. [Unity opening](Visual/GameplayScreen/Seed82434_FreshOpening.png) | [Android opening](Android/Build073A/Device/FinalManualOpeningOs.png) | [Android results](Android/Build073A/Device/Assessment.json) | [Android replay](Android/Build073A/Device/Route_82434.mp4)

Build073A was superseded before owner approval. [Final review receipt](FinalReviewReceipt.json) | [Level 72 approval](../Level072DeviceReview/Approval/OwnerApproval.json) | [Review status](../ReviewProgress.json)
