"""Report surveyed and authored Chapter 8 geometry, visible obstacles and deferred supplies."""

import argparse
from collections import Counter
import csv
import io
import json
from pathlib import Path


HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[2] / "Unity/Assets/HeartOfTheRain"
REFERENCE = HERE.parents[1] / "Evidence/MatchVillains237/Derived/Campaign301_400"
LEGACY = ASSETS / "Resources"
REVISIONS = {
    "Original draft": LEGACY / "HOTR_LegacyLevelsChapterEight",
    "Count revision": LEGACY / "HOTR_LegacyLevelsChapterEightCounts",
    "Layout revision": LEGACY / "HOTR_LegacyLevelsChapterEightLayouts",
    "Current": ASSETS / "M47/Data/Levels",
}

# The native reference uses multiple captions for the same object across recordings.
CAPTIONS = {
    "stormbell": ("Mjolnir cabinet", "Closed Mjolnir cabinet", "Mjolnir"),
    "springreservoir": ("Water tank", "Water Tank", "Puffer Fish tank"),
    "emerald": ("Emerald and grinder", "Emerald shaft", "Emerald", "Horizontal spike", "Raised spike column"),
    "blossomreel": ("Extended Jester", "Upward-facing extended Jester", "Downward-facing extended Jester", "Jester"),
    "syrupbottle": ("Syrup jar case", "Horizontal Syrup jar case", "Closed vertical Syrup jar case", "Syrup Jar"),
    "cabinet": ("Bulb curtain", "Bulb cabinet"),
    "swordrack": ("Sword cabinet", "Closed Sword rack"),
    "frosttrellis": ("Ice", "Ice wall", "Ice slab"),
    "laser": ("Laser", "Vertical Laser"),
    "referencevault": ("Color vault", "Four-color door", "Red safe", "Yellow safe"),
    "diamondcase": ("Pink Diamond case", "Pink Diamond case, opening dial 1", "Pink Diamond case, opening dial 5",
                    "Pink Diamond case, opening dial 6"),
    "crate": ("Crate", "Reinforced crate"),
    "crownlion": ("Lion", "Crowned Lion"),
    "ghostbox": ("Ghost container", "Ghost source", "Capped Ghost case"),
    "violet": ("Purple Flower", "Purple Flowers"),
    "sculpture": ("Covered Sculpture", "Sculpture"),
    "coil": ("Coil", "Volt source"),
    "locker": ("Gold jewel locker", "Jewel locker"),
    "mummy": ("Mummy",), "egg": ("Egg",), "ironseal": ("Knight",), "pumpkin": ("Pumpkin",),
    "launcher": ("Launcher",), "watchlantern": ("Police",), "bloom": ("Hungry Flower",),
    "millcart": ("Armadillo",), "camera": ("Camera",),
    None: ("Regular tile", "TNT", "Orb", "Horizontal Rocket", "Vertical Rocket", "Snitch", "Lucky Snitch", "Flyer",
           "Tile obscured or unresolved", "White flight power with blue slits", "Data Key", "Green circuit plate",
           "Open purple floor"),
}
BY_CAPTION = {name: family for family, captions in CAPTIONS.items() for name in captions}
LABELS = {
    "blossomreel": "Blossom Reel", "cabinet": "Bulb Cabinet", "camera": "Camera", "referencevault": "Color Vault",
    "crate": "Crate", "crownlion": "Crowned Guardian", "egg": "Egg", "emerald": "Emerald",
    "frosttrellis": "Frost Trellis pane", "frostwall": "Frost Trellis wall", "locker": "Jewel Locker",
    "sculpture": "Kingfisher Sculpture", "ironseal": "Knight", "laser": "Laser", "mummy": "Linen Sprout",
    "pumpkin": "Pumpkin", "coil": "Rain Coil", "diamondcase": "Rose Jewel Case", "launcher": "Seed Launcher",
    "bloom": "Snap Bloom", "ghostbox": "Spirit Box", "springreservoir": "Spring Reservoir", "stormbell": "Storm Bell",
    "swordrack": "Sword Rack", "syrupbottle": "Syrup Bottle", "millcart": "Turtle", "violet": "Violet",
    "watchlantern": "Watch Lantern", "coin": "Coin", "soil": "Soil cell", "syrup": "Syrup seed",
    "diamondkey": "Rain Key", "spiketrap": "Briar Plate",
}
OPEN, GROUP, COVERED, SUPPLY, LAYER = "Opening", "Linked group", "Concealed", "Refill reserve", "Layer"


def surface_family(kind):
    return BY_CAPTION[kind]


def read(path):
    return json.loads(path.read_bytes())


def surveyed_counts(layout, detail):
    number = layout["level"]
    goals = layout["goals"]
    counts = Counter()
    for cell in detail["cells"]:
        family = surface_family(cell["kind"])
        if family and ("object_index" not in cell or family == "frosttrellis"):
            counts[OPEN, family] += 1
    for group in detail["groups"]:
        family = surface_family(group["kind"])
        if family != "frosttrellis":
            counts[OPEN, family] += 1
    if counts[OPEN, "frosttrellis"]:
        walls = layout.get("ice_clusters") or [
            group["footprint"] for group in detail["groups"] if surface_family(group["kind"]) == "frosttrellis"
        ]
        if sum(map(len, walls)) != counts[OPEN, "frosttrellis"]:
            raise ValueError(f"Level {number} has ambiguous Ice group coverage")
        counts[GROUP, "frostwall"] = len(walls)
    if "Soil" in goals:
        counts[LAYER, "soil"] = goals["Soil"]
    if "Syrup" in goals:
        counts[LAYER, "syrup"] = len(detail["cells"]) - goals["Syrup"]
    if "SpikeTraps" in goals:
        counts[LAYER, "spiketrap"] = goals["SpikeTraps"]
    # Connector totals are the sums of the independently observed opening case dials.
    if number in (355, 365, 370, 390, 395):
        counts[LAYER, "diamondkey"] = {355: 12, 365: 3, 370: 4, 390: 4, 395: 5}[number]
    if "Coins" in goals:
        counts[COVERED, "coin"] = goals["Coins"]
    if number == 360:
        counts[COVERED, "stormbell"] = len(layout["mjolnir_footprints"])
    elif number == 370:
        reveal = read(REFERENCE.parents[1] / "Setup/LowerDoor370/Reveal.json")
        for family, key in (("coil", "coil"), ("ironseal", "knights"), ("coin", "coins")):
            counts[COVERED, family] = len(reveal[key])
    elif number in (372, 395):
        counts[COVERED, "crownlion"] = goals["Lions"]
    elif number == 373:
        counts[COVERED, "pumpkin"] = goals["Pumpkins"]
    if number == 354:
        counts[SUPPLY, "mummy"] = goals["Mummies"] - counts[OPEN, "mummy"]
    elif number == 381:
        counts[SUPPLY, "ironseal"] = goals["Knights"] - counts[OPEN, "ironseal"]
    return counts


def authored_counts(level):
    counts = Counter((OPEN, p["family"]) for p in level["obstacles"])
    walls = level.get("frostWalls", [])
    if walls:
        counts[GROUP, "frostwall"] = len(walls)
    vaults = [level.get("referenceVault", {}), *level.get("additionalReferenceVaults", [])]
    for cover in [*walls, *vaults]:
        counts.update((COVERED, p["family"]) for p in cover.get("payload", []) if p["family"] != "gem")
    for family, field in (("crownlion", "concealedGuardianCells"), ("pumpkin", "concealedPumpkinCells")):
        if level.get(field):
            counts[COVERED, family] += len(level[field])
    for family, field in (("mummy", "mummyReserveByColumn"), ("ironseal", "referenceKnightReserveByColumn")):
        if level.get(field):
            counts[SUPPLY, family] = sum(level[field])
    for family, field in (("diamondkey", "diamondKeys"), ("spiketrap", "spikeTrapCells")):
        if level.get(field):
            counts[LAYER, family] = len(level[field])
    if level.get("soilMode"):
        counts[LAYER, "soil"] = len(level["activeCells"]) - len(level.get("coveredFloorCells", []))
    elif any(goal["family"] == "floor" for goal in level["goals"]):
        counts[LAYER, "syrup"] = len(level.get("coveredFloorCells", []))
    return counts


def dimensions_and_mask(level):
    height = level["rows"]
    mask = {(height - 1 - p["y"], p["x"]) for p in level["activeCells"]}
    if len(mask) != len(level["activeCells"]):
        raise ValueError(f"Duplicate playable cell in {level['id']}")
    return (level["columns"], height, len(mask)), mask


def export(path, columns, rows, check):
    output = io.StringIO(newline="")
    writer = csv.writer(output, lineterminator="\n")
    writer.writerow(columns)
    writer.writerows(rows)
    data = output.getvalue().encode()
    if check:
        if path.read_bytes() != data:
            raise ValueError(f"Out-of-date report: {path.name}")
    else:
        path.write_bytes(data)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    count_rows, geometry_rows = [], []
    for n in range(351, 401):
        layout = read(REFERENCE / f"Layouts/Level{n}.json")
        detail = read(REFERENCE / f"OpeningDetails/Level{n}Cells.json")
        if (layout["level"] != n or detail["level"] != n or layout["geometry"] != detail["geometry"] or
                layout["goals"] != detail["goals"]):
            raise ValueError(f"Level {n} has inconsistent reference ledgers")
        surveyed = surveyed_counts(layout, detail)
        levels = [read(folder / f"C08_L{n}.json") for folder in REVISIONS.values()]
        counts = [authored_counts(level) for level in levels]
        categories = set(surveyed).union(*counts)
        for group, family in sorted(categories, key=lambda pair: ((OPEN, GROUP, COVERED, SUPPLY, LAYER).index(pair[0]),
                                                                  LABELS[pair[1]])):
            key = group, family
            values = [counter[key] for counter in counts]
            target = surveyed[key]
            count_rows.append((n, LABELS[family], group, target, *values, "Yes" if target == values[-1] else "No"))
        grid = layout["geometry"]
        mask = {(r, c) for r, row in enumerate(layout["playable_rows"]) for c in row}
        if mask != {tuple(p["cell"]) for p in detail["cells"]} or len(mask) != len(detail["cells"]):
            raise ValueError(f"Level {n} has incomplete opening coverage")
        shape = grid["cols"], grid["rows"], len(mask)
        row = [n, *shape]
        for level in levels:
            dims, cells = dimensions_and_mask(level)
            row.extend((*dims, "Yes" if dims == shape and cells == mask else "No"))
        geometry_rows.append(row)

    export(HERE / "ObstacleCounts.csv", ["Level", "Obstacle", "Scope", "Reference count", *REVISIONS, "Exact count"],
           count_rows, args.check)
    geometry_fields = ["Level", "Reference columns", "Reference rows", "Reference playable cells"]
    for revision in REVISIONS:
        geometry_fields.extend(revision + " " + field for field in ("columns", "rows", "playable cells", "matches mask"))
    export(HERE / "BoardGeometry.csv", geometry_fields, geometry_rows, args.check)
    exact = sum(row[-1] == "Yes" for row in count_rows)
    masks = sum(row[-1] == "Yes" for row in geometry_rows)
    print(f"{masks}/50 exact masks; {exact}/{len(count_rows)} matching obstacle and layer counts.")
    if args.check and (masks != len(geometry_rows) or exact != len(count_rows)):
        raise ValueError("Current Chapter 8 geometry or counts differ from the reference")


if __name__ == "__main__":
    main()
