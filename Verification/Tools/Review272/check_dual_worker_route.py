"""Check old and draft Unity workers against saved-version routing in isolation."""

import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Backend"))
from hotr_backend.replay_contract import ApprovedWorker, ReplayError  # noqa: E402
from hotr_backend.replay_versions117 import AttemptVersion, WorkerRegistry  # noqa: E402


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def job(binding, seed):
    return {"version": 1, "level": binding.level, "initialMoves": binding.initial_moves,
            "seed": seed, "jobId": f"{seed:032x}", "playerId": "a" * 32,
            "attemptId": f"{seed + 100:032x}", "pinsSHA256": binding.pins_sha256,
            "levelSHA256": binding.level_sha256, "startReceiptId": "wallet/" + "b" * 64,
            "starting": [0, 0, 0, 0], "actions": [], "receipts": []}


def check():
    old_root = ROOT / ".verification-cache/PinnedReplay83"
    new_root = ROOT / ".verification-cache/Review272"
    old_approval = old_root / "ProofRuns/27891d602a644d7b9afb15cf6af28074/Local_Approval.json"
    new_approval = new_root / "Local_Approval.json"
    old_jobs, new_jobs = new_root / "OldRouteJobs", new_root / "NewRouteJobs"
    old_jobs.mkdir(exist_ok=True)
    new_jobs.mkdir(exist_ok=True)
    old = ApprovedWorker(old_root / "Worker", old_approval, sha(old_approval), old_jobs, enabled=True)
    new = ApprovedWorker(new_root / "Worker", new_approval, sha(new_approval), new_jobs, enabled=True)
    old_meta = old._verify_bundle()
    new_meta = new._verify_bundle()
    if sha(old_approval) != "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43":
        raise ValueError("retained_old_worker_changed")
    registry = WorkerRegistry([old, new], new.approval_sha256)
    old_pin = old_meta[1]["levels"][16]
    new_pin = new_meta[1]["levels"][16]
    if old_pin["sha256"] == new_pin["sha256"]:
        raise ValueError("old_new_level17_not_distinct")
    # The old worker selection is derived from a stored binding, not from the
    # active catalog or an HTTP job field. Hosted Level 17 has this old pin.
    old_binding = AttemptVersion(old.approval_sha256, old_meta[2], 17,
                                 old_pin["sha256"], old_pin["moves"])
    new_binding = registry.reserve_binding(17, new_pin["sha256"], new_pin["moves"])
    old_result = registry.run(old_binding, job(old_binding, 17271))["result"]
    new_result = registry.run(new_binding, job(new_binding, 17272))["result"]
    if (old_result["levelSHA256"] != old_binding.level_sha256
            or new_result["levelSHA256"] != new_binding.level_sha256
            or old_result["outcome"] != "Playing" or new_result["outcome"] != "Playing"):
        raise ValueError("dual_worker_result_mismatch")
    try:
        registry.run(old_binding, job(new_binding, 17273))
    except ReplayError:
        wrong_job_rejected = True
    else:
        wrong_job_rejected = False
    try:
        WorkerRegistry([new], new.approval_sha256).resolve(old_binding)
    except ReplayError:
        old_worker_missing_rejected = True
    else:
        old_worker_missing_rejected = False
    if not (wrong_job_rejected and old_worker_missing_rejected):
        raise ValueError("saved_binding_not_fenced")
    report = {"status": "PASS_ISOLATED_DUAL_WORKER_ROUTE",
              "oldApprovalSHA256": old.approval_sha256, "oldPinsSHA256": old_meta[2],
              "newApprovalSHA256": new.approval_sha256, "newPinsSHA256": new_meta[2],
              "level": 17, "oldLevelSHA256": old_pin["sha256"],
              "newLevelSHA256": new_pin["sha256"],
              "oldOutcome": old_result["outcome"], "newOutcome": new_result["outcome"],
              "crossVersionJobRejected": wrong_job_rejected,
              "missingOldWorkerRejected": old_worker_missing_rejected,
              "scope": "Existing WorkerRegistry with actual local Windows workers; synthetic jobs only; no SDK126 service or production cutover.",
              "productionEnabled": False, "cutoverReady": False}
    path = ROOT / "Verification/Evidence/Review272/DualWorkerRoute.json"
    path.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


if __name__ == "__main__":
    result = check()
    print(json.dumps({"status": result["status"], "level": result["level"],
                      "crossVersionJobRejected": result["crossVersionJobRejected"]}))
