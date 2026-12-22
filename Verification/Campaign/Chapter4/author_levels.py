"""Build the Chapter 4 Unity definitions from the photographed Match Villains boards."""
import argparse
import hashlib
import importlib.util
import json
import re
from collections import defaultdict
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("chapter_three", HERE.parent / "Chapter3/build_levels.py")
ch3 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ch3)
LEVELS = ch3.DEST
NAMES = """Sluice Steps|Millpond Walk|Waterwheel Lane|Quiet Spillway|Brass Crossing|Orchard Latch|Gatekeeper's Path|Silver Runnel|Seed Canal|Forked Channel|Frost Trellis|Morning Thaw|Cistern Windows|Willow Spill|Sealed Watergate|White Reed Bend|Overgrown Rill|Copper Watermarks|Cottage Sluice|Frozen Orchard|Limewash Stones|Trellis Terrace|Pump House|Silted Arch|Upstream Gallery|Morning Reservoir|Reed-Cutter's Bank|Sunlit Glass|Blossom Nursery|Winter's Last Lock|Blossom Reel|Petal Ribbons|Orchard Windlass|Flower Gate|Watch Lantern|Lantern Bridge|Petals at the Gate|Thaw and Watch|Pollen Weir|The Gate at Dusk|Waterkeeper's Yard|Springwheel|Lock Tender's Steps|Willow and Ice|Floral Spillway|Canal at First Light|Petal Basin|Winter Gatehouse|Water on Stone|The First Clear Flow""".split("|")
GOALS = dict(ch3.GOAL_FAMILY, launcher="launcher", pinkgems="lockergem", pinkjewels="lockergem",
             icewall="frosttrellis", ice="frosttrellis", soil="floor", cats="sculpture",
             catsculptures="sculpture", coloredbulbs="rainlight",
             leaves="violet", purpleleaves="violet", police="watchlantern", purpledevices="camera",
             redfourportdevice="launcher", redfourportdevices="launcher", vacuum="camera",
             greencrystals="emerald", purplecanisters="camera", confetti="petal", confetticounteratentry="petal")
HP = dict(ch3.HP, watchlantern=2, frosttrellis=4)


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def inputs(directory=HERE, parts=("151_175", "176_200")):
    placements, sources = {}, {}
    for part in parts:
        current = None
        for line in (directory / f"placements{part}.txt").read_text(encoding="utf-8-sig").splitlines():
            line = line.partition("#")[0].strip()
            if line.startswith("["):
                current = int(line.strip("[]"))
                if current in placements:
                    raise ValueError(f"Duplicate level {current}")
                placements[current] = []
            elif line:
                placements[current].append(line.split())
        path = directory / f"sources{part}.json"
        if path.exists():
            sources.update(read_json(path))
    return placements, sources


def build(n, commands, extra, bank, *, ledger_dir=ch3.LEDGERS, names=NAMES, goal_map=GOALS):
    chapter = (n-1)//50 + 1
    ledger = read_json(ledger_dir / f"Level{n}.json")
    g = ledger["geometry"]
    rows, cols = g["rows"], g["cols"]
    def cell(pos):
        r, c = pos
        return dict(x=c, y=rows-1-r)
    def cells(region):
        return [cell(p) for p in sorted(region)]
    active = {(r,c) for r, line in enumerate(ledger["playable_rows"]) for c in line}
    for cmd, *fields in commands:
        if cmd == "void":
            active.difference_update(ch3.coordinates(fields))
    source = ledger.get("native_opening") or ledger["reviewed_source"]
    if hashlib.sha256((ROOT / source["file"]).read_bytes()).hexdigest() != source["sha256"].lower():
        raise ValueError(f"{n} opening source hash has changed")
    photo = extra.get("source", source["file"])
    photo_hash = hashlib.sha256((ROOT / photo).read_bytes()).hexdigest()
    if "sha256" in extra and photo_hash != extra["sha256"].lower():
        raise ValueError(f"L{n} reviewed photograph differs from its pinned hash")
    raw = ledger.get("goals") or ledger["opening_goals"]
    goals = extra.get("goals") or {goal_map[k.lower().replace("_","")]: v for k,v in raw.items()}
    owned, layers, actors, powers = {}, defaultdict(set), [], []
    soil, paint, vacant, exits, reserve_knights, buried_mummies = set(), set(), set(), set(), set(), set()
    frost, ice_cells, vaults, traps = [], set(), [], set()
    def add(family, pos, width=1, height=1, *, hp=None, **args):
        r,c = pos
        footprint = {(r+i,c+j) for i in range(height) for j in range(width)}
        if not footprint <= active or footprint & owned.keys():
            raise ValueError(f"L{n} {family} {pos} overlaps {footprint & owned.keys()} or void {footprint-active}")
        anchor = (r,c+width-1) if args.get("reverse") else (r+height-1,c)
        a = dict(**cell(anchor), family=family, hp=hp or HP.get(family,1), **args)
        actors.append(a)
        owned.update(dict.fromkeys(footprint,a))
        layers[family].update(footprint)
        return a
    for cmd, *fields in commands:
        if cmd == "void":
            continue
        if cmd == "vault":
            pos, = ch3.coordinates(fields[:1])
            w,h = map(int, fields[1].split("x"))
            colors = dict(ch3.COLORS, volt=6)
            phases = [dict(color=colors[k],count=int(v)) for k,v in re.findall(r"([a-z]+)(\d+)",fields[2])]
            a = add("referencevault",pos,w,h,hp=phases[0]["count"],color=phases[0]["color"])
            payload = extra["vaultPayloads"][len(vaults)] if "vaultPayloads" in extra else extra["vaultPayload"]
            vaults.append(dict(x=a["x"],y=a["y"],width=w,height=h,phases=phases,payload=payload))
            continue
        if fields == ["all"]:
            region = set(owned)
        elif ":" not in fields[0]:
            region = set.union(*(layers[f] for f in fields[0].split(",")))
        else:
            region = set(ch3.coordinates(fields))
        if not region <= active:
            raise ValueError(f"L{n} {cmd} outside mask at {region-active}")
        if cmd == "ice":
            if region & ice_cells:
                raise ValueError(f"L{n} overlapping ice walls")
            ice_cells.update(region)
            frost.append(dict(cells=cells(region), payload=[]))
        elif cmd == "spiketrap":
            traps.update(region)
        elif cmd in ("soil","paint","empty","exit","concealedKnight","concealedMummy"):
            dict(soil=soil,paint=paint,empty=vacant,exit=exits,concealedKnight=reserve_knights,
                 concealedMummy=buried_mummies)[cmd].update(region)
        elif cmd in ("armored","shining"):
            for p in region:
                owned[p]["color"] = 3 if cmd=="armored" else 1
        else:
            for pos in sorted(region):
                if cmd in ("rocketV","rocketH","bomb"):
                    powers.append(dict(**cell(pos),kind={"rocketH":4,"rocketV":5,"bomb":21}[cmd]))
                    vacant.add(pos)
                elif m := re.fullmatch(r"(reel|bar)([LTRB])(\d+)",cmd):
                    length = int(m[3])
                    horizontal = m[2] in "LR"
                    add("emerald" if m[1]=="bar" else "blossomreel",pos,length if horizontal else 1,
                        1 if horizontal else length,hp=length,horizontal=horizontal,reverse=m[2] in "RT",
                        **({"color":1} if m[1]=="bar" else {}))
                elif cmd == "springreservoir":
                    add(cmd,pos,2,2,hp=4)
                elif cmd == "bloom":
                    add(cmd,pos,hp=2)
                elif cmd == "mummy" and chapter == 6:
                    add(cmd,pos,hp=3)
                elif cmd in ("cabinet","swordrack","launcher","camera"):
                    add(cmd,pos,2,2)
                elif cmd in ("laser","syrupbottle","bottleH"):
                    add("syrupbottle" if cmd=="bottleH" else cmd,pos,2 if cmd=="bottleH" else 1,
                        1 if cmd=="bottleH" else 2, **({"horizontal":True} if cmd=="bottleH" else {}))
                elif m := re.fullmatch(r"(crate|violet)([1-4])",cmd):
                    add(m[1],pos,hp=int(m[2]))
                elif cmd in HP:
                    add(cmd,pos)
                else:
                    raise ValueError(f"Unknown L{n} placement {cmd}")
    for wall in frost:
        for loc in wall["cells"]:
            pos = rows-1-loc["y"],loc["x"]
            a = owned.get(pos)
            if a and a["family"]=="referencevault":
                if not any(o["family"]=="frosttrellis" and (o["x"],o["y"])==(loc["x"],loc["y"])
                           for v in vaults for o in v["payload"]):
                    raise ValueError(f"L{n} vault must reveal ice at {pos}")
                continue
            if a:
                if a["family"] not in ("egg","pumpkin","ironseal","ghostbox","crate","coin","violet"):
                    raise ValueError(f"L{n} unsupported frosted payload {a}")
                actors.remove(a)
                wall["payload"].append(a)
            actors.append(dict(**loc,family="frosttrellis",hp=4))
        layers["frosttrellis"].update((rows-1-p["y"],p["x"]) for p in wall["cells"])
    embedded = extra.get("embeddedBombFloor")
    if embedded:
        if len(frost)!=1: raise ValueError(f"L{n} embedded Bomb opening needs one wall")
        frost[0]["insetBombs"] = [dict(x=p["x"],y=p["y"]) for p in powers]
        for r,line in enumerate(embedded):
            for c,symbol in enumerate(line):
                if symbol!="#":
                    frost[0]["payload"].append(dict(**cell((r,c)),family="gem",hp=1,color=ch3.chapter_two.COLORS[symbol]))
    for power in powers:
        pos = rows-1-power["y"],power["x"]
        if pos in owned:
            item = owned[pos]
            if not embedded or power["kind"]!=21 or item["family"] not in ("egg","pumpkin") or item not in actors:
                raise ValueError(f"L{n} opening power overlaps {item}")
            actors.remove(item)
            frost[0]["payload"].append(item)
    seed = n*1000+37
    excluded = set(owned) | vacant | ice_cells
    with Image.open(ROOT / photo) as img:
        im = img.convert("RGB")
        grid = ["".join("#" if (r,c) not in active or (r,c) in excluded else
                        ch3.source_color(im,g["x0"]+c*g["dx"],g["y0"]+r*g["dy"],g["dx"],bank,False)
                        for c in range(cols)) for r in range(rows)]
    recovered = extra.get("colorRows") or extra.get("colorGridTopDown")
    if recovered:
        grid = recovered
        if len(grid)!=rows or any(len(row)!=cols for row in grid) or any(
                (grid[r][c]=="#") != ((r,c) not in active or (r,c) in excluded) for r in range(rows) for c in range(cols)):
            raise ValueError(f"L{n} recovered opening colors do not fit the free cells")
    colors = ch3.chapter_two.tile_colors(grid, set(), seed)
    fixed = layers["locker"] | layers["coil"]
    entrances = {(min(r for r,c0 in active if c0==c),c) for c in {c for r,c in active}}
    entrances.update((r,c) for r,c in active if (r-1,c) in fixed and (r,c) not in fixed)
    if "additionalEntrances" in extra:
        additional = set(ch3.coordinates(extra["additionalEntrances"]))
        if not additional <= active:
            raise ValueError(f"L{n} refill entrance outside mask")
        entrances.update(additional)
    if not exits:
        for _,c in layers["watchlantern"]:
            exits.add((max(r for r,c0 in active if c0==c),c))
    level = dict(id=f"C{chapter:02}_L{n}", name=names[(n-1)%50], globalLevel=n,columns=cols,rows=rows,
                 movesProposal=ledger["opening_moves"],difficulty="tutorial" if n in (161,181,185,201,231,235,261) else
                 "hard" if n%5==0 else "normal",retryOpeningStyle="fixed",tileSeed=seed,
                 retryOpeningSeeds=[n*1000+109,n*1000+173],tilePaletteVersion=1,activeColors=[1,2,4,5],
                 chapterTwoReferenceVersion=1,**({4:{"chapterFourVersion":1,"chapterFourReferenceVersion":1},
                     5:{"chapterFiveVersion":1},6:{"chapterSixVersion":1}}[chapter]),anchoredCrates=True,fallingEggs=True,
                 topFedGapTransit=True,activeCells=cells(active),spawnPoints=cells(entrances),deliveryExits=cells(exits),
                 initialTiles=[dict(**cell((r,c)),color=v) for (c,r),v in sorted(colors.items())],initialPowerUps=powers,
                 obstacles=actors,goals=[dict(family=k,count=v) for k,v in goals.items()])
    empty = vacant - {(rows-1-p["y"],p["x"]) for p in powers}
    if empty: level["openingVacancies"] = cells(empty)
    if frost: level["frostWalls"] = frost
    if traps: level["spikeTrapCells"] = cells(traps)
    if extra.get("bloomBeds"): level["bloomBeds"] = extra["bloomBeds"]
    for spec in extra.get("cabinetLamps", []):
        matching = [a for a in actors if (a["family"], a["x"], a["y"]) == ("cabinet", spec["x"], spec["y"])]
        colors = spec["lampColors"]
        if len(matching) != 1 or len(colors) != 4 or any(color not in (1, 2, 4, 5) for color in colors):
            raise ValueError(f"L{n} lamp colors must belong to a four-slot cabinet at its anchor")
        matching[0]["lampColors"] = colors
    if extra.get("pumpkinReserveByColumn"): level["pumpkinReserveByColumn"] = extra["pumpkinReserveByColumn"]
    if reserve_knights: level["concealedKnightCells"] = cells(reserve_knights)
    if buried_mummies:
        if not buried_mummies <= layers["violet"]:
            raise ValueError(f"L{n} concealed mummies must be under a Violet")
        level["concealedMummyCells"] = cells(buried_mummies)
    if "mummyReserveByColumn" in extra:
        level["mummyReserveByColumn"] = extra["mummyReserveByColumn"]
    if reserve := extra.get("knightReserveByColumn"):
        level.update(referenceKnightReserve=sum(reserve),referenceKnightReserveByColumn=reserve)
    if "knightEntrances" in extra:
        level["knightRefillEntrances"] = cells(ch3.coordinates(extra["knightEntrances"]))
    if "leftFacingGuardians" in extra:
        anchors = {(p["x"], p["y"]) for p in actors if p["family"] == "laser"}
        if any((p["x"], p["y"]) not in anchors for p in extra["leftFacingGuardians"]):
            raise ValueError(f"L{n} laser direction has no Guardian at its anchor")
        level["leftFacingGuardians"] = extra["leftFacingGuardians"]
    if vaults:
        level["referenceVault"] = vaults[0]
        if len(vaults)>1:
            level["additionalReferenceVaults"] = vaults[1:]
    if "floor" in goals:
        if soil:
            level.update(soilMode=True,soilStartsBare=True,soilClearVersion443=1)
            paint=active-soil
        else: level["floorTransportVersion"]=3
        if len(active)-len(paint)!=goals["floor"]:
            raise ValueError(f"L{n} floor layer {len(active)-len(paint)} != {goals['floor']}")
        level["coveredFloorCells"]=cells(paint)
    if layers["millcart"]: level.update(millCartEggSweep=True,millCartSweepVersion=1,turtleRollVersion=1)
    if layers["cabinet"]: level["cabinetColorVersion"]=1
    if layers["camera"]: level["cameraBindingVersion"]=1
    if layers["ghostbox"]: level["ghostReleaseLimitPerTurn"]=-1
    if layers["syrupbottle"]: level["timedSyrupDischarge"]=True
    if layers["laser"]: level.update(laserPowerBarriers=True,guardianSealVersion442=1,guardianRayDirection452=1)
    if any(p["family"]=="violet" and p["hp"]==2 for p in actors): level["flowerGrassBeds"]=True
    if any(p["family"]=="emerald" and p.get("color")==3 for p in actors): level["emeraldSleeveLayers"]=2
    receipt = dict(level=n,reference=photo,sha256=photo_hash,
                   ledger=f"Layouts/Level{n}.json",cells=len(active),colorGridTopDown=grid)
    if extra.get("notes"): receipt["notes"]=extra["notes"]
    return level, receipt


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    placements, extras = inputs()
    bank = ch3.templates()
    output, receipts = {}, []
    for n in range(151,201):
        level, receipt = build(n, placements[n], extras.get(str(n),{}),bank)
        output[LEVELS/f"C04_L{n}.json"]=level
        receipts.append(receipt)
    output[HERE/"Sources.json"]=receipts
    for path, obj in output.items():
        data=(json.dumps(obj,indent=2,ensure_ascii=False)+"\n").encode()
        if path.exists() and path.read_bytes()==data: continue
        if args.check: raise ValueError(f"{path.name} differs from its reference inputs")
        path.write_bytes(data)


if __name__=="__main__":
    main()
