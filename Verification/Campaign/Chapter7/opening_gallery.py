"""Publish the 50 Unity GameplayScreen openings alongside the photographed reference boards."""
from hashlib import sha256
from html import escape
import json
import os
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CAPTURE = ROOT / ".verification-cache/Chapter7/Openings"
REFERENCES = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign301_400"


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def link(path):
    return escape(os.path.relpath(path, HERE).replace(os.sep, "/"), quote=True)


def main():
    log = (CAPTURE / "Unity.log").read_text("utf-8", errors="replace")
    inputs = json.loads((CAPTURE / "LevelInputs.json").read_bytes())
    sources = {row["level"]: row for row in json.loads((HERE / "Sources.json").read_bytes())}
    destination = HERE / "Openings"
    destination.mkdir(exist_ok=True)
    receipts, cards = [], []
    for number in range(301, 351):
        source = ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C07_L{number}.json"
        detail = REFERENCES / f"OpeningDetails/Level{number}Cells.json"
        level = json.loads(source.read_bytes())
        observed = json.loads(detail.read_bytes())
        reference = ROOT / observed["source"]["file"]
        if digest(source) != inputs[source.name] or digest(reference) != observed["source"]["sha256"]:
            raise ValueError(f"Definition or original frame hash changed for level {number}")
        if f"CHAPTER7_CAPTURE_OK {number}\n" not in log:
            raise ValueError(f"No native capture receipt for {number}")
        png = CAPTURE / f"Level{number}.png"
        output = destination / f"Level{number}.webp"
        with Image.open(png) as picture:
            if picture.size != (720, 1600):
                raise ValueError(f"Unexpected GameplayScreen dimensions for {number}")
            picture.convert("RGB").save(output, "WEBP", quality=94, method=5)
        name = escape(level["name"])
        moves = level["movesProposal"]
        cells = len(level["activeCells"])
        notes = escape(sources[number].get("notes", ""))
        detail_note = f"<p>{notes}</p>" if notes else ""
        cards.append(f'''<article id="level{number}"><h2>{number} · {name}</h2><p>{moves} moves · {cells} playable cells</p>
<div><figure><a href="{link(output)}"><img loading="lazy" src="{link(output)}" alt="Golden Heart level {number} opening"></a><figcaption>Golden Heart · Unity GameplayScreen</figcaption></figure>
<figure><a href="{link(reference)}"><img loading="lazy" src="{link(reference)}" alt="Match Villains level {number} opening"></a><figcaption>Match Villains · recorded opening</figcaption></figure></div>
{detail_note}<p><a href="{link(detail)}">Cell placements</a> · <a href="{link(source)}">Level definition</a></p></article>''')
        receipts.append(dict(level=number, moves=moves, cells=cells, seed=level["tileSeed"],
            definitionSHA256=digest(source), source=reference.relative_to(ROOT).as_posix(), sourceSHA256=digest(reference),
            pngSHA256=digest(png), opening=output.relative_to(HERE).as_posix(), openingSHA256=digest(output)))
    nav = " ".join(f'<a href="#level{n}">{n}</a>' for n in range(301, 351))
    html = '''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Golden Heart · Chapter 7 board review</title><style>
body{background:#f8f3e7;color:#332c21;font:16px/1.5 system-ui,sans-serif;max-width:920px;margin:auto;padding:1rem}
h1,h2{font-family:Georgia,serif}nav{display:flex;flex-wrap:wrap;gap:.45rem 1rem}a{color:#236255}
article{border-top:1px solid #c8bda8;margin:2.5rem 0}article div{display:grid;grid-template-columns:1fr 1fr;gap:12px}
figure{margin:0}img{width:100%;height:auto;vertical-align:top}figcaption{font-size:.85rem;padding-top:.4rem}</style>
<h1>Chapter 7 · Yaroslav's Open Courtyard</h1><nav>''' + nav + "</nav>" + "\n".join(cards) + "</html>\n"
    (HERE / "Gallery.html").write_text(html, "utf-8")
    (HERE / "CaptureManifest.json").write_text(json.dumps(dict(renderer="Unity 2022.3.62f3 GameplayScreen",
        width=720,height=1600,logSHA256=digest(CAPTURE / "Unity.log"),levels=receipts),indent=2) + "\n", "utf-8")


if __name__ == "__main__":
    main()
