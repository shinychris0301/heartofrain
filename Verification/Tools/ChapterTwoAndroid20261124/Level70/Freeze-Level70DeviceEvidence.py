"""Freeze the Orchard Rafters Android QA evidence after the run completes."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level070DeviceReview/CameraBindingReview/ArtReview/EffectReview"

EFFECT_TIMINGS = {
    "cameraAimCharge": ("cameraBindingHalo", -.32, 0),
    "cameraAimPulse": ("cameraBindingBeam", -.22, -.03),
    "cameraAimArrival": ("cameraBindingHalo", 0, .15),
    "cameraLockApproach": ("cameraBindingFitting", -.10, 0),
    "cameraLockClose": ("cameraBindingHalo", 0, .17),
    "cameraLockRelease": ("cameraBindingFitting", .02, .27),
    "cameraImpactHalo": ("cameraBindingHalo", .034, .23),
    "cameraRetirementHalo": ("cameraBindingHalo", .034, .23),
    "cameraRetirementScatter": ("cameraBindingFitting", .24, .49),
}


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def audit_raw(rows, definition):
    counts = Counter()
    camera = next(p for p in definition["obstacles"] if p["family"] == "camera")
    durability = camera["hp"]
    for row in rows:
        raw = REVIEW / "Native/RawTurns" / f"Natural_{row['seed']}_A{row['actionIndex']}.json"
        assert sha(raw) == row["rawSHA256"], raw
        for step in read(raw)["steps"]:
            before_hp = durability
            before, after = ({g["family"]: g["count"] for g in step[key]["goals"]} for key in ("before", "after"))
            delta = {key: before[key] - after[key] for key in before}
            retired = [r["piece"] for r in step["removed"]]
            cameras = sum(p["family"] == "camera" and p["ownerId"] == p["id"] for p in retired)
            crates = sum(p["family"] == "crate" for p in retired)
            flights = sum(c["amount"] for c in step["collections"] if c["family"] == "camera")
            soil = len(step["floorChanges"])
            assert crates == delta["crate"] and cameras == flights == delta["camera"] and soil == delta["floor"]
            counts["clearedCrates"] += crates
            counts["clearedCameras"] += cameras
            counts["cameraFlights"] += flights
            counts["clearedSoil"] += soil
            before_pieces = {p["id"]:p for p in step["before"]["pieces"]}
            assert not any(before_pieces.get(leg["id"],{}).get("family") in ("crate","camera") for leg in step["motion"])
            retirement = next((hit for hit in step["damage"] if hit["family"] == "camera" and hit["afterHP"] == 0), None)
            for hit in step["damage"]:
                if hit["family"] == "crate":
                    assert hit["beforeHP"] in (1,2,3) and hit["afterHP"] == hit["beforeHP"] - 1
                    counts["crateHits"] += 1
                if hit["family"] == "camera":
                    root = before_pieces[hit["id"]]
                    assert root["id"] == root["ownerId"] and root["family"] == "camera"
                    assert (hit["x"],hit["y"]) == (camera["x"],camera["y"]) == (root["x"],root["y"])
                    assert step["kind"] == "power" and hit["activation"] and hit["beforeHP"] == durability
                    assert sum(other["id"] == hit["id"] and other["activation"] == hit["activation"]
                               for other in step["damage"]) == 1
                    durability -= 1
                    assert hit["afterHP"] == durability
                    counts["cameraHits"] += 1
                if hit["family"] == "cameraBinding":
                    change = hit["beforeCoverHP"], hit["afterCoverHP"]
                    if change == (0, 2):
                        assert step["kind"] == "cameraBinding"
                        counts["cameraWarnings"] += 1
                    elif change == (2, 1):
                        assert step["kind"] == "cameraBinding"
                        counts["cameraBindings"] += 1
                    else:
                        assert change in ((1, 0), (2, 0)) and step["kind"] in ("match", "power")
                        owner_contact = retirement and retirement["activation"] == hit["activation"] and abs(retirement["time"] - hit["time"]) < .001
                        counts["retirementReleases" if owner_contact else
                               "adjacentReleases" if step["kind"] == "match" else "powerReleases"] += 1
            members = [p for p in step["after"]["pieces"] if p["family"] == "camera"]
            assert len(members) == (4 if durability else 0) and all(p["hp"] == durability for p in members)
            old_members = [p for p in before_pieces.values() if p["family"] == "camera"]
            adjacent = step["kind"] == "match" and any(r["cause"] == "match" and any(
                abs(r["piece"]["x"] - p["x"]) + abs(r["piece"]["y"] - p["y"]) == 1 for p in old_members)
                for r in step["removed"])
            if adjacent:
                assert durability == before_hp and durability > 0
            counts["adjacentCameraMatches"] += adjacent
            for p in step["floorChanges"]:
                if camera["x"] <= p["x"] <= camera["x"] + 1 and camera["y"] <= p["y"] <= camera["y"] + 1:
                    assert not members
                    assert all(p["time"] + .0002 >= r["time"] for r in step["removed"] if r["piece"]["family"] == "camera")
                    counts["cameraSoilClears"] += 1
    assert durability == 0
    return counts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", choices=("Build070G",), default="Build070G")
    args = parser.parse_args()
    build = REVIEW / "Android" / args.build
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    assert assessment["status"] == "PASS_LEVEL70_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 46 and identity["signatureV2"]
    assert identity["scriptingBackend"] == "Mono" and identity["architecture"] == "armeabi-v7a"
    assert identity["versionName"] == "0.9.184-level70g-mono-qa"
    installed = read(device / "InstalledApkIdentity.json")
    assert installed["installedSHA256"] == identity["sha256"] == sha(Path(identity["apk"]))
    assert assessment["installed"] == installed
    assert assessment["openingGraphicsLogcatSHA256"] == sha(device / "OpeningGraphicsLogcat.txt")
    assert installed["graphicsLaunchOverride"] is None and "(has extras)" not in installed["adbLaunch"]
    native = read(build / "FrozenNativeInputs/Verification.json")
    definition = read(build / "FrozenNativeInputs/C02_L070.json")
    template = sha(build / "FrozenArtwork/Camera.png")
    production = read(build / "ProductionSourceManifest.json")
    approved_art = next(row for row in production["files"] if row["path"].endswith("/HOTR_ChapterTwoObstacles/Camera.png"))
    assert template == approved_art["sha256"]
    assert assessment["nativeReportSHA256"] == sha(build / "FrozenNativeInputs/Verification.json")
    assert len(native["actions"]) == assessment["actualNativeFullCheckpointComparisons"] == assessment["actions"]
    goals = assessment["openingGoals"]
    rejected_bound_inputs = 0
    observed_effects = set()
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
        expected_events = audit_raw(expected, definition)
        assert all(clear[key] == count for key, count in expected_events.items())
        assert all(clear[key] == expected_events[key] for key in
                   ("cameraWarnings", "cameraBindings", "adjacentReleases", "powerReleases", "retirementReleases"))
        assert clear["bindingFrameSamples"] > 0 and clear["cameraWarnings"] > 0
        bound_controls = clear["boundInputControls"]
        if expected_events["cameraBindings"]:
            assert bound_controls and bound_controls["controlCount"] == 3
            for index in range(bound_controls["controlCount"]):
                after = read(device / f"AfterBoundControl_{seed}_{index}.json")
                assert after["checkpointSHA256"] == bound_controls["checkpointSHA256"] and after["turn"] == bound_controls["turn"]
                power = next(piece for piece in after["cells"] if piece["id"] == bound_controls["id"])
                assert power["family"] == "power" and power["ownerId"] > 0
            for filename, digest in bound_controls["capture"]["images"].items():
                assert sha(device / filename) == digest
            rejected_bound_inputs += bound_controls["controlCount"]
        else:
            assert bound_controls is None
        marks = {sample["witness"]["key"]: sample for sample in clear["cameraBindingCaptures"]}
        expected_markers = {"cameraTargetMarker"}
        if expected_events["cameraBindings"]:
            expected_markers.add("cameraBoundMarker")
        assert set(marks) == expected_markers
        for key, texture in (("cameraTargetMarker", "Camera target corners"), ("cameraBoundMarker", "Forged Camera restraints")):
            if key in marks:
                sample = marks[key]
                assert sample["witness"]["texture"] == texture and sample["sha256"] == sha(device / sample["path"])
        effects = {sample["witness"]["key"]: sample for sample in clear["cameraEffectCaptures"]}
        allowed_effects = set(EFFECT_TIMINGS)
        if not expected_events["cameraBindings"]:
            allowed_effects -= {"cameraLockApproach", "cameraLockClose", "cameraLockRelease"}
        assert effects.keys() <= allowed_effects
        observed_effects.update(effects)
        for key, capture in effects.items():
            effect_key, first, last = EFFECT_TIMINGS[key]
            sample = capture["witness"]
            assert sample["effectKey"] == effect_key and sample["texture"] and sample["id"] > 0
            assert first - .001 <= sample["age"] - sample["contact"] <= last + .001
            assert sample["opacity"] >= .16 and sample["width"] > 0 and sample["height"] > 0
            assert capture["sha256"] == sha(device / capture["path"])
        if seed == 279080:
            consumed = clear["cameraConsumedWarningCapture"]
            assert clear["cameraConsumedWarningSamples"] > 0 and consumed["sha256"] == sha(device / consumed["path"])
            witness = consumed["witness"]
            assert witness["turn"] == 5 and witness["id"] == 105
            compiled = read(REVIEW / "Native/CompiledTurns/Natural_279080_A4.json")
            phase = next(phase for phase in compiled["phases"] if any(
                d["family"] == "cameraBinding" and d["id"] == witness["id"] for d in phase["damage"]))
            removed = next(r for r in phase["removed"] if r["piece"]["id"] == witness["id"])
            change = next(d for d in phase["damage"] if d["family"] == "cameraBinding" and d["id"] == witness["id"])
            assert removed["cause"] == "source" and change["beforeCoverHP"] == 2 and change["afterCoverHP"] == 0
            assert abs(witness["contact"] - removed["time"]) < .001 and abs(witness["arrival"] - change["time"]) < .001
            assert removed["time"] <= witness["age"] < change["time"]
        assert clear["clearedCrates"] == goals["crates"] and clear["clearedSoil"] == goals["soil"]
        assert clear["clearedCameras"] == clear["cameraFlights"] == goals["cameras"]
        witnesses = {witness["key"]: witness["texture"] for witness in clear["renderWitnesses"]}
        assert witnesses["damagedCrate"] in ("Crate_HP1", "Crate_HP2") and witnesses["soilRemoval"]
        assert [capture["hp"] for capture in clear["cameraStageCaptures"]] == [3, 2, 1]
        for capture in clear["cameraStageCaptures"]:
            hp = capture["hp"]
            assert witnesses[f"cameraHP{hp}"] == f"Camera_HP{hp}"
            assert capture["path"] == f"CameraHP{hp}_{seed}.png"
            assert capture["sha256"] == sha(device / capture["path"])
        timing = {capture["witness"]["key"]: capture for capture in clear["cameraTimingCaptures"]}
        for capture in timing.values():
            assert capture["sha256"] == sha(device / capture["path"])
            icon = capture["cameraHudPixels"]
            assert icon["templateSHA256"] == template
            assert icon["sampledPixels"] >= 200 and icon["matchedPixels"] >= .60 * icon["sampledPixels"]
        pre = timing["cameraBeforeArrival"]["witness"]
        post = timing["cameraAfterArrival"]["witness"]
        assert pre["hudText"] == "1" and pre["contact"] + .24 <= pre["age"] < pre["arrival"]
        assert post["hudText"] == "\u2713" and post["age"] >= post["arrival"]
        assert pre["hudTexture"] == post["hudTexture"] == "Camera"
        if "cameraRepeatedHit" in timing:
            repeat = timing["cameraRepeatedHit"]["witness"]
            assert repeat["texture"] in ("Camera_HP3", "Camera_HP2", "Camera_HP1")
            assert repeat["contact"] <= repeat["age"] < repeat["contact"] + .10
    assert rejected_bound_inputs >= 3 and observed_effects == set(EFFECT_TIMINGS)
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == assessment["openingMoves"]
    assert all(final[key] == count for key, count in goals.items())
    assert final["errors"] == final["exceptions"] == final["assertions"] == 0
    captures = [assessment["opening"], *assessment["retryOpenings"], assessment["finalManualOpening"]]
    captures.extend(clear["clearCapture"] for clear in assessment["clears"])
    for capture in captures:
        assert capture["images"].keys() == capture["cameraHudPixels"].keys()
        for filename, digest in capture["images"].items():
            assert sha(device / filename) == digest
            camera = capture["cameraHudPixels"][filename]
            assert camera["templateSHA256"] == template
            assert camera["sampledPixels"] >= 200 and camera["matchedPixels"] >= .60 * camera["sampledPixels"]
    files = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    result = {"status": "FROZEN_LEVEL70_BUILD_AND_DEVICE_EVIDENCE",
              "scope": "Isolated code 46 Mono/OpenGL ES build, signed install, real touch, exact native checkpoints, Camera warning, binding, input rejection, release and four-hit retirement.",
              "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
