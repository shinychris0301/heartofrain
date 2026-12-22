"""Hand-reviewed supplementary opening data in top-down reference coordinates."""
import json
from pathlib import Path

from author_levels import rectangle as rect, points
from reference_vaults import cases, vaults


def transcribe(b):
    n, l, active, groups = b.n, b.layout, b.active, b.regions
    # Prefer the surveyed anchors where present. These are top-left in the survey.
    for field, family in (
        ("mjolnir_footprints", "stormbell"), ("water_tank_anchors", "springreservoir"),
        ("sword_rack_footprints", "swordrack"), ("camera_footprints", "camera"),
        ("launcher_footprints", "launcher"), ("opening_bulb_cabinet_anchors", "cabinet"),
        ("opening_bulb_shutter_anchors", "cabinet")
    ):
        if n not in (440, 445, 450):
            b.squares(family, l.get(field, []))
    for field, family in (
        ("reviewed_coil_cells", "coil"), ("armadillo_opening_cells", "millcart"),
        ("opening_armadillo_cells", "millcart"), ("opening_ghost_container_cells", "ghostbox"),
        ("ghost_container_cells", "ghostbox"), ("opening_ghost_containers", "ghostbox"),
        ("opening_hungry_flower_cells", "bloom"), ("pumpkin_opening_cells", "pumpkin"),
        ("opening_egg_cells", "egg"), ("ice_opening_cells", "frosttrellis")
    ):
        if n != 435:
            b.place(family, points(l.get(field, [])))
    for kind, bank in l.get("stationary_figure_banks", {}).items():
        if n not in (425, 430):
            b.place(dict(Lion="crownlion", Sculpture="sculpture", Mummy="mummy")[kind], points(bank))
    for pair in l.get("syrup_jar_footprints", []):
        b.add("syrupbottle", tuple(max(pair)))
    for track in l.get("emerald_gate", {}).get("footprints", []):
        r,c = min(track)
        reverse = n in (409,422,433) or n == 425 and r == 0
        color = 1 if n == 425 else 3
        if n == 446:
            reverse = r < 5 or (r == 5 and c == 2)
            color = 1 if c <= 4 else 3
        b.bar("emerald", track, reverse, color=color)
    for track in l.get("opening_jester_tracks", []):
        b.bar("blossomreel", track, track[0][0] == 0 or n == 444)
    if n in (420,435,450):
        cases(b)
    if n in (425,440):
        vaults(b)
    if groups["frosttrellis"]:
        # On 421 each beveled ice tile can break without the adjacent tile.
        walls = l.get("ice_clusters", [[p] for p in sorted(groups["frosttrellis"])])
        if set().union(*(points(group) for group in walls)) != groups["frosttrellis"]:
            raise ValueError(f"{n} ice geometry")
        b.options["frostWalls"] = [dict(cells=b.cells(group), payload=[]) for group in walls]
    if n == 401:
        b.place("crate", rect(5,0,5,8) | rect(6,4,10,4), hp=2)
        b.snow = rect(6,0,10,8) - groups["crate"]
        b.raised = {(r,c) for r in (6,7,9,10) for c in (0,3,5,8)}
    elif n == 402:
        for c in (2,6):
            b.bar("emerald", rect(0,c,10,c), True, color=3)
        b.snow = active - rect(0,3,10,5)
        b.raised = {(r,c) for r in (0,5,10) for c in (0,1,7,8)}
        b.forced = {(4,3): "b", (4,4): "g", (4,5): "b", (5,3): "b", (5,4): "b",
                    (5,5): "y", (6,3): "r", (6,4): "b", (6,5): "y"}
    elif n == 403:
        b.raised = rect(1,5,3,6) | rect(7,5,9,6)
        b.place("pumpkin", rect(2,3,8,8) - b.raised)
    elif n == 404:
        b.add("millcart", (0,8))
        b.place("egg", rect(0,4,4,6))
        b.place("crownlion", active & rect(5,0,10,8))
        b.raised = rect(0,0,4,3)
        b.snow = groups["crownlion"].copy()
    elif n == 405:
        b.sheet(4,3,10,5, top=[3,4,5]*3)
        b.sheet(6,0,10,2, right=[7,8,9]*3)
        b.sheet(6,6,10,8, left=[7,8,9]*3)
    elif n == 406:
        b.place("mummy", (active & rect(0,0,10,3)) - b.occupied)
        b.place("violet", rect(0,4,5,8), hp=2)
    elif n == 407:
        b.place("coil", rect(0,7,7,7))
        b.place("egg", rect(4,1,4,5) | rect(5,2,6,4) | rect(7,1,7,5))
        b.place("sculpture", rect(4,0,7,6) - b.occupied)
    elif n == 408:
        for c in range(3):
            b.bar("blossomreel", rect(0,c,10,c), False)
        b.place("bloom", rect(0,6,10,8)-b.occupied)
        b.options.update(referenceKnightReserve=30, referenceKnightReserveByColumn=[10,10,10,0,0,0,0,0,0],
                         knightRefillEntrances=b.cells(rect(0,0,0,2)))
    elif n == 409:
        b.snow = groups["emerald"] | groups["springreservoir"]
    elif n == 410:
        b.place("crate", rect(0,6,1,8) | rect(2,6,3,7) | rect(4,0,5,7))
        b.guards = {(3,8),(5,8)}
        b.place("laser", b.guards)
        b.sheet(6,0,10,8, top=list(range(9))*2)
    elif n == 411:
        for c in range(3):
            b.bar("blossomreel", rect(6,c,8+c,c), False)
            b.bar("blossomreel", rect(c,c+6,4,c+6), True)
        b.place("pumpkin", {(r,c) for r,c in active-b.occupied if r+c >= 5})
    elif n == 412:
        b.add("millcart", (3,2))
        b.place("violet", {(r,c) for r in range(11) for c in (min(3,r,10-r), min(3,r,10-r)+1)}, hp=2)
        b.place("ironseal", {(r,c) for r,c in active if c >= 5})
    elif n == 413:
        b.raised = rect(3,2,7,3)
    elif n == 414:
        b.squares("cabinet", [(2,0), (2,7), (4,1)])
        b.place("egg", rect(3,2,3,6) | rect(4,3,6,5))
        b.snow = active - rect(0,2,2,6)
        b.raised = b.snow - b.occupied
    elif n == 415:
        b.sheet(0,0,5,3, right=range(1,5))
        b.sheet(6,0,10,3, top=list(range(4))*3, bottom=list(range(4))*3, left=[7,8,9]*3, right=[7,8,9]*3)
        b.sheet(6,4,10,8, top=[5,6,7]*2)
    elif n == 416:
        b.place("crate", rect(3,1,3,6) | rect(5,2,5,7) | rect(7,1,7,8) | rect(9,0,9,7), hp=4)
        b.snow = active & rect(3,0,10,8)
        b.raised = b.snow - b.occupied
    elif n == 417:
        b.place("pumpkin", {(r,c) for r in range(7) for c in (4,6,8)})
        b.place("ghostbox", {(r,c) for r in range(7) for c in (3,5,7)})
    elif n == 418:
        for r,c in ((8,3), (9,2), (10,3)):
            b.bar("blossomreel", rect(r,c,r,c+5), True)
        b.place("sculpture", (active & rect(8,0,10,8))-b.occupied)
        b.add("millcart", (2,2))
        b.raised = (active & rect(0,0,6,8))-rect(0,2,2,6)
    elif n == 419:
        b.squares("cabinet", [(r,c) for r in range(0,10,2) for c in (0,7)])
        b.place("egg", rect(0,2,8,3) | rect(0,5,8,6))
        b.soil = groups["cabinet"]
    elif n == 420:
        b.place("crate", rect(0,2,10,3)-b.vacant, hp=2)
        b.spikes = rect(0,7,10,8)
        b.vacant.update(b.spikes - groups["camera"])
        b.raised = rect(0,4,1,6) | rect(9,4,10,6)
        b.snow = groups["diamondcase"].copy()
    elif n == 422:
        b.place("violet", {(r,c) for r in range(6) for c in range(2,8-r)}, hp=2)
        b.snow = groups["emerald"].copy()
    elif n == 423:
        b.place("ironseal", rect(1,1,2,2) | rect(2,3,3,4))
        b.raised = (active & rect(0,0,4,5))-b.occupied
        b.snow = groups["mummy"].copy()
    elif n == 424:
        b.place("crate", {(r,c) for r,c in active-b.occupied if r+c >= 7 and (r,c) not in
                          points(l["exposed_opening_syrup"])}, hp=2)
    elif n == 425:
        b.sheet(4,3,7,5, top=[3,4,5]*3)
    elif n == 426:
        b.snow = active - rect(0,5,2,8) - rect(3,5,4,6) - groups["launcher"]
        b.raised = b.snow - b.occupied
    elif n == 427:
        for region in l["snow_opening_regions"]:
            b.snow.update(points(region))
            r,c = min(region)
            b.raised.update({(r,c),(r,c+2),(r+2,c),(r+2,c+2),(r+1,c+1)})
        b.place("bloom", (active - b.snow - b.occupied) -
                (rect(0,0,2,4) | rect(3,0,5,1)))
    elif n == 428:
        b.place("crate", {(3,2),(3,6),(4,1),(4,2),(4,6),(4,7),(7,4)} | rect(5,0,5,8) | rect(6,3,6,5))
    elif n == 429:
        b.snow = active & rect(6,0,10,8)
        b.raised = rect(6,0,6,8) | rect(7,0,9,0) | rect(7,8,9,8)
    elif n == 430:
        b.sheet(0,0,5,4, right=range(1,5))
        b.sheet(6,0,9,8, top=[1,2,3,5,6,7])
    elif n == 431:
        b.raised = points(l["snowman_opening_cells"])
        b.snow = active - rect(0,0,2,3)
    elif n == 433:
        b.place("pumpkin", {(r,c) for r in range(3,11) for c in (10-r,11-r)})
        b.raised = {(r,c) for r,c in active if r+c >= 13}
    elif n == 435:
        b.sheet(0,4,4,8, left=[0,1,3,4])
        b.sheet(5,4,10,8, left=[5,5,7,7,8,8,10,10])
    elif n == 436:
        b.place("violet", rect(4,1,6,7))
        b.place("ghostbox", {(3,4),(7,4),(5,0),(5,8)})
        b.raised = rect(7,1,10,3) | rect(7,5,10,7)
    elif n == 437:
        b.place("pumpkin", rect(0,0,4,2) | rect(0,6,4,8))
    elif n == 438:
        b.place("bloom", rect(2,0,10,0) | rect(10,1,10,8))
    elif n == 439:
        b.snow = rect(5,0,10,8) | rect(3,0,4,0) | rect(3,8,4,8)
        b.raised = b.snow - b.occupied
    elif n == 441:
        b.place("bloom", {(r,c) for r in range(3) for c in (1,2,4,5,7,8)} |
                         {(r,c) for r in (8,9,10) for c in (0,1,3,4,6,7)})
        b.place("crate", rect(3,1,7,2) | rect(3,4,7,5) | {(8,2),(8,5)}, hp=3)
    elif n == 442:
        b.place("ironseal", rect(2,5,2,7) | rect(3,5,5,5) | rect(3,7,5,7) |
                rect(6,1,6,7) | {(7,4)} | rect(8,1,8,7))
        b.raised = {(1,6),(1,8),(3,8),(5,8),(7,0),(7,8)} | {(9,c) for c in range(0,9,2)}
        b.snow = groups["ironseal"] | set().union(*(points(group) for group in l["ice_clusters"][1:]))
    elif n == 443:
        b.add("millcart", (4,4))
        b.place("bloom", active - b.occupied - rect(0,1,3,7))
        b.soil = (active & rect(7,0,10,8)) - {(7,4)} | groups["stormbell"]
    elif n == 444:
        b.place("egg", rect(1,2,8,3))
        b.snow = groups["crownlion"].copy()
    elif n == 445:
        b.sheet(3,0,10,1, right=[7,8,9])
        b.sheet(3,2,10,3, right=[5,6,7])
        b.sheet(3,4,10,5, right=[3,4,5])
    elif n == 448:
        b.place("crate", points(l["opening_crate_cells"]))
        b.raised = points(l["opening_snow_cells"])
    elif n == 450:
        b.place("pumpkin", points(l["opening_pumpkin_cells"]))
        b.sheet(7,0,10,1, right=[7,8,9,10])
        b.sheet(7,4,10,5, left=[7,8,9,10])
        b.sheet(3,6,7,8, left=[4,4,5,5,6,6])
        b.snow = groups["diamondcase"].copy()
    elif n not in (421,432,434,440,446,447,449):
        raise ValueError(f"{n} missing survey")
    # Gold frames distinguish separate beds even when their edges almost meet.
    if n == 443:
        beds = [rect(7,c,10,c+1) for c in (0,2,5,7)]
        beds.extend([{p} for p in sorted(groups["bloom"] - set().union(*beds))])
        b.options["bloomBeds"] = [dict(cells=b.cells(group)) for group in beds]
    elif n == 447:
        beds = [{(r,c) for r in rows if (r,c) in groups["bloom"]}
                for rows in (range(3), range(8,11)) for c in (0,1,2,6,7,8)]
        b.options["bloomBeds"] = [dict(cells=b.cells(group)) for group in beds]
    if b.sheets:
        b.hidden(json.loads((Path(__file__).parent / "blueprint_contents.json").read_bytes())[str(n)])
    if "Syrup" in l["goals"]:
        seeds = points(l.get("syrup_seed_cells", []))
        if n == 424:
            seeds = rect(7,7,8,8) | rect(9,5,10,6) | points(l["exposed_opening_syrup"])
        elif n == 432:
            seeds = rect(5,3,9,7)
        elif n == 438:
            seeds = groups["millcart"]
        if len(active-seeds) != l["goals"]["Syrup"]:
            raise ValueError(f"{n} syrup count")
        # Exposed syrup is an empty floor, isolated from the refill by the
        # opening obstacles. It receives ordinary tiles only as gravity reaches it.
        b.vacant.update(seeds-b.occupied)
        b.options.update(floorTransportVersion=3, coveredFloorCells=b.cells(seeds))
