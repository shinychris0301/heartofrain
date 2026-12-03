"""Prepare the balanced-level QA harness from the preserved grouped tools."""
import hashlib
import json
from pathlib import Path


HERE = Path(__file__).resolve().parent
PRIOR = HERE.parent / "Level57Grouped"
PRIOR_DELTA_SHA = "607e4c61c8825856a4ccc4c1c82400567edb5a33761ce33eb355f8e538caeb59"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def write_new_or_identical(path, data):
    if path.exists():
        if path.read_bytes() != data:
            raise ValueError(f"Preserve the existing balanced tool snapshot: {path.name}")
    else:
        path.write_bytes(data)


def main():
    delta = (PRIOR / "ToolDelta.json").read_bytes()
    if sha(delta) != PRIOR_DELTA_SHA:
        raise ValueError("Expected the preserved grouped tool delta")

    edits = (
        ("Build057C", "Build057D"),
        ("Level057GroupedReview", "Level057BalancedReview"),
        ("Level57Grouped", "Level57Balanced"),
        ("level57-grouped-v1", "level57-balanced-v1"),
        ("PASS_ORIGINAL_LEVEL57_GROUPED_NATIVE_MODEL", "PASS_ORIGINAL_LEVEL57_BALANCED_NATIVE_MODEL"),
        ("ChapterTwoAndroid57C", "ChapterTwoAndroid57D"),
        ("Level57CCommand.json", "Level57DCommand.json"),
        ("Level57CDevice.json", "Level57DDevice.json"),
        ("versionCode=20", "versionCode=21"),
        ("versionCode -ne 20", "versionCode -ne 21"),
        (r"versionCode\s+20", r"versionCode\s+21"),
        ("versionCode='20'", "versionCode='21'"),
        ('"versionCode"] == 20', '"versionCode"] == 21'),
        ('"versionCode": 20', '"versionCode": 21'),
        ("bundleVersionCode==20", "bundleVersionCode==21"),
        ("bundleVersionCode=20", "bundleVersionCode=21"),
        ("code20", "code21"),
        ("0.9.175-level57c-qa", "0.9.175-level57d-qa"),
        ("Golden Heart Level57 Grouped Review", "Golden Heart Level57 Balanced Review"),
    )
    rows = []
    for binding in json.loads(delta)["files"]:
        previous = PRIOR / binding["path"]
        raw = previous.read_bytes()
        if sha(raw) != binding["sha256"]:
            raise ValueError(f"Preserved grouped tool changed: {previous.name}")
        result = raw.decode("utf-8")
        for old, new in edits:
            result = result.replace(old, new)
        name = previous.name.replace("ChapterTwoAndroid57C", "ChapterTwoAndroid57D")
        data = result.encode("utf-8")
        write_new_or_identical(HERE / name, data)
        rows.append(dict(previous=previous.name, previousSHA256=sha(raw), path=name, sha256=sha(data)))

    receipt = dict(status="PASS_BALANCED_LEVEL57_TOOLS_MATERIALIZED", build="Build057D", versionCode=21,
                   revision="level57-balanced-v1", priorToolDeltaSHA256=PRIOR_DELTA_SHA, files=rows)
    write_new_or_identical(HERE / "ToolDelta.json", (json.dumps(receipt, indent=2) + "\n").encode("utf-8"))
    print(f"Materialized {len(rows)} tools for Build057D")


if __name__ == "__main__":
    main()
