# Chapter 2 reference obstacle artwork

## Current Knight and Sword Rack designs

26 November 2026. The Knight, both Sword Rack states and the collectible sword use the patinated teal, walnut, aged brass, leaf and raindrop details from the approved Syrup Bottle. The Knight's slotted visor reads at one cell. The paired cabinet doors carry a crossed-sword relief. Removing the doors exposes two empty shelves so the game can draw each remaining sword separately. All four textures retain their Unity resource names, sprite import settings and asset GUIDs. The current manifest includes the artwork selected in the earlier Pumpkin, Camera and Syrup Bottle reviews. [Current texture measurements](ArtManifest.json) · [Pumpkin review](../Chapter2Draft/Level061DeviceReview/README.md) · [Camera review](../Chapter2Draft/Level070DeviceReview/README.md) · [Bottle review](../Chapter2Draft/Level072DeviceReview/ClusteredPlacementReview/SyrupFinishReview/README.md)

The built-in ImageGen tool generated four transparent sprites. For the Knight, closed rack and sword, the first image was the prior sprite and the second was the approved Syrup Bottle. The final Knight used its first redesign as the edit target. The open rack used the redesigned closed rack as its edit target. All source PNGs were copied directly from the tool output.

<details><summary>Generation prompts for the current artwork</summary>

**Knight**

> Asset type: original transparent 2D game sprite, garden knight helmet blocker for Heart of the Rain. Image one is the old helmet only for the outline and square one-cell alignment. Image two is the app's approved bottle, reference for painterly materials, botanical brass forms and warm light. Redesign image one as a charming rain-garden knight helmet of weathered deep peacock-teal enamel and aged honey brass, a single curled copper-green laurel leaf as the crest, closed eye slit in thick joined brass visor, small blue teardrop rivet. Preserve squat, frontal, unmistakably knight helmet, no body or face. Crafted materials, hand painted storybook depth from upper left, broad light-shadow masses and a strong readable silhouette at 45 pixels. No filigree noise, text, UI, checkerboard, drop shadow or background. One square canvas, centered, helmet occupies exactly 82% of canvas width and 90% of height, 5% transparent margin top and bottom. Match the warm copper, brass, teal and walnut palette of image two.

**Knight visor refinement**

> Precise edit to the provided Heart of the Rain garden knight game icon. Keep its exact handpainted teal-and-weathered-brass helmet design, leaf crest, raindrop rivets, pose, silhouette, scale and centered placement. The current brass visor is a flat slab with no openings. Cut three distinct tall, wide, rounded-rectangle visor slots through the middle of this brass band, with deeply recessed dark charcoal interiors and thin warm brass edge highlights. The slots must clearly read as recesses when reduced to 40px. Only edit the central brass band locally. Keep surrounding weathered brass untouched. Face remains hidden. Transparent background and original framing.

**Closed Sword Rack**

> One original 2D CLOSED cabinet sprite for the cozy match-three game Heart of the Rain. First source is the reference for strictly frontal square footprint only. Replace its bright purple plastic and huge crown gem with the warm hand-painted storybook craftsmanship of the second image. Design a garden armory cabinet with two closed walnut doors, low arched teal-patinated copper cornice, brass fittings and brass hinge straps, and a prominent pair of crossed small silver-blue toy sword reliefs on the front, leaf-shaped crossguards and tiny turquoise raindrop fittings. Chunky simple shapes, visible wood, polished warm upper-left lighting. Strictly straight-on compact square silhouette, low cornice, two tiny feet, no pediment sticks up. Center object, occupying 90% of a square transparent canvas in width and height. Exterior frame 8% wide, four rounded corners, strong dark outline, two hinges on each side. This is a 2x2 garden cabinet sprite, meaningful even at 90px. No perspective twist. No text, no background, no cast shadow, no external effects. Genuine transparent RGBA.

**Open Sword Rack**

> Precise edit of the supplied Heart of the Rain 2D cabinet into its OPEN gameplay state. Remove both closed doors, their crossed sword relief and the central upright divider, leaving a single wide EMPTY DARK WALNUT interior with one simple horizontal walnut shelf halfway down the interior. Show exactly TWO EMPTY open compartments (top and bottom), no swords, no pegs, no items anywhere. The transparent margin, the width/height and centered position, brass frame, raised patinated teal crest and its golden three leaf mark, brass hinges and feet must remain identical to the original. Preserve exactly the outer silhouette; the vanished doors do not protrude from the outside edges. Large flat dark walnut backing is plain and uncluttered so the game can draw ten tiny bright sword sprites separately. Keep the row divider at precisely 54% of the image height (top coordinate); bottom deck at 82%. Interior openings wide and shallow. Straight frontal camera, polished hand-painted state icon, upper-left light unchanged. Transparent outside, opaque inside, same square canvas as provided.

**Shelf and collection sword**

> Transparent vertical toy sword collectible icon for Heart of the Rain, image one defines the centered placement, straight-down point, height and width including large transparent side margins. Image two gives the app's warm storybook lighting, aged brass and teal enamel palette. Make a charming handcrafted fairytale ceremonial sword, visibly stylized as a board game token. Blade is a short broad bright moon-silver tapered blade with a cool aqua central bevel. Brass guard consists of two curled leaf lobes, short dark teal wrapped handle with a golden raindrop pommel. Chunky clean silhouette with sparing highlights and a narrow dark rim for visibility against wood. No exquisite tiny detail, no complex filigree, no dynamic angle, no text or shadows. Tip points vertically down, hilt up. Center on square canvas. Total length 88% canvas height and crossguard width exactly 29% of canvas width, leaving generous transparent side margins as in image one. Genuine transparent background, no checkerboard or background.

</details>

## Original chapter integration

23 November 2026. Generated with the built-in ImageGen tool using the imagegen skill. These are new transparent sprites inspired by the retained reference obstacle appearances. They do not replace approved Chapter 1 resources. New resources are under `Unity/Assets/HeartOfTheRain/M46/Resources/HOTR_ChapterTwoObstacles/`; each has a fresh GUID, Sprite import mode, and a 256-pixel maximum import size. The PNG files retain the tool's generated alpha. Unity rendering and device acceptance are recorded separately by the main verification report.

| Final file | Runtime body key | Canvas size in cells |
| --- | --- | ---: |
| `Armadillo.png` | `armadillo_1`, reference-only `millcart_1` | 1 |
| `Knight.png` | `knight_1`, reference-only `ironseal_1/2` | 1 |
| `Pumpkin_Intact.png` | `pumpkin_2` | 1 |
| `Pumpkin_Damaged.png` | `pumpkin_1` | 1 |
| `SwordRack_Closed.png` | `swordrack_closed` | 2 |
| `SwordRack_Open.png` | `swordrack_open` | 2 |
| `Sword.png` | `sword_1` | 0.74 |
| `Camera.png` | `camera_4` | 2 |
| `Camera_HP3.png` | `camera_3` | 2 |
| `Camera_HP2.png` | `camera_2` | 2 |
| `Camera_HP1.png` | `camera_1` | 2 |
| `SyrupBottle.png` | `syrupbottle_3` | 2 |
| `SyrupBottle_HP2.png` | `syrupbottle_2` | 2 |
| `SyrupBottle_HP1.png` | `syrupbottle_1` | 2 |
| `Crate_HP4.png` | `crate_4` | 1.16 |

Sword instances are drawn separately so the shelf can show the actual remaining count. The Syrup Bottle PNGs contain a narrow upright object within a square transparent canvas; rotate their draw for horizontal placements.

The actual [Camera stage study](CameraStageStudy.png) shows the bottom, right, then top arc extinguishing, leaving the left arc before retirement. Each generated Camera stage now follows that sequence. L71's `AfterFirstYellow` frame directly shows the exposed purple bottle. The final uncorked detail is provisional: its isolated native contact and stopper change remain unclear in the retained small frames. These resources do not establish parity of Camera capture targeting or timing.

## Final prompt set

### Armadillo generation provenance

`Armadillo.png` is a new transparent sprite generated with the built-in ImageGen tool during this Chapter 2 reference implementation. The retained Level 51 and Level 52 screenshots document the rolling Armadillo appearance and positions; their exact paths and hashes are in [Level051.json](Layouts/Level051.json) and [Level052.json](Layouts/Level052.json). The reference-only `millcart_1` binding selects this new resource while earlier approved Mill Cart resources remain available.

The exact generation prompt and image-reference arguments are unavailable in the compacted tool history. They are not reconstructed here. The current output is recorded in [ArtManifest.json](ArtManifest.json): GUID `e84106e3d3974393a3672edf57c272bf`, SHA-256 `2b19c75fef57fd7d2a40310cd0e88664a7a357087f806783bb5d627c37464ea5`, RGBA with alpha 0–255, and a 256-pixel Unity import cap. This records known provenance without claiming a verbatim prompt or pixel-identical native artwork.

### Knight

Create one transparent game sprite: the small Knight helmet obstacle for a bright match-three board. A squat front-facing closed medieval helmet, shiny deep blue steel faceplate with angular central nose ridge, purple-blue lower plates, chunky golden upper visor with exactly four black vertical slots and gold trim, small vivid red curved plume on top trailing to the right, two tiny blue shoulder rivets. Matches the established Match Villains reference obstacle: friendly toy-like helmet only, no body, no character face, no feet, no background. Subtle 3D depth baked into polished illustrated sprite. Broad compact silhouette with upper visor wider than lower face. Centered in square with 8percent transparent margins. No text, no board, no detached particles, no ground shadow. Genuine transparent RGBA. Designed to read at60px. Use case stylized-concept, production2D sprite.

### Intact Pumpkin

Create one isolated transparent2D match-three obstacle sprite: bright round orange pumpkin, seen front on with a very slight view of top. Exactly one short dark green curved stem and one small green curled leaf at top. Plump squat nearly circular body with five broad vertically segmented bulges, glossy tangerine orange skin, warm pumpkin-red creases, soft golden upper left highlight. Match the friendly polished toy-like2.5D baked illustration of mobile Match Villains pumpkin obstacle. This is the INTACT stage, completely solid surface with NO carved eyes, no mouth, no face. Centered occupying86percent of a square, true transparent RGBA outside, no backdrop or ground shadow, no text or board. Crisp and readable at60pixels.

### Damaged Pumpkin

Precise-object-edit of supplied Pumpkin game sprite. Preserve exact pumpkin silhouette, position, framing, orange shape, green stem and curled leaf, lighting, dimensions and original transparent outside. Change ONLY the front into the damaged jack-o-lantern stage: carve two small triangular angular eyes high on the front and one short jagged smiling mouth below, all with dark orange inner cut edges and bright warm golden yellow light glowing strictly INSIDE the carved cavities. No external glow, no smoke, no particles, no missing pieces, no other new objects, no background. Keep the same intact orange body; readable golden eyes/mouth at60pixels. True RGBA transparency preserved.

### Closed Sword Rack

Create one isolated transparent2D mobile match-three obstacle sprite, a closed SWORD RACK cabinet with a square2×2 board-cell footprint. Reference design: compact squat royal-purple cabinet, two closed flat purple doors, bright rounded gold frame and golden central vertical divider; each door has one gold curved handle curling outward like mirrored brackets. Thick softly beveled blue-purple outer frame, small silver-gray side hinges on both outer edges, small diamond shaped magenta jewel in silver setting centered on top. Front on, slight toy-like baked depth, no perspective tilt. Closed square twin door only, no swords visible, no background or ground shadow, no glow or detached objects, no text, centered with7percent transparent margins, genuinely transparent RGBA, glossy tactile illustrated game art legible at120pixels.

### Open Sword Rack

Create one isolated transparent2D mobile match-three obstacle sprite: the EMPTY OPEN version of a small square2×2-cell Sword Rack cabinet. Front on with slight baked toy-like depth. Thick rounded royal purple outer frame, bright gold trim around inner opening, small silver-gray hinges at left/right outside edges, a small magenta diamond jewel centered on top in a silver setting. BOTH doors have folded away completely so a wide uninterrupted dark violet interior is visible. Interior contains exactly two shallow horizontal purple wooden shelves, one at45percent height and another at85percent height, leaving two large equal open slots for separately rendered swords. Absolutely NO swords, NO text, NO numbers, NO background or shadow or detached pieces, compact square centered with7percent clear transparent margins, true transparent RGBA. Glossy illustrated Match Villains-style obstacle cabinet.

### Sword

Single medieval sword game icon cutout. Flat opaque painted object only. Slim lavender silver triangular blade pointing DOWN, short orange handle and small gold straight crossguard on top, round gold pommel. Exactly a solid sword silhouette with razor clean outside edge. Simple four-color cel shading INSIDE the object. Bright cheerful match-three goal icon. Pure zero-alpha transparent outside the sword boundary. No glow, no aura, no mist, no soft halo, no lighting effects, no shadow of any kind, no sparkles, no haze. Object occupies a slim vertical column in the center of a square canvas,30percent width and85percent height; do not crop. No background, no ground, no text.

### Camera

Create one isolated transparent2D match-three CAMERA obstacle sprite matching the visible reference design. It has a thick rounded square violet-purple outer housing, bright cyan blue inset ring in four rounded segments at its inside perimeter, a thick yellow-gold inset rounded square behind a central small purple camera. The camera in the middle is a front-facing small purple rectangular box with a short wide flat purple top protrusion, slightly narrower short purple neck, small horizontal red rectangular lens/sensor with thin gold bezel on front. Purple box lower face plain lavender with beveled violet edges. Friendly polished toy-like2.5D mobile Match Villains obstacle art, front-on no perspective tilt. Central camera occupies about55percent of square width. Thick decorative cyan ring completely within the purple square, no outside glow or sparkles. Compact square occupying90percent of canvas with5percent transparent margins. No text or board, no number, no background, no ground shadow, true transparent RGBA.

### Syrup Bottle

Create one isolated transparent2D match-three SYRUP BOTTLE obstacle sprite matching the reference CLOSED stage: a narrow tall dark emerald-green cabinet/capsule exactly half as wide as tall, beveled dark green side frame, two flat green vertical doors meeting in center, slightly curved corners and small mint-silver metal hinges on both outer edges at center height. A bright magenta diamond jewel in a silver-white diamond bezel is centered on the seam. A tiny diamond embossed line decoration sits in the top cap. Closed doors hide the purple syrup vial completely, no bottle exposed yet. Glossy illustrated tactile toy-like Match Villains obstacle, front on slight baked depth, dark rich greens with readable bevel highlights. Center narrow tall object in square transparent canvas with full height86percent and width43percent. No text, no numbers, no board, no light beyond silhouette, no floor shadow, true transparent RGBA.

### Exposed Syrup Bottle, HP2

Precise-object-edit of image1 game obstacle. Image2 is only a small reference screenshot showing the exposed purple syrup bottle in the central green fixture. Edit image1 by opening/removing its two flat green doors and magenta front diamond, preserving EXACT exterior emerald-green frame silhouette, existing alignment, size in square, corners, highlights and outside RGBA transparency. The open narrow interior now holds one tall rich purple/magenta glass syrup bottle with rounded broad shoulders and a thin tall neck, matching the center actor in image2. Bottle body fills lower two-thirds of the frame, neck reaches near top. Small green/silver mouth collar and a tiny plain brown cork stopper in the bottle top. Glossy purple glass highlights confined within bottle, warm magenta liquid body, dark green interior around it. No swords, no text, no other actors, no screenshot elements, no board or background, no outside glow or shadow. The one object stays narrow1×2 within the square transparent canvas.

Image1 was `SyrupBottle.png`; image2 was the actual `20261118T110802_162876700_BS_L071_AfterFirstYellow.png` frame.

### Uncorked Syrup Bottle, HP1

Precisely edit this existing game obstacle to its final pre-break state. Change ONLY the tiny BROWN CORK STOPPER: remove it entirely so the bottle's top mouth is visibly open, a small dark purple oval hollow opening inside the existing silver rim. Preserve every other pixel appearance: exact exterior emerald frame silhouette, size and alignment in the transparent square, purple bottle shape, all lighting, glass and magenta liquid, green/silver collar, alpha outside. No detached cork, no smoke, no droplets, no effects, no extra glow or text. True transparent RGBA outside exactly as before.

The edit target was `SyrupBottle_HP2.png`. The uncorking detail remains provisional as stated above.

### Corrected intact Camera ring

Precise-object-edit. Image1 is the target CAMERA sprite. Image2 is a reference study only; use its FIRST/top-left intact camera ring as the geometry reference. Preserve image1 exact purple exterior silhouette, square canvas alignment, dimensions, yellow inset, central purple camera box, top protrusion and red rectangular sensor, all existing colors and alpha outside. Change ONLY the cyan ring: create exactly FOUR separate bright cyan BLUE SIDE ARCS centered on TOP, RIGHT, BOTTOM, LEFT. TOP and BOTTOM arcs are uninterrupted horizontal curved strips; LEFT and RIGHT arcs are uninterrupted vertical curved strips. Each arc stops well before the rounded corners, leaving FOUR CLEAR PURPLE CORNER GAPS. There must be NO gaps at side midpoints. No blue light in the corners. All four side arcs bright. Keep all colors and highlights confined to existing silhouette, no outside glow or shadow. One transparent sprite only, not a contact sheet, no labels or text.

The reference was [CameraStageStudy.png](CameraStageStudy.png), cropped from the actual Level70 record.

### Camera HP3, HP2 and HP1

Each variant used the corrected `Camera.png` as its edit target. The exact shared prompt below was expanded with the following substitutions.

| `HP` | `OFF` | `ON` |
| ---: | --- | --- |
| 3 | BOTTOM | TOP, RIGHT and LEFT |
| 2 | BOTTOM and RIGHT | TOP and LEFT |
| 1 | BOTTOM, RIGHT and TOP | LEFT only |

Precise-object-edit of supplied Camera game sprite to its `HP`-remaining-power-hit stage. Preserve EXACT exterior purple square silhouette, same placement and size in square, entire gold inset, central purple camera, upper protrusion, front red sensor, all dimensions and outside alpha. Change ONLY these cyan side arcs: `OFF` must become UNLIT DARK PURPLE recessed sockets, with NO blue/cyan glow, dark violet interior and a small restrained purple bevel highlight. Keep `ON` arcs bright cyan exactly as in source. Do not move arcs or camera, no rotation, no new cracks or other damage. The extinguished arcs keep their original shape and simply lose cyan illumination. One sprite only, transparent RGBA outside, no text, no detached effects or background.

### Reinforced Crate HP4

Built-in ImageGen, transparent output. Saved as `Unity/Assets/HeartOfTheRain/M46/Resources/HOTR_ChapterTwoObstacles/Crate_HP4.png`; 256-pixel Unity import cap. Edit target/style reference: the approved `Gameplay/Art/Review325/Resources/HOTR_Obstacles325/Crate_HP3.png`. Structural reference: native Level79 opening, six rivets on three vertical reinforcement bands. Earlier crate artwork remains unchanged.

Use case: precise-object-edit. Asset type: one new transparent mobile match-3 obstacle sprite, Crate HP4, for Heart of the Rain. Image 1 is the existing approved HP3 crate and is the edit target and exact style/palette reference. Image 2 is a native reference gameplay screenshot, ONLY a structural reference for the most reinforced crate tier: three parallel vertical reinforcement straps, with six large rivets total, two on each strap. Create a sibling HP4 sprite based on Image 1: retain its exact straight-on square rounded wooden crate silhouette, framing, warm honey-orange wood grain, thick carved border, polished tactile illustrated mobile-game material, apparent scale and exterior margins. Replace the two crossing diagonal slate-gray metal straps with exactly THREE parallel slate-gray metal vertical straps, evenly spaced left/center/right across the front. Each vertical strap has exactly one round warm brass rivet near the top and one near the bottom, six strap rivets total. Preserve the four small brass corner bolts in the wooden outer frame. Wood remains clearly visible between the vertical straps. Preserve natural bevels and gentle shadowing integrated entirely inside the silhouette. The extra armor tier must be clearly distinct at 65 pixels and damage will switch to the existing approved X-strapped HP3 sprite. Transparent RGBA background; preserve clean exterior alpha and square alignment. One centered crate only. No text, numbers, letters, flames, scenery, characters, ghosts, additional objects, drop shadows outside its alpha silhouette, UI, border canvas, glow or icon labels.
