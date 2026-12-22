"""Compare all 50 surveyed opening boards to Unity's resolved BoardModel snapshots."""

import argparse
from collections import Counter, defaultdict
from hashlib import sha256
import importlib.util
import json
from pathlib import Path
import re
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

import numpy as np
from PIL import Image

from level_reports import surface_family


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("chapter7_audit", HERE.parent / "Chapter7/review_reference.py")
chapter7 = importlib.util.module_from_spec(spec)
spec.loader.exec_module(chapter7)
REF, LEVELS, equal, load, sha = chapter7.REF, chapter7.LEVELS, chapter7.equal, chapter7.load, chapter7.sha
GOALS = dict(chapter7.GOALS, Mjolnir="stormbell")
LAYERS = {"Green circuit plate": "diamondKeyCells", "Data Key": "diamondKeyCells",
          "Open purple floor": "coveredFloorCells"}
DELIVERIES = chapter7.POWERS | {"Flyer", "White flight power with blue slits", "Tile obscured or unresolved"}
CASE_DIALS = {355: (1, 5, 6), 365: (2, 1), 370: (4,), 390: (2, 2), 395: (1, 2, 2)}


def surveyed_line_bases(detail):
    bases = {}
    geometry = detail["geometry"]
    with Image.open(ROOT / detail["source"]["file"]) as source:
        for i, group in enumerate(detail["groups"]):
            family = surface_family(group["kind"])
            if family not in ("emerald", "blossomreel"):
                continue
            footprint = list(map(tuple, group["footprint"]))
            endpoints = min(footprint), max(footprint)
            scores = []
            for row, col in endpoints:
                x = round(geometry["x0"] + col * geometry["dx"])
                y = round(geometry["y0"] + row * geometry["dy"])
                radius = int(min(geometry["dx"], geometry["dy"]) * .41)
                patch = source.crop((x-radius, y-radius, x+radius, y+radius)).convert("RGB")
                red, green, blue = np.asarray(patch, dtype=float).transpose(2, 0, 1)
                if family == "emerald":
                    # The red-orange grinder display is absent at the tip of the shaft.
                    marker = (red > 160) & (green > 36) & (green < 164) & (blue < 70) & (red > green * 1.35)
                else:
                    # The indigo switch housing covers more of its cell than the Jester's cap.
                    marker = (blue > green * 1.5) & (blue > red * 1.4) & (blue > 83)
                scores.append(int(marker.sum()))
            if max(scores) < 100 or max(scores) <= 1.5 * min(scores):
                raise ValueError(f"L{detail['level']} {family} ambiguous endpoint markers {scores} at {endpoints}")
            bases[i] = endpoints[scores.index(max(scores))]
    return bases


def audit(n, raw):
    level = LEVELS / f"C08_L{n}.json"
    definition = load(level)
    layout_path, detail_path = REF / f"Layouts/Level{n}.json", REF / f"OpeningDetails/Level{n}Cells.json"
    layout, detail, snap = load(layout_path), load(detail_path), json.loads(raw)
    for frame in (layout["reviewed_source"], detail["source"]):
        equal(sha(ROOT / frame["file"]), frame["sha256"].lower(), f"L{n} recorded frame")
    rows = definition["rows"]
    equal((rows, definition["columns"]), (layout["geometry"]["rows"], layout["geometry"]["cols"]), f"L{n} dimensions")
    equal(detail["geometry"], layout["geometry"], f"L{n} reference coordinates")

    def pos(piece):
        return rows - 1 - piece["y"], piece["x"]

    cells = {tuple(c["cell"]): c for c in detail["cells"]}
    mask = {(r, c) for r, row in enumerate(layout["playable_rows"]) for c in row}
    bodies = {pos(p): p for p in snap["pieces"]}
    layers = {key: {pos(p) for p in snap[key]} for key in
              ("coveredFloorCells", "spikeTrapCells", "petalCells", "diamondKeyCells")}
    equal(len(detail["cells"]), len(cells), f"L{n} unique reference entries")
    equal(set(cells), mask, f"L{n} reference ledgers")
    equal({pos(p) for p in definition["activeCells"]}, mask, f"L{n} authored mask")
    equal(len(snap["pieces"]), len(bodies), f"L{n} unique Unity pieces")
    equal(set(bodies).union(*layers.values()), mask, f"L{n} native opening footprint")
    equal((snap["turn"], snap["status"]), (0, "Playing"), f"L{n} opening")
    if "syrup_seed_cells" in layout:
        equal(layers["coveredFloorCells"], set(map(tuple, layout["syrup_seed_cells"])), f"L{n} Syrup seeds")
    if n == 374:
        soil = load(REF / "OpeningDetails/Level374Soil.json")
        equal(mask - layers["coveredFloorCells"], set(map(tuple, soil["positions"])), "L374 Soil cells")
    if n in (380, 390):
        cover = "Crowned Lion" if n == 380 else "Pink Diamond case"
        equal(layers["spikeTrapCells"], {rc for rc, c in cells.items() if c["kind"] == cover},
              f"L{n} concealed Briar Plates")
    if n in (372, 373, 395):
        if n == 372:
            authored = [p for wall in definition["frostWalls"] for p in wall["payload"]]
            cover = {rc for rc, c in cells.items() if surface_family(c["kind"]) == "frosttrellis"}
            equal({(p["family"], p["hp"]) for p in authored}, {("crownlion", 2)}, "L372 concealed Guardians")
        else:
            field, caption = (("concealedPumpkinCells", "Purple Flower") if n == 373 else
                              ("concealedGuardianCells", "Pink Diamond case"))
            authored = definition[field]
            cover = {rc for rc, c in cells.items() if c["kind"] == caption}
        equal({pos(p) for p in authored}, cover, f"L{n} concealed obstacle coordinates")
        equal(len(authored), len(cover), f"L{n} concealed obstacle count")
    for ledger in (layout, detail):
        equal(snap["moves"], ledger["opening_moves"], f"L{n} moves")
        equal({p["family"]: p["count"] for p in snap["goals"]}, {GOALS[k]: v for k, v in ledger["goals"].items()},
              f"L{n} HUD goals")
    owners = defaultdict(set)
    for rc, p in bodies.items():
        owners[p["ownerId"] or p["id"]].add(rc)
    stats = Counter(playableCells=len(mask))
    for rc, item in cells.items():
        kind = item["kind"]
        p = bodies.get(rc, {})
        where = f"L{n} row/column {rc} {kind}"
        if kind == "Regular tile":
            equal((p.get("family"), p.get("color")), ("gem", chapter7.COLORS[item["color"]]), where)
            stats["classifiedColors"] += 1
        elif kind in DELIVERIES:
            equal((p.get("family"), p.get("color") in chapter7.COLORS.values()), ("gem", True), where)
            if n == 357:
                # The frame at 65.0s before the Flyers land exposes both complete columns.
                pre_delivery = ("rr", "yr", "gg", "yr", "rg", "gg", "yy", "br", "gr", "rg")
                equal(p["color"], {"r": 2, "g": 1, "b": 5, "y": 4}[pre_delivery[rc[0]][rc[1]]], where)
                stats["entryColorsRecoveredFromFootage"] += 1
            stats["entryOrObscuredCells"] += 1
        elif kind in LAYERS:
            equal((bool(p), rc in layers[LAYERS[kind]]), (False, True), where)
            stats["exposedLayerCells"] += 1
        else:
            family = surface_family(kind)
            equal(p.get("family"), family, where)
            if "object_index" not in item or family == "frosttrellis":
                equal(owners[p["ownerId"] or p["id"]], {rc}, where + " individual piece")
            stats["visibleObstacleCells"] += 1
    frost_groups = {frozenset(map(tuple, cluster)) for cluster in layout.get("ice_clusters", [])}
    equal({frozenset(pos(cell) for cell in wall["cells"]) for wall in definition.get("frostWalls", [])},
          frost_groups, f"L{n} linked Frost Trellis panels")
    dials = []
    line_bases = surveyed_line_bases(detail)
    for i, group in enumerate(detail["groups"]):
        region = set(map(tuple, group["footprint"]))
        equal(region, {rc for rc, item in cells.items() if item.get("object_index") == i}, f"L{n} reference group {i}")
        family = surface_family(group["kind"])
        if family != "frosttrellis":
            p = bodies[min(region)]
            equal(owners[p["ownerId"] or p["id"]], region, f"L{n} {family} shared footprint {i}")
        if i in line_bases:
            roots = {rc for rc in region if bodies[rc]["ownerId"] == bodies[rc]["id"]}
            equal(roots, {line_bases[i]}, f"L{n} {family} visible base direction {i}")
            stats["emeraldGrinderOrientations" if family == "emerald" else "blossomReelOrientations"] += 1
        if family == "diamondcase":
            dials.append((min(region), bodies[min(region)]["hp"]))
        if family == "stormbell":
            equal({bodies[rc]["hp"] for rc in region}, {5}, f"L{n} Storm Bell stages")
    equal(tuple(hp for _, hp in sorted(dials)), CASE_DIALS.get(n, ()), f"L{n} case dials")
    stats["visibleObstaclePieces"] = sum(p["family"] not in ("gem", "power") and p["ownerId"] in (0, p["id"])
                                          for p in bodies.values())
    stats["surveyedGroups"] = len(detail["groups"])
    return dict(level=n, **stats, definitionSHA256=sha(level), snapshotSHA256=sha256(raw).hexdigest(),
                layoutSHA256=sha(layout_path), cellsSHA256=sha(detail_path))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--publish-from", type=Path, help="Unity Verify output containing Unity.log and Snapshots/")
    folder = parser.parse_args().publish_from
    archive, receipt = HERE / "NativeOpeningSnapshots.zip", HERE / "ReferenceAudit.json"
    numbers = range(351, 401)
    if folder:
        log = (folder / "Unity.log").read_text("utf-8", errors="replace")
        if "CHAPTER8_VERIFIED " not in log or "Initialize engine version: 2022.3.62f3" not in log:
            raise ValueError("A completed Unity 2022.3.62f3 review is required.")
        raw = {n: (folder / f"Snapshots/Level{n}.json").read_bytes() for n in numbers}
    else:
        with ZipFile(archive) as saved:
            raw = {n: saved.read(f"Level{n}.json") for n in numbers}
    records = [audit(n, raw[n]) for n in numbers]
    totals = Counter()
    for row in records:
        totals.update({k: v for k, v in row.items() if isinstance(v, int) and k != "level"})
        if folder:
            marker = f"CHAPTER8_MODEL_OK {row['level']} cells={row['playableCells']} seeds=3 sha256={row['definitionSHA256']}"
            if not re.search("^" + marker + "$", log, re.M):
                raise ValueError(f"Stale native opening for level {row['level']}")
    result = dict(unity="2022.3.62f3", totals=dict(totals), levels=records)
    if folder:
        with ZipFile(archive, "w") as saved:
            for n in numbers:
                saved.writestr(ZipInfo(f"Level{n}.json"), raw[n], compress_type=ZIP_DEFLATED, compresslevel=9)
        receipt.write_bytes((json.dumps(result, indent=2) + "\n").encode())
    else:
        equal(result, load(receipt), "Published Chapter 8 reference audit")
    print(dict(totals))


if __name__ == "__main__":
    main()
