"""Freeze the Sanctuary Steps Android QA evidence after the run completes."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level067DeviceReview"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def turtle_events(rows):
    counts = Counter()
    for row in rows:
        raw = REVIEW / "Native/RawTurns" / f"Natural_{row['seed']}_A{row['actionIndex']}.json"
        assert sha(raw) == row["rawSHA256"], raw
        for step in read(raw)["steps"]:
            roll = step.get("turtleRoll") or {}
            if roll.get("actorId"):
                for hit in step["damage"]:
                    if hit["family"] == "crate":
                        counts["shellCrateStops" if hit["afterHP"] else "shellCrateClears"] += 1
                counts["shellPowerContacts"] += len(step["turtlePowerContacts"])
            ids = {p["id"] for p in step["before"]["pieces"] if p["family"] == "millcart"}
            for leg in step["motion"]:
                if leg["spawned"] or leg["id"] not in ids:
                    continue
                if step["kind"] == "cartTravel" and leg["fromX"] != leg["toX"]:
                    counts["turtleRolls"] += 1
                    counts["lowerRowRolls"] += leg["fromY"] < 10
                elif step["kind"] != "cartTravel" and leg["toY"] < leg["fromY"]:
                    counts["turtleFalls"] += 1
    return counts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", choices=("Build067B",), default="Build067B")
    args = parser.parse_args()
    build = REVIEW / "Android" / args.build
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    assert assessment["status"] == "PASS_LEVEL67_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 37 and identity["signatureV2"]
    assert identity["scriptingBackend"] == "Mono" and identity["architecture"] == "armeabi-v7a"
    assert identity["versionName"] == "0.9.181-level67b-mono-qa"
    installed = read(device / "InstalledApkIdentity.json")
    assert installed["installedSHA256"] == identity["sha256"] == sha(Path(identity["apk"]))
    assert assessment["installed"] == installed
    assert assessment["openingGraphicsLogcatSHA256"] == sha(device / "OpeningGraphicsLogcat.txt")
    assert installed["graphicsLaunchOverride"] is None and "(has extras)" not in installed["adbLaunch"]
    native = read(build / "FrozenNativeInputs/Verification.json")
    assert assessment["nativeReportSHA256"] == sha(build / "FrozenNativeInputs/Verification.json")
    assert len(native["actions"]) == assessment["actualNativeFullCheckpointComparisons"] == assessment["actions"]
    goals = assessment["openingGoals"]
    for clear in assessment["clears"]:
        seed = clear["seed"]
        expected = [row for row in native["actions"] if row["seed"] == seed]
        actual = read(device / f"ClearReport_{seed}.json")["actionAudits"]
        gestures = read(device / f"OsActions_{seed}.json")
        assert len(expected) == len(actual) == len(gestures) == clear["actions"]
        for row, action, gesture in zip(expected, actual, gestures):
            assert row["after"] == action["fingerprint"] == gesture["fingerprint"]
            assert row["checkpointSHA256"] == action["checkpointSHA256"] == gesture["checkpointSHA256"]
            assert all(row[key] == action[key] for key in ("turn", "moves", *goals))
        assert clear["clearedCrates"] == goals["crates"] and clear["crateHits"] == 3 * goals["crates"]
        assert clear["clearedSoil"] == goals["soil"] and clear["clearedGrass"] == goals["grass"]
        assert clear["deliveredTurtles"] == goals["turtles"]
        expected_events = turtle_events(expected)
        assert all(clear[key] == expected_events[key] for key in
                   ("turtleRolls", "lowerRowRolls", "turtleFalls", "shellPowerContacts", "shellCrateStops", "shellCrateClears"))
        witnesses = {witness["key"]: witness["texture"] for witness in clear["renderWitnesses"]}
        assert witnesses["damagedCrate"] in ("Crate_HP1", "Crate_HP2")
        assert witnesses["grassRemovalMesh"] and witnesses["soilRemovalMesh"]
        if clear["turtleRolls"]:
            assert witnesses["rollingTurtle"] == "Turtle_Shell"
        if clear["lowerRowRolls"]:
            assert witnesses["rollingTurtleBelowTop"] == "Turtle_Shell"
        if clear["turtleFalls"]:
            assert witnesses["fallingTurtle"] == "Turtle_Idle"
        if clear["shellCrateClears"]:
            contact = clear["terminalCrateContact"]
            assert witnesses["terminalCrateTurtle"] in ("Turtle_Shell", "Turtle_Retracting")
            assert contact["witness"]["png"] == f"TurtleCrateContact_{seed}.png"
            assert contact["sha256"] == sha(device / contact["witness"]["png"])
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == assessment["openingMoves"]
    assert all(final[key] == count for key, count in goals.items())
    assert final["errors"] == final["exceptions"] == final["assertions"] == 0
    captures = [assessment["opening"], *assessment["retryOpenings"], assessment["finalManualOpening"]]
    captures.extend(clear["clearCapture"] for clear in assessment["clears"])
    for capture in captures:
        assert capture["images"].keys() == capture["turtleHudPixels"].keys()
        for filename, digest in capture["images"].items():
            assert sha(device / filename) == digest
            turtle = capture["turtleHudPixels"][filename]
            assert turtle["tealPixels"] >= .04 * turtle["sampledPixels"]
    files = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    result = {"status": "FROZEN_LEVEL67_BUILD_AND_DEVICE_EVIDENCE",
              "scope": "Isolated code 37 Mono/OpenGL ES build, signed install, real touch, exact native checkpoints, approved Turtles, reinforced crates, connected grass and connected soil.",
              "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
