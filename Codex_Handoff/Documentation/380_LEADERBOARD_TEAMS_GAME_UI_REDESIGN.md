# Review 380 — Leaderboard and Teams game UI redo

**Superseded design direction:** the owner found the Review 380 palette too dark, the list gaps too wide, and the avatars too large. The current interactive files in `Visual380` have been refined per [Review 381](381_BRIGHT_LEADERBOARD_TEAMS_REFINEMENT.md); the details below describe the earlier iteration and its art provenance.

## Scope

The owner rejected the flat, website-like Review 379 concept. This replacement changes the **Leaderboard and Teams content surfaces only**. The existing illustrated village background, page header/title, and shared bottom navigation are shown unchanged. The withdrawn Journey concept stays withdrawn. No Unity runtime layout or player data was modified in this review; the design is ready for owner review before implementation, in line with `AGENTS.md`'s page/component review rule.

## Root cause in Review 379

Its plain CSS cards, form-like search field, and thin underline tabs had little material depth and did not read as part of the game. The actual app and recorded [Match Villains ranking screen](../../Verification/Evidence/MatchVillains237/Windows/Screens/20261108T181914_598484900_Checkpoint010_Leaderboard_Players_after.png) use stronger layer hierarchy, prominent selected controls, character imagery, and compact results. The reference informed hierarchy only; its artwork and characters were not copied. The stored Match Villains Teams capture is an unlock gate, not a chat layout, so the Teams treatment follows the existing game features and the owner's chat direction.

## New reviewable design

- [Interactive two-size concept](../../Verification/Evidence/Visual380/LeaderboardTeamsGameConcept.html) and [before/after comparison](../../Verification/Evidence/Visual380/Comparison.html).
- Leaderboard: raised enamel category controls, a separate world selector, illustrated medal and avatar rows, readable level/score groups, and an empty state without an unavailable personal-rank panel. Results are sample text only.
- Teams discovery: crest-led identity panel, carved search field, compact team rows, distinct Create action, and a secondary invitation route. There is no Teams page tab strip.
- Teams member: compact identity panel, message bubbles, life request, and a persistent composer. More messages scroll inside the content area above the composer.
- The generated surfaces have no baked-in lettering. All names, scores, button labels, and messages remain live text for localization and actual service data.

## Artwork and prompt provenance

The built-in `imagegen` tool created three transparent, text-free concept sprites under [Art](../../Verification/Evidence/Visual380/Art): `LeaderboardRow_R1.png`, `SelectedTab_R1.png`, and `ChatBubble_R1.png`. Their final prompt set requested (1) a reusable ivory parchment leaderboard panel with birch-leaf corners, blue enamel lower edge and thin warm-gold trim, (2) a raised peacock-blue enamel selected tab with turquoise highlight and antique-gold fillet, and (3) an ivory storybook team-chat bubble with blue/gold edge and a lower-left tail. Each prompt specified no text, glyphs, logos, characters, or background, with transparent surroundings. These are original concept surfaces; no Match Villains assets were imported. Existing portrait, crest, medal, header, background, and dock images are referenced directly from the project or captured app evidence.

For Unity implementation, import approved surfaces with `.meta` files, use 9-slice borders for panels, and keep TMP text separate. Do not stretch the complete raster across unrelated aspect ratios. Preserve current background/header/dock assets and live ranking/chat behavior. Check 360×640 and 390×844 portrait layouts, dynamic names, Russian/English wrapping, team message scroll, and unavailable-rank hiding in an Android build after approval.

## Verification and limits

Edge rendered and inspected eight browser previews: populated/empty Leaderboard and discovery/member Teams at 360×640 and 390×844. Representative captures: [populated Leaderboard](../../Verification/Evidence/Visual380/LeaderboardRows_360x640.png), [empty Leaderboard](../../Verification/Evidence/Visual380/LeaderboardEmpty_360x640.png), [Teams discovery](../../Verification/Evidence/Visual380/TeamsDiscovery_360x640.png), and [Teams chat](../../Verification/Evidence/Visual380/TeamsMember_360x640.png). The narrow chat layout was adjusted so the life request sits above the composer. These are browser concepts, not Unity compilation or device tests. Review 379 remains as historical evidence and is superseded by this design.
