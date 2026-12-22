"""Verify and publish the owned-item Unity and single-guest Android receipts."""
import hashlib
import json
import shutil
from pathlib import Path

from PIL import Image

output = Path(__file__).resolve().parents[1]
work = output.parents[2] / ".verification-cache/ComboReview301_400"
native = work / "OwnedStartingItems"
device = work / "Device/StarterPair"
archive = output / "OwnedStartingItems"


def read(path):
    return json.loads(path.read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def require(condition, message):
    if not condition:
        raise ValueError(message)


def publish():
    cases = read(output / "OwnedStartingItems.json")
    require(len(cases["cases"]) == 12 and cases["startingStockBefore"] == [2]*4, "Missing native receipts")
    require(cases["nativeMarker"] in (native / "Unity.log").read_text(encoding="utf-8"), "Missing Unity run")
    kinds = [4,21,7,16]
    for level in (301,351):
        for mask in (1,2,4,8,3,15):
            route = read(native / f"Owned-{level}-{mask}.json")
            chosen = [(mask >> i) & 1 for i in range(4)]
            require(route in cases["cases"] and route["level"] == level and route["selected"] == chosen, "Native selection differs")
            require(route["remainingStock"] == [2-i for i in chosen], "Incorrect native debit")
            require(route["grantedKinds"] == [k for k,i in zip(kinds,chosen) if i], "Wrong granted powers")
            if mask == 3:
                require(route["status"] == "Won" and len(route["actions"]) == (25 if level == 301 else 9), "Missing paid native win")

    route_path = native / "Owned-351-3.json"
    route = read(route_path)
    result = read(device / "Result.json")
    seed = int(hashlib.sha256(("hotr-attempt-seed-v1|" + result["attempt"]).encode()).hexdigest()[:8],16) or 1
    require(result["level"] == 351 and result["attempt"] == route["attemptId"] and result["seed"] == seed == route["seed"], "Seed mismatch")
    require(result["routeSHA256"] == digest(route_path) and result["apkSHA256"] == read(work / "LoadingFix/Build.json")["sha256"], "Build or route changed")
    require(result["navigation"] == ["prelevel","toggle:0","toggle:1","play"] and result["playback"] == 1, "Selection or speed differs")
    require(result["selected"] == route["selected"] == [1,1,0,0] and len(result["inputs"]) == 9, "Wrong selected items or move count")
    for pos, counts in enumerate(result["togglePixelChanges"]):
        require(counts[pos] > 40 and all(value == 0 for i,value in enumerate(counts) if i != pos), "Unrelated toggle changed")
    require(len(result["togglePixelChanges"]) == 2, "Missing toggle observation")
    for item, actual in zip(route["granted"],result["granted"],strict=True):
        require(all(item[k] == actual[k] for k in ("id","x","y","power")), "Wrong paid piece on device")
    for turn,(reference,input_event) in enumerate(zip(route["actions"],result["inputs"],strict=True),1):
        observed = input_event["witness"]
        require(input_event["before"] == reference["before"] and observed["fingerprint"] == reference["after"], "Changed board fingerprint")
        require(all(reference[k] == input_event["move"][k] for k in ("kind","ax","ay","bx","by")), "Changed touch input")
        require(observed["moves"] == 35-turn and observed["turn"] == turn, "Incorrect move count")
        require(observed["status"] == ("Won" if turn == 9 else "Playing"), "Wrong terminal status")
    plans = [s["plan"] for s in result["inputs"][0]["witness"]["steps"] if s["plan"] >= 0]
    require(plans[0] == 2, "Owned pair failed to activate as Rocket + Bomb")
    before,started,won = [result[k] for k in ("before","started","settlement")]
    require(before["starting"] == [2]*4 and started["starting"] == won["starting"] == [1,1,2,2], "Incorrect durable debit")
    require(started == dict(before,starting=[1,1,2,2]), "Unrelated balance changed at start")
    require(won == dict(started,completed=351,currentLevel=352,coins=before["coins"]+50,stars=before["stars"]+1), "Incorrect settlement")

    images = {"Preview","RocketSelected","PairSelected","Opening","RocketBomb","Result"}
    require(set(result["screensSHA256"]) == {f"{name}.webp" for name in images}, "Incomplete screen set")
    for name,file_hash in result["screensSHA256"].items():
        path = device / name
        require(digest(path) == file_hash, "Screen hash mismatch")
        with Image.open(path) as image:
            require(image.format == "WEBP" and image.size == (900,1600), "Expected full-resolution Android screenshot")
    golden_source = work / "OwnedGolden/OwnedGolden301.json"
    golden = read(golden_source)
    require("OWNED_GOLDEN_301_OK" in (golden_source.parent / "Unity.log").read_text(encoding="utf-8"), "Missing native Golden pair run")
    require(golden["level"] == 301 and golden["startingId"] == 25 and golden["secondId"] == 1 and
            golden["selected"] == [0,0,0,1] and golden["remainingStock"] == [2,2,2,1], "Wrong Golden Seeker selection")
    require(len(golden["actions"]) == 4 and [golden[k] for k in ("createdSeekers","assigned","unassigned")] == [5,5,0], "Missing five targeted seekers")
    require(all(a["after"] == b["before"] for a,b in zip(golden["actions"],golden["actions"][1:])), "Golden route discontinuity")
    archive.mkdir(exist_ok=True)
    for name in sorted(result["screensSHA256"]):
        shutil.copyfile(device / name,archive / name)
    shutil.copyfile(device / "Result.json",archive / "Android351.json")
    shutil.copyfile(golden_source,archive / "UnityGolden301.json")
    print("Verified 12 owned-item fixtures, 48 guided openings, five Golden Seekers, and the nine-move Android win.")


if __name__ == "__main__":
    publish()
