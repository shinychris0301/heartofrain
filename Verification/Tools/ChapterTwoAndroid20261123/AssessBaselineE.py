"""Offline assessment of the frozen Android E baseline; never turns a failed suite into a pass."""
import hashlib
import json
import shutil
import tarfile
from pathlib import Path

ROOT = Path(r"E:\Projects\Heart_of_the_Rain")
DEVICE = ROOT / "Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/Device/Build051E"
BUILD = ROOT / "Verification/Campaign/Chapter2Draft/ReferenceParity/Android/Build051E"
TOOLS = ROOT / "Verification/Tools/ChapterTwoAndroid20261123"


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def main():
    destination = DEVICE / "FailedRunFiles"
    destination.mkdir(exist_ok=True)
    with tarfile.open(DEVICE / "FailedRunDeviceArtifacts.tar") as archive:
        for member in archive.getmembers():
            if not (destination / member.name).resolve().is_relative_to(destination.resolve()):
                raise RuntimeError("Archive path escaped baseline evidence directory")
        archive.extractall(destination, filter="data")
    report = json.loads((DEVICE / "FailedRun.json").read_text(encoding="utf-8-sig"))
    recorded = [a for a in report["turtleRolls"] if a["seed"] == 51023 and not a["fixture"]]
    repeated = [a for a in report["turtleRolls"] if a["fixture"] == "Clear_51023"]
    problems = [a for a in report["turtleRolls"] if not a["retractFrames"] or not a["emergeFrames"] or
                (a["fromX"] != a["toX"] and not a["rotatedShellFrames"])]
    assessment = {
        "status": "FAIL_BASELINE_TURTLE_RENDER_GATE",
        "revision": "level51-turtle-v1",
        "apkSHA256": "a2c4a864dd42b6677a25ade3197dfe66c34cd9d444632d183a961195677d6406",
        "scope": "Actual emulator Android baseline. Not final readiness, owner approval, phone acceptance or power/gravity timing acceptance.",
        "naturalClears": [{"seed": r["seed"], "actions": r["actions"], "won": r["won"]} for r in report["routes"]],
        "mainNaturalActions": report["automationActions"],
        "repeatedNaturalActions": report["fixtureActions"],
        "completedFixtureCases": report["fixtureCases"],
        "unexecutedComponentCases": 77,
        "rawProbeError": report["error"],
        "recordedAuthoredRollMetrics": recorded,
        "unrecordedAuthoredRepeatRollMetrics": repeated,
        "individualRollsWithMissingPhaseOrRotationFrames": problems,
        "interpretation": "The unrecorded repeat showed retract/shell/emerge textures for all rolls, but its two one-cell rolls had zero observed nonzero shell-rotation frames. The recorded main route also missed retract/emerge frames on one short roll. These are individual observations; no render pass or attribution to recording alone is claimed.",
        "remaining": "Distinct-source expectation matching and forced-stall/short-roll diagnostics are required in the next harness. The new power-hit/gravity/refill/multi-power sequencing request is still under investigation.",
        "video": {"path": "Authored8_NormalSpeed_BaselineE.mp4", "sha256": digest(DEVICE / "Authored8_NormalSpeed_BaselineE.mp4"), "durationSeconds": 58.858944},
    }
    (DEVICE / "BaselineAssessment.json").write_text(json.dumps(assessment, indent=2) + "\n", encoding="utf-8")
    frozen = BUILD / "FrozenHarness"
    frozen.mkdir(exist_ok=True)
    for name in ("ChapterTwoAndroidProbe.cs", "ChapterTwoAndroidProbeVerification.cs", "ChapterTwoAndroidBuild.cs",
                 "BuildLevel51.ps1", "BuildLevel51Support.py", "Invoke-Level51Qa.ps1", "README.md", "TurtleRevisionPlan.md"):
        if not (frozen / name).exists():
            shutil.copy2(TOOLS / name, frozen / name)
    manifest = [{"path": str(p.relative_to(ROOT)), "sha256": digest(p)}
                for parent in (DEVICE, frozen, BUILD / "FrozenNativeInputs") for p in sorted(parent.rglob("*")) if p.is_file()]
    (BUILD / "BaselineEvidenceManifest.json").write_text(json.dumps({"status": "FROZEN_BASELINE_E_WITH_RECORDED_FAILURE", "files": manifest}, indent=2) + "\n", encoding="utf-8")
    print(f"Preserved failed baseline evidence: {len(manifest)} files; {len(recorded)} recorded and {len(repeated)} unrecorded authored roll audits.")


if __name__ == "__main__":
    main()
