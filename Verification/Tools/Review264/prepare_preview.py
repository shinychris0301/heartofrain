"""Prepare an isolated Android gameplay preview without changing release source."""

from __future__ import annotations

import json
from pathlib import Path
import shutil


ROOT = Path(__file__).resolve().parents[3]
PROJECT = ROOT / ".verification-cache/Review264/Candidate/Game"
OUTPUT = ROOT / ".verification-cache/Review264"
FEATURE = b"HOTR_INTERNAL_LEVEL_PREVIEW264"


def replace_once(data: bytes, before: bytes, after: bytes, label: str) -> bytes:
    if data.count(before) != 1:
        raise RuntimeError(f"Expected one {label} insertion point; found {data.count(before)}")
    return data.replace(before, after, 1)


def main() -> None:
    if ROOT.drive.upper() != "E:" or not PROJECT.is_dir():
        raise RuntimeError("The E: isolated Unity project is required")
    source = PROJECT / "Assets/HeartOfTheRain/M47/Runtime/GameplayScreen.cs"
    data = source.read_bytes()
    if FEATURE in data:
        raise RuntimeError("Preview source already prepared")
    data = replace_once(
        data,
        b"#endif\r\n        bool EffectBatchingEnabled",
        b"#endif\r\n#if HOTR_INTERNAL_LEVEL_PREVIEW264 && !UNITY_EDITOR && !DEVELOPMENT_BUILD\r\n"
        b"        [NonSerialized] public LevelData VerificationLevelOverride;\r\n#endif\r\n"
        b"        bool EffectBatchingEnabled",
        "player-only candidate field",
    )
    data = replace_once(
        data,
        b"#if UNITY_EDITOR || DEVELOPMENT_BUILD\r\n            if(VerificationLevelOverride!=null)",
        b"#if UNITY_EDITOR || DEVELOPMENT_BUILD || HOTR_INTERNAL_LEVEL_PREVIEW264\r\n            if(VerificationLevelOverride!=null)",
        "candidate load",
    )
    source.write_bytes(data)

    base = PROJECT / "Assets/HeartOfTheRain/Verification/Review264"
    (base / "Editor").mkdir(parents=True, exist_ok=True)
    shutil.copy2(Path(__file__).with_name("CandidateDeviceHarness264.cs"), base / "CandidateDeviceHarness264.cs")
    shutil.copy2(Path(__file__).with_name("CandidateSceneBuilder264.cs"), base / "Editor/CandidateSceneBuilder264.cs")

    settings = PROJECT / "ProjectSettings/ProjectSettings.asset"
    data = settings.read_bytes()
    old = b"HOTR_DIRECT_LIVE293;HOTR_HIDE_VK293"
    data = replace_once(data, old, old + b";" + FEATURE, "Android preview define")
    settings.write_bytes(data)

    # The copied Unity build graph's Burst AOT worker stalls on this PC. The
    # gameplay model and renderer are ordinary C#; keep the Android preview
    # narrowly testable and record this build difference in the device report.
    burst = PROJECT / "ProjectSettings/BurstAotSettings_Android.json"
    burst.write_text(
        '{\n  "MonoBehaviour": {\n    "Version": 5,\n'
        '    "EnableBurstCompilation": false\n  }\n}\n',
        encoding="utf-8",
    )

    prior = ROOT / ".verification-cache/MatchExact251/direct-live-302.preview.json"
    config = json.loads(prior.read_text(encoding="utf-8"))
    if config["versionCode"] != 302 or config["packageName"] != "com.heartoftherain.game":
        raise RuntimeError("Previous internal build metadata changed")
    config["versionCode"] = 304
    OUTPUT.mkdir(parents=True, exist_ok=True)
    (OUTPUT / "direct-live-304.preview.json").write_text(
        json.dumps(config, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print("Prepared isolated Review264 candidate scene inputs and v304 metadata on E:")


if __name__ == "__main__":
    main()
