# Level 250 vaults and objective counters on signed build 408

The level 250 Android attempt cleared in 10 of 22 moves on seed 1471292436. Both vaults opened in the order shown in the reference checkpoints. The Launcher goal briefly showed a negative number. The final spike goal reached its completion check as the last group of spikes arrived. [Signed opening and saved result](../../../Chapter5Android/L250.json) · [Vault sequence](L250-VaultSequence.webp)

| Event | Match Villains checkpoint | Signed Golden Heart 408 recording |
| --- | --- | --- |
| Opening | Center dial 5 and right dial 9. | Both doors are closed at 0.000000 s, with dials 5 and 9. |
| Center vault | With 12 moves left, the center has opened to coins and a Launcher. The right door remains, showing 3. | Both doors still cover the board at 11.450600 s. The center is open by 12.019200 s. At 13.403678 s the Launcher and its coins are exposed, with the right door still showing 3. |
| Right vault | With three moves left, the right area contains raised and flat spike plates. The checkpoint shows the field after earlier play. | At 21.801067 s the right door still shows 3. By 22.336211 s it has opened. At 22.901789 s, three columns of eight coins occupy the field. At 34.004567 s and 39.305967 s, removing coins exposes flat plates and raised spikes in those same columns. |

The signed level definition places one Launcher and 11 coins behind the three-by-five center door. On the right, the 24 coin coordinates exactly equal the 24 spike coordinates across three columns and eight rows. The three original screenshot digests matched their reference ledger. The original snapshots establish reveal order and board contents at the photographed moments. They do not time the door motion or establish the first visible frame of the right-side coin layer. A previous signed first-move test used a different seed and gesture. [Original checkpoints and hashes](../../../../../Evidence/MatchVillains237/Derived/Campaign201_300/Layouts/Level250.json) · [Earlier signed first move](SignedFirstMoves.json) · [Full signed film](../../../Chapter5Android/L250-Gameplay.mp4)

## Launcher counter defect

On turn 5, one Launcher remained. The model records a single collection of one Launcher. The Android goal showed 1 at 18.369800 s and already showed a check at 18.486589 s. A flying sprite crosses the HUD. The check is still visible at 19.240178 s, followed by −1 at 19.311567 s. The signed counter continues to show −1 at 22.087011 s and returns to a check on the next encoded frame at 22.102622 s. The authoritative turn ends with zero Launchers remaining. [Consecutive signed frames](L250-LauncherCounter408.webp) · [Compiled route and signed input correlation](../../../Chapter5Android/Planner/DeviceRouteTiming.json)

## Final spike and settlement

The terminal recording has its own clock. The tenth move counter changes at 1.391611 s. The spike counter shows 10 at 4.244056 s, 7 at 4.277967 s, 3 at 4.310689 s and 2 at 4.460911 s. The next encoded frame at 4.494644 s shows the completion check. This is 28 ms after the compiled arrival of the last two spikes, using the visible move-counter change as the time origin. The final pulse partly covers the digits. By 5.394767 s all five objective slots show checks, which stay visible at 7.194344 s. The recorded win settled with 12 moves left. [Signed end frames](L250-TerminalObjectives408.webp) · [Terminal film](../../../Chapter5Android/L250-LastObjective.mp4)

The SHA-256 digests of the full and terminal films are `4af4b22c86f489b05c958379d553d08bc9a33d6ad3e35736e8f3e8551022d2c3` and `f6a5eea5c4a06478d3160267baed5c304b6be6056f8c250b070f4d72d29d1487`. All times are frame presentation timestamps from their respective signed recordings. The reference app has no comparable continuous finale recording in this evidence set.
