"""Layer assignments in the supplied dial and jewel case reveals."""
from author_levels import rectangle as rect, points


def case(b):
    # The five exposed contacts face up, down, right, up and down.
    dial = b.add("diamondcase", (2,1), hp=5)
    keys = []
    for r,c,r2,c2 in ((1,8,2,8),(4,7,3,7),(5,8,5,7),(6,7,7,7),(9,8,8,8)):
        head = b.cell((r,c))
        b.vacant.add((r,c))
        keys.append(dict(**head, caseX=dial["x"], caseY=dial["y"], cells=[head,b.cell((r2,c2))]))
    b.options["diamondKeys"] = keys
    b.place("crate", rect(0,6,10,8)-b.vacant)
    b.place("locker", points(b.layout["large_jewel_bank"]["cells"]))


def vaults(b):
    vaults = []

    def vault(top, left, bottom, right, phases, groups=()):
        region = rect(top, left, bottom, right)
        width, height = right-left+1, bottom-top+1
        b.add("referencevault", (bottom,left), hp=phases[0][1], color=phases[0][0], dimensions=(width, height))
        payload = []
        for family, hp, anchors, options in groups:
            for r, c in sorted(anchors):
                payload.append(dict(**b.cell((r,c)), family=family, hp=hp, **options))
                footprint = rect(r-1,c,r,c) if family == "laser" else {(r,c)}
                if not footprint <= region:
                    raise ValueError(f"{b.n}: overlapping safe contents")
                region.difference_update(footprint)
        payload.extend(dict(**b.cell(p), family="coin", hp=1) for p in sorted(region))
        vaults.append(dict(**b.cell((bottom,left)), width=width, height=height,
                           phases=[dict(color=c, count=v) for c,v in phases], payload=payload))

    if b.n == 460:
        vault(0,6,6,8, [(4,20),(1,30),(2,15)], [
            ("coop",1,rect(6,6,6,8),dict(color=0)),
            ("coop",1,rect(0,8,2,8),dict(color=1))])
    elif b.n == 480:
        vault(0,0,4,3, [(4,5)], [("millcart",1,{(2,1),(2,2)}, {})])
        b.guards = {(6,4),(8,4),(10,4)}
        vault(5,0,10,4, [(5,10),(2,7)], [
            ("ghostbox",1,points(b.layout["ghost_container_cells"]), {}),
            ("laser",3,b.guards,{})])
        b.options.update(laserPowerBarriers=True, guardianSealVersion442=1, guardianRayDirection452=1,
                         millCartEggSweep=True, millCartSweepVersion=1, turtleRollVersion=1,
                         ghostReleaseLimitPerTurn=-1)
    elif b.n == 495:
        vault(6,5,10,8, [(2,10),(4,10),(5,10)], [("frosttrellis",4,rect(9,5,10,8),{})])
        walls = [{(9,5),(10,5),(10,6)}, {(9,6)}, {(10,7)}, {(9,7),(9,8),(10,8)}]
        b.options["frostWalls"] = [dict(cells=b.cells(group), payload=[]) for group in walls]
    b.options["referenceVault"] = vaults[0]
    if len(vaults) > 1:
        b.options["additionalReferenceVaults"] = vaults[1:]
