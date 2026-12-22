"""Compare native opening snapshots with the independently surveyed Match Villains cells."""
import argparse
from collections import Counter, defaultdict
import hashlib
import json
from pathlib import Path
import re
import zipfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
REF = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign301_400"
GAME = ROOT / "Unity/Assets/HeartOfTheRain"
LEVELS = GAME / "M47/Data/Levels"
ARCHIVE = HERE / "Review/NativeOpeningSnapshots.zip"
RECEIPT = HERE / "Review/ReferenceAudit.json"

# Translations describe visible surfaces. The audit never imports the level generator.
FAMILIES = {
    "Crowned Lion":"crownlion", "Crate":"crate", "Covered Sculpture":"sculpture", "Hungry Flower":"bloom",
    "Egg":"egg", "Mummy":"mummy", "Armadillo":"millcart", "Pumpkin":"pumpkin", "Volt source":"coil",
    "Purple Flower":"violet", "Covered Purple Flower":"violet", "Knight":"ironseal", "Ghost container":"ghostbox",
    "Police":"watchlantern", "Gold jewel locker":"locker", "Ice":"frosttrellis", "Curtained cabinet":"cabinet",
    "Bulb curtain":"cabinet", "Closed sword cabinet":"swordrack", "Sword cabinet":"swordrack",
    "Pufferfish tank":"springreservoir", "Launcher":"launcher", "Camera":"camera", "Horizontal Syrup Jar":"syrupbottle",
    "Covered Syrup Jar":"syrupbottle", "Vertical Laser":"laser", "Extended Jester":"blossomreel","Jester":"blossomreel",
    "Horizontal housing with red display":"emerald", "Horizontal Emerald housing":"emerald", "Vertical Emerald housing":"emerald",
    "Vertical Emerald":"emerald", "Pink Diamond case":"diamondcase", "Pink Diamond case, opening dial 3":"diamondcase",
}
GOALS = {
    "LionKing":"crownlion","Lions":"crownlion","Crates":"crate","Balloons":"rainlight","Bulbs":"rainlight",
    "Emeralds":"emerald","Ghosts":"ghost","SyrupJars":"syrupbottle","Bottles":"syrupbottle","Ice":"frosttrellis",
    "Syrup":"floor","Soil":"floor","PinkDiamond":"diamondcase","PinkDiamonds":"diamondcase","Confetti":"petal",
    "Swords":"sword","HungryFlowers":"bloom","Sculptures":"sculpture","Launchers":"launcher","Launcher":"launcher",
    "Eggs":"egg","PufferFish":"riverfish","Pumpkins":"pumpkin","Mummies":"mummy","Armadillos":"millcart",
    "Volts":"volt","PurpleFlowers":"violet","SpikeTraps":"spiketrap","Spikes":"spiketrap","Knights":"ironseal",
    "Lasers":"laser","Cameras":"camera","PinkGems":"lockergem","Police":"watchlantern","Coins":"coin",
}
COLORS = {"Green":1,"Red":2,"Yellow":4,"Blue":5}
POWERS = {"TNT","Orb","Vertical Rocket","Horizontal Rocket","Lucky Snitch","Snitch","Winged power-up",
          "Winged power-up during entry","Gold winged power-up","White winged power-up"}
LAYERS = {"Folded spike panel":"spikeTrapCells","Data Key":"diamondKeyCells","Exposed Syrup":"coveredFloorCells"}
# Top-left coordinates in the surveyed row/column system. L305's dial is 11 after the first key.
CASE_DIALS = {305:{(6,3):12},310:{(5,0):3,(5,6):3},315:{(1,4):1,(4,4):3,(7,4):1},
              320:{(7,1):3,(7,6):2},325:{(3,2):1,(6,2):3},335:{(1,5):1,(8,1):3},350:{(6,1):3,(6,5):3}}


def load(path):
    return json.loads(path.read_bytes())


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def equal(actual, expected, context):
    if actual != expected:
        raise ValueError(f"{context}: observed {actual}, expected {expected}")


def release_parity():
    audit_path = HERE.parent / "Release422/PackageAudit.json"
    audit = load(audit_path)
    equal(audit["status"], "PASS", "release audit")
    catalog = (GAME / "M48/M48Chapter01Boards.asset").read_bytes()
    pattern = rb"(?m)^  levels:\r?\n((?:  - \{fileID: 4900000, guid: [a-f0-9]{32}, type: 3\}\r?\n)+)"
    matches = list(re.finditer(pattern,catalog))
    equal(len(matches), 1, "live catalog level binding section")
    section = matches[0]
    bindings = section[1].splitlines(keepends=True)
    equal(len(set(line.rstrip() for line in bindings)),len(bindings),"unique level bindings")
    lines = bindings[:350]
    equal(len(lines),350,"catalog bindings through Chapter 7")
    retained = audit["campaign"]["orderedLevelDefinitions"]
    equal([row["level"] for row in retained],list(range(1,301)),"release catalog order")
    for n,line in enumerate(lines,1):
        source = LEVELS / f"C{(n-1)//50+1:02}_L{n:03}.json"
        guid = re.search(rb"(?m)^guid: ([0-9a-f]{32})\r?$",source.with_suffix(".json.meta").read_bytes())[1].decode()
        equal(re.search(rb"guid: ([0-9a-f]{32})",line)[1].decode(),guid,f"L{n} source/binding GUID")
        if n <= 300:
            row = retained[n-1]
            equal((guid,sha(source)),(row["guid"],row["sha256"]),f"L{n} signed release parity")
    original = catalog[:section.start(1)] + b"".join(lines[:300]) + catalog[section.end(1):]
    digest = hashlib.sha256(original).hexdigest()
    equal(digest,audit["campaign"]["catalogSourceSHA256"],"catalog with all post-release bindings removed")
    return {"build":422,"signedAPK":audit["apk"],"apkSHA256FromReleaseAudit":audit["apkSHA256"].lower(),
            "releaseAuditSHA256":sha(audit_path),"unchangedLevelPayloads":300,"matchingOrderedGUIDs":300,
            "currentBindings":350,"catalogWithAppendRemovedSHA256":digest}


def check_level(n, snap_bytes):
    layout_path = REF / "Layouts" / f"Level{n}.json"
    detail_path = REF / "OpeningDetails" / f"Level{n}Cells.json"
    layout = load(layout_path)
    detail = load(detail_path)
    snap = json.loads(snap_bytes)
    source = LEVELS / f"C07_L{n}.json"
    definition = load(source)
    context = f"L{n}"
    for record in [layout["reviewed_source"],detail["source"]]:
        equal(sha(ROOT/record["file"]),record["sha256"].lower(),context + " original frame")
    rows = layout["geometry"]["rows"]
    def pos(piece):
        return rows-1-piece["y"],piece["x"]
    mask = {(r,c) for r,row in enumerate(layout["playable_rows"]) for c in row}
    surveyed = {tuple(c["cell"]):c for c in detail["cells"]}
    equal(len(surveyed),len(detail["cells"]),context+" duplicate survey cells")
    equal(set(surveyed),mask,context+" classified frame mask")
    equal({pos(c) for c in definition["activeCells"]},mask,context+" authored mask")
    bodies = {pos(p):p for p in snap["pieces"]}
    equal(len(snap["pieces"]),len(bodies),context+" native occupancy")
    layers = {key:{pos(p) for p in snap[key]} for key in ["diamondKeyCells","spikeTrapCells","petalCells","coveredFloorCells"]}
    equal(set(bodies).union(*layers.values()),mask,context+" native bodies and floor footprint")
    for ledger in [layout,detail]:
        equal(snap["moves"],ledger["opening_moves"],context+" move budget")
        equal({p["family"]:p["count"] for p in snap["goals"]},
              {GOALS[k]:v for k,v in ledger["goals"].items()},context+" HUD goals")
    equal((snap["turn"],snap["status"]),(0,"Playing"),context+" opening state")
    owners = defaultdict(set)
    for cell,p in bodies.items():
        owners[p["ownerId"] or p["id"]].add(cell)
    stats = Counter()
    surfaces = Counter()
    for cell,c in surveyed.items():
        kind = c["kind"]
        p = bodies.get(cell,{})
        family = p.get("family")
        at = f"{context} {cell} {kind}"
        if kind == "Regular tile":
            equal((family,p.get("color")),("gem",COLORS[c["color"]]),at)
            stats["regularColors"] += 1
        elif kind in POWERS:
            if n==331:
                equal((family,p.get("power")),("power",{"Horizontal Rocket":4,"Vertical Rocket":5}[kind]),at)
                stats["authoredRockets"] += 1
            else:
                equal((family,p.get("color") in COLORS.values()),("gem",True),at)
                stats["powerCellsWithBaseFill"] += 1
        elif kind in LAYERS:
            equal((family,cell in layers[LAYERS[kind]]),(None,True),at)
            surfaces[kind] += 1
        else:
            if kind=="Green vertical source":
                # L304's intact 3-cell housing shows two upper bottle cells and a lower emitter.
                footprint = detail["groups"][c["object_index"]]["footprint"]
                expected = "ghostbox" if cell[0]==max(r for r,_ in footprint) else "syrupbottle"
            else:
                expected = "referencevault" if "vault, opening quota" in kind else FAMILIES[kind]
            equal(family,expected,at)
            if "object_index" not in c:
                equal(owners[p["ownerId"] or p["id"]],{cell},at+" single obstacle footprint")
            if kind=="Crowned Lion":
                equal(p["hp"],2,at+" crown")
            surfaces[expected] += 1
    for i,group in enumerate(detail["groups"]):
        cells = {tuple(c) for c in group["footprint"]}
        equal(cells,{c for c,item in surveyed.items() if item.get("object_index")==i},context+" group assignment")
        kind = group["kind"]
        ids = {bodies[c]["ownerId"] or bodies[c]["id"] for c in cells}
        equal(len(ids),2 if kind=="Green vertical source" else 1,context+" "+kind+" group size")
        equal(set.union(*(owners[k] for k in ids)),cells,context+" "+kind+" owner footprint")
        if kind.startswith("Pink Diamond"):
            equal({bodies[c]["hp"] for c in cells},{CASE_DIALS[n][min(cells)]},context+" Rose Jewel Case dial")
        if "vault, opening quota" in kind:
            color = 1 if kind.startswith("Green") else 2
            equal({(bodies[c]["color"],bodies[c]["hp"]) for c in cells},{(color,int(kind.rsplit(" ",1)[1]))},
                  context+" vault lock")
    stats.update({"physicalCells":len(mask),"obstacleAndExposedLayerCells":sum(surfaces.values()),
                  "surveyedGroups":len(detail["groups"]),"nativeObstacleActors":sum(
                      1 for p in bodies.values() if p["family"] not in ("gem","power") and p["ownerId"] in (0,p["id"]))})
    equal(len(mask),sum(stats[k] for k in ["regularColors","powerCellsWithBaseFill","authoredRockets","obstacleAndExposedLayerCells"]),context+" complete coverage")
    return {"level":n,**stats,"surveyLayoutSHA256":sha(layout_path),"surveyCellsSHA256":sha(detail_path),
            "definitionSHA256":sha(source),"nativeSnapshotSHA256":hashlib.sha256(snap_bytes).hexdigest()},surfaces


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--native",type=Path,help="Directory from the Unity Verify stage")
    parser.add_argument("--publish",action="store_true",help="Save the verified snapshot archive and audit receipt")
    args = parser.parse_args()
    if args.publish and not args.native:
        parser.error("--publish requires --native")
    numbers = range(301,351)
    if args.native:
        raw = {n:(args.native/f"Level{n}.json").read_bytes() for n in numbers}
    else:
        with zipfile.ZipFile(ARCHIVE) as z:
            raw = {n:z.read(f"Level{n}.json") for n in numbers}
    levels,counts,total = [],Counter(),Counter()
    for n,data in raw.items():
        row,surfaces = check_level(n,data)
        levels.append(row)
        total.update({k:v for k,v in row.items() if isinstance(v,int) and k!="level"})
        counts.update(surfaces)
    result = {"status":"PASS","releaseParity":release_parity(),"chapter7":dict(total),"visibleSurfaceCells":dict(sorted(counts.items())),
              "scope":"Surveyed reference occupancy, grouped bodies, four regular colors, move counts and HUD goals against the standard Unity BoardModel opening. Each opening power outside level 331 is recorded as a base-fill exception on the unboosted board. Hidden payloads, refill rules and unobserved durability are outside this comparison.",
              "levels":levels}
    if args.publish:
        ARCHIVE.parent.mkdir(parents=True,exist_ok=True)
        with zipfile.ZipFile(ARCHIVE,"w") as z:
            for n,data in raw.items():
                entry = zipfile.ZipInfo(f"Level{n}.json")
                z.writestr(entry,data,compress_type=zipfile.ZIP_DEFLATED,compresslevel=9)
        RECEIPT.write_bytes((json.dumps(result,indent=2)+"\n").encode())
    else:
        equal(result,load(RECEIPT),"published reference audit")
    print(json.dumps(result["chapter7"]))


if __name__=="__main__":
    main()
