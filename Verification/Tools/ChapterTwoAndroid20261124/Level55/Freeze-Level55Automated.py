"""Freeze a completed Level55 player run; never executes Unity or ADB."""
import argparse
import hashlib
import json
import re
from pathlib import Path


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run-label", required=True)
    parser.add_argument("--apk-sha256", required=True)
    parser.add_argument("--source-sha256", required=True)
    args = parser.parse_args()
    assert re.fullmatch(r"Build055[A-Za-z0-9]+", args.run_label)
    assert re.fullmatch(r"[0-9a-f]{64}", args.apk_sha256)
    assert re.fullmatch(r"[0-9a-f]{64}", args.source_sha256)
    root = Path("E:/Projects/Heart_of_the_Rain")
    device = root / "Verification/Campaign/Chapter2Reference/Level55Review/Device" / args.run_label
    build = root / "Verification/Campaign/Chapter2Draft/ReferenceParity/Android" / args.run_label
    source = build / "ProductionSourceManifest.json"
    apk = Path("E:/HOTR_BuildTemp/ChapterTwo20261123") / ("GoldenHeart_Level055_" + args.run_label + ".apk")
    output = build / "AutomatedEvidenceManifest.json"
    assert not output.exists(), "A frozen completed cohort cannot be overwritten"
    final_path = device / "FinalAutomatedReport.json"
    report = load(final_path)
    fixture_path = build / "FrozenNativeInputs/CheckedTurtleFixtures.json"
    packet = load(fixture_path)
    cases = packet["cases"]
    by_name = {case["name"]: case for case in cases}
    assert len(by_name) == len(cases) and packet["level"] == 55
    assert report["status"] == "PASS_LEVEL55_ANDROID_MANUAL_READY" and report["commandState"] == "DONE"
    assert report["automationPassed"] and report["manualFresh"] and report["currentLevel"] == 55
    assert report["package"] == "com.hotr.chaptertwo20261123" and report["revision"] == "level55-vault-turtles-v1"
    assert (report["turn"], report["moves"], report["coins"], report["crates"], report["eggs"], report["carts"]) == (0, 21, 18, 10, 44, 2)
    assert (report["worldTurtles"], report["deferredTurtles"], report["worldCoins"], report["deferredCoins"], report["worldCrates"], report["deferredCrates"], report["vaultMembers"]) == (0, 2, 0, 18, 0, 10, 30)
    assert (report["columns"], report["rows"], report["activeCells"], len(report["cellCenters"])) == (9, 10, 90, 90)
    assert all(report[key] == 0 for key in ("errors", "exceptions", "materialFaults", "boundsFaults", "turtlePairFaults", "overlappingBodyFaults", "safeRetentionFaults", "reportWritesDuringCommand"))
    assert all(report[key] for key in ("firstOsTouchPassed", "retryPassed", "continueStayed55", "multiActorPassed", "turtleCoveragePassed", "shellArtPassed", "siblingNoStrikePassed"))
    routes = report["routes"]
    assert len(routes) == 3 and all(route["won"] for route in routes)
    main_names = {"Natural_" + str(route["seed"]) for route in routes}
    assert main_names == {case["name"] for case in cases if not case["component"]}
    assert report["fixtureCases"] == report["expectedFixtureCases"] == len(report["fixtures"]) == len(cases)
    assert {case["name"] for case in report["fixtures"]} == set(by_name)
    assert len({case["name"] for case in report["fixtures"]}) == len(cases)
    assert all(case["status"] == by_name[case["name"]]["route"]["expectedStatus"] for case in report["fixtures"])
    assert all(case["terminal"] == by_name[case["name"]]["route"]["actions"][-1]["after"] for case in report["fixtures"])
    assert report["fixtureSHA256"] == sha(fixture_path)
    assert report["poseValidatedActivations"] == len(report["turtleRolls"]) and all(roll["posePassed"] for roll in report["turtleRolls"])
    assert report["requiredTurtleExpectations"] == len(report["turtleClocks"]) == sum(len(case["expectations"]) for case in cases)
    assert all(clock["passed"] for clock in report["turtleClocks"]) and report["turtlePairSamples"] > 0
    assert len(report["actorDeliveries"]) == report["expectedMainDeliveries"] == 6
    for channel, required, validated, expected in (("motionExpectations", "motionWitnessesRequired", "motionWitnessesValidated", "expectedMotionWitnesses"), ("eggExpectations", "eggWitnessesRequired", "eggWitnessesValidated", "expectedEggWitnesses")):
        total = sum(len(case[channel]) for case in cases)
        assert report[required] == report[validated] == report[expected] == total
    items = report["powerItems"]
    assert report["powerItemsRequired"] == report["powerItemsValidated"] == report["expectedItemContacts"] == len(items) == sum(len(case["itemExpectations"]) for case in cases)
    assert report["powerWorldMotionRequired"] == report["powerWorldMotionValidated"] == report["expectedPowerWorldMotions"] == sum(len(o["worldLegs"]) for case in cases for o in case["itemOwnershipExpectations"])
    assert len(report["itemCreationWitnesses"]) == report["expectedItemCreationFacts"] == sum(o["promotionActionIndex"] >= 0 for case in cases for o in case["itemOwnershipExpectations"])
    assert all(row["rawPassed"] and row["compiledPassed"] for row in report["itemCreationWitnesses"])
    for item in items:
        assert item["rawPassed"] and item["compiledPassed"] and item["posePassed"] and item["worldOwnershipCaptured"] and item["seenNativeStaticWorld"]
        assert all(item[key] for key in ("seenWorldBodyRetired", "seenNoWorldSprite", "seenPowerStartup", "seenShellAtContact", "seenShellContinue"))
        origin = item["ownership"]["originMode"]
        assert origin in ("preexisting_power", "created_this_action")
        assert item["seenInitialWorldBody"] == (origin == "preexisting_power")
        assert item["seenEarnedPreHandoffWorldBody"] == (origin == "created_this_action")
        assert all(leg["rawPassed"] and leg["compiledPassed"] and leg["seenMoving"] for leg in item["worldMotion"])
    def repeated(rows):
        return len(rows) + sum(row["fixture"] in main_names for row in rows)
    windows = packet["vaultRenderWindows"]
    assert report["expectedVaultFacts"] == report["vaultFactsRequired"] == report["vaultFactsValidated"] == repeated(packet["vaultContacts"])
    assert report["expectedVaultWindows"] == report["vaultWindowsRequired"] == report["vaultWindowsValidated"] == len(report["vaultWindows"]) == repeated(windows)
    assert report["vaultBeforeRequired"] == report["vaultBeforeValidated"] == repeated([w for w in windows if w["requiredBefore"]])
    assert report["vaultAfterRequired"] == report["vaultAfterValidated"] == repeated([w for w in windows if w["requiredAfter"]])
    assert report["vaultDoorOpenRequired"] == report["vaultDoorOpenValidated"] == repeated([w for w in windows if w["revealed"]])
    assert report["vaultNoHitsRequired"] == report["vaultNoHitsValidated"] == repeated(packet["vaultNoHits"])
    assert len(report["vaultReveals"]) == repeated(packet["vaultReveals"]) and all(r["rawPassed"] and r["compiledPassed"] for r in report["vaultReveals"])
    assert report["safeMeshSamples"] > 0
    assert all(w["passed"] and w["rawPassed"] and w["compiledPassed"] and (not w["expected"]["requiredBefore"] or w["beforeSeen"]) and (not w["expected"]["requiredAfter"] or w["afterSeen"]) and (not w["expected"]["revealed"] or w["openingSeen"]) for w in report["vaultWindows"])
    assert all(capture["encodedAfterCommand"] and capture["encodedAfterRequiredObservations"] for capture in report["captures"])
    assert sha(source) == args.source_sha256 and sha(apk) == args.apk_sha256
    identity = load(build / "ApkIdentity.json")
    assert identity["sha256"] == sha(apk) and identity["sourceManifestSHA256"] == sha(source) and identity["versionCode"] == 12
    assert identity["package"] == report["package"] and identity["signatureV2"]
    for item in load(source)["files"]:
        original = root / item["path"]
        assert sha(original) == item["sha256"]
        target = device / "FrozenProductionInputs" / item["path"]
        target.parent.mkdir(parents=True, exist_ok=True)
        if target.exists():
            assert sha(target) == item["sha256"], "A prior frozen source cannot be overwritten with new bytes"
        else:
            target.write_bytes(original.read_bytes())
    source_copy = device / "FrozenProductionInputs/SourceManifest.json"
    source_copy.write_bytes(source.read_bytes())
    recordings = []
    for path in sorted(device.glob("*.record.json")):
        record = load(path)
        video = path.with_name(path.name.replace(".record.json", ".mp4"))
        assert record.get("stoppedUtc") and sha(video) == record["sha256"]
        assert (record["runId"], record["commandId"], record["revision"]) == (report["runId"], report["commandId"], report["revision"])
        recordings.append(dict(video=video.name, sha256=record["sha256"], fixture=record.get("fixture"), startedUtc=record["startedUtc"], stoppedUtc=record["stoppedUtc"]))
    assert len(recordings) == report["expectedVideoFixtures"] + 1
    assert {row["fixture"] for row in recordings if row["fixture"]} == set(report["recordedFixtures"])
    assert len([row for row in recordings if row["video"] == "Authored_NormalSpeed.mp4" and not row["fixture"]]) == 1
    assessment = dict(status="PASS_LEVEL55_ANDROID_AUTOMATED", scope="Installed isolated code12 on LDPlayer only. Source/API, canonical native, sparse video pixels and actual-player audits are distinct scopes. No owner approval, Level56, physical-phone, provider/backend/profile or RuStore acceptance claim.", package=report["package"], versionCode=12, apkSHA256=sha(apk), sourceManifestSHA256=sha(source), finalReportSHA256=sha(final_path), checks=report["checks"], auditedFrames=report["frames"], uniqueNativeCaseNames=len(cases), mainRouteExecutions=3, coverageFixtureExecutions=len(cases), totalExecutions=3+len(cases), mainNaturalClears=routes, qualifiedActorSourceClocks=len(report["turtleClocks"]), actualPoseActivations=report["poseValidatedActivations"], datedTurtleLegs=report["motionWitnessesValidated"], datedEggLegs=report["eggWitnessesValidated"], powerWorldTransportLegs=report["powerWorldMotionValidated"], itemsValidated=len(items), preexistingAtCommand=sum(i["ownership"]["originMode"]=="preexisting_power" for i in items), createdThisCommand=sum(i["ownership"]["originMode"]=="created_this_action" for i in items), itemOwnership=[{key:value for key,value in item.items() if key!="samples"} for item in items], vaultIndividualCredits=report["vaultFactsValidated"], vaultReveals=len(report["vaultReveals"]), vaultAggregateWindows=report["vaultWindowsValidated"], vaultBeforeStates=report["vaultBeforeValidated"], vaultAfterStates=report["vaultAfterValidated"], actualDoorOpenStates=report["vaultDoorOpenValidated"], vaultWindowScope="All individual ordered credits retain exact raw-damage-index/source clocks. Physical counter/color claims cover the required root/action BEFORE and final AFTER windows; no every-credit intermediate state claim.", actualTurtlePairSamples=report["turtlePairSamples"], recordings=recordings, manualFresh=True, finalManualFingerprint=report["fingerprint"], rootIndependentOsAndPalette="Pending separate parent-owned audit after explicit ADB handoff.")
    write(device / "AutomatedAssessment.json", assessment)
    rows = []
    for directory in (device, build):
        for path in sorted(directory.rglob("*")):
            if not path.is_file() or path == output:
                continue
            rel = path.relative_to(directory)
            if directory == device and (rel.parts[0] in ("PixelReview", "IndependentOs", "FinalManual") or rel.as_posix() == "ChapterTwoAndroid.json"):
                continue
            rows.append(dict(path=path.relative_to(root).as_posix(), sha256=sha(path), bytes=path.stat().st_size))
    manifest = dict(status="FROZEN_LEVEL55_AUTOMATED_EVIDENCE", scope="Completed player suite, stopped recordings, frozen executed harness/native/production and packaging/restoration receipts. Mutable report mirror and separately owned PixelReview/IndependentOs/FinalManual indexes excluded.", sourceManifestSHA256=sha(source), apk=dict(path=str(apk), sha256=sha(apk)), bindings=len(rows), files=rows)
    write(output, manifest)
    assert all(sha(root / row["path"]) == row["sha256"] for row in rows)
    print(json.dumps(dict(status=manifest["status"], bindings=len(rows), manifestSHA256=sha(output), assessmentSHA256=sha(device / "AutomatedAssessment.json"), checks=report["checks"], frames=report["frames"], recordings=len(recordings))))


if __name__ == "__main__":
    main()
