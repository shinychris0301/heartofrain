"""Retain the previous Level 14 attempt, then activate the verified candidate."""
import hashlib
import json
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "Unity/Assets/HeartOfTheRain"
LEVEL = ASSETS / "M47/Data/Levels/C01_L014.json"
CANDIDATE = ASSETS / "M47/Data/Levels/C01_L014_VioletCandidate_R1.json"
ARCHIVE = ASSETS / "Resources/HOTR_LegacyLevels292"
OLD_HASH = "996f66dffdd62672061474412c929c57d13b3ba18ae116e07653346c148c9d58"
NEW_HASH = "b3b1307577cbdfcf4bf10b350b139edbb7f1eab606454f7742a2416afabb9c3f"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def meta(template, output, guid):
    text = template.read_text(encoding="utf-8")
    assert "guid: " in text
    lines = text.splitlines(keepends=True)
    for i, line in enumerate(lines):
        if line.startswith("guid: "):
            lines[i] = f"guid: {guid}\n"
            break
    output.write_text("".join(lines), encoding="utf-8")


assert digest(LEVEL) == OLD_HASH
assert digest(CANDIDATE) == NEW_HASH
assert not ARCHIVE.exists()
old_art = json.loads((ASSETS / "Resources/HOTR_LegacyLevels117/Graphics.json").read_text(encoding="utf-8"))["entries"][13]
assert old_art["level"] == 14 and (old_art["width"], old_art["height"]) == (606, 734)
for role in ("surface", "mask"):
    art = ASSETS / "M48/Resources" / (old_art[role] + ".png")
    assert digest(art) == old_art[role + "SHA256"]
old_art["config"] = OLD_HASH
ARCHIVE.mkdir()
shutil.copy2(LEVEL, ARCHIVE / LEVEL.name)
(ARCHIVE / "Graphics.json").write_text(json.dumps({"entries": [old_art]}, indent=2) + "\n", encoding="utf-8")
meta(ASSETS / "Resources/HOTR_LegacyLevels283.meta", ARCHIVE.with_suffix(".meta"), "01db48fd6f9c4089bf31634b94803817")
meta(ASSETS / "Resources/HOTR_LegacyLevels283/C01_L013.json.meta", ARCHIVE / "C01_L014.json.meta", "e1de2b97302c436299f78e0bdc22d3cf")
meta(ASSETS / "Resources/HOTR_LegacyLevels283/Graphics.json.meta", ARCHIVE / "Graphics.json.meta", "83d5526eac5b4314a15db6947d2173c5")
shutil.copyfile(CANDIDATE, LEVEL)
assert digest(ARCHIVE / LEVEL.name) == OLD_HASH and digest(LEVEL) == NEW_HASH
print("Integrated Level 14; prior attempt and art retained", OLD_HASH, NEW_HASH)
