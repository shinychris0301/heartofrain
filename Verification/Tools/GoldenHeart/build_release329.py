"""Signed full-game candidate 0.9.162 / 329. Verify before submission."""
import build_full_qa371 as build
build.CODE=329
build.VERSION='0.9.162'
build.APK=build.ROOT/'Release'/'RuStore'/'Builds'/'GoldenHeart_0.9.162_329.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Release329'
if __name__=='__main__':
    raise SystemExit(build.main())
