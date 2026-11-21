"""Signed visual review build for the brighter Journey, Story, and Home UI."""
import build_full_qa371 as build

build.CODE=330
build.VERSION='0.9.163'
build.APK=build.ROOT/'Release'/'RuStore'/'Builds'/'GoldenHeart_0.9.163_330.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Review372'

if __name__=='__main__':
    raise SystemExit(build.main())
