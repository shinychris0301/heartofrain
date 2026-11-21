"""Exercise the isolated draft Unity replay worker without touching live data."""

import hashlib
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Backend"))
from hotr_backend.replay_contract import ApprovedWorker, ReplayError  # noqa: E402

BASE = ROOT / ".verification-cache/Review272"
BUNDLE = BASE / "Worker"
APPROVAL = BASE / "Local_Approval.json"
REPORT = ROOT / "Verification/Evidence/Review272/CandidateQualification.json"
CORPUS = ROOT / "Unity/Assets/HeartOfTheRain/M48/Resources/HOTR_Playtests/Campaign_Replays.json"


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def require(ok, code):
    if not ok:
        raise ValueError(code)


def job(pin, pins_sha, seed, actions):
    level = pin["level"]
    return {"version": 1, "level": level, "initialMoves": pin["moves"],
            "seed": seed, "jobId": f"{level:032x}",
            "playerId": "a" * 32, "attemptId": f"{level + 100:032x}",
            "pinsSHA256": pins_sha, "levelSHA256": pin["sha256"],
            "startReceiptId": "wallet/" + "b" * 64,
            "starting": [0, 0, 0, 0], "actions": actions, "receipts": []}


def translated(actions):
    result = []
    for index, item in enumerate(actions):
        kind = {"swap": "Swap", "tap": "Tap"}.get(item["kind"])
        require(kind is not None, "unsupported_corpus_action")
        result.append({"index": index, "kind": kind,
                       "ax": item["ax"], "ay": item["ay"],
                       "bx": item["bx"] if kind == "Swap" else -1,
                       "by": item["by"] if kind == "Swap" else -1,
                       "tool": -1, "movesAfter": 0, "receiptId": ""})
    return result


def qualify():
    require(ROOT.drive.upper() == "E:" and BASE.drive.upper() == "E:", "e_drive_required")
    build = json.loads((BASE / "Build.json").read_text(encoding="utf-8-sig"))
    require(build["status"] == "PASS_PINNED_WINDOWS_REPLAY_BUILD"
            and build["unity"] == "2022.3.62f3"
            and build["errors"] == 0, "native_worker_build_required")
    pins_path = BUNDLE / "ReplayPins/manifest.json"
    pins_sha = sha(pins_path)
    require(build["pinsSHA256"] == pins_sha, "build_pins_mismatch")
    pins = json.loads(pins_path.read_text(encoding="utf-8-sig"))
    require(pins["unity"] == "2022.3.62f3" and len(pins["levels"]) == 50,
            "candidate_pins_invalid")
    for pin in pins["levels"]:
        relative = f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/{pin['id']}.json"
        require(sha(ROOT / relative) == pin["sha256"]
                and sha(BUNDLE / "ReplayPins" / pin["path"]) == pin["sha256"],
                "candidate_level_changed")
    for item in pins["sources"]:
        require(sha(ROOT / item["path"]) == item["sha256"], "candidate_source_changed")
    files = {path.relative_to(BUNDLE).as_posix(): sha(path)
             for path in sorted(BUNDLE.rglob("*")) if path.is_file()}
    approval = {"version": 1, "kind": "PinnedUnityReplayWorker", "unity": "2022.3.62f3",
                "executable": "PinnedReplayWorker.exe", "pins": "ReplayPins/manifest.json",
                "files": files}
    raw = (json.dumps(approval, sort_keys=True, indent=2) + "\n").encode("utf-8")
    if APPROVAL.exists():
        require(APPROVAL.read_bytes() == raw, "candidate_approval_changed")
    else:
        APPROVAL.write_bytes(raw)
    jobs = BASE / "Jobs"
    jobs.mkdir(exist_ok=True)
    worker = ApprovedWorker(BUNDLE, APPROVAL, sha(APPROVAL), jobs, enabled=True)
    worker._verify_bundle()
    results = []
    for pin in pins["levels"]:
        output = worker.run(job(pin, pins_sha, pin["tileSeed"], []))["result"]
        require(output["level"] == pin["level"] and output["actions"] == 0,
                "opening_replay_mismatch")
        results.append({"level": pin["level"], "openingOutcome": output["outcome"],
                        "remainingGoals": output["remainingGoals"]})
    clears = []
    corpus = json.loads(CORPUS.read_text(encoding="utf-8-sig"))
    for run in corpus["runs"]:
        pin = pins["levels"][run["level"] - 1]
        output = worker.run(job(pin, pins_sha, run["seed"], translated(run["actions"])))["result"]
        require(output["level"] == run["level"] and output["outcome"] == run["expectedStatus"]
                and output["actions"] == len(run["actions"]), "campaign_replay_outcome_mismatch")
        clears.append({"level": run["level"], "actions": output["actions"],
                       "outcome": output["outcome"], "checkpointSHA256": output["checkpointSHA256"]})
    report = {"status": "PASS_ISOLATED_WINDOWS_REPLAY_CANDIDATE",
              "scope": "Actual Windows Unity 2022 worker; synthetic jobs only; no Android, API, wallet, live catalog, or VPS cutover.",
              "catalogSHA256": json.loads((BASE / "Preparation.json").read_text())["catalogSHA256"],
              "pinsSHA256": pins_sha, "approvalSHA256": sha(APPROVAL),
              "bundleFiles": len(files), "openings": results, "knownClearPaths": clears,
              "productionEnabled": False, "cutoverReady": False}
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


if __name__ == "__main__":
    try:
        result = qualify()
        print(json.dumps({"status": result["status"], "openings": len(result["openings"]),
                          "knownClearPaths": len(result["knownClearPaths"])}))
    except (ValueError, ReplayError) as exc:
        print(json.dumps({"status": "FAIL_ISOLATED_WINDOWS_REPLAY_CANDIDATE",
                          "code": str(exc)}))
        raise SystemExit(1) from None
