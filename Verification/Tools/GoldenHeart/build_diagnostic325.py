"""QA-only logo asset isolation; never upload."""
import build_full_qa371 as build
build.CODE=325
build.VERSION='0.9.158'
build.APK=build.WORK/'Builds'/'GoldenHeart_StartupDiagnostic325.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Diagnostic325'
if __name__=='__main__':
    raise SystemExit(build.main())
