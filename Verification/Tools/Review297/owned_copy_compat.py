"""Run the real schema126 owned ASGI launcher against a private VPS data copy.

The live service and authority are read only. All tokens and attempt IDs created
for HTTP tests stay in memory and in the restricted copied database.
"""

import asyncio
from contextlib import closing
import hashlib
import json
from pathlib import Path
import re
import shutil
import sqlite3
import subprocess
import sys
import uuid
from urllib.request import urlopen


INPUTS = Path(r"C:\ProgramData\HeartOfTheRain\Review295Inputs")
SNAPSHOT = Path(r"C:\ProgramData\HeartOfTheRain\Review295Backup\20261112071229\authority-sdk125.sqlite3")
SNAPSHOT_SHA = "3b56eb7d204a064ba538ca66922380a71fb467ce9ea23e48ce8641cf9d5e52bf"
ROOT = Path(r"C:\ProgramData\HeartOfTheRain\Review297OwnedCopy")
HOSTED_BACKEND = Path(r"C:\Apps\HeartOfTheRain\Monetization126\Backend")
LIVE_MANIFEST = Path(r"C:\ProgramData\HeartOfTheRain\services\staging-manifest.json")
ARCHIVE = Path(r"C:\ProgramData\HeartOfTheRain\ReplayArchive271")
OLD_APPROVAL = "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43"
OLD_PINS = "f3603ca53ebe070610473bd18524cc4765a85b368dfeb2f8518d987ec933d70f"
NEW_CATALOG = "7def805b5c9d393d2d96fc1ce78af2d6a88640cff29cd090b3a25a3cbf93c086"
NEW_APPROVAL = "a8730714538a98c2dd71a3707888c35b7f819bf02cb060e6825c13e84c5d9e05"
OLD_CATALOG = "af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84"


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for block in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def need(condition, code):
    if not condition:
        raise RuntimeError(code)


def imports():
    sys.path.insert(0, str(INPUTS / "Backend"))
    from hotr_backend import staging105 as staging
    from hotr_backend import staging_sdk126 as sdk
    from hotr_backend import staging_ops105 as snapshots
    from hotr_backend import campaign_owned_runtime276 as owned
    from hotr_backend.campaign_history_migration271 import (
        _rehearse_sdk125_history, _rollback_sdk125_history, HistoryMigrationError,
        logical_digest)
    from hotr_backend.replay_contract import ApprovedWorker
    from hotr_backend.wallet_schemas import ReserveAttempt, WalletCommand
    staging.CONFIG = HOSTED_BACKEND / "config"
    return (staging, sdk, snapshots, owned, _rehearse_sdk125_history,
            _rollback_sdk125_history, HistoryMigrationError, logical_digest,
            ApprovedWorker, ReserveAttempt, WalletCommand)


def live_gate():
    need(INPUTS.is_dir() and SNAPSHOT.is_file() and sha(SNAPSHOT) == SNAPSHOT_SHA,
         "pinned_private_snapshot_missing")
    need(sha(INPUTS / "Candidate/levels.json") == NEW_CATALOG and
         sha(INPUTS / "Local_Approval.json") == NEW_APPROVAL and
         sha(HOSTED_BACKEND / "config/levels.json") == OLD_CATALOG and
         sha(ARCHIVE / "approval.json") == OLD_APPROVAL,
         "worker_or_catalog_pin_changed")
    manifest = json.loads(LIVE_MANIFEST.read_text(encoding="utf-8-sig"))
    need(manifest["replay"]["approvalSHA256"] == OLD_APPROVAL,
         "live_worker_changed")
    service = subprocess.run(["sc.exe", "query", "HOTRStaging"],
                             capture_output=True, text=True, check=True, timeout=10).stdout
    need("RUNNING" in service and "STOPPED" not in service, "live_service_not_running")
    with urlopen("http://127.0.0.1:8751/readyz", timeout=8) as response:
        need(json.load(response)["status"] == "ready", "live_service_not_ready")
    return manifest


def check():
    manifest = live_gate()
    need(not ROOT.exists(), "fresh_private_copy_root_required")
    staging, sdk, _, _, _, _, _, _, ApprovedWorker, _, _ = imports()
    live = staging.read_manifest(LIVE_MANIFEST)
    owner = staging.ownership_metadata(live)
    policy = sdk._read_policy(live, owner)
    old = ApprovedWorker(ARCHIVE / "Worker", ARCHIVE / "approval.json",
                         OLD_APPROVAL, Path(manifest["dataDirectory"]) / "replay-jobs", enabled=True)
    new = ApprovedWorker(INPUTS / "Worker", INPUTS / "Local_Approval.json",
                         NEW_APPROVAL, Path(manifest["dataDirectory"]) / "replay-jobs", enabled=True)
    old_meta, new_meta = old._verify_bundle(), new._verify_bundle()
    need(old_meta[2] == OLD_PINS and
         new_meta[2] == "a19a9296b30050ef94c2e03d59345a2edcb4fb0087c29bd8085db94a721194a6",
         "worker_pins_changed")
    backup = live.data_directory / "backups" / (policy["upgradeName"] + ".sqlite3")
    proof_file = live.data_directory / "backups" / (policy["upgradeName"] + ".sdk126.json")
    proof = sdk._read_proof(proof_file, live, owner, policy["upgradeName"], policy)
    sdk._prove_backup(backup, proof)
    return {"status": "PASS_OWNED_COPY_PREFLIGHT", "snapshotSHA256": SNAPSHOT_SHA,
            "liveSchema": 125, "oldWorkerVerified": True, "newWorkerVerified": True,
            "sdkUpgradeBackupVerified": True, "productionChanged": False}


def build_clone(original_manifest, staging, sdk, snapshots):
    need(ROOT.is_dir() and not any(ROOT.iterdir()), "fresh_empty_private_copy_root_required")
    source = staging.read_manifest(LIVE_MANIFEST)
    original_owner = staging.ownership_metadata(source)
    original_policy = sdk._read_policy(source, original_owner)
    name = original_policy["upgradeName"]
    original_proof = sdk._read_proof(source.data_directory / "backups" / (name + ".sdk126.json"),
                                     source, original_owner, name, original_policy)
    sdk._prove_backup(source.data_directory / "backups" / (name + ".sqlite3"), original_proof)

    document = dict(original_manifest)
    document.update(deploymentId="review296-owned-copy", identityScope="review-vps-owned296",
                    dataDirectory=str(ROOT / "Authority"), port=0,
                    vk={"enabled": False, "clientId": "", "redirectUri": ""},
                    replay={"enabled": True, "bundle": str(ARCHIVE / "Worker"),
                            "approvalFile": str(ARCHIVE / "approval.json"),
                            "approvalSHA256": OLD_APPROVAL})
    manifest_file = ROOT / "manifest.json"
    snapshots._exclusive(manifest_file, snapshots._bytes(document))
    m = staging.read_manifest(manifest_file)
    initialized = staging.initialize_owned_data(m)
    database = m.data_directory / staging.DATABASE
    shutil.copyfile(SNAPSHOT, database)
    marker = m.data_directory / staging.MARKER
    ready = dict(initialized, state="Ready")
    snapshots._ready_receipt(marker, initialized, ready)
    owner = staging.ownership_metadata(m)

    raw = (source.data_directory / sdk.CATALOG).read_bytes()
    catalog_file = m.data_directory / sdk.CATALOG
    snapshots._exclusive(catalog_file, raw)
    _, commerce = sdk._load_catalog(catalog_file)
    policy = sdk._policy(m, owner, name, original_policy["packageName"], raw, commerce)
    snapshots._exclusive(m.data_directory / sdk.POLICY, snapshots._bytes(policy))
    backup = m.data_directory / "backups" / (name + ".sqlite3")
    shutil.copyfile(source.data_directory / "backups" / (name + ".sqlite3"), backup)
    operation = uuid.uuid4().hex
    proof = dict(original_proof, operationId=operation,
                 sourceFileIdentity=sdk._identity(database),
                 readyMarkerSHA256=sdk._hash(snapshots._bytes(ready)),
                 policySHA256=sdk.policy_hash(policy), **snapshots._binding(owner))
    snapshots._exclusive(m.data_directory / "backups" / (name + ".sdk126.json"),
                         snapshots._bytes(proof))
    original_monitor = json.loads((source.data_directory / "backups" /
                                   (name + ".receipt.json")).read_text(encoding="utf-8-sig"))
    monitor = dict(original_monitor, operationId=operation, **snapshots._binding(owner))
    snapshots._exclusive(m.data_directory / "backups" / (name + ".receipt.json"),
                         snapshots._bytes(monitor))
    sdk._prove_backup(backup, proof)
    sdk.require_sdk_ready(m)

    campaign = {"version": 1, "catalogFile": str(INPUTS / "Candidate/levels.json"),
                "catalogSHA256": NEW_CATALOG, "oldApprovalSHA256": OLD_APPROVAL,
                "newBundle": str(INPUTS / "Worker"),
                "newApprovalFile": str(INPUTS / "Local_Approval.json"),
                "newApprovalSHA256": NEW_APPROVAL,
                "legacyReserveDefault": True}
    snapshots._exclusive(m.data_directory / ".hotr-campaign276.json",
                         snapshots._bytes(campaign))
    return m, manifest_file


def synthetic_old_attempt(m, sdk, ReserveAttempt, WalletCommand):
    with sdk.application_context(m) as app:
        identity = app.state.authority.provision()
        token = identity["token"]
        actor = app.state.authority.authenticate(token)
        wallet = app.state.wallet
        view = wallet.view(actor)
        reserved = wallet.reserve(actor, ReserveAttempt(
            commandId=uuid.uuid4().hex, expectedRevision=view["revision"],
            level=1, starting=[0, 0, 0, 0]))
        wallet.command(actor, reserved["attempt"]["attemptId"], "start", WalletCommand(
            commandId=uuid.uuid4().hex, expectedRevision=reserved["wallet"]["revision"]))
        return token, reserved["attempt"]["attemptId"]


async def http_paths(app, old_token, old_attempt, old_level_hash):
    import httpx

    async with httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                 base_url="http://owned-copy.local") as client:
        ready = await client.get("/readyz")
        need(ready.status_code == 200 and ready.json()["status"] == "ready",
             "owned_copy_http_not_ready")
        old_headers = {"Authorization": "Bearer " + old_token}
        old = await client.post(f"/v1/gameplay/attempts/{old_attempt}/verify",
                                headers=old_headers,
                                json={"commandId": uuid.uuid4().hex,
                                      "expectedPrefixRevision": 0, "actions": []})
        need(old.status_code == 200 and old.json()["state"] == "Committed",
             "old_attempt_http_replay_failed")
        fresh = app.state.authority.provision()
        new_token = fresh["token"]
        headers = {"Authorization": "Bearer " + new_token}
        wallet = await client.get("/v1/wallet", headers=headers)
        need(wallet.status_code == 200, "new_wallet_http_failed")
        new_hash = json.loads((INPUTS / "Candidate/levels.json").read_text(encoding="utf-8"))["levels"][0]["configHash"]
        reserved = await client.post("/v1/attempts/reserve-versioned", headers=headers,
                                     json={"commandId": uuid.uuid4().hex,
                                           "expectedRevision": wallet.json()["revision"],
                                           "level": 1, "starting": [0, 0, 0, 0],
                                           "configHash": new_hash})
        need(reserved.status_code == 200 and reserved.json()["attempt"]["configHash"] == new_hash,
             "new_attempt_reserve_failed")
        new_attempt = reserved.json()["attempt"]["attemptId"]
        started = await client.post(f"/v1/attempts/{new_attempt}/start", headers=headers,
                                    json={"commandId": uuid.uuid4().hex,
                                          "expectedRevision": reserved.json()["wallet"]["revision"]})
        need(started.status_code == 200, "new_attempt_start_failed")
        new = await client.post(f"/v1/gameplay/attempts/{new_attempt}/verify",
                                headers=headers, json={"commandId": uuid.uuid4().hex,
                                                       "expectedPrefixRevision": 0, "actions": []})
        need(new.status_code == 200 and new.json()["state"] == "Committed",
             "new_attempt_http_replay_failed")
        legacy = app.state.authority.provision()
        legacy_token = legacy["token"]
        legacy_headers = {"Authorization": "Bearer " + legacy_token}
        legacy_wallet = await client.get("/v1/wallet", headers=legacy_headers)
        need(legacy_wallet.status_code == 200, "legacy_wallet_http_failed")
        legacy_reserved = await client.post("/v1/attempts/reserve", headers=legacy_headers,
            json={"commandId": uuid.uuid4().hex,
                  "expectedRevision": legacy_wallet.json()["revision"],
                  "level": 1, "starting": [0, 0, 0, 0]})
        need(legacy_reserved.status_code == 200 and
             legacy_reserved.json()["attempt"]["configHash"] == old_level_hash,
             "legacy_attempt_reserve_failed")
        legacy_attempt = legacy_reserved.json()["attempt"]["attemptId"]
        legacy_started = await client.post(f"/v1/attempts/{legacy_attempt}/start",
            headers=legacy_headers, json={"commandId": uuid.uuid4().hex,
                "expectedRevision": legacy_reserved.json()["wallet"]["revision"]})
        need(legacy_started.status_code == 200, "legacy_attempt_start_failed")
        legacy_result = await client.post(f"/v1/gameplay/attempts/{legacy_attempt}/verify",
            headers=legacy_headers, json={"commandId": uuid.uuid4().hex,
                                          "expectedPrefixRevision": 0, "actions": []})
        need(legacy_result.status_code == 200 and legacy_result.json()["state"] == "Committed",
             "legacy_attempt_http_replay_failed")
        return new_token, new_attempt, legacy_token, legacy_attempt


def run():
    original_manifest = live_gate()
    (staging, sdk, snapshots, owned, migrate, rollback, HistoryMigrationError,
     logical_digest, ApprovedWorker, ReserveAttempt, WalletCommand) = imports()
    m, manifest_file = build_clone(original_manifest, staging, sdk, snapshots)
    old_token, old_attempt = synthetic_old_attempt(m, sdk, ReserveAttempt, WalletCommand)
    database = m.data_directory / staging.DATABASE
    old_worker = ApprovedWorker(ARCHIVE / "Worker", ARCHIVE / "approval.json", OLD_APPROVAL,
                                m.data_directory / "replay-jobs", enabled=True)
    _, old_pins, pins_sha = old_worker._verify_bundle()
    need(pins_sha == OLD_PINS, "old_worker_pins_changed")
    with closing(sqlite3.connect(database)) as db:
        db.execute("PRAGMA foreign_keys=ON")
        tables = [row[0] for row in db.execute(
            "SELECT name FROM sqlite_master WHERE type='table' AND name<>'schema_info' ORDER BY name")]
        original_digest = logical_digest(db, tables)
        migration = migrate(db, OLD_APPROVAL, OLD_PINS, old_pins,
                            "vps_owned_copy_schema126_rehearsal")
    need(migration["attemptsTotal"] == 232 and migration["futureLegacyRoutes"] == 1,
         "copied_history_binding_mismatch")
    owned_preflight = owned.preflight(manifest_file)
    need(owned_preflight["schemaVersion"] == 126 and
         owned_preflight["newApprovalSHA256"] == NEW_APPROVAL,
         "owned_launcher_preflight_failed")
    with owned.application_context(manifest_file) as app:
        new_token, new_attempt, legacy_token, legacy_attempt = asyncio.run(
            http_paths(app, old_token, old_attempt, old_pins["levels"][0]["sha256"]))
    with owned.application_context(manifest_file) as reopened:
        old_actor = reopened.state.authority.authenticate(old_token)
        new_actor = reopened.state.authority.authenticate(new_token)
        legacy_actor = reopened.state.authority.authenticate(legacy_token)
        old_route = reopened.state.replay_broker._for(old_actor, old_attempt).worker.approval_sha256
        new_route = reopened.state.replay_broker._for(new_actor, new_attempt).worker.approval_sha256
        legacy_route = reopened.state.replay_broker._for(legacy_actor, legacy_attempt).worker.approval_sha256
        need(old_route == OLD_APPROVAL and new_route == NEW_APPROVAL and legacy_route == OLD_APPROVAL,
             "restart_worker_binding_changed")
    with closing(sqlite3.connect(database)) as db:
        db.execute("PRAGMA foreign_keys=ON")
        provenance = dict(db.execute(
            "SELECT provenance,COUNT(*) FROM campaign_attempt_version126 GROUP BY provenance").fetchall())
        need(provenance.get("new_reservation") == 2 and
             provenance.get("future_legacy_route") == 1,
             "copied_reservation_binding_missing")
        try:
            rollback(db, original_digest, "vps_owned_copy_post_reservation_rollback")
        except HistoryMigrationError:
            rollback_rejected = True
        else:
            rollback_rejected = False
        need(rollback_rejected and db.execute("SELECT version FROM schema_info").fetchone() == (126,),
             "rollback_after_new_reservation_not_fenced")
    need(sha(SNAPSHOT) == SNAPSHOT_SHA, "private_snapshot_changed")
    live_gate()
    result = {"status": "PASS_VPS_OWNED_COPY_HTTP_ROUTES",
              "snapshotSHA256": SNAPSHOT_SHA, "copiedAttemptsBeforeSynthetic": 231,
              "copiedAttemptsAfterSynthetic": 234,
              "historyBindings": {key: migration[key] for key in
                                  ("replayProofBindings", "futureLegacyRoutes", "terminalNoReplay")},
              "ownedLauncherPreflight": True, "ownedASGIContextStarted": True,
              "oldAndNewHttpReplayCommitted": True,
              "legacyReservationStayedOnOldWorker": True,
              "versionedReservationBoundToNewWorker": True,
              "oldAndNewRoutesSurvivedRestart": True,
              "newReservationBoundToNewWorker": True,
              "postReservationRollbackRejected": rollback_rejected,
              "copySchemaAfterTest": 126, "liveServiceReady": True,
              "liveCatalogActivated": False, "liveSchemaMigrated": False}
    (ROOT / "receipt.json").write_text(json.dumps(result, indent=2) + "\n",
                                       encoding="utf-8")
    return result


def main():
    mode = sys.argv[1] if len(sys.argv) == 2 else ""
    if mode not in ("check", "run"):
        raise SystemExit("check or run required")
    try:
        result = check() if mode == "check" else run()
        print(json.dumps(result, sort_keys=True))
    except Exception as error:
        # Never print copied player IDs, tokens or HTTP responses in the SSH log.
        message = str(error)
        code = message if type(error) is RuntimeError and re.fullmatch(r"[a-z0-9_]{1,100}", message) else type(error).__name__
        print(json.dumps({"status": "BLOCKED_OWNED_COPY", "code": code}))
        raise SystemExit(1) from None


if __name__ == "__main__":
    main()
