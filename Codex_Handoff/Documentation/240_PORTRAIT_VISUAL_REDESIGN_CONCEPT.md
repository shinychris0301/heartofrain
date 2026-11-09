# Portrait visual redesign — concept R1

8 November 2026. This is a new visual direction for Heart of the Rain before paid marketing. The original story text, named characters, level progression, purchases and reward rules remain the product baseline. The signed `HeartOfTheRain_DirectLive297.apk` RuStore update was built from the pre-concept release snapshot; this visual direction is not included in that APK.

## Concept

**The village after rain.** The first screen opens on a sunlit riverside rainwell and a small golden heart, with carved timber and white stone drawn from Slavic village craft. The art uses clear daylight and breathing room instead of the previous lantern-heavy night composition. Quiet teal fields keep long lists legible; ivory cards, deep blue-green ink and a little warm brass establish hierarchy. Woven motifs appear only as narrow trim, not as texture behind text. The first fifteen minutes should feel welcoming, while later chapters can move toward darker weather as the original story requires.

The concept is portrait-only. Android and iOS already enforce `ScreenOrientation.Portrait`, disable landscape autorotation, and the Android build guard checks the generated activity. All new production art for this direction is vertical. The old horizontal illustrations remain in source history but are not the target design.

| Role | Color | Use |
| --- | --- | --- |
| Paper | `#FFF9ED` | cards and modal bodies |
| Sky | `#8AD1EE` | open background and highlights |
| River teal | `#087C91` | main actions and calm page field |
| Deep ink | `#14394B` | body text and focus outlines |
| Soft brass | `#C69245` | thin edges, progress and earned rewards |
| Rowan | `#B9504C` | rare warnings and story accents |

## Screen composition

- **Home:** new portrait rainwell illustration, compact ivory resource bar, two-column event cards, one unmistakable Start Level action, and a restrained five-item dock. The well and golden heart remain visible between the controls. Avoid animated wallpaper behind buttons.
- **Gameplay:** retain the 9-column, 9–11-row rules and board masks. Use light ivory board framing and separated dark-ink objective counts. Tile silhouettes and obstacle states must remain recognizable at 360 × 640; actual tile and booster art requires its own production asset pass.
- **Shop, Rankings, Teams, Journey:** share the new quiet riverside background. Use the same title position, ivory card surfaces, teal action hierarchy and one small brass edge treatment. Loading/error states must use the same surfaces as normal content.
- **Characters:** Dariya begins with a newly drawn russet-haired, softer-featured portrait and practical embroidered cloak. Character identity must remain stable across profile, no-moves, story and celebration art; the new portrait is an initial asset, not a claim that every animation atlas is revised.

The interactive [portrait concept](../../Verification/Evidence/Visual240/Concept.html) shows Home, Game, Shop, Journey, Rankings, Teams, Events and Character hierarchy at 360 × 640. Browser captures of each view are in `Verification/Evidence/Visual240`. They are HTML/CSS concept art, **not** Unity or device captures. Ranking/team values are layout placeholders only, and narrative text still comes from the existing story catalog.

## Unity implementation started

New versioned image assets are bound without overwriting the original files or their GUIDs:

- `App/Home/Art/Home_Riverside_R1.png` → `HomePageAssets.chapterBackground` and the portrait Chapter 1 Home image.
- `App/TeamsAccess/Art/Page_Riverside_R1.png` → shared `TA_Background` bindings used by Shop, Rankings, Teams and Journey.
- `App/Profile/Art/Avatar_Dariya_Riverside_R1.png` → selectable Dariya profile portrait.

These are the **art foundation**. Existing R4 Home chrome, buttons and dock still render until their new components are implemented. Do not call the app's entire design replaced, or publish the current asset pass, until those components and all character states are coherent. Do not copy the landscape Home composition into the new design.

## Next implementation and acceptance work

1. Replace Home resource bar, event cards, Start Level treatment and dock with reusable portrait UI components using the tokens above. Preserve actions and tap bounds. Capture Unity and Android at 360 × 640, 390 × 844 and the realme's 720 × 1600.
2. Apply the shared card/button/header components to Shop, Rankings, Teams, Journey, events and all modal states. Test long Russian strings, safe areas, scroll-to-bottom, and light/dark contrast on a physical screen.
3. Redraw all Dariya presentations and other named female character states coherently, including the no-moves and celebration atlases; do not mix new portrait with old animation without an explicit transition plan.
4. Rework gameplay board chrome, tile/obstacle readability and power-up effects as a separate visual pass while preserving approved mechanics. Run all level masks and animations on Android.
5. Expand audio with distinct menu, active-play and reward themes; crossfade at state changes and retain separate music/SFX settings. Smooth the first-15-minute difficulty with measured playtest completion, failure, retention and time-to-first-reward data before changing later levels.

**Marketing gate:** no paid acquisition until the complete visual pass, audio variety and early difficulty pass have real-device evidence and a fresh-player playtest review. This file does not assert those gates are complete.

## Image generation record

Built-in imagegen was used for three *new* assets, without source-image references: (1) a vertical sunlit Slavic-inspired riverside rainwell Home scene with quiet control zones; (2) a vertical sunlit river/birch shared page field with a quiet teal center; (3) a square Dariya portrait with russet braid, soft features, linen and restrained woven trim. The generated files were copied into the Unity project as the versioned paths above. Earlier daylight edits of the old composition were discarded when the owner requested a new design.
