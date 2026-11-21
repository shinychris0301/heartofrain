# Review 414 — Level 8 mixed crate and flower-bed review

16 November 2026. Owner approved Level 7 and requested the next test APK on the phone. Stop at Level 8 for review; Level 9 has not started.

Level 8 matches the recorded full 9-column × 10-row layout: 34 moves, 20 anchored two-stage crates in columns 0–1, 40 one-hit beds in columns 2–5, and 30 gem/power slots in columns 6–8. Carried the approved connected grass-green artwork, icon and falling leaf effect into this level. Existing approved crate artwork, damage stages, strap/wood fragments and gameplay rules remain.

Corrected 25 of the 27 visible ordinary colors transcribed from the hash-verified reference opening. The other two already matched. Three cells are hidden by selected starter powers in that recording; their existing underlying gem colors remain unchanged for normal starts. The exact pre-change Level 8 JSON is retained in Resources/HOTR_LegacyLevels414 and is resolved by the existing saved-definition mechanism. Asset GUIDs, geometry, move budget, goals, mechanics and economy are preserved.

The reference recording is a three-selected-starter run, not an ordinary no-starter opening. Its Bomb/TNT at (7,6), Orb at (7,2) and vertical Rocket at (6,1) are reconstructed only in a separate review checkpoint. Nothing grants these powers automatically in the authored level or manual test app. Production starting-power placement is not certified by that fixture.

Validation:

- Native Unity 2022.3.62f3: PASS_LEVEL8_NATIVE414, 2,029 checks. These include 1,230 production-shader GPU shared-edge samples, green coverage restricted to the four bed columns, observed colors, fixed obstacles, rejected swaps, both crate damage stages, row-power contacts, exact checkpoints and a default-seed full clear.
- Controlled first row-rocket contacts remove four crossed one-hit beds and strip two crate reinforcements without decrementing the crate goal; final-hit fixtures remove two crate bodies and debit two targets.
- Saved-definition regression: PASS_VERSIONED_LEVEL117, 765 checks over 50 model/profile bindings. This is saved-attempt compatibility coverage, not device playthrough of all fifty levels.
- Dedicated LDPlayer instance 3: PASS_LEVEL8_DEVICE414 over 4,345 sampled frames. A fresh ordinary Android OS swipe leaves 33 moves / 20 crates / 38 beds. A separate actual Android tap on the controlled reference checkpoint leaves 33 / 20 / 33. Explicitly resets again for the ordinary 22-action checked-handler route at normal playback speed.
- The ordinary route clears all 20 crates and 40 beds with 12 moves remaining, counts exactly 20 reinforcement losses and 20 final crate removals, and fills all ninety cells at completion. Up to five temporary vacancies occurred below fixed obstacles; no out-of-mask pieces were accepted.
- Android errors/exceptions, forbidden regular tiles, old flower sprites, connected-mesh mismatches, overdue bodies, obstacle movement and goal/HUD mismatches are all zero. Reinforced/plain crate bodies, strap fragments, wood fragments and green leaf fragments were observed. Retry restores 34 / 20 / 40 and the matching bed icon.
- The final-clear screenshot is deliberately allowed to complete before automatic retry; it visibly shows 12 moves and both objectives checked.

Physical realme: after the owner confirmed readiness, PASS_LEVEL8_DEVICE414 over 4,538 sampled frames. The ordinary Android swipe, separate controlled reference tap, 22-action handler clear at normal playback speed, reinforced/plain stages, strap/wood/leaf effects, live HUD counters and retry all pass with zero runtime errors/exceptions, forbidden tiles, old flower sprites, mesh/retirement/HUD violations or obstacle motion. All 22 per-action move, target and crate-stage counters match LDPlayer (Phone/CounterComparison.json). Actual phone Opening, Final and retry frames were inspected. The fixture still shows the documented reference cascade difference; no complete parity claim. The newest com.heartoftherain.review414 preview remains on realme in manual mode, with no automatic input or timeout, ready for owner play. Main app/profile remain untouched.

Final APK: E:\HOTR_BuildTemp\Review414\GoldenHeart_GameplayReview414A.apk. Version 0.9.170-review414 / code 1, separate development/debug certificate for review; not a RuStore release artifact. Zero build errors/warnings. SHA-256: 753726b7f17ab936e2b93ef804db1944b2e7df0776087d7bf283cede1daa9b10. BuildA/SourceReceipt.json confirms the changed source/clone files match. Build wrapper restored production guards and settings. All project/build/cache/log/APK work stayed on E:.

The owner-approved Level 7 phone preview and completed Level 8 emulator probe were uninstalled after verification. The newest manual Level 8 phone APK remains. Main production app/profile (0.9.170 / code 337), hosted catalog and default emulator instance 0 were not changed.

Reference discrepancies remain explicit: the recorded first TNT removes ten beds, versus seven locally; its next recorded swap is rejected locally after the differing settled state. Exact refill/cascade policy is not established. The approved project crate uses a diagonal reinforcement whereas the reference has horizontal bands. Forced tutorial/tool-lock and starter-placement parity remain open. The deterministic local clear is not human difficulty certification or proof of complete reference parity.

Changed production files: M47/Data/Levels/C01_L008.json (observed colors only), M47/Runtime/ConnectedGrassBed413.cs (enable approved artwork for Levels 7 and 8), App/Profile/Runtime/VersionedLevel117.cs (exact prior lookup), and the new legacy JSON/resource metadata. The prior native renderer test's unreviewed boundary moves to Level 9. New LevelEightMixed414Verification, build/device tools and curated evidence accompany this review.

Evidence: Verification/Evidence/GoldenHeart/Review414/Comparison.html, NativeChecks.json, ObservedOpeningColors.json, SavedVersions/VersionedLevels117.json, LDPlayer/DeviceChecks.json, Phone/DeviceChecks.json, Phone/CounterComparison.json, PhoneInstall.json, BuildA/BuildReceipt.json and Cleanup.json.
Post-test manual snapshot: 15 owner-controlled actions, 19 moves, two crates and no beds remaining, with zero reported errors/exceptions. This ongoing manual attempt was left running; check its current state before the next device update.
