"""Check captured terminal boards against the corresponding forward-play attempt records."""
import argparse
import hashlib
import io
import json
import re
import zipfile
from pathlib import Path

from PIL import Image, ImageStat

HERE = Path(__file__).resolve().parent
WORK = Path("F:/HOTR_BuildTemp/Chapter6PlayerReview")
LEVELS = (258, 264, 276, 291, 300)
LOSSES = {264, 291}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_bytes())


def goals(row):
    return {g["family"]: g["count"] for g in row["remaining"]}


def publish(args):
    output = {}
    shots = {}
    traces = []
    for session in args.session:
        log = session / "Unity.log"
        text = log.read_text(encoding="utf-8-sig", errors="replace")
        assert "2022.3.62f3" in text
        rows = re.findall(r"^CHAPTER6_SCREEN_TERMINAL (\d+) (Won|Out of moves) (\d+)/(\d+) ([\da-f]+)$", text, re.M)
        assert rows and len({r[0] for r in rows}) == len(rows)
        model = read(session / "ModelInputs.json")
        traces.append({"log": log.as_posix(), "sha256": sha(log), "modelSourcesSHA256":model,
                       "levels": [int(r[0]) for r in rows]})
        for n, status, turns, budget, fingerprint in rows:
            shots[int(n)] = (session, status, int(turns), int(budget), fingerprint)
    assert set(shots) == set(LEVELS)
    loss_log = args.inputs.parent / "FirstFreshLosses/Unity.log"
    loss_text = loss_log.read_text(encoding="utf-8-sig", errors="replace")
    archive = io.BytesIO()
    receipts, table = [], []
    with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED) as z:
        for n in LEVELS:
            session, status, turns, budget, fingerprint = shots[n]
            replay_path = args.inputs / f"Level{n}.json"
            id_path = args.inputs / f"Level{n}-attempt.txt"
            replay = read(replay_path)
            attempt_id = id_path.read_text(encoding="utf-8-sig").strip()
            cohort = args.followup if n in (258, 276) else args.fresh
            source = cohort / f"Level{n}.json"
            data = read(source)
            source_trial = next(a for a in data["attempts"] if a["attemptId"] == attempt_id)
            if n in LOSSES:
                assert source_trial == next(a for a in data["attempts"] if a["status"] == "Out of moves")
                marker = f"VISIBLE_LOSS_REPRODUCED {n} {attempt_id} {turns}/{budget} {fingerprint}"
                assert marker in loss_text.splitlines()
            terminal = read(session / f"Terminal{n}.json")
            assert n == terminal["level"] == replay["level"] == data["level"]
            assert status == terminal["status"] == replay["expectedStatus"] == source_trial["status"]
            assert (status == "Out of moves") == (n in LOSSES)
            assert source_trial["refillSeed"] == terminal["seed"] == (replay["seed"] & 0xFFFFFFFF)
            assert budget == data["budget"] == terminal["budget"] == replay["budget"]
            assert turns == len(replay["actions"]) == terminal["turns"] == source_trial["turns"]
            assert budget-turns == terminal["movesLeft"] == source_trial["movesLeft"]
            assert goals(terminal) == goals(source_trial)
            assert fingerprint == terminal["terminalFingerprint"] == source_trial["terminalFingerprint"] == replay["actions"][-1]["after"]
            assert all(a["after"] == b["before"] for a, b in zip(replay["actions"], replay["actions"][1:]))
            for path in (replay_path, id_path):
                entry = zipfile.ZipInfo(path.name, (2026, 12, 6, 0, 0, 0))
                entry.compress_type = zipfile.ZIP_DEFLATED
                z.writestr(entry, path.read_bytes())
            png = session / f"Terminal{n}.png"
            frame = Image.open(png).convert("RGB")
            assert frame.size == (720, 1600) and max(ImageStat.Stat(frame).stddev) > 15
            webp = f"Level{n}-{('Win' if status == 'Won' else 'Loss')}.webp"
            compressed = io.BytesIO()
            frame.save(compressed, "WEBP", quality=94, method=5)
            output[webp] = compressed.getvalue()
            remaining = {k: v for k, v in goals(terminal).items() if v}
            receipt = dict(terminal, attemptId=attempt_id, sample=source_trial["sample"], decisionSeed=source_trial["decisionSeed"],
                           style=source_trial["style"], originalTrialFile=source.as_posix(), originalTrialSHA256=sha(source),
                           sourceReplaySHA256=sha(replay_path), capture=png.as_posix(), captureSHA256=sha(png),
                           image=webp, imageSHA256=hashlib.sha256(output[webp]).hexdigest())
            receipts.append(receipt)
            open_goals = ", ".join(f"{key} {value}" for key, value in remaining.items()) or "All complete"
            table.append(f"| [{n}]({webp}) | {status} | {turns}/{budget} | {budget-turns} | {open_goals} |")
    output["WitnessInputs.zip"] = archive.getvalue()
    report = dict(unity="2022.3.62f3", renderer="GameplayScreen", width=720, height=1600, traces=traces,
                  inputDirectory=args.inputs.as_posix(), freshDirectory=args.fresh.as_posix(), followupDirectory=args.followup.as_posix(),
                  reproducedLossTrace={"log":loss_log.as_posix(),"sha256":sha(loss_log)},
                  inputArchiveSHA256=hashlib.sha256(archive.getvalue()).hexdigest(), levels=receipts)
    output["Verification.json"] = (json.dumps(report, indent=2)+"\n").encode()
    doc = [
        "# Recorded player wins and move-limit losses",
        "Unity 2022.3.62f3 played five recorded unboosted attempts through the live GameplayScreen. Levels 258 and 276 "
        "use winning attempts from the follow-up sample. Level 300 uses a win from the fresh goal-aware sample. "
        "Levels 264 and 291 use the first loss recorded for each board in that same fresh sample. Each screenshot shows "
        "the settled board with its final move counter and goals visible. The capture pauses the result overlay. "
        "[Attempt IDs, seeds, fingerprints and Unity trace hashes](Verification.json) · [Input replays](WitnessInputs.zip)",
        "| Terminal board | Result | Moves used / budget | Moves left | Outstanding goals |\n"
        "| ---: | --- | ---: | ---: | --- |\n"+"\n".join(table),
        "For the two losses, the frozen strategy regenerated the gestures from the recorded attempt ID, scoring style "
        "and independent decision seed. The seed generated by the live profile service, the original move allowance, "
        "the remaining goal counts and the terminal board fingerprint all matched the original sample. The rendered "
        "runs checked every input fingerprint and repeated these comparisons after the last move. [Forward scoring]"
        "(../VisibleGoalStrategy.cs) · [Full study](../README.md)",
        "To replay, extract `WitnessInputs.zip` to an F: folder and run `../play_witnesses.ps1 -ReplayDirectory <folder> "
        "-Levels 258,264,276,291,300 -RunName TerminalReview -TerminalCapture`. To verify the retained artifacts, run "
        "`publish.py --check` with the project Python environment. [Screen runner](../play_witnesses.ps1)",
    ]
    output["README.md"] = ("\n\n".join(doc)+"\n").encode()
    for name, blob in output.items():
        target = HERE / name
        if args.check:
            assert target.read_bytes() == blob, name
        else:
            target.write_bytes(blob)
    print("Validated three rendered wins and two rendered move-limit losses.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--session", type=Path, action="append")
    parser.add_argument("--inputs", type=Path)
    parser.add_argument("--fresh", type=Path)
    parser.add_argument("--followup", type=Path)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    retained = read(HERE / "Verification.json") if args.check else {}
    args.session = args.session or [Path(t["log"]).parent for t in retained.get("traces", [])] or [WORK / "TerminalCases"]
    args.inputs = args.inputs or Path(retained.get("inputDirectory", WORK / "ScreenInputs"))
    args.fresh = args.fresh or Path(retained.get("freshDirectory", WORK / "GoalAwareFresh"))
    args.followup = args.followup or Path(retained.get("followupDirectory", WORK / "HardBoards"))
    publish(args)
