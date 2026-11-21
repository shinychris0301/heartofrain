"""QA-only startup isolation with previous launch scene. Never upload."""
import build_full_qa371 as build
build.CODE=323
build.VERSION='0.9.156'
build.APK=build.WORK/'Builds'/'GoldenHeart_StartupDiagnostic323.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Diagnostic323'
if __name__=='__main__':
    raise SystemExit(build.main())
