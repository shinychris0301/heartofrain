"""Freeze the Runoff Steps Android QA evidence after the run completes."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level069DeviceReview"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def audit_raw(rows, definition):
    counts = Counter()
    conceal = {(p["x"],p["y"]) for p in definition["concealedPumpkinCells"]}
    revealed = set()
    for row in rows:
        raw = REVIEW / "Native/RawTurns" / f"Natural_{row['seed']}_A{row['actionIndex']}.json"
        assert sha(raw) == row["rawSHA256"], raw
        source = None
        for step in read(raw)["steps"]:
            if step["kind"] in ("match", "power"):
                source = step["kind"]
            before, after = ({g["family"]: g["count"] for g in step[key]["goals"]} for key in ("before", "after"))
            grass_removed = {(r["piece"]["x"],r["piece"]["y"]):r["piece"]["id"]
                             for r in step["removed"] if r["piece"]["family"] == "violet"}
            pumpkins = sum(r["piece"]["family"] == "pumpkin" for r in step["removed"])
            assert pumpkins == before["pumpkin"] - after["pumpkin"]
            assert len(grass_removed) == before["violet"] - after["violet"]
            counts["clearedGrass"] += len(grass_removed)
            counts["clearedPumpkins"] += pumpkins
            hits = [hit for hit in step["damage"] if hit["family"] == "pumpkin"]
            for hit in hits:
                assert hit["beforeHP"] in (1,2) and hit["afterHP"] == hit["beforeHP"] - 1
            counts["pumpkinHits"] += len(hits)
            for item in step["created"]:
                if item["family"] != "pumpkin":
                    continue
                cell = item["x"],item["y"]
                assert item["hp"] == 2 and cell in conceal and cell not in revealed
                cover_id = grass_removed[cell]
                contacts = [hit for hit in step["damage"] if hit["id"] == cover_id and hit["afterHP"] == 0]
                assert len(contacts) == 1
                assert not any(hit["id"] == item["id"] and hit["activation"] == contacts[0]["activation"] for hit in hits)
                revealed.add(cell)
                counts["revealedPumpkins"] += 1
            ids = {p["id"] for p in step["before"]["pieces"] if p["family"] == "pumpkin"}
            falls = sum(not m["spawned"] and m["id"] in ids and m["toY"] < m["fromY"] for m in step["motion"])
            if falls:
                assert source in ("match", "power")
                counts["pumpkinFalls"] += falls
                counts[f"pumpkinFallsAfter{source.title()}"] += falls
    assert revealed == conceal
    return counts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--build", choices=("Build069A",), default="Build069A")
    args = parser.parse_args()
    build = REVIEW / "Android" / args.build
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    assert assessment["status"] == "PASS_LEVEL69_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 39 and identity["signatureV2"]
    assert identity["scriptingBackend"] == "Mono" and identity["architecture"] == "armeabi-v7a"
    assert identity["versionName"] == "0.9.183-level69a-mono-qa"
    installed = read(device / "InstalledApkIdentity.json")
    assert installed["installedSHA256"] == identity["sha256"] == sha(Path(identity["apk"]))
    assert assessment["installed"] == installed
    assert assessment["openingGraphicsLogcatSHA256"] == sha(device / "OpeningGraphicsLogcat.txt")
    assert installed["graphicsLaunchOverride"] is None and "(has extras)" not in installed["adbLaunch"]
    native = read(build / "FrozenNativeInputs/Verification.json")
    definition = read(build / "FrozenNativeInputs/C02_L069.json")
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
        assert clear["clearedPumpkins"] == goals["pumpkins"] and clear["clearedGrass"] == goals["grass"]
        witnesses = {witness["key"]: witness["texture"] for witness in clear["renderWitnesses"]}
        assert witnesses["revealedPumpkin"] == "Pumpkin_Intact"
        assert witnesses["damagedPumpkin"] == "Pumpkin_Damaged" and witnesses["grassRemoval"]
        for source in ("Match", "Power"):
            if clear[f"pumpkinFallsAfter{source}"]:
                assert witnesses[f"pumpkinFallAfter{source}"] in ("Pumpkin_Intact", "Pumpkin_Damaged")
        reveal = clear["revealCapture"]
        assert reveal["path"] == f"PumpkinReveal_{seed}.png"
        assert reveal["sha256"] == sha(device / reveal["path"])
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == assessment["openingMoves"]
    assert all(final[key] == count for key, count in goals.items())
    assert final["errors"] == final["exceptions"] == final["assertions"] == 0
    captures = [assessment["opening"], *assessment["retryOpenings"], assessment["finalManualOpening"]]
    captures.extend(clear["clearCapture"] for clear in assessment["clears"])
    for capture in captures:
        assert capture["images"].keys() == capture["pumpkinHudPixels"].keys()
        for filename, digest in capture["images"].items():
            assert sha(device / filename) == digest
            pumpkin = capture["pumpkinHudPixels"][filename]
            assert pumpkin["copperPixels"] >= .06 * pumpkin["sampledPixels"]
    files = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    result = {"status": "FROZEN_LEVEL69_BUILD_AND_DEVICE_EVIDENCE",
              "scope": "Isolated code 39 Mono/OpenGL ES build, signed install, real touch, exact native checkpoints, concealed two-hit Pumpkins, original in-level powers and connected grass.",
              "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
