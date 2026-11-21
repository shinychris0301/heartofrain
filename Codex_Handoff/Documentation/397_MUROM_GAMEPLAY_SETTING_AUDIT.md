# Gameplay setting and Murom narrative continuity (review 397)

## Finding

The feedback is supported by the active art. The gameplay backdrop reads as a generic European castle courtyard: pale masonry dominates, with large pointed arches, a slender steeple, broad stone paving and decorative street-lantern silhouettes. The supplied Chapter 1 illustration instead establishes timber houses, wooden gates/palisades, carved details, a well and a small domed church. Chapter 2 establishes an ornate wooden princely courtyard and the magical Golden Heart. This is a visual continuity mismatch; changing the palette alone does not resolve it.

The active full-app `M48/M48GameplayUIAssets.asset` binds `M47/Art/Gameplay_Backdrop_Blue389.png`, GUID `ee4de3d4faff4db7aff94c4492c4ef0c`. The isolated M47 UI asset uses the same image. Reviews 388–389 brightened and recolored the existing courtyard composition, preserving its architectural cues. The gameplay environment therefore did not receive the same setting change as the Murom manuscript, Home, loading art and chapter illustrations in review 369. The most recent Level 1 capture in `Review396/After_Gameplay.png` confirms that this background is present in the Android app.

## Narrative and historical reference

The active Journey catalog and Chapter 1/2 translations identify Murom, Prince Peter, his younger sister Princess Daria and Keeper Orel. Later catalog entries introduce Fevronia and the other current characters. The active opening chapters do not assign an exact year. The proper art brief is story-led medieval Murom fantasy; the supplied chapter artwork is the visual authority. It should not silently become a strict historical reconstruction.

The [Murom Museum's history](https://old.museum-murom.ru/istoriya-muroma-i-muromskogo-kraya) describes log-built domestic compounds, wooden fortifications and timber street surfaces in early medieval Murom. Its [current medieval-Murom exhibition](https://museum-murom.ru/visitors/affiche/sokrovishha-drevnego-muroma) places the city's cultural material alongside the Peter and Fevronia tradition. These support a wood-led environment reference; they do not establish an exact date for this fictional manuscript or justify copying later surviving buildings as a period reconstruction.

`02_PRODUCT_AND_STORY_BIBLE.md` still presented the discarded fourteenth-century Moscow/Ivan/Mila specification as current. This pass adds the current Murom authority and marks that earlier world, cast, chapter and long-arc material as a superseded archive. Serialized IDs such as `Avatar_Ivan` are compatibility identifiers and are not grounds for renaming assets or changing GUIDs.

## Items checked

The current cabinet uses wooden craft and glass rainlight vessels. The active `laser_3` resource is an ornamental magical lock/gate, and the safe is an ornate fantasy treasury door. Their internal names alone do not establish modern technology. The regular nature-themed tiles, the recently approved booster artwork and existing power-up rules do not need automatic replacement as part of this environment correction. A separate item-art review can identify individual silhouettes that need a more consistent craft treatment.

## Proposed first correction

Replace the gameplay background for Chapter 1 with a bright Murom village courtyard matching the supplied first-chapter art: log walls, modest carved timber surrounds, a wooden gate, a well or water channel at a side, birch/rowan foliage and restrained stonework. Keep clear blue daylight, pale cool reflected light and an uncluttered centre behind the board. Remove the dominant pointed stone arcade, steeple silhouette, estate-style lanterns and monumental paved plaza from this backdrop. Keep the portrait composition and board readability.

Treat this as one background component for design review. A Chapter 2 environment should later follow the supplied wooden princely-courtyard image; it must not imply that unprovided Levels 51–100 have become playable. Existing level masks, goals, tile spacing, effects, controls, progression and settlement rules need no change for a backdrop replacement.

## Work completed and limits

This pass traced active bindings, compared the supplied and runtime images, reviewed current catalog text and museum references, corrected the obsolete design guidance, and created `Verification/Evidence/GoldenHeart/Review397/Comparison.html`. No runtime asset or code was changed and no APK was built. The replacement gameplay backdrop remains pending visual design and Android rendering review, following the repository's component-by-component design process.

Implementation follow-up: review 398 replaces the shared gameplay backdrop and verifies the signed Android preview on LDPlayer. See 398_MUROM_GAMEPLAY_BACKDROP_REVIEW.md; this audit above records the earlier finding and proposed scope.
