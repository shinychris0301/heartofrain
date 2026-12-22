"""Build the 50 Chapter 7 TextAssets from the native mask and classified first-input records."""
import argparse
import csv
import hashlib
import importlib.util
import json
import re
import uuid
from collections import defaultdict
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
REFERENCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign301_400"
spec = importlib.util.spec_from_file_location("chapter_six", HERE.parent / "Chapter6/author_levels.py")
prior = importlib.util.module_from_spec(spec)
spec.loader.exec_module(prior)
LEVELS = prior.author.LEVELS
GOALS = dict(prior.GOALS, lionking="crownlion", lions="crownlion", pinkdiamond="diamondcase",
             pinkdiamonds="diamondcase", syrupjars="syrupbottle", spikes="spiketrap", pinkgems="lockergem",
             mummies="mummy", hungryflowers="bloom", ice="frosttrellis")
SINGLES = {"Crowned Lion":"crownlion", "Crate":"crate", "Covered Sculpture":"sculpture",
           "Hungry Flower":"bloom", "Egg":"egg", "Mummy":"mummy", "Armadillo":"millcart",
           "Pumpkin":"pumpkin", "Volt source":"coil", "Purple Flower":"violet",
           "Covered Purple Flower":"violet", "Knight":"ironseal", "Ghost container":"ghostbox",
           "Police":"watchlantern", "Gold jewel locker":"locker", "Ice":"frosttrellis"}
GROUPS = {"Curtained cabinet":"cabinet", "Closed sword cabinet":"swordrack", "Sword cabinet":"swordrack",
          "Pufferfish tank":"springreservoir", "Launcher":"launcher", "Camera":"camera", "Bulb curtain":"cabinet",
          "Horizontal Syrup Jar":"syrupbottle", "Covered Syrup Jar":"syrupbottle", "Vertical Laser":"laser"}
POWERS = {"TNT", "Orb", "Horizontal Rocket", "Vertical Rocket", "Snitch", "Lucky Snitch", "Winged power-up",
          "Winged power-up during entry", "Gold winged power-up", "White winged power-up"}
NAMES = ("The Crown Garden|The Riveted Gate|Three Silver Ribbons|The Frozen Arch|The Buried Jewel|"
         "The Ribbon Court|The Heron's Pool|The Pumpkin Stair|The Violet Arbor|The Twin Jewels|"
         "The Linen Stair|The Bank of Reeds|The Carver's Bridge|The Blossom Walk|Three Jewel Windows|"
         "The Orchard Pond|A Path Through Linen|The Ice Gardens|The Emerald Brook|The Jewel Stair|"
         "The Long Ribbon|The Divided Court|A Canopy of Blooms|The Frozen Crossing|The Carved Terrace|"
         "The Bottling Garden|Spirits in the Linen|The Lamplit Walk|The Four Pools|The Hidden Gallery|"
         "The Emerald Court|The Sword Garden|The Frozen Well|The Spring Bottles|Keys on the Stair|"
         "The Lantern Pavilion|The Carver's Court|The Flower Wall|The Emerald Pools|The Inner Treasury|"
         "The Linen Gardens|The Ice Stair|Rain over the Pond|The Twin Launchers|The Watchman's Stair|"
         "Across the Water|The Violet Pool|The Linen Passage|The Swordsmith's Store|The Jewel Garden").split("|")


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def components(points, linked):
    todo = set(points)
    result = []
    while todo:
        stack = [min(todo)]
        todo.remove(stack[0])
        region = []
        while stack:
            a = stack.pop()
            region.append(a)
            for dr, dc in ((1,0),(-1,0),(0,1),(0,-1)):
                b = a[0]+dr, a[1]+dc
                if b in todo and linked(a,b):
                    todo.remove(b)
                    stack.append(b)
        result.append(sorted(region))
    return result


def line_base(n, kind, r, c, horizontal):
    # The handle or red display is the anchor. Coordinates increase downward in the source.
    if "Emerald" in kind or kind.startswith("Horizontal housing"):
        if horizontal:
            return "right" if n == 303 or c > 3 else "left"
        return "top" if n == 331 and r >= 6 else "bottom"
    if horizontal:
        return "right" if (n == 314 or n == 321 and r <= 4 or n == 327 and c == 2 or
                           n == 336 and c > 0) else "left"
    return "top" if n in (314,350) or n == 346 and r == 0 else "bottom"


def checked_source(source):
    if hashlib.sha256((ROOT / source["file"]).read_bytes()).hexdigest() != source["sha256"].lower():
        raise ValueError(f"Original screen changed: {source['file']}")


def build(n, extra, difficulty):
    ledger = load(REFERENCE / "Layouts" / f"Level{n}.json")
    detail = load(REFERENCE / "OpeningDetails" / f"Level{n}Cells.json")
    checked_source(ledger["reviewed_source"])
    checked_source(detail["source"])
    g = ledger["geometry"]
    rows, cols = g["rows"], g["cols"]
    def cell(rc):
        return {"x":rc[1], "y":rows-1-rc[0]}
    def cells(points):
        return [cell(p) for p in sorted(points)]
    active = {(r,c) for r,row in enumerate(ledger["playable_rows"]) for c in row}
    kinds = {tuple(c["cell"]):c["kind"] for c in detail["cells"]}
    if active != kinds.keys() or len(kinds) != len(detail["cells"]) or g != detail["geometry"]:
        raise ValueError(f"L{n} cell map differs from its surveyed mask")
    if ledger["goals"] != detail["goals"] or ledger["opening_moves"] != detail["opening_moves"]:
        raise ValueError(f"L{n} HUD sources disagree")
    goals = {GOALS[k.lower()]:v for k,v in ledger["goals"].items()}
    groups = detail["groups"]
    seen = set()
    for i,group in enumerate(groups):
        occupied = {tuple(p) for p in group["footprint"]}
        recorded = {tuple(c["cell"]) for c in detail["cells"] if c.get("object_index") == i}
        if occupied != recorded or occupied & seen or any(kinds[p] != group["kind"] for p in occupied):
            raise ValueError(f"L{n} inconsistent group {i}")
        seen |= occupied
    hp = dict(prior.author.HP, crownlion=2, mummy=3, bloom=2, springreservoir=4, crate=extra.get("crateHp",1),
              violet=2 if n==317 else 1)
    obstacles, powers, vacancies, vaults = [], [], set(), []
    regions = defaultdict(set)
    cases = []
    def add(family,pos,points,**kwargs):
        o = dict(**cell(pos),family=family,hp=hp.get(family,1))
        o.update(kwargs)
        obstacles.append(o)
        regions[family].update(points)
        return o

    grid = [["#" for _ in range(cols)] for _ in range(rows)]
    for item in detail["cells"]:
        p = tuple(item["cell"])
        r,c = p
        kind = item["kind"]
        if p in seen:
            continue
        if kind in SINGLES:
            add(SINGLES[kind],p,[p])
        elif kind == "Regular tile":
            grid[r][c] = item["color"][0].lower()
        elif kind in POWERS:
            if n == 331:
                powers.append(dict(**cell(p),kind={"Horizontal Rocket":4,"Vertical Rocket":5}[kind]))
            else:
                grid[r][c] = "?"
        elif kind in ("Exposed Syrup", "Data Key", "Folded spike panel"):
            vacancies.add(p)
        else:
            raise ValueError(f"L{n} unknown cell {kind}")

    for group in groups:
        kind = group["kind"]
        region = sorted(tuple(p) for p in group["footprint"])
        r,c = min(region)
        rr,cc = max(region)
        w,h = cc-c+1,rr-r+1
        if set(region) != {(y,x) for y in range(r,rr+1) for x in range(c,cc+1)}:
            raise ValueError(f"L{n} nonrectangular body {kind}")
        anchor = (rr,c)
        if "Jester" in kind or "Emerald" in kind or kind.startswith("Horizontal housing"):
            family = "blossomreel" if "Jester" in kind else "emerald"
            side = line_base(n,kind,r,c,w>1)
            reverse = side in ("top","right")
            add(family,(r,cc) if reverse else anchor,region,hp=len(region),horizontal=w>1,reverse=reverse,
                **({"color":1 if n==319 else 3} if family=="emerald" else {}))
        elif kind.startswith("Pink Diamond"):
            quota = extra["dials"][len(cases)]
            cases.append(add("diamondcase",anchor,region,hp=quota))
        elif "vault, opening quota" in kind:
            quota = int(kind.rsplit(" ",1)[1])
            color = 2 if n==340 else 1
            phases = [dict(color=color,count=quota)]
            if n==340:
                phases.append(dict(color=4,count=15))
            add("referencevault",anchor,region,hp=quota,color=color)
            payload = []
            if n==330 and h==3:
                case = dict(**cell(anchor),family="diamondcase",hp=1)
                cases.append(case)
                payload.append(case)
            else:
                for p in region:
                    if n==330:
                        family = "mummy" if p[1]==1 and 1<=p[0]<=6 else "coin"
                    else:
                        family = "crownlion" if p[0]==7 or p[1] in (1,7) else "coin"
                    payload.append(dict(**cell(p),family=family,hp=hp[family]))
            vaults.append(dict(**cell(anchor),width=w,height=h,phases=phases,payload=payload))
        elif kind=="Green vertical source":
            # The original 3-cell annotation joins one upright bottle with the separate emitter below.
            add("syrupbottle",(r+1,c),region[:2])
            add("ghostbox",(rr,c),region[2:])
        elif kind in GROUPS:
            family = GROUPS[kind]
            add(family,anchor,region,**({"horizontal":True} if kind=="Horizontal Syrup Jar" else {}))
        else:
            raise ValueError(f"L{n} unknown grouped object {kind}")

    # Reuse the established deterministic fill for cells masked by event/owned starter deliveries.
    color_rows = ["".join(row) for row in grid]
    colors = prior.author.ch3.chapter_two.tile_colors(color_rows,set(),n*1000+37)
    fixed = regions["coil"] | regions["locker"]
    spawns = {(min(r for r,c0 in active if c0==c),c) for c in {c for r,c in active}}
    spawns.update((r,c) for r,c in active if (r-1,c) in fixed and (r,c) not in fixed)
    if n==346:
        spawns.update((min(r for r,c0 in active if r>=6 and c0==c),c) for c in range(cols) if any(c0==c and r>=6 for r,c0 in active))
    exits = {(max(r for r,c0 in active if c0==c),c) for _,c in regions["watchlantern"]}
    level = dict(id=f"C07_L{n}",name=NAMES[n-301],globalLevel=n,columns=cols,rows=rows,
                 movesProposal=ledger["opening_moves"],difficulty="tutorial" if n in (301,305) else
                 "hard" if difficulty=="Big Heist" else "normal",retryOpeningStyle="fixed",tileSeed=n*1000+37,
                 retryOpeningSeeds=[n*1000+109,n*1000+173],tilePaletteVersion=1,activeColors=[1,2,4,5],
                 chapterTwoReferenceVersion=1,chapterSevenVersion=1,anchoredCrates=True,fallingEggs=True,topFedGapTransit=True,
                 activeCells=cells(active),spawnPoints=cells(spawns),deliveryExits=cells(exits),
                 initialTiles=[dict(**cell((r,c)),color=v) for (c,r),v in sorted(colors.items())],initialPowerUps=powers,
                 obstacles=obstacles,goals=[dict(family=k,count=v) for k,v in goals.items()])

    if vacancies:
        level["openingVacancies"] = cells(vacancies)
    if vaults:
        level["referenceVault"] = vaults[0]
        if len(vaults)>1:
            level["additionalReferenceVaults"] = vaults[1:]
    if n in (310,315,340):
        traps = regions["diamondcase"] | {p for p,k in kinds.items() if k=="Folded spike panel"}
        if n==340:
            traps = {(r,c) for r in range(8,11) for c in range(2,7)}
        if len(traps) != goals["spiketrap"]:
            raise ValueError(f"L{n} trap count differs from the opening goal")
        level["spikeTrapCells"] = cells(traps)
    if cases:
        keys = []
        for obj,ends in zip(cases,extra["keys"],strict=True):
            if obj["hp"] != len(ends):
                raise ValueError(f"L{n} case quota differs from key supply")
            for r,c,dr,dc in ends:
                endpoint = (r,c)
                mate = (r+dr,c+dc)
                if abs(dr)+abs(dc)!=1 or endpoint not in active or mate not in active:
                    raise ValueError(f"L{n} invalid key {endpoint}–{mate}")
                keys.append(dict(**cell(endpoint),caseX=obj["x"],caseY=obj["y"],cells=[cell(mate),cell(endpoint)]))
        if len({(p["x"],p["y"]) for key in keys for p in key["cells"]}) != 2*len(keys):
            raise ValueError(f"L{n} overlapping keys")
        level["diamondKeys"] = keys
    if n==303:
        level["concealedGuardianCells"] = cells((r,c) for r in (8,9,10) for c in range(3))
    if n==309:
        level["guardianReserveByColumn"] = [6,6,0,0,0,0,0,0,0]
        level["pumpkinReserveByColumn"] = [0,0,0,0,0,0,0,10,10]
    if n==327:
        level["concealedMummyCells"] = cells(regions["ghostbox"])
    if "Soil" in ledger["goals"]:
        soil = (active-{p for p in active if p[0]<=2 and not 3<=p[1]<=5}-regions["diamondcase"] if n==305 else
                regions["emerald"] if n==310 else {p for p,k in kinds.items() if k=="Regular tile"} if n==315 else
                regions["mummy"] if n==317 else regions["crownlion"]|regions["launcher"] if n==322 else
                active if n==325 else regions["referencevault"] if n==330 else
                regions["frosttrellis"]|regions["springreservoir"] if n==333 else
                regions["watchlantern"]|regions["frosttrellis"]|regions["bloom"]|regions["camera"])
        if len(soil)!=goals["floor"]:
            raise ValueError(f"L{n} soil mask has {len(soil)} cells for {goals['floor']} goal")
        level.update(soilMode=True,soilStartsBare=True,soilClearVersion443=1,coveredFloorCells=cells(active-soil))
    elif "Syrup" in ledger["goals"]:
        seeded = ledger.get("syrup_seed_cells",[])
        if n==323:
            # The two uncovered bottom cells continue beneath the adjacent four-cell curtain.
            seeded = [(r,c) for r in (8,9,10) for c in (5,6)]
        if n in (328,347):
            layer = load(REFERENCE/"OpeningDetails"/f"Level{n}Syrup.json")
            checked_source(layer["source"])
            seeded = layer["cells"]
        if len(active)-len(seeded)!=goals["floor"]:
            raise ValueError(f"L{n} syrup mask differs from goal")
        level.update(floorTransportVersion=3,coveredFloorCells=cells(tuple(p) for p in seeded))
    with Image.open(ROOT/detail["source"]["file"]) as source_image:
        pix = np.asarray(source_image.convert("RGB"),dtype=float)
        def boundary(a,b):
            r,c = (a[0]+b[0])/2,(a[1]+b[1])/2
            x,y = round(g["x0"]+c*g["dx"]),round(g["y0"]+r*g["dy"])
            if a[0]==b[0]:
                return pix[y-8:y+9,x-3:x+4,:]
            return pix[y-3:y+4,x-8:x+9,:]
        if regions["frosttrellis"]:
            explicit = ledger.get("ice_clusters")
            if n==342:
                explicit = load(REFERENCE/"OpeningDetails/Level342Ice.json")["ice_clusters"]
            sets = [[tuple(p) for p in group] for group in explicit] if explicit else components(
                regions["frosttrellis"], lambda a,b: boundary(a,b)[:,:,1].mean()>165)
            if set().union(*(set(w) for w in sets))!=regions["frosttrellis"]:
                raise ValueError(f"L{n} frost map differs from opening")
            level["frostWalls"] = [dict(cells=cells(points),payload=[]) for points in sets]
        if regions["bloom"]:
            def same_bed(a,b):
                rgb = boundary(a,b)
                return ((rgb[:,:,0]>150)&(rgb[:,:,0]>rgb[:,:,1]+10)&(rgb[:,:,1]>rgb[:,:,2]+25)).mean()<.23
            beds = components(regions["bloom"],same_bed)
            level["bloomBeds"] = [dict(cells=cells(points)) for points in beds]
    for family, flags in (
        ("cabinet",dict(cabinetColorVersion=1)),("camera",dict(cameraBindingVersion=1)),
        ("ghostbox",dict(ghostReleaseLimitPerTurn=-1)),("syrupbottle",dict(timedSyrupDischarge=True)),
        ("laser",dict(laserPowerBarriers=True,guardianSealVersion442=1,guardianRayDirection452=1)),
        ("millcart",dict(millCartEggSweep=True,millCartSweepVersion=1,turtleRollVersion=1))):
        if regions[family]:
            level.update(flags)
    if n==317:
        level["flowerGrassBeds"] = True
    if regions["emerald"] and n!=319:
        level["emeraldSleeveLayers"] = 2
    receipt = dict(level=n,reference=detail["source"]["file"],sha256=detail["source"]["sha256"],
                   cells=len(active),colorGridTopDown=color_rows,details=f"OpeningDetails/Level{n}Cells.json",
                   ledger=f"Layouts/Level{n}.json")
    if extra.get("notes"):
        receipt["notes"] = extra["notes"]
    return level,receipt


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check",action="store_true")
    args = parser.parse_args()
    extras = load(HERE/"reviewed_layers.json")
    with (REFERENCE/"StudyIndex.csv").open(encoding="utf-8-sig",newline="") as stream:
        index = {int(row["level"]):row for row in csv.DictReader(stream)}
    meta = (LEVELS/"C06_L300.json.meta").read_text(encoding="utf-8")
    outputs = {}
    receipts = []
    for n in range(301,351):
        level,receipt = build(n,extras.get(str(n),{}),index[n]["home_difficulty"])
        path = LEVELS / (level["id"]+".json")
        outputs[path] = prior.json_bytes(level)
        guid = uuid.uuid5(uuid.NAMESPACE_URL,"heartoftherain/chapter7/"+path.name).hex
        outputs[path.with_suffix(".json.meta")] = re.sub(r"(?m)^guid: .*$","guid: "+guid,meta).encode()
        receipt["definitionSHA256"] = hashlib.sha256(outputs[path]).hexdigest()
        receipts.append(receipt)
    outputs[HERE/"Sources.json"] = prior.json_bytes(receipts)
    for path,data in outputs.items():
        prior.chapter_five.write(path,data,args.check)
    print(f"Verified {len(receipts)} boards, {sum(r['cells'] for r in receipts)} physical cells.")


if __name__=="__main__":
    main()

