# Gold double-door vaults

[Open the visual review](Gallery.html) to compare the twelve corrected levels and inspect seven control levels. Each image links to its full 720 × 1600 opening from Unity’s GameplayScreen.

The review walks the live catalog through level 300 and finds 23 vaults on 19 boards. It checks each device’s rendered bounds against its occupied model cells, including adjacent independent doors on levels 135, 205, 250 and 295. The closed-door checks sample 30 locations in the original painting, covering the corners, hinges, handles, rail pins and bottom medallion. They measure texel scale along both axes from the actual SpriteRenderer strips or the triangles in the hinged MeshRenderers. For every closed vault, the test checks that the centered panel displays the required tile and quantity at the approved proportions.

The level 260 sequence replays the standard retained campaign inputs. Its visible quota reaches five on turn 3 and one on turn 6. The underlying payload becomes visible on turn 15. The gallery includes all three full frames and matching crops.

The [two-vault sequence](Gallery.html#quota) follows the actual inputs on levels 135, 205, 250 and 295. Both requirements are checked against the contact times during each move. Level 250 opens its first vault first. Level 295 opens its second vault first. Both surviving requirements are checked again after restoring the earned checkpoint.

The current level 295 route includes the Orb + Rocket timing correction. Its right vault opens on turn 6 and its left vault opens on turn 10. The regression pass checked the two quotas through 696 rendered frames. [Current level 295 playback](../PlayerPass151_300/Regression/Vault295.json)

## Reproduce the review

Run the capture entry point against a closed Unity 2022.3.62f3 project with graphics enabled. The script extracts the retained level 260 replay. It saves native PNGs, a per-level geometry report, level definition hashes and a Unity log under the requested E: output directory.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/VaultFootprints/capture.ps1 -Output E:/HOTR_BuildTemp/VaultFootprints/Recheck
```

The preserved pre-fix openings and their source hashes are in [Before](Before). Rebuild the comparison and verify its reports from the repository root.

```powershell
.venv/Scripts/python Verification/Campaign/VaultFootprints/publish.py E:/HOTR_BuildTemp/VaultFootprints/Recheck Verification/Campaign/VaultFootprints/Before
.venv/Scripts/python Verification/Campaign/VaultFootprints/publish.py E:/HOTR_BuildTemp/VaultFootprints/Recheck Verification/Campaign/VaultFootprints/Before --check
```

The hinged door playback checks cover levels 15, 20 and 55 through their actual payload releases. The standard Chapter 5 GameplayScreen opening verifier also passed on levels 205, 225 and 250, including both vaults on 205 and 250. [Hinged door frames and measurements](Hinged/README.md) · [Chapter 5 opening regression log](<E:/HOTR_BuildTemp/VaultFootprints/C5OpeningRegression/Unity.log>)

[Native measurements](Verification.json) · [Unity log](Unity.log)
