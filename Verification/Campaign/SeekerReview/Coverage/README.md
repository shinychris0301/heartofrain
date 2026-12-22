# Rain and Golden Seeker coverage across 500 levels

The same 13,340 power activations ran against the original and updated Unity-compiled game assemblies in a managed .NET 10 process. They used 500 playable opening positions, 500 later positions and 27 controlled Camera states. All 13 input types ran on each level. The opening at level 466 had no adjacent ordinary pair, so its combination tests ran on the later position.

The model accepted every tap and swap. This test exercises targeting, contact resolution and board settlement. It does not show the animation, test Android or establish that a player completed 500 levels.

## Results

| Observation | Before | Updated |
| --- | ---: | ---: |
| Inputs flagged by the targeting checks | 385 | 0 |
| Levels with a flagged input | 55 | 0 |
| Rain taps flagged | 17 | 0 |
| Golden taps flagged | 32 | 0 |
| Assigned flight destinations | 52,641 | 52,225 |
| Bare Blueprint paper landings | 579 | 0 |
| Pin landings | 137 | 498 |
| Direct alternatives bypassed for an indirect target | 156 | 0 |
| Eligible obstacle or layer destinations without a response | 4 | 0 |

All 30 obstacle families listed in the level definitions were represented. The updated plans recorded an obstacle, layer, binding or Turtle response at 49,365 assigned destinations. The other 2,860 were ordinary tiles or unbound powers, with no unused legal obstacle alternative found by these checks. Each solo power used ordinary fallback on just 12 of 1,027 positions, exactly the positions with no available obstacle or layer beyond takeoff. Every one of the 1,026 Golden + Golden inputs had five distinct landings.

The number of assigned flights can decrease as duplicate hits, spent quotas and bare paper become ineligible. A child without an eligible destination dissolves. On 116 inputs, an extra hit could have affected an already used coordinate. The distinct-destination rule excludes those repeats.

## Other observed interactions

- On level 414, place Orbs at (4,8) and (3,8), then swipe left from (4,8). Place a Bomb at (7,1), a Seeker at (4,7) and an Orb at (4,6), then swipe down from the Seeker. Previously a reservoir could place newborn capsules on snow reserved by later flights. In the updated run, both Rain and Golden combinations cleared the snow at (1,0) and (3,0).
- The updated run targeted 46 Turtles. Eight of these actors curled in place at least once during the command. [The event trace](TurtleTrace.json) shows that three of the stationary actions occurred in later cascades. The other five were direct child triggers in level 289's opening Golden + Orb combination. A prior Turtle had occupied the lane. These triggers produced no movement or damage, and the targeting checks found no untouched direct target to use instead.

### Final assembly check

[Updated.json](Updated.json) records the final Unity assembly with SHA-256 `0c09efab131a2e7b7cda03ce744a05fb259901c560be10ebb44836faa8354af8`. The rerun after the fish capsule timing correction retained all destinations, first-wave event lists and response classifications seen in the preceding managed run. The four CSV reports were identical.

The settled board fingerprint changed for 43 commands on 27 levels, and 33 of those commands took a different number of resolution steps. All 43 included a reservoir or capsule emission. They comprised 24 Golden + Orb, 16 Rain + Orb, two Golden + Golden and one mixed Seeker combination. No solo tap changed. The level 414 Golden + Orb follow-up still cleared both tested snow cells.

### Level 455

At the opening, the injected Seeker is at (3,4). The pair uses the adjacent cell (3,5) and swipes toward (3,4). Coordinates are zero-based, with (0,0) at bottom left.

| Input | Original destinations | Updated destinations |
| --- | --- | --- |
| Rain | Bare sheet (8,9) | Occupied coop (0,9) |
| Golden | Pin (4,0) and bare sheet (8,9) | Occupied coop (0,9) and pin (4,0) |
| Golden + Golden | One coop, one pin and three bare cells | Three occupied coops and two pins |

The original Rain turn logged two pin removals in its first wave despite the bare landing. Checking destinations separately from goal progress catches those misleading hits. In the revised Golden + Golden turn the first wave collected three eggs and removed two pins.

### Interpreting the checks

- The opening setup advances required tutorial actions. Each later position follows a controlled Orb pair, Rocket + Bomb or Bomb input. Where space permits, the later position adds a distant Bomb to compete with legitimate obstacle targets. The Camera control adds a power and runs the real camera transition twice with the geometry held fixed.
- The comparison reuses serialized pre-injection board checkpoints. It checks matching level hashes, initial boards, isolated probes and input keys. The gameplay calls use `BoardModel.Tap` and `BoardModel.Swap` after `InjectReviewPower`.
- An independent check injects a single destination into `ResolveActivation` without launch contacts. It compares events against the same source with no flight. This bypasses target selection and tests whether contact actually changes the obstacle or surface. The check includes vacant active cells with surface layers and rechecks colored Cabinets using the real plan color.
- A bare sheet is not a pin site. Each exposed pin stack owns its own coordinate. Covered pieces are excluded until revealed. Empty coops, dormant lanterns, passive vaults, safes and diamond cases cannot be credited as direct targets. Their indirect effects may still occur.
- An input is flagged if a fallback leaves an eligible owner untouched, if it bypasses a spare legal cell on a partially hit body, or if an indirect target is chosen with a stronger untouched alternative. The comparison accounts for the launch footprint, other impacts and shared ghost quotas. A supplemental flight checks residual damage on touched bodies. Reusing an already reserved cell is excluded by the [gameplay specification](../../../../Codex_Handoff/Documentation/04_GAMEPLAY_AND_LEVEL_SPEC.md).
- Response counts measure first-wave events on the destination or its shared body. Overlapping contacts can share that evidence. An event does not imply the obstacle was destroyed. The Turtle check records a trigger separately from the actor moving or striking. Ordinary gem and power destinations can carry floor coverage. Their presence alone does not establish a miss.

### Evidence and rerun

[Levels.csv](Levels.csv) gives results per level. [Commands.csv](Commands.csv) groups commands. [Families.csv](Families.csv) separates authored obstacle families from generated surfaces and occupants. [Events.csv](Events.csv) counts inputs with each first-wave effect, including indirect events. Family names use game data identifiers. The columns `unserved`, `other_footprint_cell` and `indirect_over_body` overlap. Use `flagged_inputs` for their union.

The paired archives contain the raw checkpoints, board sites and individual commands in `Checkpoints.json`, `Boards.json` and `Inputs.json`. Cell numbers use `x + width * y`. The two JSON run summaries record assembly and probe hashes. No executable assemblies are part of the evidence.

From the project root on E, with a freshly compiled Unity assembly and .NET 10 installed, run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/SeekerReview/Coverage/run.ps1
.\.venv\Scripts\python.exe -B Verification/Campaign/SeekerReview/Coverage/compare.py
```

The default run reads the archived original checkpoints. For a selected sample, add `-Levels '70,289,414,455'`. Partial runs write to `.verification-cache/SeekerReview/Coverage`. Regenerating the baseline requires `-Original -Assembly <original-dll-path>` with the exact recorded pre-fix assembly.
