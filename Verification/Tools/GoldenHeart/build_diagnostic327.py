"""QA-only lossless Russian logo re-encode test; never upload."""
import build_full_qa371 as build
build.CODE=327
build.VERSION='0.9.160'
build.APK=build.WORK/'Builds'/'GoldenHeart_StartupDiagnostic327.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Diagnostic327'
if __name__=='__main__':
    raise SystemExit(build.main())
