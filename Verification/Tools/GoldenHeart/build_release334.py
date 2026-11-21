"""Signed Android review build with connected Rankings bars and chat-first Teams."""
import build_full_qa371 as build

build.CODE = 334
build.VERSION = "0.9.167"
build.APK = build.ROOT / "Release" / "RuStore" / "Builds" / "GoldenHeart_0.9.167_334.apk"
build.REPORT = build.ROOT / "Verification" / "Evidence" / "GoldenHeart" / "Review376"

if __name__ == "__main__":
    raise SystemExit(build.main())
