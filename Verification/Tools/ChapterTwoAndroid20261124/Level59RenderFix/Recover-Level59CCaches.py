"""Validated byte-and-date transparent compression of project-generated Unity caches."""
import argparse
import importlib.util
import json
import os
from pathlib import Path
import re
import stat
import subprocess

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("storage", HERE.parent / "Level59/Level59Storage.py")
storage = importlib.util.module_from_spec(spec)
spec.loader.exec_module(storage)
CACHE = storage.BASE / "Game/Library"
QA = Path("E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Library")
GENERATED_FOLDERS = {
    "older": (
        (QA / "Artifacts", "artifacts"),
        (QA / "PlayerDataCache", "player"),
        (QA / "BurstCache", "burst"),
        (Path("E:/HOTR_EV/Unity/Library/Artifacts"), "artifacts"),
    ),
    "isolated": (
        (CACHE / "Bee/artifacts/Android", "objects"),
        (CACHE / "Artifacts", "artifacts"),
        (CACHE / "PlayerDataCache", "player"),
    ),
}
INVENTORY = HERE / "ApprovedCacheStorageInventory.json"
SOURCE_SUFFIXES = {".apk", ".aab", ".cs", ".cpp", ".c", ".h", ".shader", ".compute", ".keystore", ".jks", ".meta"}


def qualified(path, root, kind):
    if not path.is_relative_to(root) or path.suffix.lower() in SOURCE_SUFFIXES:
        return False
    if kind == "objects":
        return path.suffix.lower() in {".o", ".so"} or path.name.lower().endswith(".o.d")
    return path.suffix.lower() not in {".txt", ".xml", ".log", ".json", ".md"}


def check(path, root, kind):
    if not qualified(path, root, kind):
        raise ValueError(f"Outside the exact scoped cache: {path}")
    storage.validate_ancestry(path)
    status = path.lstat()
    if status.st_nlink != 1 or not stat.S_ISREG(status.st_mode):
        raise ValueError(f"Not an exact single-link regular cache file: {path}")
    return status


def check_engines():
    query = "Get-CimInstance Win32_Process | Select-Object Name,ProcessId,CommandLine | ConvertTo-Json -Compress"
    current = subprocess.check_output(["powershell.exe", "-NoProfile", "-Command", query], encoding="utf-8")
    active = []
    for p in json.loads(current):
        name = p["Name"]
        args = p["CommandLine"] or ""
        if re.fullmatch(r"(Unity|clang|il2cpp|bee_backend|gradle)\.exe", name, re.I) or (
            name.lower() in {"java.exe", "javaw.exe"} and "org.gradle" in args.lower()
        ):
            active.append((name, p["ProcessId"]))
    if active:
        raise RuntimeError(f"An Editor or compiler is active: {active}")


def inventory():
    roots = [root for folders in GENERATED_FOLDERS.values() for root, _ in folders]
    storage.no_active_cache_owners(roots)
    rows = {}
    counts = {}
    for tier, folders in GENERATED_FOLDERS.items():
        for root, kind in folders:
            storage.validate_ancestry(root)
            totals = {"files":0, "bytes":0}
            for parent, dirs, files in os.walk(root, followlinks=False):
                base = Path(parent)
                dirs[:] = sorted(d for d in dirs if not (base/d).lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)
                for n in sorted(files):
                    path = base / n
                    if not qualified(path, root, kind):
                        continue
                    status = path.lstat()
                    if status.st_size < 65536 or status.st_nlink != 1 or status.st_file_attributes & (
                        stat.FILE_ATTRIBUTE_REPARSE_POINT | stat.FILE_ATTRIBUTE_COMPRESSED
                    ):
                        continue
                    check(path, root, kind)
                    rows[path] = {"tier":tier,"root":str(root),"kind":kind,"path":str(path),"bytes":status.st_size,
                                  "lastWriteNS":str(status.st_mtime_ns),"creationNS":str(status.st_birthtime_ns),
                                  "allocation":storage.allocation(path)}
                    totals["files"] += 1
                    totals["bytes"] += status.st_size
            counts[str(root)] = totals
    indexes = 0
    scope = storage.ROOT / "Verification/Campaign/Chapter2Draft"
    for path in sorted(scope.glob("**/GeneratedGradleInputs.json")):
        packet = json.loads(path.read_text(encoding="utf-8-sig"))
        project = Path(packet["project"])
        if any(project / entry["path"] in rows for entry in packet["files"]):
            raise ValueError(f"An approved package input overlaps a candidate: {path}")
        indexes += 1
    packet = {"status":"READ_ONLY_VERIFIED_PROJECT_CACHE_INVENTORY","utc":storage.utc(),
              "scope":"Generated closed 371 and HOTR_EV caches and inactive Unity6 isolated Game caches only; excludes source, packages, APK, links.",
              "generatedIndexesCompared":indexes,"counts":counts,
              "files":[r for _,r in sorted(rows.items())]}
    with INVENTORY.open("x", encoding="utf-8") as dst:
        json.dump(packet,dst,indent=2)
        dst.write("\n")
    print(json.dumps({"sha256":storage.content_sha(INVENTORY),"files":len(rows),"roots":counts}))


def stat_matches(old, new):
    return (str(new.st_mtime_ns)==old["lastWriteNS"] and str(new.st_birthtime_ns)==old["creationNS"] and
            new.st_size==old["bytes"])


def compact(tier, digest):
    if storage.content_sha(INVENTORY)!=digest:
        raise ValueError("Exact reviewed cache list changed")
    folder_map={str(root):kind for root,kind in GENERATED_FOLDERS[tier]}
    storage.no_active_cache_owners(folder_map)
    if tier=="isolated":
        check_engines()
    approved=[r for r in json.loads(INVENTORY.read_bytes())["files"] if r["tier"]==tier]
    receipt=HERE/f"ApprovedCacheStorageCompact_{tier}.jsonl"
    exe=str(Path(storage.system_directory.value)/"compact.exe")
    total=0
    with receipt.open("x",encoding="utf-8") as out:
        for offset in range(0,len(approved),16):
            batch=[]
            for row in approved[offset:offset+16]:
                path=Path(row["path"])
                root=row["root"]
                kind=folder_map[root]
                status=check(path,Path(root),kind)
                if not stat_matches(row,status) or (status.st_file_attributes&stat.FILE_ATTRIBUTE_COMPRESSED):
                    raise ValueError(f"Candidate changed before action: {path}")
                batch.append((row,path,storage.content_sha(path),storage.allocation(path)))
            done=subprocess.run([exe,"/C","/I","/Q",*(str(path) for _,path,_,_ in batch)],capture_output=True,text=True)
            if done.returncode:
                raise RuntimeError(f"compact failed: {done.stderr}")
            for row,path,before,used in batch:
                status=check(path,Path(row["root"]),folder_map[row["root"]])
                after=storage.content_sha(path)
                allocation=storage.allocation(path)
                good=before==after and stat_matches(row,status) and bool(status.st_file_attributes&stat.FILE_ATTRIBUTE_COMPRESSED)
                out.write(json.dumps({**row,"shaBefore":before,"shaAfter":after,"allocatedBefore":used,
                                     "allocatedAfter":allocation,"bytesAndDatesPreserved":good})+"\n")
                out.flush()
                if not good:
                    raise ValueError(f"Exact byte/date check failed: {path}")
                total+=used-allocation
            if offset%128==0 or offset+16>=len(approved):
                print(f"{tier}: {min(offset+16,len(approved))}/{len(approved)} verified; {total} bytes saved",flush=True)
    print(json.dumps({"status":"PASS_CACHE_BYTES_DATES_PRESERVED","files":len(approved),"savedBytes":total,
                      "receiptSHA256":storage.content_sha(receipt)}))


def main():
    parser=argparse.ArgumentParser()
    parts=parser.add_subparsers(dest="op",required=True)
    parts.add_parser("inventory")
    action=parts.add_parser("compact")
    action.add_argument("--tier",choices=GENERATED_FOLDERS,required=True)
    action.add_argument("--inventory-sha256",required=True)
    args=parser.parse_args()
    inventory() if args.op=="inventory" else compact(args.tier,args.inventory_sha256)


if __name__=="__main__":
    main()
