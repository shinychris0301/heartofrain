# Codex instructions — Heart of the Rain

Scope: the extracted Heart_of_the_Rain project and its documentation.

- Read Codex_Handoff/Documentation/00_START_HERE.md and 01_STATUS_AND_DECISIONS.md before editing. Runtime baseline is M67R4; engine is Unity2022.3.62f3.
- Preserve approved artwork, palette, asset GUIDs, existing level masks and gameplay semantics unless the task explicitly changes them. No broad redesign or automatic engine/SDK upgrade.
- Gameplay is 2D with depth effects. Do not introduce a runtime3D board. Japanese is excluded. Rocket and Bomb remain separate. Swapping two adjacent Golden Seekers launches five Golden Seekers.
- Verify the active namespace/caller: live board code is M46, with M48 partials; earlier planners coexist. Current app win flow is HomeLevelFlow plus M67 celebrations, not the old M66 result modal.
- Treat Shop, Leaderboard, Teams and event timers as demo data until services are implemented. Do not claim purchases/social/backend work because a page renders.
- First establish native compile/device baseline, durable profile, unified attempt settlement and persistent inventory. See implementation backlog for acceptance criteria.
- Keep mutations and rewards in model/services, not animation callbacks. Use durable idempotency for purchases, attempts and claims. Never commit credentials or payment tokens to source/docs/logs.
- Use narrow diffs; preserve .meta files. Add meaningful tests for state/transaction bugs and native evidence for rendering fixes. Do not label fake-host/source checks as Unity/device tests.
- Report changed files, behavior, tests and material remaining limitations. Update current docs when a documented gap is actually closed.
- Future design changes are reviewed with the user one page/component at a time. Continue defined engineering work without inventing unresolved art/mechanic choices.
- Present each finalized gameplay level draft with an opening screenshot from the real Unity GameplayScreen. Follow the capture instructions in Verification/Campaign/Chapter2Draft/README.md for Chapter 2 drafts.
- From 16 December 2026, use F: for project source, build workspaces, generated caches, logs and APKs. The existing release signing wrapper may read its DPAPI-protected keystore and password from the Windows user profile on C:, as the owner explicitly allowed. Do not place a Unity project, build output or APK on C:; use F: temporary and Gradle paths for signed builds. Use the project at F:\Projects\Heart_of_the_Rain. Keep prior copies on C: and E: out of all new builds.
- An Android build's Unity Gradle export (`BuildNNN/GeneratedGradle`, `<run>/Gradle`; 1–5.5 GB each) is an intermediate. Once a build script has copied out and hashed the APK, it deletes that export. Exception: a per-level build may keep its export while the next level's packaging reuses it as a closed cache, and only the latest such export is kept. APKs, logs and evidence stay. On 26 November 2026, leftover exports filled E: twice in one day.
- Regular gameplay uses only Leaf (1), Heart (2), Sun (4), and Water Drop (5). Lantern (0) and Amethyst (3) regular-tile IDs are reserved for historical data migration; do not reintroduce them into active levels or visual bindings. Preserve obstacle color variants independently.
- Preserve all MatchVillains reference materials during workspace cleanup, including original footage, screenshots, layout ledgers and reference caches wherever they are stored.
