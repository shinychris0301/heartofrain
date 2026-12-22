# Seeker campaign replay checks

[Final winning routes](VerifiedRoutes.zip) | [Verified counts and Level 455 results](VerifiedSummary.json) | [Original command comparison](Summary.json) | [Individual attempts](Comparisons.csv)

## Managed-host results

A .NET 10 console host loaded the Unity-compiled M46/M48 board model. These checks cover gameplay state and legal clears. The search can inspect future refills. It does not measure human difficulty, animation, input timing, or device behavior. The separate [Unity Editor replay](../UnityCampaign.json) passed all 500 main paths with 6,764 inputs, 3,661 Seeker activations and 8,187 flights. The [Unity retry check](../UnityRetries.json) also verified all 700 additional paths.

- The original archive comparison used the same 1,206 command sequences and 500 definitions for both assemblies. Old Level 50 sequences are frozen in [Original50.json](Original50.json) so the QA fixture repair cannot hide divergence.
- Every starting board matched. All 372 first changes to the board state occurred during Seeker turns. 16 further runs changed power plan data without changing any recorded board state. The updated model accepted 15,086 actions without model or checkpoint exceptions.
- Repeating the original coordinates yielded 764 wins after the targeting change, versus 1,010 beforehand. Once a Seeker changes the board, the next old input can be invalid. A stale input sequence alone does not establish a gameplay failure.
- The replacement set has 1,200 verified wins covering all 500 stages. The main paths used 6,760 charged moves, four free tutorial actions, 1,531 power-up combinations and 3,661 Seeker activations.
- The search reuses legal inputs from earlier passes. When those fail, it branches from a legal prefix or the opening. Level 431 on retry seed 431109 needed extra search favoring power-up pairs after the tenth input. Each solution was replayed from the start, checked against every fingerprint, and restored from a checkpoint after every accepted action. Only existing tutorial actions are used on levels with free opening lessons.
- Level 455 cleared in 14 moves from seed 455037, 14 moves from seed 455109, 10 moves from seed 455173.
- The live first-chapter QA check passed all 50 openings and the five required replays. The connected Level 50 route uses 22 actions with two moves left. The older standalone Level 50 record in `Campaign_Replays.json` already failed before this change. Editor and connected checks override it.
- Original evidence archives were preserved. These routes can be replayed independently of the original evidence. The original Chapter 10 script still extracts its historical Unity archives.

## Reproduction on F:

Run PowerShell from the repository root with .NET 10 and the project Python environment. The comparison needs the original assembly identified by [Summary.json](Summary.json). A private frozen copy under the route cache is used by default. Supply `-Assembly` to select an equivalent local file.

```powershell
$routes = 'Verification/Campaign/SeekerReview/Routes'
$cache = '.verification-cache/SeekerReview/Routes'
& "$routes/run.ps1" -Baseline
& "$routes/run.ps1"
& ./.venv/Scripts/python -B "$routes/compare.py"
Expand-Archive "$routes/VerifiedRoutes.zip" -DestinationPath "$cache/Published" -Force
& "$routes/solutions.ps1" -VerifyOnly -Prior "$cache/Published" -Retries
```

The current run and archive verification can be used without the baseline. Timed search can find different paths. The included archive fixes the exact coordinates and hashes used for this report. For a fresh search use `solutions.ps1` without `-VerifyOnly`. The time budget in `-Milliseconds` is per incomplete route. Use `-Levels 94,221` for selected levels and `-Retries` to include the configured retries for levels 151–500. An incomplete search returns code 2. Run the full selection again after additional searches, then use `pack.py` to export a complete set. Runtime, solver, script, level and route SHA-256 values are in the archive manifest.

For the 500 main paths, 452 use the current default seed. The other 48 use the archived seeds of 45 early Android traces and levels 57, 123 and 124. Early Android traces include unsigned seeds represented in JSON as signed 32-bit integers. Reinterpret their bits as unsigned for `BoardModel`. The archive contains no paid boosters or modified level definitions.
