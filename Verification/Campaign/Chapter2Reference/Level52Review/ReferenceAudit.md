# Level 52 reference audit

24 November 2026. Level 51 has owner approval. This review covers Level 52 only.

The reference and audited live/draft definition agree on the full 9x9 mask, 74 one-hit eggs, three Turtles, four ordinary tiles and 40 moves. No authored opening powers are present. The definition before the approved Turtle extension is retained as [AuditedDefinitionBefore.json](AuditedDefinitionBefore.json), SHA`b8da3511f3596d45c7c56e33888840890497ef96ceae6a033a9d5dc10d30bde6`.

|Source top-down row|Runtime y|Column0|Column1|Columns2-8|
|---|---:|---|---|---|
|0|8|Leaf1|Turtle|7eggs|
|1|7|Leaf1|Turtle|7eggs|
|2|6|Drop5|Turtle|7eggs|
|3|5|Leaf1|egg|7eggs|
|4-8|4-0|egg|egg|7eggs perrow|

The three green center patches measure median hue117.23 degrees; blue 216.62 degrees. The guided swap is runtime (0,6) with (0,5); the recorded OS swipe used the opposite equivalent direction (90,777)->(90,687) over 300 ms on 900x1600. Native cell centers start (89,506), pitch 90.3 pixels.

The opening tutorial hides several lower cells. Original native video frame **PTS6.679400**, after the swap but before contact, reveals the full board while egg count remains 74. This closes the original placement occlusion. At **6.827833**, all three curled actors move right together and first three eggs break. At **6.976022**, left-column refill is already visible while the fronts continue across the upperthree rows. By **7.985956**, all three are at column 8 and counters are39 moves / 53 eggs / 3 actors. Each removes 7 eggs; reaching the edge does not collect the actor. [Full frames and exactPTS/hash index](SourceFrames/FrameIndex.json) and [motion navigation atlas](SourceFrames/GuidedMotionAtlas.jpg) retain the evidence.

The recording then receives Lucky/Rocket Rescue event aid. The native 5-move win is an aided route, not proof of unaided difficulty. Later TNT/Rocket footage shows animals changing rows and one bottom delivery before37 moves / 5 eggs / 2 actors; particles prevent exact independent body-hit/contact chronology. No event powers are authored from this footage.

The previous real Unity [Level 52 opening](../../Chapter2Draft/Screenshots/Level52.png) has the correct formation but legacy animal artwork. It is historical, not acceptance of the new three-Turtle renderer. Reuse Level 51's owner-approved idle/retract/shell sprites, palette and GUIDs. Extend the approved mechanics only to the explicitly authorized Level 52 data; preserve Level 51's definition/art and require fresh multi-actor native and real GameplayScreen proof. A sourceId-only compiler lookup can overwrite the differing contact clocks of three actors hit by one power; the runtime agent owns its scoped correction.

Required acceptance:

- **Opening:** Fresh real GameplayScreen and Android opening:81active/74eggHP1/3Turtles/4ordinarycolors/40moves/noauthoredpowers. Three actor IDs map to approved idle textures and correct cells; goal icon reuses approved Turtle.
- **Guided first command:** (0,6)<->(0,5), exactlyone move debited; three distinct actor IDs eachroll x1->x8 atrows6/7/8,7egg contacts each, egg74->53, animal goal stays3. Refill may begin behind live fronts without entering occupied actor cells.
- **Three-actor source clocks:** For onepower hitting all3 atdifferenttimes, pulse at each source.before actor position; compiledroll startup uses actorId+sourceId, no dictionaryoverwrite. Match/Power/Source/endpoints exact once peractor; no cross-actor pose borrowing.
- **Approved mechanics regression:** Bothdirections/allrows/bodyhits, onehit egg removal continues; survivorcrate stops, power-onlybarrier nohit; powerITEM consumes/launches once atcrossing and firstpass continues. Multipleactors neither overlap nor eraseeachother.
- **Gravity and delivery:** Unsupported eggs+Turtles fall viaactualdatedpath/uprightbody. Localrefill/liveprojectile ordering, priorfall rehit, pinnedqueuedorigins, itemstartupholds, lastcell Turtleidentity. Delivery retire/goal once peractor, no premature sweepgoal.
- **Rendering and clock:** Approved3poses and1cell size; peractor15/30/60Hz+180/400ms stalls, heldsource andcontactwindow. Eachactualactor has singlebody, positivevisible checks, noearlybirth/postretire; actualGameplayScreen frames not isolatedGPUclaim.
- **Reachability and retries:** Fresh native40budget authoredseed52017 plusretry152036/252050, checkpoints/RNG/inventory conserved, currentreplayfingerprints. Devicehandlerreplay+freshmanual52 withContinue constrained52. Approval before53.

Limits:

- Original opening tutorial banner covers some lower eggs; unobscured post-swap PTS6.679400 shows all those positions before any egg is removed, closing the placement occlusion without guessing.
- The retained native run has event aid after the first command. Its five-move win is not an unaided difficulty benchmark; no event powers are added as authored starters.
- Exact later refill distribution/RNG, power creation, projectile targeting and audio are not established.
- Native curled actor identity and positions are inferred from the continuous three-row sequence; particles obscure some exact centers/contact instants.
- Direct body-hit trigger count/dedupe, power-item consumption, survivor braking, power-only barrier and large-frame behavior use the owner-approved Level 51 semantics; this52 recording does not independently isolate every rule.
- AuditedDefinitionBefore and old 720x1600 capture are pre-extension evidence, not fresh Level 52 native/device acceptance.
- No Unity/ADB/device action was performed by this audit. Level 53 is outside scope.

[Machine-readable audit, checks and source bindings](ReferenceAudit.json). This audit launches no Unity or ADB and changes no production files.
