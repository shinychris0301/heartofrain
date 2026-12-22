# Level 455 · Child impacts during the Blueprint reveal

**Before the correction, purple fragments appeared on top of the paper even though players could not see the Emerald sleeve breaking underneath.** In trial 78, compare [the original moment](Before/Trial78.png) with [the same moment after the change](After/Trial78-SameTime.png). The [first corrected fragments](After/Trial78.png) appear on the exposed sleeve.

The following clips show the real Unity GameplayScreen, sampled at 120 Hz and played at one fifth speed. The times in the table are relative to the start of the paper roll, measured on the game clock. The paper winds shut in 190 ms. The two rollers continue moving after the paper has gone.

| Trial | Before | After | First obstacle effect before → after |
| --- | --- | --- | --- |
| 78 · Emerald sleeve | [−9.8 ms](Before/Trial78.mp4) | [+190 ms](After/Trial78.mp4) | Chips at +27.6 → +227.6 ms |
| 33 · Lower right Camera | [+61.7 ms](Before/Trial33.mp4) | [+190 ms](After/Trial33.mp4) | Halo at +66.7 → +191.7 ms |

**Model.** The [before](Before/Model.csv) and [after](After/Model.csv) damage records are byte-identical. In both trials step 1 releases the sheet and step 2 applies the next power's damage. Trial 78 changes the Emerald sleeve from 2 to 1 without shortening the track. Trial 33 changes the Camera from 4 to 3 HP. Initial and settled fingerprints match between builds in each trial.

**Playback.** In the [original clock](Before/Clock.csv), trial 78 places the Emerald sleeve contact at 0.595953 s, just ahead of the roll at 0.605714 s. The [corrected clock](After/Clock.csv) places it at 0.795714 s. Trial 33 starts rolling at 2.300 s. Its Camera contact moves from 2.361666 to 2.490000 s. Each trace uses the clock relative to the last input. Rows follow callback order.

**Renderer.** In trial 78 the sleeve uses draw order 12, the paper uses 25 and 26, and the ten chips use 41. The first chip commands originally appeared at sample 15, with the track still hidden. The paper's last visible draw is sample 34. Chips now begin at sample 39. In trial 33 the [first Camera effect](Before/Trial33.png) was already below the moving edge, on an exposed part of the target. The [Seeker's own flash](After/Trial33-SameTime.png) remains at the same time. The [Camera halo and fragments](After/Trial33.png) now start at sample 35. Comparing all recorded commands gives zero samples where any paper and either corrected obstacle effect are drawn together.

## Capture method

The [Editor script](../../../../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenTrack455Review.cs) replays the archived swaps to the checkpoint before the final input. It enters GameplayScreen with that board, submits the last swap, observes playback events and reads the sampled draw buffer without changing it. It records visible commands with centers at x ≥ 2.8 tiles. In these runs Unity writes the queued screenshot at the end of the frame. The next poll records its draw buffer. The roller glints and first chip appearance show the one-sample offset. Each [before](Before/Capture.json) and [after](After/Capture.json) manifest includes both indices, hashes and the Unity log markers.

Use PowerShell in this folder with the Editor closed. [capture_track.ps1](capture_track.ps1) runs one Unity 2022.3.62f3 Editor, then [package_track.py](package_track.py) selects Before for the archived assembly hash and After for the current fix. [verify_track.py](verify_track.py) compares both sets and writes [Comparison.json](Comparison.json). The baseline assembly hash and trial inputs appear in [BeforeTracks.json](../BeforeTracks.json). Regenerating Before requires the original assembly's source revision.

```powershell
./capture_track.ps1
& ../../../../../../../.venv/Scripts/python -B ./package_track.py
& ../../../../../../../.venv/Scripts/python -B ./verify_track.py
```

[Original draw trace](Before/Draws.zip) · [Corrected draw trace](After/Draws.zip) · [Original samples](Before/Samples.csv) · [Corrected samples](After/Samples.csv)
