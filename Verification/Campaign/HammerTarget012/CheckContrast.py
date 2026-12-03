"""Check the signed Android and Unity captures against the authored level 12 mask."""
import json
from pathlib import Path

from PIL import Image, ImageStat


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
LEVEL = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L012.json"


def brightness(image, x, y, radius):
    sample = image.crop((round(x - radius), round(y - radius), round(x + radius), round(y + radius)))
    return ImageStat.Stat(sample).mean[0]


def compare(before_path, after_path, level):
    with Image.open(before_path) as first, Image.open(after_path) as second:
        assert first.size == second.size
        before, after = first.convert("L"), second.convert("L")
    width, height = before.size
    cols, rows = level["columns"], level["rows"]
    scale = width / 720
    pitch = min(676 / 9, (height / scale - 460) / rows) * scale
    active = {(c["x"], c["y"]) for c in level["activeCells"]}
    target = (level["freeOpeningHammerX"], level["freeOpeningHammerY"])
    shaded, gaps = [], []
    for y in range(rows):
        for x in range(cols):
            cx = width / 2 + (x - (cols - 1) / 2) * pitch
            cy = height / 2 + 20 * scale + ((rows - 1) / 2 - y) * pitch
            old = brightness(before, cx, cy, pitch * .22)
            ratio = brightness(after, cx, cy, pitch * .22) / old
            if (x, y) == target:
                assert .95 <= ratio <= 1.05, ("target", x, y, ratio)
                target_ratio = ratio
            elif (x, y) in active:
                assert ratio < .60, ("active tile", x, y, ratio)
                shaded.append(ratio)
            else:
                assert .85 <= ratio <= 1.15, ("background", x, y, ratio)
                gaps.append(ratio)
    assert len(shaded) == len(active) - 1 and len(gaps) == cols * rows - len(active)
    return {
        "resolution": [width, height], "targetXY": list(target),
        "targetBrightnessRatio": round(target_ratio, 4),
        "shadedTiles": len(shaded), "brightestShadedRatio": round(max(shaded), 4),
        "unshadedGaps": len(gaps), "gapBrightnessRange": [round(min(gaps), 4), round(max(gaps), 4)],
    }


if __name__ == "__main__":
    level = json.loads(LEVEL.read_bytes())
    results = {
        "unity": compare(HERE.parent / "PlayerReview001_100/Tutorials/Level012-Aim.webp", HERE / "UnityAim.png", level),
        "android": compare(HERE / "AndroidBefore.webp", HERE / "AndroidAim.webp", level),
    }
    (HERE / "Contrast.json").write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(results, indent=2))
