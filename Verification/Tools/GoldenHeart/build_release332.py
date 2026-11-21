"""Signed Android review build for the Rankings and Teams navigation update."""
import build_full_qa371 as build

build.CODE = 332
build.VERSION = "0.9.165"
build.APK = build.ROOT / "Release" / "RuStore" / "Builds" / "GoldenHeart_0.9.165_332.apk"
build.REPORT = build.ROOT / "Verification" / "Evidence" / "GoldenHeart" / "Review374"

if __name__ == "__main__":
    raise SystemExit(build.main())
