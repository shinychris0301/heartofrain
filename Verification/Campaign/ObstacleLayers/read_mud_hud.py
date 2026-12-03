"""Read the visible mud counter from captured 900 x 1600 Android frames."""
import json
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ANDROID = HERE / "Android"
# Horizontal centers measured from the brown mud icon's count in the opening HUD.
CENTERS = {
    33: 515, 34: 569, 39: 569, 40: 569, 47: 448, 60: 422, 63: 448, 67: 385,
    70: 569, 77: 569, 89: 322, 90: 349, 93: 386, 97: 445, 100: 388,
    108: 293, 117: 445, 120: 493, 122: 321, 126: 292, 127: 275,
    130: 389, 135: 569, 143: 322, 148: 389,
}


def glyphs(path, center):
    with Image.open(path) as frame:
        assert frame.size == (900, 1600)
        pixels = np.asarray(frame.convert("RGB").crop((center - 33, 181, center + 34, 231)), dtype=int)
    mask = (pixels.min(axis=2) > 230) & (np.ptp(pixels, axis=2) < 26)
    found = []
    height, width = mask.shape
    for row, col in zip(*mask.nonzero()):
        if not mask[row, col]:
            continue
        todo = deque([(int(row), int(col))])
        mask[row, col] = False
        cells = []
        while todo:
            y, x = todo.pop()
            cells.append((y, x))
            for ny in range(max(0, y-1), min(height, y+2)):
                for nx in range(max(0, x-1), min(width, x+2)):
                    if mask[ny, nx]:
                        mask[ny, nx] = False
                        todo.append((ny, nx))
        ys, xs = zip(*cells)
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
        if not (13 <= y1 - y0 + 1 <= 27 and 3 <= x1 - x0 + 1 <= 25 and 40 <= len(cells)):
            continue
        bit = np.zeros((y1-y0+1, x1-x0+1), dtype=np.uint8)
        bit[np.array(ys)-y0, np.array(xs)-x0] = 255
        scaled = Image.fromarray(bit).resize((24, 32), Image.Resampling.BILINEAR)
        found.append((x0, np.asarray(scaled, dtype=float) / 255))
    return [bit for _, bit in sorted(found, key=lambda pair: pair[0])]


def templates():
    samples = {str(i): [] for i in range(10)}
    # Labels transcribed from independent signed openings. Level 120 contributes
    # its second goal (coins) because those two digits are scarce in mud counts.
    for level, label, center in [
        (33, "45", CENTERS[33]), (34, "24", CENTERS[34]), (39, "50", CENTERS[39]),
        (40, "28", CENTERS[40]), (60, "36", CENTERS[60]), (63, "27", CENTERS[63]),
        (70, "56", CENTERS[70]), (77, "32", CENTERS[77]), (93, "48", CENTERS[93]),
        (100, "16", CENTERS[100]), (120, "19", 347),
    ]:
        path = (HERE.parent / (f"Release372/Images/L{level:03}-Opening.webp" if level < 101 else
                 f"Chapter3/PlayerReview/Android/Images/L{level}-Opening.webp"))
        parts = glyphs(path, center)
        assert len(parts) == len(label), (level, label, len(parts))
        for ch, mask in zip(label, parts):
            samples[ch].append(mask)
    assert all(samples.values())
    return samples


def read(path, center, samples):
    result = []
    for g in glyphs(path, center):
        distance, char = min((float(np.abs(g - candidate).mean()), c)
                             for c, masks in samples.items() for candidate in masks)
        assert distance < .19, (path.name, char, distance)
        result.append(char)
    assert 1 <= len(result) <= 2, (path.name, result)
    return int("".join(result))


def evaluate():
    samples = templates()
    records = []
    for level, center in CENTERS.items():
        path = ANDROID / f"Stages/L{level:03}.json"
        if not path.exists():
            continue
        stage = json.loads(path.read_bytes())
        if not stage.get("complete"):
            continue
        steps = [(0, stage["opening"], stage["openingGoals"])]
        steps.extend((hit["hit"], hit["screen"], hit["goalsAfter"])
                     for hit in stage["hits"] if hit.get("screen"))
        readings = []
        for number, image, goals in steps:
            actual = read(ANDROID / image, center, samples)
            expected = next(g["count"] for g in goals if g["family"] == "floor")
            assert actual == expected, (level, number, actual, expected)
            readings.append(dict(hammersUsed=number, image=image, visibleMud=actual, expectedMud=expected))
        records.append(dict(level=level, readings=readings))
    if len(records) == len(CENTERS):
        report = dict(versionCode=380, levels=len(records), screenshots=sum(len(r["readings"]) for r in records),
                      method="Read the white numerals on the brown mud icon from each real Android screenshot. Digit shapes were transcribed from independent signed openings on builds 372 and 378.", records=records)
        (ANDROID / "MudHUD.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf8")
    return records


if __name__ == "__main__":
    result = evaluate()
    print(len(result), "stages,", sum(len(r["readings"]) for r in result), "visible mud counters")
