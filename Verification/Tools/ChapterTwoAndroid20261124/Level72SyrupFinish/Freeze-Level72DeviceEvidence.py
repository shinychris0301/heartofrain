"""Independently verify and freeze the Rain Chain Android review."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level072DeviceReview/ClusteredPlacementReview/SyrupFinishReview"
BOTTLE = "syrupbottle"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def audit_raw(rows, definition):
    expected = Counter()
    mask = {(cell["x"], cell["y"]) for cell in definition["activeCells"]}
    for row in rows:
        path = REVIEW / "Native/RawTurns" / f"Natural_{row['seed']}_A{row['actionIndex']}.json"
        assert sha(path) == row["rawSHA256"], path
        for step in read(path)["steps"]:
            before, after = ({g["family"]: g["count"] for g in step[key]["goals"]} for key in ("before", "after"))
            delta = {family: before[family] - after[family] for family in before}
            removed = [item["piece"] for item in step["removed"]]
            flights = sum(c["amount"] for c in step["collections"] if c["family"] == BOTTLE)
            assert delta["crate"] == sum(p["family"] == "crate" for p in removed)
            assert delta[BOTTLE] == flights == sum(p["family"] == BOTTLE and p["ownerId"] == p["id"] for p in removed)
            assert delta["floor"] == len(step["floorChanges"])
            expected["clearedCrates"] += delta["crate"]
            expected["clearedBottles"] += delta[BOTTLE]
            expected["bottleFlights"] += flights
            expected["coveredFloor"] += delta["floor"]
            actors = {p["id"]: p for p in step["before"]["pieces"]}
            assert not any(actors.get(m["id"], {}).get("family") in ("crate", BOTTLE) for m in step["motion"])
            final_hits = []
            for hit in step["damage"]:
                if hit["family"] not in ("crate", BOTTLE):
                    continue
                assert hit["afterHP"] == hit["beforeHP"] - 1 and hit["activation"]
                if hit["family"] == "crate":
                    expected["crateHits"] += 1
                    continue
                expected["bottleHits"] += 1
                root = actors[hit["id"]]
                assert root["family"] == BOTTLE and root["id"] == root["ownerId"]
                assert (root["x"], root["y"]) == (hit["x"], hit["y"])
                assert sum(d["id"] == hit["id"] and d["activation"] == hit["activation"] for d in step["damage"]) == 1
                if hit["afterHP"] != 0:
                    continue
                final_hits.append(hit)
                axis = [c for c in step["obstacleContacts"] if c["activation"] == f"bottle_axis/{root['id']}"]
                expected_cells = {xy for xy in mask if xy[1] == root["y"]} if root.get("horizontal") else {
                    xy for xy in mask if xy[0] == root["x"]}
                assert len(axis) == len(expected_cells) and {(c["x"], c["y"]) for c in axis} == expected_cells
                assert all(c["time"] >= hit["time"] for c in axis)
                expected["axisDischarges"] += 1
                expected["axisContacts"] += len(axis)
            if not step["before"]["coveredFloorCells"] and step["floorChanges"]:
                assert final_hits and min(c["time"] for c in step["floorChanges"]) >= min(h["time"] for h in final_hits)
    return expected


def check_template(sample, template):
    assert sample["templateSHA256"] == template
    assert sample["sampledPixels"] >= 200 and sample["matchedPixels"] >= .60 * sample["sampledPixels"]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", default="Build072C", choices=("Build072C",))
    args = parser.parse_args()
    build = REVIEW / "Android" / args.build
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    installed = read(device / "InstalledApkIdentity.json")
    identity = read(build / "ApkIdentity.json")
    native = read(build / "FrozenNativeInputs/Verification.json")
    definition = read(build / "FrozenNativeInputs/C02_L072.json")
    production = read(build / "ProductionSourceManifest.json")
    template = sha(build / "FrozenArtwork/SyrupBottle.png")
    approved_art = next(row for row in production["files"] if row["path"].endswith("/HOTR_ChapterTwoObstacles/SyrupBottle.png"))
    assert template == approved_art["sha256"]
    assert assessment["status"] == "PASS_LEVEL72_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    assert installed == assessment["installed"] and installed["graphicsLaunchOverride"] is None
    assert "(has extras)" not in installed["adbLaunch"]
    assert identity["versionCode"] == 51 and identity["signatureV2"] and identity["architecture"] == "armeabi-v7a"
    assert identity["scriptingBackend"] == "Mono" and identity["versionName"] == "0.9.184-level72c-mono-qa"
    assert installed["installedSHA256"] == identity["sha256"] == sha(Path(identity["apk"]))
    if installed["retriedUntouchedNormalLaunch"] and not installed["recoveredBlockingSystemDialog"]:
        archive = build / "DeviceInitialNormalLaunchTimeout"
        prior = read(archive / "InstalledApkIdentity.json")
        waiting = read(archive / "UntouchedStartupTimeoutReport.json")
        recovery = read(archive / "ExistingProcessForegroundRecovery.json")
        assert prior["installedSHA256"] == installed["installedSHA256"] and prior["graphicsLaunchOverride"] is None
        assert waiting["status"] == "FAIL_LEVEL72_ANDROID" and waiting["turn"] == waiting["acceptedActions"] == 0
        assert recovery["previousPid"] == recovery["pid"] and not recovery["forceStop"]
        assert "LaunchState: COLD" in installed["adbLaunch"] and "Status: ok" in installed["adbLaunch"]
    assert assessment["nativeReportSHA256"] == sha(build / "FrozenNativeInputs/Verification.json")
    assert len(native["actions"]) == assessment["actualNativeFullCheckpointComparisons"] == assessment["actions"]
    assert assessment["openingGraphicsLogcatSHA256"] == sha(device / "OpeningGraphicsLogcat.txt")
    assert len(assessment["clears"]) == len(assessment["videos"]) == 3
    opening = read(device / "InitialOpeningReport.json")
    assert not opening["coveredFloorCells"] and opening["floor"] == len(definition["activeCells"])
    assert opening["bottleGoalTexture"] == opening["bottleWorldTexture"] == "SyrupBottle"
    active = {(cell["x"], cell["y"]) for cell in definition["activeCells"]}
    inactive = {(x, y) for x in range(definition["columns"]) for y in range(definition["rows"])} - active
    assert inactive == {tuple(cell) for cell in assessment["rejectedInputs"]["inactiveCellTaps"]}
    for x, y in inactive:
        rejected = read(device / f"AfterCutoutTap_{x}_{y}.json")
        assert rejected["checkpointSHA256"] == opening["checkpointSHA256"] and rejected["turn"] == 0
        assert rejected["moves"] == opening["moves"]

    targets = {g["family"]: g["count"] for g in definition["goals"]}
    goal_fields = ("crates", "bottles", "floor")
    expected_sources = {(root["x"], root["y"]) for root in definition["obstacles"] if root["family"] == BOTTLE}
    visual_keys = set()
    simultaneous_sources = set()
    for clear in assessment["clears"]:
        seed = clear["seed"]
        expected_rows = [row for row in native["actions"] if row["seed"] == seed]
        report = read(device / f"ClearReport_{seed}.json")
        gestures = read(device / f"OsActions_{seed}.json")
        assert len(expected_rows) == len(report["actionAudits"]) == len(gestures) == clear["actions"]
        for expected, actual, gesture in zip(expected_rows, report["actionAudits"], gestures):
            assert expected["after"] == actual["fingerprint"] == gesture["fingerprint"]
            assert expected["checkpointSHA256"] == actual["checkpointSHA256"] == gesture["checkpointSHA256"]
            assert all(expected[key] == actual[key] for key in ("turn", "moves", *goal_fields))
        assert all(report[key] == 0 for key in goal_fields) and report["modelStatus"] == "Won"
        events = audit_raw(expected_rows, definition)
        assert all(clear[key] == count for key, count in events.items())
        assert clear["clearedCrates"] == targets["crate"] and clear["coveredFloor"] == targets["floor"]
        assert clear["clearedBottles"] == clear["bottleFlights"] == clear["axisDischarges"] == targets[BOTTLE]
        assert min(clear["bottlePhaseSamples"], clear["floorFrameSamples"], clear["bottleFlightSamples"]) > 0
        assert min(clear["durabilityPhaseSamples"], clear["shatterPhaseSamples"]) > 0

        flights_before, flights_after, shatter_sources = {}, {}, set()
        for capture in clear["captures"]:
            witness = capture["witness"]
            key = witness["key"]
            visual_keys.add(key)
            assert sha(device / capture["path"]) == capture["sha256"]
            if key.startswith("bottleBeforeArrival_"):
                assert witness["contact"] < witness["age"] < witness["arrival"]
                flights_before[int(witness["x"]), int(witness["y"])] = witness["hudText"]
            elif key.startswith("bottleAfterArrival_"):
                assert witness["age"] >= witness["arrival"]
                flights_after[int(witness["x"]), int(witness["y"])] = witness["hudText"]
            elif key.startswith("bottleStream"):
                assert witness["id"] > 0 and 0 <= witness["age"] - witness["contact"] < .281
            elif key == "bottleUncork":
                assert witness["id"] > 0 and .059 <= witness["age"] - witness["contact"] < .511
            elif key.startswith("bottleDurability"):
                lit = key.removeprefix("bottleDurability")[0]
                assert witness["id"] > 0 and witness["texture"] == f"Syrup Bottle durability {lit}"
            elif key.startswith("bottleShatter_"):
                source = tuple(int(value) for value in key.removeprefix("bottleShatter_").split("_"))
                assert witness["id"] > 0 and .129 <= witness["age"] - witness["contact"] < .281
                shatter_sources.add(source)
            elif key == "bottleSimultaneousShatter":
                assert clear["simultaneousShatterFrames"] > 0
                assert witness["id"] in witness["actorIds"] and len(set(witness["actorIds"])) >= 2
                simultaneous_sources.update(witness["actorIds"])
            if "bottleHudPixels" in capture:
                assert witness["texture"] == "SyrupBottle"
                check_template(capture["bottleHudPixels"], template)
        assert flights_before.keys() == flights_after.keys() == expected_sources
        assert all(flights_before[source] != flights_after[source] for source in expected_sources)
        assert shatter_sources == expected_sources

    orientations = {"bottleStreamHorizontal" if o.get("horizontal") else "bottleStreamVertical"
                    for o in definition["obstacles"] if o["family"] == BOTTLE}
    assert {"bottleHP2", "bottleHP1", "bottleUncork", "floorGrowth"} | orientations <= visual_keys
    durability = {f"bottleDurability{lit}{axis}" for lit in (1, 2, 3) for axis in ("Horizontal", "Vertical")}
    assert durability <= visual_keys and simultaneous_sources == {38, 46}
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == assessment["openingMoves"]
    assert all(final[key] == count for key, count in assessment["openingGoals"].items())
    assert not final["coveredFloorCells"] and final["errors"] == final["assertions"] == final["exceptions"] == 0
    captures = [assessment["opening"], *assessment["retryOpenings"], assessment["finalManualOpening"]]
    if "LaunchState: COLD" not in installed["adbLaunch"]:
        cold = read(device / "ColdRestartAfterReplay.json")
        fresh = read(device / "ColdStartFreshReport.json")
        launch = (device / "ColdStartLaunch.txt").read_text(encoding="utf-8")
        assert cold["status"] == "PASS_LEVEL72_ORDINARY_COLD_RESTART"
        assert cold["apkSHA256"] == identity["sha256"] and cold["previousPid"] != cold["pid"]
        assert cold["previousRunId"] == final["runId"] != cold["runId"] == fresh["runId"]
        assert cold["checkpointSHA256"] == fresh["checkpointSHA256"] == final["checkpointSHA256"]
        assert fresh["manualFresh"] and fresh["turn"] == 0 and fresh["fingerprint"] == final["fingerprint"]
        assert "LaunchState: COLD" in launch and "(has extras)" not in launch and "Status: ok" in launch
        assert sha(device / "ColdStartLaunch.txt") == cold["launchSHA256"]
        assert sha(device / "ColdStartGraphicsLogcat.txt") == cold["graphicsLogcatSHA256"]
        captures.append(cold["capture"])
    captures.extend(clear["clearCapture"] for clear in assessment["clears"])
    for capture in captures:
        assert capture["images"].keys() == capture["bottleHudPixels"].keys()
        for filename, digest in capture["images"].items():
            assert sha(device / filename) == digest
            check_template(capture["bottleHudPixels"][filename], template)
    for video in assessment["videos"]:
        assert sha(device / video["path"]) == video["sha256"] and (device / video["path"]).stat().st_size == video["bytes"]

    files = [{"path": path.relative_to(ROOT).as_posix(), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    receipt = {"status": "FROZEN_LEVEL72_BUILD_AND_DEVICE_EVIDENCE",
               "scope": "Signed Android QA, live touch, checked bottle stages and discharge, and connected Rainwater.",
               "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    with output.open("x", encoding="utf-8") as stream:
        json.dump(receipt, stream, indent=2)
        stream.write("\n")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
