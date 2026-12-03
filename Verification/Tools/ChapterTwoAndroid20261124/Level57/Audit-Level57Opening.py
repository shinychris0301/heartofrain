"""Compare ordinary tile colors in a fresh Android GameplayScreen capture."""

import argparse
import colorsys
import hashlib
import json
import math
from pathlib import Path

from PIL import Image


def sha256(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def tile_color(image, x, y, radius):
    counts = dict.fromkeys((1, 2, 4, 5), 0)
    patch = image.crop((x - radius, y - radius, x + radius + 1, y + radius + 1))
    pixels = patch.get_flattened_data() if hasattr(patch, "get_flattened_data") else patch.getdata()
    for pixel in pixels:
        hue, saturation, value = colorsys.rgb_to_hsv(*(channel / 255 for channel in pixel))
        if saturation < 0.45 or value < 0.18:
            continue
        hue *= 360
        if hue < 25 or hue >= 330:
            counts[2] += 1
        elif hue < 70:
            counts[4] += 1
        elif hue < 170:
            counts[1] += 1
        elif hue < 265:
            counts[5] += 1
    return max(counts, key=counts.get), counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("screenshot", type=Path)
    parser.add_argument("report", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()

    root = Path(__file__).resolve().parents[4]
    definition_path = root / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L057.json"
    definition = json.loads(definition_path.read_text(encoding="utf-8-sig"))
    report = json.loads(args.report.read_text(encoding="utf-8-sig"))
    assert report["level"] == 57 and report["revision"] == "level57-original-v1"
    assert report["definitionSHA256"] == sha256(definition_path)
    assert report["manualFresh"] and report["turn"] == 0 and report["moves"] == 28
    assert (report["lights"], report["ghosts"], report["eggs"]) == (8, 9, 13)

    image = Image.open(args.screenshot).convert("RGB")
    assert image.size == (report["width"], report["height"])
    centers = {(tile["x"], tile["y"]): tile for tile in report["cells"]}
    mask = {(tile["x"], tile["y"]) for tile in definition["activeCells"]}
    assert len(centers) == len(report["cells"]) == len(mask) == 66
    assert centers.keys() == mask
    radius = round(math.hypot(report["columnDX"], report["columnDY"]) * 0.28)
    assert radius >= 10
    cells = []
    for tile in definition["initialTiles"]:
        x, y, expected = tile["x"], tile["y"], tile["color"]
        center = centers[x, y]
        assert center["family"] == "gem" and center["color"] == expected
        px, py = center["px"], center["py"]
        assert radius <= px < image.width - radius and radius <= py < image.height - radius
        actual, counts = tile_color(image, px, py, radius)
        cells.append(dict(x=x, y=y, expected=expected, observed=actual, samples=counts,
                          passed=actual == expected and counts[actual] > 100))
    assert len(cells) == 40
    mismatches = sum(not cell["passed"] for cell in cells)
    result = dict(status="PASS" if mismatches == 0 else "FAIL", checked=len(cells),
                  mismatches=mismatches, cells=cells, definitionSHA256=sha256(definition_path),
                  screenshotSHA256=sha256(args.screenshot), reportSHA256=sha256(args.report),
                  scope="Android opening pixels compared with the original authored colors at measured cell centers.")
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(f"{result['status']}: {len(cells)} colors checked, {mismatches} mismatches")
    if mismatches:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
