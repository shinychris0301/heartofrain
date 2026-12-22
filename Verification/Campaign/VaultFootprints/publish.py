"""Publish the measured vault openings captured by the Unity verification entry point."""
import argparse
import hashlib
import io
import json
import math
import re
from pathlib import Path

from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
HINGED_CHANGES = {15, 20, 55}
CHANGED = HINGED_CHANGES | {120, 155, 180, 205, 225, 250, 260, 270, 295}


def digest(data):
    return hashlib.sha256(data).hexdigest()


def encode(im):
    output = io.BytesIO()
    im.convert("RGB").save(output, "WEBP", quality=94, method=5)
    return output.getvalue()


def crop_box(items):
    rects = [b["footprintPixels"] for b in items]
    return (max(0, math.floor(min(r["x"] for r in rects)) - 5),
            max(0, 1600 - math.ceil(max(r["y"] + r["height"] for r in rects)) - 5),
            min(720, math.ceil(max(r["x"] + r["width"] for r in rects)) + 5),
            min(1600, 1600 - math.floor(min(r["y"] for r in rects)) + 5))


def figure(label, image, target):
    return (f'<figure><a href="{target}"><img src="{image}" alt="{label}" loading="lazy"></a>'
            f'<figcaption>{label}</figcaption></figure>')


def dual_vault_evidence(native, openings, outputs, log):
    cards, reports = [], []
    for level in (135, 205, 250, 295):
        prefix = f"Level{level}"
        record = json.loads((native / f"{prefix}-QuotaPlayback.json").read_bytes())
        if (record["settled"][-1]["locks"] or record["contactFrames"] <= 0 or
                not re.search(rf"^VAULT_QUOTA_PLAYBACK_OK {level} frames={record['checkedFrames']} ", log, re.M)):
            raise ValueError(f"Incomplete dual-vault replay on {level}")
        opening = next(r for r in openings if r["level"] == level)
        box = crop_box(opening["bodies"])
        opening_crop = f"Crops/{prefix}-After.webp" if level in CHANGED else f"Crops/{prefix}-QuotaOpening.webp"
        if opening_crop not in outputs:
            with Image.open(native / f"{prefix}.png") as im:
                outputs[opening_crop] = encode(im.crop(box))
        images = [figure("Opening", opening_crop, opening["opening"])]
        record["replaySHA256"] = digest((native / f"Route{level}.json").read_bytes())
        frames = [("QuotaPhase", record["photographedPhaseTurn"], "changed requirements")]
        if record["survivingTurn"]:
            if not record["survivingCheckpointRestored"]:
                raise ValueError(f"Unverified surviving vault checkpoint on {level}")
            frames.append(("SurvivingQuota", record["survivingTurn"], "one vault remains"))
        record["captures"] = []
        for stage, turn, label in frames:
            path = native / f"{prefix}-{stage}.png"
            if turn < 1:
                raise ValueError(f"Missing photographed phase for {level}")
            full = f"Playback/{path.stem}.webp"
            crop = f"Crops/{path.stem}.webp"
            with Image.open(path) as im:
                outputs[full] = encode(im)
                outputs[crop] = encode(im.crop(box))
            images.append(figure(f"Turn {turn} · {label}", crop, full))
            record["captures"].append(dict(turn=turn, file=full, nativePngSHA256=digest(path.read_bytes())))
        cards.append(f'<h3>Level {level}</h3><div class="stages">' + "".join(images) + '</div>')
        reports.append(record)
    if not {250, 295} <= {r["level"] for r in reports if r["survivingCheckpointRestored"]}:
        raise ValueError("Both orders of vault retirement must be checked")
    if not any(r["powerFrames"] > 0 for r in reports):
        raise ValueError("No vault HUD checks during power-up playback")
    return "".join(cards), reports


def publish(native, before, check):
    log_data = (native / "Unity.log").read_bytes()
    log = log_data.decode("utf-8", "replace").replace("\r\n","\n")
    if "VAULT_FOOTPRINT_COMPLETE 19 levels 23 bodies" not in log or "2022.3.62f3" not in log:
        raise ValueError("Missing complete pinned-editor vault capture")
    earlier = {r["level"]: r for r in json.loads((before / "Sources.json").read_bytes())}
    definitions = json.loads((native / "LevelInputs.json").read_bytes())
    cards, controls, receipts = [], [], []
    outputs = {"Before/Sources.json": (before / "Sources.json").read_bytes()}
    rows = sorted(native.glob("Level[0-9][0-9][0-9].json"))
    if len(rows) != 19 or set(earlier) != CHANGED:
        raise ValueError("Unexpected capture inventory")
    for path in rows:
        entry = json.loads(path.read_bytes())
        n = entry["level"]
        level_name = f"Level{n:03}"
        asset = ROOT / "Unity" / entry["definition"]
        if digest(asset.read_bytes()) != definitions[asset.name] or definitions[asset.name] != entry["definitionSha256"]:
            raise ValueError(f"Stale definition {n}")
        if not re.search(rf"^VAULT_FOOTPRINT_OK {n} bodies={len(entry['bodies'])}$", log, re.M):
            raise ValueError(f"Missing native check {n}")
        after = native / (level_name + ".png")
        pic = Image.open(after)
        if pic.size != (720, 1600):
            raise ValueError(f"Unexpected viewport {n}")
        full = f"Openings/{level_name}.webp"
        outputs[full] = encode(pic)
        entry.update(opening=full, nativePngSHA256=digest(after.read_bytes()))
        changed = [b for b in entry["bodies"] if b["rendering"] == "Proportional strips"]
        if bool(changed) != (n in CHANGED - HINGED_CHANGES):
            raise ValueError(f"Unexpected rendering on level {n}")
        for body in entry["bodies"]:
            if (body["protectedArtworkSamples"] != 30 or body["counterStyle"] != "Required tile and remaining quantity" or
                    body["phaseColor"] not in (1, 2, 4, 5, 6)):
                raise ValueError(f"Incomplete hardware checks for {n}")
        sizes = " and ".join(f"{b['columns']}×{b['rows']}" for b in entry["bodies"])
        if n in CHANGED:
            src = before / earlier[n].get("file",level_name + ".webp")
            raw_before = src.read_bytes()
            if digest(raw_before) != earlier[n]["sha256"]:
                raise ValueError(f"Archived before frame differs for {n}")
            before_full = "Before/" + src.name
            outputs[before_full] = raw_before
            box = crop_box(entry["bodies"])
            prior_crop = f"Crops/{level_name}-Before.webp"
            new_crop = f"Crops/{level_name}-After.webp"
            outputs[prior_crop] = encode(Image.open(src).crop(box))
            outputs[new_crop] = encode(pic.crop(box))
            entry.update(priorOpening=before_full, priorSource=earlier[n], cropTopLeftPixels=box)
            cards.append(f'<article id="level{n}"><h2>Level {n} · {sizes}</h2><div class="pair">'
                         + figure("Previous opening", prior_crop, before_full) + figure("Corrected opening", new_crop, full)
                         + '</div></article>')
        else:
            controls.append(f'<li><a href="{full}">Level {n}</a> · {sizes}</li>')
        receipts.append(entry)
    stages = []
    route260 = json.loads((native / "Route260.json").read_bytes())
    if route260["level"] != 260:
        raise ValueError("Incorrect level 260 route")
    board260 = next(r for r in receipts if r["level"] == 260)
    box = crop_box(board260["bodies"])
    details = []
    for stage in ("ChangedQuota", "LastTile", "Reveal"):
        stem = "Level260-" + stage
        path = native / (stem + ".png")
        event = {"stage": stage}
        if stage == "Reveal":
            turn = re.search(r"^VAULT_REVEAL_OK 260 turn=(\d+) oneRemaining=True$", log, re.M)
            if not turn:
                raise ValueError("Missing native vault release")
            label = f"Turn {turn[1]} · revealed board"
        else:
            measured = json.loads((native / (stem + ".json")).read_bytes())["bodies"][0]
            remaining = measured["quota"]
            turn = re.search(rf"^VAULT_QUOTA_OK 260 turn=(\d+) remaining={remaining}$", log, re.M)
            if not turn or stage == "LastTile" and remaining != 1:
                raise ValueError("Missing native quota witness")
            event["body"] = measured
            tiles = {1: "Leaf", 2: "Heart", 4: "Sun", 5: "Water Drop", 6: "Volt"}
            label = f"Turn {turn[1]} · {tiles[measured['phaseColor']]} × {remaining}"
        event.update(turn=int(turn[1]), pngSHA256=digest(path.read_bytes()))
        full = f"Playback/{stem}.webp"
        crop = f"Crops/{stem}.webp"
        with Image.open(path) as im:
            outputs[full] = encode(im)
            outputs[crop] = encode(im.crop(box))
        stages.append(figure(label, crop, full))
        details.append(event)
    header = """<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Golden Heart · Vault proportions</title>
<style>
:root{color-scheme:dark}body{max-width:62rem;background:#18231f;color:#f3ecdf;margin:2rem auto;padding:0 1rem;font:1rem/1.5 system-ui}
h1,h2{font-family:Georgia,serif}h2{font-size:1.35rem}nav{display:flex;gap:.8rem;flex-wrap:wrap}a{color:#e8c781}
article{border-top:1px solid #53675b;padding-top:.4rem;margin-top:1.7rem}figure{margin:0;min-width:0}figure img{display:block;width:100%;height:clamp(11rem,40vw,25rem);object-fit:contain;background:#101816}
figcaption{padding:.35rem 0}.pair,.stages{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:.5rem}.stages{grid-template-columns:repeat(3,minmax(0,1fr))}
ul{columns:2}summary{cursor:pointer}h1{margin-bottom:.2rem}
</style><h1>Vault proportions</h1>
<p>Golden Heart’s Unity GameplayScreen at 720 × 1600. Each pair uses the same crop of the original and corrected opening. Select a crop for the full frame.</p>"""
    dual_cards, dual_reports = dual_vault_evidence(native, receipts, outputs, log)
    page = (header + '<nav aria-label="Vault levels"><a href="#quota">Two-vault requirements</a> ' + ' '.join(f'<a href="#level{n}">{n}</a>' for n in sorted(CHANGED))
            + '</nav><h2>Level 260 during play</h2><div class="stages">' + ''.join(stages) + '</div>'
            + '<section id="quota"><h2>Two-vault requirements</h2><p>Each vault shows its own required tile and remaining quantity. '
            + 'Levels 250 and 295 show the surviving vault after its neighbor opens.</p>' + dual_cards + '</section>'
            + ''.join(cards) + '<details><summary>Seven control levels</summary><ul>' + ''.join(controls)
            + '</ul></details><p><a href="Verification.json">Measured geometry and capture hashes</a></p></html>\n')
    outputs["Gallery.html"] = page.encode()
    report = dict(renderer="Unity 2022.3.62f3 GameplayScreen", width=720, height=1600,
                  pixelOrigin="bottom left except crop boxes, which use top left", logSHA256=digest(log_data),
                  levels=receipts, level260ReplaySHA256=digest((native / "Route260.json").read_bytes()), level260Playback=details,
                  dualVaultPlayback=dual_reports)
    report["artifacts"] = {name: digest(raw) for name, raw in sorted(outputs.items())}
    outputs["Verification.json"] = (json.dumps(report, ensure_ascii=False, indent=2) + "\n").encode()
    outputs["Unity.log"] = log_data
    for name, raw in outputs.items():
        file = HERE / name
        if check:
            if file.read_bytes() != raw:
                raise ValueError(f"Stale vault evidence {name}")
        else:
            file.parent.mkdir(parents=True, exist_ok=True)
            file.write_bytes(raw)
    print(f"Checked {len(rows)} openings, {sum(len(r['bodies']) for r in receipts)} bodies, {len(stages)} playback frames")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("native", type=Path)
    parser.add_argument("before", type=Path)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    publish(args.native, args.before, args.check)
