"""Build the Chapter 8 campaign from the recorded physical masks and opening cell ledgers."""
import argparse
import csv
import importlib.util
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("chapter_seven", HERE.parent / "Chapter7/author_levels.py")
prior = importlib.util.module_from_spec(spec)
spec.loader.exec_module(prior)
REFERENCE = prior.REFERENCE
LEVELS = prior.LEVELS
NAMES = (
    "The Bell Foundry|Baskets for the Workers|The Willow Bank|Canvas and River Reeds|The Craftsman's Chest|"
    "The Nailmaker's Steps|Under the Scaffold|Pulleys by the Mill|The Cold Workbench|Copper Ribbons|"
    "The Timber Landing|The Surveyor's Lines|Beneath the Lean-to|Ribbons on the Rails|The Rose Merchant|"
    "Syrup Stream|The Beam Hoist|Carvers at the Landing|The First Span|Treasury for the Crossing|"
    "The Lantern Lighters|Frost under the Beams|The Doubled Lanes|Silt Behind the Stones|The Night Shift|"
    "The Harvest Wagons|Blade and Clapper|The Oiled Planks|Sculptures by the Footpath|The River Gauge|"
    "The Far Pier|The Share of the Harvest|Garlands at the Turn|The Foggy Tollgate|The Locked Storehouse|"
    "The Produce Stalls|The Bell and Anvil|Cloth over the Casks|Frost along the Wall|The Wrought Cases|"
    "The Fishmonger's Corner|The Glasshouse Steps|The Carved Handrail|Violets beside the Span|The Two Village Gifts|"
    "The Garden Exchange|A Chorus of Spirits|Syrup for the Festival|A Ribbon across the River|"
    "The Bridge of Neighborly Hands"
).split("|")

SINGLES = dict(prior.SINGLES, **{
    "Reinforced crate": "crate", "Lion": "crownlion", "Coil": "coil", "Purple Flowers": "violet",
    "Capped Ghost case": "ghostbox", "Ghost source": "ghostbox", "Jewel locker": "locker", "Sculpture": "sculpture",
})
GROUPS = {
    "Mjolnir cabinet": "stormbell", "Closed Mjolnir cabinet": "stormbell", "Mjolnir": "stormbell",
    "Water tank": "springreservoir", "Puffer Fish tank": "springreservoir", "Water Tank": "springreservoir",
    "Sword cabinet": "swordrack", "Closed Sword rack": "swordrack", "Camera": "camera", "Launcher": "launcher",
    "Bulb curtain": "cabinet", "Bulb cabinet": "cabinet", "Laser": "laser", "Vertical Laser": "laser",
    "Syrup jar case": "syrupbottle", "Closed vertical Syrup jar case": "syrupbottle",
    "Horizontal Syrup jar case": "syrupbottle", "Syrup Jar": "syrupbottle",
    "Color vault": "referencevault", "Four-color door": "referencevault", "Red safe": "referencevault",
    "Yellow safe": "referencevault",
}
POWER_OR_ENTRY = prior.POWERS | {"Flyer", "White flight power with blue slits", "Tile obscured or unresolved"}
VACANCIES = {"Data Key", "Green circuit plate", "Open purple floor"}
STAGES = dict(prior.prior.author.HP, crownlion=2, mummy=3, bloom=2, springreservoir=4, stormbell=5,
              diamondcase=1, referencevault=1, crate=1, violet=1)
CRATE_LAYERS = {367: 4, 369: 3, 370: 2, 376: 4, 383: 2, 387: 2, 390: 4}
GOALS = dict(prior.GOALS, mjolnir="stormbell")


def reverse_line(n, top, left, horizontal):
    if horizontal:
        return n == 369 and left > 4
    return n == 375 or n == 357 and top == 5 or n == 383 and left >= 5


def bloom_beds(cells, geometry, source):
    with Image.open(prior.ROOT / source["file"]) as image:
        pixels = np.asarray(image.convert("RGB"), dtype=float)

    def same_bed(a, b):
        row, col = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
        x = round(geometry["x0"] + col * geometry["dx"])
        y = round(geometry["y0"] + row * geometry["dy"])
        edge = pixels[y-8:y+9, x-3:x+4] if a[0] == b[0] else pixels[y-3:y+4, x-8:x+9]
        return ((edge[:,:,0] > 150) & (edge[:,:,0] > edge[:,:,1] + 10) &
                (edge[:,:,1] > edge[:,:,2] + 25)).mean() < .23

    return prior.components(cells, same_bed)


def build(n, difficulty):
    layout = prior.load(REFERENCE / "Layouts" / f"Level{n}.json")
    detail = prior.load(REFERENCE / "OpeningDetails" / f"Level{n}Cells.json")
    prior.checked_source(layout["reviewed_source"])
    prior.checked_source(detail["source"])
    g = layout["geometry"]
    rows, cols = g["rows"], g["cols"]
    def cell(p):
        return dict(x=p[1], y=rows-1-p[0])
    def cells(region):
        return [cell(p) for p in sorted(region)]

    active = {(r,c) for r,row in enumerate(layout["playable_rows"]) for c in row}
    kinds = {tuple(p["cell"]): p["kind"] for p in detail["cells"]}
    if (active != kinds.keys() or len(kinds) != len(detail["cells"]) or g != detail["geometry"] or
            detail["opening_moves"] != layout["opening_moves"] or detail["goals"] != layout["goals"]):
        raise ValueError(f"{n}: opening mask, geometry or HUD differs between ledgers")
    obstacles, grid, vacancies = [], [["#" for _ in range(cols)] for _ in range(rows)], set()
    bloom, frost, fixed, guards, exits = set(), set(), set(), set(), set()

    def obstacle(family, p, hp=None, **fields):
        record = dict(**cell(p), family=family, hp=STAGES[family] if hp is None else hp, **fields)
        obstacles.append(record)
        if family in ("coil", "locker"):
            fixed.add(p)
        if family == "watchlantern":
            exits.add((max(r for r,c in active if c == p[1]), p[1]))
        if family == "bloom":
            bloom.add(p)
        if family == "frosttrellis":
            frost.add(p)

    for item in detail["cells"]:
        if "object_index" in item:
            continue
        p = r,c = tuple(item["cell"])
        kind = item["kind"]
        if kind in SINGLES:
            family = SINGLES[kind]
            hp = STAGES[family]
            if family == "crate":
                hp = 3 if kind == "Reinforced crate" else CRATE_LAYERS.get(n, 1)
            if family == "violet" and n in (364, 373, 385):
                hp = 2
            obstacle(family, p, hp=hp)
        elif kind == "Regular tile":
            grid[r][c] = item["color"][0].lower()
        elif kind in POWER_OR_ENTRY:
            # Owned starting powers / Lucky Snitch event deliveries obscure base tiles.
            grid[r][c] = "?"
        elif kind in VACANCIES:
            vacancies.add(p)
        else:
            raise ValueError(f"{n}: unknown cell {kind} at {p}")

    grouped = set()
    for i, group in enumerate(detail["groups"]):
        region = {tuple(p) for p in group["footprint"]}
        kind = group["kind"]
        tagged = {tuple(p["cell"]) for p in detail["cells"] if p.get("object_index") == i}
        if region != tagged or region & grouped or any(kinds[p] != kind for p in region):
            raise ValueError(f"{n}: misaligned or overlapping group {i}")
        grouped.update(region)
        if kind in ("Ice", "Ice wall", "Ice slab"):
            for p in sorted(region):
                obstacle("frosttrellis", p)
            continue
        top, left = min(region)
        bottom, right = max(region)
        if region != {(r,c) for r in range(top,bottom+1) for c in range(left,right+1)}:
            raise ValueError(f"{n}: footprint for {kind} is not rectangular")
        anchor = (bottom,left)
        horizontal = left != right
        if "Jester" in kind or "Emerald" in kind or kind in ("Horizontal spike", "Raised spike column"):
            if top != bottom and left != right:
                raise ValueError(f"{n}: {kind} must occupy one line")
            reverse = reverse_line(n, top, left, horizontal)
            family = "blossomreel" if "Jester" in kind else "emerald"
            fields = {"color": 1 if n in (357,392,400) else 3} if family == "emerald" else {}
            obstacle(family, (top,right) if reverse else anchor, hp=len(region),
                     horizontal=horizontal, reverse=reverse, **fields)
        else:
            family = "diamondcase" if kind.startswith("Pink Diamond case") else GROUPS[kind]
            fields = {"horizontal": True} if family == "syrupbottle" and horizontal else {}
            obstacle(family, anchor, **fields)
            if family == "laser" and (n == 360 and left == 8 or n == 385 and left >= 6 or
                                       n == 375 and top == 3):
                guards.add(anchor)
    if grouped != {tuple(p["cell"]) for p in detail["cells"] if "object_index" in p}:
        raise ValueError(f"{n}: cell points to missing group")

    # The pre-delivery L357 footage exposes both left columns before the five Flyers arrive.
    if n == 357:
        for r, pair in enumerate(("rr","yr","gg","yr","rg","gg","yy","br","gr","rg")):
            grid[r][0], grid[r][1] = pair

    seed = n*1000 + 37
    colors = prior.prior.author.ch3.chapter_two.tile_colors(["".join(row) for row in grid], set(), seed)
    spawns = {(min(r for r,c in active if c == col),col) for col in {c for _,c in active}}
    spawns.update((r+1,c) for r,c in fixed if (r+1,c) in active - fixed)
    level = dict(id=f"C08_L{n}", name=NAMES[n-351], globalLevel=n, columns=cols, rows=rows,
                 movesProposal=layout["opening_moves"], difficulty="tutorial" if n == 351 else
                 "hard" if difficulty == "Big Heist" else "normal", retryOpeningStyle="fixed", tileSeed=seed,
                 retryOpeningSeeds=[n*1000+109,n*1000+173], tilePaletteVersion=1, activeColors=[1,2,4,5],
                 chapterTwoReferenceVersion=1, chapterEightVersion=1, anchoredCrates=True, fallingEggs=True,
                 topFedGapTransit=True, activeCells=cells(active), spawnPoints=cells(spawns), deliveryExits=cells(exits),
                 initialTiles=[dict(**cell((r,c)),color=v) for (c,r),v in sorted(colors.items())], initialPowerUps=[],
                 obstacles=obstacles, goals=[dict(family=GOALS[k.lower()],count=v) for k,v in detail["goals"].items()])
    if vacancies:
        level["openingVacancies"] = cells(vacancies)
    if frost:
        clusters = [[tuple(p) for p in group] for group in layout["ice_clusters"]]
        if {p for group in clusters for p in group} != frost or sum(map(len,clusters)) != len(frost):
            raise ValueError(f"{n}: invalid Frost Trellis groups")
        level["frostWalls"] = [dict(cells=cells(group),payload=[]) for group in clusters]
    if bloom:
        level["bloomBeds"] = [dict(cells=cells(group)) for group in bloom_beds(bloom, g, detail["source"])]
    families = {p["family"] for p in obstacles}
    for family, flags in (
        ("cabinet", dict(cabinetColorVersion=1)), ("camera", dict(cameraBindingVersion=1)),
        ("ghostbox", dict(ghostReleaseLimitPerTurn=-1)), ("syrupbottle", dict(timedSyrupDischarge=True)),
        ("laser", dict(laserPowerBarriers=True, guardianSealVersion442=1, guardianRayDirection452=1)),
        ("millcart", dict(millCartEggSweep=True, millCartSweepVersion=1, turtleRollVersion=1))):
        if family in families:
            level.update(flags)
    if guards:
        level["leftFacingGuardians"] = cells(guards)
    if "emerald" in families and n not in (357,392,400):
        level["emeraldSleeveLayers"] = 2
    if any(p["family"] == "violet" and p["hp"] == 2 for p in obstacles):
        level["flowerGrassBeds"] = True
    return level, layout, detail


def main():
    from reference_vaults import configure_vaults_keys
    from reference_layers import configure
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--through", type=int, choices=range(351,401), default=400, metavar="351..400")
    args = parser.parse_args()
    with (REFERENCE / "StudyIndex.csv").open(encoding="utf-8-sig", newline="") as stream:
        index = {int(row["level"]): row for row in csv.DictReader(stream)}
    outputs = {}
    total = 0
    for n in range(351,args.through+1):
        level, layout, detail = build(n, index[n]["home_difficulty"])
        configure_vaults_keys(n, level, detail)
        configure(n, level, layout, detail)
        if len(level["activeCells"]) != int(index[n]["physical_cells"]):
            raise ValueError(f"{n}: active cell count differs from the reference index")
        total += len(level["activeCells"])
        outputs[LEVELS / f"C08_L{n}.json"] = prior.prior.json_bytes(level)
    for path, data in outputs.items():
        prior.prior.chapter_five.write(path, data, args.check)
    print(f"Verified {len(outputs)} boards covering {total} reference cells.")


if __name__ == "__main__":
    main()
