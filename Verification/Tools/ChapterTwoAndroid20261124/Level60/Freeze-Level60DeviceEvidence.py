"""Freeze the Apple Storehouse Android QA evidence after the run completes."""
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level060DeviceReview/RenderFixReview"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def main():
    build = REVIEW / "Android/Build060D"
    device = build / "Device"
    output = build / "DeviceEvidenceManifest.json"
    if output.exists():
        raise FileExistsError(output)
    assessment = read(device / "Assessment.json")
    assert assessment["status"] == "PASS_LEVEL60_ANDROID_OS_ROUTE_AND_FINAL_OPENING"
    identity = read(build / "ApkIdentity.json")
    assert identity["versionCode"] == 27 and identity["signatureV2"]
    assert identity["versionName"] == "0.9.175-level60d-qa"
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
            assert all(row[key] == action[key] for key in ("turn", "moves", "eggs", "lasers", "emeralds", "millcarts", "floor"))
        assert (clear["clearedEggs"], clear["clearedLasers"], clear["clearedEmeralds"],
                clear["clearedSoil"], clear["deliveredCarts"]) == (32, 2, 4, 36, 2)
        if seed == 167839:
            egg = clear["retryEggCapture"]
            assert egg["sha256"] == sha(device / egg["image"])
            assert [row["key"] for row in egg["renderWitnesses"]] == [
                "eggBeforeShell", "shellAcrossClearedEgg", "emergeAfterClearedEgg"]
    final = read(device / "FinalManualReport.json")
    assert final["manualFresh"] and final["turn"] == 0 and final["moves"] == 23
    assert final["errors"] == final["exceptions"] == final["assertions"] == 0
    for filename, digest in assessment["finalManualOpening"]["images"].items():
        assert sha(device / filename) == digest
    files = [{"path": str(path.relative_to(ROOT)).replace("\\", "/"), "bytes": path.stat().st_size, "sha256": sha(path)}
             for path in sorted(build.rglob("*")) if path.is_file()]
    result = {"status": "FROZEN_LEVEL60_TURTLE_BUILD_AND_DEVICE_EVIDENCE",
              "scope": "Isolated Build060D code27, exact installed APK, Android touches, native checkpoints, visible egg clearance, and final opening.",
              "apkSHA256": identity["sha256"], "sourceManifestSHA256": native["sourceManifestSHA256"], "files": files}
    output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"path": str(output), "sha256": sha(output), "files": len(files)}))


if __name__ == "__main__":
    main()
