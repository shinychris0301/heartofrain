"""Clone-only SHA256 and raw Android-tool preference support for Level53 QA."""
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
        write(output, {"status": "PASS_CANONICAL_SOURCE_SYNC", "canonicalProject": str(source.parent), "canonicalEngine": "2022.3.62f3", "buildProject": str(target.parent), "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 53, "files": files})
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
                       "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 53,
                       "revision": "level53-turtles-terraces-v1", "files": current,
                       "copiedFiles": copied, "retainedImportedMetaFiles": retained,
                       "baselineManifest": str(baseline),
                       "baselineManifestSHA256": hashlib.sha256(baseline.read_bytes()).hexdigest()})
        print(f"Verified {len(current)} canonical assets; copied {len(copied)} changed/new files and retained {retained} imported metas.", flush=True)
    elif operation == "merge-fixtures":
        bundles = list(map(Path, sys.argv[2:-2]))
        definition, output = map(Path, sys.argv[-2:])
        definition_sha = hashlib.sha256(definition.read_bytes()).hexdigest()
        sets = [json.loads(p.read_text(encoding="utf-8-sig")) for p in bundles]
        for fixture_set in sets:
            if fixture_set["version"] != 1 or fixture_set["level"] != 53 or fixture_set["definitionSHA256"] != definition_sha:
                raise RuntimeError("Native fixture set does not qualify the current authored Level53")
        cases = [case for fixture_set in sets for case in fixture_set["cases"] if "expectations" in case]
        if len({case["name"] for case in cases}) != len(cases):
            raise RuntimeError("Duplicate Turtle fixture names")
        by_name = {case["name"]: case for case in cases}
        for fixture_set in sets:
            for egg_case in fixture_set["cases"]:
                if "expectations" in egg_case: continue
                case = by_name.get(egg_case["name"])
                if not case or bool(egg_case.get("component")) != bool(case.get("component")) or case["route"] != egg_case["route"] or "eggExpectations" not in egg_case or case.get("eggCoverageDeclared"):
                    raise RuntimeError("Egg coverage must bind one existing exact natural route")
                case["eggCoverageDeclared"] = True
                case["eggExpectations"] = egg_case["eggExpectations"]
                for expected in case["eggExpectations"]:
                    if not all(key in expected for key in ("actionIndex","rawStepIndex","id","fromX","fromY","toX","toY","hpBefore","hpAfter","clockConvention","motionStart","motionEnd","motionLead","phaseIndex","phasePrefix","ownerTrackStart","compiledLegs")) or expected["hpBefore"] != 1 or expected["hpAfter"] != 1:
                        raise RuntimeError("Exact native HP1 existing-egg raw/compiled leg fields are mandatory")
                    if expected["clockConvention"] != "whole_turn" or not expected["compiledLegs"] or expected["motionEnd"] <= expected["motionStart"]:
                        raise RuntimeError("Fresh explicitly dated native egg leg clocks are mandatory")
        if sum(bool(case.get("eggCoverageDeclared")) and not case.get("component") for case in cases) != 3:
            raise RuntimeError("Current53 requires explicit native egg declarations for all three natural routes")
        for case in cases:
            for expected in case.get("expectations") or []:
                if not expected.get("actorId") or not expected.get("sourceId") or "fromX" not in expected or "toX" not in expected:
                    raise RuntimeError(f"Distinct native activation sourceId/endpoints required: {case['name']}")
            for expected in case.get("expectations") or []:
                if expected.get("clockConvention") != "whole_turn" or not all(name in expected for name in ("rollTrackStart","sourceTrackStart","sourceContactLocalTime","sourceContactGlobal")):
                    raise RuntimeError("Fresh whole-turn actor/source clock fields are mandatory for52")
            if case.get("caseType") == "chronology":
                if not case.get("component") or not case.get("chronologyExpectations"):
                    raise RuntimeError("Explicit labelled chronology component required")
                for expected in case["chronologyExpectations"]:
                    if not expected.get("firstSourceId") or not expected.get("secondSourceId"):
                        raise RuntimeError("Engine-owned first/second power activation IDs required")
            if case.get("caseType") in ("power_item", "one_cell") or case.get("itemExpectations"):
                if not case.get("component") or not case.get("itemExpectations") or not case.get("expectations"):
                    raise RuntimeError("Explicit labelled power-item component/contact/Turtle expectations required")
                for expected in case["itemExpectations"]:
                    if not expected.get("rollSourceId") or not expected.get("triggerSourceId") or not expected.get("itemId"):
                        raise RuntimeError("Exact original item and engine-owned roll/power source IDs required")
                    if "sourceHoldAt" not in expected or "sourceHoldFor" not in expected:
                        raise RuntimeError("Fresh native-qualified source hold metadata is mandatory; absent fields are not qualified zeros")
                    if expected.get("clockConvention") != "whole_turn":
                        raise RuntimeError("Fresh whole_turn item clock convention is mandatory; phase-relative exports cannot qualify the probe")
                checkpoint = case.get("initialCheckpointJson")
                if checkpoint and hashlib.sha256(checkpoint.encode("utf-8")).hexdigest() != case.get("initialCheckpointSHA256"):
                    raise RuntimeError(f"Component initial checkpoint hash mismatch: {case['name']}")
            checkpoint = case.get("initialCheckpointJson")
            if checkpoint and (not case.get("component") or hashlib.sha256(checkpoint.encode("utf-8")).hexdigest() != case.get("initialCheckpointSHA256")):
                raise RuntimeError("Only SHA-qualified labelled component checkpoints are accepted")
            if case.get("component"):
                if hashlib.sha256(case["definitionJson"].encode("utf-8")).hexdigest() != case["definitionSHA256"]:
                    raise RuntimeError(f"Component raw definition hash mismatch: {case['name']}")
            if case["route"]["level"] != 53:
                raise RuntimeError("Fixture route escaped Level53")
        write(output, {"version": 1, "level": 53, "definitionSHA256": definition_sha, "cases": cases,
                       "sources": [{"path": str(p), "sha256": hashlib.sha256(p.read_bytes()).hexdigest()}
                                   for p in bundles]})
        print(f"Merged {len(cases)} current native-qualified natural/component fixtures.", flush=True)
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
