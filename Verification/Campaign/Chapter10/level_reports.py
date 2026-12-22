"""Compare Chapter 10 levels against the reference index, layouts and counts.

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

import numpy as np
from PIL import Image

from author_levels import goal_family, surveyed_mask, LEVELS, REFERENCE

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("chapter_eight_reports", HERE.parent / "Chapter8/level_reports.py")
reports = importlib.util.module_from_spec(spec)
spec.loader.exec_module(reports)
LABELS = dict(reports.LABELS, snow="Snow cell", snowman="Raised snowman", blueprint="Blueprint",
              pin="Blueprint pin", bed="Snap Bloom bed", coop="Coop", hen="Occupied coop",
              rocketH="Horizontal Rocket", rocketV="Vertical Rocket", bomb="Bomb")

# The HUD counts outputs. Count their sources separately in opening or reveal frames.
SOURCES = {
    "coil": {457:3, 464:2, 471:6, 478:4, 496:4},
    "blossomreel": {454:4, 465:3, 471:8, 475:1, 481:12, 485:4, 491:4},
    "ghostbox": {456:8, 467:14, 480:12, 499:25},
    "locker": {470:16, 485:8},
    "referencevault": {460:1, 480:2, 495:1},
}
FIGURES = {457:35, 460:20, 463:41, 467:2, 473:16, 483:35, 485:12, 490:27, 492:5, 498:24}
PINS = {455:[12], 465:[6], 470:[9,8,3], 480:[21], 490:[1,2,3], 495:[3,6]}
BEDS = {456:12, 468:6, 476:19, 482:6, 486:22, 492:5, 496:2}
WALLS = {458:4, 464:1, 488:1, 495:4}
KEYS = {470:5}
VAULTS = {460:{"coin","coop"}, 480:{"coin","ghostbox","laser","millcart"}, 495:{"coin","frosttrellis"}}
UNDER_SHEETS = {
    455:{"camera","syrupbottle","emerald"}, 465:{"ironseal","blossomreel"},
    470:{"locker","springreservoir","crate"}, 480:{"swordrack"}, 495:{"egg","cabinet"}
}
POWERS = {4:"rocketH", 5:"rocketV", 21:"bomb"}

# Column digits in successive rows of the reviewed frames, starting at row 0.
# These cover the visible banks missing explicit cell lists in the layout files.
# Inferred ground positions have a separate label in Layouts.md.
EXTRA = {
    454: {"egg":"012678/012678/012678/1267/1234567/1234567"},
    457: {"snow":"12345/12345/12345/12345/12345/12345/12345/12345/12345/12345"},
    460: {"vault":"678/678/678/678/678/678/678"},
    461: {"syrup":"////////46/46"},
    462: {"soil":"////234567/234567/123456/123456/0145/0145"},
    465: {"ironseal":"012/012/012/012/012/012/012/012", "blossomreel":"/////////012"},
    466: {"egg":"1357/0268/1357/0268/17"},
    467: {"snowman":"/////////17", "snow":"///1267/1267/1267/1267/12467/345/012345678/012345678"},
    468: {"syrup":"///01/01/01/01/01"},
    470: {"crate":"678/67/678/678/68/67/68/678/678/67/678"},
    471: {"blossomreel":"18/8/8//////0/0/07"},
    472: {"egg":"345/345/23456/23456"},
    473: {"snowman":"/8/8/5678/5/5/234/2/2/012", "snow":"/5678/5678/45678/345/2345/012345678/0125678/01256/01256"},
    474: {"violet":"34/34/34/34/34/01234567/01234567/34/34/34/34"},
    479: {"crate":"4/45/456/4567/45678//23456/3456/456/56/6"},
    480: {"vault":"0123/0123/0123/0123/0123/01234/01234/01234/01234/01234/01234",
          "millcart":"//12", "laser":"//////4//4//4"},
    482: {"pumpkin":"56/56/56/56/56/56/56/56/56","bloom":"234/234/234/234/234//234/234/234/234/234"},
    483: {"violet":"1357/1357/1357/1357/1357/1357/1357",
          "snowman":"02468/02468/02468/02468/02468/02468/02468",
          "snow":"02468/02468/02468/02468/02468/02468/02468///0178/0178"},
    484: {"sculpture":"/7/7/7/7/7/7/7/7/7/678"},
    485: {"egg":"34/34/345/3456/34567/345678/5678", "snowman":"///////234/234/234/234"},
    486: {"millcart":"//1/1", "bloom":"///////012345678/012345678/08/08"},
    487: {"crate":"////0123/0123/0123/0123/0123/03/03"},
    488: {"soil":"012/012/012678/012678/012678/012678/012678/012678/678/678"},
    490: {"snowman":"123/123/123//123/123/123//123/123/123", "snow":"123/123/123/12/123/123/123/12/123/123/123"},
    491: {"millcart":"/78"},
    492: {"crate":"////4/3456/23456/1234/1234/12", "bloom":"/4/34/234/123/012/01/0",
          "snowman":"01234", "snow":"01234/0123/012/01/0/78/78/56/56/3478/3478"},
    493: {"violet":"23456/1234567/012345678/012345678"},
    495: {"egg":"5678/45678/45678/45678/5678/012678/0123/034/034/4",
          "frosttrellis":"/////////5678/5678","vault":"//////5678/5678/5678/5678/5678"},
    496: {"bloom":"///////4567/01234567/012345/23"},
    497: {"millcart":"012", "soil":"012/012/012/012/012/012/012/012/012/012"},
    498: {"violet":"468/57/468/57/45678","snow":"12/0123/0123/12/12/12/12/0123/0123/12"},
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
        elif n == 481 and family == "crownlion":
            scope = "Refill"
        else:
            scope = "Opening"
        counts[scope, family] += count

    for name, count in layout["goals"].items():
        family = goal_family(n,name)
        if family in {"volt", "petal", "ghost", "lockergem", "goldenegg", "rewardcoin"}:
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
    if "chicken_coop_cells" in layout:
        add("coop",len(layout["chicken_coop_cells"]))
        if n!=460:
            counts["Opening","hen"] = len(layout["opening_occupied_chicken_coops"])
    if n==500:
        for family,count in (("laser",8), ("coin",9), ("rocketH",12), ("rocketV",12), ("bomb",10)):
            add(family,count)
    for family, table in SOURCES.items():
        if n in table:
            add(family,table[n])
    for key, table in (("snowman", FIGURES), ("diamondkey", KEYS)):
        if n in table:
            counts["Layer", key] = table[n]
    if n in BEDS:
        counts["Group","bed"] = BEDS[n]
    if n in WALLS:
        counts["Group","frostwall"] = WALLS[n]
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
        if sheet.get("cells"):
            mask = cells(sheet["cells"])
            if mask-region or len(mask)!=len(sheet["cells"]):
                raise ValueError(f"{n} sheet extends outside its bounding box")
            region = mask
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
    if "guardianReserveByColumn" in level:
        counts["Refill","crownlion"] = sum(level["guardianReserveByColumn"])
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
            anchors = cells(o for o in level["obstacles"] + level.get("referenceVault",{}).get("payload",[]) if o["family"] == family)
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
        if field in layout and (field=="opening_snow_cells" and n in (457,492,498) or
                                field=="syrup_seed_cells" and n==468):
            if set(map(tuple,layout[field]))-cells(level.get(key, [])):
                raise ValueError(f"{n} missing exposed layer {field}")
        else:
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
                         ("revealed_bulb_cabinet_anchors","cabinet")):
        compare(field,((r-1,c) for r,c in cells(o for o in all_pieces if o["family"] == family)))
    for kind, bank in layout.get("stationary_figure_banks", {}).items():
        if n==481 and kind=="Lion":
            if [sum(c==x for _,c in bank) for x in range(level["columns"])] != level["guardianReserveByColumn"]:
                raise ValueError("481 Guardian reserve by column")
            continue
        family = {"Mummy":"mummy","Sculpture":"sculpture","Lion":"crownlion","Knight":"ironseal"}[kind]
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
                           ("emerald",layout.get("emerald_gate",{}).get("footprints",layout.get("emerald_track_cells",[])))):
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
            if n==481:
                expected.reverse()
            if expected not in lines and (family != "emerald" or expected[::-1] not in lines):
                raise ValueError(f"{n} {family} line {track}")
    if "exposed_opening_syrup" in layout:
        compare("exposed_opening_syrup", cells(level.get("openingVacancies", [])))
    for field,family in (
        ("opening_armadillos","millcart"), ("opening_police","watchlantern"), ("police_reveal_cells","watchlantern"),
        ("opening_pumpkins","pumpkin"), ("opening_purple_flower_cells","violet"), ("flower_opening_cells","violet"),
        ("bottom_covered_cells","sculpture"), ("opening_sculpture_cells","sculpture"),
        ("opening_mummy_cells","mummy"), ("opening_lion_cells","crownlion"), ("ghost_container_cells","ghostbox"),
        ("chicken_coop_cells","coop"), ("opening_coin_cells","coin")
    ):
        compare(field,cells(o for o in all_pieces if o["family"] == family))
    if "pumpkin_bank" in layout:
        if set(map(tuple, layout["pumpkin_bank"]["cells"])) != cells(
                o for o in all_pieces if o["family"] == "pumpkin"):
            raise ValueError(f"{n} pumpkin bank")
    if "chicken_coop_cells" in layout:
        coops = {p(o):o["color"] for o in all_pieces if o["family"] == "coop"}
        compare("opening_occupied_chicken_coops", [p for p,bank in coops.items() if bank == 0])
        if n != 460:
            counts["Opening","hen"] = sum(v==0 for v in coops.values())
    if n == 500:
        counts.update(("Opening",POWERS[obj["kind"]]) for obj in level["initialPowerUps"])
        lasers = {(r,c) for r in range(2,10) for c in ([3] if r%2==0 else [5])}
        if (cells(o for o in all_pieces if o["family"]=="laser" and o["hp"]==1) != lasers or
                cells(level["leftFacingGuardians"]) != {p for p in lasers if p[1]==5}):
            raise ValueError("500 Laser direction or pairing")
    if n == 470 and cells(level["diamondKeys"]) != set(map(tuple,layout["right_reveal"]["data_key_cells"])):
        raise ValueError("470 Rain Key positions")
    if n == 465:
        lasers = [{p(o),(p(o)[0]-1,p(o)[1])} for o in all_pieces if o["family"]=="laser"]
        if [set(map(tuple,pair)) for pair in layout["spike_trap_footprints"]] != lasers:
            raise ValueError("465 vertical Laser positions")
    if "syrup_jar_footprints" in layout:
        jars = []
        for obj in all_pieces:
            if obj["family"]=="syrupbottle":
                r,c = p(obj)
                jars.append({(r,c),(r,c+1) if obj["horizontal"] else (r-1,c)})
        if [set(map(tuple,pair)) for pair in layout["syrup_jar_footprints"]] != jars:
            raise ValueError(f"{n} jar orientation")
    # Compare supplementary row lists with the exported Unity coordinates.
    regions = dict(snow=cells(level.get("snowCells", [])), snowman=cells(level.get("snowmanCells", [])))
    layers = cells(level.get("coveredFloorCells", []))
    if level.get("soilMode"):
        regions["soil"] = active-layers
    else:
        regions["syrup"] = layers
    if n in VAULTS:
        regions["vault"] = set()
        for vault in [level["referenceVault"], *level.get("additionalReferenceVaults",[])]:
            r,c = p(vault)
            regions["vault"].update((r-i,c+j) for i in range(vault["height"]) for j in range(vault["width"]))
    for label, sequence in EXTRA.get(n,{}).items():
        expected = {(r,int(c)) for r,row in enumerate(sequence.split("/")) for c in row}
        actual = regions.get(label,cells(o for o in all_pieces if o["family"]==label))
        if expected != actual:
            raise ValueError(f"{n} {label} row mismatch at {sorted(expected ^ actual)}")
    if n in (457,460,498) and regions["snowman"] != set(map(tuple, layout["opening_snow_cells"])):
        raise ValueError(f"{n} exposed Snowmen")
    if n==463 and regions["snowman"] != regions["snow"] - {
            (r+dy,c+dx) for r,c in layout["opening_bulb_cabinet_anchors"] for dy in (0,1) for dx in (0,1)}:
        raise ValueError("463 Snowmen around cabinets")
    return counts


def check_frame(record, layout, level):
    path = HERE.parents[2] / record["path"]
    if hashlib.sha256(path.read_bytes()).hexdigest() != record["sha256"]:
        raise ValueError(f"{path} changed")
    if "coopBank" not in record and not record.get("pinSurvey"):
        return
    with Image.open(path) as raw:
        image = np.asarray(raw.convert("RGB"))
    g, n = layout["geometry"], record["level"]

    def key(item):
        return level["rows"] - 1 - item["y"], item["x"]

    def center(row, col):
        return round(g["x0"] + col*g["dx"]), round(g["y0"] + row*g["dy"])

    if "coopBank" in record:
        # The white face and the red comb appear together only at a visible
        # occupied roost. Check vacant navy interiors independently.
        present, empty = set(), set()
        for row,col in layout["chicken_coop_cells"]:
            x,y = center(row,col)
            r,gc,b = image[y-42:y+12,x-24:x+24].transpose(2,0,1)
            comb = ((r>165)&(gc<100)&(b<95)).sum()
            face = ((gc>150)&(b>150)&(r>170)).sum()
            if comb>80 and face>110:
                present.add((row,col))
                continue
            r,gc,b = image[y-17:y+12,x-27:x+27].transpose(2,0,1)
            if ((r<30)&(gc<60)&(b>60)).sum()>860:
                empty.add((row,col))
        sources = level["obstacles"] + level.get("referenceVault",{}).get("payload",[])
        bank = {key(o):o["color"] for o in sources if o["family"]=="coop"}
        occupied = {p for p,v in bank.items() if v==record["coopBank"]}
        if occupied != present or set(bank)-occupied != empty:
            raise ValueError(f"{n} bank {record['coopBank']} at {path.name}")
    if record.get("pinSurvey"):
        # A visible orange head spans about 414 pixels in these source frames.
        # Count stacks at a single cell, including the partly clipped 495 pin.
        for region in layout["blueprint_coverage"].values():
            pins = Counter()
            for row,col in region:
                x,y = center(row,col)
                r,gc,b = image[y-47:y+47,x-47:x+47].transpose(2,0,1)
                area = ((r>210)&(gc>40)&(gc<170)&(b<70)).sum()
                pins[row,col] = round(area/414)
            positions = {tuple(p) for p in region}
            actual = Counter(key(p) for sheet in level["blueprints"] for p in sheet["pins"] if key(p) in positions)
            if +pins != actual:
                raise ValueError(f"{n} stacked pins in {path.name}")


def check_cutouts(records, layout):
    # Compare border and background against a settled opening, independent
    # of the active mask override. Each later frame follows the last sheet.
    cuts = sorted((r for r in records if "cutouts" in r), key=lambda r:r["cutouts"])
    if [r["cutouts"] for r in cuts] != [0,1,2,3,4]:
        raise ValueError("Missing 490 opening or post-refill evidence")
    g = layout["geometry"]
    baseline = {}
    for record in cuts:
        with Image.open(HERE.parents[2] / record["path"]) as raw:
            image = np.asarray(raw.convert("RGB"))
        for row in (3,7):
            x,y = round(g["x0"]+3*g["dx"]), round(g["y0"]+row*g["dy"])
            patch = image[y-44:y+44,x-44:x+44].astype(np.int16)
            r,gc,b = patch.transpose(2,0,1)
            gold = (r>180)&(gc>115)&(gc<230)&(b<70)
            edges = (gold[:12],gold[-12:],gold.T[:12],gold.T[-12:])
            center = patch[17:71,17:71]
            opening = baseline.setdefault(row,center)
            if (min(part.sum(axis=1).max() for part in edges)<75 or
                    np.abs(center-opening).mean()>=1):
                raise ValueError(f"490 cutout in row {row} differs in {record['path']}")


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
                 "Current columns","Current rows","Current playable cells","Current matches mask","Original ledger cells","Correction from footage"]]
    obstacles = [["Level","Obstacle","Scope","Reference count","Current","Exact count"]]
    index = {x["level"]: x for x in read(REFERENCE / "GoalMix.json")["levels"]}
    reveals = read(HERE / "Reveals.json")
    if {r["level"] for r in reveals if "pinSurvey" in r} != set(PINS):
        raise ValueError("Missing sheet pin evidence")
    for n in range(451,501):
        layout = read(REFERENCE / index[n]["layout"])
        g = layout["geometry"]
        active = surveyed_mask(n,layout)
        level = read(LEVELS / f"C10_L{n}.json")
        occupied = {(level["rows"]-1-p["y"], p["x"]) for p in level["activeCells"]}
        if (occupied != active or len(occupied) != len(level["activeCells"]) or g["rows"] != level["rows"]
                or g["cols"] != level["columns"] or sum(map(len,layout["playable_rows"])) != index[n]["board_cells"]):
            raise ValueError(f"{n} differs from physical board mask")
        geometry.append([n,g["cols"],g["rows"],len(active),level["columns"],level["rows"],len(occupied),"Yes",
                         index[n]["board_cells"], "r3c3 and r7c3 are cutouts" if n==490 else ""])
        if (level["movesProposal"] != layout["opening_moves"] or
                [(g["family"],g["count"]) for g in level["goals"]] !=
                [(goal_family(n,k),v) for k,v in layout["goals"].items()]):
            raise ValueError(f"{n} HUD differences")
        records = [r for r in reveals if r["level"]==n]
        if "chicken_coop_cells" in layout:
            if sorted(r["coopBank"] for r in records if "coopBank" in r) != list(range(4 if n==472 else 2)):
                raise ValueError(f"{n} missing coop frames")
        for record in records:
            check_frame(record,layout,level)
        if n == 490:
            check_cutouts(records,layout)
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
