"""Case quotas, two-square key strips and safe contents from the recorded reveals."""
from author_levels import rectangle as rect, points


def cases(b):
    # Each strip starts at the connector. All coordinates here are top-down.
    enclosures = {
        420: [((4,4), [(1,3,2,3), (3,3,4,3)]), ((8,4), [(5,3,6,3), (7,3,8,3), (9,3,10,3)])],
        # The reveal on attempt one shows a right-facing connector above
        # an upward-facing one. Their tails continue under the two edge eggs.
        435: [((7,1), [(2,5,2,4)]), ((10,1), [(3,5,4,5)])],
        450: [((2,6), [(4,7,4,6)]), ((10,6), [(5,7,5,6), (6,7,6,6)])]
    }
    keys = []
    for anchor, strips in enclosures[b.n]:
        case = b.add("diamondcase", anchor, hp=len(strips))
        for r,c,r2,c2 in strips:
            head = b.cell((r,c))
            b.vacant.add((r,c))
            keys.append(dict(**head, caseX=case["x"], caseY=case["y"], cells=[head,b.cell((r2,c2))]))
    b.options["diamondKeys"] = keys


def vaults(b):
    vaults = []

    def vault(top, left, bottom, right, phases, groups=()):
        region = rect(top, left, bottom, right)
        width, height = right-left+1, bottom-top+1
        b.add("referencevault", (bottom,left), hp=phases[0][1], color=phases[0][0], dimensions=(width, height))
        payload = []
        for family, hp, anchors in groups:
            for r, c in sorted(anchors):
                payload.append(dict(**b.cell((r,c)), family=family, hp=hp))
                if family == "watchlantern":
                    b.deliveries.add((r,c))
                footprint = rect(r-1,c,r,c+1) if family == "stormbell" else {(r,c)}
                if not footprint <= region:
                    raise ValueError(f"{b.n}: overlapping safe contents")
                region.difference_update(footprint)
        payload.extend(dict(**b.cell(p), family="coin", hp=1) for p in sorted(region))
        vaults.append(dict(**b.cell((bottom,left)), width=width, height=height,
                           phases=[dict(color=c, count=v) for c,v in phases], payload=payload))

    if b.n == 425:
        # The dial passes from green to blue to red. The first reveal shows
        # two opposite corners of stone around the twenty-one coins.
        vault(8,0,10,8, [(1,14),(5,30),(2,20)],
              [("sculpture",3, {(8,7),(8,8),(9,8),(9,0),(10,0),(10,1)})])
    elif b.n == 440:
        # The top-right delivery pieces are already one cell lower in the later
        # reveal ledger. The first yellow safe release shows them on row one.
        b.place("locker", points(b.layout["large_jewel_bank"]["cells"]))
        vault(0,0,3,2, [(2,6)], [("stormbell",5, [(3,1)]), ("watchlantern",2, [(0,1),(0,2)])])
        vault(1,6,4,8, [(4,4)], [("stormbell",5, [(4,6)]), ("watchlantern",2, [(1,6),(1,7)])])
        vault(6,0,9,2, [(1,29)])
        vault(7,6,10,8, [(5,27)])
    b.options["referenceVault"] = vaults[0]
    if len(vaults) > 1:
        b.options["additionalReferenceVaults"] = vaults[1:]
