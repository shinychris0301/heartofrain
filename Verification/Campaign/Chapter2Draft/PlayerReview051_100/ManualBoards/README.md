# Manual play in the Unity board model

The reviewer's inputs drive 50 separate attempts with the authored opening and refill seed. Each board advances only when an explicit input names that level. One-based columns and rows begin at the visible top left. A tap repeats the same coordinate pair. There is no move chooser in the host.

The console displays visible cells and the legal current swaps and power taps. A label such as `m4` counts the visible ordinary tiles that would form a match. Brackets list neighboring obstacle types at the endpoints. The reviewer can inspect all options, or select a number from a shorter presentation of board powers, combinations and ordinary matches. The host uses the selected coordinates. Matching, obstacle hits, refills, shuffles and the terminal result run in the canonical M46 model.

| Symbol in the input record | Board element |
| --- | --- |
| L, H, S, W | Leaf, Heart, Sun, Water Drop |
| RH, RV | Horizontal or vertical Rocket |
| Gold | Rainbow Orb, the color-clearing power |
| Seek, GSeek | Rain Seeker or Golden Seeker |
| Bomb | Bomb |
| !, ? after a power | Bound by a Camera or marked by one |
| ~ after a cell | Covered floor under that piece |
| # | Outside the playable mask |

From this directory, launch `Start-ManualBoards.ps1` and use `python3.14 -B play.py --view 51 --style grid`. Use `--batch ../Android/first_moves.tsv` for explicitly authored opening gestures. For example, `--choices "51@1=2 52@1=3"` submits options two and three on the displayed turn one of the respective boards. Inputs and current states persist under `E:/HOTR_BuildTemp/PlayerBoardReview051_100/ManualBoards`. The host restores accepted moves on restart. Use `--stop` to close the Editor host.

After play, `Start-ManualBoards.ps1 -Verify` starts a fresh Unity replay of the stored journals. It checks the acceptance, turn, remaining moves and status after every input, compares the final visible board, HUD goals and moves, and writes opening and terminal fingerprints.

To reproduce the completed review from this directory without the working journals, run `Start-ManualBoards.ps1 -Verify -Journal ./ManualResults.json -Output E:/HOTR_BuildTemp/ManualArchiveReplay`. A fresh native replay of the archived gestures reproduced all 50 opening and terminal fingerprints, 14 wins and 36 losses. The separate Android run covers OS touch events and on-screen presentation. [Archived gestures and results](ManualResults.json) · [Difficulty and per-level outcomes](../Difficulty.md)
