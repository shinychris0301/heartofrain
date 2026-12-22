"""Supplementary opening and reveal survey. Pairs are top-down row, column."""
from author_levels import rectangle as rect, points
from reference_vaults import case, vaults


def roosts(b):
    cells = points(b.layout.get("chicken_coop_cells", []))
    if not cells or b.n == 460:
        return
    occupied = points(b.layout["opening_occupied_chicken_coops"])
    if b.n == 472:
        for i,p in enumerate(((0,0),(0,8),(9,8),(9,0))):
            b.add("coop",p,hp=1,color=i)
    else:
        # Bank membership is independent of size and connectedness. All 23
        # on 484 go into hiding together, leaving no occupied coop on turn two.
        b.place("coop",occupied,hp=1,color=0)
        b.place("coop",cells-occupied,hp=1,color=1)


def sheets(b):
    n = b.n
    if n == 455:
        b.sheet(0,4,9,8,left=[0,1,2,7,8,9]*2)
    elif n == 465:
        b.sheet(0,0,9,2,right=range(2,8))
        b.place("ironseal",rect(0,0,7,2))
        for c in range(3):
            b.bar("blossomreel",rect(8,c,9,c),False)
    elif n == 470:
        b.sheet(3,0,6,3,top=[1,2],right=[3,4,4,5,5,6,6])
        b.sheet(7,0,10,3,right=[7,8,9,10]*2)
        b.sheet(0,6,10,8,left=[4,5,6])
        case(b)
    elif n == 480:
        b.sheet(5,5,10,8,top=[5,6,7]*3,left=[6,7,8,9]*3)
    elif n == 490:
        for r, count in ((0,1),(4,2),(8,3)):
            b.sheet(r,1,r+2,3,right=[r+1]*count)
        b.raised = b.covered.copy()
        b.snow = points(b.layout["police_reveal_cells"])
    elif n == 495:
        b.shaped_sheet("upper_right","left",[(r,4) for r in (1,2,3)])
        b.shaped_sheet("lower_left","top",[(5,c) for c in (0,1,2)]*2)
        b.place("egg",b.covered-b.occupied)


def transcribe(b):
    n, l, active, groups = b.n, b.layout, b.active, b.regions
    roosts(b)
    for field, family in (
        ("mjolnir_footprints", "stormbell"), ("water_tank_anchors", "springreservoir"),
        ("sword_rack_footprints", "swordrack"), ("camera_footprints", "camera"),
        ("launcher_footprints", "launcher"), ("opening_bulb_cabinet_anchors", "cabinet"),
        ("revealed_bulb_cabinet_anchors", "cabinet")
    ):
        b.squares(family, l.get(field, []))
    for field, family in (
        ("reviewed_coil_cells", "coil"), ("opening_armadillos", "millcart"),
        ("opening_armadillo_cells", "millcart"), ("opening_hungry_flower_cells", "bloom"),
        ("opening_pumpkin_cells", "pumpkin"), ("opening_pumpkins", "pumpkin"),
        ("opening_police", "watchlantern"), ("police_reveal_cells", "watchlantern"),
        ("bottom_covered_cells", "sculpture"), ("opening_sculpture_cells", "sculpture"),
        ("opening_purple_flower_cells", "violet"), ("flower_opening_cells", "violet"),
        ("ice_opening_cells", "frosttrellis")
    ):
        b.place(family, points(l.get(field, [])))
    if n != 480:
        b.place("ghostbox",points(l.get("ghost_container_cells",[])))
    for kind, bank in l.get("stationary_figure_banks", {}).items():
        if n == 481:
            # The lower reels leave empty squares while the upper reels still
            # block the column. The six guardians per column enter from above.
            b.options["guardianReserveByColumn"] = [sum(c==x for _,c in bank) for x in range(b.cols)]
        else:
            b.place(dict(Lion="crownlion", Sculpture="sculpture", Mummy="mummy", Knight="ironseal")[kind], points(bank))
    for field, family in (("opening_lion_cells","crownlion"),("opening_mummy_cells","mummy")):
        b.place(family, points(l.get(field,[]))-groups[family])
    for pair in l.get("syrup_jar_footprints", []):
        horizontal = min(pair)[0] == max(pair)[0]
        b.add("syrupbottle", tuple(min(pair) if horizontal else max(pair)), horizontal=horizontal)
    for track in l.get("emerald_gate", {}).get("footprints", l.get("emerald_track_cells",[])):
        reverse = n == 455 or n == 497 and min(track)[1] == max(track)[1]
        b.bar("emerald", track, reverse, color=1 if n == 478 else 3)
    for track in l.get("opening_jester_tracks", []):
        # The 481 ledger lists the moving head first. Other tracks list the crank first.
        origin = track[-1] if n == 481 else track[0]
        horizontal = min(track)[0] == max(track)[0]
        b.bar("blossomreel", track, (origin == max(track)) == horizontal)
    if n in (460,480,495):
        vaults(b)
    if "blueprint_coverage" in l:
        sheets(b)
    if "spike_trap_cells" in l:
        b.spikes = points(l["spike_trap_cells"])
        b.vacant.update(b.spikes - b.occupied)
    if groups["frosttrellis"]:
        walls = l.get("ice_clusters", [l["ice_opening_cells"]])
        b.options["frostWalls"] = [dict(cells=b.cells(group), payload=[]) for group in walls]
    if n == 453:
        b.place("crate",points(l["opening_crate_cells"]),hp=2)
    elif n == 454:
        b.place("egg",rect(0,0,2,2)|rect(0,6,2,8)|{(3,c) for c in (1,2,6,7)}|rect(4,1,5,7))
    elif n == 457:
        b.raised = points(l["opening_snow_cells"])
        b.snow = groups["millcart"] | groups["crownlion"]
    elif n == 460:
        b.raised = points(l["opening_snow_cells"])
    elif n == 461:
        for r,c in l["opening_crate_cells"]:
            b.add("crate",(r,c),hp=2 if r<6 else 4)
    elif n == 462:
        b.soil = groups["swordrack"] | groups["launcher"]
    elif n == 463:
        b.snow = points(l["opening_snow_cells"])
        b.raised = b.snow - b.occupied
    elif n == 465:
        b.place("laser",{tuple(max(pair)) for pair in l["spike_trap_footprints"]})
    elif n == 466:
        b.place("egg",{(r,c) for r in range(5) for c in range(9)
                       if (r+c)%2 == 1 and (r,c) in active-b.occupied})
    elif n == 467:
        b.snow = groups["ghostbox"] | groups["emerald"] | rect(9,0,10,1) | rect(9,7,10,8)
        b.raised = {(9,1),(9,7)}
    elif n == 469:
        b.place("pumpkin",points(l["pumpkin_bank"]["cells"]))
    elif n == 471:
        b.bar("blossomreel",rect(0,1,2,1),True)
        b.bar("blossomreel",rect(8,7,10,7),False)
        for r in range(3):
            b.bar("blossomreel",rect(r,7,r,8),True)
            b.bar("blossomreel",rect(r+8,0,r+8,1),False)
    elif n == 472:
        b.place("egg",rect(0,3,1,5) | rect(2,2,3,6))
    elif n == 473:
        b.snow = active - (rect(0,0,5,4)-groups["coop"])
        b.raised = b.snow - b.occupied
    elif n == 474:
        b.place("violet",rect(0,3,10,4) | rect(5,0,6,7),hp=2)
    elif n == 476:
        # The lower leaf at (4,0) crosses the frame of the separate vertical
        # pair in column one. Sampled gold alone merges these two planters.
        beds = [(2,1,2,1), (2,2,2,3), (2,4,3,4), (3,1,4,1), (4,0,4,0),
                (4,4,5,4), (5,0,6,0), (5,3,6,3), (6,4,6,4), (6,5,6,6),
                (6,7,6,8), (7,2,7,3), (7,4,7,5), (7,8,8,8), (8,2,8,3),
                (9,6,9,7), (9,8,9,8), (10,4,10,5), (10,6,10,6)]
        b.options["bloomBeds"] = [dict(cells=b.cells(rect(*bed))) for bed in beds]
    elif n == 477:
        b.snow = points(l["opening_snow_cells"])
    elif n == 479:
        for r,c in sorted(active-b.occupied-rect(0,0,4,3)):
            b.add("crate",(r,c),hp=1 if r<5 else 3)
    elif n == 482:
        b.place("pumpkin",rect(0,5,8,6))
        b.place("bloom",rect(0,2,4,4) | rect(6,2,10,4))
    elif n == 483:
        b.place("violet",{(r,c) for r in range(7) for c in (1,3,5,7)},hp=2)
        b.raised = rect(0,0,6,8) - b.occupied
        b.snow = groups["stormbell"].copy()
    elif n == 484:
        b.place("sculpture",rect(1,7,9,7)|rect(10,6,10,8))
    elif n == 485:
        b.place("locker",points(l["large_jewel_bank"]["cells"]))
        b.place("egg",(active & rect(0,3,6,8))-b.occupied)
        b.raised = points(l["opening_snow_cells"])
    elif n == 486:
        b.place("millcart",{(2,1),(3,1)})
        b.place("bloom",active & rect(7,0,10,8))
    elif n == 487:
        b.place("crate",rect(4,0,10,3)-b.occupied,hp=2)
    elif n == 488:
        b.soil = b.occupied.copy()
    elif n == 491:
        b.place("pumpkin",points(l["pumpkin_bank"]["cells"]))
        b.place("millcart",{(1,7),(1,8)})
    elif n == 492:
        b.raised = rect(0,0,0,4)
        b.snow = points(l["opening_snow_cells"]) | groups["stormbell"]
        b.place("bloom",{(r,c) for r,c in active if 5<=r+c<=7 and c<=4 and r<=7})
        b.place("crate",active-b.occupied-b.snow-rect(0,5,4,8),hp=2)
    elif n == 493:
        b.place("violet",active & rect(0,0,3,8),hp=2)
    elif n == 496:
        b.place("bloom",rect(8,0,9,3)|rect(10,2,10,3)|rect(7,4,8,7)|rect(9,4,9,5))
    elif n == 497:
        b.place("millcart",rect(0,0,0,2))
        b.soil = rect(0,0,9,2)
    elif n == 498:
        b.raised = points(l["opening_snow_cells"])
        b.snow = groups["launcher"].copy()
        b.place("violet",rect(0,4,4,8)-b.occupied,hp=2)
    if "Syrup" in l["goals"]:
        seeds = points(l.get("syrup_seed_cells", []))
        if n == 461:
            seeds = {(8,4),(8,6),(9,4),(9,6)}
        if n == 468:
            seeds.update(rect(6,0,7,1))
        if len(active-seeds) != l["goals"]["Syrup"]:
            raise ValueError(f"{n} syrup count")
        b.vacant.update(seeds-b.occupied)
        b.options.update(floorTransportVersion=3, coveredFloorCells=b.cells(seeds))
