"""Signed review build with full-screen Story art and shared light navigation."""
import build_full_qa371 as build

build.CODE=331
build.VERSION='0.9.164'
build.APK=build.ROOT/'Release'/'RuStore'/'Builds'/'GoldenHeart_0.9.164_331.apk'
build.REPORT=build.ROOT/'Verification'/'Evidence'/'GoldenHeart'/'Review373'

if __name__=='__main__':
    raise SystemExit(build.main())
