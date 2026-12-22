"""Cross-check the Android gestures against the model and the independent review data."""
import csv
from collections import Counter
import hashlib
from io import BytesIO
import json
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

from PIL import Image

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[3]
DEV = PROJECT / ".verification-cache/PlayerReview451_500/Device"
DATA = PROJECT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
LEVELS = range(451, 501)


def read(path):
    return json.loads(path.read_bytes())


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(blob):
    return hashlib.sha256(blob).hexdigest()


def table(name):
    with (HERE / name).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def check_level(n, route_blob, record, stats, pairs, build, previous):
    route = json.loads(route_blob)
    src = read(DATA / f"C10_L{n}.json")
    actions = route["actions"]
    turns = record["inputs"]
    require(record["level"] == n == route["level"] and record["routeSHA256"] == digest(route_blob)
            and record["apkSHA256"] == build and record["seed"] == route["seed"] == src["tileSeed"], n)
    budget = record["budget"]
    require(budget == src["movesProposal"] == route["budget"] == int(stats["moves"])
            and len(actions) == len(turns) == int(stats["primaryWinMoves"]), n)
    goals = lambda rows: {g["family"]: g["count"] for g in rows}
    require(src["goals"] == record["openingGoals"], f"Goals or order {n}")
    with ZipFile(HERE.parent / "NativeOpeningSnapshots.zip") as snapshots:
        reference = json.loads(snapshots.read(f"Level{n}.json"))
    def layout(pieces):
        return sorted(pieces,key=lambda p:(p["x"],p["y"]))
    require(layout(reference["pieces"]) == layout(record["openingPieces"]), f"Opening pieces {n}")
    eggs = goals(src["goals"]).get("goldenegg", 0)
    previous_count = 0
    layers = dict(cells=len(src["activeCells"]), snow=len(src.get("snowCells") or []),
                  figures=len(src.get("snowmanCells") or []),
                  pins=sum(len(sh["pins"]) for sh in src.get("blueprints") or []))
    require(record["openingLayers"] == layers, f"Opening layers {n}")
    tutorial = {451: "coop"}.get(n)
    require(record.get("lastIntroduction") == tutorial and record.get("cardShown") == tutorial, f"Lesson {n}")
    board = record["opening"]
    powers = []
    effects = Counter()
    for i, (expected, played) in enumerate(zip(actions, turns), 1):
        move, state = played["move"], played["witness"]
        controls = ["kind", "ax", "ay"]
        if move["kind"] == "swap":
            controls += ["bx", "by"]
        require(all(move[k] == expected[k] for k in controls) and not played["guided"], f"Gesture {n}/{i}")
        require(all(0 <= move[k] < size for k, size in (("sx",900),("sy",1600),("ex",900),("ey",1600))),
                f"Offscreen gesture {n}/{i}")
        require(expected["before"] == played["before"] == board and expected["after"] == state["fingerprint"]
                and i == played["turn"] == state["turn"] and state["moves"] == budget - i
                and state["status"] == ("Won" if i == len(turns) else "Playing"), f"Board {n}/{i}")
        board = state["fingerprint"]
        actual = goals(state["goals"])
        require(all(count >= 0 for count in actual.values()), f"Negative settled counter {n}/{i}")
        if n == 500:
            require(actual["rewardcoin"] >= previous_count, f"Reward decreased on {n}/{i}")
            previous_count = actual["rewardcoin"]
        if "goldenegg" in actual:
            require(actual["goldenegg"] <= eggs, f"Golden egg count grew {n}/{i}")
            eggs = actual["goldenegg"]
        effects["henChanges"] += sum(step["kind"]=="coopShift" for step in state["steps"])
        combo = pairs.get((n,i))
        require(bool(combo) == ("pair" in played), f"Pair {n}/{i}")
        winter = Counter(event for step in state["steps"] for event in step.get("winter") or [])
        effects.update(winter)
        if combo:
            require(played["comboKind"] >= 0 and combo["before"] == expected["before"] and combo["after"] == board,
                    f"Power plan {n}/{i}")
            for key,field in (("snowman","snowmenBroken"),("grow","newSnowmen"),("pin","pinHits"),("unroll","sheetsOpened")):
                require(winter[key] == int(combo[field]), f"Event {n}/{i} {field}")
            powers.append(combo["pair"])
    extra = record["extraCoins"]
    if n == 500:
        require(extra > 0 and previous_count == extra and len(turns) == budget == 18, "Reward total")
    else:
        require(extra==0 and goals(turns[-1]["witness"]["goals"]) == dict.fromkeys(goals(record["openingGoals"]), 0),
                f"Outstanding objective {n}")
    require(len(powers) == int(stats["primaryPairs"]) > 0, f"Power use {n}")
    before, after = record["before"], record["settlement"]
    require(before["completed"] == n-1 and after["completed"] == n and after["stars"] == n
            and before["coins"]+50+extra == after["coins"] and before["stars"]+1 == after["stars"]
            and all(before[k] == after[k] == previous[k] for k in ("starting","tools","lives"))
            and all(previous[k] == before[k] for k in ("coins","stars","completed")), f"Progress {n}")
    require(effects["snow"] == layers["snow"] and effects["pin"] == layers["pins"]
            and effects["unroll"] == len(src.get("blueprints") or []), f"Layer completion {n}")
    return dict(level=n, rating=stats["rating"], moves=len(turns), limit=budget, pairs=len(powers),
                extraCoins=extra, speed=record["playback"], lesson=tutorial, events=dict(effects), coins=after["coins"],
                stars=after["stars"], terminal=board, routeSHA256=digest(route_blob))


def publish():
    meta, done = read(DEV / "Device.json"), read(DEV / "Complete.json")
    checks = read(DEV / "Checks.json")
    build = meta["apkSHA256"]
    require(done["profilesAfter"] == meta["profilesBefore"] == checks["profilesAfter"]
            and meta["slot"] == 1 and checks["runningBefore"] == [1] and checks["runningAfter"] == []
            and checks["apkSHA256"] == done["apkSHA256"] == build, "Device or save changed")
    pairs = {(int(row["level"]), int(row["move"])):row for row in table("ComboTurns.csv")}
    trial = {int(row["level"]):row for row in table("Difficulty.csv")}
    results = []
    previous = read(DEV / "Start.json")
    archive = HERE / "AndroidEvidence.zip"
    with ZipFile(HERE.parent / "WinningReplays.zip") as routes, ZipFile(archive, "w", ZIP_DEFLATED) as out:
        for n in LEVELS:
            folder = DEV / f"L{n}"
            record = read(folder / "Result.json")
            results.append(check_level(n, routes.read(f"Level{n}.json"), record, trial[n], pairs, build, previous))
            previous = record["settlement"]
            names = ["Opening", "FirstCombo", "Result"]
            if n == 451:
                names.append("Introduction")
            if n == 500:
                names.extend(["ChapterOpening","ChapterChest"])
            for name in names:
                path = folder / (name+".webp")
                with Image.open(BytesIO(path.read_bytes())) as image:
                    require(image.size == (900,1600), path)
                    image.load()
                out.write(path, f"L{n}/{path.name}")
            record.pop("attempt", None)
            out.writestr(f"L{n}/Turns.json", json.dumps(record, separators=(",",":")))
        trial = read(DEV / "Independent452/Result.json")
        with ZipFile(HERE / "DifficultyTrials.zip") as samples:
            name, = [name for name in samples.namelist() if name.endswith("Level452.json")]
            comparison = json.loads(samples.read(name))["trials"][0]
        require(trial["seed"] == comparison["seed"] and comparison["inputs"] ==
                [m["command"] for m in trial["inputs"]] and len(trial["inputs"]) == 21,
                "Different goal-first trial at level 452")
        last = trial["inputs"][-1]["witness"]
        require(last["fingerprint"] == comparison["terminal"] and last["status"] == "Out of moves"
                and last["moves"]==0 and {g["family"]:g["count"] for g in last["goals"]}==
                {"pumpkin":23,"goldenegg":0}, "Unexpected level 452 loss")
        start, end = trial["before"], trial["after"]
        require(end["lives"] == start["lives"]-1 and end["completed"]==451 and
                all(end[k]==start[k] for k in ("starting","tools","stars","coins","completed")), "452 end attempt")
        for file in ("Opening.webp","Offer.webp","Confirm.webp","Outcome.webp","Result.json"):
            out.write(DEV / "Independent452" / file,"Independent452/"+file)
        for label in ("Before454","Interim454","After454"):
            replay = read(DEV / label / "Turns.json")
            require(replay["seed"]==454173 and len(replay["inputs"])==10 and
                    (replay["apkSHA256"]==build)==(label=="After454"), label)
            with ZipFile(HERE.parent / "WinningReplays.zip") as match:
                actions = json.loads(match.read("Level454-454173.json"))["actions"]
            require(all(step["witness"]["fingerprint"]==actions[i]["after"] for i,step in enumerate(replay["inputs"])), label)
            out.write(DEV / label / "Turns.json",label+"/Turns.json")
            for frame in sorted((DEV/label).glob("*.webp")):
                out.write(frame,label+"/"+frame.name)
        for name in ("Frontier.webp", "Restart.webp"):
            out.write(DEV / name, name)
        tools = read(DEV / "Tools480/Result.json")
        require(tools["sha256"] == build and len(tools["granted"]) == 4 and len(tools["interruptions"]) == 3,
                "Missing starter or interrupted tool checks")
        pins = [entry["pins"] for entry in tools["spends"]]
        require(pins[0]==21 and all(a>b>=0 for a,b in zip(pins,pins[1:])) and
                [entry["tool"] for entry in tools["spends"]]==["Atlas","Hammer","Axe","Ram"] and
                all(entry["moves"]==18 for entry in tools["spends"]) and tools["after"]["tools"] == [1]*4 and
                tools["after"]["starting"] == [1]*4,
                "Unexpected tool charges or strikes")
        for path in sorted((DEV / "Tools480").glob("*.webp")):
            if "Diagnostic" not in path.name:
                out.write(path, "Tools480/"+path.name)
        out.write(DEV / "Tools480/Result.json", "Tools480/Result.json")
    require(record["chapterWallet"] == done["wallet"] == checks["afterRestart"], "Chapter award changed")
    for k in ("tools","starting"):
        require(done["wallet"][k] == [3]*4, "Chapter items")
    require(done["wallet"]["coins"] == 6000+record["extraCoins"] and done["wallet"]["stars"] == 500, "Chapter wallet")
    with ZipFile(archive) as verify:
        require(verify.testzip() is None, "Damaged evidence archive")
    total = sum(row["moves"] for row in results)
    combined = sum(row["pairs"] for row in results)
    require(total == 724 and combined == 175, "Campaign totals")
    report = dict(guest=meta["guest"], android=checks["android"], apkSHA256=build, package=meta["package"],
                  routeSource="Chapter10/WinningReplays.zip", moves=total, powerPairs=combined,
                  saveFiles={k:v["count"] for k,v in done["profilesAfter"].items()},
                  chapterWallet=done["wallet"], archiveSHA256=digest(archive.read_bytes()),
                  normalSpeed=[r["level"] for r in results if r["speed"]==1], stages=results)
    (HERE/"AndroidResults.json").write_text(json.dumps(report,indent=2)+"\n", encoding="utf-8")
    (HERE/"DeviceChecks.json").write_text(json.dumps(checks,indent=2)+"\n", encoding="utf-8")
    print("Android",len(results),"levels",total,"moves",combined,"power-up pairs")


if __name__ == "__main__":
    publish()
