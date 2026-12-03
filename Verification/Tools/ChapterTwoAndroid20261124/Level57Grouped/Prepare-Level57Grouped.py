"""Prepare the grouped-level QA harness from the preserved Revision B tools."""
import hashlib
import json
from pathlib import Path


HERE = Path(__file__).resolve().parent
PRIOR = HERE.parent / "Level57RevisionB"
PRIOR_DELTA_SHA = "ad32f2264dba856f48e5d888ccca894b6c41676425c209df287eaf0468bc4bc3"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def write_new_or_identical(path, data):
    if path.exists():
        if path.read_bytes() != data:
            raise ValueError(f"Preserve the existing grouped tool snapshot: {path.name}")
    else:
        path.write_bytes(data)


def main():
    delta = (PRIOR / "ToolDelta.json").read_bytes()
    if sha(delta) != PRIOR_DELTA_SHA:
        raise ValueError("Expected the preserved Revision B tool delta")

    substitutes = (
        ("Build057B", "Build057C"),
        ("Level057RevisionBReview", "Level057GroupedReview"),
        ("Level57RevisionB", "Level57Grouped"),
        ("level57-original-v2", "level57-grouped-v1"),
        ("PASS_ORIGINAL_LEVEL57_REVISION_B_NATIVE_MODEL", "PASS_ORIGINAL_LEVEL57_GROUPED_NATIVE_MODEL"),
        ("ChapterTwoAndroid57B", "ChapterTwoAndroid57C"),
        ("Level57BCommand.json", "Level57CCommand.json"),
        ("Level57BDevice.json", "Level57CDevice.json"),
        ("versionCode=19", "versionCode=20"),
        ("versionCode -ne 19", "versionCode -ne 20"),
        (r"versionCode\s+19", r"versionCode\s+20"),
        ("versionCode='19'", "versionCode='20'"),
        ('"versionCode"] == 19', '"versionCode"] == 20'),
        ('"versionCode": 19', '"versionCode": 20'),
        ("bundleVersionCode==19", "bundleVersionCode==20"),
        ("bundleVersionCode=19", "bundleVersionCode=20"),
        ("code19", "code20"),
        ("0.9.175-level57b-qa", "0.9.175-level57c-qa"),
        ("Golden Heart Level57 Revision B Review", "Golden Heart Level57 Grouped Review"),
    )
    old_first_action = ("        if index == 0:\n"
                        "            assert state[\"cabinetOpens\"] == 2 and state[\"collectedLights\"] == 0\n"
                        "            assert state[\"cabinetRoots\"] == 3 and state[\"lights\"] == 12\n")
    rows = []
    for binding in json.loads(delta)["files"]:
        old = PRIOR / binding["path"]
        raw = old.read_bytes()
        if sha(raw) != binding["sha256"]:
            raise ValueError(f"Preserved Revision B tool changed: {old.name}")
        result = raw.decode("utf-8")
        for previous, current in substitutes:
            result = result.replace(previous, current)
        if old.name == "Invoke-Level57Qa.py":
            if result.count(old_first_action) != 1:
                raise ValueError("Expected the Revision B opening constraint")
            result = result.replace(old_first_action, "")
        name = old.name.replace("ChapterTwoAndroid57B", "ChapterTwoAndroid57C")
        data = result.encode("utf-8")
        write_new_or_identical(HERE / name, data)
        rows.append(dict(previous=old.name, previousSHA256=sha(raw), path=name, sha256=sha(data)))

    receipt = dict(status="PASS_GROUPED_LEVEL57_TOOLS_MATERIALIZED", build="Build057C", versionCode=20,
                   revision="level57-grouped-v1", priorToolDeltaSHA256=PRIOR_DELTA_SHA, files=rows)
    write_new_or_identical(HERE / "ToolDelta.json", (json.dumps(receipt, indent=2) + "\n").encode("utf-8"))
    print(f"Materialized {len(rows)} tools for Build057C")


if __name__ == "__main__":
    main()
