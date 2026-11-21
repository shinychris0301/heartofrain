"""Keep historical Level 14 attempts on their original worker in isolation."""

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
    new_root = ROOT / ".verification-cache/Review294"
    old_approval = old_root / "ProofRuns/27891d602a644d7b9afb15cf6af28074/Local_Approval.json"
    new_approval = new_root / "Local_Approval.json"
    if sha(old_approval) != "cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43":
        raise ValueError("retained historical worker changed")
    (new_root / "OldRouteJobs").mkdir(exist_ok=True)
    (new_root / "NewRouteJobs").mkdir(exist_ok=True)
    old = ApprovedWorker(old_root / "Worker", old_approval, sha(old_approval),
                         new_root / "OldRouteJobs", enabled=True)
    new = ApprovedWorker(new_root / "Worker", new_approval, sha(new_approval),
                         new_root / "NewRouteJobs", enabled=True)
    old_meta, new_meta = old._verify_bundle(), new._verify_bundle()
    old_pin, new_pin = old_meta[1]["levels"][13], new_meta[1]["levels"][13]
    if old_pin["sha256"] == new_pin["sha256"]:
        raise ValueError("Level 14 old and new pins must differ")
    registry = WorkerRegistry([old, new], new.approval_sha256)
    old_binding = AttemptVersion(old.approval_sha256, old_meta[2], 14,
                                 old_pin["sha256"], old_pin["moves"])
    new_binding = registry.reserve_binding(14, new_pin["sha256"], new_pin["moves"])
    old_result = registry.run(old_binding, job(old_binding, 29401))["result"]
    new_result = registry.run(new_binding, job(new_binding, 29402))["result"]
    if (old_result["outcome"] != "Playing" or new_result["outcome"] != "Playing"
            or old_result["levelSHA256"] != old_pin["sha256"]
            or new_result["levelSHA256"] != new_pin["sha256"]):
        raise ValueError("Level 14 route result mismatch")
    try:
        registry.run(old_binding, job(new_binding, 29403))
    except ReplayError:
        cross_rejected = True
    else:
        cross_rejected = False
    try:
        WorkerRegistry([new], new.approval_sha256).resolve(old_binding)
    except ReplayError:
        missing_old_rejected = True
    else:
        missing_old_rejected = False
    if not cross_rejected or not missing_old_rejected:
        raise ValueError("historical attempt fencing failed")
    result = {"status": "PASS_LEVEL14_ISOLATED_DUAL_WORKER_ROUTE",
              "oldLevelSHA256": old_pin["sha256"], "newLevelSHA256": new_pin["sha256"],
              "oldOutcome": old_result["outcome"], "newOutcome": new_result["outcome"],
              "crossVersionJobRejected": cross_rejected,
              "missingOldWorkerRejected": missing_old_rejected,
              "scope": "Actual Windows workers and synthetic jobs; no hosted service or player history changed.",
              "productionEnabled": False}
    path = ROOT / "Verification/Evidence/Review294/DualWorkerRoute.json"
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    return result


if __name__ == "__main__":
    print(json.dumps(check()))
