"""Publish only verified, complete sets of winning gestures from the current DLL."""
import hashlib
import json
from pathlib import Path
import sys
import zipfile

here = Path(__file__).resolve().parent
cache = here.parents[3] / ".verification-cache/SeekerReview/Routes"
summary = json.loads((here / "Summary.json").read_bytes())
runtime = summary["after"]
dest = cache / "Search-Current" / f"Verified-{runtime[:12]}"
primary = "--primary" in sys.argv
manifest = json.loads((dest / ("Primary.json" if primary else "Manifest.json")).read_bytes())
if manifest["runtime"] != runtime or manifest["missing"] or summary["qaError"]:
    raise RuntimeError("Need a verified, complete set and passing connected QA")
entries = {entry["sha256"]: entry for entry in manifest["levels"]}
files = sorted(dest.glob("Level???.json" if primary else "Level*.json"))
if len(entries) != len(files) or len(files) != (500 if primary else 1200):
    raise RuntimeError("Unexpected number of verified routes")

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def validate(file):
    row = entries[digest(file)]
    route = json.loads(file.read_bytes())
    for key in ("seed", "level", "budget"):
        if route[key] != row[key]:
            raise RuntimeError(file.name)
    return dict(row, actions=len(route["actions"]))

def totals(rows):
    rows = list(rows)
    return {key: sum(r[key] for r in rows) for key in ("actions", "turn", "pairs", "seekers")}

checked = {f.name: validate(f) for f in files}
archive = here / "VerifiedRoutes.zip"
with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as output:
    for f in files:
        output.writestr(f.name, f.read_bytes())
    output.writestr("Manifest.json", json.dumps(manifest, separators=(",",":")) + "\n")
with zipfile.ZipFile(archive) as z:
    if z.testzip() is not None:
        raise RuntimeError("Invalid archive")
    for filename, row in checked.items():
        if hashlib.sha256(z.read(filename)).hexdigest() != row["sha256"]:
            raise RuntimeError(filename)
repairs = dict(host="Managed .NET 10", runtime=runtime, sha256=digest(archive), runs=len(files),
    levels=len(set(row["level"] for row in checked.values())),
    primary=totals(row for filename, row in checked.items() if "-" not in filename),
    all=totals(checked.values()), level455=sorted((row for row in checked.values() if row["level"] == 455), key=lambda row:row["seed"]))
(here / "VerifiedSummary.json").write_text(json.dumps(repairs, indent=2)+"\n", encoding="utf-8")
print(repairs)
