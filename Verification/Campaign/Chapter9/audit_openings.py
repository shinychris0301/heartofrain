"""Reconcile saved Unity BoardSnapshots against layouts and expanded definitions."""
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile

from level_reports import LEVELS, REFERENCE, authored, read, surveyed


HERE = Path(__file__).resolve().parent
SQUARES = {"stormbell", "launcher", "springreservoir", "swordrack", "cabinet", "camera"}


def xy(cell):
    return cell["x"], cell["y"]


def positions(cells):
    return {xy(c) for c in cells}


def box(origin, width, height):
    x, y = origin
    return {(x + i, y + j) for j in range(height) for i in range(width)}


def footprint(level, item):
    family = item["family"]
    start = xy(item)
    if family in SQUARES or family == "diamondcase":
        side = 3 if family == "diamondcase" else 2
        return box(start, side, side)
    if family in ("laser", "syrupbottle"):
        return box(start, 2, 1) if item.get("horizontal") else box(start, 1, 2)
    if family == "referencevault":
        vaults = [level["referenceVault"], *level.get("additionalReferenceVaults", [])]
        vault = next(v for v in vaults if xy(v) == start)
        return box(start, vault["width"], vault["height"])
    if family in ("emerald", "blossomreel"):
        direction = -1 if item.get("reverse") else 1
        dx, dy = (direction, 0) if item.get("horizontal") else (0, direction)
        return {(start[0] + i*dx, start[1] + i*dy) for i in range(item["hp"])}
    return {start}


def audit(n, state):
    def check(ok, field):
        if not ok:
            raise ValueError(f"Level {n} differs at {field}")

    layout = read(REFERENCE / f"Layouts/Level{n}.json")
    level = read(LEVELS / f"C09_L{n}.json")
    surveyed_mask = {(r, c) for r, cols in enumerate(layout["playable_rows"]) for c in cols}
    check(authored(level, layout, surveyed_mask) == surveyed(layout, surveyed_mask), "recorded counts")
    active = {(c, layout["geometry"]["rows"]-1-r) for r, c in surveyed_mask}
    check(active == positions(level["activeCells"]), "mask")
    check(state["turn"] == 0 and state["moves"] == layout["opening_moves"], "opening")
    check({g["family"]:g["count"] for g in state["goals"]} ==
          {g["family"]:g["count"] for g in level["goals"]}, "goals")
    actual = {xy(p):p for p in state["pieces"]}
    check(len(actual) == len(state["pieces"]) and actual.keys() <= active, "piece positions")
    expected = {}
    for item in level["obstacles"]:
        origin = xy(item)
        family = item["family"]
        cells = footprint(level, item)
        check(not cells.intersection(expected), (family, origin, "overlap"))
        for cell in cells:
            piece = actual.get(cell)
            check(piece and piece["family"] == family, (family, origin, cell))
            if len(cells) > 1:
                check(piece["ownerId"] == actual[origin]["id"], (family, origin, cell, "owner"))
            expected[cell] = family
    check(expected == {cell:p["family"] for cell,p in actual.items()
                       if p["family"] not in ("snow", "gem", "blueprint")}, "unexpected body")
    for layer in ("snowCells", "snowmanCells", "spikeTrapCells", "coveredFloorCells"):
        check(positions(state[layer]) == positions(level.get(layer, [])), layer)
    check(positions(state["diamondKeyCells"]) == positions(level.get("diamondKeys", [])), "key heads")
    check(positions(state["snowmanCells"]) == {cell for cell,p in actual.items() if p["family"]=="snow"},
          "snowman positions")
    pins = set()
    covered = set()
    for sheet_id, sheet in enumerate(level.get("blueprints", [])):
        covered.update(box(xy(sheet), sheet["width"], sheet["height"]))
        pins.update((sheet_id,i,xy(pin)) for i,pin in enumerate(sheet["pins"]))
    check(pins == {(p["sheet"],p["index"],xy(p)) for p in state["blueprintPins"]}, "pin identities")
    check(covered <= actual.keys(), "holes behind sheets")
    check(all((p["family"] != "blueprint" or pos in covered) and (p["family"] != "gem" or pos not in covered)
              for pos,p in actual.items()), "tile visibility")
    return dict(level=n, mask=len(active), anchors=len(level["obstacles"]), obstacleCells=len(expected),
                snow=len(state["snowCells"]), figures=len(state["snowmanCells"]),
                sheets=len(level.get("blueprints", [])), pins=len(pins))


if __name__ == "__main__":
    baseline = (HERE / "EarlierLevels.sha256").read_text("utf-8").splitlines()
    if len(baseline) != 800:
        raise ValueError("Expected 400 level files and 400 metadata files")
    for line in baseline:
        digest, relative = line.split("  ", 1)
        if hashlib.sha256((HERE.parents[2] / relative).read_bytes()).hexdigest() != digest:
            raise ValueError(f"Earlier definition changed at {relative}")
    with ZipFile(HERE / "NativeOpeningSnapshots.zip") as archive:
        rows = [audit(n, json.loads(archive.read(f"Level{n}.json"))) for n in range(401,451)]
    totals = {k:sum(row[k] for row in rows) for k in rows[0] if k != "level"}
    print(totals)
    (HERE / "OpeningAudit.json").write_text(json.dumps(dict(earlierFilesChecked=len(baseline),
        totals=totals, levels=rows), indent=2) + "\n")
