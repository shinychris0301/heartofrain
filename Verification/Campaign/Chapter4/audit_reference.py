"""Compare the serialized Unity assets with the reviewed Android coordinates and source hashes."""
import argparse
from collections import Counter, defaultdict
from hashlib import sha256
import importlib.util
import json
from pathlib import Path
import re

from author_levels import HERE, ROOT, LEVELS, GOALS, ch3, inputs


def read(path):
    return json.loads(path.read_bytes())


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def equal(actual, expected, label):
    if actual != expected:
        raise ValueError(f"{label}: {actual!r} differs from {expected!r}")


def cells(items, label):
    result = {(item["x"], item["y"]) for item in items}
    equal(len(result), len(items), label + " unique coordinates")
    return result


def pins(data):
    """Include nested reveal frames, prior ledgers and supplemental source pins."""
    if isinstance(data, dict):
        if "file" in data and "sha256" in data:
            yield data["file"], data["sha256"]
        for value in data.values():
            yield from pins(value)
    if isinstance(data, list):
        for value in data:
            yield from pins(value)


def actor_spec(command):
    staged = re.fullmatch(r"(reel|bar)([LTRB])(\d+)", command)
    if staged:
        prefix, direction, length = staged.groups()
        width, height = (int(length), 1) if direction in "LR" else (1, int(length))
        return "blossomreel" if prefix == "reel" else "emerald", width, height, direction
    if command in ("cabinet", "launcher", "camera", "swordrack", "springreservoir"):
        return command, 2, 2, ""
    if command in ("bottleH", "laser", "syrupbottle"):
        return ("syrupbottle", 2, 1, "") if command == "bottleH" else (command, 1, 2, "")
    return re.sub(r"\d+$", "", command), 1, 1, ""


def reference(rows, ledger, commands):
    mask = {(c, rows - r - 1) for r, line in enumerate(ledger["playable_rows"]) for c in line}
    actors, powers, groups, vaults = {}, {}, [], []
    regions = defaultdict(set)
    footprints = {}
    for command, *args in commands:
        if command == "vault":
            (row, col), = ch3.coordinates(args[:1])
            w, h = map(int, args[1].split("x"))
            coords = {(row, col)}
            family, direction = "referencevault", ""
            vaults.append((col, rows-row-h, w, h, args[2]))
        else:
            if args == ["all"]:
                coords = {(rows-1-y, x) for x, y in footprints}
            elif ":" in args[0]:
                coords = set(ch3.coordinates(args))
            else:
                region = set.union(*(regions[name] for name in args[0].split(",")))
                coords = {(rows-1-y, x) for x, y in region}
            points = {(c, rows-r-1) for r, c in coords}
            if command == "void":
                equal(points - mask, set(), "mask correction")
                mask -= points
                continue
            equal(points-mask, set(), command + " outside mask")
            if command == "ice":
                equal(points & regions["ice"], set(), "intersecting ice blocks")
                groups.append(frozenset(points))
            if command in ("ice", "soil", "paint", "empty", "armored", "shining", "exit", "concealedKnight", "concealedMummy", "spiketrap"):
                regions[command].update(points)
                continue
            if command in ("rocketV", "rocketH", "bomb"):
                for point in points:
                    equal(point in powers, False, "overlapping powers")
                    powers[point] = {"rocketH":4,"rocketV":5,"bomb":21}[command]
                continue
            family, w, h, direction = actor_spec(command)
        for row, col in coords:
            area = frozenset((c, rows-r-1) for r in range(row,row+h) for c in range(col,col+w))
            equal(area-mask, set(), "actor outside mask")
            equal(area & footprints.keys(), set(), "overlapping source actors")
            footprints.update(dict.fromkeys(area, family))
            regions[family].update(area)
            actors[area] = (family, direction, int(command[-1]) if family in ("crate","violet") else None)
    return mask, actors, powers, groups, vaults, regions


def catalog_footprint(actor, vaults):
    x, y, f = actor["x"], actor["y"], actor["family"]
    length = actor["hp"]
    horizontal, reverse = actor.get("horizontal",False), actor.get("reverse",False)
    direction = ""
    if f in ("emerald","blossomreel"):
        direction = ("R" if reverse else "L") if horizontal else ("T" if reverse else "B")
        dx, dy = (1,0) if horizontal else (0,1)
        sign = -1 if reverse else 1
        area = {(x+sign*dx*i,y+sign*dy*i) for i in range(length)}
    else:
        if f == "referencevault":
            vault, = [v for v in vaults if (v["x"],v["y"])==(x,y)]
            w,h = vault["width"], vault["height"]
        elif f in ("cabinet","swordrack","launcher","camera","springreservoir"):
            w,h = 2,2
        elif f == "laser" or f == "syrupbottle" and not horizontal:
            w,h = 1,2
        elif f == "syrupbottle":
            w,h = 2,1
        else:
            w,h = 1,1
        area = {(x+i,y+j) for i in range(w) for j in range(h)}
    return frozenset(area), (f, direction, length if f in ("crate","violet") else None)


def audit(n, commands, extras, source, ledger_directory=ch3.LEDGERS, goal_map=GOALS):
    chapter = (n-1)//50 + 1
    ledger_path = ledger_directory / f"Level{n}.json"
    ledger = read(ledger_path)
    path = LEVELS / f"C{chapter:02d}_L{n}.json"
    level = read(path)
    rows = ledger["geometry"]["rows"]
    dims = (ledger["geometry"]["cols"], rows, ledger["opening_moves"])
    equal((level["columns"],level["rows"],level["movesProposal"]), dims, "dimensions and move budget")
    version_key = {4:"chapterFourReferenceVersion", 5:"chapterFiveVersion", 6:"chapterSixVersion"}[chapter]
    equal((level["globalLevel"],level[version_key],level["id"]), (n,1,path.stem), "reference catalog binding")
    mask, actors, powers, groups, vaults, regions = reference(rows, ledger, commands)
    equal(cells(level["activeCells"], "active cells"),mask,"active mask")
    equal(cells(level["initialPowerUps"], "powers"), set(powers),"authored power positions")
    equal({(i["x"],i["y"]):i["kind"] for i in level["initialPowerUps"]},powers,"authored power directions")
    equal(cells(level.get("openingVacancies",[]),"vacancies"),regions["empty"],"opening vacancies")
    if chapter >= 5:
        equal(cells(level.get("spikeTrapCells", []), "trap layer"), regions["spiketrap"], "trap placements")
        beds = level.get("bloomBeds", [])
        equal(beds, extras.get("bloomBeds", []), "flower bed boundaries")
        attachments = [level.get("referenceVault", {})] + level.get("additionalReferenceVaults", [])
        hidden_blooms = {(p["x"],p["y"]) for v in attachments for p in v.get("payload",[]) if p["family"]=="bloom"}
        equal(set.union(set(), *(cells(b["cells"], "flower bed") for b in beds)), regions["bloom"] | hidden_blooms, "flower bed coverage")
    if chapter == 6:
        fixed_sources = regions["locker"] | regions["coil"]
        inlets = {(x,max(y for cx,y in mask if cx==x)) for x in {x for x,y in mask}}
        inlets |= {(x,y) for x,y in mask if (x,y+1) in fixed_sources and (x,y) not in fixed_sources}
        inlets |= {(c,rows-1-r) for r,c in ch3.coordinates(extras.get("additionalEntrances", []))}
        equal(cells(level["spawnPoints"], "refill entrances"), inlets, "reference refill entrances")
        equal({(o["x"],o["y"]):o["lampColors"] for o in level["obstacles"] if "lampColors" in o},
              {(o["x"],o["y"]):o["lampColors"] for o in extras.get("cabinetLamps",[])}, "colored cabinet lamps")
        equal(cells(level.get("concealedMummyCells",[]),"concealed mummies"),regions["concealedMummy"],"concealed mummy cells")
        equal(regions["concealedMummy"] - regions["violet"],set(),"mummies under Violet")
        equal(level.get("mummyReserveByColumn",[]),extras.get("mummyReserveByColumn",[]),"finite mummy supply lanes")
        if "mummyReserveByColumn" in level:
            equal(len(level["mummyReserveByColumn"]),dims[0],"finite mummy supply width")
        if "mummy" in {g["family"] for g in level["goals"]}:
            vault_defs = [level.get("referenceVault",{})] + level.get("additionalReferenceVaults",[])
            buried = [o for v in vault_defs for o in v.get("payload",[]) if o["family"]=="mummy"]
            authored = [o for o in level["obstacles"] if o["family"]=="mummy"] + buried
            equal({o["hp"] for o in authored}-{3},set(),"new mummy stage")
            supply = len(authored) + len(regions["concealedMummy"]) + sum(level.get("mummyReserveByColumn",[]))
            equal(supply,next(g["count"] for g in level["goals"] if g["family"]=="mummy"),"all sources of the mummy objective")
    equal(cells(level.get("concealedKnightCells",[]),"concealed Knights"),regions["concealedKnight"],"concealed Knights")
    equal(level.get("referenceKnightReserveByColumn",[]),extras.get("knightReserveByColumn",[]),"Knight supplies")
    if extras.get("leftFacingGuardians"):
        equal(cells(level.get("leftFacingGuardians",[]),"left-facing Guardians"),
              cells(extras["leftFacingGuardians"],"reference Guardians"),"Guardian direction")
    walls = level.get("frostWalls",[])
    actual_groups = [frozenset(cells(w["cells"],"ice group")) for w in walls]
    equal(Counter(actual_groups),Counter(groups),"individual frost footprints")
    actual_vaults = ([level["referenceVault"]] if "referenceVault" in level else []) + level.get("additionalReferenceVaults",[])
    equal(len(actual_vaults),len(vaults),"vault count")
    all_ice = set.union(set(),*groups)
    in_vault = set()
    colors = {1:"leaf",2:"heart",4:"sun",5:"water",6:"volt"}
    for i, (v, (x,y,w,h,recipe)) in enumerate(zip(actual_vaults,vaults)):
        equal((v["x"],v["y"],v["width"],v["height"]),(x,y,w,h),"vault bounds")
        equal(",".join(colors[p["color"]]+str(p["count"]) for p in v["phases"]),recipe,"vault phases")
        equal(sorted(v["payload"],key=lambda p:(p["x"],p["y"])),
              sorted(extras["vaultPayloads"][i] if "vaultPayloads" in extras else extras["vaultPayload"],
                     key=lambda p:(p["x"],p["y"])),"vault payload")
        equal(cells(v["payload"],"vault supply") - {(x+i,y+j) for i in range(w) for j in range(h)},set(),"vault payload bounds")
        in_vault.update((p["x"],p["y"]) for p in v["payload"] if p["family"]=="frosttrellis")
    exposed_ice = [p for p in level["obstacles"] if p["family"]=="frosttrellis"]
    equal(cells(exposed_ice,"exposed ice"),all_ice-in_vault,"visible ice")
    actors_from_asset = [p for p in level["obstacles"] if p["family"]!="frosttrellis"]
    buried_colors, inset_bombs = {}, set()
    for wall,group in zip(walls,actual_groups):
        insets = cells(wall.get("insetBombs",[]),"inset bombs")
        inset_bombs.update(insets)
        equal(cells(wall["payload"],"ice payload") - group - insets,set(),"payload in correct ice group")
        for part in wall["payload"]:
            if part["family"] == "gem":
                buried_colors[part["x"],part["y"]] = part["color"]
            else:
                actors_from_asset.append(part)
    reveal = extras.get("embeddedBombFloor",[])
    equal(inset_bombs,{p for p,k in powers.items() if k==21} if reveal else set(),"embedded bombs")
    equal(buried_colors,{(x,rows-1-r):ch3.chapter_two.COLORS[s] for r,row in enumerate(reveal)
                         for x,s in enumerate(row) if s!="#"},"embedded bomb reveal colors")
    found = [catalog_footprint(p,actual_vaults) for p in actors_from_asset]
    equal(Counter(found),Counter(actors.items()),"all actor families, stages, directions and cells")
    visible = Counter()
    for actor in level["obstacles"]:
        area, _ = catalog_footprint(actor,actual_vaults)
        visible.update(area)
    equal({point for point,count in visible.items() if count!=1},set(),"overlapping visible obstacle cells")
    equal(visible.keys() & powers.keys(),set(),"power sharing an opening obstacle cell")
    armored = set.union(set(),*(set(area) for p,(area,_) in zip(actors_from_asset,found)
                                if p["family"]=="emerald" and p.get("color")==3))
    expected_armor = set.union(set(),*(set(area) for area,(f,_,_) in actors.items() if f=="emerald" and area & regions["armored"]))
    equal(armored,expected_armor,"armored emeralds")
    occupied = set.union(set(),*actors.keys())
    regulars = mask-occupied-all_ice-regions["empty"]-powers.keys()
    equal(cells(level["initialTiles"],"starting tiles"),regulars,"regular tile positions")
    color_map = {1:"g",2:"r",4:"y",5:"b"}
    grid = source["colorGridTopDown"]
    known = 0
    for tile in level["initialTiles"]:
        actual = color_map[tile["color"]]
        reference_color = grid[rows-1-tile["y"]][tile["x"]]
        if reference_color != "?":
            equal(actual,reference_color,"visible opening color")
            known += 1
    goal_values = {g["family"]:g["count"] for g in level["goals"]}
    raw_goals = ledger.get("goals") or ledger["opening_goals"]
    equal(sorted(raw_goals.values()),sorted(goal_values.values()),"original HUD counts")
    equal(goal_values,extras.get("goals") or {goal_map[k.lower().replace("_","")]:v for k,v in raw_goals.items()},"goal identities")
    if "floor" in goal_values:
        equal(cells(level["coveredFloorCells"],"floor"),mask-regions["soil"] if regions["soil"] else regions["paint"],"floor coverage")
    original = ledger.get("native_opening") or ledger["reviewed_source"]
    native_path = extras.get("source",original["file"])
    equal(source["reference"],native_path,"reviewed reference image")
    source_hash = digest(ROOT/native_path)
    equal(source_hash,source["sha256"],"opening image hash")
    if "sha256" in extras:
        equal(source_hash,extras["sha256"],"pinned settled frame")
    supports = {}
    for name,pin in list(pins(ledger))+list(pins(extras)):
        hashed = digest(ROOT/name)
        equal(hashed,pin.lower(),"pinned source "+name)
        if name != native_path:
            supports[name]=hashed
    for name in extras.get("evidence",[]):
        supports[name] = digest(ROOT/name)
    ranges = defaultdict(list)
    for witness in extras.get("witnesses", []):
        if "start" in witness:
            ranges[witness["file"]].append([witness["start"], witness["end"]])
    for clip in extras.get("clips", []):
        begin, end = clip["startSeconds"], clip["endSeconds"]
        if not 0 <= begin < end:
            raise ValueError(f"{n} has an invalid footage interval")
        ranges[clip["file"]].append([begin, end])
    clips = {path: spans if chapter == 6 else spans[-1] for path, spans in ranges.items()}
    return dict(level=n,cells=len(mask),moves=level["movesProposal"],obstacleAnchorsExcludingIce=len(actors),
                frostBlocks=len(groups),frostCells=len(all_ice),visibleRegularColors=known,
                obscuredRegularColors=len(regulars)-known,definitionSHA256=digest(path),
                ledger=ledger_path.relative_to(ROOT).as_posix(),ledgerSHA256=digest(ledger_path),
                openingSHA256=source_hash,supportingSources=supports,**({"clipRanges":clips} if clips else {}))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--chapter", type=int, choices=(4, 5, 6), default=4)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    first = (args.chapter - 1)*50 + 1
    directory = HERE.parent / f"Chapter{args.chapter}"
    parts = (f"{first}_{first+24}", f"{first+25}_{first+49}")
    placements, extras = inputs(directory, parts)
    ledgers, goal_map = ch3.LEDGERS, GOALS
    if args.chapter >= 5:
        spec = importlib.util.spec_from_file_location("chapter_author", directory/"author_levels.py")
        chapter_author = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(chapter_author)
        ledgers, goal_map = chapter_author.LEDGERS, chapter_author.GOALS
    by_level = {s["level"]:s for s in read(directory/"Sources.json")}
    results = []
    for n in range(first, first+50):
        try:
            results.append(audit(n,placements[n],extras.get(str(n),{}),by_level[n],ledgers,goal_map))
        except (ValueError, KeyError) as error:
            raise SystemExit(f"Level {n} · {error}") from error
    data = {"verification":"Source photograph hashes and serialized Unity level definitions", "levels":results}
    out = directory/"ReferenceAudit.json"
    if args.check:
        equal(read(out),data,"retained audit")
    else:
        out.write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(f"Matched {len(results)} openings and {sum(r['cells'] for r in results)} playable cells.")


if __name__ == "__main__":
    main()
