"""Inventory regenerable closed-build object paths without removing any file."""
import datetime
import hashlib
import json
import re
import stat
import subprocess
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
WORK = Path("E:/HOTR_BuildTemp/ChapterTwo20261123")
BUILDS = ("Build056A", "Build056B", "Build056C", "Build056D", "Build056E", "Build057A")
CACHE = Path("GeneratedGradle/unityLibrary/build/il2cpp_arm64-v8a_Release/il2cpp_cache")
OUTPUT = Path(__file__).with_name("DiskReclaimInventory.json")
EVIDENCE_GLOBS = ("*.json", "*.md", "*.txt", "*.log", "*.ps1", "*.py", "*.csv", "*.jsonl", "*.xml", "*.yml")
PATH_PATTERN = re.compile(r"e:/hotr_buildtemp/chaptertwo20261123/build[0-9a-z]+/generatedgradle/unitylibrary/build/il2cpp_arm64-v8a_release/il2cpp_cache/[^\s\x22\x27,;]*?\.o(?:\.d)?(?=[\s\x22\x27,;]|$)", re.I)


def normalized(path):
    return re.sub(r"[/\\]+", "/", str(path).lower())


def search(pattern, *globs):
    process = subprocess.run(["rg", "-l", "--hidden", "--no-ignore", pattern, "Verification", "Codex_Handoff",
                              "-g", "!DiskReclaimInventory.json", *(flag for glob in globs for flag in ("-g", glob))],
                             cwd=ROOT, capture_output=True, text=True)
    if process.returncode > 1:
        raise RuntimeError(process.stderr)
    return process.stdout.splitlines()


def inventory():
    checked = set()
    def check_nonreparse(path):
        for part in (path, *path.parents):
            if part in checked:
                break
            if part.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                raise ValueError(f"Reparse point: {part}")
            checked.add(part)

    cache_roots = {build: WORK / build / CACHE for build in BUILDS}
    process_json = "Get-CimInstance Win32_Process | Select-Object Name,ProcessId,CommandLine | ConvertTo-Json -Compress"
    processes = json.loads(subprocess.check_output(["powershell.exe", "-NoProfile", "-Command", process_json], encoding="utf-8"))
    cache_refs = [(process["Name"], process["ProcessId"]) for process in processes if
                  any(normalized(cache) in normalized(process["CommandLine"] or "") for cache in cache_roots.values())]
    if cache_refs:
        raise ValueError(f"Candidate caches in use: {cache_refs}")
    engine_processes = [process["Name"] for process in processes if re.fullmatch(r"(Unity|il2cpp|clang|ninja|gradle)\.exe", process["Name"], re.I)
                        or (process["Name"].lower() in {"java.exe", "javaw.exe"} and "gradledaemon" in (process["CommandLine"] or "").lower())]

    candidates = {}
    outputs = []
    for build, cache in cache_roots.items():
        check_nonreparse(cache)
        if cache.resolve() != cache:
            raise ValueError(f"Cache root moved: {cache}")
        files = []
        for path in sorted(cache.rglob("*")):
            if path.suffix != ".o" and not path.name.endswith(".o.d"):
                continue
            check_nonreparse(path)
            status = path.lstat()
            if not stat.S_ISREG(status.st_mode) or not path.resolve().is_relative_to(cache):
                raise ValueError(f"Candidate is not an exact leaf under {cache}: {path}")
            record = {"path": str(path), "bytes": status.st_size, "frozenEvidenceReferences": []}
            files.append(record)
            candidates[normalized(path)] = record
        outputs.append({"build": build, "root": str(cache), "totalFiles": len(files),
                        "totalBytes": sum(row["bytes"] for row in files), "files": files})

    indexes = sorted((ROOT / "Verification").glob("**/GeneratedGradleInputs.json"))
    for index in indexes:
        document = json.loads(index.read_text(encoding="utf-8-sig"))
        for row in document["files"]:
            path = normalized(Path(document["project"]) / row["path"])
            if path in candidates:
                raise ValueError(f"Indexed generated input: {index} {path}")

    texts = search(r"(?i)il2cpp_arm64-v8a_Release[/\\]+il2cpp_cache", *EVIDENCE_GLOBS)
    direct = []
    for relative in texts:
        source = (ROOT / relative).read_bytes()
        paths = set(PATH_PATTERN.findall(normalized(source.decode("utf-8-sig", errors="replace"))))
        matched = paths.intersection(candidates)
        for path in matched:
            candidates[path]["frozenEvidenceReferences"].append(relative)
        direct.append({"path": relative, "sha256": hashlib.sha256(source).hexdigest(), "candidateLeavesMentioned": len(matched)})
    other_object_receipts = search(r'(?i)"(?:path|archive)"\s*:\s*"[^"\r\n]+\.o(?:\.d)?"', "*.json")
    for relative in other_object_receipts:
        body = normalized((ROOT / relative).read_text(encoding="utf-8-sig"))
        if any(normalized(cache) in body for cache in cache_roots.values()):
            raise ValueError(f"Candidate cache root named in object-receipt rows: {relative}")

    unreferenced = [row for row in candidates.values() if not row["frozenEvidenceReferences"]]
    result = {
        "status": "READ_ONLY_CANDIDATE_INVENTORY_NO_DELETION",
        "scope": "Exact compiler-object leaves from six closed Build056/057A generated projects. Historical command mentions are distinguished from generated input or preserved archive bindings. No APK, metadata, or directory is eligible under this inventory.",
        "examinedAt": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "checks": {"allLeafAndAncestorNonReparse": True, "allLeavesResolveUnderNamedRoots": True,
                   "generatedInputIndexesCompared": [str(path.relative_to(ROOT)) for path in indexes],
                   "generatedInputIndexLeafReferences": 0, "otherObjectReceiptsCompared": other_object_receipts,
                   "historicalCompilerLogsCompared": direct, "activeExactCacheReferences": cache_refs,
                   "runningCompilerGradleNames": engine_processes},
        "totalFiles": len(candidates), "totalBytes": sum(row["bytes"] for row in candidates.values()),
        "noFrozenEvidenceReferenceFiles": len(unreferenced),
        "noFrozenEvidenceReferenceBytes": sum(row["bytes"] for row in unreferenced),
        "roots": outputs,
    }
    if OUTPUT.exists():
        raise FileExistsError(OUTPUT)
    OUTPUT.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(result["totalFiles"], result["totalBytes"], result["noFrozenEvidenceReferenceFiles"],
          result["noFrozenEvidenceReferenceBytes"], hashlib.sha256(OUTPUT.read_bytes()).hexdigest())


if __name__ == "__main__":
    inventory()
