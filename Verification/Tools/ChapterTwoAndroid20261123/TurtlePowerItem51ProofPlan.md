# Level 51 power-item traversal proof plan

Status: staged, not run. This plan covers the owner's new request that the Turtle passes through a power-up item, consumes/triggers it at contact and continues. Power-only obstacles retain their blocking/no-strike rule. F2 remains a useful gravity/rehit baseline; it cannot qualify this new rule. No Editor launch or production edit is authorized by this document.

Use isolated Level51 component definitions, labelled separately from the unchanged authored board. The ordinary palette stays Leaf1, Heart2, Sun4 and Drop5. No powers, moves or obstacles are added to the authored definition.

| Case family | Inputs | Required observation |
| --- | --- | --- |
| Single item | Middle rows2/4/6, both directions; H Rocket4, V Rocket5, Bomb21, Rain Seeker11, Golden Seeker16 and Orb7 separately | The original match-triggered roll crosses the item's cell, triggers its original ID once, destroys a one-hit crate farther along the path and reaches its boundary endpoint. |
| Several items | H Rocket, V Rocket and Bomb in successive cells | Each source is triggered once at its own contact, in spatial contact order; every source origin remains at its item cell and the original roll continues. |
| Power-only barrier | Barrier before an item | The Turtle stops before the barrier without striking it. The unvisited item is not triggered by that roll. |
| Surviving crate | Item before an HP2 crate | Item triggers; the Turtle hits the crate once and stops while it survives. Any later power contact is a distinct source. |
| Already queued item | An independent qualified power queues the item before the Turtle reaches it | Passing consumes/continues without dropping or duplicating the queued activation. The original source ID/cell is preserved. |

Golden Seeker16 is a standalone existing item. There is no Golden+Golden combination test or newly defined combo rule.

For the single-item component, start from the stable existing match fixture with the Turtle at x4. Put the item at x6 for a right roll or x2 for a left roll, and an HP1 crate at x7 or x1 respectively. Replacing existing ordinary cells cannot create an opening match. The ordinary guided swap is the only command; the fixture must validate a clean opening first. These component boards are not natural difficulty evidence.

Native assertions must identify the original match-triggered roll by actor ID, source ID, row, direction and endpoints. Record the item ID/kind/original cell before input. Exactly one raw power activation must own that item, retain its original origin and kind, and retire its board ownership once. The contact time is independently derived from the raw motion: `rollStart + abs(itemX-fromX)*seconds/abs(toX-fromX)`. The compiled source track must begin at that contact on the same global clock. It must not wait for the full roll to finish. A finished-turn checkpoint must reproduce state, goals and RNG; one natural command costs one move and spends no tools. Bound steps/activations and require unique source-item ownership to catch loops or duplicate firing.

Keep anticipation separate from contact. Existing child `LeadIn` compression can make a Bomb/Seeker impact reach the Turtle's eventual endpoint before it arrives, then force the entire source to wait on occupancy. Source charging should start at contact; target impacts, later Turtle activations and falling-body reservations must remain causal. The verifier will record source lead-in and its actual first impact rather than equating charge with damage.

GPU checks use the real sampler and sprite bank. Sample immediately before contact, during source startup, after idle-body retirement, beyond the item and at the downstream obstacle contact. The original item body must stay at its cell until contact, then yield to that source's activation artwork without moving to the Turtle endpoint. The Turtle retains constant-speed shell travel and a single owned body. Sample 15/30/60Hz with 180/400ms stalls using the real visible-clock limiter. Re-run the existing intermediate-gravity, same-lane rehit, positive born/falling/consumed body and surviving-faller occupancy checks.

Actual GameplayScreen proof should use a dedicated, clearly labelled component scene for each item's contact/continuation, with before/contact/after screenshots or video and exact metadata alongside actual sprite transforms. Also freshly qualify the unchanged authored seed and both configured retries after model freeze, then capture a natural traversal if one occurs. Controlled component powers are never described as earned natural powers. Android host input/recording and owner approval remain separate gates; Continue stays on Level51.

Capture the updated real Turtle introduction in this new cohort, including its new power-item sentence, unchanged icon and seven-second read gate. Photograph the fully visible card, verify its text stays within the card, and allow the actual introduction clock to dismiss it. Keep the five existing locales and exclude Japanese; do not reuse an F2 introduction screenshot for the new sentence.

Proposed exported expectation fields: `actionIndex`, `actorId`, `rollSourceId`, `row`, `direction`, `fromX`, `toX`, `itemId`, `itemKind`, `itemX`, `itemY`, `triggerSourceId`, `contactLocalTime`, `rollTrackStart`, `powerTrackStart`, `sourceLeadIn`, `downstreamTargetId`, `downstreamHitLocalTime`. Bind every case to its exact definition and route hashes. The runtime owner must confirm the final engine metadata contract before these assertions are imported.
