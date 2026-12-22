"""Publish the 50 Chapter 4 openings from the Unity GameplayScreen capture."""

import argparse
import hashlib
import html
import json
import os
import re
from pathlib import Path

from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
NUMBERS = range(151, 201)
GOALS = {
    "blossomreel": "Blossom Reels", "camera": "Cameras", "coin": "coins", "crate": "crates", "egg": "eggs",
    "emerald": "Emeralds", "floor": "floor tiles", "frosttrellis": "Frost Trellises",
    "ghost": "Spirits", "ironseal": "Knights", "laser": "Guardian Seals", "launcher": "Seed Launchers",
    "lockergem": "locker jewels", "millcart": "Turtles", "rainlight": "Rainlights",
    "petal": "petals", "pumpkin": "pumpkins", "sculpture": "Kingfisher Sculptures",
    "sword": "swords", "syrupbottle": "bottles", "violet": "garden beds", "volt": "Volts",
    "watchlantern": "Watch Lanterns",
}


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def href(path):
    return html.escape(Path(os.path.relpath(path, HERE)).as_posix(), quote=True)


def figure(label, path, number):
    return (f'<figure><a href="{path}"><img loading="lazy" src="{path}" '
            f'alt="{label}, level {number} opening"></a><figcaption>{label}</figcaption></figure>')


def pixel_check(image):
    if image.size != (720, 1600) or not any(high - low > 32 for low, high in image.getextrema()):
        raise ValueError("An opening must be a nonblank 720 × 1600 capture")


def read_session(raw):
    log = raw / "Unity.log"
    log_text = log.read_text(encoding="utf-8", errors="replace")
    witnessed = {int(number) for number in re.findall(r"CHAPTER4_CAPTURE_OK (\d+)", log_text)}
    if not witnessed or not witnessed.issubset(NUMBERS) or "2022.3.62f3" not in log_text:
        raise ValueError("The native Unity log must confirm its Chapter 4 opening captures")
    wins = {int(number): (int(used), int(budget)) for number, used, budget in
            re.findall(r"CHAPTER4_SCREEN_WIN (\d+) (\d+)/(\d+)", log_text)}
    definitions = json.loads((raw / "LevelInputs.json").read_bytes())
    log_hash = sha256(log)
    return {number: (raw, definitions, wins.get(number), log_hash) for number in witnessed}


def publish(raw, replacements, prior_replays=None):
    sessions = read_session(raw)
    for replacement in replacements:
        sessions.update(read_session(replacement))
    missing = sorted(set(NUMBERS) - sessions.keys())
    if missing:
        raise ValueError(f"Missing native opening captures for levels {missing}")
    sources = {row["level"]: row for row in json.loads((HERE / "Sources.json").read_bytes())}
    audits = {row["level"]: row for row in json.loads((HERE / "ReferenceAudit.json").read_bytes())["levels"]}
    prior = {} if prior_replays is None else {row["level"]: row for row in
            json.loads(prior_replays.read_bytes())["levels"]}
    output = HERE / "Openings"
    output.mkdir(exist_ok=True)
    manifest = []
    cards = []
    for number in NUMBERS:
        directory, definitions, win, capture_log = sessions[number]
        definition = LEVELS / f"C04_L{number:03d}.json"
        current_hash = sha256(definition)
        if current_hash != definitions[definition.name]:
            raise ValueError(f"Level {number} changed since capture")
        level = json.loads(definition.read_bytes())
        source = sources[number]
        audit = audits[number]
        native_frame = ROOT / source["reference"]
        native_hash = sha256(native_frame)
        if (level.get("chapterFourReferenceVersion") != 1 or current_hash != audit["definitionSHA256"]
                or native_hash != source["sha256"] or native_hash != audit["openingSHA256"]):
            raise ValueError(f"Level {number} needs a current source and placement audit")
        original = directory / f"Level{number}.png"
        review = output / f"Level{number}.webp"
        with Image.open(original) as image:
            rgb = image.convert("RGB")
            pixel_check(rgb)
            rgb.save(review, quality=90, method=5)
        relative = f"Openings/{review.name}"
        cells = len(level["activeCells"])
        moves = level["movesProposal"]
        name = html.escape(level["name"])
        targets = ", ".join("petals (0 at opening)" if goal == {"family": "petal", "count": 0}
                            else f"{goal['count']} {GOALS[goal['family']]}" for goal in level["goals"])
        used, budget = win or (None, moves)
        replay_log = capture_log if win else None
        older_replay = False
        if win is None and (earlier := prior.get(number)) and earlier.get("replayedClearMoves") is not None:
            if earlier["definitionSHA256"] != current_hash or earlier["seed"] != level["tileSeed"]:
                raise ValueError(f"Earlier replay for level {number} uses a different opening")
            used, budget = earlier["replayedClearMoves"], earlier["moves"]
            replay_log = earlier.get("replayLogSHA256") or earlier["captureLogSHA256"]
            older_replay = replay_log != capture_log
        if budget != moves or used is not None and not 0 < used <= moves:
            raise ValueError(f"Level {number} clear record does not fit the authored move budget")
        label = "Earlier GameplayScreen replay" if older_replay else "GameplayScreen replay"
        cleared = f"<p>{label} clear in {used} moves</p>" if used is not None else ""
        ledger = href(ROOT / audit["ledger"])
        notes = html.escape(source.get("notes", ""))
        detail = f"<p>{notes}</p>" if notes else ""
        witnesses = []
        for index, path in enumerate(audit["supportingSources"], 1):
            url = href(ROOT / path)
            label = f"Source {index}"
            if span := audit.get("clipRanges", {}).get(path):
                url += f"#t={span[0]},{span[1]}"
                label = f"Gameplay at {span[0]}–{span[1]} s"
            witnesses.append(f'<a href="{url}">{label}</a>')
        links = " · ".join([f'<a href="{ledger}">Opening ledger</a>', *witnesses])
        cards.append(f'<article id="level{number}"><h2>{number}. {name}</h2><p>{cells} cells · {moves} moves</p>'
                     f'<p>{targets}</p><div class="pair">{figure("Golden Heart", relative, number)}'
                     f'{figure("Match Villains", href(native_frame), number)}</div>{cleared}'
                     f'<details><summary>Reference notes</summary>{detail}<p>{links}</p></details></article>')
        manifest.append({"level": number, "name": level["name"], "seed": level["tileSeed"],
                         "cells": cells, "moves": moves, "replayedClearMoves": used, "definitionSHA256": current_hash,
                         "captureSHA256": sha256(original), "captureLogSHA256": capture_log, "replayLogSHA256": replay_log,
                         "reference": source["reference"], "referenceSHA256": native_hash,
                         "opening": relative, "webpSHA256": sha256(review)})
    navigation = " ".join(f'<a href="#level{number}">{number}</a>' for number in NUMBERS)
    document = '''<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Golden Heart · Chapter 4 openings</title>
<style>
:root{color-scheme:dark}body{max-width:84rem;margin:2rem auto;padding:0 1rem;background:#142522;color:#f4eee2;font:1rem/1.5 system-ui}
h1,h2{font-family:Georgia,serif}h2{font-size:1.2rem;margin:.75rem 0 .3rem}a{color:#e8cb92}a:focus-visible{outline:2px solid #ffc96a}
nav{display:flex;gap:.45rem;flex-wrap:wrap;max-width:50rem;margin:0 0 2rem}nav a{padding:.2rem .3rem}
main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,29rem),1fr));gap:1.75rem 1rem}
article{border-top:1px solid #65736a}article p{margin:0 0 .55rem;color:#d2dad0}
.pair{display:grid;grid-template-columns:1fr 1fr;gap:.5rem}figure{margin:0}
img{display:block;width:100%;height:clamp(12rem,40vw,28rem);object-fit:contain;background:#101b19}
figcaption{font-size:.875rem;padding:.3rem 0}details{margin:.5rem 0}summary{cursor:pointer}
</style>
<h1>Chapter 4 · The First Clear Flow</h1>
<p>Each pair shows the Unity GameplayScreen beside the recorded Match Villains opening. Open either image for the full frame.</p>
<p><a href="PaintedObstacles.md">New obstacle artwork and in-game motion</a></p>
<p><a href="FrostTrellis/README.md">Frost Trellis</a> · <a href="BlossomReel/README.md">Blossom Reel</a> · <a href="WatchLantern/README.md">Watch Lantern</a> · <a href="PlayerReview/Difficulty.md">Difficulty by level</a></p>
'''
    (HERE / "Gallery.html").write_text(document + f'<nav aria-label="Levels">{navigation}</nav><main>'
                                           + "\n".join(cards) + "</main></html>\n", encoding="utf-8")
    receipt = {"renderer": "Unity 2022.3.62f3 GameplayScreen", "width": 720, "height": 1600, "levels": manifest}
    (HERE / "CaptureManifest.json").write_text(json.dumps(receipt, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("native_capture", type=Path)
    parser.add_argument("--replacement", type=Path, action="append", default=[])
    parser.add_argument("--prior-replays", type=Path, help="Carry verified replay results from an earlier capture manifest")
    args = parser.parse_args()
    publish(args.native_capture, args.replacement, args.prior_replays)
