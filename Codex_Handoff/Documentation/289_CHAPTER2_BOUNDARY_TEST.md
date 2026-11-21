# Chapter 2 boundary check (11 November 2026)

Requested behavior: clearing Level 50 completes Chapter 1, makes Level 51 playable, changes Home to Chapter 2 art, and keeps that art throughout Levels 51–100.

## Results

| Check | Result | Evidence |
| --- | --- | --- |
| Level 50 first clear settles once and marks Chapter 1 complete | Pass in native Unity model | `Verification/Evidence/Review289/ChapterBoundaryMain.json` (77 checks); prior signed LDPlayer fixture in Review287 |
| Home shows Level 51 and Chapter 2 chamber art after saved 50/50 progress | Pass for the completed-chapter fixture | `Verification/Evidence/Review287/LDPlayer312_Chapter2Home.png` |
| Level 51 can start | **Fail** | The Unity board catalog and backend catalog each contain exactly 50 levels. The profile reservation rule rejects 51, and the installed version opens the “Chapter Complete / A new version will be released soon” notice (`Verification/Evidence/Review287/LDPlayer312_ChapterNotice.png`). |
| Chapter 2 art persists for all 50 Chapter 2 progress values | Pass in a simulated Home state | The expanded native check set Chapter 2 progress to every value from 0 through 49 and verified the same bound background sprite each time. |
| Chapter 2 art persists through 50 real saved Level 51–100 clears and restarts | **Untestable in this build** | No Level 51–100 boards exist, and the durable profile caps completed progress and attempts at Level 50. |

The native check was run in Unity 2022.3.62f3 against the main project. It reports `PASS_CAMPAIGN_FRONTIER284`, 77 checks, no error. LDPlayer currently has the signed `0.9.145` / code `312` build installed. The prior completed-chapter fixture was restored to the emulator's original Level 8 profile after capture; this check did not change player data. No physical phone was connected for this test.

## Work needed for the requested playable Chapter 2

Author and review 50 distinct Level 51–100 boards, with objectives and graphics; extend the Unity and backend catalogs and their versioned replay authority; expand profile and attempt validation without weakening saved-history checks; update chapter progress/notice routing; then run real Level 50→51 and Level 100 boundary tests on an isolated profile and Android build. Do not make Level 51 appear playable by reusing Level 50. The current signed build remains a 50-level release and should retain its frontier notice until Chapter 2 content is ready.
