"""Pair each Unity GameplayScreen opening with the frame used to map its board."""
from hashlib import sha256
from html import escape
import json
from pathlib import Path

import shutil
import struct


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CAPTURE = ROOT / ".verification-cache/Chapter10/Openings"
LEVELS = Path("Unity/Assets/HeartOfTheRain/M47/Data/Levels")
DETAILS = Path("Verification/Evidence/MatchVillains237/Derived/Campaign401_500/Layouts")


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def main():
    log_path = CAPTURE / "Unity.log"
    log = log_path.read_text("utf-8", errors="replace")
    inputs = json.loads((CAPTURE / "LevelInputs.json").read_bytes())
    destination = HERE / "Openings"
    destination.mkdir(exist_ok=True)
    receipts, cards = [], []
    for number in range(451, 501):
        source = LEVELS / f"C10_L{number}.json"
        definition = ROOT / source
        data_hash = digest(definition)
        if inputs.get(source.name) != data_hash or f"CHAPTER10_CAPTURE_OK {number}\n" not in log:
            raise ValueError(f"No matching native capture receipt for level {number}")
        level = json.loads(definition.read_bytes())
        detail = DETAILS / f"Level{number}.json"
        observation = json.loads((ROOT / detail).read_bytes())
        reference = Path(observation["reviewed_source"]["file"])
        frame_hash = digest(ROOT / reference)
        if observation["level"] != number or observation["reviewed_source"]["sha256"] != frame_hash:
            raise ValueError(f"Recorded opening or level differs from its cell map for {number}")
        # The surveyed frame still has a starter chest over the center of the board.
        # Use the later, unobstructed opening from the same attempt for comparison.
        if number == 490:
            settled, = (r for r in json.loads((HERE / "Reveals.json").read_bytes())
                        if r["level"] == number and r.get("cutouts") == 0)
            reference = Path(settled["path"])
            frame_hash = digest(ROOT / reference)
            if frame_hash != settled["sha256"]:
                raise ValueError("The settled level 490 frame changed")
        png = CAPTURE / f"Level{number}.png"
        output = destination / png.name
        with png.open("rb") as stream:
            header = stream.read(24)
            if header[:4] != b"\x89PNG" or struct.unpack(">II", header[16:]) != (720, 1600):
                raise ValueError(f"Unexpected GameplayScreen dimensions for level {number}")
        shutil.copyfile(png, output)

        name = escape(level["name"])
        moves = level["movesProposal"]
        cells = len(level["activeCells"])
        opening = output.relative_to(HERE).as_posix()
        details = [f'{level["columns"]} × {level["rows"]}', f'{cells} playable cells', f'{moves} moves']
        coops = [p for p in level["obstacles"] if p["family"] == "coop"]
        if coops:
            hens = sum(p["color"] == 0 for p in coops)
            details += [f'{len(coops)} coops', f'{hens} {"hen" if hens == 1 else "hens"} at the start']
        if number == 460:
            details.append('6 coops inside the vault')
        if number == 490:
            details.append('Two permanent gaps verified after the sheets open')
        if number == 500:
            details.append('Reward round · 34 starting powers')
        if level.get("snowCells"):
            details.extend([f'{len(level["snowCells"])} snow cells', f'{len(level["snowmanCells"])} snowmen'])
        if level.get("blueprints"):
            count = len(level["blueprints"])
            details.extend([str(count) + (" sheet" if count == 1 else " sheets"),
                            f'{sum(len(sheet["pins"]) for sheet in level["blueprints"])} pins'])
        summary = " · ".join(details)
        cards.append(f'''<article id="level{number}"><h2>{number} · {name}</h2>
<p>{summary} · <a href="../../../{source.as_posix()}">Level definition</a> · <a href="../../../{detail.as_posix()}">Recorded layout</a></p>
<div class="boards"><figure><a href="{opening}"><img width="720" height="1600" loading="lazy" src="{opening}" alt="Golden Heart level {number} opening"></a><figcaption>Golden Heart · Unity GameplayScreen</figcaption></figure>
<figure><a href="../../../{reference.as_posix()}"><img width="900" height="1600" loading="lazy" src="../../../{reference.as_posix()}" alt="Match Villains level {number} opening"></a><figcaption>Match Villains · recorded opening</figcaption></figure></div></article>''')
        receipts.append(dict(level=number, moves=moves, cells=cells, seed=level["tileSeed"],
            definition=source.as_posix(), definitionSHA256=data_hash, pngSHA256=digest(png),
            opening=opening, openingSHA256=digest(output), source=reference.as_posix(),
            sourceSHA256=frame_hash, referenceMap=detail.as_posix(), referenceMapSHA256=digest(ROOT / detail)))

    nav = " ".join(f'<a href="#level{n}">{n}</a>' for n in range(451, 501))
    html = '''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Golden Heart · Chapter 10 openings</title>
<style>
body{background:#f8f3e7;color:#332c21;font:16px/1.5 system-ui,sans-serif;max-width:960px;margin:auto;padding:1rem}
h1,h2{font-family:Georgia,serif}nav{display:flex;flex-wrap:wrap;gap:.45rem 1rem;margin:1.5rem 0}a{color:#236255}
.boards{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:1rem}
article{border-top:1px solid #c8bda8;margin:2.5rem 0}figure{margin:0}figcaption{font-size:.875rem;padding:.4rem 0}
img{width:100%;height:auto;vertical-align:top}
article{scroll-margin-top:4rem;padding-top:.45rem}
h2{margin-bottom:0}article p{margin-top:.4rem;font-variant-numeric:tabular-nums}
header{background:#153f42;border-bottom:3px solid #d5aa55;color:#fff4d6;position:sticky;top:0;z-index:2;padding:.65rem .8rem;display:flex;justify-content:space-between;align-items:center}
header a{color:inherit}label{cursor:pointer}input{accent-color:#c99541}
figure a{display:block;position:relative;overflow:hidden;background:#e6dbc4}
body:has(#align:checked) figure a{aspect-ratio:4/5}
body:has(#align:checked) figure img{margin-top:-51.4%}
body:has(#align:checked) figure+figure img{margin-top:-31.2%}
@media(max-width:600px){.boards{gap:.4rem}body{padding:.5rem}header,article p,figcaption{font-size:.84rem}}
</style>
<h1 id="index">Chapter 10 · The Well of Our Promise</h1>
<p>Each pair shows the unboosted Golden Heart opening and its recorded Match Villains reference.
Starter powers, event effects and regular tile colors can differ. Select an image to open its full-resolution frame. The chapter notes identify inferred layers.</p>
<p><a href="BoardGeometry.csv">Board dimensions and playable cells</a> ·
<a href="ObstacleCounts.csv">Obstacle counts</a> · <a href="Layouts.md">Reveals and inferred placements</a> ·
<a href="README.md">Obstacle behavior</a> ·
<a href="Motion/Gallery.html">Impacts, releases and coin flights</a> · <a href="RouteResults.csv">Clear results</a> ·
<a href="Tutorial451.png">Hen tutorial</a></p><nav aria-label="Levels">''' + nav
    html += '</nav><header><label><input id="align" type="checkbox" checked> Align boards</label><a href="#index">Level index ↑</a></header><main>'  + "\n".join(cards) + "</main></html>\n"
    (HERE / "Gallery.html").write_text(html, "utf-8")
    (HERE / "CaptureManifest.json").write_text(json.dumps(dict(renderer="Unity 2022.3.62f3 GameplayScreen",
        width=720, height=1600, logSHA256=digest(log_path), levels=receipts), indent=2) + "\n", "utf-8")


if __name__ == "__main__":
    main()
