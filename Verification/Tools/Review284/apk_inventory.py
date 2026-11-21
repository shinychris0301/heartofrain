"""Read-only inventory of packaged Unity data, mapped to source asset GUIDs."""
import json
import re
import sys
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parents[3]
apk = Path(sys.argv[1])
source = Path(sys.argv[2])
guids = {}
for path in (source / "Assets").rglob("*.meta"):
    match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", path.read_text(encoding="utf-8", errors="replace"))
    if match:
        asset = path.with_suffix("")
        guids[match.group(1)] = {
            "asset": str(asset.relative_to(source)),
            "sourceBytes": asset.stat().st_size if asset.is_file() else 0,
        }
with zipfile.ZipFile(apk) as archive:
    items = archive.infolist()
    rows = []
    for item in items:
        name = item.filename.rsplit("/", 1)[-1]
        if re.fullmatch(r"[0-9a-f]{32}", name):
            rows.append({"guid": name, "bytes": item.file_size,
                         "compressedBytes": item.compress_size, **guids.get(name, {})})
    rows.sort(key=lambda row: row["compressedBytes"], reverse=True)
    report = {"apkBytes": apk.stat().st_size,
              "archiveBytes": sum(item.compress_size for item in items),
              "uncompressedBytes": sum(item.file_size for item in items),
              "mappedAssets": len([row for row in rows if "asset" in row]),
              "assetFiles": rows}
    print(json.dumps(report, indent=2))
