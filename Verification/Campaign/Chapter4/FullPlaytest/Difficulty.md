# Chapter 4 difficulty on LDPlayer · Levels 151–200

The single LDPlayer guest recorded **7 clears and 43 move-limit losses** across 50 settled attempts at normal animation speed. The QA runner completed 1,134 touchscreen taps and swipes on GameplayScreen. It followed any tutorial gestures and otherwise chose from the settled board without looking ahead at refills. The QA profile entered each level independently through its preview with empty starting-booster and in-level tool inventories. [LDPlayer build and guest record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/Device.json) · [Campaign evidence](LDPlayerEvidence.json)

Unity 2022.3.62f3 reproduced all 150 forward-only attempts byte-for-byte on the current source. The supporting Unity model sample cleared 21 of 150 attempts across one standard and two retry seeds per stage. The native recheck also reproduced all 150 seed-specific solved routes and 1,986 board checkpoints within the authored move budgets. Route headroom is the number of moves left on those known clears in standard, first retry, second retry order. The routes demonstrate what the move budget allows on those seeds with advance planning. [Forward-only attempt records](../PlayerReview/UnityAttempts.json) · [Solved routes](../RouteResults.json) · [Native route recheck](E:/HOTR_BuildTemp/Chapter4FullReview/Native/Routes/Unity.log)

The difficulty ratings use the board's workload and access constraints as well as the three-seed forward-only results. The ratings estimate unboosted play under these conditions. A single device attempt and three model seeds give a limited picture of how often real players would clear. This chapter contains 2 introductory, 3 moderate, 16 demanding and 29 severe stages. [Baseline ratings](../PlayerReview/Difficulty.md)

- **Introductory** uses generous budgets and guided setup to make the main action easy to learn.
- **Moderate** generally gives time to recover, with deliberate follow-up still needed after the board opens.
- **Demanding** requires early access to later goals, efficient power coverage or precise cleanup.
- **Severe** puts consistent pressure on access, quotas or overlapping objectives, even when individual goals clear on schedule.

An unchanged goal counter can still include obstacle damage or board setup. In the Unity model, progress also counts recorded damage and petal placement. LDPlayer counter timing uses the goal counts recorded by the gameplay probe after each accepted move and includes targets appearing when Reels release their petals. Choice counts describe the board rules before the first-visit guide restricts inputs on levels 161, 181, 182 and 185.

## Chapter progression

| Levels | Main pressure | LDPlayer clears / settled | Unity forward clears |
| --- | --- | ---: | ---: |
| 151–160 | Layered board access and competing direct-hit goals | 2/10 | 1/30 |
| 161–180 | Frost openings followed by mixed objectives and short budgets | 1/20 | 4/60 |
| 181–185 | Reel and Lantern guides with larger recovery windows | 3/5 | 12/15 |
| 186–200 | Mixed late-stage gates, drop lanes and collection quotas | 1/15 | 4/45 |

## Highest-priority difficulty checks

- [Level 151 · Sluice Steps](#level-151) had no forward-only Unity clears. Its three solved routes left 3 / 0 / 1 moves. LDPlayer ran out with 53 Knights and 24 Volts remaining. A human retry with intentional power targeting can reveal whether the opening communicates the right priority.
- [Level 160 · Forked Channel](#level-160) had no forward-only Unity clears. Its three solved routes left 3 / 2 / 3 moves. LDPlayer ran out with 34 Locker jewels, 12 Sculptures, one Camera and one Guardian remaining. A human retry with intentional power targeting can reveal whether the opening communicates the right priority.
- [Level 186](#level-186) also reached a last-move solved clear on one retry seed. LDPlayer ran out with 118 of the 123 Volts still to collect. The key test for a human retry is opening access to the Coil bank early enough for several collection turns.
- [Level 162](#level-162), [level 179](#level-179) and [level 189](#level-189) all had 0/3 forward-only clears while every solved route retained at least 12 moves. In a follow-up human run, look for an early way into the Pumpkins, outer Coils or Volt collection lanes respectively.

## Results by level

| Level | Difficulty | Normal-speed LDPlayer | Unity forward clears | Solved route moves left |
| --- | --- | --- | ---: | --- |
| [151 · Sluice Steps](#level-151) | Severe | Move limit, 22/22 | 0/3 | 3 / 0 / 1 |
| [152 · Millpond Walk](#level-152) | Severe | Move limit, 21/21 | 0/3 | 10 / 9 / 7 |
| [153 · Waterwheel Lane](#level-153) | Demanding | Move limit, 26/26 | 0/3 | 15 / 5 / 15 |
| [154 · Quiet Spillway](#level-154) | Severe | Move limit, 25/25 | 0/3 | 13 / 11 / 7 |
| [155 · Brass Crossing](#level-155) | Severe | Clear, 22/22 | 0/3 | 11 / 10 / 8 |
| [156 · Orchard Latch](#level-156) | Demanding | Move limit, 28/28 | 1/3 | 19 / 13 / 14 |
| [157 · Gatekeeper's Path](#level-157) | Severe | Clear, 17/20 | 0/3 | 7 / 5 / 9 |
| [158 · Silver Runnel](#level-158) | Demanding | Move limit, 25/25 | 0/3 | 10 / 14 / 8 |
| [159 · Seed Canal](#level-159) | Severe | Move limit, 24/24 | 0/3 | 11 / 11 / 8 |
| [160 · Forked Channel](#level-160) | Severe | Move limit, 20/20 | 0/3 | 3 / 2 / 3 |
| [161 · Frost Trellis](#level-161) | Demanding | Move limit, 26/26 | 1/3 | 16 / 19 / 18 |
| [162 · Morning Thaw](#level-162) | Demanding | Move limit, 20/20 | 0/3 | 13 / 13 / 13 |
| [163 · Cistern Windows](#level-163) | Demanding | Move limit, 26/26 | 1/3 | 12 / 8 / 12 |
| [164 · Willow Spill](#level-164) | Severe | Move limit, 21/21 | 0/3 | 12 / 12 / 11 |
| [165 · Sealed Watergate](#level-165) | Severe | Move limit, 25/25 | 0/3 | 10 / 11 / 8 |
| [166 · White Reed Bend](#level-166) | Severe | Move limit, 24/24 | 0/3 | 13 / 15 / 9 |
| [167 · Overgrown Rill](#level-167) | Demanding | Clear, 21/25 | 1/3 | 13 / 9 / 10 |
| [168 · Copper Watermarks](#level-168) | Severe | Move limit, 18/18 | 0/3 | 6 / 8 / 5 |
| [169 · Cottage Sluice](#level-169) | Demanding | Move limit, 21/21 | 0/3 | 9 / 7 / 9 |
| [170 · Frozen Orchard](#level-170) | Severe | Move limit, 23/23 | 0/3 | 10 / 8 / 13 |
| [171 · Limewash Stones](#level-171) | Demanding | Move limit, 33/33 | 1/3 | 22 / 20 / 22 |
| [172 · Trellis Terrace](#level-172) | Severe | Move limit, 23/23 | 0/3 | 10 / 8 / 11 |
| [173 · Pump House](#level-173) | Severe | Move limit, 24/24 | 0/3 | 8 / 9 / 9 |
| [174 · Silted Arch](#level-174) | Severe | Move limit, 19/19 | 0/3 | 6 / 8 / 6 |
| [175 · Upstream Gallery](#level-175) | Severe | Move limit, 26/26 | 0/3 | 11 / 1 / 5 |
| [176 · Morning Reservoir](#level-176) | Severe | Move limit, 23/23 | 0/3 | 4 / 7 / 3 |
| [177 · Reed-Cutter's Bank](#level-177) | Severe | Move limit, 18/18 | 0/3 | 10 / 5 / 8 |
| [178 · Sunlit Glass](#level-178) | Demanding | Move limit, 19/19 | 0/3 | 7 / 6 / 3 |
| [179 · Blossom Nursery](#level-179) | Severe | Move limit, 29/29 | 0/3 | 14 / 18 / 12 |
| [180 · Winter's Last Lock](#level-180) | Severe | Move limit, 27/27 | 0/3 | 2 / 9 / 7 |
| [181 · Blossom Reel](#level-181) | Moderate | Clear, 20/25 | 3/3 | 19 / 19 / 17 |
| [182 · Petal Ribbons](#level-182) | Introductory | Clear, 20/40 | 3/3 | 32 / 31 / 28 |
| [183 · Orchard Windlass](#level-183) | Demanding | Move limit, 24/24 | 1/3 | 15 / 15 / 13 |
| [184 · Flower Gate](#level-184) | Moderate | Move limit, 17/17 | 2/3 | 9 / 11 / 11 |
| [185 · Watch Lantern](#level-185) | Introductory | Clear, 21/40 | 3/3 | 35 / 32 / 30 |
| [186 · Lantern Bridge](#level-186) | Severe | Move limit, 24/24 | 0/3 | 4 / 0 / 5 |
| [187 · Petals at the Gate](#level-187) | Severe | Move limit, 22/22 | 0/3 | 9 / 12 / 5 |
| [188 · Thaw and Watch](#level-188) | Demanding | Move limit, 21/21 | 0/3 | 12 / 8 / 5 |
| [189 · Pollen Weir](#level-189) | Severe | Move limit, 29/29 | 0/3 | 12 / 16 / 14 |
| [190 · The Gate at Dusk](#level-190) | Severe | Move limit, 21/21 | 0/3 | 9 / 9 / 10 |
| [191 · Waterkeeper's Yard](#level-191) | Demanding | Move limit, 21/21 | 0/3 | 12 / 10 / 10 |
| [192 · Springwheel](#level-192) | Demanding | Move limit, 16/16 | 1/3 | 9 / 8 / 12 |
| [193 · Lock Tender's Steps](#level-193) | Demanding | Clear, 17/24 | 0/3 | 10 / 9 / 14 |
| [194 · Willow and Ice](#level-194) | Severe | Move limit, 21/21 | 0/3 | 8 / 1 / 6 |
| [195 · Floral Spillway](#level-195) | Severe | Move limit, 25/25 | 0/3 | 7 / 12 / 3 |
| [196 · Canal at First Light](#level-196) | Moderate | Move limit, 25/25 | 3/3 | 16 / 13 / 15 |
| [197 · Petal Basin](#level-197) | Severe | Move limit, 26/26 | 0/3 | 11 / 4 / 3 |
| [198 · Winter Gatehouse](#level-198) | Severe | Move limit, 24/24 | 0/3 | 12 / 9 / 10 |
| [199 · Water on Stone](#level-199) | Demanding | Move limit, 19/19 | 0/3 | 10 / 9 / 10 |
| [200 · The First Clear Flow](#level-200) | Severe | Move limit, 25/25 | 0/3 | 5 / 11 / 9 |

## Per-level assessment

<a id="level-151"></a>

### 151 · Sluice Steps

**Severe.** All three Unity runs cleared the Emerald bars. Each still had 46–56 Knights and at least 22 Volts to collect when moves ran out.

- **LDPlayer, seed 465100746.** Ran out after 22/22 with 53 Knights, 24 Volts remaining. The first counter changed on move 1. The longest run with unchanged counters was 3 moves. The opening board had 5 legal choices and the smallest board choice set was 4. Unchanged goals throughout the attempt (24 Volts). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L151.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2 moves across the three attempts. The smallest board choice set during play was 3. The solved routes left 3 / 0 / 1 moves.
- **Player approach.** Clear Emeralds while building powers aimed into the Knight bank. Once a Volt collection lane opens, use it before spending turns on isolated Emerald contacts.
- [LDPlayer opening](Openings/L151.webp) · [Unity and reference openings](../Gallery.html#level151)

<a id="level-152"></a>

### 152 · Millpond Walk

**Severe.** Open a bottle lane early. Pumpkin matches are readily available while the three-hit Sculptures and unpainted floor accumulate a much larger workload.

- **LDPlayer, seed 1970360473.** Ran out after 21/21 with 86 floor cells, 27 Sculptures, 2 bottles remaining. The first counter changed on move 4. The longest run with unchanged counters was 3 moves. The opening board had 11 legal choices and the smallest board choice set was 7. Unchanged goals throughout the attempt (27 Sculptures). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L152.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–3 moves across the three attempts. The smallest board choice set during play was 3. The solved routes left 10 / 9 / 7 moves.
- **Player approach.** Break into a bottle lane before finishing the Pumpkin bank. Use power coverage that hits both Sculptures and newly painted cells.
- [LDPlayer opening](Openings/L152.webp) · [Unity and reference openings](../Gallery.html#level152)

<a id="level-153"></a>

### 153 · Waterwheel Lane

**Demanding.** The spirit counter hides a second task. Clearing the Spirit Chests late leaves too few direct hits for the Knights that emerge.

- **LDPlayer, seed 656560104.** Ran out after 26/26 with 2 Knights remaining. The first counter changed on move 1. The longest run with unchanged counters was 7 moves. The opening board had 3 legal choices and the smallest board choice set was 2. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L153.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–3 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 15 / 5 / 15 moves.
- **Player approach.** Open the Spirit Chests while there is time to build powers for the Knights that emerge. Leave an active lane next to the deepest chests.
- [LDPlayer opening](Openings/L153.webp) · [Unity and reference openings](../Gallery.html#level153)

<a id="level-154"></a>

### 154 · Quiet Spillway

**Severe.** The sword racks provide early progress. The lower Sculpture and soil layers still require access and separate contacts.

- **LDPlayer, seed 3916985398.** Ran out after 25/25 with 12 floor cells, 7 Sculptures remaining. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 12 legal choices and the smallest board choice set was 2. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L154.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–2 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 13 / 11 / 7 moves.
- **Player approach.** Aim the first large power chain into the Sculpture and soil bank. Use incidental matches for sword racks when they still have open neighbours.
- [LDPlayer opening](Openings/L154.webp) · [Unity and reference openings](../Gallery.html#level154)

<a id="level-155"></a>

### 155 · Brass Crossing

**Severe.** The Vault needs Volt collections before its coins and Lockers become accessible. All three Unity runs cleared the foliage, with 12–15 Locker jewels still outstanding.

- **LDPlayer, seed 2459628544.** Cleared in 22/22 with 0 moves left. The first counter changed on move 1. The longest run with unchanged counters was 5 moves. The opening board had 6 legal choices and the smallest board choice set was 6. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L155.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–3 moves across the three attempts. The smallest board choice set during play was 6. The solved routes left 11 / 10 / 8 moves.
- **Player approach.** Charge the Rain Coils and collect all 18 Volts for the Vault early. Set up direct power hits for the Locker jewels once the Vault releases its payload.
- [LDPlayer opening](Openings/L155.webp) · [Unity and reference openings](../Gallery.html#level155)

<a id="level-156"></a>

### 156 · Orchard Latch

**Demanding.** Eggs and Pumpkins take adjacent matches while Sculptures need direct power hits. The paint begins at the lower-right corner. Two runs removed nearly all the Pumpkins but left 77–79 floor cells.

- **LDPlayer, seed 1178526069.** Ran out after 28/28 with 1 floor cell remaining. The first counter changed on move 1. The longest run with unchanged counters was 2 moves. The opening board had 9 legal choices and the smallest board choice set was 9. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L156.json)
- **Unity.** 1/3 forward-only clears. The longest span without recorded progress was 1–3 moves across the three attempts. The smallest board choice set during play was 4. The solved routes left 19 / 13 / 14 moves.
- **Player approach.** Use the lower-right paint seed as an anchor. Look for an adjacent power chain that both reaches a Sculpture and carries the paint into a new area.
- [LDPlayer opening](Openings/L156.webp) · [Unity and reference openings](../Gallery.html#level156)

<a id="level-157"></a>

### 157 · Gatekeeper's Path

**Severe.** Prioritize a way into the sword racks and Turtle lanes. Clearing the upper crates alone leaves all the lower objectives active.

- **LDPlayer, seed 4172361675.** Cleared in 17/20 with 3 moves left. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 9 legal choices and the smallest board choice set was 1. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L157.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 7 / 5 / 9 moves.
- **Player approach.** Open a lower route that reaches the sword racks and keeps a Turtle's path clear. Avoid spending the early budget clearing isolated upper crates.
- [LDPlayer opening](Openings/L157.webp) · [Unity and reference openings](../Gallery.html#level157)

<a id="level-158"></a>

### 158 · Silver Runnel

**Demanding.** The Ghost bank covers the soil. Late Ghost completion leaves limited time for the soil and direct hits on the remaining Sculptures.

- **LDPlayer, seed 2178335814.** Ran out after 25/25 with 32 spirits, 24 floor cells, 8 Sculptures remaining. The first counter changed on move 1. The longest run with unchanged counters was 3 moves. The opening board had 6 legal choices and the smallest board choice set was 4. Unchanged goals throughout the attempt (24 floor cells). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L158.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 3. The solved routes left 10 / 14 / 8 moves.
- **Player approach.** Target Ghost groups over soil first. A direct hit that also reaches a Sculpture tackles two parts of the endgame together.
- [LDPlayer opening](Openings/L158.webp) · [Unity and reference openings](../Gallery.html#level158)

<a id="level-159"></a>

### 159 · Seed Canal

**Severe.** Clear a lane to the bottles early. A strong run can leave only three floor cells, while slower openings barely start spreading paint.

- **LDPlayer, seed 2933906147.** Ran out after 24/24 with 83 floor cells, 24 swords, 9 crates, 3 bottles remaining. The first counter changed on move 1. The longest run with unchanged counters was 2 moves. The opening board had 7 legal choices and the smallest board choice set was 7. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L159.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 3. The solved routes left 11 / 11 / 8 moves.
- **Player approach.** Open one bottle lane early and keep matching on the resulting paint. Delay isolated clears on the far side until they can carry the spread forward.
- [LDPlayer opening](Openings/L159.webp) · [Unity and reference openings](../Gallery.html#level159)

<a id="level-160"></a>

### 160 · Forked Channel

**Severe.** The Pumpkins give quick early progress. The Guardians, Cameras, Sculptures and 55 jewels compete for the same direct power hits.

- **LDPlayer, seed 2896252847.** Ran out after 20/20 with 34 Locker jewels, 12 Sculptures, 1 Camera, 1 Guardian remaining. The first counter changed on move 3. The longest run with unchanged counters was 2 moves. The opening board had 3 legal choices and the smallest board choice set was 3. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L160.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–3 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 3 / 2 / 3 moves.
- **Player approach.** Use wide powers on the lanes shared by Guardians, Cameras, Sculptures and Lockers. The Pumpkin goal offers early feedback even while the direct-hit workload is still high.
- [LDPlayer opening](Openings/L160.webp) · [Unity and reference openings](../Gallery.html#level160)

<a id="level-161"></a>

### 161 · Frost Trellis

**Demanding.** The guide teaches how individual frost panes crack and heal. Repeated matches at the same pane can open the first wall, but the two losses left 27 and 36 frost cells.

- **LDPlayer, seed 1593331977.** Ran out after 26/26 with 18 frost panes remaining. The first counter changed on move 9. The longest run with unchanged counters was 13 moves. The opening board had 7 legal choices and the smallest board choice set was 6. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L161.json)
- **Unity.** 1/3 forward-only clears. The longest span without recorded progress was 1–3 moves across the three attempts. The smallest board choice set during play was 5. The solved routes left 16 / 19 / 18 moves.
- **Player approach.** The guide first cracks a pane, then moves away on purpose to show it heal. After the guide, hit the same pane again before it heals. Save a power for hitting distinct panes together.
- [LDPlayer opening](Openings/L161.webp) · [Unity and reference openings](../Gallery.html#level161)

<a id="level-162"></a>

### 162 · Morning Thaw

**Demanding.** All three Unity runs broke the frost bands. The Pumpkins under them decided the finish, with four to 25 still on the board at zero moves.

- **LDPlayer, seed 1147201231.** Ran out after 20/20 with 1 Pumpkin remaining. The first counter changed on move 3. The longest run with unchanged counters was 2 moves. The opening board had 14 legal choices and the smallest board choice set was 14. The frost counter dropped by 27 on move 13. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L162.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–1 moves across the three attempts. The smallest board choice set during play was 11. The solved routes left 13 / 13 / 13 moves.
- **Player approach.** Use the first break to reach the Pumpkins underneath. Keep large matches available there so their remaining layers do not turn into a separate cleanup.
- [LDPlayer opening](Openings/L162.webp) · [Unity and reference openings](../Gallery.html#level162)

<a id="level-163"></a>

### 163 · Cistern Windows

**Demanding.** Matches over the painted seed cells give the floor time to spread. One Unity run cleared with three moves left. The other two left 72 and 80 floor cells.

- **LDPlayer, seed 702349947.** Ran out after 26/26 with 7 floor cells remaining. The first counter changed on move 6. The longest run with unchanged counters was 5 moves. The opening board had 13 legal choices and the smallest board choice set was 7. The frost counter dropped by 15 on move 6. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L163.json)
- **Unity.** 1/3 forward-only clears. The longest span without recorded progress was 2–3 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 12 / 8 / 12 moves.
- **Player approach.** Make the first useful matches over the paint seeds and continue across newly painted lanes. Use cabinet and frost contacts that also advance the paint.
- [LDPlayer opening](Openings/L163.webp) · [Unity and reference openings](../Gallery.html#level163)

<a id="level-164"></a>

### 164 · Willow Spill

**Severe.** The upper bars and ice restrict access to the lower bank. The strongest run completed every other goal and still had 14 Ghosts to collect.

- **LDPlayer, seed 337685219.** Ran out after 21/21 with 34 spirits, 2 Sculptures remaining. The first counter changed on move 3. The longest run with unchanged counters was 5 moves. The opening board had 5 legal choices and the smallest board choice set was 1. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L164.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 12 / 12 / 11 moves.
- **Player approach.** Open the route through bars and frost that leads directly into the lower Ghost bank. Reserve a wide power for the lower targets once they become reachable.
- [LDPlayer opening](Openings/L164.webp) · [Unity and reference openings](../Gallery.html#level164)

<a id="level-165"></a>

### 165 · Sealed Watergate

**Severe.** The Vault gates much of the coin and Coil work. All three Unity attempts finished with two frost bands still covering 16 cells, plus at least 31 jewels.

- **LDPlayer, seed 3321005643.** Ran out after 25/25 with 32 Locker jewels, 16 frost panes, 12 Volts remaining. The first counter changed on move 5. The longest run with unchanged counters was 4 moves. The opening board had 16 legal choices and the smallest board choice set was 7. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L165.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1 move across the three attempts. The smallest board choice set during play was 6. The solved routes left 10 / 11 / 8 moves.
- **Player approach.** Match the Vault colors in order using six Water Drops, ten Leaves and eight Suns. Use moves that also charge the Coils when available, then hit frost and jewels after the unlock.
- [LDPlayer opening](Openings/L165.webp) · [Unity and reference openings](../Gallery.html#level165)

<a id="level-166"></a>

### 166 · White Reed Bend

**Severe.** Crates and foliage narrow the path for the Turtles and paint. Two runs delivered one of the two Turtles, and all three left at least 50 floor cells.

- **LDPlayer, seed 3879300005.** Ran out after 24/24 with 90 floor cells, 9 crates, 2 Turtles, 1 bottle remaining. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 9 legal choices and the smallest board choice set was 8. Unchanged goals throughout the attempt (2 Turtles). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L166.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 9. The solved routes left 13 / 15 / 9 moves.
- **Player approach.** Work a crate corridor that leads toward a Turtle exit and gives the paint room to spread. Match on paint whenever it can help open that same corridor.
- [LDPlayer opening](Openings/L166.webp) · [Unity and reference openings](../Gallery.html#level166)

<a id="level-167"></a>

### 167 · Overgrown Rill

**Demanding.** Once the bulb cabinets open, use direct powers across the Sculptures and then clear the exposed soil as a separate task.

- **LDPlayer, seed 1745223221.** Cleared in 21/25 with 4 moves left. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 7 legal choices and the smallest board choice set was 4. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L167.json)
- **Unity.** 1/3 forward-only clears. The longest span without recorded progress was 2 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 13 / 9 / 10 moves.
- **Player approach.** Line up the direct hit on exposed Sculptures before the last bulbs release. Continue down the same lanes to make the soil targets reachable.
- [LDPlayer opening](Openings/L167.webp) · [Unity and reference openings](../Gallery.html#level167)

<a id="level-168"></a>

### 168 · Copper Watermarks

**Severe.** An 18-move budget makes the sword and paint phases tight. The Emerald shafts constrain early matches until a route opens.

- **LDPlayer, seed 3509756806.** Ran out after 18/18 with 80 floor cells, 16 swords remaining. The first counter changed on move 5. The longest run with unchanged counters was 4 moves. The opening board had 17 legal choices and the smallest board choice set was 13. Unchanged goals throughout the attempt (80 floor cells). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L168.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–4 moves across the three attempts. The smallest board choice set during play was 5. The solved routes left 6 / 8 / 5 moves.
- **Player approach.** Use early moves on one Emerald shaft to reach paint. With 18 turns, a move that only advances a sword rack away from the floor can be expensive.
- [LDPlayer opening](Openings/L168.webp) · [Unity and reference openings](../Gallery.html#level168)

<a id="level-169"></a>

### 169 · Cottage Sluice

**Demanding.** The opening Bomb gives a clear first action. After the reveal, the last isolated soil cells were more costly than the dense Knight bank.

- **LDPlayer, seed 3098252481.** Ran out after 21/21 with 8 floor cells remaining. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 4 legal choices and the smallest board choice set was 4. The frost counter dropped by 85 on move 1. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L169.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 4. The solved routes left 9 / 7 / 9 moves.
- **Player approach.** Use the Bomb already on the lower board to open the pane field, then move toward isolated soil first. Nearby Knights usually offer better multi-target chains later.
- [LDPlayer opening](Openings/L169.webp) · [Unity and reference openings](../Gallery.html#level169)

<a id="level-170"></a>

### 170 · Frozen Orchard

**Severe.** Crates, ice and Lockers gate the route to the bottle-fed floor. All three cleared the crates, but even the best run left six ice cells and 38 floor cells.

- **LDPlayer, seed 2542031135.** Ran out after 23/23 with 7 floor cells remaining. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 6 legal choices and the smallest board choice set was 6. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L170.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 6. The solved routes left 10 / 8 / 13 moves.
- **Player approach.** Work near a bottle together with ice or Lockers. Filling the easy crate quota early buys little time when the paint still has no source.
- [LDPlayer opening](Openings/L170.webp) · [Unity and reference openings](../Gallery.html#level170)

<a id="level-171"></a>

### 171 · Limewash Stones

**Demanding.** Corner Sculptures need deliberate power coverage. Bulbs and foliage offer more immediate matches, but the Sculptures can linger.

- **LDPlayer, seed 4011197288.** Ran out after 33/33 with 7 Volts, 2 rainlight bulbs remaining. The first counter changed on move 1. The longest run with unchanged counters was 3 moves. The opening board had 11 legal choices and the smallest board choice set was 9. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L171.json)
- **Unity.** 1/3 forward-only clears. The longest span without recorded progress was 2 moves across the three attempts. The smallest board choice set during play was 4. The solved routes left 22 / 20 / 22 moves.
- **Player approach.** Create powers in reach of the corner Sculptures while bulbs and foliage are still close enough to collect incidentally.
- [LDPlayer opening](Openings/L171.webp) · [Unity and reference openings](../Gallery.html#level171)

<a id="level-172"></a>

### 172 · Trellis Terrace

**Severe.** The ice gates access to the Ghost bank and replenishing Knights. Every run left at least 22 ice cells and 62 Ghosts.

- **LDPlayer, seed 4255583497.** Ran out after 23/23 with 69 spirits, 32 Knights, 22 frost panes, 1 Seed Launcher remaining. The first counter changed on move 5. The longest run with unchanged counters was 10 moves. The opening board had 9 legal choices and the smallest board choice set was 5. Unchanged goals throughout the attempt (1 Seed Launcher). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L172.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 10 / 8 / 11 moves.
- **Player approach.** Prioritize a multi-pane break over the densest Ghost group. One narrow opening can still leave the replenishing Knight lanes hard to serve.
- [LDPlayer opening](Openings/L172.webp) · [Unity and reference openings](../Gallery.html#level172)

<a id="level-173"></a>

### 173 · Pump House

**Severe.** Dense Sculptures and Emeralds restrict access to the painted seed cells. Delivering both Turtles needs a usable corridor through the lower board.

- **LDPlayer, seed 538570131.** Ran out after 24/24 with 19 floor cells, 10 Sculptures, 4 Emeralds, 1 Turtle remaining. The first counter changed on move 5. The longest run with unchanged counters was 4 moves. The opening board had 10 legal choices and the smallest board choice set was 3. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L173.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–3 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 8 / 9 / 9 moves.
- **Player approach.** Open a lower corridor that advances both Turtle delivery and access to a paint seed. A wide break through an Emerald or Sculpture bank can support both goals.
- [LDPlayer opening](Openings/L173.webp) · [Unity and reference openings](../Gallery.html#level173)

<a id="level-174"></a>

### 174 · Silted Arch

**Severe.** The ice cleared on all three attempts. The separate sword-rack and soil contacts consumed the short budget. The closest run left three swords and 15 soil cells.

- **LDPlayer, seed 1692275772.** Ran out after 19/19 with 16 floor cells, 3 swords remaining. The first counter changed on move 2. The longest run with unchanged counters was 2 moves. The opening board had 10 legal choices and the smallest board choice set was 10. The frost counter dropped by 12 on move 2. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L174.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–2 moves across the three attempts. The smallest board choice set during play was 6. The solved routes left 6 / 8 / 6 moves.
- **Player approach.** Line up soil contacts as soon as the ice opens. Spend moves on swords when the same action also opens or hits the lower floor.
- [LDPlayer opening](Openings/L174.webp) · [Unity and reference openings](../Gallery.html#level174)

<a id="level-175"></a>

### 175 · Upstream Gallery

**Severe.** The left Coil bank competes with the Cameras and Lockers. All three Unity attempts finished with a substantial Volt backlog.

- **LDPlayer, seed 4195731050.** Ran out after 26/26 with 29 Volts, 21 Locker jewels, 3 Cameras remaining. The first counter changed on move 2. The longest run with unchanged counters was 2 moves. The opening board had 14 legal choices and the smallest board choice set was 4. Unchanged goals throughout the attempt (3 Cameras). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L175.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2 moves across the three attempts. The smallest board choice set during play was 6. The solved routes left 11 / 1 / 5 moves.
- **Player approach.** Open the Coil side early enough for its Volts to enter play. A chain through a Camera or Locker is particularly valuable once the Coil lane is active.
- [LDPlayer opening](Openings/L175.webp) · [Unity and reference openings](../Gallery.html#level175)

<a id="level-176"></a>

### 176 · Morning Reservoir

**Severe.** The compact opening funnels matches into Pumpkins. Ice and Sculptures gate useful access to the bottle-fed floor.

- **LDPlayer, seed 91444782.** Ran out after 23/23 with 85 floor cells, 28 frost panes, 14 Sculptures, 3 Pumpkins, 1 bottle remaining. The first counter changed on move 2. The longest run with unchanged counters was 3 moves. The opening board had 5 legal choices and the smallest board choice set was 3. Unchanged goals throughout the attempt (28 frost panes, 14 Sculptures). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L176.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1 move across the three attempts. The smallest board choice set during play was 1. The solved routes left 4 / 7 / 3 moves.
- **Player approach.** Force a power toward the ice and Sculptures over the bottle-fed area. Immediate Pumpkin matches can draw turns away from the route that starts the paint.
- [LDPlayer opening](Openings/L176.webp) · [Unity and reference openings](../Gallery.html#level176)

<a id="level-177"></a>

### 177 · Reed-Cutter's Bank

**Severe.** Find power combinations that reach the lower racks while preserving a Turtle lane. Continuing to hit the upper crates is slow.

- **LDPlayer, seed 2955542483.** Ran out after 18/18 with 22 swords, 3 crates, 1 Turtle remaining. The first counter changed on move 1. The longest run with unchanged counters was 2 moves. The opening board had 14 legal choices and the smallest board choice set was 9. Unchanged goals throughout the attempt (1 Turtle). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L177.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–2 moves across the three attempts. The smallest board choice set during play was 5. The solved routes left 10 / 5 / 8 moves.
- **Player approach.** Preserve a path for the Turtle while preparing the earliest available power combination toward the lower racks.
- [LDPlayer opening](Openings/L177.webp) · [Unity and reference openings](../Gallery.html#level177)

<a id="level-178"></a>

### 178 · Sunlit Glass

**Demanding.** The Seed Launchers and upper blockers cleared on every run. The closest run broke all 41 frost cells and ended with two soil cells left.

- **LDPlayer, seed 1352942150.** Ran out after 19/19 with 34 floor cells, 34 frost panes remaining. The first counter changed on move 2. The longest run with unchanged counters was 6 moves. The opening board had 6 legal choices and the smallest board choice set was 6. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L178.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–2 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 7 / 6 / 3 moves.
- **Player approach.** Identify the soil at the edge of the frost before using the last clearing powers. A final wide blast can finish the ice and still leave a distant soil cell untouched.
- [LDPlayer opening](Openings/L178.webp) · [Unity and reference openings](../Gallery.html#level178)

<a id="level-179"></a>

### 179 · Blossom Nursery

**Severe.** The egg field collapses quickly. The last Sculptures and the far Coil bank still require specific targeting.

- **LDPlayer, seed 1189756443.** Ran out after 29/29 with 7 Volts remaining. The first counter changed on move 1. The longest run with unchanged counters was 4 moves. The opening board had 2 legal choices and the smallest board choice set was 2. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L179.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–4 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 14 / 18 / 12 moves.
- **Player approach.** Use the room created by the eggs to prepare powers near the outer Coil bank and remaining Sculptures. Prioritize a hit that reaches both.
- [LDPlayer opening](Openings/L179.webp) · [Unity and reference openings](../Gallery.html#level179)

<a id="level-180"></a>

### 180 · Winter's Last Lock

**Severe.** The Vault and Guardians create a long setup before the lower bank opens. All three Unity runs ended with at least 63 of the 75 jewels still to collect.

- **LDPlayer, seed 1031016341.** Ran out after 27/27 with 68 Locker jewels, 13 Volts, 6 frost panes remaining. The first counter changed on move 8. The longest run with unchanged counters was 7 moves. The opening board had 15 legal choices and the smallest board choice set was 10. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L180.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–7 moves across the three attempts. The smallest board choice set during play was 5. The solved routes left 2 / 9 / 7 moves.
- **Player approach.** Gather the Vault colors in order using five Suns, nine Leaves and six Hearts. Use direct power hits against the Guardians, then target the lower jewel bank as soon as it opens.
- [LDPlayer opening](Openings/L180.webp) · [Unity and reference openings](../Gallery.html#level180)

<a id="level-181"></a>

### 181 · Blossom Reel

**Moderate.** The first retraction guide makes progress clear. Winding the whole bank and collecting the resulting floor still takes several moves.

- **LDPlayer, seed 3674993599.** Cleared in 20/25 with 5 moves left. The first counter changed on move 10. The longest run with unchanged counters was 9 moves. The opening board had 11 legal choices and the smallest board choice set was 9. The petal goal first showed 33 petals after move 10 with 15 moves left. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L181.json)
- **Unity.** 3/3 forward-only clears. The longest span without recorded progress was 0–2 moves across the three attempts. The smallest board choice set during play was 7. The solved routes left 19 / 19 / 17 moves.
- **Player approach.** Wind several Reels with one aligned power where possible. After release, line up matches through multiple occupied petal beds on the same turn.
- [LDPlayer opening](Openings/L181.webp) · [Unity and reference openings](../Gallery.html#level181)

<a id="level-182"></a>

### 182 · Petal Ribbons

**Introductory.** The guide removes twelve crates and introduces the petal counter. A large open chamber after the first move supports recovery.

- **LDPlayer, seed 1335775223.** Cleared in 20/40 with 20 moves left. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had one legal choice and the smallest board choice set was 1. The petal goal first showed 24 petals after move 1 with 39 moves left. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L182.json)
- **Unity.** 3/3 forward-only clears. The longest span without recorded progress was 0–1 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 32 / 31 / 28 moves.
- **Player approach.** Start with the guided swap and use the newly open chamber to line up petal collection across several cells. Watch the petal goal change as the bed appears.
- [LDPlayer opening](Openings/L182.webp) · [Unity and reference openings](../Gallery.html#level182)

<a id="level-183"></a>

### 183 · Orchard Windlass

**Demanding.** Working only the upper reel bank postpones Spirits and Knights below. Clear the last petals while the lower area still has matches.

- **LDPlayer, seed 285252829.** Ran out after 24/24 with 36 spirits, 14 petals, 1 Knight remaining. The first counter changed on move 2. The longest run with unchanged counters was 2 moves. The opening board had 14 legal choices and the smallest board choice set was 14. The petal goal first showed 7 petals after move 2 with 22 moves left. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L183.json)
- **Unity.** 1/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 9. The solved routes left 15 / 15 / 13 moves.
- **Player approach.** Use the upper Reels to create room and promptly move power coverage downward into the Spirit and Knight banks. Keep a way back to any isolated petal bed.
- [LDPlayer opening](Openings/L183.webp) · [Unity and reference openings](../Gallery.html#level183)

<a id="level-184"></a>

### 184 · Flower Gate

**Moderate.** Reel releases and ice breaks open cabinet access. Both clears had eight moves left. The loss cleared the bulbs but left 12 ice cells and 18 petals.

- **LDPlayer, seed 1348832767.** Ran out after 17/17 with 13 petals remaining. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 3 legal choices and the smallest board choice set was 3. The petal goal first showed 18 petals after move 1 with 16 moves left. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L184.json)
- **Unity.** 2/3 forward-only clears. The longest span without recorded progress was 0 moves across the three attempts. The smallest board choice set during play was 3. The solved routes left 9 / 11 / 11 moves.
- **Player approach.** Use Reel releases and ice breaks to make bulbs reachable. Before committing the last powers to cabinet cleanup, check for isolated petals behind ice.
- [LDPlayer opening](Openings/L184.webp) · [Unity and reference openings](../Gallery.html#level184)

<a id="level-185"></a>

### 185 · Watch Lantern

**Introductory.** The guide demonstrates both capture and release. A few concentrated hits across the three crate columns leave time to drop the Lanterns.

- **LDPlayer, seed 3028828612.** Cleared in 21/40 with 19 moves left. The first counter changed on move 5. The longest run with unchanged counters was 5 moves. The opening board had 15 legal choices and the smallest board choice set was 15. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L185.json)
- **Unity.** 3/3 forward-only clears. The longest span without recorded progress was 3–10 moves across the three attempts. The smallest board choice set during play was 4. The solved routes left 35 / 32 / 30 moves.
- **Player approach.** Follow the capture and release demonstration, then open a vertical lane below each Lantern. Use a released Rocket on the next paid move when the Lantern is still beside it, because the light can capture it again.
- [LDPlayer opening](Openings/L185.webp) · [Unity and reference openings](../Gallery.html#level185)

<a id="level-186"></a>

### 186 · Lantern Bridge

**Severe.** The 123-Volt quota most often dominates the whole run. Early turns must open access to the Coil bank while building power hits for Sculptures.

- **LDPlayer, seed 305903622.** Ran out after 24/24 with 118 Volts, 15 Sculptures, 2 Emeralds remaining. The first counter changed on move 6. The longest run with unchanged counters was 5 moves. The opening board had 12 legal choices and the smallest board choice set was 4. Unchanged goals throughout the attempt (2 Emeralds). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L186.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–3 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 4 / 0 / 5 moves.
- **Player approach.** Open access to the Coil bank early enough to collect across several turns. Spend wide hits on Sculptures when the same line also moves the Volt objective.
- [LDPlayer opening](Openings/L186.webp) · [Unity and reference openings](../Gallery.html#level186)

<a id="level-187"></a>

### 187 · Petals at the Gate

**Severe.** The paint begins in a tight chamber behind frost. All three Unity runs left the 12 ice cells intact and at least 55 floor cells unpainted.

- **LDPlayer, seed 841449922.** Ran out after 22/22 with 70 floor cells, 12 frost panes, 12 swords remaining. The first counter changed on move 1. The longest run with unchanged counters was 2 moves. The opening board had 14 legal choices and the smallest board choice set was 13. Unchanged goals throughout the attempt (12 frost panes). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L187.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 9. The solved routes left 9 / 12 / 5 moves.
- **Player approach.** Work the frost over the paint chamber immediately. Concentrate on a connected group of panes so that a break gives the paint a path into the rest of the board.
- [LDPlayer opening](Openings/L187.webp) · [Unity and reference openings](../Gallery.html#level187)

<a id="level-188"></a>

### 188 · Thaw and Watch

**Demanding.** Rolling the Turtles, carving Sculptures and uncovering soil all need lower-board access. Close attempts still left isolated goals.

- **LDPlayer, seed 2755175660.** Ran out after 21/21 with 31 floor cells, 27 Pumpkins, 9 Sculptures, 2 Turtles remaining. The first counter changed on move 4. The longest run with unchanged counters was 4 moves. The opening board had 18 legal choices and the smallest board choice set was 2. Unchanged goals throughout the attempt (2 Turtles). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L188.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–4 moves across the three attempts. The smallest board choice set during play was 4. The solved routes left 12 / 8 / 5 moves.
- **Player approach.** Shift into the lower board early, where Turtle paths, Sculpture hits and covered soil overlap. Check the last layers on each route before switching sides.
- [LDPlayer opening](Openings/L188.webp) · [Unity and reference openings](../Gallery.html#level188)

<a id="level-189"></a>

### 189 · Pollen Weir

**Severe.** Long sweeps help with ice and bars. Every run finished the other goals but still needed nine to 46 of the 99 Volts.

- **LDPlayer, seed 878683026.** Ran out after 29/29 with 47 Volts, 3 petals remaining. The first counter changed on move 4. The longest run with unchanged counters was 3 moves. The opening board had 17 legal choices and the smallest board choice set was 8. The petal goal first showed 5 petals after move 4 with 25 moves left. The frost counter dropped by 17 on move 4. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L189.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–1 moves across the three attempts. The smallest board choice set during play was 5. The solved routes left 12 / 16 / 14 moves.
- **Player approach.** Build long sweeps through the Coil bank while hitting ice and Emerald bars along the same lines. A large Volt quota remains demanding even after the blockers clear.
- [LDPlayer opening](Openings/L189.webp) · [Unity and reference openings](../Gallery.html#level189)

<a id="level-190"></a>

### 190 · The Gate at Dusk

**Severe.** The crates narrow the drop lanes. The last jewel opens the Locker bank. One Unity run collected all the jewels and delivered one Lantern, then ended with 11 crates and two Lanterns still on the board.

- **LDPlayer, seed 3022584193.** Ran out after 21/21 with 5 crates, 1 Watch Lantern remaining. The first counter changed on move 2. The longest run with unchanged counters was 4 moves. The opening board had 11 legal choices and the smallest board choice set was 11. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L190.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–3 moves across the three attempts. The smallest board choice set during play was 5. The solved routes left 9 / 9 / 10 moves.
- **Player approach.** Collect the Locker jewels early so the entire exit bank opens. Start clearing any crates above the exit columns while lining up direct hits for the remaining jewels.
- [LDPlayer opening](Openings/L190.webp) · [Unity and reference openings](../Gallery.html#level190)

<a id="level-191"></a>

### 191 · Waterkeeper's Yard

**Demanding.** Release a bottle early to give the paint time to spread. Two runs cleared every obstacle goal but ended with two and 35 floor cells remaining.

- **LDPlayer, seed 932246526.** Ran out after 21/21 with 18 floor cells remaining. The first counter changed on move 1. The longest run with unchanged counters was 1 move. The opening board had 2 legal choices and the smallest board choice set was 2. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L191.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 12 / 10 / 10 moves.
- **Player approach.** Release a bottle early and keep at least one match on the moving paint edge. Targeting only the obstacle list can leave a late series of isolated floor cells.
- [LDPlayer opening](Openings/L191.webp) · [Unity and reference openings](../Gallery.html#level191)

<a id="level-192"></a>

### 192 · Springwheel

**Demanding.** Reel sweeps open the center so the Turtles can move toward their exits. The clear had seven moves left. Both losses left at least ten petals.

- **LDPlayer, seed 2954933438.** Ran out after 16/16 with 1 petal remaining. The first counter changed on move 6. The longest run with unchanged counters was 5 moves. The opening board had 6 legal choices and the smallest board choice set was 2. The petal goal first showed 11 petals after move 6 with 10 moves left. The frost counter dropped by 18 on move 11. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L192.json)
- **Unity.** 1/3 forward-only clears. The longest span without recorded progress was 0–1 moves across the three attempts. The smallest board choice set during play was 6. The solved routes left 9 / 8 / 12 moves.
- **Player approach.** Release the Reels where the sweep opens a Turtle path. Collect petals along that path while setting up the exits to protect the small move budget.
- [LDPlayer opening](Openings/L192.webp) · [Unity and reference openings](../Gallery.html#level192)

<a id="level-193"></a>

### 193 · Lock Tender's Steps

**Demanding.** The bulb cabinets shield the soil while Knights constrain movement. Use early contacts on the Coil side so Volts do not become a separate endgame.

- **LDPlayer, seed 2483438033.** Cleared in 17/24 with 7 moves left. The first counter changed on move 1. The longest run with unchanged counters was 2 moves. The opening board had 6 legal choices and the smallest board choice set was 6. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L193.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–3 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 10 / 9 / 14 moves.
- **Player approach.** Start the Coil side while its Volts can still enter the board. Use the bulb opening to reach soil and watch for Knights that interrupt that route.
- [LDPlayer opening](Openings/L193.webp) · [Unity and reference openings](../Gallery.html#level193)

<a id="level-194"></a>

### 194 · Willow and Ice

**Severe.** The sword racks soak up contacts on one side while Pumpkins consume them on the other. Waiting to release the reels leaves an isolated petal cleanup.

- **LDPlayer, seed 1031659167.** Ran out after 21/21 with 14 petals remaining. The first counter changed on move 1. Every move changed a counter. The opening board had 9 legal choices and the smallest board choice set was 5. The petal goal first showed 9 petals after move 11 with 10 moves left. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L194.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–2 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 8 / 1 / 6 moves.
- **Player approach.** Wind Reels before committing the bulk of the budget to the sword and Pumpkin banks. Clear new petal beds using the chains that serve those side objectives.
- [LDPlayer opening](Openings/L194.webp) · [Unity and reference openings](../Gallery.html#level194)

<a id="level-195"></a>

### 195 · Floral Spillway

**Severe.** Ice and the two Guardians make vertical power coverage valuable. The closest run cleared both Guardians and all the ice but still had five crates and two Lanterns.

- **LDPlayer, seed 975201254.** Ran out after 25/25 with 6 crates, 4 frost panes, 3 Watch Lanterns, 2 Guardians remaining. The first counter changed on move 3. The longest run with unchanged counters was 6 moves. The opening board had 8 legal choices and the smallest board choice set was 8. Unchanged goals throughout the attempt (2 Guardians). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L195.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 0–2 moves across the three attempts. The smallest board choice set during play was 3. The solved routes left 7 / 12 / 3 moves.
- **Player approach.** Line up vertical hits through Guardians, ice and the crate drop lanes. Finish openings below the Lanterns while large powers can still help.
- [LDPlayer opening](Openings/L195.webp) · [Unity and reference openings](../Gallery.html#level195)

<a id="level-196"></a>

### 196 · Canal at First Light

**Moderate.** Once Reels populate the floor, power chains can collect petals while chipping the Sculptures. The closest run finished with one move left.

- **LDPlayer, seed 3584101047.** Ran out after 25/25 with 7 petals, 6 Sculptures remaining. The first counter changed on move 2. The longest run with unchanged counters was 2 moves. The opening board had 6 legal choices and the smallest board choice set was 2. The petal goal first showed 7 petals after move 12 with 13 moves left. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L196.json)
- **Unity.** 3/3 forward-only clears. The longest span without recorded progress was 1–3 moves across the three attempts. The smallest board choice set during play was 2. The solved routes left 16 / 13 / 15 moves.
- **Player approach.** Let Reels populate the floor, then run powers through petals and Sculptures together. A cluster of scattered last targets can erase the apparent midgame cushion.
- [LDPlayer opening](Openings/L196.webp) · [Unity and reference openings](../Gallery.html#level196)

<a id="level-197"></a>

### 197 · Petal Basin

**Severe.** Three Turtles must cross a Knight and crate front over ice. All 24 frost cells remained intact on each run, and none of the Turtles reached an exit.

- **LDPlayer, seed 3210455218.** Ran out after 26/26 with 87 floor cells, 24 frost panes, 3 Turtles, 2 crates remaining. The first counter changed on move 3. The longest run with unchanged counters was 3 moves. The opening board had 10 legal choices and the smallest board choice set was 3. Unchanged goals throughout the attempt (87 floor cells, 24 frost panes, 3 Turtles). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L197.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–5 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 11 / 4 / 3 moves.
- **Player approach.** Reach a Turtle corridor early by breaking the Knight and crate front over frost. Creating large chains in the isolated top area may leave all three exits blocked.
- [LDPlayer opening](Openings/L197.webp) · [Unity and reference openings](../Gallery.html#level197)

<a id="level-198"></a>

### 198 · Winter Gatehouse

**Severe.** The Coil bank needs attention before the petal cleanup. The closest run cleared the eggs and frost but still needed two petals and 11 Volts.

- **LDPlayer, seed 2967429018.** Ran out after 24/24 with 12 frost panes, 11 Volts, 5 petals remaining. The first counter changed on move 1. The longest run with unchanged counters was 4 moves. The opening board had 9 legal choices and the smallest board choice set was 2. The petal goal first showed 5 petals after move 22 with 2 moves left. Unchanged goals throughout the attempt (12 frost panes). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L198.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 1–2 moves across the three attempts. The smallest board choice set during play was 5. The solved routes left 12 / 9 / 10 moves.
- **Player approach.** Advance the Coil bank before collecting late petals. Use each stair-step wall break to reach another target rather than clearing both glass banks in isolation.
- [LDPlayer opening](Openings/L198.webp) · [Unity and reference openings](../Gallery.html#level198)

<a id="level-199"></a>

### 199 · Water on Stone

**Demanding.** Long Emerald bars restrict lanes early. Waiting until the sword racks finish before spreading paint can leave most of the floor untouched.

- **LDPlayer, seed 3477114751.** Ran out after 19/19 with 85 floor cells, 12 swords remaining. The first counter changed on move 9. The longest run with unchanged counters was 8 moves. The opening board had 15 legal choices and the smallest board choice set was 12. [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L199.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–4 moves across the three attempts. The smallest board choice set during play was 14. The solved routes left 10 / 9 / 10 moves.
- **Player approach.** Use a cleared Emerald lane to reach one of the two bottles early. After its discharge starts the paint, keep matching along the edge while advancing the sword racks.
- [LDPlayer opening](Openings/L199.webp) · [Unity and reference openings](../Gallery.html#level199)

<a id="level-200"></a>

### 200 · The First Clear Flow

**Severe.** Cameras, Lockers and Lanterns depend on the same limited power lanes. Releasing the reels opens space and also adds cleanup.

- **LDPlayer, seed 3175808783.** Ran out after 25/25 with 18 Locker jewels, 4 Watch Lanterns, 3 Cameras, 1 petal remaining. The first counter changed on move 6. The longest run with unchanged counters was 9 moves. The opening board had 6 legal choices and the smallest board choice set was 1. The petal goal first showed 4 petals after move 16 with 9 moves left. Unchanged goals throughout the attempt (3 Cameras). [Attempt record](E:/HOTR_BuildTemp/Chapter4FullReview/Android/L200.json)
- **Unity.** 0/3 forward-only clears. The longest span without recorded progress was 2–3 moves across the three attempts. The smallest board choice set during play was 1. The solved routes left 5 / 11 / 9 moves.
- **Player approach.** Use Reels to open the lanes shared by Cameras, Lockers and Lanterns. Match beside a Camera-caged power to free it, and hit a Lantern directly to break its beam. Look for powers that also reach new petals and the drop lanes.
- [LDPlayer opening](Openings/L200.webp) · [Unity and reference openings](../Gallery.html#level200)
