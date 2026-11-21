"""Convert only the disposable Review264 Unity clone to a separate phone package."""

from __future__ import annotations

from pathlib import Path
import shutil


ROOT = Path(__file__).resolve().parents[3]
PROJECT = ROOT / ".verification-cache/Review264/Candidate/Game"


def replace_once(path: Path, before: bytes, after: bytes) -> None:
    data = path.read_bytes()
    if data.count(after) == 1:
        return
    if data.count(before) != 1:
        raise RuntimeError(f"Expected one insertion point in {path}; found {data.count(before)}")
    path.write_bytes(data.replace(before, after, 1))


def main() -> None:
    if ROOT.drive.upper() != "E:" or PROJECT.drive.upper() != "E:":
        raise RuntimeError("The isolated Unity project must stay on E:")
    settings = PROJECT / "ProjectSettings/ProjectSettings.asset"
    old = (b"Android: HOTR_YANDEX_ADS;APPMETRICA_ADAPTER_ADREVENUE_AUTOCOLLECTION_DISABLED;"
           b"APPMETRICA_ADAPTER_ADREVENUE_AUTO_COLLECTION_DISABLED;HOTR_RUSTORE_PAY;"
           b"HOTR_RUSTORE_SDK_ONLY125;HOTR_DIRECT_PAY132;HOTR_DIRECT_LIVE293;"
           b"HOTR_HIDE_VK293;HOTR_INTERNAL_LEVEL_PREVIEW264")
    replace_once(settings, old, b"Android: HOTR_INTERNAL_LEVEL_PREVIEW264")
    rsp = PROJECT / "Assets/csc.rsp"
    rsp.write_text("-define:HOTR_INTERNAL_LEVEL_PREVIEW264\n", encoding="utf-8")

    # The normal production gates remain untouched in the source project.
    # This branch only builds the one-scene, development-signed test package.
    scoped = b"#if HOTR_INTERNAL_LEVEL_PREVIEW264\n"
    check = b"            if(Environment.GetEnvironmentVariable(\"HOTR_REVIEW264_PHONE\")==\"1\")"
    guards = (
        ("App/ServerGameplay/Editor/SdkCheckoutBuild125.cs",
         b"        public static bool GuardIfSelected(BuildReport report){\n",
         b"        public static bool GuardIfSelected(BuildReport report){\n" + scoped + check + b"return false;\n#endif\n"),
        ("App/ServerGameplay/Editor/StagingServerBuild104.cs",
         b"        internal static void Guard(BuildReport report){\n",
         b"        internal static void Guard(BuildReport report){\n" + scoped + check + b"return;\n#endif\n"),
        ("App/Advertising/Editor/AdvertisingBuild107.cs",
         b"        internal static void Guard(BuildReport report){\n",
         b"        internal static void Guard(BuildReport report){\n" + scoped + check + b"return;\n#endif\n"),
    )
    for relative, before, after in guards:
        replace_once(PROJECT / "Assets/HeartOfTheRain" / relative, before, after)
    editor = PROJECT / "Assets/HeartOfTheRain/Verification/Review264/Editor"
    shutil.copy2(Path(__file__).with_name("CandidatePhoneBuild264.cs"), editor / "CandidatePhoneBuild264.cs")
    print("Prepared the separate-package Android phone preview in the isolated E: clone")


if __name__ == "__main__":
    main()
