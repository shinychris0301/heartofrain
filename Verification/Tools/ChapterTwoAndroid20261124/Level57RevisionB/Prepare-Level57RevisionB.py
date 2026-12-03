"""Materialize Level 57 Revision B tools from the hash-verified Build057A harness."""
import hashlib
import json
from pathlib import Path


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
PRIOR = ROOT / "Verification/Campaign/Chapter2Draft/ReferenceParity/Android/Build057A"
PRIOR_MANIFEST_SHA = "58a8f27b06ca7b53d88ddb5f6c6ef3a9caa5cd8ffaa443978b694311090e4dd7"


def digest(data):
    return hashlib.sha256(data).hexdigest()


def read_prior(name, bindings):
    path = PRIOR / "FrozenHarness" / name
    data = path.read_bytes()
    binding = bindings[path.relative_to(ROOT).as_posix()]
    if len(data) != binding["bytes"] or digest(data) != binding["sha256"]:
        raise ValueError(f"Frozen Build057A harness changed: {name}")
    return data


def replace(text, edits):
    for original, replacement in edits:
        if original not in text:
            raise ValueError(f"Missing expected Build057A token: {original}")
        text = text.replace(original, replacement)
    return text


def main():
    manifest = (PRIOR / "DeviceEvidenceManifest.json").read_bytes()
    if digest(manifest) != PRIOR_MANIFEST_SHA:
        raise ValueError("Expected the frozen Build057A evidence manifest")
    paths = {r["path"]: r for r in json.loads(manifest)["files"]}

    revision = ("level57-original-v1", "level57-original-v2")
    build_label = ("Build057A", "Build057B")
    version_field = ("versionCode=18", "versionCode=19")
    old_check_version = ("versionCode -ne 18", "versionCode -ne 19")
    compact_dir = ("/ChapterTwoAndroid20261124/Level57", "/ChapterTwoAndroid20261124/Level57RevisionB")
    editor_type = ("ChapterTwoAndroid57Build", "ChapterTwoAndroid57BBuild")
    probe_type = ("ChapterTwoAndroid57Probe", "ChapterTwoAndroid57BProbe")
    report_file = ("Level57Device.json", "Level57BDevice.json")
    command_file = ("Level57Command.json", "Level57BCommand.json")
    native_dir = ("Level057DeviceReview", "Level057RevisionBReview")
    native_status = ("PASS_ORIGINAL_LEVEL57_NATIVE_MODEL", "PASS_ORIGINAL_LEVEL57_REVISION_B_NATIVE_MODEL")
    first_capture = "        if index == 0 and capture_first:\n"
    first_check = ("        if index == 0:\n"
                   "            assert state[\"cabinetOpens\"] == 2 and state[\"collectedLights\"] == 0\n"
                   "            assert state[\"cabinetRoots\"] == 3 and state[\"lights\"] == 12\n")
    hud_anchor = "        void CheckSettled() {"
    hud_gate = ("        // The HUD credits a collected goal at the end of its flight.\n"
                "        bool GoalFlightsPending() => Field<BoardPresentation>(game, \"presentation\")\n"
                "            .GoalFlightsPending(Field<float>(game, \"clock\"));\n\n")
    paths_to_edit = {
        "BuildLevel57.ps1": (build_label, native_dir, native_status, version_field, old_check_version, revision,
                              editor_type, (r"\ChapterTwoAndroid20261124\Level57'", r"\ChapterTwoAndroid20261124\Level57RevisionB'"),
                              (r"\Build056E\CanonicalSourceManifest.json", r"\Build057A\CanonicalSourceManifest.json")),
        "Package-Level57GeneratedGradle.ps1": (build_label, old_check_version, version_field, revision,
                                                (r"versionCode\s+18", r"versionCode\s+19"), ("code18", "code19")),
        "Verify-Level57Apk.ps1": (build_label, old_check_version, version_field, ("versionCode='18'", "versionCode='19'")),
        "ChapterTwoAndroid57Build.cs": (compact_dir, editor_type, probe_type, version_field,
                                         ("bundleVersionCode==18", "bundleVersionCode==19"),
                                         ("bundleVersionCode=18", "bundleVersionCode=19"),
                                         ("0.9.175-level57-qa", "0.9.175-level57b-qa"),
                                         ("Golden Heart Level57 Review", "Golden Heart Level57 Revision B Review")),
        "ChapterTwoAndroid57Probe.cs": (probe_type, revision, report_file, command_file,
                                         ("if (actionPending && !game.Busy)", "if (actionPending && !game.Busy && !GoalFlightsPending())"),
                                         ("if (game.Busy || !File.Exists(path))", "if (game.Busy || actionPending || !File.Exists(path))"),
                                         (hud_anchor, hud_gate + hud_anchor),
                                         ('"Incorrect live HUD goal count."', '$"HUD goal {families[i]} differs after flights: shown {counters[i].text}, expected {count}."')),
        "BuildLevel57Support.py": (revision,),
        "Freeze-Level57GeneratedProject.py": (),
        "Invoke-Level57Qa.py": (build_label, revision, native_status, report_file, command_file, version_field,
                                ('"versionCode"] == 18', '"versionCode"] == 19'),
                                ('"versionCode": 18', '"versionCode": 19'),
                                (first_capture, first_check + first_capture)),
    }
    rows = []
    for original, edits in paths_to_edit.items():
        base = read_prior(original, paths)
        name = original.replace(*editor_type).replace(*probe_type)
        path = HERE / name
        result = replace(base.decode("utf-8"), edits).encode("utf-8")
        if path.is_file() and path.read_bytes() != result:
            raise ValueError(f"Preserve the existing Revision B tool snapshot: {path.name}")
        if not path.is_file():
            path.write_bytes(result)
        rows.append(dict(source=original, sourceSHA256=digest(base), path=name, sha256=digest(result)))
    receipt = json.dumps(dict(status="PASS_REVISION_B_TOOLS_MATERIALIZED", build="Build057B", versionCode=19,
                              revision="level57-original-v2", priorEvidenceSHA256=PRIOR_MANIFEST_SHA, files=rows),
                         indent=2) + "\n"
    path = HERE / "ToolDelta.json"
    if path.is_file() and path.read_text(encoding="utf-8") != receipt:
        raise ValueError("Preserve the prior Revision B tool delta receipt")
    if not path.is_file():
        path.write_bytes(receipt.encode("utf-8"))
    print(f"Materialized {len(rows)} tools from the preserved A harness")


if __name__ == "__main__":
    main()
