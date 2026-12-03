"""Freeze the Bronze Trellis Android QA evidence after the run completes."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level068DeviceReview"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def audit_raw(rows, definition):
    counts = Counter()
    ports = {p["x"]: p["y"] for p in definition["spawnPoints"]}
    active = {(p["x"], p["y"]) for p in definition["activeCells"]}
    bits = {1: 1, 5: 2, 2: 4, 4: 8}
    for row in rows:
        raw = REVIEW / "Native/RawTurns" / f"Natural_{row['seed']}_A{row['actionIndex']}.json"
        assert sha(raw) == row["rawSHA256"], raw
        for step in read(raw)["steps"]:
            before, after = ({g["family"]: g["count"] for g in step[key]["goals"]} for key in ("before", "after"))
            lights = [c for c in step["collections"] if c["family"] == "rainlight"]
            eggs = sum(r["piece"]["family"] == "egg" for r in step["removed"])
            rainlights = sum(c["amount"] for c in lights)
            wet = len(step["floorChanges"])
            assert (eggs, rainlights, wet) == tuple(before[k] - after[k] for k in ("egg", "rainlight", "floor"))
            counts["clearedEggs"] += eggs
            counts["collectedRainlights"] += rainlights
            counts["coveredFloor"] += wet
            hits = [hit for hit in step["damage"] if hit["family"] == "cabinet"]
            for hit in hits:
                hp = hit["beforeHP"]
                assert hit["afterHP"] == hp - 1
                if hp == 5:
                    assert hit["beforeColor"] == hit["afterColor"] == 15
                    counts["openedCabinets"] += 1
                else:
                    bit = hit["beforeColor"] ^ hit["afterColor"]
                    assert (hit["beforeColor"] & hit["afterColor"]) == hit["afterColor"] and bit.bit_count() == 1
                    assert any((c["x"], c["y"], bits[c["color"]]) == (hit["x"], hit["y"], bit) for c in lights)
            retired = sum(r["piece"]["family"] == "cabinet" and r["piece"]["ownerId"] == r["piece"]["id"]
                          for r in step["removed"])
            assert retired == sum(hit["afterHP"] == 0 for hit in hits)
            counts["retiredCabinets"] += retired
            ids = {p["id"] for p in step["before"]["pieces"] if p["family"] == "egg"}
            for leg in step["motion"]:
                if leg["spawned"]:
                    port = ports[leg["fromX"]]
                    assert leg["fromX"] == leg["toX"] and leg["fromY"] >= port + 1 and leg["toY"] <= port
                    assert (leg["toX"], leg["toY"]) in active
                    counts["lowerPortBirths"] += port < definition["rows"] - 1
                elif leg["id"] in ids and leg["toY"] < leg["fromY"]:
                    counts["eggFalls"] += 1
    return counts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", choices=("Build068A",), default="Build068A")
    args = parser.parse_args()
    build = REVIEW / "Android" / args.build
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    assert assessment["status"] == "PASS_LEVEL68_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 38 and identity["signatureV2"]
    assert identity["scriptingBackend"] == "Mono" and identity["architecture"] == "armeabi-v7a"
    assert identity["versionName"] == "0.9.182-level68a-mono-qa"
    installed = read(device / "InstalledApkIdentity.json")
    assert installed["installedSHA256"] == identity["sha256"] == sha(Path(identity["apk"]))
    assert assessment["installed"] == installed
    assert assessment["openingGraphicsLogcatSHA256"] == sha(device / "OpeningGraphicsLogcat.txt")
    assert installed["graphicsLaunchOverride"] is None and "(has extras)" not in installed["adbLaunch"]
    native = read(build / "FrozenNativeInputs/Verification.json")
    definition = read(build / "FrozenNativeInputs/C02_L068.json")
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
        expected_events = audit_raw(expected, definition)
        assert all(clear[key] == count for key, count in expected_events.items())
        assert clear["clearedEggs"] == goals["eggs"] and clear["coveredFloor"] == goals["floor"]
        assert clear["collectedRainlights"] == goals["rainlights"]
        witnesses = {witness["key"]: witness["texture"] for witness in clear["renderWitnesses"]}
        assert witnesses["openedCabinet"] == "Obstacle_Cabinet_OpenEmpty"
        assert witnesses["coloredRainlight"] == "Obstacle_Rainlight_Child" and witnesses["floorGrowth"]
        if clear["eggFalls"]:
            assert witnesses["fallingEgg"] == "Egg_Intact"
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == assessment["openingMoves"]
    assert all(final[key] == count for key, count in goals.items())
    assert final["errors"] == final["exceptions"] == final["assertions"] == 0
    captures = [assessment["opening"], *assessment["retryOpenings"], assessment["finalManualOpening"]]
    captures.extend(clear["clearCapture"] for clear in assessment["clears"])
    for capture in captures:
        assert capture["images"].keys() == capture["floorHudPixels"].keys()
        for filename, digest in capture["images"].items():
            assert sha(device / filename) == digest
            floor = capture["floorHudPixels"][filename]
            assert floor["bluePixels"] >= .05 * floor["sampledPixels"]
    files = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    result = {"status": "FROZEN_LEVEL68_BUILD_AND_DEVICE_EVIDENCE",
              "scope": "Isolated code 38 Mono/OpenGL ES build, signed install, real touch, exact native checkpoints, falling Eggs, colored Rainlight cabinets and connected Rainwater.",
              "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
