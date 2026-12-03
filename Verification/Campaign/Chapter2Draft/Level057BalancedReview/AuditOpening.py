"""Check the revised Level 57 opening against the authored board and Android pixels."""

import argparse
import json
import math
from pathlib import Path
from runpy import run_path

from PIL import Image


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("screenshot", type=Path)
    parser.add_argument("report", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()

    root = Path(__file__).resolve().parents[4]
    classifier_path = root / "Verification/Tools/ChapterTwoAndroid20261124/Level57/Audit-Level57Opening.py"
    classifier = run_path(str(classifier_path))
    sha256 = classifier["sha256"]
    tile_color = classifier["tile_color"]
    definition_path = root / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L057.json"
    definition = json.loads(definition_path.read_text(encoding="utf-8-sig"))
    report = json.loads(args.report.read_text(encoding="utf-8-sig"))
    assert report["level"] == 57 and report["definitionSHA256"] == sha256(definition_path)
    assert report["manualFresh"] and report["turn"] == 0 and report["moves"] == 23
    assert (report["lights"], report["ghosts"], report["eggs"]) == (12, 12, 16)
    assert report["cabinetRoots"] == 3 and report["ghostBoxes"] == 8 and report["powerCount"] == 0
    assert not any(report[key] for key in ("errors", "exceptions", "assertions"))

    image = Image.open(args.screenshot).convert("RGB")
    assert image.size == (report["width"], report["height"])
    centers = {(tile["x"], tile["y"]): tile for tile in report["cells"]}
    mask = {(tile["x"], tile["y"]) for tile in definition["activeCells"]}
    assert len(centers) == len(report["cells"]) == len(mask) == 66
    assert centers.keys() == mask
    expected = {(tile["x"], tile["y"]): "gem" for tile in definition["initialTiles"]}
    for obstacle in definition["obstacles"]:
        offsets = ((0, 0), (0, 1), (1, 0), (1, 1)) if obstacle["family"] == "cabinet" else ((0, 0),)
        for dx, dy in offsets:
            point = (obstacle["x"] + dx, obstacle["y"] + dy)
            assert point not in expected
            expected[point] = obstacle["family"]
    assert {point: tile["family"] for point, tile in centers.items()} == expected
    assert {(7 - x, y) for x, y in mask} == mask
    for family in ("cabinet", "ghostbox", "egg"):
        group = {(x, y) for (x, y), kind in expected.items() if kind == family}
        assert {(7 - x, y) for x, y in group} == group
    cabinet_rows = {y for (x, y), kind in expected.items() if kind == "cabinet"}
    assert cabinet_rows == {0, 1}
    assert all(expected[x, y] == "cabinet" for x, y in mask if y == 0)

    radius = round(math.hypot(report["columnDX"], report["columnDY"]) * 0.28)
    assert radius >= 10
    samples = []
    for tile in definition["initialTiles"]:
        x, y, color = tile["x"], tile["y"], tile["color"]
        measured = centers[x, y]
        assert measured["color"] == color
        px, py = measured["px"], measured["py"]
        assert radius <= px < image.width - radius and radius <= py < image.height - radius
        actual, counts = tile_color(image, px, py, radius)
        samples.append(dict(x=x, y=y, expected=color, observed=actual, pixels=counts,
                            passed=actual == color and counts[actual] > 100))
    assert len(samples) == 30
    mismatches = sum(not sample["passed"] for sample in samples)
    result = dict(status="PASS" if mismatches == 0 else "FAIL", checkedColors=len(samples),
                  checkedCellPlacements=len(expected), mismatches=mismatches, samples=samples,
                  definitionSHA256=sha256(definition_path), screenshotSHA256=sha256(args.screenshot),
                  reportSHA256=sha256(args.report), classifierSHA256=sha256(classifier_path))
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(f"{result['status']}: {len(samples)} opening colors and {len(expected)} cell placements")
    if mismatches:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
