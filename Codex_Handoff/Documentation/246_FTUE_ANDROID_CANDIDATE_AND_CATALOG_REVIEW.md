# Review 246 — FTUE Android candidate and catalog boundary

## Scope and artifact

The Review245 Chapter 1 balance changes were copied into an isolated Unity 6
snapshot at `.verification-cache/Review246/Candidate/Game`. The 15 active M47
level JSON files retained their `.meta` GUIDs. The current replay resource and
validator change were copied with them. The main Unity project, current RuStore
submission, and backend catalog were not rebuilt or modified by this step.

`Verification/Tools/Review246/build_gameplay_preview.py` produced
`Verification/Evidence/Review246/HeartOfTheRain_GameplayPreview299.apk` on E:.
It is signed with the existing release certificate, package
`com.heartoftherain.game`, versionName `0.9.133`, versionCode `299`, Android
min/target API 26/36, IL2CPP ARM64, and no development or sandbox flag. The
owned Unity build receipt reports zero errors and zero Unity build warnings;
`apksigner` verified certificate SHA-256
`7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d`.
This package is **an unpublished internal gameplay preview**. It uses the
production package and can expose live commerce/ads, so checkout/ad testing was
outside this pass. `Native.json` and `UnityBuild.log` are in the same evidence
folder. The signing password was read from the existing local DPAPI custody and
was not written to a report or command line. The selected Android frames are
grouped in `Verification/Evidence/Review246/Comparison.html`.
Gradle also printed nonfatal manifest-merger notices for the RuStore SDK's
source `package` attribute and intentionally unmatched removal/replacement
tags. The zero-warning figure above is Unity's build-report count, not a claim
that every Gradle informational warning has been eliminated.

## Android checks performed

- Installed the APK over LDPlayer's existing v281 user without clearing data.
  Its Home screen still showed Level 8 and the existing 300-coin balance after
  upgrade (`EmulatorHome.png`).
- Used a separate ephemeral Android user for clean first-run inspection. The
  prologue and three guided tutorial stages rendered in portrait. A real swipe
  made a three-tile match, a second real swipe created a Rocket, and tapping
  that Rocket cleared the tutorial crate. Captures are `EmulatorFresh3.png`
  through `EmulatorTutorial7.png`.
- Fresh Level 1 pre-level/HUD showed **22 crates and 30 moves** on a nine-column,
  nine-row board (`EmulatorLevel1Start.png`, `EmulatorLevel1Board.png`). Valid
  swipes, a Rocket/Bomb pair, Rainbow Orb, Seeker, and one Hammer action
  reduced the goal counter. The level cleared; Home advanced to Level 2 and
  awarded exactly 50 coins, 1,250 to 1,300 (`EmulatorLevel1Seeker3.png`).
- Level 2 pre-level/HUD showed **21 crates and 30 moves** in a distinct masked
  layout. A valid match changed the HUD to 29 moves and 19 crates and created
  a Rocket (`EmulatorLevel2Start.png`, `EmulatorLevel2Board.png`,
  `EmulatorLevel2AfterMove.png`). After force-stop/relaunch, Level 2 and the
  1,300-coin balance remained (`EmulatorRestart.png`).

This is one emulator play path through Level 1 and one move in Level 2. The
Review245 Unity 2022 model/solver results cover all 15 changed levels and 50
board definitions, but do not substitute for a 15-level human Android run or a
physical-device check. No real phone was connected in this pass. The existing
emulator user's v281 progress was preserved; the temporary user was used for
first-run testing.
The temporary user was removed after testing, Android returned to user 0, and
the Level 8/300-coin Home screen was recaptured as `EmulatorOwnerRestored.png`.
Eight superseded screenshots remain in this evidence folder: automatic approval
review rejected their deletion command with `blocked by policy`.

## Catalog rollout finding

`Verification/Tools/Review246/catalog_preflight.py` validates the checked-in
server catalog, the prior nine-column draft, and the new FTUE draft against
their actual level JSON bytes. Its report is
`Verification/Evidence/Review246/CatalogPreflight.json`.

The checked-in `Backend/config/levels.json` differs from the new candidate on
**35 levels**: new FTUE Levels 1–15 and earlier nine-column geometry changes
on Levels 21–30 and 41–50. This is a static comparison only; it did not read the
VPS database or approved replay-worker bundle. Direct-wallet production play
is local, but server-verified attempts still pin catalog hashes and replay
worker files. Replacing the active catalog in place would strand historical or
in-progress attempts.

Before enabling connected gameplay with this balance, prepare a separately
approved replay bundle for the new level hashes, persist each attempt's worker
and level version atomically, prove historical bindings from operator records,
then run the owned versioned preflight against a copy of the real database.
Keep both worker versions available until old attempts settle; activate the new
catalog only after staging checks and a rollback rehearsal. The existing
`staging_versioned_replay117.py` describes groundwork but is explicitly not
wired to the live API or a historical migration. This pass does not activate
that code or modify the VPS.

## Remaining acceptance work

1. Play Levels 2–15 on Android with elapsed time, failures, no-move shuffles,
   obstacle progression, and power/booster observations; repeat on a physical
   portrait phone when one is connected. Compare first-15-minute completion
   and failure rates with real players rather than interpreting solver wins as
   player difficulty.
2. Verify upgrade recovery from an **active old attempt** on a controlled test
   profile. The v281 to v299 emulator check covered an idle Home profile only.
3. Complete the server catalog/replay-worker versioned cutover if server-owned
   gameplay is to use these 35 changed definitions. Do not upload v299 as a
   RuStore release candidate until these gates and release review pass.
