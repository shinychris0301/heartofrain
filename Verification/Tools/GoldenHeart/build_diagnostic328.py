"""QA-only Russian-logo-only binding isolation; never upload."""
import build_full_qa371 as build
build.CODE=328
build.VERSION='0.9.161'
build.APK=build.WORK/'Builds'/'GoldenHeart_StartupDiagnostic328.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Diagnostic328'
if __name__=='__main__':
    raise SystemExit(build.main())
