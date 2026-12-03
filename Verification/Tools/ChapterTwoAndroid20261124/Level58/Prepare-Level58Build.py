"""Derive Clover Gallery export tools from the hash-bound approved Level 57 harness."""
import hashlib
import json
from pathlib import Path
import re


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
BASELINE = ROOT / "Verification/Campaign/Chapter2Draft/ReferenceParity/Android/Build057D"
BASELINE_MANIFEST_SHA = "ba29431d20fe6f060adb1eec78efe75f794204a14133750b8936ff0f272e8e14"
REVIEW = "Level058DeviceReview/CloverGalleryReview"
NATIVE_PASS = "PASS_ORIGINAL_LEVEL58_CLOVER_NATIVE_MODEL"
BUILD_NAMES = ("BuildLevel57.ps1", "BuildLevel57Support.py", "ChapterTwoAndroid57DBuild.cs",
               "Freeze-Level57GeneratedProject.py", "Package-Level57GeneratedGradle.ps1", "Verify-Level57Apk.ps1")
NEW_NAMES = (*BUILD_NAMES, "ChapterTwoAndroid57DProbe.cs", "Invoke-Level57Qa.py")


def sha(data):
    return hashlib.sha256(data).hexdigest()


def source_files():
    raw = (BASELINE / "DeviceEvidenceManifest.json").read_bytes()
    if sha(raw) != BASELINE_MANIFEST_SHA:
        raise ValueError("Approved baseline manifest differs")
    checked = {Path(row["path"]).name: row["sha256"]
               for row in json.loads(raw)["files"] if "/FrozenHarness/" in row["path"]}
    support = HERE.parent / "Level56/BuildLevel56Support.py"
    if sha(support.read_bytes()) != checked["SharedBuildSupport.py"]:
        raise ValueError("Approved shared build support differs")
    for name in NEW_NAMES:
        source = (BASELINE / "FrozenHarness" / name).read_bytes()
        if sha(source) != checked[name]:
            raise ValueError(f"{name} differs from the approved harness")
        yield name, source.decode("utf-8"), checked[name]


def retarget(text):
    edits = (
        (r"Build057A\CanonicalSourceManifest.json", r"Build057D\CanonicalSourceManifest.json"),
        ("ReferenceParity/Android", REVIEW + "/Android"),
        (r"ReferenceParity\Android", REVIEW.replace("/", "\\") + r"\Android"),
        (REVIEW.replace("/", "\\") + r"\Android\Build057D\CanonicalSourceManifest.json",
         r"ReferenceParity\Android\Build057D\CanonicalSourceManifest.json"),
        ("Level057BalancedReview", REVIEW),
        ("Level57Balanced", "Level58Clover"),
        ("PASS_ORIGINAL_LEVEL57_BALANCED_NATIVE_MODEL", NATIVE_PASS),
        ("level57-balanced-v1", "level58-clover-v1"),
        ("ChapterTwoAndroid57D", "ChapterTwoAndroid58A"),
        ("Level57D", "Level58A"),
        ("Build057D", "Build058A"),
        ("Build057", "Build058"),
        ("C02_L057", "C02_L058"),
        ("Level057", "Level058"),
        ("Golden Heart Level57 Balanced Review", "Golden Heart Level58 Clover Gallery QA"),
        ("Level57", "Level58"),
        ("Level 57", "Level 58"),
        ("LEVEL57", "LEVEL58"),
        ("versionCode=21", "versionCode=22"),
        ("versionCode -ne 21", "versionCode -ne 22"),
        (r"versionCode\s+21", r"versionCode\s+22"),
        ("versionCode='21'", "versionCode='22'"),
        ('"versionCode"] == 21', '"versionCode"] == 22'),
        ('"versionCode": 21', '"versionCode": 22'),
        ("bundleVersionCode==21", "bundleVersionCode==22"),
        ("bundleVersionCode=21", "bundleVersionCode=22"),
        ("code21", "code22"),
        ("0.9.175-level57d-qa", "0.9.175-level58a-qa"),
        ("[56]", "[57]"),
        ("level57_qa_retry", "level58_qa_retry"),
    )
    for old, new in edits:
        text = text.replace(old, new)
    text = re.sub(r"(?i)(?<![0-9]|\[)57(?![0-9]|\])", "58", text)
    text = text.replace("Level058DeviceReview/CloverGalleryReview" + chr(92), REVIEW.replace("/", chr(92)) + chr(92))
    text = re.sub(r"Build058[A-D](?=\\CanonicalSourceManifest\.json)", "Build057D", text)
    return text.replace("Load(56,", "Load(57,")


def output_name(name):
    return name.replace("ChapterTwoAndroid57D", "ChapterTwoAndroid58A").replace("Level57", "Level58")


def write_staged(path, raw):
    if not path.exists() or path.read_bytes() != raw:
        path.write_bytes(raw)


def main():
    bindings = []
    for name, text, before in source_files():
        if name not in BUILD_NAMES:
            continue
        content = retarget(text)
        if name == "BuildLevel57.ps1":
            content = content.replace(
                "Where-Object {$_.Name -notlike 'Audit-Level58*'}",
                "Where-Object {$_.Name -notlike 'Audit-Level58*' -and $_.Name -notlike '*DiskReclaim*' -and $_.Name -notlike '*CompilerCaches*'}")
        path = HERE / output_name(name)
        data = content.encode("utf-8")
        write_staged(path, data)
        bindings.append({"name": path.name, "baseline": name, "baselineSHA256": before, "sha256": sha(data)})
    write_staged(HERE / "BuildToolDelta.json",
              (json.dumps({"build": "Build058A", "versionCode": 22, "baselineManifestSHA256": BASELINE_MANIFEST_SHA,
                           "files": bindings}, indent=2) + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
