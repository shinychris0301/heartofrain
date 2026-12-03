"""Clone-only SHA256 and raw Android-tool preference support for Level55 QA."""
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
        write(output, {"status": "PASS_CANONICAL_SOURCE_SYNC", "canonicalProject": str(source.parent), "canonicalEngine": "2022.3.62f3", "buildProject": str(target.parent), "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 55, "files": files})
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
                       "buildProjectionEngine": "6000.3.27f1", "allowedLevel": 55,
                       "revision": "level55-vault-turtles-v1", "files": current,
                       "copiedFiles": copied, "retainedImportedMetaFiles": retained,
                       "baselineManifest": str(baseline),
                       "baselineManifestSHA256": hashlib.sha256(baseline.read_bytes()).hexdigest()})
        print(f"Verified {len(current)} canonical assets; copied {len(copied)} changed/new files and retained {retained} imported metas.", flush=True)
    elif operation == "merge-fixtures":
        bundles=list(map(Path,sys.argv[2:-2]));definition,output=map(Path,sys.argv[-2:])
        authored=json.loads(definition.read_text(encoding="utf-8-sig"));definition_sha=hashlib.sha256(definition.read_bytes()).hexdigest()
        sets=[json.loads(p.read_text(encoding="utf-8-sig")) for p in bundles]
        for value in sets:
            if value.get("version")!=1 or value.get("level")!=55 or value.get("definitionSHA256")!=definition_sha:
                raise RuntimeError("Every native55 packet must bind the exact current definition")
        cases=[case for value in sets for case in value.get("cases",[]) if "expectations" in case]
        if not cases or len({c["name"] for c in cases})!=len(cases):raise RuntimeError("Unique native55 natural/component cases are required")
        by_name={c["name"]:c for c in cases}
        natural=[c for c in cases if not c.get("component")]
        if len(natural)!=3 or {c["route"]["seed"] for c in natural}!={authored["tileSeed"],*authored["retryOpeningSeeds"]}:raise RuntimeError("The authored55 route and both exact retry seeds must be native qualified")
        for c in cases:
            if c["route"]["level"]!=55 or not c["route"].get("actions"):raise RuntimeError("Each case must use actual55 commands")
            if c.get("component"):
                if hashlib.sha256(c["definitionJson"].encode()).hexdigest()!=c["definitionSHA256"]:raise RuntimeError("Component definition byte hash changed")
                cp=c.get("initialCheckpointJson")
                if cp and hashlib.sha256(cp.encode()).hexdigest()!=c.get("initialCheckpointSHA256"):raise RuntimeError("Component checkpoint byte hash changed")
            for e in c["expectations"]:
                required=("actorId","sourceId","sourceKind","clockConvention","rollTrackStart","sourceTrackStart","sourceContactLocalTime","sourceContactGlobal","sourceActorScope","sourceActorCreatedIndex","sourceVaultRootId","sourceVaultRemovalIndex","sourceActorCreationTime")
                if not all(k in e for k in required) or e["clockConvention"]!="whole_turn" or e["actorId"]<=0:raise RuntimeError("Each actor/full-contact identity and four whole-turn clocks are mandatory")
                if e["sourceActorScope"]=="before":
                    if e["sourceActorCreatedIndex"]!=-1 or e["sourceVaultRootId"]!=0 or e["sourceVaultRemovalIndex"]!=-1 or abs(e["sourceActorCreationTime"])>.0002:raise RuntimeError("Before-snapshot actors cannot carry fabricated reveal provenance")
                elif e["sourceActorScope"]=="same_match_vault_created":
                    if e["sourceKind"]!="match" or e["sourceActorCreatedIndex"]<0 or e["sourceVaultRootId"]<=0 or e["sourceVaultRemovalIndex"]<0 or e["sourceActorCreationTime"]>e["sourceContactLocalTime"]+.0002:raise RuntimeError("Created actor scope requires its exact same-match Safe retirement provenance")
                else:raise RuntimeError("Unknown actor snapshot scope")
            for e in c.get("itemExpectations",[]):
                required=("itemId","actorId","rollSourceId","triggerSourceId","clockConvention","sourceHoldAt","sourceHoldFor")
                if not all(k in e for k in required) or e["clockConvention"]!="whole_turn":raise RuntimeError("Native55 item identity/queue/held-source metadata is incomplete")
        vaults=[v for v in sets if "contacts" in v and "reveals" in v]
        windows=[v for v in sets if "windows" in v and "vaultCoverageSHA256" in v]
        ownerships=[v for v in sets if any("itemOwnershipExpectations" in c for c in v.get("cases",[]))]
        if len(vaults)!=1 or len(windows)!=1 or len(ownerships)!=1:raise RuntimeError("One final nativeVaultCoverage, VaultRenderWindows and ItemOwnershipCoverage packet is required; provisional packets cannot build")
        vault=vaults[0];window=windows[0];vault_path=next(p for p,v in zip(bundles,sets) if v is vault)
        if window["vaultCoverageSHA256"]!=hashlib.sha256(vault_path.read_bytes()).hexdigest():raise RuntimeError("Vault windows do not bind exact immutable contact bytes")
        declared=[e if isinstance(e,str) else e["name"] for e in vault.get("declaredCases",[])]
        if len(declared)!=len(set(declared)) or set(declared)!=set(by_name):raise RuntimeError("Every55case must explicitly declare vault contacts/reveals including zero")
        def require_fields(e,fields,scope):
            if not all(k in e for k in fields) or e.get("clockConvention")!="whole_turn":raise RuntimeError(scope+" has missing explicit native fields or clock convention")
        source_fields=("fixture","seed","actionIndex","rawStepIndex","rootId","phaseIndex","phasePrefix","sourceTrackStart","sourceLead","sourceHoldAt","sourceHoldFor","contactGlobal","clockConvention")
        for e in vault["contacts"]:require_fields(e,source_fields+("rawDamageIndex","x","y","beforeHP","afterHP","beforeColor","afterColor","activation","sourceKind","localTime","phaseChanged","opened"),"Vault credit")
        for e in vault["reveals"]:require_fields(e,source_fields+("createdIds","actorIds","createdPayload","localTime"),"Vault reveal")
        for e in vault.get("noHits",[]):require_fields(e,source_fields+("hp","color","matchedColor","sourceKind"),"Vault no-hit")
        bound_contacts=[];bound_no_hits=[];window_keys=[]
        for w in window["windows"]:
            require_fields(w,("fixture","seed","actionIndex","rootId","x","y","beforeHP","beforeColor","afterHP","afterColor","contactIndices","sourcePhaseIndices","noHitIndex","beforePreInputAllowed","requiredBefore","requiredAfter","beforeObservationIdle","afterObservationIdle","beforeObservationPhaseIndex","afterObservationPhaseIndex","beforeObservationPhasePrefix","beforeStart","beforeEnd","afterObservationPhasePrefix","afterClockAnchorPrefix","afterStart","afterEnd","revealed","revealGlobal","doorDoneGlobal","clockConvention"),"Vault observation window")
            if w["fixture"] not in by_name or w["seed"]!=by_name[w["fixture"]]["route"]["seed"] or not 0<=w["actionIndex"]<len(by_name[w["fixture"]]["route"]["actions"]):raise RuntimeError("Vault window cannot borrow a different route/action")
            window_keys.append((w["fixture"],w["seed"],w["actionIndex"],w["rootId"]))
            for index in w["contactIndices"]:
                if not 0<=index<len(vault["contacts"]):raise RuntimeError("Vault window contact index is outside immutable source facts")
                e=vault["contacts"][index]
                if any(w[k]!=e[k] for k in ("fixture","seed","actionIndex","rootId")):raise RuntimeError("Vault window contact belongs to another case/action/root")
                bound_contacts.append(index)
            if w["noHitIndex"]>=0:
                index=w["noHitIndex"]
                if not 0<=index<len(vault.get("noHits",[])) or any(w[k]!=vault["noHits"][index][k] for k in ("fixture","seed","actionIndex","rootId")):raise RuntimeError("Vault no-hit window does not own its immutable source")
                bound_no_hits.append(index)
        if len(window_keys)!=len(set(window_keys)) or sorted(bound_contacts)!=list(range(len(vault["contacts"]))) or sorted(bound_no_hits)!=list(range(len(vault.get("noHits",[])))):raise RuntimeError("Each ordered credit/no-hit must belong to exactly one root/action window group")
        for c in cases:
            c["vaultCoverageDeclared"]=True
            c["vaultExpectations"]=[e for e in vault["contacts"] if e["fixture"]==c["name"]]
            c["vaultRevealExpectations"]=[e for e in vault["reveals"] if e["fixture"]==c["name"]]
            c["vaultNoHitExpectations"]=[e for e in vault.get("noHits",[]) if e["fixture"]==c["name"]]
            c.setdefault("eggExpectations",[]);c.setdefault("motionExpectations",[]);c.setdefault("itemExpectations",[])
        for packet in sets:
            for evidence in packet.get("cases",[]):
                if "expectations" in evidence:continue
                c=by_name.get(evidence.get("name"))
                if not c or evidence.get("route")!=c["route"] or bool(evidence.get("component"))!=bool(c.get("component")):raise RuntimeError("Evidence must bind its exact coherent55 route/case")
                for key,flag in (("eggExpectations","eggCoverageDeclared"),("motionExpectations","motionCoverageDeclared"),("itemOwnershipExpectations","itemOwnershipDeclared")):
                    if key not in evidence:continue
                    if c.get(flag):raise RuntimeError("Duplicate evidence declaration: "+key)
                    c[flag]=True;c[key]=evidence[key]
                    if key=="motionExpectations":c["motionFamily"]="millcart"
                    if key in ("eggExpectations","motionExpectations"):
                        for e in evidence[key]:
                            required=("family","actionIndex","rawStepIndex","id","fromX","fromY","toX","toY","phaseIndex","phasePrefix","ownerTrackStart","motionStart","motionEnd","motionLead","motionHoldAt","motionHoldFor","compiledLegs","clockConvention")
                            family="egg" if key=="eggExpectations" else "millcart"
                            if not all(k in e for k in required) or e["family"]!=family or e["clockConvention"]!="whole_turn" or not e["compiledLegs"] or e["motionEnd"]<=e["motionStart"]:raise RuntimeError("Exact same-ID family/raw/phase/dated leg ownership is required")
        for c in cases:
            if not c.get("eggCoverageDeclared") or not c.get("motionCoverageDeclared") or not c.get("itemOwnershipDeclared"):raise RuntimeError("Every case must explicitly declare its egg/Turtle/item lineage evidence, including zero")
            expected={(e["actionIndex"],e["itemId"]) for e in c["itemExpectations"]}
            observed={(e["actionIndex"],e["itemId"]) for e in c["itemOwnershipExpectations"]}
            if len(observed)!=len(c["itemOwnershipExpectations"]) or observed!=expected:raise RuntimeError("Item lineage must bind every consumed ID/action exactly once")
            for o in c["itemOwnershipExpectations"]:
                require_fields(o,("fixture","seed","actionIndex","itemId","itemKind","actorId","rollSourceId","powerSourceId","rollRawStepIndex","powerRawStepIndex","originMode","initialX","initialY","promotionActionIndex","promotionRawStepIndex","promotionCreatedIndex","creationX","creationY","creationPhaseIndex","creationPhasePrefix","creationTrackStart","creationLead","creationHoldAt","creationHoldFor","creationLocalTime","creationGlobal","worldLegs","preHandoffStaticPhaseIndex","preHandoffStaticPhasePrefix","preHandoffStaticStart","preHandoffStaticEnd","contactX","contactY","crossingGlobal","powerTrackStart","worldHandoffGlobal","alreadyQueued","clockConvention"),"Item lineage")
                if o["fixture"]!=c["name"] or o["seed"]!=c["route"]["seed"] or o["originMode"] not in ("preexisting_power","created_this_action") or o["preHandoffStaticEnd"]<=o["preHandoffStaticStart"] or o["preHandoffStaticEnd"]>o["worldHandoffGlobal"]+.0002:raise RuntimeError("Item lifecycle requires a positive source-bound pre-handoff world interval")
                for m in o["worldLegs"]:
                    require_fields(m,("family","actionIndex","rawStepIndex","id","power","hpBefore","hpAfter","fromX","fromY","toX","toY","phaseIndex","phasePrefix","ownerTrackStart","motionStart","motionEnd","motionLead","motionHoldAt","motionHoldFor","compiledLegs","clockConvention"),"Power world transport")
                    if m["family"]!="power" or m["id"]!=o["itemId"] or m["power"]!=o["itemKind"] or m["actionIndex"]!=o["actionIndex"] or m["motionEnd"]<=m["motionStart"]:raise RuntimeError("Power world transport cannot borrow another item/action/kind")
        queued=[(c,e) for c in cases for e in c["itemExpectations"] if e["alreadyQueued"]]
        supplements=[v for v in sets if "records" in v and "coverageSHA256" in v and "nativeReceiptSHA256" in v]
        overlay=[];supplement_bindings=[]
        if queued:
            if len(supplements)!=1:raise RuntimeError("Queued items require the separately qualified original-trigger metadata supplement")
            supplement=supplements[0];project=Path(__file__).resolve().parents[4]
            supplement_path=next(p for p,v in zip(bundles,sets) if v is supplement);summary_path=supplement_path.parent/"Verification.json"
            summary=json.loads(summary_path.read_text(encoding="utf-8-sig"))
            if summary.get("status")!="PASS_LEVEL55_QUEUED_ITEM_METADATA_SUPPLEMENT" or summary.get("error") or summary.get("packetSHA256")!=hashlib.sha256(supplement_path.read_bytes()).hexdigest() or summary.get("records")!=len(queued) or summary.get("checks")!=supplement.get("checks"):raise RuntimeError("Queued supplement bytes must match their actual-native qualification receipt")
            supplement_bindings.append(summary_path)
            coverage_path=next(p for p,v in zip(bundles,sets) if v is next(v for v in sets if any(not c.get("component") and "expectations" in c for c in v.get("cases",[]))))
            ownership_path=next(p for p,v in zip(bundles,sets) if v is ownerships[0])
            native_dir=coverage_path.parent
            bindings={"sourceManifestSHA256":project/"Verification/Campaign/Chapter2Draft/Level055DeviceReview/SourceManifest.json","coverageSHA256":coverage_path,"currentReplaysSHA256":native_dir/"CurrentReplays.json","itemOwnershipCoverageSHA256":ownership_path,"nativeReceiptSHA256":native_dir/"NativeReceipt.json"}
            if supplement.get("status")!="PASS_LEVEL55_QUEUED_ITEM_METADATA_SUPPLEMENT" or supplement.get("unity")!="2022.3.62f3" or not supplement.get("checks",0)>0 or len(supplement.get("records",[]))!=len(queued):raise RuntimeError("Actual canonical-native queued metadata qualification is required")
            for key,path in bindings.items():
                if supplement.get(key)!=hashlib.sha256(path.read_bytes()).hexdigest():raise RuntimeError("Queued supplement frozen input mismatch: "+key)
            for binding in supplement.get("inputs",[]):
                path=(project/binding["path"]).resolve()
                if not path.is_relative_to(project) or hashlib.sha256(path.read_bytes()).hexdigest()!=binding["sha256"]:raise RuntimeError("A separately qualified queued source input changed")
            seen=set()
            for record in supplement["records"]:
                keys=("fixture","seed","actionIndex","actorId","itemId","rollSourceId","triggerSourceId")
                key=tuple(record[k] for k in keys)
                if key in seen:raise RuntimeError("Duplicate queued supplement identity")
                seen.add(key)
                matches=[(c,e) for c,e in queued if (c["name"],c["route"]["seed"],e["actionIndex"],e["actorId"],e["itemId"],e["rollSourceId"],e["triggerSourceId"])==key]
                if len(matches)!=1:raise RuntimeError("Queued supplement cannot repair a different item/action/actor/source")
                case,e=matches[0];o=next(o for o in case["itemOwnershipExpectations"] if o["itemId"]==e["itemId"] and o["actionIndex"]==e["actionIndex"])
                if e["priorTriggerOriginId"]!=record["originalPriorTriggerOriginId"] or e["priorTriggerTime"]!=record["originalPriorTriggerTime"] or record["originalPriorTriggerOriginId"]!=0 or record["originalPriorTriggerTime"]!=0:raise RuntimeError("Overlay is limited to the qualified original zero metadata defaults")
                if record["clockConvention"]!="whole_turn" or record["priorTriggerOriginId"]<=0 or record["priorTriggerTime"]<=0 or record["itemKind"]!=e["itemKind"] or record["itemX"]!=e["itemX"] or record["itemY"]!=e["itemY"] or record["rollRawStepIndex"]!=o["rollRawStepIndex"] or record["powerRawStepIndex"]!=o["powerRawStepIndex"]:raise RuntimeError("Original queued raw/source/cell ownership differs")
                if not all(record.get(k) is True for k in ("originalQueuedSourceRetained","parentPlanHitMatches","compiledMetadataRetained","startupPrecedesCrossing","checkpointRngPreserved","rawTurnUnchangedByCompilation")):raise RuntimeError("Queued metadata lacks an actual retained-parent/clock/state proof")
                for field in ("powerTrackStart","rollTrackStart","sourceLeadIn","sourceHoldAt","sourceHoldFor"):
                    if abs(record[field]-e[field])>.0002:raise RuntimeError("Queued supplement changed an already qualified compiled clock")
                if abs(record["crossingGlobal"]-o["crossingGlobal"])>.0002 or abs(record["parentPlanHitLocalTime"]-record["priorTriggerTime"])>.0002:raise RuntimeError("Queued source must retain the exact earlier parent-plan hit and physical crossing")
                raw_path=native_dir/"RawTurns"/(case["name"]+"_A"+str(e["actionIndex"])+".json")
                if hashlib.sha256(raw_path.read_bytes()).hexdigest()!=record["rawTurnSHA256"]:raise RuntimeError("Queued original raw turn changed")
                overlay.append(dict(identity={k:record[k] for k in keys},before=dict(priorTriggerOriginId=e["priorTriggerOriginId"],priorTriggerTime=e["priorTriggerTime"]),after=dict(priorTriggerOriginId=record["priorTriggerOriginId"],priorTriggerTime=record["priorTriggerTime"])))
                e["priorTriggerOriginId"]=record["priorTriggerOriginId"];e["priorTriggerTime"]=record["priorTriggerTime"]
        elif supplements:raise RuntimeError("An unused queued supplement cannot be silently accepted")
        result=dict(version=1,level=55,definitionSHA256=definition_sha,cases=cases,queuedMetadataOverlay=overlay,vaultCoverageDeclared=True,vaultContacts=vault["contacts"],vaultReveals=vault["reveals"],vaultNoHits=vault.get("noHits",[]),vaultRenderWindows=window["windows"],cabinetCoverageDeclared=False,cabinetContacts=[],cabinetWindowCoverageDeclared=False,cabinetRenderWindows=[],cornerCoverageDeclared=False,cornerClearances=[],sourcePackets=[dict(path=str(p.resolve()),sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in bundles+supplement_bindings])
        write(output,result)
        print(json.dumps(dict(status="MERGED_FINAL_NATIVE55_INPUTS",cases=len(cases),turtleExpectations=sum(len(c["expectations"]) for c in cases),vaultContacts=len(vault["contacts"]),vaultReveals=len(vault["reveals"]),itemContacts=sum(len(c["itemExpectations"]) for c in cases),scope="Static packet/schema merge only; no Unity/device pass.")))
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
