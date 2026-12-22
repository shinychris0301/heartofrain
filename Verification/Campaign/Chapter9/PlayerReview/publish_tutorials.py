"""Validate and preserve the Unity Chapter 9 player tutorial run."""
from hashlib import sha256
import json
from pathlib import Path
import re
import shutil

from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUTPUT = HERE / "Tutorials"
CAPTURE = ROOT / ".verification-cache/Chapter9/Tutorials"
SOURCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign401_500/Tutorials"
LOCALES = ("en", "es", "fr", "de", "ru")
NUMBERS = (401, 405)


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def require(value, message):
    if not value:
        raise ValueError(message)


def count_pixels(image, box, condition):
    x, y, w, h = box
    return sum(condition(*image.getpixel((i, j))[:3]) for i in range(x, x+w) for j in range(y, y+h))


def pins(path):
    # The Russian card is 204 pixels square in this specific 720 × 1600 capture.
    with Image.open(path) as image:
        return [count_pixels(image, (x, y, 32, 32), lambda r, g, b: r > 200 and g < 110 and b < 55)
                for y in (576, 746) for x in (258, 430)]


def main():
    log_path = CAPTURE / "Unity.log"
    log = log_path.read_text(encoding="utf-8", errors="replace")
    require("Initialize engine version: 2022.3.62f3" in log and "CHAPTER9_TUTORIALS_OK" in log,
            "Expected a complete Unity Play Mode tutorial check.")
    require(not re.search(r"(?m)^(?:\S+Exception:|.*error CS\d+:)", log), "Error in the tutorial run")
    checks = re.findall(r"(?m)^CHAPTER9_(?:STARTERS|TUTORIAL_CARD|TOOL_PROMPTS|TOOL|TUTORIALS)_OK .+$", log)
    require(len(checks) == 9, checks)
    require(any("levels=50 grants=2400" in s and "guardedAtlas=48" in s for s in checks), "Incomplete starter coverage")
    for n in NUMBERS:
        require(any(f"CARD_OK {n} locales=5" in s for s in checks), f"Missing level {n} locales")
    for tool in ("Hammer", "Axe", "Ram", "Atlas"):
        require(any(f"tool={tool} " in s and "debit=1" in s for s in checks), f"Missing {tool} debit")

    sources = {}
    for n in NUMBERS:
        data = json.loads((SOURCE / f"Level{n}.json").read_bytes())
        for role in ("tutorial", "opening"):
            require(digest(ROOT / data[role]["file"]) == data[role]["sha256"], f"Changed source {n} {role}")
        sources[n] = data
    baseline = OUTPUT / "Before405.png"
    files = [f"Tutorial{n}-{code}.png" for n in NUMBERS for code in LOCALES]
    files += [f"Level401-{tool}.png" for tool in ("Hammer", "Axe", "Ram")]
    before, after = pins(baseline), pins(CAPTURE / "Tutorial405-ru.png")
    require(max(before) < 10 and min(after) >= 20, f"Blueprint pin visibility {before} → {after}")
    prompt_pixels = {}
    for name in files:
        with Image.open(CAPTURE / name) as image:
            require(image.format == "PNG" and image.size == (720, 1600), name)
            if name.startswith("Level401-"):
                bright = count_pixels(image, (34, 6, 652, 28), lambda r, g, b: min(r, g, b) >= 170)
                require(bright >= 80, f"{name} targeting instruction is obscured")
                prompt_pixels[name] = bright

    for name in files:
        shutil.copyfile(CAPTURE / name, OUTPUT / name)
    receipt = dict(engine="Unity 2022.3.62f3", host="Editor Play Mode", resolution=[720, 1600],
                   logSHA256=digest(log_path), checks=checks, sourceRecords=sources,
                   redPixelsAtFourCorners=dict(before=before, after=after), promptBrightPixels=prompt_pixels,
                   imageSHA256={name: digest(OUTPUT / name) for name in [baseline.name] + files})
    (OUTPUT / "Receipt.json").write_text(json.dumps(receipt, indent=2, ensure_ascii=False)+"\n", encoding="utf-8")
    print(f"Checked {len(files)} captures and {len(checks)} native receipts. Pin pixels {after}. Prompt pixels {prompt_pixels}")


if __name__ == "__main__":
    main()
