"""Transcribe the supplied level 451–499 surveys into deterministic Unity definitions."""
import argparse
import importlib.util
from pathlib import Path
import re
import uuid

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("chapter_nine", HERE.parent / "Chapter9/author_levels.py")
c9 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(c9)
prior, c8 = c9.prior, c9.c8
REFERENCE, LEVELS = c9.REFERENCE, c9.LEVELS
rectangle, points, tile = c9.rectangle, c9.points, c9.tile
NAMES = (
    "The Golden Nest|A Roost in the Pumpkins|Lamplight at the Well|The Painted Basket|A Plan for Spring|"
    "Flowers in the Courtyard|The Frosted Gate|Ice on the Cistern|A Nest among Violets|The Pumpkeeper's Safe|"
    "Honey in the Cellar|Swords at the Crossing|Footprints in Snow|Icicles on the Wall|The Keeper's Garden|"
    "Beneath Golden Crowns|The Frozen Fountain|Dew among the Bells|A Lonely Hen|Five Keys to the Spring|"
    "The Old Stone Arch|Four Corners|Twin Snowbanks|Marble and Violets|The Garden Watch|"
    "A Jar on Each Step|The Divided Field|The Long Emerald|A Stair of Nests|The Warden's Treasury|"
    "Lanterns beneath the Petals|Two Garden Paths|Winter Violets|Hens by the Water|Coins in the Snow|"
    "Guardians at Dawn|The Honey Stair|Beyond the Ice|Lights along the Banks|A Threefold Plan|"
    "Garlands at the Crossing|The Bellmaker's Stair|A Distant Island|The Narrow Crossing|The Well House Plans|"
    "Nest by the Coils|Emerald Fences|Violets in the Thaw|The Last Lanterns"
).split("|")
GOALS = dict(c9.GOALS, goldeneggs="goldenegg", rewardcoins="rewardcoin")


def goal_family(n, label):
    # The 465 ledger calls the three vertical Laser units SpikeTraps.
    # Their two-cell beams are visible in the first board after the Blueprint opens.
    return "laser" if n == 465 and label == "SpikeTraps" else GOALS[label.lower()]


def surveyed_mask(n, layout):
    active = {(r,c) for r,row in enumerate(layout["playable_rows"]) for c in row}
    if n == 490:
        # The two gold-framed cutouts stay visible through refill in all four
        # recordings. Keep the original 97-cell ledger untouched (Layouts.md).
        gaps = {(3,3),(7,3)}
        if not gaps <= active or len(active)!=97:
            raise ValueError("Recheck the 490 survey and recorded cutouts")
        active.difference_update(gaps)
    return active


class Board(c9.Board):
    def shaped_sheet(self, name, edge, pins):
        region = points(self.layout["blueprint_coverage"][name])
        top, bottom = min(r for r, c in region), max(r for r, c in region)
        left, right = min(c for r, c in region), max(c for r, c in region)
        if region - self.active or region & self.covered or set(pins) - region:
            raise ValueError(f"{self.n} invalid sheet {name}")
        self.covered.update(region)
        self.sheets.append(dict(**self.cell((bottom, left)), width=right-left+1, height=bottom-top+1,
                                cells=self.cells(region), pins=[self.cell(p) for p in pins],
                                pinEdge=edge, pinEdges=[]))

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
        # On 498 the Flowers let refills through. The fixed sculptures above
        # them need temporary entrances or the lower five columns drain.
        if n == 498:
            fixed |= regions["sculpture"]
        spawns = {(min(r for r,c in active if c == col),col) for col in {c for _,c in active}}
        spawns.update((r+1,c) for r,c in fixed if (r+1,c) in active - fixed)
        exits = {(max(r for r,c in active if c == x), x) for _,x in regions["watchlantern"] | self.deliveries}
        level = dict(id=f"C10_L{n}", name=NAMES[n-451], globalLevel=n, columns=self.cols, rows=self.rows,
                     movesProposal=layout["opening_moves"], difficulty="tutorial" if n == 451 else
                     "hard" if difficulty != "Standard" else "normal", retryOpeningStyle="fixed", tileSeed=seed,
                     retryOpeningSeeds=[n*1000+109,n*1000+173], tilePaletteVersion=1, activeColors=[1,2,4,5],
                     chapterTwoReferenceVersion=1, chapterTenVersion=1, anchoredCrates=True,
                     fallingEggs=True, topFedGapTransit=True, activeCells=self.cells(active),
                     spawnPoints=self.cells(spawns), deliveryExits=self.cells(exits),
                     initialTiles=[dict(**self.cell((r,c)),color=v) for (c,r),v in sorted(colors.items())],
                     initialPowerUps=[], obstacles=self.obstacles,
                     goals=[dict(family=goal_family(n,k),count=v) for k,v in layout["goals"].items()])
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
    parser.add_argument("--through", type=int, choices=range(451,500), default=499, metavar="451..499")
    args = parser.parse_args()
    index = {x["level"]: x for x in prior.load(REFERENCE / "GoalMix.json")["levels"]}
    meta = (LEVELS / "C09_L450.json.meta").read_text(encoding="utf-8")
    outputs = {}
    total = 0
    for n in range(451, args.through+1):
        row = index[n]
        layout = prior.load(REFERENCE / row["layout"])
        board = Board(n, layout)
        if (len(board.active) != row["board_cells"] or layout["opening_moves"] != row["opening_moves"] or
                list(layout["goals"].values()) != list(row["goals"].values()) or not layout["mask_review_complete"]):
            raise ValueError(f"{n}: reference index discrepancy")
        board.active = surveyed_mask(n,layout)
        transcribe(board)
        level = board.export(row["home_label"], args.verbose)
        total += len(board.active)
        path = LEVELS / (level["id"]+".json")
        outputs[path] = prior.prior.json_bytes(level)
        guid = uuid.uuid5(uuid.NAMESPACE_URL, "heartoftherain/chapter10/"+path.name).hex
        outputs[path.with_suffix(".json.meta")] = re.sub(r"(?m)^guid: .*$", "guid: "+guid, meta).encode()
    for path, data in outputs.items():
        prior.prior.chapter_five.write(path, data, args.check)
    print(f"Verified {len(outputs)//2} boards covering {total} reference cells.")


if __name__ == "__main__":
    main()
