"""Archive the exact prior Level 13 definition/art before any active switch."""
import hashlib
import json
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "Unity/Assets/HeartOfTheRain"
OLD = ASSETS / "M47/Data/Levels/C01_L013.json"
ARCHIVE = ASSETS / "Resources/HOTR_LegacyLevels283"
SURFACE = "M48Textures/613f407e264559eda92cf048da797db3"
MASK = "M48Textures/e66b749d8c195d8992471e1bcc4b4ecd"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


assert digest(OLD) == "396a2be885f8e4a810b0e32f168c291d19e3f72132041adec197d1e212e5a09b"
assert digest(ASSETS / f"M48/Resources/{SURFACE}.png") == "6efe2f1113c1522ed2c22e2a3cf99bb10cea4993846307a325b6d70f8bc9629e"
assert digest(ASSETS / f"M48/Resources/{MASK}.png") == "26fdb96b5ca9915860f8b0cb900a8bdc8adbda1998a014e0a6b9bc47daa54071"
ARCHIVE.mkdir(exist_ok=True)
shutil.copy2(OLD, ARCHIVE / OLD.name)
manifest = {"entries": [{
    "level": 13, "config": digest(OLD), "surface": SURFACE, "mask": MASK,
    "width": 606, "height": 734,
    "surfaceSHA256": digest(ASSETS / f"M48/Resources/{SURFACE}.png"),
    "maskSHA256": digest(ASSETS / f"M48/Resources/{MASK}.png"),
}]}
(ARCHIVE / "Graphics.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")


def meta(template, target, guid):
    source = template.read_text(encoding="utf-8")
    lines = source.splitlines(keepends=True)
    replaced = False
    for i, line in enumerate(lines):
        if line.startswith("guid: "):
            lines[i] = f"guid: {guid}\n"
            replaced = True
            break
    assert replaced
    target.write_text("".join(lines), encoding="utf-8")


meta(ASSETS / "Resources/HOTR_LegacyLevels282.meta",
     ASSETS / "Resources/HOTR_LegacyLevels283.meta", "6695a296c9894851b5b075650eceaee1")
meta(ASSETS / "Resources/HOTR_LegacyLevels282/C01_L012.json.meta",
     ARCHIVE / "C01_L013.json.meta", "5de86163de39410b811e8fe469da335a")
meta(ASSETS / "Resources/HOTR_LegacyLevels282/Graphics.json.meta",
     ARCHIVE / "Graphics.json.meta", "ab695f4085ba4c94b050fb0fbf20ae0f")
print("Archived old Level 13", digest(ARCHIVE / OLD.name), "to", ARCHIVE)
