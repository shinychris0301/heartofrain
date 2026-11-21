"""Signed Android review build for Rankings, Teams, and Journey cards."""
import build_full_qa371 as build

build.CODE = 333
build.VERSION = "0.9.166"
build.APK = build.ROOT / "Release" / "RuStore" / "Builds" / "GoldenHeart_0.9.166_333.apk"
build.REPORT = build.ROOT / "Verification" / "Evidence" / "GoldenHeart" / "Review375"

if __name__ == "__main__":
    raise SystemExit(build.main())
