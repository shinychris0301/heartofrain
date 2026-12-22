"""Transcribe the Chapter 9 opening surveys into deterministic Unity board definitions."""
import argparse
from collections import defaultdict
import importlib.util
from pathlib import Path
import re
import uuid

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("chapter_eight", HERE.parent / "Chapter8/author_levels.py")
c8 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(c8)
prior = c8.prior
REFERENCE = prior.REFERENCE.parent / "Campaign401_500"
LEVELS = prior.LEVELS
NAMES = (
    "Snow on the First Buds|Winter Lanes|Bells Beyond the Snow|Guardians in the Garden|The Gardener's Plans|"
    "Violets at the Gate|Four Chimes|Petals on the Path|The Crystal Fountains|The Garden Pavilion|"
    "Marigold Stairs|The Winged Arbor|The Sunken Walk|A Dusting of Snow|The Orchard Treasury|"
    "Steps of the Terrace|Jars by the Gate|A Song in the Snow|A Garland of Lights|Thorns in the Orchard|"
    "Spring Thaw|The Western Wall|The Old Bell Tower|Wheels by the Stream|Three Garden Keys|"
    "The Sword Garden|A Hidden Bouquet|The Spirits' Lanterns|The Royal Pool|The Garden Watch|"
    "A Clearing in the Snow|The Vines Awaken|Music at Dusk|A Crown of Petals|Jewels under Frost|"
    "The Violet Walk|Honey from the Orchard|The Frozen Maze|Moonlit Springs|The Garden Vaults|"
    "The Sculptor's Blooms|Snow on the Trellis|The Rose Beds|A Lullaby for Lions|Fountains under Wraps|"
    "Crystal Strings|The Lily Pools|Last of the Snow|The Sweetest Harvest|Songs in the Blooming Garden"
).split("|")
GOALS = dict(c8.GOALS, snow="snow", **{"gray v-marked boxes": "stormbell"})
BLOCKS = {"stormbell", "springreservoir", "swordrack", "camera", "launcher", "cabinet"}


def rectangle(r1, c1, r2, c2):
    return {(r, c) for r in range(r1, r2+1) for c in range(c1, c2+1)}


def points(seq):
    return {tuple(p) for p in seq}


def tile(image, g, r, c):
    """Retain ordinary colors only. Obscured tiles get a seeded nonmatching fill."""
    x = round(g["x0"] + c*g["dx"])
    y = round(g["y0"] + r*g["dy"])
    d = round(g["dx"]*.21)
    red, green, blue = image[y-d:y+d, x-d:x+d].astype(float).transpose(2, 0, 1)
    for symbol, mask in (
        ("r", (red > 130) & (red > green+90) & (red > blue+80)),
        ("b", (blue > 155) & (blue > green+60) & (blue > red+95)),
        ("g", (green > 100) & (green > red+60) & (green > blue+60)),
        ("y", (green > 135) & (red > green+15) & (green > blue+80))
    ):
        if mask.mean() > .65:
            return symbol
    return "?"


class Board:
    """All coordinates here are top-down (row, column). Convert once on export."""

    def __init__(self, number, layout):
        self.n = number
        self.layout = layout
        self.rows, self.cols = layout["geometry"]["rows"], layout["geometry"]["cols"]
        self.active = {(r, c) for r, row in enumerate(layout["playable_rows"]) for c in row}
        self.regions = defaultdict(set)
        self.occupied = set()
        self.snow = set()
        self.raised = set()
        self.vacant = set()
        self.guards = set()
        self.spikes = set()
        self.soil = set()
        self.deliveries = set()
        self.forced = {}
        self.obstacles = []
        self.sheets = []
        self.covered = set()
        self.options = {}

    def cell(self, p):
        return dict(x=p[1], y=self.rows-1-p[0])

    def cells(self, region):
        return [self.cell(p) for p in sorted(region)]

    def add(self, family, anchor, hp=None, **fields):
        """Use bottom-left anchors except for bars projected left or down."""
        r, c = anchor
        if family in ("emerald", "blossomreel"):
            sign = -1 if fields["reverse"] else 1
            dr, dc = (0, sign) if fields["horizontal"] else (-sign, 0)
            region = {(r+dr*i, c+dc*i) for i in range(hp)}
        else:
            width = height = 1
            if family in BLOCKS:
                width = height = 2
            elif family == "diamondcase":
                width = height = 3
            elif family in ("syrupbottle", "laser"):
                width, height = (2, 1) if fields.get("horizontal") else (1, 2)
            elif family == "referencevault":
                width, height = fields.pop("dimensions")
            region = rectangle(r-height+1, c, r, c+width-1)
        if region - self.active or region & self.occupied:
            raise ValueError(f"{self.n} invalid {family} footprint {anchor}: "
                             f"{region - self.active | (region & self.occupied)}")
        record = dict(**self.cell(anchor), family=family, hp=hp if hp is not None else c8.STAGES[family], **fields)
        self.obstacles.append(record)
        self.regions[family].update(region)
        self.occupied.update(region)
        return record

    def place(self, family, region, **fields):
        for p in sorted(region):
            self.add(family, p, **fields)

    def squares(self, family, origins):
        for r, c in origins:
            self.add(family, (r+1, c))

    def bar(self, family, track, reverse, **fields):
        start, end = min(track), max(track)
        horizontal = start[0] == end[0]
        if points(track) != rectangle(*start, *end) or (not horizontal and start[1] != end[1]):
            raise ValueError(f"{self.n} broken bar {track}")
        anchor = end if horizontal == reverse else start
        self.add(family, anchor, hp=len(track), horizontal=horizontal, reverse=reverse, **fields)

    def sheet(self, top, left, bottom, right, /, **edges):
        pins, sides = [], []
        region = rectangle(top, left, bottom, right)
        if region - self.active or self.covered & region:
            raise ValueError(f"{self.n} invalid blueprint")
        self.covered.update(region)
        for side, positions in edges.items():
            for i in positions:
                p = {"top": (top, i), "bottom": (bottom, i), "left": (i, left), "right": (i, right)}[side]
                if p not in region:
                    raise ValueError(f"{self.n} invalid pin {p}")
                pins.append(self.cell(p))
                sides.append(side)
        self.sheets.append(dict(**self.cell((bottom, left)), width=right-left+1, height=bottom-top+1,
                                pins=pins, pinEdge=sides[0] if len(edges)==1 else "mixed",
                                pinEdges=sides if len(edges)>1 else []))

    def hidden(self, records):
        for group in records:
            kind = group["family"]
            coords = points(group["cells"])
            if kind == "snow":
                self.snow.update(coords)
            elif kind == "snowman":
                self.raised.update(coords)
            elif kind == "soil":
                self.soil.update(coords)
            elif kind == "spiketrap":
                self.spikes.update(coords)
                self.vacant.update(coords)
            elif kind == "vacancy":
                self.vacant.update(coords)
            elif kind != "tile":
                self.place(kind, coords, **{k: v for k, v in group.items() if k not in ("cells", "family")})

    def export(self, difficulty, verbose=False):
        n = self.n
        layout = self.layout
        g = layout["geometry"]
        active, regions = self.active, self.regions
        self.snow.update(self.raised)
        if self.snow - active or self.raised & self.occupied or self.vacant - (active-self.occupied-self.snow):
            raise ValueError(f"{n} invalid vacancy or snow cell")
        if len(self.snow) != layout["goals"].get("Snow", 0):
            raise ValueError(f"{n} snow count {len(self.snow)}")
        source = layout["reviewed_source"]
        prior.checked_source(source)
        with Image.open(prior.ROOT / source["file"]) as raw:
            image = np.asarray(raw.convert("RGB"))
        grid = [["#" for _ in range(self.cols)] for _ in range(self.rows)]
        for r, c in active-self.occupied-self.vacant-self.snow:
            grid[r][c] = self.forced.get((r, c), "?" if (r, c) in self.covered else tile(image, g, r, c))
        if verbose:
            print(n, " ".join("".join(row) for row in grid))
        seed = n*1000 + 37
        colors = prior.prior.author.ch3.chapter_two.tile_colors(grid, set(), seed)
        fixed = regions["coil"] | regions["locker"]
        spawns = {(min(r for r,c in active if c == col),col) for col in {c for _,c in active}}
        spawns.update((r+1,c) for r,c in fixed if (r+1,c) in active - fixed)
        exits = {(max(r for r,c in active if c == x), x) for _,x in regions["watchlantern"] | self.deliveries}
        level = dict(id=f"C09_L{n}", name=NAMES[n-401], globalLevel=n, columns=self.cols, rows=self.rows,
                     movesProposal=layout["opening_moves"], difficulty="tutorial" if n == 401 else
                     "hard" if difficulty != "Standard" else "normal", retryOpeningStyle="fixed", tileSeed=seed,
                     retryOpeningSeeds=[n*1000+109,n*1000+173], tilePaletteVersion=1, activeColors=[1,2,4,5],
                     chapterTwoReferenceVersion=1, chapterEightVersion=1, chapterNineVersion=1, anchoredCrates=True,
                     fallingEggs=True, topFedGapTransit=True, activeCells=self.cells(active),
                     spawnPoints=self.cells(spawns), deliveryExits=self.cells(exits),
                     initialTiles=[dict(**self.cell((r,c)),color=v) for (c,r),v in sorted(colors.items())],
                     initialPowerUps=[], obstacles=self.obstacles,
                     goals=[dict(family=GOALS[k.lower()],count=v) for k,v in layout["goals"].items()])
        if self.snow:
            level.update(snowCells=self.cells(self.snow), snowmanCells=self.cells(self.raised))
        if self.sheets:
            level["blueprints"] = self.sheets
        if self.vacant - self.covered:
            level["openingVacancies"] = self.cells(self.vacant - self.covered)
        if self.spikes:
            level["spikeTrapCells"] = self.cells(self.spikes)
        if self.soil:
            level.update(soilMode=True, soilStartsBare=True, soilClearVersion443=1,
                         coveredFloorCells=self.cells(active-self.soil))
        if regions["bloom"] and "bloomBeds" not in self.options:
            level["bloomBeds"] = [dict(cells=self.cells(group)) for group in c8.bloom_beds(regions["bloom"], g, source)]
        for family, flags in (
            ("cabinet", dict(cabinetColorVersion=1)), ("camera", dict(cameraBindingVersion=1)),
            ("ghostbox", dict(ghostReleaseLimitPerTurn=-1)), ("syrupbottle", dict(timedSyrupDischarge=True)),
            ("laser", dict(laserPowerBarriers=True, guardianSealVersion442=1, guardianRayDirection452=1)),
            ("millcart", dict(millCartEggSweep=True, millCartSweepVersion=1, turtleRollVersion=1))):
            if regions[family]:
                level.update(flags)
        if self.guards:
            level["leftFacingGuardians"] = self.cells(self.guards)
        if any(o["family"] == "emerald" and o["color"] == 3 for o in self.obstacles):
            level["emeraldSleeveLayers"] = 2
        if any(o["family"] == "violet" and o["hp"] == 2 for o in self.obstacles):
            level["flowerGrassBeds"] = True
        level.update(self.options)
        return level


def main():
    from reference_layers import transcribe
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--verbose", action="store_true")
    parser.add_argument("--through", type=int, choices=range(401,451), default=450, metavar="401..450")
    args = parser.parse_args()
    index = {x["level"]: x for x in prior.load(REFERENCE / "GoalMix.json")["levels"]}
    meta = (LEVELS / "C08_L400.json.meta").read_text(encoding="utf-8")
    outputs = {}
    total = 0
    for n in range(401, args.through+1):
        row = index[n]
        layout = prior.load(REFERENCE / row["layout"])
        board = Board(n, layout)
        if (len(board.active) != row["board_cells"] or layout["opening_moves"] != row["opening_moves"] or
                list(layout["goals"].values()) != list(row["goals"].values()) or not layout["mask_review_complete"]):
            raise ValueError(f"{n}: reference index discrepancy")
        transcribe(board)
        level = board.export(row["home_label"], args.verbose)
        total += len(board.active)
        path = LEVELS / (level["id"]+".json")
        outputs[path] = prior.prior.json_bytes(level)
        guid = uuid.uuid5(uuid.NAMESPACE_URL, "heartoftherain/chapter9/"+path.name).hex
        outputs[path.with_suffix(".json.meta")] = re.sub(r"(?m)^guid: .*$", "guid: "+guid, meta).encode()
    for path, data in outputs.items():
        prior.prior.chapter_five.write(path, data, args.check)
    print(f"Verified {len(outputs)//2} boards covering {total} reference cells.")


if __name__ == "__main__":
    main()
