# Review 157 — navigation, ranking and Teams alignment

3 November 2026. The request was to lower the main navigation icons slightly, suppress the personal rank card until a rank exists, and center the Teams search placeholder while checking team-card text.

## Changes

- `MainNavigationLayout` moves the five icon images down by three layout units in the standard dock and by three percent of the compact plate height in the compact dock. The painted bar, selected plate, labels and touch columns retain their previous bounds.
- The live R3 leaderboard and compact fallback now reserve and draw the pinned player or team card only when the matching server snapshot includes a self entry with a positive rank. The legacy Editor leaderboard also releases the unused pinned-card space. The ranking rows and regional scope remain driven by the existing data adapter.
- The live Teams renderer uses `MiddleLeft` for single-line input text and placeholders. Multi-line message and description fields retain their top alignment. The directory name, count and type labels were checked against their cream-panel bounds and native text metrics.

## Verification

- Unity 6000.3.27f1 Editor: R3 leaderboard verification passed **931 checks**, including rank-absent player/team cases, tab-caption centering and text-fit checks at 360×640 and 390×844. The updated Editor captures include unranked Players states.
- Unity Editor: shared navigation verification passed **6,453 checks** over 70 cases, including safe-area containment, glyph separation, click routes and unchanged touch bounds. Focused Teams alignment and component checks passed **79 checks** with no HTTP requests.
- Signed Android sandbox **0.9.169**, version code 169: built with zero compiler errors and three existing vendor dummy-client warnings, then installed on LDPlayer. Home, unranked Players and Teams search were captured at a temporary 390×844 emulator override; the original 1600×900 size and density were restored. The Android log excerpt had no fatal or Unity null-reference exception. See [comparison](../../Verification/Evidence/Review157/Comparison.html).

The LDPlayer instance could not reach the staging social service, so its Android captures show the honest unavailable state. Its landscape host also letterboxed the temporarily overridden portrait display; these captures do not establish full-screen behavior on a physical phone. The populated ranking and team cards are verified in Unity Editor fixtures; a live account/device visual pass remains open. The broader historic Teams suite passed its action and 134 of 135 layout cases but failed an unrelated R4 background-corner capture assertion at a 720×1600 tablet fixture; the focused alignment run passed separately. The connected realme's saved Continue attempt was left untouched.
