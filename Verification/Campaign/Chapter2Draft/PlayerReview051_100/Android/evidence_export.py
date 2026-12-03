"""Export settled Android touch sessions from disk. Run with the project's Python environment."""

import argparse
import hashlib
import json
import os
import re
import shutil
from collections import defaultdict
from pathlib import Path

from PIL import Image


HERE = Path(__file__).resolve().parent
STOCK = ("hammer", "axe", "ram", "atlas")
PNG = b"\x89PNG\r\n\x1a\n"
FULL_AFTER_LEVELS = {51, 55, 70, 77, 81, 91, 93, 95, 100}


def read(path):
    return json.loads(path.read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write(path, value):
    tmp = path.with_suffix(path.suffix + ".tmp")
    tmp.write_text(value, encoding="utf-8")
    tmp.replace(path)


def fmt_goals(goals):
    return ", ".join(f"{k} {v}" for k, v in goals.items())


def relative(path, directory):
    return Path(os.path.relpath(path, directory)).as_posix()


def compact(state):
    return {"turn": state["turn"], "moves": state["moves"], "status": state["status"],
            "goals": {g["family"]: g["count"] for g in state["goals"]},
            "stock": {k: state[k] for k in STOCK if k in state}}


def image_info(folder, filename):
    if Path(filename).name != filename or not filename.endswith(".png"):
        raise ValueError(f"Invalid screenshot name {filename!r}")
    p = folder / filename
    with p.open("rb") as f:
        if f.read(8) != PNG:
            raise ValueError(f"{p} is not a PNG")
    return {"file": filename, "sha256": digest(p)}


def archive_image(folder, image, output, stem, full=False):
    original = folder / image["file"]
    extension = ".png" if full else ".jpg"
    destination = output / "TouchImages" / (stem + extension)
    destination.parent.mkdir(parents=True, exist_ok=True)
    if full:
        if not destination.exists() or digest(destination) != image["sha256"]:
            shutil.copyfile(original, destination)
    else:
        with Image.open(original) as frame:
            frame.thumbnail((450, 800), Image.Resampling.LANCZOS)
            frame.convert("RGB").save(destination, quality=82, optimize=True)
    return relative(destination, output)


def extract(folder, session, source, trial_type):
    trace = folder / "trace.jsonl"
    log = [json.loads(line) for line in trace.read_text(encoding="utf-8").splitlines() if line.strip()]
    selection = next((e for e in log if e["kind"] == "select"), None)
    if not selection:
        return None
    serial = selection["serial"]
    opening_file = folder / f"S{serial}_T0.json"
    if not opening_file.exists() or not (folder / "T000-opening.png").exists():
        return None
    opening = read(opening_file)
    if opening["level"] != selection["level"] or opening["serial"] != serial:
        raise ValueError(f"Wrong level or serial in {opening_file}")
    receipts = {e["id"]: e for e in log if e["kind"] == "receipt" and "id" in e}
    commands = []
    for event in log:
        if "before" not in event or event.get("id") not in receipts:
            continue
        receipt = receipts[event["id"]]
        before, after = event["before"], receipt["after"]
        if any((s["serial"], s["level"], s["definitionSHA256"]) != (
                serial, opening["level"], opening["definitionSHA256"]) for s in (before, after)):
            raise ValueError(f"Mixed board in receipt {event['id']}")
        before_image = event["id"] + "-before.png"
        record = {k: v for k, v in event.items() if k not in ("before", "utc_unix_ns")}
        record.update(recordedAtNs=event["utc_unix_ns"], accepted=receipt["accepted"], before=compact(before),
                      after=compact(after), beforeImage=image_info(folder, before_image),
                      afterImage=image_info(folder, receipt["screenshot"]))
        commands.append(record)
    if not commands:
        return None
    cards = []
    for e in log:
        if e["kind"] != "tutorial":
            continue
        name = e["receipt"]
        if not re.fullmatch(r"L\d+_[\w.-]+\.txt", name):
            raise ValueError(f"Invalid tutorial receipt {name}")
        cards.append({"card": (folder / name).read_text(encoding="utf-8-sig").strip(),
                      "image": image_info(folder, Path(name).stem + ".png")})
    return {"trialType": trial_type, "sourceDirectory": source.name, "stageDirectory": folder.name,
            "device": session["device"], "package": session["package"], "run": session["run"],
            "level": opening["level"], "serial": serial, "seed": opening["seed"], "retry": selection["retry"],
            "definitionSHA256": opening["definitionSHA256"], "traceSHA256": digest(trace),
            "opening": compact(opening), "openingImage": image_info(folder, "T000-opening.png"),
            "tutorials": cards, "inputs": commands, "lastSettled": commands[-1]["after"]}


def hammer_evidence(path, output):
    results = []
    for case in read(path)["checks"]:
        n = case["level"]
        before, after = compact(case["before"]), compact(case["after"])
        target_soil = n in (77, 93)
        stock = before["stock"].copy()
        goals = before["goals"].copy()
        if target_soil:
            stock["hammer"] -= 1
            goals["floor"] -= 1
        if (not case["passed"] or (before["turn"], before["moves"], goals, stock) !=
                (after["turn"], after["moves"], after["goals"], after["stock"])):
            raise ValueError(f"L{n}: unexpected Hammer receipt")
        case = {**case, "before": before, "after": after}
        for key in ("selectedScreenshot", "targetScreenshot"):
            source = Path(case[key])
            frame = image_info(source.parent, source.name)
            frame["archived"] = archive_image(source.parent, frame, output, f"L{n:03d}-{source.stem}", True)
            case[key] = frame
        results.append(case)
    if sorted(c["level"] for c in results) != [55, 77, 93, 95]:
        raise ValueError("Incomplete Hammer device coverage")
    write(output/"TouchHammers.json", json.dumps({"sourceSHA256": digest(path), "checks": results}, indent=2)+"\n")
    return results


def export(output, sources, hammer=None):
    output.mkdir(parents=True, exist_ok=True)
    attempts = []
    folders = {}
    for trial_type, source in sources:
        session = read(source / "session.json")
        for trace in sorted(source.glob("*-L*/trace.jsonl")):
            attempt = extract(trace.parent, session, source, trial_type)
            if attempt:
                key = (attempt["run"], attempt["serial"])
                if key in folders:
                    raise ValueError(f"Duplicate attempt {key}")
                folders[key] = trace.parent
                attempts.append(attempt)
    if not attempts:
        raise ValueError("No settled inputs and screenshots in the selected sessions")
    by_level = defaultdict(list)
    for a in attempts:
        by_level[a["level"]].append(a)
    rows = []
    for n, group in sorted(by_level.items()):
        for a in group:
            folder = folders[a["run"], a["serial"]]
            stem = f"L{n:03d}-{a['run'][:8]}-{a['serial']:03d}"
            opening = a["openingImage"]
            opening["archived"] = archive_image(folder, opening, output, stem+"-opening", True)
            for card in a["tutorials"]:
                image = card["image"]
                image["archived"] = archive_image(folder, image, output, stem+"-"+Path(image["file"]).stem, True)
            last = a["inputs"][-1]
            is_terminal = a["lastSettled"]["status"] in ("Won", "Lost", "Out of moves")
            if a["trialType"] == "Guided tutorial":
                for i, command in enumerate(a["inputs"], 1):
                    frame = command["afterImage"]
                    frame["archived"] = archive_image(folder, frame, output, stem+f"-guided-{i}", True)
            else:
                last["afterImage"]["archived"] = archive_image(folder, last["afterImage"], output, stem+"-last",
                                                                full=n in FULL_AFTER_LEVELS or is_terminal)
        # Show each attempt's own state and actions. Independent seeds and retries are separate rows.
        for a in group:
            last = a["lastSettled"]
            commands = a["inputs"]
            links = [f"[Opening]({a['openingImage']['archived']})"]
            links.extend(f"[{card['card']}]({card['image']['archived']})" for card in a["tutorials"])
            label = "Terminal" if last["status"] in ("Won", "Lost", "Out of moves") else "After touch"
            if a["trialType"] == "Guided tutorial":
                links += [f"[Step {i}]({c['afterImage']['archived']})" for i,c in enumerate(commands,1)]
            else:
                links.append(f"[{label}]({commands[-1]['afterImage']['archived']})")
            rows.append(f"| {n} | {a['trialType']} | {sum(c['accepted'] for c in commands)} / {len(commands)} | "
                        f"{a['opening']['moves']} → {last['moves']} | {last['status']} | "
                        f"{fmt_goals(last['goals'])} | {' · '.join(links)} |")
    details = {"coordinateSystem": "One-based columns and rows from the displayed top left.",
               "levelCount": len(by_level), "attemptCount": len(attempts), "attempts": attempts}
    write(output / "TouchSessions.json", json.dumps(details, ensure_ascii=False, indent=2)+"\n")
    num_commands = sum(len(a["inputs"]) for a in attempts)
    labels = {"Player-selected": "Player-selected gestures were chosen from visible boards and sent through Android input.",
              "Guided tutorial": "The separate level 70 tutorial visit followed the three highlighted moves to create a Bomb, expose its Camera cage and release it with a Seeker.",
              "Scripted": "Scripted identifies inputs selected in an automated trial."}
    notes = " ".join(text for key, text in labels.items() if any(a["trialType"] == key for a in attempts))
    desktop = HERE.parents[2]/"PlayerReview001_100" if min(by_level)<51 else HERE.parent
    text = ["# Android board touches", "",
            f"The QA player recorded {num_commands} completed touch inputs across {len(by_level)} levels and "
            f"{len(attempts)} board visits. {notes} Playing means the visit ended on an active board.", "",
            "The journal includes the original opening and before/after PNG hashes, gesture coordinates, stock, goals, moves "
            "and settled status. Linked PNGs are original device captures. Linked JPEGs are reduced copies. "
            "[Touch journal](TouchSessions.json)", "",
            "[Personal Unity playthroughs]("+relative(desktop/"README.md", output)+") · [Difficulty by level]("+
            relative(desktop/"Difficulty.md", output)+")", "",
            "| Level | Input choice | Accepted / sent | Moves | Last state | Remaining goals | Device screenshot |",
            "| ---: | --- | ---: | ---: | --- | --- | --- |", *rows, ""]
    if hammer:
        cases = hammer_evidence(hammer, output)
        text += ["## Paid Hammer checks", "",
                 "Four additional visits selected the Hammer in the footer and tapped the board. All four kept the move "
                 "counter unchanged. [Device results and coordinates](TouchHammers.json)", "",
                 "| Level | Target | Hammers | Objective | Actual device captures |", "| ---: | --- | --- | --- | --- |"]
        for case in cases:
            n = case["level"]
            a, b = case["before"], case["after"]
            change = (f"Soil {a['goals']['floor']} → {b['goals']['floor']}" if n in (77,93)
                      else f"Coins {a['goals']['coin']} → {b['goals']['coin']}")
            text.append(f"| {n} | {'Bare soil' if n in (77,93) else 'Closed Safe'} | "
                        f"{a['stock']['hammer']} → {b['stock']['hammer']} | {change} | "
                        f"[Selected]({case['selectedScreenshot']['archived']}) · [After tap]({case['targetScreenshot']['archived']}) |")
        text.append("")
    write(output / "TouchLevels.md", "\n".join(text))
    return len(attempts), num_commands


def export_confirmation(progress_file, output):
    progress = read(progress_file)
    frames = output/"TouchConfirmationImages"
    frames.mkdir(parents=True, exist_ok=True)
    results, rows = [], []
    for n, summary in sorted(progress["complete"].items(), key=lambda entry:int(entry[0])):
        receipt = progress_file.parent/summary["path"]
        record = read(receipt)
        if record["outcome"] != "matched" or record["terminal"]["status"] == "Playing":
            raise ValueError(f"Unfinished confirmation for L{n}")
        pictures = {}
        for kind in ("Opening", "Terminal"):
            original = receipt.parent/(kind+".png")
            raw_hash = digest(original)
            if raw_hash != record[kind.lower()+"SHA256"]:
                raise ValueError(f"Changed device capture: {original}")
            saved = frames/f"L{int(n):03d}-{kind}.webp"
            with Image.open(original) as source:
                pixels = source.convert("RGBA")
                if not saved.exists():
                    pixels.save(saved, lossless=True, method=3, exact=True)
                with Image.open(saved) as check:
                    if pixels.tobytes() != check.convert("RGBA").tobytes():
                        raise ValueError(f"Archived frame pixels differ: {saved}")
            pictures[kind] = {"path": relative(saved,output), "originalPNGSHA256": raw_hash,
                              "archivedWebPSHA256": digest(saved)}
        terminal = record["terminal"]
        goals = {g["family"]:g["count"] for g in terminal["goals"] if g["count"]}
        if (terminal["status"], terminal["turn"], terminal["moves"], len(record["inputs"])) != (
                summary["status"], summary["turns"], summary["moves"], summary["inputs"]):
            raise ValueError(f"Terminal summary differs at L{n}")
        result = {k:record[k] for k in ("level","seed","serial","run","apkSHA256","playback","journalSHA256",
                                        "boardSHA256","elapsedSeconds","inputs") if k in record}
        result.update(seed=terminal["seed"], definitionSHA256=terminal["definitionSHA256"], receiptSHA256=digest(receipt),
                      opening=compact(record["opening"]), terminal=compact(terminal), captures=pictures)
        results.append(result)
        accepted=sum(bool(entry["accepted"]) for entry in record["inputs"])
        rows.append(f"| {n} | {terminal['status']} | {accepted} / {len(record['inputs'])} | "
                    f"{terminal['moves']} | {fmt_goals(goals) or 'All cleared'} | {record['playback']['rate']}× | "
                    f"[Opening]({pictures['Opening']['path']}) · [Terminal]({pictures['Terminal']['path']}) |")
    if not rows:
        raise ValueError("No completed confirmations to archive")
    num = sum(len(r["inputs"]) for r in results)
    touch_count = 0
    for stage in results:
        for entry in stage["inputs"]:
            gesture = entry["osInput"]
            # A free tool records the separate footer, aim or confirmation taps in sequence.
            touch_count += (1 if gesture[0] in ("tap", "swipe") else len(gesture)) + entry["resends"]
    won = sum(r["terminal"]["status"]=="Won" for r in results)
    journal = {"package":progress["package"], "device":progress["device"], "boardActionCount":num,
               "androidTouchCount":touch_count, "stages":results}
    for item, filename in (("installation","Installation.json"), ("restoration","DeviceRestoration.json")):
        path = progress_file.parent/filename
        if path.exists():
            journal[item] = read(path)
    write(output/"TouchConfirmations.json",json.dumps(journal,ensure_ascii=False,separators=(",",":"))+"\n")
    text=["# Android confirmation of the personal playthroughs","",
          f"The installed QA player reproduced {len(rows)} terminal boards from {num} recorded board actions "
          f"through {touch_count} Android taps and swipes. "
          f"{won} were wins and {len(rows)-won} ended out of moves. Android taps and swipes replayed the reviewer's "
          "choices, including any footer and confirmation taps needed for a free tool. Every terminal matched the "
          "original status, moves and remaining goals. [Complete Android inputs and receipts](TouchConfirmations.json)","",
          "The rate column records the animation speed. Each linked frame is a full-resolution, pixel-identical "
          "WebP copy of the original Android PNG. The journal includes hashes for both files."
          +(" [Independently selected Android inputs and tutorials](TouchLevels.md)" if (output/"TouchLevels.md").is_file() else ""),
          "","| Level | Terminal state | Accepted / sent | Moves left | Remaining goals | Animation | Actual device frames |",
          "| ---: | --- | ---: | ---: | --- | ---: | --- |",*rows,""]
    write(output/"TouchConfirmation.md","\n".join(text))
    return len(rows), num


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--session", type=Path, action="append", default=[], help="Player-selected Android gestures")
    p.add_argument("--automated", type=Path, action="append", default=[], help="Software-selected Android gestures")
    p.add_argument("--guided", type=Path, action="append", default=[], help="Prescribed on-screen tutorial sequence")
    p.add_argument("--hammer", type=Path, help="HammerTouches.json for the four dedicated tool visits")
    p.add_argument("--confirmation", type=Path, help="Progress.json from confirming the personal desktop playthroughs")
    p.add_argument("--output", type=Path, default=HERE)
    args = p.parse_args()
    if args.confirmation:
        levels, inputs = export_confirmation(args.confirmation, args.output)
        print(f"Archived {levels} terminal confirmations and {inputs} board actions.")
        if not args.session and not args.automated and not args.guided:
            return
    if not args.session and not args.automated and not args.guided:
        p.error("Supply a specific --session or --automated directory.")
    attempts, inputs = export(args.output, [("Player-selected", d) for d in args.session]+
                              [("Scripted", d) for d in args.automated]+[("Guided tutorial", d) for d in args.guided], args.hammer)
    print(f"Exported {attempts} settled board visits, {inputs} touch inputs.")


if __name__ == "__main__":
    main()
