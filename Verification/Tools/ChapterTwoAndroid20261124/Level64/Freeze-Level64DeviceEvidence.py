"""Freeze the Bell Gate Approach Android QA evidence after the run completes."""
import argparse
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level064DeviceReview"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", choices=("Build064A",), default="Build064A")
    args = parser.parse_args()
    build = REVIEW / "Android" / args.build
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    assert assessment["status"] == "PASS_LEVEL64_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 33 and identity["signatureV2"]
    assert identity["scriptingBackend"] == "Mono" and identity["architecture"] == "armeabi-v7a"
    assert identity["versionName"] == "0.9.177-level64a-mono-qa"
    installed = read(device / "InstalledApkIdentity.json")
    assert installed["installedSHA256"] == identity["sha256"] == sha(Path(identity["apk"]))
    assert assessment["installed"] == installed
    assert assessment["openingGraphicsLogcatSHA256"] == sha(device / "OpeningGraphicsLogcat.txt")
    assert installed["graphicsLaunchOverride"] is None and "(has extras)" not in installed["adbLaunch"]
    native = read(build / "FrozenNativeInputs/Verification.json")
    assert assessment["nativeReportSHA256"] == sha(build / "FrozenNativeInputs/Verification.json")
    assert len(native["actions"]) == assessment["actualNativeFullCheckpointComparisons"] == assessment["actions"]
    for clear in assessment["clears"]:
        seed = clear["seed"]
        expected = [row for row in native["actions"] if row["seed"] == seed]
        actual = read(device / f"ClearReport_{seed}.json")["actionAudits"]
        gestures = read(device / f"OsActions_{seed}.json")
        assert len(expected) == len(actual) == len(gestures) == clear["actions"]
        for row, action, gesture in zip(expected, actual, gestures):
            assert row["after"] == action["fingerprint"] == gesture["fingerprint"]
            assert row["checkpointSHA256"] == action["checkpointSHA256"] == gesture["checkpointSHA256"]
            assert all(row[key] == action[key] for key in ("turn", "moves", "pumpkins", "turtles", "violets"))
        assert clear["clearedPumpkins"] == clear["damagedPumpkins"] == assessment["openingPumpkins"]
        assert clear["deliveredTurtles"] == assessment["openingTurtles"]
        assert clear["clearedGrass"] == assessment["openingGrass"]
        witnesses = {witness["key"]: witness["texture"] for witness in clear["renderWitnesses"]}
        assert witnesses["damagedPumpkin"] == "Pumpkin_Damaged"
        assert witnesses["grassRemovalMesh"] == "Joined grass-bed cells"
        if clear["turtleRolls"]:
            assert witnesses["rollingTurtle"] == "Turtle_Shell"
        if clear["lowerRowRolls"]:
            assert witnesses["rollingTurtleBelowTop"] == "Turtle_Shell"
        if clear["turtleFalls"]:
            assert witnesses["fallingTurtle"] == "Turtle_Idle"
        if clear["pumpkinFalls"]:
            assert witnesses["fallingPumpkin"] in ("Pumpkin_Intact", "Pumpkin_Damaged")
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == assessment["openingMoves"]
    assert final["pumpkins"] == assessment["openingPumpkins"]
    assert final["turtles"] == assessment["openingTurtles"] and final["violets"] == assessment["openingGrass"]
    assert final["errors"] == final["exceptions"] == final["assertions"] == 0
    captures = [assessment["opening"], *assessment["retryOpenings"], assessment["finalManualOpening"]]
    captures.extend(clear["clearCapture"] for clear in assessment["clears"])
    for capture in captures:
        assert capture["images"].keys() == capture["pumpkinHudPixels"].keys()
        assert capture["images"].keys() == capture["turtleHudPixels"].keys()
        for filename, digest in capture["images"].items():
            assert sha(device / filename) == digest
            pixels = capture["pumpkinHudPixels"][filename]
            assert pixels["copperPixels"] >= .05 * pixels["sampledPixels"]
            turtle = capture["turtleHudPixels"][filename]
            assert turtle["tealPixels"] >= .04 * turtle["sampledPixels"]
    files = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    result = {"status": "FROZEN_LEVEL64_BUILD_AND_DEVICE_EVIDENCE",
              "scope": "Isolated code 33 Mono/OpenGL ES build, signed install, real touch, exact native checkpoints, Turtle and Pumpkin motion and joined grass.",
              "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
