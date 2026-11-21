"""Read-only APK composition and lossless-UI candidate inventory."""
import json
import sys
import zipfile
from collections import defaultdict
from pathlib import Path

root = Path(__file__).resolve().parents[3]
apk = Path(sys.argv[1])
inventory = json.loads(Path(sys.argv[2]).read_text(encoding="utf-8-sig"))
registry = json.loads((root / "Unity/Assets/HeartOfTheRain/App/UIClarity/Editor/UIClarityRegistry.json").read_text(encoding="utf-8-sig"))
by_guid = {item["guid"]: item for item in registry["assets"]}
groups = defaultdict(lambda: [0, 0])
with zipfile.ZipFile(apk) as archive:
    for item in archive.infolist():
        name = item.filename
        if name.startswith("assets/bin/Data/"):
            group = "Unity data"
        elif name.startswith("lib/"):
            group = "Native libraries"
        elif name.startswith("assets/"):
            group = "Other assets"
        elif name.startswith("res/"):
            group = "Android resources"
        else:
            group = "Other APK entries"
        groups[group][0] += item.compress_size
        groups[group][1] += item.file_size
assets = inventory["assetFiles"]
textures = [x for x in assets if x.get("asset", "").lower().endswith(".png")]
guarded = [dict(x, policy=by_guid[x["guid"]]["policy"]) for x in textures if x["guid"] in by_guid]
eligible = [x for x in guarded if x["policy"] == "Filtered artwork" and x["compressedBytes"] >= 750_000]
report = {
    "apkBytes": apk.stat().st_size,
    "groups": [{"group": key, "compressedBytes": value[0], "rawBytes": value[1]} for key, value in sorted(groups.items(), key=lambda kv: -kv[1][0])],
    "mappedPngCount": len(textures),
    "mappedPngCompressedBytes": sum(x["compressedBytes"] for x in textures),
    "guardedPngCount": len(guarded),
    "guardedPngCompressedBytes": sum(x["compressedBytes"] for x in guarded),
    "filteredArtworkCandidates": sorted(eligible, key=lambda x: -x["compressedBytes"]),
}
print(json.dumps(report, ensure_ascii=False, indent=2))
