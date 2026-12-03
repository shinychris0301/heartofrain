"""Audit the recorded Match Villains openings against the live Level 51–72 assets."""
import argparse
import hashlib
import json
import re
from collections import Counter
from pathlib import Path

from PIL import Image

from convert_layouts import COLORS, DRAFTS, HERE, ROOT, convert
from verify_late_openings import pixel_color


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def checked_source(binding):
    path = ROOT / binding["path"]
    if digest(path) != binding["sha256"].lower():
        raise ValueError(f"Reference evidence has changed: {path}")
    return path


def coordinates(items):
    return sorted((p["x"], p["y"]) for p in items)


def stable_rows(items):
    return sorted(items, key=lambda row: (row["y"], row["x"]))


def geometry(level):
    goals = {goal["family"]: goal["count"] for goal in level["goals"]}
    obstacles = level["obstacles"]
    counts = Counter(o["family"] for o in obstacles)
    floor = "soil" if level.get("soilMode") else "spread" if "floor" in goals else "none"
    return {
        "dimensions": [level["columns"], level["rows"]],
        "activeCells": coordinates(level["activeCells"]),
        "moves": level["movesProposal"],
        "goals": goals,
        "obstacleCounts": dict(sorted(counts.items())),
        "obstacleRoots": stable_rows(obstacles),
        "emeraldCasingLayers": level.get("emeraldSleeveLayers", 0),
        "guardianDirection": level.get("guardianRayDirection452", 0),
        "regularTileCells": coordinates(level["initialTiles"]),
        "startingPowers": stable_rows(level["initialPowerUps"]),
        "floorType": floor,
        "coveredOrAlreadyClearedCells": coordinates(level.get("coveredFloorCells", [])),
        "concealedPumpkins": coordinates(level.get("concealedPumpkinCells", [])),
        "safe": level.get("referenceVault"),
    }


def changes(reference, catalog):
    if isinstance(reference, list) and isinstance(catalog, list):
        return {
            "onlyInReference": [v for v in reference if v not in catalog],
            "onlyInCatalog": [v for v in catalog if v not in reference],
        }
    return {"reference": reference, "catalog": catalog}


def summary(board):
    return {key: len(board[key]) if key in ("activeCells", "regularTileCells",
            "coveredOrAlreadyClearedCells", "concealedPumpkins") else board[key]
            for key in ("dimensions", "activeCells", "moves", "goals", "obstacleCounts",
                        "regularTileCells", "startingPowers", "floorType",
                        "coveredOrAlreadyClearedCells", "concealedPumpkins")}


def sample(photo, center, symbol):
    x, y = map(round, center)
    square = photo.crop((x - 5, y - 5, x + 6, y + 6))
    # The tutorial darkens the board on 51 and 70. Hue remains measurable.
    return sum(pixel_color(h) == symbol for h, s, v in square.get_flattened_data()
               if s > 75 and v > 12)


def photo_cells(ledger, source, grid, known):
    x0, y0 = ledger["geometry"]["firstCellCenter"]
    dx, dy = ledger["geometry"]["pitch"]
    # In the Level 51 tutorial the countdown and the pointing hand cover the centers
    # of these three gems. Each offset is inside the exposed portion of that gem.
    offsets = {(6, 1): (.28, .28), (7, 1): (.28, .18), (7, 2): (-.18, .28)} if ledger["level"] == 51 else {}
    with Image.open(source) as image:
        photo = image.convert("HSV")
    for row, line in enumerate(grid):
        for x, symbol in enumerate(line):
            if symbol not in COLORS:
                continue
            ox, oy = offsets.get((x, row), (0, 0))
            if sample(photo, (x0 + (x + ox)*dx, y0 + (row + oy)*dy), symbol) < 70:
                raise ValueError(f"Level {ledger['level']} photo disagrees at column {x}, row {row}")
            known[x, ledger["rows"] - 1 - row] = COLORS[symbol]


def observed_colors(ledger):
    n = ledger["level"]
    known, supplements = {}, []
    photo_cells(ledger, checked_source(ledger["sources"][0]), ledger["gridTopDown"], known)
    if n in (53, 55, 56):
        filename = "OpeningColorEvidence.json" if n == 55 else "RecoveredOpeningColors.json"
        path = HERE / f"Level{n}Review" / filename
        evidence = json.loads(path.read_bytes())
        for source in evidence["sources"]:
            checked_source(source)
        supplements.append({"path": path.relative_to(ROOT).as_posix(), "sha256": digest(path)})
        for cell in evidence["recoveredCells"]:
            known[cell["x"], cell["y"]] = cell["color"]
    if n == 61:
        binding = {
            "path": "Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261117T235053_046669100_BS_L061_OrbGreenOpening_before.png",
            "sha256": "688982a00cae7573ac928266e81e97dca3efe90ddb910e5933a815a68ecb6f26"
        }
        settled = ["ybg", "bgy", "yby", "brr", "byy", "?g?", "byy", "?bg", "ygg"]
        photo_cells(ledger, checked_source(binding), ["###" + band + "###" for band in settled], known)
        supplements.append(binding)
        frame = {"path": "Verification/Campaign/Chapter2Draft/Review051_072/Level61ReferenceBeforeStarters.png",
                 "sha256": "637b7e777e3400584386d87bb5e34e582ca03301d2b34af6da2dc27bc533238f",
                 "role": "beforeStarterFrame"}
        recording = {"path": "Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Video/MV237_20261117T234828_505498200_0001.mp4",
                     "sha256": "1f7fa4e1a1046f4f147e704f0e00c76b55d443777790a21902511b7c48be9704",
                     "frameTimeSeconds": 86.25}
        checked_source(recording)
        original = ["ybg", "bgy", "yby", "brr", "byy", "ygb", "byy", "bbg", "ygg"]
        photo_cells(ledger, checked_source(frame), ["###" + band + "###" for band in original], known)
        supplements.extend([frame, recording])
    if n in (57, 58, 64, 65, 68, 72):
        recovery = json.loads((DRAFTS / "Review051_072/RecoveredStarterColors.json").read_bytes())
        media = next(row for row in recovery["levels"] if row["level"] == n)
        checked_source(media["recording"])
        symbols = media["previouslyObscuredSymbolsTopDown"]
        assert len(symbols) == sum(line.count("?") for line in ledger["gridTopDown"])
        recovered = iter(symbols)
        grid = ["".join(next(recovered) if symbol == "?" else symbol for symbol in row) for row in ledger["gridTopDown"]]
        photo_cells(ledger, checked_source(media["frame"]), grid, known)
        supplements.extend([media["frame"], media["recording"]])
    return known, supplements


def verify():
    game = ROOT / "Unity/Assets/HeartOfTheRain"
    slots = re.findall(r"^  - \{fileID: 4900000, guid: ([0-9a-f]{32}), type: 3\}$",
                       (game / "M48/M48Chapter01Boards.asset").read_text("utf8"), re.M)
    report = {
        "scope": "Static source and pixel comparison of first openings, using zero-based runtime coordinates from the lower left. Obstacle roots include their durability, direction and shared-footprint settings. Refill randomness and human balance are outside these checks.",
        "levels": []
    }
    for n in range(51, 73):
        ledger_path = HERE / "Layouts" / f"Level{n:03}.json"
        ledger = json.loads(ledger_path.read_bytes())
        draft = DRAFTS / f"C02_L{n:03}.json"
        live = game / "M47/Data/Levels" / draft.name
        actual = json.loads(live.read_bytes())
        guid = re.search(r"^guid: ([0-9a-f]{32})$", Path(str(live) + ".meta").read_text(), re.M).group(1)
        if draft.read_bytes() != live.read_bytes() or slots[n-1] != guid or actual["globalLevel"] != n:
            raise ValueError(f"Level {n} draft, catalog or identity mismatch")
        if actual["activeColors"] != [1, 2, 4, 5] or any(t["color"] not in COLORS.values() for t in actual["initialTiles"]):
            raise ValueError(f"Level {n} contains a retired regular color")
        # The converter checks every source hash before mapping the recorded rows to
        # model coordinates. Compare authored gameplay fields independently of art flags.
        expected = convert(ledger, actual)
        ref, live_board = geometry(expected), geometry(actual)
        checks = {k: ref[k] == live_board[k] for k in ref}
        diffs = {k: changes(ref[k], live_board[k]) for k, passed in checks.items() if not passed}
        known, supplements = observed_colors(ledger)
        tiles = {(t["x"], t["y"]): t["color"] for t in actual["initialTiles"]}
        color_changes = [{"x": x, "y": y, "referenceColor": color, "catalogColor": tiles.get((x, y))}
                         for (x, y), color in sorted(known.items()) if color != tiles.get((x, y))]
        if n == 55:
            path = HERE / "Level55Review/SafeRevealEvidence.json"
            evidence = json.loads(path.read_bytes())
            for source in evidence["sources"]:
                checked_source(source)
            direct_payload = {(p["x"], p["y"], p["family"]) for p in evidence["payload"]}
            actual_payload = {(p["x"], p["y"], p["family"]) for p in actual["referenceVault"]["payload"]}
            checks["directlyObservedSafePayload"] = actual_payload == direct_payload
            if not checks["directlyObservedSafePayload"]:
                diffs["directlyObservedSafePayload"] = changes(sorted(direct_payload), sorted(actual_payload))
            supplements.append({"path": path.relative_to(ROOT).as_posix(), "sha256": digest(path)})
        report["levels"].append({
            "level": n, "name": actual["name"], "definitionSHA256": digest(live), "catalogGuid": guid,
            "referenceLedger": ledger_path.relative_to(ROOT).as_posix(), "ledgerSHA256": digest(ledger_path),
            "referenceSources": ledger["sources"], "supplementalEvidence": supplements,
            "structureMatches": all(checks.values()), "checks": checks, "differences": diffs,
            "reference": summary(ref), "catalog": summary(live_board),
            "sourceOrdinaryCells": len(expected["initialTiles"]), "sourceColorsMeasured": len(known),
            "sourceOrdinaryColorsUnverified": len(expected["initialTiles"]) - len(known),
            "matchedSourceColors": len(known) - len(color_changes), "colorDifferences": color_changes,
        })
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    audit = verify()
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(json.dumps(audit, indent=2, ensure_ascii=False) + "\n", encoding="utf8")
    print("Structural differences:", [row["level"] for row in audit["levels"] if not row["structureMatches"]])
    print("Observed color differences:", [row["level"] for row in audit["levels"] if row["colorDifferences"]])
