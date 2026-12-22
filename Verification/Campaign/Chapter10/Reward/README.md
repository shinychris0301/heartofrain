# Level 500 · The Well of Our Promise

[Compare the openings](../Gallery.html#level500) · [Watch the coin flights](../Motion/Gallery.html#reward) · [Read the reference layout](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Layouts/Level500.json)

The finale starts with **18 moves** and a **Reward** counter at zero. Each coin that leaves the board adds one. Settlement waits for the last move and its cascades. There is no required coin total.

## Opening and refill

* The [opening transcription](author_reward.py) matches the [Unity definition](../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L500.json) to the supplied mask. All 59 cells are filled. Nine center coins sit between eight two-cell Guardian Seals. The seals face inward, with one hit left on each. Both wings together contain 12 horizontal Rockets, 12 vertical Rockets and 10 Bombs.
* The opening blast shatters the seals and opens 25 central spaces. The outer 34 spaces refill with coins. The three center columns refill with Suns and Water Drops. Cascading vertical fours form horizontal Rockets to reach the coin wings. Other levels retain their previous refill and Rocket rules.
* The [game model](../../../../Unity/Assets/HeartOfTheRain/M48/Runtime/ChapterTenRewardRound.cs) credits a coin once on removal. Each coin turns edge-on and follows an arc into the counter. Reduced motion keeps the coin face visible and omits the trail. The displayed count increases when the coin arrives.
* All 59 starting cells are occupied by scripted pieces. The game places selected starting powers in the center after the opening explosion. This placement is inferred because the supplied run used no starting items.

The [recorded inputs](../../../Evidence/MatchVillains237/Derived/Campaign401_500/PowerCombinations/Level500_A1_Win.json) show two adjacent horizontal Rockets after the first Bomb. The authored seed 520405 was selected to reproduce that pair and the 20-coin balance after tapping column 3, row 7 from the top. In the [focused check](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenRewardReview.cs), swapping the two Rockets gave a balance of 53, compared with 51 in the recording. Subsequent refills and cascades vary. The archived chapter clear uses a different first tap.

## First-clear settlement

The reference wallet went from 2,483 to 2,733 on claiming the 250-coin welcome gift, then to 3,444. The remaining 711 is consistent with the preview's 50 coins and 661 collected. The last readable counter showed 660 with a coin still in flight. The [evidence receipt](UnityReward.json) links the corresponding source images and hashes.

The local [win service](../../../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfile.cs) saves the round balance, regular first-clear award and progression together in the attempt receipt. In Unity 2022.3.62f3, the focused route earned 484 coins and the first-clear receipt recorded 534. Reopening the file-backed profile and repeating the settlement left its balance unchanged. Replaying a completed level paid zero. The chapter chest remains separate. These checks cover local campaign saves.

## Additional checks

The [managed probe](RewardProbe.cs) tested 250 rounds of 18 moves, including all 34 opening taps and 16 starting-item selections. Across 4,500 moves it checked 4,750 checkpoint restorations and sampled 504,222 counter values on the composed playback clock. The [results](RewardChecks.json) record the exact input and assembly hashes. The stand-alone .NET probe renders no frames.

Run these from the project root on F: after closing Unity. The Verify stage runs the chapter checks and writes a new isolated test profile.

```powershell
$review = 'Verification/Campaign/Chapter10'
./.venv/Scripts/python -B "$review/Reward/author_reward.py" --check
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run_review.ps1" -Stage Verify
./.venv/Scripts/python -B "$review/Reward/publish_reward.py"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/Reward/run_probe.ps1"
```
