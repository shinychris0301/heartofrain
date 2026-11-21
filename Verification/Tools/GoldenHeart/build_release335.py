"""Signed Android review build for connected Rankings bars and chat-first Teams."""
import build_full_qa371 as build

build.CODE = 335
build.VERSION = "0.9.168"
build.APK = build.ROOT / "Release" / "RuStore" / "Builds" / "GoldenHeart_0.9.168_335.apk"
build.REPORT = build.ROOT / "Verification" / "Evidence" / "GoldenHeart" / "Review377"

if __name__ == "__main__":
    raise SystemExit(build.main())
