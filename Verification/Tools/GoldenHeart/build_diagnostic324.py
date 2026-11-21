"""QA-only launch art isolation; never upload."""
import build_full_qa371 as build
build.CODE=324
build.VERSION='0.9.157'
build.APK=build.WORK/'Builds'/'GoldenHeart_StartupDiagnostic324.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Diagnostic324'
if __name__=='__main__':
    raise SystemExit(build.main())
