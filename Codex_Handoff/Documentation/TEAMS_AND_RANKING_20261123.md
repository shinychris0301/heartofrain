# Teams and Ranking: analysis and implementation, 23 November 2026

The owner selected team discovery, member management, help/activity, and connected rankings for this pass. Competitive events, new reward tables, and a visual redesign are separate work. The restored Review 384 presentation remains the visual baseline.

## What the comparison establishes

Match Villains gives teams an ongoing purpose beyond a directory. Good Job Games' own [App Store release history](https://apps.apple.com/us/app/match-villains/id6479752688) announces Team Mission, while its [Google Play listing](https://play.google.com/store/apps/details?id=com.goodjobgames.matchvillains) supplies the official game identity. These support investigating cooperation and competition; they do not establish an exact team capacity, promotion policy, weekly reset, or reward economy to copy. This review does not claim a fresh hands-on inspection of the competitor's current team screens.

For Golden Heart, the immediate problems are incomplete connections between existing services and their app controls. Adding more event artwork would leave those problems in place.

| Area | Finding before this pass | Engineering response |
| --- | --- | --- |
| Discovery | Literal name/code search and cursor paging exist. A full team can occupy a recommendation slot. | Filter available teams before paging, while retaining an explicit search's ability to find a full team. |
| Member management | The backend already implements leadership transfer, removal and unban. The app exposes transfer but no complete removal/unban flow. | Connect leader-only removal, confirmation and readmission controls to the existing durable operations. |
| Team activity | Team Info renders dashes for score and weekly helps. Its roster carries only names and roles. | Read current authoritative aggregates and per-member help counts through an additive summary endpoint. |
| Ranking | Local-economy builds hide standings because local clears never update server progression. Simply enabling them produces zero-score ties. | Permit browsing positive server-verified standings, explicitly exclude device-only progress, and keep personal participation deferred. |
| Life and mail rewards | Their claim endpoints credit the managed server wallet; release gameplay reads a different device wallet. | Prevent new claims that cannot reach the active wallet; keep entitlements and uncertain command identifiers intact. |
| Reconnection | The social Retry action cannot pass an uninitialized gateway after an offline launch. | Route the action through the existing guarded gateway initialization before refreshing authenticated views. |

## Authority and compatibility

The additive `GET /v1/teams/{team_id}/summary` response leaves existing team and directory contracts intact. It uses one server-time snapshot for the UTC week: Monday 00:00 inclusive through the following Monday exclusive. Helps count successful durable donations, not button taps, animation callbacks, claims, or client-submitted activity. Totals describe the current visible roster; departed, removed, inactive, or blocked members are excluded. Blocked or inactive request recipients are excluded too. This is a help counter, not proof of online presence.

Team scores retain the existing server rule: sum verified completed levels of visible active members who opted into rankings. The leader must also opt in for the aggregate score to be available. Private member scores remain unavailable. Outsiders can inspect public aggregates but receive neither the private roster nor membership tokens. The app does not display a device-only profile's zero server score as its campaign progress.

The app reads summaries only for the selected Team Info/details view, matches team and membership identifiers, and polls at a bounded interval. A backend without the optional summary route retains the existing unavailable-stat presentation. Summary reads do not change money, lives, inventory, gameplay attempts, or rewards.

Ranking views carry their own progress mode instead of sharing a mutable global flag. In device-progress mode, positive verified server rows can be browsed with an explanation that local progress is excluded. The zero-score tail is omitted, including its redundant More button. Original server offsets and shared rank values remain authoritative. Previously public managed profiles retain the ability to hide their existing server entry, while device progress cannot opt into scoring. Global/regional snapshot matching, opt-in, blocking, and server-economy self ranks remain in force. Decoder checks reject inconsistent ties, skipped places inside a page, and conflicting visible/pinned self entries.

## Weekly team standings

Match Villains' Team Mission illustrates the value of giving teammates a shared objective. Golden Heart now makes its existing life-assist activity visible as global and regional weekly standings. Team Info links directly to the weekly view. Its member roster sorts by helps, with the leader first when counts are tied. Rankings lets players choose weekly helps or lifetime level clears. Weekly rows show each team's badge, rank, visible member count, and help total. A ranked player's team is pinned when the viewport has room.

`GET /v1/team-leaderboards-weekly/{scope}` reads committed donations from the same weekly window as Team Info. The week runs from Monday 00:00 UTC to the next Monday 00:00 UTC. Only positive scores appear, and equal scores share a rank. The endpoint applies the existing team-leader ranking consent and regional preference. It respects account and block visibility for members and request recipients. It hides the staging QA team and grants no rewards. The Unity client validates scope, week, and scores, then expires the displayed week using elapsed time from the authenticated response.

Device-progress players can browse these standings and see their team's verified rank. Teams with a leader who has yet to opt into existing server rankings are ineligible. Receiving team-life and mail rewards into a device wallet, and submitting device-only personal progress, still require the work below.

The weekly pass passed 180 backend tests and 83 Unity checks over authenticated loopback HTTP. Unity also passed 511 Team Info and management checks, 187 ranking layout and rendering checks, 177 protocol checks, 1,005 ranking parity checks, 83 Teams alignment checks, and 93 navigation and action checks. Opening weekly standings preserves the selected region, and a region change between reads produces a Retry action. The layout checks include five languages and viewports as small as 320 × 480. Selected screenshots use test data. Backend changes and the Unity client are ready in source. Hosted deployment and Android verification are pending. [Team Info](../../Verification/Evidence/WeeklyTeamStandings/TeamInfo_en_390_Top.png) · [Weekly standings in English](../../Verification/Evidence/WeeklyTeamStandings/Weekly_Teams_en_393x852.png) · [Weekly standings on a narrow Russian layout](../../Verification/Evidence/WeeklyTeamStandings/Weekly_Teams_ru_320x568.png) · [HTTP verification](../../Verification/Evidence/WeeklyTeamStandings/TeamsSummary471_HTTP.json) · [Navigation checks](../../Verification/Evidence/WeeklyTeamStandings/FriendsAction115.json)

## Remaining work for personal ranking and usable team rewards

This pass does not upload a `completedLevels` integer or silently migrate the device wallet. Historical local attempts do not retain a complete trusted replay proof, and the current hosted gameplay verifier does not recognize all approved campaign/tutorial changes. Browsing standings does not close that gap.

A separate score-only verification path should capture new attempt transcripts, bind them to approved level/runtime hashes, validate them with the matching trusted replay worker, and settle a durable per-player/per-level proof once. Consumable and continuation entitlements used by a replay also need validation. The path must grant no duplicate wallet rewards, recover uploads after interruption, handle account changes explicitly, and distinguish older unproved progress from newly verified clears. Existing saved progress must remain playable.

Team life and mail rewards also need a defined delivery path into the active device profile or a separately verified account/wallet migration. Disabling a claim that would consume an invisible reward is a defect repair, not completed local reward delivery. No new help reward amount, season length, automatic leader replacement, closed-team application rule, or event prize is introduced here.

## Verification and delivery

Evidence for this pass is collected under `Verification/Evidence/TeamsRanking20261123/`. Baseline Unity 2022.3.62f3 compilation passed; Leaderboard parity passed 997 checks and Teams access alignment passed 82 checks. The broader baseline Teams diagnostics failed after 112 checks on existing glyph overflow and a fixed-canvas background assertion. That failure is retained and is not described as a passing suite.

Final targeted verification passes 154 backend tests; 485 native Teams, 83 Teams alignment, 997 Leaderboard parity, and 116 Ranking browsing checks; 104 strict ranking decoder checks using scripted transport; and 59 actual Unity HTTP checks against disposable loopback accounts. The evidence retains the failed HTTP fixture setup and earlier background-capture defect. [Results, changed-file inventory, and delivery state](../../Verification/Evidence/TeamsRanking20261123/Review.md) distinguish Python ASGI/SQLite tests, scripted native transport checks, actual Unity HTTP checks, offscreen UGUI captures, and Android/device checks.

Android IL2CPP/player compilation completed, but Gradle failed in the existing VK/Kotlin dependency chain; no APK or rollout is claimed. The evidence report also records the QA tool-preference restoration incident, recovered settings, later verified snapshot restoration, and the original raw-state uncertainty.
