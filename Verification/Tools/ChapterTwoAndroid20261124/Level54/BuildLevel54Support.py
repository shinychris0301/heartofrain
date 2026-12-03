"""Clone-only SHA256 and raw Android-tool preference support for Level54 QA."""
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
        write(output, {"status": "PASS_CANONICAL_SOURCE_SYNC", "canonicalProject": str(source.parent), "canonicalEngine": "2022.3.62f3", "buildProject": str(target.parent), "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 54, "files": files})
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
                       "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 54,
                       "revision": "level54-turtles-lights-v1", "files": current,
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
            if fixture_set["version"] != 1 or fixture_set["level"] != 54 or fixture_set["definitionSHA256"] != definition_sha:
                raise RuntimeError("Native fixture set does not qualify the current authored Level54")
        corner_sets = [fixture_set for fixture_set in sets if fixture_set.get("status") == "PASS_NATIVE_CORNER_CLEARANCE_CONTRACTS"]
        case_sets = [fixture_set for fixture_set in sets if "cases" in fixture_set and fixture_set not in corner_sets]
        cabinet_sets = [fixture_set for fixture_set in sets if "contacts" in fixture_set]
        window_sets = [fixture_set for fixture_set in sets if "groups" in fixture_set and "cabinetCoverageSHA256" in fixture_set]
        if len(cabinet_sets) != 1:
            raise RuntimeError("One exact native CabinetCoverage packet is required")
        if len(window_sets) != 1:
            raise RuntimeError("One exact native CabinetRenderWindows packet is required")
        if len(corner_sets) != 1:
            raise RuntimeError("One exact native CornerClearance54 packet is required")
        cases = [case for fixture_set in case_sets for case in fixture_set["cases"] if "expectations" in case]
        if len({case["name"] for case in cases}) != len(cases):
            raise RuntimeError("Duplicate Turtle fixture names")
        by_name = {case["name"]: case for case in cases}
        corner_set = corner_sets[0]
        source_manifest = Path(__file__).resolve().parents[4] / "Verification/Campaign/Chapter2Draft/Level054DeviceReview/SourceManifest.json"
        if corner_set.get("sourceManifestSHA256") != hashlib.sha256(source_manifest.read_bytes()).hexdigest():
            raise RuntimeError("Corner-clearance packet does not bind the current frozen production source manifest")
        corner_fields = ("fixture","component","seed","actionIndex","before","after","phaseIndex","phasePrefix","phaseDuration","clockConvention","actorId","siblingActorId","primaryIncomingId","rawStepIndex","fromX","fromY","toX","toY","upperX","upperY","localStart","localEnd","globalStart","globalEnd","ownerTrackStart","motionLead","minimumClearance","compiledLegs","incomingBodies")
        flow_fields = ("id","family","color","power","spawned","rawStepIndex","rawSpawnStepIndex","ownerTrackStart","motionStart","motionEnd","compiledLegs")
        for expected in corner_set["cases"]:
            case = by_name.get(expected.get("fixture"))
            if not all(key in expected for key in corner_fields) or not case or bool(expected["component"]) != bool(case.get("component")) or expected["seed"] != case["route"]["seed"] or expected["clockConvention"] != "whole_turn":
                raise RuntimeError("Corner contract must bind the exact coherent case, original action and whole-turn source phase")
            if not 0 <= expected["actionIndex"] < len(case["route"]["actions"]):
                raise RuntimeError("Corner action index is outside its qualified route")
            action = case["route"]["actions"][expected["actionIndex"]]
            if expected["before"] != action["before"] or expected["after"] != action["after"] or expected["localEnd"] <= expected["localStart"] or abs(expected["minimumClearance"]-.60) > .00001 or len(expected["compiledLegs"]) != 2:
                raise RuntimeError("Corner action fingerprint/two-leg/dated clearance contract differs")
            if not expected["component"] and (expected["actorId"],expected["siblingActorId"],expected["primaryIncomingId"]) != (76,69,230):
                raise RuntimeError("Natural corner must retain the exact independently qualified Turtle/Turtle/regular body IDs")
            flows = expected["incomingBodies"]
            if len({flow["id"] for flow in flows}) != len(flows) or any(not all(key in flow for key in flow_fields) or not flow["compiledLegs"] or flow["rawStepIndex"] < 0 for flow in flows):
                raise RuntimeError("Corner incoming flow needs unique raw identity and exact compiled dated legs")
            if expected["primaryIncomingId"] and sum(flow["id"] == expected["primaryIncomingId"] for flow in flows) != 1:
                raise RuntimeError("A declared primary incoming body needs exactly one qualified flow")
        if len(corner_set["cases"]) != 4 or {e["fixture"] for e in corner_set["cases"]} != {"Natural_267271","CornerStandard","CornerMirrored","CornerMovingUpper"} or sum(not e["component"] for e in corner_set["cases"]) != 1:
            raise RuntimeError("Current corner qualification requires one natural and three labelled controls")
        for fixture_set in case_sets:
            for egg_case in fixture_set["cases"]:
                if "expectations" in egg_case: continue
                case = by_name.get(egg_case["name"])
                if "motionExpectations" in egg_case:
                    if not case or bool(egg_case.get("component")) != bool(case.get("component")) or case["route"] != egg_case["route"] or case.get("motionCoverageDeclared"):
                        raise RuntimeError("Existing-family motion coverage must bind one exact qualified route")
                    case["motionCoverageDeclared"] = True
                    case["motionExpectations"] = egg_case["motionExpectations"]
                    families = {expected.get("family") for expected in case["motionExpectations"]}
                    if families - {"millcart"}:
                        raise RuntimeError("This native Level54 scanner qualifies existing Turtle motion only")
                    case["motionFamily"] = "millcart"
                    for expected in case["motionExpectations"]:
                        required_motion = ("family","actionIndex","rawStepIndex","id","fromX","fromY","toX","toY","hpBefore","hpAfter","clockConvention","motionStart","motionEnd","motionLead","phaseIndex","phasePrefix","ownerTrackStart","compiledLegs")
                        if not all(key in expected for key in required_motion) or expected["clockConvention"] != "whole_turn" or not expected["compiledLegs"] or expected["motionEnd"] <= expected["motionStart"] or expected.get("allowEndpoint"):
                            raise RuntimeError("Exact existing-family raw/compiled dated leg fields are mandatory")
                    continue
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
            raise RuntimeError("Current54 requires explicit native egg declarations for all three natural routes")
        if sum(bool(case.get("motionCoverageDeclared")) and not case.get("component") for case in cases) != 3:
            raise RuntimeError("Current54 requires exact dated Turtle motion declarations for all three natural routes")
        cabinets = cabinet_sets[0]
        window_set = window_sets[0]
        cabinet_path = next(path for path, fixture_set in zip(bundles, sets) if fixture_set is cabinets)
        if window_set["cabinetCoverageSHA256"] != hashlib.sha256(cabinet_path.read_bytes()).hexdigest():
            raise RuntimeError("Render-window contact indices do not bind the exact immutable CabinetCoverage bytes")
        declared = [entry if isinstance(entry, str) else entry["name"] for entry in cabinets["declaredCases"]]
        if len(set(declared)) != len(declared) or set(declared) != set(by_name):
            raise RuntimeError("CabinetCoverage must explicitly declare every native case, including zero contacts")
        contacts = cabinets["contacts"]
        render_windows = window_set["groups"]
        if window_set.get("windows") != len(render_windows) or not render_windows:
            raise RuntimeError("Qualified cabinet window count differs")
        required = ("fixture", "seed", "actionIndex", "rawStepIndex", "id", "x", "y", "beforeHP", "afterHP", "beforeColor", "afterColor", "activation", "sourceKind", "localTime", "lightDelta", "opening", "retired", "phaseIndex", "phasePrefix", "sourceTrackStart", "contactGlobal", "sourceLead", "sourceHoldAt", "sourceHoldFor", "clockConvention")
        for expected in contacts:
            if not all(key in expected for key in required) or expected["clockConvention"] != "whole_turn":
                raise RuntimeError("Cabinet contact requires exact raw anchor/stage/source and whole-turn compiled clocks")
            case = by_name.get(expected["fixture"])
            if not case or expected["seed"] != case["route"]["seed"]:
                raise RuntimeError("Cabinet contact route/fixture identity differs")
        for case in cases:
            for expected in case.get("gapBirthExpectations") or []:
                required_birth = ("family","spawned","color","actionIndex","rawStepIndex","id","fromX","fromY","toX","toY","phaseIndex","phasePrefix","ownerTrackStart","motionLead","motionStart","motionEnd","compiledLegs","clockConvention","allowEndpoint","endpointPhaseIndex","endpointPhasePrefix","endpointClockAnchorPrefix","endpointStart","endpointEnd","endpointX","endpointY")
                if not all(key in expected for key in required_birth) or not expected["spawned"] or expected["family"] != "gem" or expected["clockConvention"] != "whole_turn" or not expected["compiledLegs"]:
                    raise RuntimeError("Top-born gap bodies need exact native identity/color/owner/dated-path fields")
                if expected["allowEndpoint"] and (expected["endpointPhaseIndex"] != -1 or expected["endpointX"] != expected["toX"] or expected["endpointY"] != expected["toY"] or expected["endpointStart"] <= expected["endpointPhasePrefix"] or abs(expected["endpointEnd"]-expected["endpointStart"]-.5) > .0002):
                    raise RuntimeError("Retained lower endpoints need an explicit same-action idle window and separate final-phase clock anchor")
            case["cabinetCoverageDeclared"] = True
            case["cabinetExpectations"] = [expected for expected in contacts if expected["fixture"] == case["name"]]
        for window in render_windows:
            window_fields = ("beforePhaseIndex","beforePhasePrefix","afterPhaseIndex","afterPhasePrefix","beforeWindowObservable","afterWindowObservable","beforeRequired","afterRequired","beforePreInputAllowed")
            if not all(key in window for key in window_fields):
                raise RuntimeError("Explicit source-versus-observation phases/required-state flags are mandatory")
            if window.get("clockConvention") != "whole_turn" or window["fixture"] not in by_name or window["seed"] != by_name[window["fixture"]]["route"]["seed"]:
                raise RuntimeError("Cabinet render window route/phase convention differs")
            if (window["beforeRequired"] and not window["beforePreInputAllowed"] and not window["beforeWindowObservable"]) or (window["afterRequired"] and not window["afterWindowObservable"]):
                raise RuntimeError("Required cabinet state lacks an explicit native observation opportunity")
            if (window["beforeWindowObservable"] and window["beforeEnd"] <= window["beforeStart"]) or (window["afterWindowObservable"] and window["afterEnd"] <= window["afterStart"]):
                raise RuntimeError("Observable cabinet before/final intervals must be positive")
            if any(index < 0 or index >= len(contacts) for index in window["contactIndices"]):
                raise RuntimeError("Cabinet window has an invalid contact index")
        for case in cases:
            for expected in case.get("expectations") or []:
                if not expected.get("actorId") or not expected.get("sourceId") or "fromX" not in expected or "toX" not in expected:
                    raise RuntimeError(f"Distinct native activation sourceId/endpoints required: {case['name']}")
            for expected in case.get("expectations") or []:
                if expected.get("clockConvention") != "whole_turn" or not all(name in expected for name in ("rollTrackStart","sourceTrackStart","sourceContactLocalTime","sourceContactGlobal")):
                    raise RuntimeError("Fresh whole-turn actor/source clock fields are mandatory for54")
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
            if case["route"]["level"] != 54:
                raise RuntimeError("Fixture route escaped Level54")
        write(output, {"version": 1, "level": 54, "definitionSHA256": definition_sha, "cases": cases,
                       "cabinetContacts": contacts, "cabinetCoverageDeclared": True,
                       "cabinetRenderWindows": render_windows, "cabinetWindowCoverageDeclared": True,
                       "cornerClearances": corner_set["cases"], "cornerCoverageDeclared": True,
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
