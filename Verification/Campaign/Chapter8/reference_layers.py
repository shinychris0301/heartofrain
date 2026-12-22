"""Layer and refill configurations for the surveyed Chapter 8 openings."""

import json
from pathlib import Path


REFERENCE = Path(__file__).resolve().parents[2] / "Evidence/MatchVillains237/Derived/Campaign301_400"


def configure(number, level, layout, detail):
    """Translate surveyed top-down coordinates to board coordinates at the data boundary."""
    height = level["rows"]
    kinds = {tuple(record["cell"]): record["kind"] for record in detail["cells"]}
    active = set(kinds)
    goals = layout["goals"]

    def cells(points):
        return [dict(x=c, y=height - 1 - r) for r, c in sorted(points)]

    def matching(*names):
        return {p for p, kind in kinds.items() if kind in names}

    def check(points, count, label):
        if len(points) != count or not points <= active:
            raise ValueError(f"Level {number} {label}: {len(points)} cells for goal {count}")

    if "Soil" in goals:
        if number == 355:
            # The opening and case releases show Soil under both upper cases and Bells.
            soil = active - matching("Camera", "Pink Diamond case, opening dial 6")
        elif number == 362:
            soil = {p for p in active if p[1] >= 5}
        elif number == 365:
            soil = active - {tuple(p) for p in layout["previously_exposed_key_cells"]}
        elif number == 374:
            study = json.loads((REFERENCE / "OpeningDetails/Level374Soil.json").read_bytes())
            soil = {tuple(p) for p in study["positions"]}
        elif number == 384:
            soil = active - matching("Regular tile")
        elif number == 395:
            # The strip behind the three jewel cases has no Soil. The five-column
            # bank starts brown except for the exposed connector below the first key.
            soil = {p for p in active if p[1] >= 4} - {(4, 7)}
        else:
            raise ValueError(f"Missing Soil survey for {number}")
        check(soil, goals["Soil"], "Soil")
        level.update(soilMode=True, soilStartsBare=True, soilClearVersion443=1,
                     coveredFloorCells=cells(active - soil))

    if "Syrup" in goals:
        seeds = {tuple(p) for p in layout.get("syrup_seed_cells", [])}
        if number == 369:
            # Purple shows beneath the lower corner Crate seams and on both outside cells.
            seeds = {(r, c) for r in (9, 10) for c in (0, 1, 7, 8)}
        elif number == 388:
            seeds = matching("Mjolnir")
        check(seeds, len(active) - goals["Syrup"], "Syrup seeds")
        level.update(floorTransportVersion=3, coveredFloorCells=cells(seeds))

    if "SpikeTraps" in goals:
        traps = matching("Crowned Lion") if number == 380 else matching("Pink Diamond case")
        check(traps, goals["SpikeTraps"], "Spike Traps")
        level["spikeTrapCells"] = cells(traps)

    if number == 354:
        # The two outer Jester columns refill with Mummies as the heads retract.
        level["mummyReserveByColumn"] = [11, 0, 0, 0, 0, 0, 0, 0, 11]
    elif number == 372:
        for wall in level["frostWalls"]:
            wall["payload"] = [dict(p, family="crownlion", hp=2) for p in wall["cells"]]
    elif number == 373:
        level["concealedPumpkinCells"] = cells(matching("Purple Flower"))
    elif number == 381:
        # Fifteen Knights repeatedly occupy the three detached shapes. Split the
        # remaining supply in proportion to each lane's four, seven and four seats.
        level["referenceKnightReserve"] = 55
        level["referenceKnightReserveByColumn"] = [0, 0, 0, 0, 0, 0, 15, 25, 15]
        knights = matching("Knight")
        entrances = {p for p in knights if (p[0] - 1, p[1]) not in knights}
        spawns = {(height - 1 - p["y"], p["x"]) for p in level["spawnPoints"]}
        level["spawnPoints"] = cells(spawns | entrances)
        level["knightRefillEntrances"] = cells(entrances)
    elif number == 395:
        guardians = matching("Pink Diamond case")
        check(guardians, goals["Lions"], "concealed Guardians")
        level["concealedGuardianCells"] = cells(guardians)
