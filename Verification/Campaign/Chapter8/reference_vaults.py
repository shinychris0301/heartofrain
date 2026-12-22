"""Reproduce the Chapter 8 cabinet reveals and Rain Key flights from the recorded attempts."""

import json
from pathlib import Path


DERIVED = Path(__file__).resolve().parents[2] / "Evidence/MatchVillains237/Derived"
COLORS = {"green": 1, "red": 2, "yellow": 4, "blue": 5}


def observation(name):
    return json.loads((DERIVED / name / "Observation.json").read_bytes())


# Each strip starts at the connector and ends at the far end of the card.
# Case order and coordinates read from the top left of the original recording.
KEY_STRIPS = {
    355: [
        [(0, 3, 0, 4)],
        [(2, 8, 2, 7), (2, 0, 2, 1), (1, 5, 1, 6), (0, 0, 1, 0), (4, 2, 5, 2)],
        [(8, 7, 8, 6), (0, 7, 0, 8), (4, 1, 4, 0), (5, 6, 5, 7), (9, 7, 10, 7), (5, 8, 4, 8)],
    ],
    365: [[(6, 3, 5, 3), (6, 4, 5, 4)], [(6, 6, 5, 6)]],
    370: [[(4, 2, 5, 2), (4, 6, 5, 6), (5, 0, 6, 0), (5, 8, 6, 8)]],
    390: [[(4, 3, 3, 3), (4, 4, 3, 4)], [(4, 1, 3, 1), (4, 2, 3, 2)]],
    395: [[(4, 7, 4, 6)], [(5, 4, 7, 4), (5, 7, 7, 7)], [(10, 6, 8, 6), (10, 8, 8, 8)]],
}


def configure_vaults_keys(n, level, detail):
    rows = level["rows"]

    def cell(r, c):
        return {"x": c, "y": rows - 1 - r}

    def piece(r, c, family, hp):
        return dict(**cell(r, c), family=family, hp=hp)

    cases = sorted((o for o in level["obstacles"] if o["family"] == "diamondcase"),
                   key=lambda o: (-o["y"], o["x"]))
    if cases:
        keys = []
        for case, strips in zip(cases, KEY_STRIPS[n], strict=True):
            case["hp"] = len(strips)
            for r, c, end_r, end_c in strips:
                dr, dc = end_r - r, end_c - c
                size = abs(dr) + abs(dc)
                if size == 0 or (dr and dc):
                    raise ValueError(f"Rain Key on level {n} must occupy a straight strip")
                footprint = [cell(r + i * dr // size, c + i * dc // size) for i in range(size + 1)]
                keys.append(dict(**cell(r, c), caseX=case["x"], caseY=case["y"], cells=footprint))
        level["diamondKeys"] = keys

    vaults = []
    for group in detail["groups"]:
        kind = group["kind"]
        if kind not in {"Color vault", "Four-color door", "Red safe", "Yellow safe"}:
            continue
        region = {tuple(p) for p in group["footprint"]}
        top, left = min(region)
        bottom, right = max(region)
        payload = []
        if n == 360:
            design = observation("TwoColorVaults360")["design"]
            phases = [(COLORS[p["color"]], p["count"]) for p in
                      design["left_required" if left == 0 else "right_required"]]
            remaining = region.copy()
            for r, c in design["mjolnir_cabinet_top_left"]:
                if (r, c) in region:
                    payload.append(piece(r + 1, c, "stormbell", 5))
                    remaining.difference_update((r + dy, c + dx) for dy in (0, 1) for dx in (0, 1))
            payload.extend(piece(r, c, "coin", 1) for r, c in sorted(remaining))
        elif n == 370:
            phases = [(2, 11), (4, 11), (1, 11), (5, 10)]
            reveal = json.loads((DERIVED.parent / "Setup/LowerDoor370/Reveal.json").read_bytes())
            for key, family, hp in (("knights", "ironseal", 1), ("coins", "coin", 1), ("coil", "coil", 3)):
                payload.extend(piece(r, c, family, hp) for r, c in reveal[key])
        elif n == 395:
            # The entry shows yellow 10 before the starter deliveries reduce the dial to seven.
            phases = [(2, 10)] if kind == "Red safe" else [(4, 10), (2, 15)]
            payload.extend(piece(r, c, "coin", 1) for r, c in sorted(region))
        else:
            raise ValueError(f"Unreviewed color vault on level {n}")
        anchor = cell(bottom, left)
        obstacle = next(o for o in level["obstacles"] if o["family"] == "referencevault"
                        and (o["x"], o["y"]) == (anchor["x"], anchor["y"]))
        obstacle["color"], obstacle["hp"] = phases[0]
        vaults.append(dict(**anchor, width=right-left+1, height=bottom-top+1,
                           phases=[dict(color=color, count=count) for color, count in phases], payload=payload))
    if vaults:
        level["referenceVault"] = vaults[0]
        if len(vaults) > 1:
            level["additionalReferenceVaults"] = vaults[1:]
