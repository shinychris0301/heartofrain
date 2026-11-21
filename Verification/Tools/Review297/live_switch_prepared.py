"""Guarded VPS schema126 cutover. Run only through Deploy297Campaign.ps1."""

from contextlib import closing
import hashlib
import json
from pathlib import Path
import shutil
import sqlite3
import subprocess
import sys
from urllib.request import urlopen


BASE = Path(r"C:\ProgramData\HeartOfTheRain")
INPUTS = BASE / "Review297Inputs"
SWITCH = BASE / "Review297SwitchPrepared"
APP = Path(r"C:\Apps\HeartOfTheRain\Campaign297\Backend")
OLD_APP = Path(r"C:\Apps\HeartOfTheRain\Monetization126\Backend")
ARCHIVE = BASE / "ReplayArchive297"
OLD_ARCHIVE = BASE / "ReplayArchive271"
MANIFEST = BASE / "services/staging-manifest.json"
SERVICE_XML = BASE / "services/HOTRStaging.xml"
CATALOG_SHA = "7def805b5c9d393d2d96fc1ce78af2d6a88640cff29cd090b3a25a3cbf93c086"
OLD_CATALOG_SHA = "af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84"
OLD_APPROVAL = "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43"
NEW_APPROVAL = "a8730714538a98c2dd71a3707888c35b7f819bf02cb060e6825c13e84c5d9e05"
OLD_PINS = "f3603ca53ebe070610473bd18524cc4765a85b368dfeb2f8518d987ec933d70f"
NEW_PINS = "a19a9296b30050ef94c2e03d59345a2edcb4fb0087c29bd8085db94a721194a6"


def need(value, code):
    if not value:
        raise RuntimeError(code)


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def status(name):
    result = subprocess.run(["sc.exe", "query", name], capture_output=True,
                            text=True, timeout=10, check=True).stdout
    return "RUNNING" if "RUNNING" in result else "STOPPED" if "STOPPED" in result else "OTHER"


def imports():
    sys.path.insert(0, str(APP))
    from hotr_backend import staging105, staging_sdk126, campaign_owned_runtime276
    from hotr_backend.campaign_history_migration271 import (
        _rehearse_sdk125_history, _rollback_sdk125_history, logical_digest)
    from hotr_backend.replay_contract import ApprovedWorker
    return (staging105, staging_sdk126, campaign_owned_runtime276,
            _rehearse_sdk125_history, _rollback_sdk125_history, logical_digest,
            ApprovedWorker)


def paths():
    staging, sdk, owned, migrate, rollback, digest, worker = imports()
    m = staging.read_manifest(MANIFEST)
    need(m.data_directory == BASE / "staging-data" and m.port == 8751,
         "live_authority_path_changed")
    return staging, sdk, owned, migrate, rollback, digest, worker, m


def verify_inputs():
    manifest = json.loads((INPUTS / "InputManifest.json").read_text(encoding="utf-8"))
    need(set(manifest) == {p.relative_to(INPUTS).as_posix() for p in INPUTS.rglob("*")
                           if p.is_file() and p.name != "InputManifest.json"},
         "input_file_set_changed")
    need(all(sha(INPUTS / name) == expected for name, expected in manifest.items()),
         "input_hash_changed")
    need(manifest["Candidate/levels.json"] == CATALOG_SHA and
         manifest["Local_Approval.json"] == NEW_APPROVAL,
         "catalog_or_worker_pin_changed")
    return manifest


def stage():
    manifest = verify_inputs()
    need(not APP.parent.exists() and not ARCHIVE.exists() and not SWITCH.exists(),
         "fresh_stage_paths_required")
    need(sha(OLD_APP / "config/levels.json") == OLD_CATALOG_SHA,
         "hosted_catalog_changed")
    need(sha(OLD_ARCHIVE / "approval.json") == OLD_APPROVAL,
         "old_archive_changed")
    APP.mkdir(parents=True)
    shutil.copytree(OLD_APP / "config", APP / "config")
    shutil.copytree(INPUTS / "Backend/hotr_backend", APP / "hotr_backend")
    shutil.copy2(INPUTS / "Candidate/levels.json", APP / "candidate-levels.json")
    ARCHIVE.mkdir()
    shutil.copytree(INPUTS / "Worker", ARCHIVE / "Worker")
    shutil.copy2(INPUTS / "Local_Approval.json", ARCHIVE / "approval.json")
    SWITCH.mkdir()
    source = SERVICE_XML.read_bytes()
    old_module = b"hotr_backend.staging_sdk126"
    old_workdir = br"C:\Apps\HeartOfTheRain\Monetization126\Backend"
    need(source.count(old_module) == 1 and source.count(old_workdir) == 1,
         "service_xml_insertion_point_changed")
    candidate = source.replace(old_module, b"hotr_backend.campaign_owned_runtime276")
    candidate = candidate.replace(old_workdir, br"C:\Apps\HeartOfTheRain\Campaign297\Backend")
    (SWITCH / "HOTRStaging.candidate.xml").write_bytes(candidate)
    (SWITCH / "HOTRStaging.original.xml").write_bytes(source)
    need(sha(APP / "candidate-levels.json") == CATALOG_SHA and
         sha(ARCHIVE / "approval.json") == NEW_APPROVAL and
         all(sha(APP / name.removeprefix("Backend/")) == expected
             for name, expected in manifest.items()
             if name.startswith("Backend/hotr_backend/")), "staged_source_mismatch")
    return {"status": "PASS_STAGE297", "sourceFiles": len(manifest),
            "liveServiceChanged": False}


def config_bytes():
    staging, _, _, _, _, _, _, _ = paths()
    return staging._bytes({"version": 1, "catalogFile": str(APP / "candidate-levels.json"),
        "catalogSHA256": CATALOG_SHA, "oldApprovalSHA256": OLD_APPROVAL,
        "newBundle": str(ARCHIVE / "Worker"),
        "newApprovalFile": str(ARCHIVE / "approval.json"),
        "newApprovalSHA256": NEW_APPROVAL, "legacyReserveDefault": True})


def preflight():
    manifest = verify_inputs()
    staging, sdk, _, _, _, _, Worker, m = paths()
    need(status("HOTRStaging") == "RUNNING" and status("HOTRCaddy") == "RUNNING",
         "live_services_not_running")
    with urlopen("http://127.0.0.1:8751/readyz", timeout=8) as response:
        need(json.load(response).get("status") == "ready", "live_not_ready")
    need(sha(APP / "config/levels.json") == OLD_CATALOG_SHA and
         sha(APP / "candidate-levels.json") == CATALOG_SHA and
         sha(ARCHIVE / "approval.json") == NEW_APPROVAL and
         all(sha(APP / name.removeprefix("Backend/")) == expected
             for name, expected in manifest.items() if name.startswith("Backend/")),
         "staged_source_changed")
    need(SERVICE_XML.read_bytes() == (SWITCH / "HOTRStaging.original.xml").read_bytes(),
         "service_xml_changed")
    need(not (m.data_directory / ".hotr-campaign276.json").exists() and
         not (SWITCH / "authority-sdk125.sqlite3").exists(), "cutover_already_started")
    with closing(sqlite3.connect((m.data_directory / staging.DATABASE).as_uri() + "?mode=ro", uri=True)) as db:
        need(db.execute("SELECT COUNT(*) FROM sqlite_master WHERE name LIKE 'perf136_%'").fetchone() == (0,),
             "old_authority_performance_objects_changed")
    sdk.preflight(MANIFEST)
    old = Worker(OLD_ARCHIVE / "Worker", OLD_ARCHIVE / "approval.json",
                 OLD_APPROVAL, m.data_directory / "replay-jobs", enabled=True)
    new = Worker(ARCHIVE / "Worker", ARCHIVE / "approval.json",
                 NEW_APPROVAL, m.data_directory / "replay-jobs", enabled=True)
    need(old._verify_bundle()[2] == OLD_PINS and new._verify_bundle()[2] == NEW_PINS,
         "worker_pins_changed")
    return {"status": "PASS_PREFLIGHT297", "oldSchema": 125,
            "legacyReserveDefault": True, "liveServiceChanged": False}


def migrate():
    staging, sdk, owned, apply, rollback, digest, Worker, m = paths()
    need(status("HOTRStaging") == status("HOTRCaddy") == "STOPPED",
         "services_must_be_stopped")
    need(SERVICE_XML.read_bytes() == (SWITCH / "HOTRStaging.original.xml").read_bytes(),
         "service_xml_changed")
    database = m.data_directory / staging.DATABASE
    backup = SWITCH / "authority-sdk125.sqlite3"
    config = m.data_directory / owned.CONFIG
    need(not backup.exists() and not config.exists(), "fresh_backup_required")
    with closing(sqlite3.connect(database)) as live:
        sdk.validate_sdk_database(live)
        from hotr_backend.storage import Database, remove_performance_objects
        from hotr_backend.service import Authority
        from hotr_backend.wallet import Wallet
        tables = [row[0] for row in live.execute(
            "SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")]
        pre_prep_digest = digest(live, tables)
        need(live.execute("SELECT COUNT(*) FROM sqlite_master WHERE name LIKE 'perf136_%'").fetchone() == (0,),
             "preexisting_performance_objects_changed")
        old = Worker(OLD_ARCHIVE / "Worker", OLD_ARCHIVE / "approval.json",
                     OLD_APPROVAL, m.data_directory / "replay-jobs", enabled=True)
        _, pins, pins_sha = old._verify_bundle()
        need(pins_sha == OLD_PINS, "old_worker_changed")
        with closing(sqlite3.connect(backup)) as copy:
            live.backup(copy)
            sdk.validate_sdk_database(copy)
        backup_sha = sha(backup)
        count = live.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0]
        try:
            prepared = Database(database, _sdk_commerce125=True)
            Wallet(Authority(prepared, APP / "config"), APP / "config")
            need(digest(live, tables) == pre_prep_digest and
                 live.execute("SELECT value FROM perf136_maintenance WHERE key='wallet_backfill'").fetchone() == (1,),
                 "performance_prep_changed_game_data")
            prepared_tables = [row[0] for row in live.execute(
                "SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")]
            prepared_digest = digest(live, prepared_tables)
            live.execute("PRAGMA foreign_keys=ON")
            result = apply(live, OLD_APPROVAL, OLD_PINS, pins,
                           "vps_live_schema126_migration")
            with config.open("xb") as output:
                output.write(config_bytes())
            owned.preflight(MANIFEST)
            need(sha(backup) == backup_sha, "backup_changed")
            receipt = {"status": "PASS_MIGRATION297", "backupSHA256": backup_sha,
                       "originalDataDigest": result["originalDataDigest"], "attempts": count,
                       "prePrepDataDigest": pre_prep_digest,
                       "schema": 126, "legacyReserveDefault": True}
            with (SWITCH / "migration.json").open("x", encoding="utf-8") as output:
                output.write(json.dumps(receipt, sort_keys=True) + "\n")
        except BaseException:
            if live.execute("SELECT version FROM schema_info").fetchone() == (126,):
                rollback(live, prepared_digest, "vps_failed_cutover_rollback")
            need(digest(live, tables) == pre_prep_digest,
                 "failed_cutover_changed_game_data")
            remove_performance_objects(live)
            live.commit()
            sdk.validate_sdk_database(live)
            if config.is_file() and config.read_bytes() == config_bytes():
                config.unlink()
            raise
    return receipt


def revert():
    staging, sdk, owned, _, rollback, _, _, m = paths()
    from hotr_backend.storage import remove_performance_objects
    from hotr_backend.campaign_history_migration271 import logical_digest
    need(status("HOTRStaging") == status("HOTRCaddy") == "STOPPED",
         "services_must_be_stopped")
    receipt = json.loads((SWITCH / "migration.json").read_text(encoding="utf-8"))
    need(sha(SWITCH / "authority-sdk125.sqlite3") == receipt["backupSHA256"],
         "backup_changed")
    with closing(sqlite3.connect(m.data_directory / staging.DATABASE)) as db:
        db.execute("PRAGMA foreign_keys=ON")
        rollback(db, receipt["originalDataDigest"], "vps_live_schema125_rollback")
        original_tables = [row[0] for row in db.execute(
            "SELECT name FROM sqlite_master WHERE type='table' AND name NOT IN "
            "('schema_info','perf136_maintenance') ORDER BY name")]
        need(logical_digest(db, original_tables) == receipt["prePrepDataDigest"],
             "rollback_game_data_changed")
        remove_performance_objects(db)
        db.commit()
        sdk.validate_sdk_database(db)
        need(db.execute("SELECT COUNT(*) FROM sqlite_master WHERE name LIKE 'perf136_%'").fetchone() == (0,),
             "rollback_performance_objects_remaining")
        need(logical_digest(db, original_tables) == receipt["prePrepDataDigest"],
             "rollback_original_data_changed")
    config = m.data_directory / owned.CONFIG
    need(config.read_bytes() == config_bytes(), "campaign_config_changed")
    config.unlink()
    SERVICE_XML.write_bytes((SWITCH / "HOTRStaging.original.xml").read_bytes())
    return {"status": "PASS_ROLLBACK297", "schema": 125}


def postcheck():
    staging, _, owned, _, _, _, _, m = paths()
    need(status("HOTRStaging") == "RUNNING", "new_service_not_running")
    need(SERVICE_XML.read_bytes() == (SWITCH / "HOTRStaging.candidate.xml").read_bytes(),
         "candidate_xml_not_active")
    with urlopen("http://127.0.0.1:8751/readyz", timeout=8) as response:
        need(json.load(response).get("status") == "ready", "new_service_not_ready")
    with urlopen("http://127.0.0.1:8751/healthz", timeout=8) as response:
        health = json.load(response)
    need(health.get("mode") == "staging" and health.get("productionEnabled") is False,
         "staging_health_changed")
    with closing(sqlite3.connect((m.data_directory / staging.DATABASE).as_uri() + "?mode=ro", uri=True)) as db:
        need(db.execute("SELECT version FROM schema_info").fetchone() == (126,),
             "schema126_not_active")
        need(db.execute("SELECT value FROM perf136_maintenance WHERE key='wallet_backfill'").fetchone() == (1,),
             "performance_prep_not_active")
        attempts = db.execute("SELECT COUNT(*) FROM gameplay_attempts").fetchone()[0]
    need(owned.preflight(MANIFEST)["schemaVersion"] == 126,
         "owner_preflight_failed")
    return {"status": "PASS_LIVE297", "schema": 126,
            "attemptsAtCheck": attempts, "legacyReserveDefault": True,
            "productionEnabled": False}


def oldcheck():
    staging, sdk, owned, _, _, _, _, m = paths()
    need(status("HOTRStaging") == status("HOTRCaddy") == "STOPPED",
         "services_must_be_stopped")
    need(SERVICE_XML.read_bytes() == (SWITCH / "HOTRStaging.original.xml").read_bytes()
         and not (m.data_directory / owned.CONFIG).exists(), "old_service_files_not_restored")
    sdk.preflight(MANIFEST)
    return {"status": "PASS_OLD_STATE297", "schema": 125}


def main():
    command = sys.argv[1] if len(sys.argv) == 2 else ""
    actions = {"stage": stage, "preflight": preflight, "migrate": migrate,
               "revert": revert, "postcheck": postcheck, "oldcheck": oldcheck}
    need(command in actions, "invalid_command")
    try:
        print(json.dumps(actions[command](), sort_keys=True))
    except BaseException as error:
        code = str(error) if type(error) is RuntimeError and str(error).replace("_", "").isalnum() else type(error).__name__
        print(json.dumps({"status": "BLOCKED_SWITCH297", "code": code}))
        raise SystemExit(1) from None


if __name__ == "__main__":
    main()
