"""QA-only signed startup trace. Never upload this instrumented APK."""
from pathlib import Path
import build_full_qa371 as build

build.CODE = 322
build.VERSION = "0.9.155"
build.APK = build.WORK / "Builds" / "GoldenHeart_StartupDiagnostic322.apk"
build.REPORT = build.ROOT / "Verification" / "Evidence" / "GoldenHeart" / "Diagnostic322"

if __name__ == "__main__":
    raise SystemExit(build.main())
