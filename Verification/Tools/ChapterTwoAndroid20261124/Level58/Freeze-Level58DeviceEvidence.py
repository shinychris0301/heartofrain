"""Freeze the actual Clover Gallery Android QA evidence after the run completes."""
import hashlib
import json
from pathlib import Path
import sys


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level058DeviceReview/CloverGalleryReview"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def main():
    build = REVIEW / "Android/Build058A"
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    assert assessment["status"] == "PASS_LEVEL58_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 22 and identity["signatureV2"]
    installed = read(device / "InstalledApkIdentity.json")
    assert installed["installedSHA256"] == identity["sha256"] == sha(Path(identity["apk"]))
    assert assessment["installed"] == installed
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
            assert all(row[key] == action[key] for key in ("turn", "moves", "eggs", "violets", "floor", "coveredFloor"))
        assert clear["newFloor"] == 18 and clear["flowerHits"] == 4 and clear["powerObstacleHits"] > 0
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == 19
    assert final["errors"] == final["exceptions"] == final["assertions"] == 0
    for filename, digest in assessment["finalManualOpening"]["images"].items():
        assert sha(device / filename) == digest
    files = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    result = {"status": "FROZEN_CLOVER_GALLERY_LEVEL58_BUILD_AND_DEVICE_EVIDENCE",
              "scope": "Isolated Build058A code22, exact install identity, actual OS touches, native checkpoint comparisons, final fresh capture.",
              "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
