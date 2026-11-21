"""Fail closed when a signed release client cannot resolve the proposed catalog.

This checks the source snapshot used for the signed APK, including only level
archives named by its VersionedLevel117 resolver. It does not change the APK,
VPS, player profiles, or release snapshot.
"""

import hashlib
import json
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[3]
CATALOG = ROOT / "Verification/Campaign/Current293/ServerLevelCatalog.DRAFT.json"
SNAPSHOT = ROOT / ".verification-cache/Live293/Game/Assets/HeartOfTheRain"
CURRENT = ROOT
APK = ROOT / "Release/RuStore/Builds/HeartOfTheRain_DirectLive313.apk"
REPORT = ROOT / "Verification/Evidence/Review297/CompatibilityGate.json"
EXPECTED_CATALOG_SHA = "7def805b5c9d393d2d96fc1ce78af2d6a88640cff29cd090b3a25a3cbf93c086"
EXPECTED_APK_SHA = "188e8af7b41092ede2561c81b9471642746ee7d0792a6e1b8bfb232459b18349"


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def available_level_hashes(snapshot, level):
    result = set()
    active = snapshot / f"M47/Data/Levels/C01_L{level:03}.json"
    if active.is_file():
        result.add(sha(active))
    resolver = snapshot / "App/Profile/Runtime/VersionedLevel117.cs"
    code = resolver.read_text(encoding="utf-8-sig")
    prefixes = set(re.findall(r'HOTR_LegacyLevels[0-9]+', code))
    for prefix in prefixes:
        archived = snapshot / "Resources" / prefix / f"C01_L{level:03}.json"
        if archived.is_file():
            result.add(sha(archived))
    return result


def evaluate(catalog, snapshot, apk):
    if sha(catalog) != EXPECTED_CATALOG_SHA or sha(apk) != EXPECTED_APK_SHA:
        raise RuntimeError("pinned_catalog_or_signed_apk_changed")
    document = json.loads(catalog.read_text(encoding="utf-8-sig"))
    rows = document["levels"]
    if [row["level"] for row in rows] != list(range(1, 51)):
        raise RuntimeError("candidate_level_sequence_invalid")
    current_mismatch = [row["level"] for row in rows
                        if not (CURRENT / row["source"]).is_file()
                        or sha(CURRENT / row["source"]) != row["sourceSHA256"]]
    if current_mismatch:
        raise RuntimeError("candidate_not_integrated_in_current_unity_source")
    unresolved = [row["level"] for row in rows
                  if row["sourceSHA256"] not in available_level_hashes(snapshot, row["level"])]
    return {"status": "PASS_CLIENT_CATALOG_COMPATIBLE" if not unresolved
            else "BLOCKED_CLIENT_CATALOG_MISMATCH",
            "candidateCatalogSHA256": EXPECTED_CATALOG_SHA,
            "signedApkSHA256": EXPECTED_APK_SHA,
            "signedVersionCode": 313,
            "currentUnityCatalogMatches": 50,
            "resolvableLevels": 50 - len(unresolved),
            "unresolvableLevels": unresolved,
            "liveCutoverPermitted": not unresolved}


def main():
    result = evaluate(CATALOG, SNAPSHOT, APK)
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result, sort_keys=True))
    if not result["liveCutoverPermitted"]:
        raise SystemExit(2)


if __name__ == "__main__":
    main()
