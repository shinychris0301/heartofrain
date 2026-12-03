# Playing levels 51–100

I chose the moves for one full attempt on each authored board. I won 14 times and ran out of moves 36 times. The level table gives my outcome, the remaining targets, a difficulty judgment and a screenshot of the real Unity opening for every stage. [Per-level difficulty and results](Difficulty.md)

## How I played

I chose each first move from the rendered board. To keep all 50 attempts open between moves, I continued in a console connected to the production M46 board model in Unity 2022.3.62f3. It displayed current pieces, target counts and legal swaps and taps. I selected every move, including which power to build, shift, combine or fire. I used no inventory or extra moves. Unity independently reproduced the 1,019 accepted gestures and the one rejected swipe on level 100. The separate 500-attempt study used software-selected moves and different refill seeds. [Manual play method and inputs](ManualBoards/README.md) · [Separate study](VisibleBoardStudy.json)

I also sent my opening gestures through the Android touchscreen and played a fresh level 52 retry entirely from the rendered screen. My first swipe cleared 22 eggs. Later I shifted a vertical Rocket one column toward the lower-right eggs. With five eggs and all three Turtles left, I combined a Rainbow Orb with a Bomb and cleared the board on turn 12 with 28 moves remaining. On level 70 I followed the first-encounter highlights and watched the marked Bomb, the Camera cage and the Seeker freeing it. The Android journal includes the actual before/after captures. [Android touches and screenshots](Android/TouchLevels.md)

Android reproduced all 50 authored attempts through 1,020 touches. All 14 wins and 36 out-of-moves results matched the original remaining goals and move counts. Levels 51–58 used normal animation speed and levels 59–100 used fourfold animation playback for the repeat pass. The journal includes one full-resolution opening and terminal frame per board. [Android playthrough outcomes and screenshots](Android/TouchConfirmation.md)

## Changes verified during play

| Levels | What changed | Verification |
| --- | --- | --- |
| 51, 52 | A starting booster could replace a tile needed for the Turtle lesson. Level 51 places selected boosters outside the required match. Level 52 protects all four starting tiles and keeps the player's stock. | [Turtle lesson and preview tests](Tutorials/README.md) |
| 69, 73, 89 | The preview offered stock boosters on boards with no ordinary placement cells. It now shows their availability before Play and launches the authored opening. | [Selection and launch results](Tutorials/After.json) |
| 70 | The Camera lesson now points to the Bomb-making swap, the Seeker-making swap and the Seeker that releases the caged Bomb. Another legal move remains available. | [Reference sequence and three highlights](Tutorials/README.md#level-70-camera-sequence) |
| 55, 95 | A Hammer tap on a sealed Safe could consume a charge without advancing its lock. The game now rejects that target before authorizing a spend. | [Actual Android stock before and after](Android/TouchHammers.json) |
| 77, 93 | The Hammer, Axe and Ram now register their contacts on exposed soil. A successful Hammer tap cleared one soil tile and consumed one charge with the move budget intact. | [Native tool contacts](Obstacles/README.md) · [Android Hammer results](Android/TouchHammers.json) |

The obstacle review pairs all 50 Unity openings with the retained Match Villains evidence and records known approved differences. The Knight and Sword Rack use the game's existing teal, brass and walnut artwork. Level 72 is the last owner-approved board. [Obstacle review by level](Obstacles/README.md) · [Owner review status](../ReviewProgress.json)

The Android build uses the qualified Unity 6 QA projection on LDPlayer. It opens the production GameplayScreen directly and holds the terminal board for a screenshot. Full-app reward settlement, physical-phone performance and human-player completion rates fall outside this playtest.

## Runtime files changed for these fixes

| Area | Files |
| --- | --- |
| Starting power placement and stock selection | [StartingPowersPure.cs](../../../../Unity/Assets/HeartOfTheRain/M46/Runtime/StartingPowersPure.cs), [PreLevelSession.cs](../../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/PreLevelSession.cs), [PreLevelLayout.cs](../../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/PreLevelLayout.cs), [PreLevelModal.cs](../../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/PreLevelModal.cs), [LocaleCatalog.cs](../../../../Unity/Assets/HeartOfTheRain/App/Localization/Runtime/LocaleCatalog.cs) |
| Starting the board and showing the first Camera lesson | [HomeLevelFlow.cs](../../../../Unity/Assets/HeartOfTheRain/App/PreLevel/Runtime/HomeLevelFlow.cs), [GameplayScreen.cs](../../../../Unity/Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs), [CameraBinding70.cs](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/CameraBinding70.cs) |
| Tool targeting, spending and soil contacts | [BoosterRulesPure.cs](../../../../Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterRulesPure.cs) |
