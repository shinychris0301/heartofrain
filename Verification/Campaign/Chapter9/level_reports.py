"""Compare committed Chapter 9 exports against the reference index, layouts and counts.

Read the exported JSON directly. The canonical coordinates in these checks are
the reference survey's top-down row/column pairs, independent of Unity's origin.
"""
import argparse
from collections import Counter
import csv
import hashlib
import importlib.util
import io
import json
from pathlib import Path

from author_levels import GOALS, LEVELS, REFERENCE

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("chapter_eight_reports", HERE.parent / "Chapter8/level_reports.py")
reports = importlib.util.module_from_spec(spec)
spec.loader.exec_module(reports)
LABELS = dict(reports.LABELS, snow="Snow cell", snowman="Raised snowman", blueprint="Blueprint",
              pin="Blueprint pin", bed="Snap Bloom bed")

# The HUD counts *outputs* for these objects. Count the sources independently
# in the opening or the first frame with the corresponding cover removed.
SOURCES = {
    "coil": {407:8, 427:4, 435:5, 447:4},
    "blossomreel": {408:3, 411:6, 415:9, 418:3, 428:6, 434:6, 436:4, 444:8},
    "ghostbox": {410:13, 417:21, 428:8, 433:7, 436:4, 446:4},
    "locker": {415:12, 440:4},
    "referencevault": {425:1, 440:4},
}
FIGURES = {401:16, 402:12, 403:12, 404:20, 410:32, 413:10, 414:32, 416:28, 418:38, 420:12, 423:18,
           426:38, 427:15, 429:15, 431:20, 433:15, 435:20, 436:24, 439:26, 442:11, 448:12, 450:12}
PINS = {405:[9,9,9], 410:[18], 415:[4,42,6], 425:[9], 430:[4,6], 435:[4,8], 445:[3,3,3], 450:[4,4,6]}
BEDS = {408:5, 427:30, 432:4, 438:1, 441:6, 443:27, 447:12}
KEYS = {420:5, 435:2, 450:3}
VAULTS = {425:{"coin","sculpture"}, 440:{"watchlantern","coin","stormbell"}}
UNDER_SHEETS = {
    405:{"ironseal"}, 410:{"ghostbox"}, 415:{"stormbell","crownlion","locker","blossomreel"},
    425:{"crownlion"}, 430:{"laser","watchlantern","mummy"}, 435:{"egg","coil"},
    445:{"camera","pumpkin","springreservoir"}, 450:{"stormbell"}
}


def read(path):
    return json.loads(path.read_bytes())


def surveyed(layout, active):
    n = layout["level"]
    counts = Counter()

    def add(family, count):
        if family in VAULTS.get(n,set()):
            scope = "Inside vault"
        elif family in UNDER_SHEETS.get(n,set()):
            scope = "Under blueprint"
        elif n == 408 and family == "ironseal":
            scope = "Refill"
        else:
            scope = "Opening"
        counts[scope, family] += count

    for name, count in layout["goals"].items():
        family = GOALS[name.lower()]
        if family in {"volt", "petal", "ghost", "lockergem"}:
            continue
        if name == "Soil":
            counts["Layer","soil"] = count
        elif name == "Syrup":
            counts["Layer","syrup"] = len(active) - count
        elif family in ("snow","spiketrap"):
            counts["Layer",family] = count
        elif family in ("sword","riverfish","rainlight"):
            kind, units = {"sword":("swordrack",10), "riverfish":("springreservoir",4),
                           "rainlight":("cabinet",4)}[family]
            if count % units:
                raise ValueError(f"{n}: non-integral cabinet count")
            add(kind, count // units)
        else:
            add(family,count)
    for family, table in SOURCES.items():
        if n in table:
            add(family,table[n])
    for key, table in (("snowman", FIGURES), ("diamondkey", KEYS)):
        if n in table:
            counts["Layer", key] = table[n]
    if n in BEDS:
        counts["Group","bed"] = BEDS[n]
    if "ice_opening_cells" in layout:
        counts["Group","frostwall"] = len(layout.get("ice_clusters",layout["ice_opening_cells"]))
    if n in PINS:
        counts["Layer","blueprint"] = len(PINS[n])
        counts["Layer","pin"] = sum(PINS[n])
    return counts


def authored(level, layout, active):
    n = level["globalLevel"]
    counts = Counter()

    def p(obj):
        return level["rows"] - 1 - obj["y"], obj["x"]

    def cells(objects):
        return {p(item) for item in objects}

    sheets = level.get("blueprints", [])
    covered = set()
    rectangles = []
    for sheet in sheets:
        r,c = p(sheet)
        region = {(r-i,c+j) for i in range(sheet["height"]) for j in range(sheet["width"])}
        if region - active or covered & region or cells(sheet["pins"]) - region:
            raise ValueError(f"{n} invalid blueprint geometry")
        covered.update(region)
        rectangles.append(region)
        counts["Layer","pin"] += len(sheet["pins"])
        counts["Layer","blueprint"] += 1
    if sorted(len(sheet["pins"]) for sheet in sheets) != sorted(PINS.get(n, [])):
        raise ValueError(f"{n} pin assignment")
    if "blueprint_coverage" in layout:
        for survey in layout["blueprint_coverage"].values():
            if set(map(tuple,survey)) not in rectangles:
                raise ValueError(f"{n} blueprint footprint")
    if "blueprint_pin_cells" in layout and set(map(tuple, layout["blueprint_pin_cells"])) != cells(
            pin for sheet in sheets for pin in sheet["pins"]):
        raise ValueError(f"{n} surveyed pin locations")
    for item in level["obstacles"]:
        counts["Under blueprint" if p(item) in covered else "Opening", item["family"]] += 1
    if "referenceKnightReserveByColumn" in level:
        counts["Refill","ironseal"] = sum(level["referenceKnightReserveByColumn"])
    for vault in [level.get("referenceVault",{}), *level.get("additionalReferenceVaults",[])]:
        counts.update(("Inside vault", o["family"]) for o in vault.get("payload", []))
    for key,family in (("diamondKeys","diamondkey"), ("snowCells","snow"), ("snowmanCells","snowman"),
                       ("spikeTrapCells","spiketrap")):
        if level.get(key):
            counts["Layer",family] = len(level[key])
            if len(cells(level[key])) != len(level[key]) or cells(level[key])-active:
                raise ValueError(f"{n} duplicate or off-board {key}")
    for key, family, group in (("bloomBeds","bloom","bed"),("frostWalls","frosttrellis","frostwall")):
        if key in level:
            counts["Group",group] = len(level[key])
            parts = [p(cell) for bank in level[key] for cell in bank["cells"]]
            anchors = cells(o for o in level["obstacles"] if o["family"] == family)
            if set(parts) != anchors or len(parts) != len(anchors):
                raise ValueError(f"{n} invalid grouping for {group}")
    if level.get("soilMode"):
        counts["Layer","soil"] = len(active - cells(level["coveredFloorCells"]))
    elif any(goal["family"] == "floor" for goal in level["goals"]):
        counts["Layer","syrup"] = len(level["coveredFloorCells"])

    def compare(field, group):
        if field in layout and set(map(tuple,layout[field])) != set(group):
            raise ValueError(f"{n} differing coordinates for {field}")

    for field, key in (("snowman_opening_cells","snowmanCells"),("opening_snow_cells","snowCells"),
                       ("syrup_seed_cells","coveredFloorCells"),("spike_trap_cells","spikeTrapCells")):
        compare(field,cells(level.get(key, [])))
    for field, family in (("opening_crate_cells","crate"), ("opening_hungry_flower_cells","bloom"),
                          ("ice_opening_cells","frosttrellis"), ("reviewed_coil_cells","coil"),
                          ("opening_egg_cells","egg"), ("opening_pumpkin_cells","pumpkin"),
                          ("pumpkin_opening_cells","pumpkin"), ("armadillo_opening_cells","millcart"),
                          ("opening_armadillo_cells","millcart")):
        compare(field,cells(o for o in level["obstacles"] if o["family"] == family))
    all_pieces = list(level["obstacles"])
    for vault in [level.get("referenceVault",{}), *level.get("additionalReferenceVaults",[])]:
        all_pieces.extend(vault.get("payload",[]))
    for field,family in (("camera_footprints","camera"), ("mjolnir_footprints","stormbell"),
                         ("water_tank_anchors","springreservoir"), ("sword_rack_footprints","swordrack"),
                         ("launcher_footprints","launcher"), ("opening_bulb_cabinet_anchors","cabinet"),
                         ("opening_bulb_shutter_anchors","cabinet")):
        compare(field,((r-1,c) for r,c in cells(o for o in all_pieces if o["family"] == family)))
    for kind, bank in layout.get("stationary_figure_banks", {}).items():
        family = {"Mummy":"mummy", "Sculpture":"sculpture", "Lion":"crownlion"}[kind]
        if cells(o for o in all_pieces if o["family"] == family) != set(map(tuple, bank)):
            raise ValueError(f"{n} {kind} bank")
    if "large_jewel_bank" in layout:
        if set(map(tuple,layout["large_jewel_bank"]["cells"])) != cells(
                o for o in all_pieces if o["family"] == "locker"):
            raise ValueError(f"{n} locker bank")
    if "ice_clusters" in layout:
        expected = {frozenset(map(tuple,cluster)) for cluster in layout["ice_clusters"]}
        actual = {frozenset(cells(group["cells"])) for group in level["frostWalls"]}
        if actual != expected:
            raise ValueError(f"{n} frost wall grouping")
    for family, tracks in (("blossomreel",layout.get("opening_jester_tracks",[])),
                           ("emerald",layout.get("emerald_gate",{}).get("footprints",[]))):
        if not tracks:
            continue
        lines = []
        for obj in level["obstacles"]:
            if obj["family"] == family:
                r,c = p(obj)
                dr,dc = (0,1) if obj["horizontal"] else (-1,0)
                sign = -1 if obj["reverse"] else 1
                lines.append([(r+i*dr*sign,c+i*dc*sign) for i in range(obj["hp"])])
        for track in tracks:
            expected = list(map(tuple,track))
            if expected not in lines and (family != "emerald" or expected[::-1] not in lines):
                raise ValueError(f"{n} {family} line {track}")
    if "data_keys_beneath_snow" in layout:
        if [(list(p(key)),list(p(key["cells"][1]))) for key in level["diamondKeys"]] != [
                (key["visible_end"],key["covered_end"]) for key in layout["data_keys_beneath_snow"]]:
            raise ValueError(f"{n} key orientation")
    if "exposed_opening_syrup" in layout:
        compare("exposed_opening_syrup", cells(level.get("openingVacancies", [])))
    if covered:
        records = read(HERE / "blueprint_contents.json")[str(n)]
        layers = {"tile":cells(level["initialTiles"]), "snow":cells(level.get("snowCells", [])),
                  "snowman":cells(level.get("snowmanCells", [])), "vacancy":cells(level.get("diamondKeys", [])),
                  "soil":active-cells(level.get("coveredFloorCells", [])),
                  "spiketrap":cells(level.get("spikeTrapCells", []))}
        for record in records:
            kind = record["family"]
            coords = layers.get(kind)
            if coords is None:
                coords = cells(obj for obj in level["obstacles"] if all(
                    obj.get(field) == value for field,value in record.items() if field != "cells"))
            if coords & covered != set(map(tuple,record["cells"])):
                raise ValueError(f"{n} {kind} contents under blueprint")
    return counts


def write_csv(name, table, check):
    stream = io.StringIO(newline="")
    csv.writer(stream, lineterminator="\n").writerows(table)
    path = HERE / name
    data = stream.getvalue()
    if not path.exists() or path.read_text(encoding="utf-8") != data:
        if check:
            raise ValueError(f"{name} needs regeneration")
        path.write_text(data, encoding="utf-8", newline="")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    geometry = [["Level","Reference columns","Reference rows","Reference playable cells",
                 "Current columns","Current rows","Current playable cells","Current matches mask"]]
    obstacles = [["Level","Obstacle","Scope","Reference count","Current","Exact count"]]
    index = {x["level"]: x for x in read(REFERENCE / "GoalMix.json")["levels"]}
    reveals = read(HERE / "Reveals.json")
    if {r["level"] for r in reveals} != set(PINS) | set(VAULTS) | {423, 439, 442}:
        raise ValueError("Incomplete blueprint, safe and snow evidence")
    for record in reveals:
        data = (HERE.parents[2] / record["path"]).read_bytes()
        if hashlib.sha256(data).hexdigest() != record["sha256"]:
            raise ValueError(f"Different reveal image for level {record['level']}")
    for n in range(401,451):
        layout = read(REFERENCE / index[n]["layout"])
        g = layout["geometry"]
        active = {(r,c) for r,row in enumerate(layout["playable_rows"]) for c in row}
        level = read(LEVELS / f"C09_L{n}.json")
        occupied = {(level["rows"]-1-p["y"], p["x"]) for p in level["activeCells"]}
        if (occupied != active or len(occupied) != len(level["activeCells"]) or g["rows"] != level["rows"]
                or g["cols"] != level["columns"] or len(active) != index[n]["board_cells"]):
            raise ValueError(f"{n} differs from physical board mask")
        geometry.append([n,g["cols"],g["rows"],len(active),level["columns"],level["rows"],len(occupied),"Yes"])
        if (level["movesProposal"] != layout["opening_moves"] or
                [(g["family"],g["count"]) for g in level["goals"]] !=
                [(GOALS[k.lower()],v) for k,v in layout["goals"].items()]):
            raise ValueError(f"{n} HUD differences")
        expected = surveyed(layout,active)
        actual = authored(level,layout,active)
        if expected != actual:
            raise ValueError(f"{n} missing {expected-actual}, extra {actual-expected}")
        for (scope,key),count in sorted(expected.items()):
            obstacles.append([n, LABELS[key], scope, count, actual[scope,key], "Yes"])
    write_csv("BoardGeometry.csv",geometry,args.check)
    write_csv("ObstacleCounts.csv",obstacles,args.check)
    print(f"Compared {len(geometry)-1} complete masks, {len(obstacles)-1} grouped counts and {len(reveals)} reveal hashes.")


if __name__ == "__main__":
    main()
