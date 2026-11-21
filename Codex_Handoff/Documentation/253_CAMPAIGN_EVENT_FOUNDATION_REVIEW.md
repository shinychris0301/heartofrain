# Review 253 — Configurable local campaign events

The app now has a reusable model/service foundation for campaign-win milestones and charge-to-ready events. An approved consumer can enroll a frozen event definition, display its progress, and claim reached tiers through the existing durable profile transaction. `PlayerProfileHost.CampaignEvents` exposes the service for the local-profile channel. Event configuration starts empty; this change adds no active event, page, schedule or reward defaults.

Each instance freezes its event ID, instance ID, configuration revision, eligibility, time window, claim grace, thresholds and grants. New first clears contribute once inside `ProfileService.Win`, together with the campaign settlement. Replays and wins settled before enrollment do not contribute. Enrollment is unavailable during a reserved or started attempt, and thresholds must fit the remaining 50-level first-clear campaign.

Tier receipts use stable event/instance/tier identities that exclude configuration revisions. A conflicting redefinition cannot reopen an instance or change its saved grants. Existing Daily Gift, Wellworks and Rain Cup services retain their behavior. Event rewards use the existing wallet/inventory grant path and cannot award story stars.

An unavailable optional event clock cannot discard a campaign win. The same commit retains a pending event contribution; recovery inside the open window records an explicit reconciliation observation. Recovery after the window keeps disputed progress uncredited for reconciliation. Rejected known-tier claims durably retain expiry observations, so rolling the clock back cannot make a denied expired claim eligible. Countdown polling has a read-only API; unchanged views avoid additional profile saves. These clocks remain local and untrusted.

## Source and integration

- [CampaignEventService.cs](../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/CampaignEventService.cs) contains definitions, instance validation, lifecycle views, enrollment and claims.
- [PlayerProfile.cs](../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfile.cs) adds the optional journal and atomic win contribution. Missing journals in older version-one local profiles load as empty.
- [PlayerProfileHost.cs](../../Unity/Assets/HeartOfTheRain/App/Profile/Runtime/PlayerProfileHost.cs) exposes the local service and existing clock.
- [CampaignEventVerification.cs](../../Unity/Assets/HeartOfTheRain/Verification/Editor/CampaignEventVerification.cs) is the native executable verifier. New asset metadata preserves stable GUIDs.
- [Final receipt](../../Verification/Evidence/EventFramework/Final.json) selects the timestamped source snapshot, [integration contract](../../Verification/Evidence/EventFramework/Revisions/20261109T182318Z/IntegrationContract.json), reports and exact reproduction commands.

## Validation

Unity 2022.3.62f3 passed 13,591 profile checks before these edits. The final isolated short E: workspace passed 137 event checks and 13,591 profile compatibility checks; both post-change processes exited zero. Tests cover duplicate settlement and claims, conflicting instance configuration, save failures, lost committed acknowledgments, CAS retries, file-backed cold restart, expiry/grace boundaries, denied-claim clock rollback, pending clock recovery, profile corruption, snapshot aliases and enrollment projection.

The first compatibility run from a longer isolated path failed when an existing fixture filename reached 260 characters. Its failed evidence remains separate; the same source passed from the shorter E: path. Prior verification receipts and the counterexamples that reproduced the two corrected review findings are retained. [Final validation](../../Verification/Evidence/EventFramework/Revisions/20261109T182318Z/Validation.json) binds the final source and reports.

## Remaining integration

An original event component still needs its approved presentation, definition, rewards and schedule. Automatic starting-board bonuses, paid entitlements, ranked events, authoritative online time and backend synchronization require their respective adapters and verification. The reference playthrough continues separately in [Review 237](237_MATCH_VILLAINS_RESEARCH.md). No event APK, Android event rendering, live provider transaction or online competition is claimed by this service verification.
