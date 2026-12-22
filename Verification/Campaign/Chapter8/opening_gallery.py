"""Pair each Unity GameplayScreen opening with the frame used to map its board."""
from hashlib import sha256
from html import escape
import json
from pathlib import Path

from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CAPTURE = ROOT / ".verification-cache/Chapter8/Openings"
LEVELS = Path("Unity/Assets/HeartOfTheRain/M47/Data/Levels")
DETAILS = Path("Verification/Evidence/MatchVillains237/Derived/Campaign301_400/OpeningDetails")


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def main():
    log_path = CAPTURE / "Unity.log"
    log = log_path.read_text("utf-8", errors="replace")
    inputs = json.loads((CAPTURE / "LevelInputs.json").read_bytes())
    destination = HERE / "Openings"
    destination.mkdir(exist_ok=True)
    receipts, cards = [], []
    for number in range(351, 401):
        source = LEVELS / f"C08_L{number}.json"
        definition = ROOT / source
        data_hash = digest(definition)
        if inputs.get(source.name) != data_hash or f"CHAPTER8_CAPTURE_OK {number}\n" not in log:
            raise ValueError(f"No matching native capture receipt for level {number}")
        level = json.loads(definition.read_bytes())
        detail = DETAILS / f"Level{number}Cells.json"
        observation = json.loads((ROOT / detail).read_bytes())
        reference = Path(observation["source"]["file"])
        frame_hash = digest(ROOT / reference)
        if observation["level"] != number or observation["source"]["sha256"] != frame_hash:
            raise ValueError(f"Recorded opening or level differs from its cell map for {number}")
        png = CAPTURE / f"Level{number}.png"
        output = destination / f"Level{number}.webp"
        with Image.open(png) as picture:
            if picture.size != (720, 1600):
                raise ValueError(f"Unexpected GameplayScreen dimensions for level {number}")
            picture.convert("RGB").save(output, "WEBP", quality=94, method=5)

        name = escape(level["name"])
        moves = level["movesProposal"]
        cells = len(level["activeCells"])
        opening = output.relative_to(HERE).as_posix()
        cards.append(f'''<article id="level{number}"><h2>{number} · {name}</h2>
<p>{moves} moves · {cells} playable cells · <a href="../../../{source.as_posix()}">Level definition</a> · <a href="../../../{detail.as_posix()}">Reference cell map</a></p>
<div class="boards"><figure><a href="{opening}"><img width="720" height="1600" loading="lazy" src="{opening}" alt="Golden Heart level {number} opening"></a><figcaption>Golden Heart · Unity GameplayScreen</figcaption></figure>
<figure><a href="../../../{reference.as_posix()}"><img loading="lazy" src="../../../{reference.as_posix()}" alt="Match Villains level {number} opening"></a><figcaption>Match Villains · recorded opening</figcaption></figure></div></article>''')
        receipts.append(dict(level=number, moves=moves, cells=cells, seed=level["tileSeed"],
            definition=source.as_posix(), definitionSHA256=data_hash, pngSHA256=digest(png),
            opening=opening, openingSHA256=digest(output), source=reference.as_posix(),
            sourceSHA256=frame_hash, referenceMap=detail.as_posix(), referenceMapSHA256=digest(ROOT / detail)))

    nav = " ".join(f'<a href="#level{n}">{n}</a>' for n in range(351, 401))
    html = '''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Golden Heart · Chapter 8 openings</title>
<style>
body{background:#f8f3e7;color:#332c21;font:16px/1.5 system-ui,sans-serif;max-width:1020px;margin:auto;padding:1rem}
h1,h2{font-family:Georgia,serif}nav{display:flex;flex-wrap:wrap;gap:.45rem 1rem;margin:1.5rem 0}a{color:#236255}
.boards{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:1rem}
article{border-top:1px solid #c8bda8;margin:2.5rem 0}figure{margin:0}figcaption{font-size:.875rem;padding:.4rem 0}
img{width:100%;height:auto;vertical-align:top}</style>
<h1>Chapter 8 · The Bridge of Neighborly Hands</h1>
<p>Each pair shows the unboosted Golden Heart opening and its recorded Match Villains reference.
Where a starter or event power obscured a tile, the Golden Heart board shows its regular opening tile.</p>
<p><a href="BoardGeometry.csv">Board dimensions and playable cells</a> ·
<a href="ObstacleCounts.csv">Obstacle counts</a> · <a href="ObstacleStudy.md">Obstacle behavior and reveals</a> ·
<a href="Motion/Gallery.html">Obstacle destruction and tile generation in motion</a></p><nav aria-label="Levels">''' + nav
    html += "</nav><main>" + "\n".join(cards) + "</main></html>\n"
    (HERE / "Gallery.html").write_text(html, "utf-8")
    (HERE / "CaptureManifest.json").write_text(json.dumps(dict(renderer="Unity 2022.3.62f3 GameplayScreen",
        width=720, height=1600, logSHA256=digest(log_path), levels=receipts), indent=2) + "\n", "utf-8")


if __name__ == "__main__":
    main()
