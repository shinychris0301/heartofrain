# Chapter 4 tutorial review

The first visits to levels 161, 181, 182 and 185 now highlight a move that demonstrates the obstacle on the current board. The game checks what the move will do before it shows the prompt. If the opening changes and the demonstration no longer works, the player can use the normal controls. On retries the player starts with the normal controls.

| Level | What the player sees and does | Unity evidence |
|---|---|---|
| 161 | Make a match against the frost to crack it, then make a match farther away to see it recover. The three cracked panes stay lit during the second prompt, and the two highlighted gems accept the swipe. The selected Rocket and Orb arrive after the second step. | [Crack](Screens/Level161-Step1.webp) · [Watch it heal](Screens/Level161-Step2.webp) |
| 181 | Match beside a Blossom Reel to wind it back. | [Wind the reel](Screens/Level181-Step1.webp) |
| 182 | Release the reels. The move leaves 24 crates and 24 visible petal beds at 39 moves, then delivers the player's selected Rocket. | [Release the reels](Screens/Level182-Step1.webp) |
| 185 | Create a Rocket beside the Watch Lantern, then slide a second Rocket up to free it. | [See the Lantern catch the Rocket](Screens/Level185-Step1.webp) · [Free the Rocket](Screens/Level185-Step2.webp) |

Unity 2022.3.62f3 passed six guided moves through the player input handler and checked that all four guides clear on retry. It checked the spotlight cells, one move per accepted gesture, and retention of owned in-level tools during guidance. The scan of levels 151–200 found no free Hammer, Ram, Axe or Atlas tutorials. A focused checkpoint test also confirms that the Hammer can collect a petal bed with no tile above it. [Unity receipt](TutorialReceipt.json) · [Play Mode test](../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterFourTutorialReview.cs)

The recorded frost recovery, reel discharge and Lantern release informed each explanation. [Level 161 observation](../../../../Evidence/MatchVillains237/Derived/L161_A1_M2Checkpoint/Observation.json) · [Level 182 observation](../../../../Evidence/MatchVillains237/Derived/Campaign101_200/Level182TutorialAndManualOpening.json) · [Level 185 observation](../../../../Evidence/MatchVillains237/Derived/Campaign101_200/Level185PoliceTutorial.json)
