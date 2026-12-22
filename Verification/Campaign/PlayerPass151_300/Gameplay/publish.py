"""Publish the three real Game View frames and gesture receipt for each completed attempt."""
import argparse
import hashlib
import html
import json
import re
import zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
DEFINITIONS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
FRAMES = ("Opening", "Terminal", "Result")


def digest(path):
    with path.open("rb") as source:
        return hashlib.file_digest(source, "sha256").hexdigest()


def frame_receipt(raw, frame):
    native_sha=digest(raw)
    cache=raw.parent/"WebpReceipts"/(frame.stem+".json")
    if cache.exists() and frame.exists():
        old=json.loads(cache.read_bytes())
        if old.get("nativePngSHA256")==native_sha and not old.get("missingMaterialPatch",True) and old.get("webpSHA256")==digest(frame):
            return old
    with Image.open(raw) as image:
        assert image.size == (720,1600), raw
        rgb = image.convert("RGB")
        pixels = np.asarray(rgb)
        magenta = (pixels[:,:,0] > 245) & (pixels[:,:,1] < 12) & (pixels[:,:,2] > 245)
        has_patch = any(np.all(magenta[y:y+5,x:x+5]) for y,x in zip(*magenta.nonzero()) if y+5<=1600 and x+5<=720)
        assert not has_patch, f"{raw} contains a solid 5 by 5 missing-material-colored patch"
        rgb.save(frame,"WEBP",quality=81,method=4)
    receipt={"path":frame.relative_to(HERE).as_posix(),"nativePngSHA256":native_sha,
        "webpSHA256":digest(frame),"missingMaterialPatch":bool(has_patch)}
    cache.parent.mkdir(exist_ok=True)
    cache.write_text(json.dumps(receipt),encoding="utf-8")
    return receipt


def build_level_frames(run,number,normal):
    states=FRAMES + (("Motion",) if normal else ())
    return {state:frame_receipt(run/f"{state}{number}.png",HERE/f"Screens/Level{number}-{state}.webp") for state in states}


def validate(row):
    number = row["level"]
    assert not row["error"] and not row["errors"], (number, row["error"], row["errors"])
    assert row["terminalCallbacks"] == 1 and row["minimumSprites"] > 0, number
    inputs = row["inputs"]
    assert len(inputs) == row["accepted"] == row["settled"] == row["budget"] - row["movesLeft"], number
    assert row["hudChecks"] == len(inputs) + 1 and row["rendererChecks"] > len(inputs), number
    assert row["artworkChecks"] == row["goalLabelChecks"] == row["hudChecks"] * len(row["remaining"]), number
    assert row["definitionSHA256"] == digest(next(DEFINITIONS.glob(f"C*_L{number}.json"))), number
    assert [turn["movesLeft"] for turn in inputs] == list(range(row["budget"]-1,row["movesLeft"]-1,-1)), number
    assert inputs and inputs[-1]["remaining"] == row["remaining"], number
    for action in inputs:
        distance = abs(action["ax"]-action["bx"]) + abs(action["ay"]-action["by"])
        assert (action["kind"], distance) in (("tap", 0), ("swap", 1)), (number, action)
    remaining = sum(g["count"] for g in row["remaining"])
    assert row["status"] in ("Won", "Out of moves", "No legal moves"), number
    assert (row["status"] == "Won") == (remaining == 0 and not row.get("pendingPetalSource", False)), number
    if row["status"] == "Out of moves":
        assert row["movesLeft"] == 0, number


def gallery(rows,witnesses):
    affected = sum(r["status"] == "No legal moves" for r in rows)
    won = sum(r["status"] == "Won" for r in rows)
    sections = []
    for chapter in (4,5,6):
        body = []
        for r in rows[(chapter-4)*50:(chapter-3)*50]:
            n = r["level"]
            photos = "".join(f'<a href="{r["frames"][state]["path"]}"><img width="180" height="400" loading="lazy" src="{r["frames"][state]["path"]}" alt="Level {n} {state.lower()}"><span>{state}</span></a>' for state in FRAMES)
            unfinished = [f'{html.escape(g["family"])} {g["count"]}' for g in r["remaining"] if g["count"]]
            if r.get("pendingPetalSource"): unfinished.append("Unreleased Blossom Reel")
            goals = ", ".join(unfinished) or "All objectives complete"
            motion=(f'<a href="{r["frames"]["Motion"]["path"]}">First turn at normal speed</a>' if "Motion" in r["frames"] else "")
            body.append(f'<article id="l{n}"><h3>Level {n}</h3><div class="photos">{photos}</div><b>{r["status"]}</b> · {r["accepted"]}/{r["budget"]} moves used<p>{goals}</p>{motion}</article>')
        sections.append(f'<section id="c{chapter}"><h2>Chapter {chapter}</h2><div class="cards">{"".join(body)}</div></section>')
    witness_cards=[]
    for r in witnesses:
        links=" · ".join(f'<a href="{v["path"]}">{html.escape(k)}</a>' for k,v in r["frames"].items())
        witness_cards.append(f'<p>Level {r["level"]} · {r["status"]} in {r["accepted"]} gestures · {links}</p>')
    return f'''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Live campaign play · Levels 151–300</title><style>
*{{box-sizing:border-box}}body{{margin:0 auto;padding:24px;max-width:1800px;background:#172329;color:#f5f2e7;font:16px/1.45 system-ui,sans-serif}}a{{color:#a7e4dc}}h1,h2,h3,p{{margin:.45em 0}}.cards{{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,385px),1fr));gap:16px}}article{{background:#26363b;border-radius:10px;padding:12px}}.photos{{display:flex;gap:4px;margin:.4em 0}}.photos a{{width:33.33%;text-align:center}}img{{display:block;width:100%;height:auto;border-radius:3px}}nav a{{margin-right:1em}}</style>
<h1>Live campaign play · Levels 151–300</h1><p>One forward-only attempt per level in the Unity GameplayScreen. {won} wins, {len(rows)-won-affected} out of moves and {affected} ended with no legal moves. Images open at 720 × 1600.</p>
<nav><a href="#c4">151–200</a><a href="#c5">201–250</a><a href="#c6">251–300</a><a href="Results.json">Results</a><a href="Attempts.zip">Gesture receipts</a></nav><h2>Reported player attempts replayed in the Game View</h2>{"".join(witness_cards)}{"".join(sections)}</html>'''


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("runs", type=Path, nargs="*")
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--prepare",action="store_true",help="Convert completed native attempts while the other levels are still running")
    args = parser.parse_args()
    report_file = HERE / "Results.json"
    archive = HERE / "Attempts.zip"
    if args.prepare:
        (HERE/"Screens").mkdir(exist_ok=True)
        tasks={}
        for run in args.runs:
            for path in run.glob("Level*.json"):
                r=json.loads(path.read_bytes())
                if r["error"] or r["errors"]:continue
                validate(r)
                tasks[r["level"]]=(run,r["level"],bool(r.get("normalSpeedPhase")))
        with ThreadPoolExecutor(4) as executor:
            list(executor.map(lambda arguments:build_level_frames(*arguments),tasks.values()))
        print(f"Prepared frames for {len(tasks)} completed attempts.")
        return
    if args.check:
        report = json.loads(report_file.read_text())
        assert digest(archive) == report["attemptArchiveSHA256"]
        rows = report["levels"]
        assert [r["level"] for r in rows] == list(range(151,301))
        with zipfile.ZipFile(archive) as gestures:
            for row in rows:
                complete = json.loads(gestures.read(f'Level{row["level"]}.json'))
                validate(complete)
                assert all(complete[k] == v for k,v in row.items() if k not in ("run","frames","inputs")), row["level"]
                for frame in row["frames"].values():
                    assert not frame["missingMaterialPatch"] and digest(HERE / frame["path"]) == frame["webpSHA256"], frame
        witnesses=report["additionalWitnesses"]
        assert [r["level"] for r in witnesses]==[269,282]
        for r in witnesses:
            assert r["accepted"]==r["settled"] and r["terminalFingerprint"]=={269:"30c32fc7b32d4523",282:"e2b61846a6895ea6"}[r["level"]]
            assert all(not f["missingMaterialPatch"] and digest(HERE/f["path"])==f["webpSHA256"] for f in r["frames"].values())
        assert report["finalModelParity"]["terminalFingerprints"]==[r["terminalFingerprint"] for r in rows]
        assert report["finalModelParity"]["actions"]==sum(r["accepted"] for r in rows)
        assert (HERE / "Gallery.html").read_bytes() == gallery(rows,witnesses).encode("utf-8")
        print(f"Verified {len(rows)} attempts, {len(witnesses)} additional witnesses, {sum(len(r['frames']) for r in rows+witnesses)} frames.")
        return
    selected, provenance, sourced_witnesses = {}, {}, {}
    for run in args.runs:
        log = (run / "Unity.log").read_text(encoding="utf-8", errors="replace")
        assert "LIVE_PLAYER_COMPLETE" in log or "Live player pass found" in log, run
        observed = {int(n) for n in re.findall(r"^LIVE_PLAYER_LEVEL (\d+) .* errors=0\s*$",log,re.M)}
        run_rows = sorted(run.glob("Level*.json"))
        provenance[run.name] = {"unityLogSHA256":digest(run / "Unity.log"),
            "sourceInputs":json.loads((run / "SourceInputs.json").read_text(encoding="utf-8-sig")),"supersededErrors":[]}
        for n in (269,282):
            if (run/f"Witness{n}.json").exists():
                assert f"LIVE_PLAYER_WITNESS{n}_OK" in log
                sourced_witnesses[n]=(run,json.loads((run/f"Witness{n}.json").read_bytes()))
        for path in run_rows:
            row = json.loads(path.read_text(encoding="utf-8-sig"))
            if row["level"] not in observed or row["error"] or row["errors"]:
                provenance[run.name]["supersededErrors"].append({"level":row["level"],"error":row["error"],"engineErrors":row["errors"]})
                continue
            validate(row)
            selected[row["level"]] = run,path,row
    assert sorted(selected) == list(range(151,301)), "Provide successful native sessions covering all 150 levels"
    (HERE / "Screens").mkdir(exist_ok=True)
    assert sorted(sourced_witnesses)==[269,282],"Provide both graphics regression witnesses"
    witnesses=[]
    for number,(run,row) in sorted(sourced_witnesses.items()):
        row["level"]=number;row["run"]=run.name;row["frames"]={}
        for state in (("Opening","Terminal","Result") if number==269 else ("Before","Merge","After","Result")):
            raw=run/f"Witness{number}-{state}.png"
            row["frames"][state]=frame_receipt(raw,HERE/f"Screens/Witness{number}-{state}.webp")
        witnesses.append(row)
    rows = []
    with zipfile.ZipFile(archive,"w",compression=zipfile.ZIP_DEFLATED) as gestures:
        for number, (run, path, row) in sorted(selected.items()):
            gestures.write(path,path.name)
            row.pop("inputs")
            row["run"], row["frames"] = run.name, build_level_frames(run,number,bool(row.get("normalSpeedPhase")))
            rows.append(row)
    report={"engine":"Unity 2022.3.62f3","policy":"Forward-only visible moves with deterministic tie breaks and first-visit gesture guides",
        "runs":provenance,"attemptArchiveSHA256":digest(archive),"additionalWitnesses":witnesses,"levels":rows}
    parity=args.runs[0].parent/"ModelParity"
    proof=json.loads((parity/"ModelParity.json").read_bytes())
    assert proof["terminalFingerprints"]==[r["terminalFingerprint"] for r in rows]
    assert proof["levels"]==len(rows) and proof["actions"]==sum(r["accepted"] for r in rows)
    assert f'LIVE_PLAYER_MODEL_PARITY_OK {proof["levels"]} boards {proof["actions"]} moves' in (parity/"Unity.log").read_text(encoding="utf-8",errors="replace")
    report["finalModelParity"]={**proof,"unityLogSHA256":digest(parity/"Unity.log"),"sourceInputs":json.loads((parity/"SourceInputs.json").read_bytes())}
    report_file.write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
    (HERE / "Gallery.html").write_bytes(gallery(rows,witnesses).encode("utf-8"))


if __name__ == "__main__":
    main()
