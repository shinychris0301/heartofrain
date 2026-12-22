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
DEV = PROJECT / ".verification-cache/PlayerReview401_450/Device"
DATA = PROJECT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
LEVELS = range(401, 451)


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
    src = read(DATA / f"C09_L{n}.json")
    actions = route["actions"]
    turns = record["inputs"]
    require(record["level"] == n == route["level"] and record["routeSHA256"] == digest(route_blob)
            and record["apkSHA256"] == build and record["seed"] == route["seed"] == src["tileSeed"], n)
    budget = record["budget"]
    require(budget == src["movesProposal"] == route["budget"] == int(stats["moves"])
            and len(actions) == len(turns) == int(stats["primaryWinMoves"]), n)
    goals = lambda rows: {g["family"]: g["count"] for g in rows}
    require(goals(src["goals"]) == goals(record["openingGoals"]), f"Goals {n}")
    layers = dict(cells=len(src["activeCells"]), snow=len(src.get("snowCells") or []),
                  figures=len(src.get("snowmanCells") or []),
                  pins=sum(len(sh["pins"]) for sh in src.get("blueprints") or []))
    require(record["openingLayers"] == layers, f"Opening layers {n}")
    tutorial = {401: "snow", 405: "blueprint"}.get(n)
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
    require(goals(turns[-1]["witness"]["goals"]) == dict.fromkeys(goals(record["openingGoals"]), 0),
            f"Outstanding objective {n}")
    require(len(powers) == int(stats["primaryPairs"]) > 0, f"Power use {n}")
    before, after = record["before"], record["settlement"]
    require(before["completed"] == n-1 and after["completed"] == n and after["stars"] == n
            and before["coins"]+50 == after["coins"] and before["stars"]+1 == after["stars"]
            and all(before[k] == after[k] == previous[k] for k in ("starting","tools","lives"))
            and all(previous[k] == before[k] for k in ("coins","stars","completed")), f"Progress {n}")
    require(effects["snow"] == layers["snow"] and effects["pin"] == layers["pins"]
            and effects["unroll"] == len(src.get("blueprints") or []), f"Layer completion {n}")
    return dict(level=n, rating=stats["rating"], moves=len(turns), limit=budget, pairs=len(powers),
                speed=record["playback"], lesson=tutorial, events=dict(effects), coins=after["coins"],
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
            if n in (401,405):
                names.append("Introduction")
            if n == 450:
                names.extend(["ChapterOpening","ChapterChest"])
            for name in names:
                path = folder / (name+".webp")
                with Image.open(BytesIO(path.read_bytes())) as image:
                    require(image.size == (900,1600), path)
                    image.load()
                out.write(path, f"L{n}/{path.name}")
            record.pop("attempt", None)
            out.writestr(f"L{n}/Turns.json", json.dumps(record, separators=(",",":")))
        for name in ("Frontier.webp", "Restart.webp"):
            out.write(DEV / name, name)
        tools = read(DEV / "Tools430/Result.json")
        require(tools["sha256"] == build and len(tools["granted"]) == 4 and len(tools["interruptions"]) == 3,
                "Missing starter or interrupted tool checks")
        require([entry["pins"] for entry in tools["spends"]] == [10,9,7,5] and
                all(entry["moves"]==25 for entry in tools["spends"]) and tools["after"]["tools"] == [1]*4,
                "Unexpected tool charges or strikes")
        for path in sorted((DEV / "Tools430").glob("*.webp")):
            if "Diagnostic" not in path.name:
                out.write(path, "Tools430/"+path.name)
        out.write(DEV / "Tools430/Result.json", "Tools430/Result.json")
    require(record["chapterWallet"] == done["wallet"] == checks["afterRestart"], "Chapter award changed")
    for k in ("tools","starting"):
        require(done["wallet"][k] == [3]*4, "Chapter items")
    require(done["wallet"]["coins"] == 6000 and done["wallet"]["stars"] == 450, "Chapter wallet")
    with ZipFile(archive) as verify:
        require(verify.testzip() is None, "Damaged evidence archive")
    total = sum(row["moves"] for row in results)
    combined = sum(row["pairs"] for row in results)
    require(total == 663 and combined == 169, "Campaign totals")
    report = dict(guest=meta["guest"], android=checks["android"], apkSHA256=build, package=meta["package"],
                  routeSource="Chapter9/WinningReplays.zip", moves=total, powerPairs=combined,
                  saveFiles={k:v["count"] for k,v in done["profilesAfter"].items()},
                  chapterWallet=done["wallet"], archiveSHA256=digest(archive.read_bytes()),
                  normalSpeed=[r["level"] for r in results if r["speed"]==1], stages=results)
    (HERE/"AndroidResults.json").write_text(json.dumps(report,indent=2)+"\n", encoding="utf-8")
    (HERE/"DeviceChecks.json").write_text(json.dumps(checks,indent=2)+"\n", encoding="utf-8")
    print("Android",len(results),"levels",total,"moves",combined,"power-up pairs")


if __name__ == "__main__":
    publish()
