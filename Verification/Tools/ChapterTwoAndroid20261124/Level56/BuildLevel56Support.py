"""Clone-only SHA256 and raw Android-tool preference support for Level56 QA."""
import base64
import hashlib
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

TOOL_KEYS = re.compile(r"^(SdkUseEmbedded|NdkUseEmbedded|JdkUseEmbedded|GradleUseEmbedded|AndroidSdkRoot|AndroidNdkRoot[A-Za-z0-9]*|Jdk11Path|Jdk17Path|JdkPath|GradlePath)(_h|$)")


def write(path, value):
    Path(path).write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")


def tool_values(key):
    import winreg
    names = {winreg.REG_BINARY: "Binary", winreg.REG_DWORD: "DWord", winreg.REG_SZ: "String", winreg.REG_EXPAND_SZ: "ExpandString", winreg.REG_MULTI_SZ: "MultiString", winreg.REG_QWORD: "QWord"}
    values = []
    index = 0
    while True:
        try:
            name, value, kind = winreg.EnumValue(key, index)
        except OSError:
            break
        index += 1
        if TOOL_KEYS.match(name):
            values.append({"name": name, "kind": names[kind], "value": base64.b64encode(value).decode("ascii") if kind == winreg.REG_BINARY else value})
    return sorted(values, key=lambda entry: entry["name"])


def main():
    operation = sys.argv[1]
    if operation == "manifest":
        source, target, output = map(Path, sys.argv[2:5])
        paths = subprocess.check_output(["rg", "--files", "-uu", str(source)], text=True).splitlines()
        files = []
        for index, name in enumerate(sorted(paths), 1):
            path = Path(name)
            relative = path.relative_to(source)
            with path.open("rb") as stream:
                original = hashlib.file_digest(stream, "sha256").hexdigest()
            with (target / relative).open("rb") as stream:
                copied = hashlib.file_digest(stream, "sha256").hexdigest()
            if original != copied:
                raise RuntimeError(f"Canonical/clone mismatch: {relative}")
            files.append({"path": "Assets/" + relative.as_posix(), "sha256": original})
            if index % 2000 == 0:
                print(f"Verified source/clone hashes: {index}/{len(paths)}", flush=True)
        write(output, {"status": "PASS_CANONICAL_SOURCE_SYNC", "canonicalProject": str(source.parent), "canonicalEngine": "2022.3.62f3", "buildProject": str(target.parent), "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 56, "files": files})
        print(f"Verified canonical/clone SHA256 equality for {len(files)} asset/meta files.", flush=True)
    elif operation == "revision-sync":
        source, target, baseline, output = map(Path, sys.argv[2:6])
        if target.resolve() != Path(r"E:\HOTR_BuildTemp\ChapterTwo20261123\Game\Assets").resolve():
            raise RuntimeError("Unexpected isolated revision-sync target")
        previous = json.loads(baseline.read_text(encoding="utf-8-sig"))
        old = {entry["path"]: entry["sha256"] for entry in previous["files"]}
        paths = subprocess.check_output(["rg", "--files", "-uu", str(source)], text=True).splitlines()
        current, copied, retained = [], [], 0
        for name in sorted(paths):
            path = Path(name)
            relative = path.relative_to(source)
            key = "Assets/" + relative.as_posix()
            original = hashlib.sha256(path.read_bytes()).hexdigest()
            destination = target / relative
            current.append({"path": key, "sha256": original})
            # Unity6 has legitimately amended imported metadata. Preserve that
            # metadata when the canonical meta did not change; GUID is checked.
            if path.suffix == ".meta" and old.get(key) == original and destination.exists():
                guid = re.search(rb"(?m)^guid: ([a-f0-9]{32})", path.read_bytes())
                projected = re.search(rb"(?m)^guid: ([a-f0-9]{32})", destination.read_bytes())
                if guid and (not projected or guid.group(1) != projected.group(1)):
                    raise RuntimeError(f"Projected asset GUID differs: {key}")
                retained += 1
                continue
            if not destination.exists() or hashlib.sha256(destination.read_bytes()).hexdigest() != original:
                destination.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(path, destination)
                copied.append(key)
            if hashlib.sha256(destination.read_bytes()).hexdigest() != original:
                raise RuntimeError(f"Revision copy verification failed: {key}")
        missing = sorted(set(old) - {entry["path"] for entry in current})
        if missing:
            raise RuntimeError(f"Canonical deletions require explicit review; no clone deletion performed: {missing}")
        write(output, {"status": "PASS_CANONICAL_REVISION_SYNC", "canonicalProject": str(source.parent),
                       "canonicalEngine": "2022.3.62f3", "buildProject": str(target.parent),
                       "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 56,
                       "revision": "level56-emerald-flower-floor-v1", "files": current,
                       "copiedFiles": copied, "retainedImportedMetaFiles": retained,
                       "baselineManifest": str(baseline),
                       "baselineManifestSHA256": hashlib.sha256(baseline.read_bytes()).hexdigest()})
        print(f"Verified {len(current)} canonical assets; copied {len(copied)} changed/new files and retained {retained} imported metas.", flush=True)
    elif operation == "incremental":
        source, target, baseline, output = map(Path, sys.argv[2:6])
        previous = json.loads(baseline.read_text(encoding="utf-8-sig"))
        checked = 0
        for entry in previous["files"]:
            if entry["path"].endswith(".meta"):
                continue
            relative = Path(entry["path"]).relative_to("Assets")
            for path in (source / relative, target / relative):
                with path.open("rb") as stream:
                    if hashlib.file_digest(stream, "sha256").hexdigest() != entry["sha256"]:
                        raise RuntimeError(f"Frozen canonical/clone source changed: {path}")
            checked += 1
        previous.update(status="PASS_FROZEN_SOURCE_INCREMENTAL_CHECK", verifiedNonMetaFiles=checked,
                        reusedImportedMetadata=True, baselineManifest=str(baseline),
                        baselineManifestSHA256=hashlib.sha256(baseline.read_bytes()).hexdigest())
        write(output, previous)
        print(f"Verified {checked} frozen source/clone content files; retained Unity6-imported metadata and native cache.", flush=True)
    elif operation in ("snapshot-tools", "restore-tools"):
        import winreg
        snapshot = Path(sys.argv[2])
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Unity Technologies\Unity Editor 5.x", 0, winreg.KEY_READ | winreg.KEY_WRITE) as key:
            if operation == "snapshot-tools":
                write(snapshot, tool_values(key))
            else:
                expected = json.loads(snapshot.read_text(encoding="utf-8-sig"))
                kinds = {"Binary": winreg.REG_BINARY, "DWord": winreg.REG_DWORD, "String": winreg.REG_SZ, "ExpandString": winreg.REG_EXPAND_SZ, "MultiString": winreg.REG_MULTI_SZ, "QWord": winreg.REG_QWORD}
                names = {entry["name"] for entry in expected}
                for entry in tool_values(key):
                    if entry["name"] not in names:
                        winreg.DeleteValue(key, entry["name"])
                for entry in expected:
                    value = base64.b64decode(entry["value"]) if entry["kind"] == "Binary" else entry["value"]
                    winreg.SetValueEx(key, entry["name"], 0, kinds[entry["kind"]], value)
                actual = tool_values(key)
                if actual != sorted(expected, key=lambda entry: entry["name"]):
                    raise RuntimeError("Raw Android tool preference restoration mismatch")
                write(sys.argv[3], actual)
                print(f"Verified byte-identical restoration of {len(actual)} Android tool preferences.", flush=True)
    else:
        raise ValueError(operation)


if __name__ == "__main__":
    main()
