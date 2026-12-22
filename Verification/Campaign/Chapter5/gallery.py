"""Publish the real Unity GameplayScreen openings beside the reviewed source frames."""
import argparse
import hashlib
import html
import json
import os
from pathlib import Path
import re
from urllib.parse import quote

from PIL import Image, ImageStat

from author_levels import HERE, ROOT, author

GOALS = {
    "bloom": "Snap Blooms", "camera": "Cameras", "coin": "coins", "crate": "crates",
    "egg": "eggs", "emerald": "Emeralds", "floor": "floor tiles",
    "frosttrellis": "Frost Trellis panes", "ghost": "Spirits", "ironseal": "Knights",
    "laser": "Guardian Seals", "launcher": "Seed Launchers", "lockergem": "locker jewels",
    "millcart": "Turtles", "petal": "petals", "pumpkin": "Pumpkins", "rainlight": "Rainlights",
    "riverfish": "River Fish", "sculpture": "Kingfisher Sculptures", "spiketrap": "Briar Plates",
    "sword": "swords", "syrupbottle": "bottles", "violet": "garden beds", "volt": "Volts",
    "watchlantern": "Watch Lanterns", "mummy": "Linen Sprouts"
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def href(path, directory):
    return quote(Path(os.path.relpath(path, directory)).as_posix(), safe="/.")


def photographed(label, path, number, directory):
    url = href(path, directory)
    return (f'<figure><a href="{url}"><img loading="lazy" src="{url}" alt="{label}, level {number}"'
            f'></a><figcaption>{label}</figcaption></figure>')


def capture_inputs(raw, chapter, required):
    log = raw / "Unity.log"
    text = log.read_text(encoding="utf-8", errors="replace")
    numbers = [int(n) for n in re.findall(rf"^CHAPTER{chapter}_CAPTURE_OK (\d+)\s*$", text, re.MULTILINE)]
    if not numbers or len(set(numbers)) != len(numbers) or "2022.3.62f3" not in text:
        raise ValueError(f"{log} has no complete set of distinct pinned-editor captures")
    if set(numbers) - required:
        raise ValueError(f"{log} contains levels outside this chapter")
    return numbers, json.loads((raw / "LevelInputs.json").read_bytes()), digest(log)


def publish(raw, check, chapter=5, recaptures=()):
    directory = HERE.parent / f"Chapter{chapter}"
    first = (chapter - 1) * 50 + 1
    numbers = range(first, first + 50)
    title = {5: "Bread for Every Table", 6: "The Garden of Clear Water"}[chapter]
    feature = {5: "chapterFiveVersion", 6: "chapterSixVersion"}[chapter]
    required = set(numbers)
    confirmed, definitions, log_hash = capture_inputs(raw, chapter, required)
    if set(confirmed) != required:
        raise ValueError("The pinned Unity Editor must confirm one completed capture for every level")
    sessions = dict.fromkeys(confirmed, (raw, definitions))
    supplemental = []
    for session in recaptures:
        selected, hashes, log_digest = capture_inputs(session, chapter, required)
        sessions.update(dict.fromkeys(selected, (session, hashes)))
        supplemental.append(dict(levels=selected, log=str((session / "Unity.log").resolve()), sha256=log_digest))
    sources = {s["level"]: s for s in json.loads((directory / "Sources.json").read_bytes())}
    audits = {s["level"]: s for s in json.loads((directory / "ReferenceAudit.json").read_bytes())["levels"]}
    output = directory / "Openings"
    if not check:
        output.mkdir(exist_ok=True)
    cards, records = [], []
    seen = set()
    for number in numbers:
        definition_path = author.LEVELS / f"C{chapter:02d}_L{number}.json"
        definition = json.loads(definition_path.read_bytes())
        definition_hash = digest(definition_path)
        session, definitions = sessions[number]
        source, audit = sources[number], audits[number]
        original = ROOT / source["reference"]
        if (definition_hash != definitions[definition_path.name] or definition_hash != source["definitionSHA256"]
                or definition_hash != audit["definitionSHA256"] or digest(original) != source["sha256"]
                or source["sha256"] != audit["openingSHA256"] or not definition.get(feature)):
            raise ValueError(f"Level {number} needs a new source audit or Unity capture")
        png = session / f"Level{number}.png"
        png_hash = digest(png)
        if png_hash in seen:
            raise ValueError(f"Level {number} duplicates a prior screenshot")
        seen.add(png_hash)
        webp = output / f"Level{number}.webp"
        with Image.open(png) as frame:
            rgb = frame.convert("RGB")
            if rgb.size != (720, 1600) or max(ImageStat.Stat(rgb).stddev) < 12:
                raise ValueError(f"Level {number} is blank or has an unexpected resolution")
            if not check:
                rgb.save(webp, quality=91, method=5)

        level_name = html.escape(definition["name"])
        targets = ", ".join("clear petals released by Blossom Reels (counter starts at 0)"
                            if chapter == 6 and g["family"] == "petal" and g["count"] == 0
                            else f'{g["count"]} {GOALS[g["family"]]}' for g in definition["goals"])
        ledger_link = f'<a href="{href(ROOT / audit["ledger"], directory)}">Opening ledger</a>'
        witness_links = []
        for i, path in enumerate(audit["supportingSources"], 1):
            url = href(ROOT/path, directory)
            intervals = audit.get("clipRanges", {}).get(path)
            if intervals:
                for start, end in (intervals if chapter == 6 else [intervals]):
                    witness_links.append(f'<a href="{url}#t={start},{end}">Footage {start}–{end} s</a>')
            else:
                witness_links.append(f'<a href="{url}">Witness {i}</a>')
        notes = html.escape(source.get("notes", ""))
        detail = f"<p>{notes}</p>" if notes else ""
        if chapter == 6 and audit["obscuredRegularColors"]:
            count = audit["obscuredRegularColors"]
            detail += (f"<p>The opening photograph obscures {count} ordinary tile "
                       f'{"color" if count == 1 else "colors"}. The opening seed supplies those colors.</p>')
        native = photographed("Golden Heart", webp, number, directory)
        reference = photographed("Match Villains", original, number, directory)
        cards.append(f'<article id="level{number}"><h2>{number}. {level_name}</h2>'
                     f'<p>{audit["cells"]} cells · {definition["movesProposal"]} moves</p><p>{targets}</p>'
                     f'<div class="pair">{native}{reference}</div><details><summary>Reference notes</summary>'
                     f'{detail}<p>{" · ".join([ledger_link, *witness_links])}</p></details></article>')
        records.append(dict(level=number, name=definition["name"], moves=definition["movesProposal"],
                            cells=audit["cells"], seed=definition["tileSeed"], definitionSHA256=definition_hash,
                            reference=source["reference"], referenceSHA256=source["sha256"],
                            captureSHA256=png_hash, opening=webp.relative_to(directory).as_posix(), webpSHA256=digest(webp)))
    nav = " ".join(f'<a href="#level{n}">{n}</a>' for n in numbers)
    head = """<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Golden Heart · Chapter CHAPTER_NUMBER openings</title>
<style>
:root{color-scheme:dark}body{max-width:84rem;margin:2rem auto;padding:0 1rem;background:#142522;color:#f4eee2;font:1rem/1.5 system-ui}
h1,h2{font-family:Georgia,serif}h2{font-size:1.2rem;margin:.75rem 0 .3rem}a{color:#e8cb92}a:focus-visible{outline:2px solid #ffc96a}
nav{display:flex;gap:.45rem;flex-wrap:wrap;max-width:50rem;margin:0 0 2rem}nav a{padding:.2rem .3rem}
main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,29rem),1fr));gap:1.75rem 1rem}
article{border-top:1px solid #65736a}article p{margin:0 0 .55rem;color:#d2dad0}
.pair{display:grid;grid-template-columns:1fr 1fr;gap:.5rem}figure{margin:0}img{display:block;width:100%;height:clamp(12rem,40vw,28rem);object-fit:contain;background:#101b19}
figcaption{font-size:.875rem;padding:.3rem 0}details{margin:.5rem 0}summary{cursor:pointer}
</style>
<h1>Chapter CHAPTER_NUMBER · CHAPTER_TITLE</h1>
<p>Golden Heart’s Unity GameplayScreen and the recorded Match Villains opening. Select either image for the full frame.</p>
"""
    head = head.replace("CHAPTER_NUMBER", str(chapter)).replace("CHAPTER_TITLE", title)
    if chapter == 6:
        head += ('<p><a href="PlayerReview/README.md">Difficulty results for all 50 levels</a> · '
                 '<a href="Effects/Parity/README.md">Linen Sprout mechanics</a></p>')
    page = head + f'<nav aria-label="Levels">{nav}</nav><main>' + "\n".join(cards) + "</main></html>\n"
    manifest = dict(renderer="Unity 2022.3.62f3 GameplayScreen", width=720, height=1600,
                    captureLog=str((raw / "Unity.log").resolve()), captureLogSHA256=log_hash, levels=records)
    if supplemental:
        manifest["recaptures"] = supplemental
    files = {"Gallery.html": page, "CaptureManifest.json": json.dumps(manifest, ensure_ascii=False, indent=2) + "\n"}
    for name, contents in files.items():
        path = directory / name
        if check:
            if path.read_bytes() != contents.encode("utf-8"):
                raise ValueError(f"{name} differs from its capture or reference inputs")
        else:
            path.write_bytes(contents.encode("utf-8"))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("session", type=Path)
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--chapter", type=int, choices=(5, 6), default=5)
    parser.add_argument("--recapture", type=Path, action="append", default=[],
                        help="A later native capture session for specific changed levels")
    args = parser.parse_args()
    publish(args.session, args.check, args.chapter, args.recapture)
