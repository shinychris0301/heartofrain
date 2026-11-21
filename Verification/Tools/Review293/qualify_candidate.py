"""Exercise the new 50-level worker, including the phone-tested Level 14 path."""

import importlib.util
import json
from pathlib import Path
import re
import sys


ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "Backend"))
from hotr_backend.replay_contract import ApprovedWorker  # noqa: E402

BASE = ROOT / ".verification-cache/Review293"
REPORT = ROOT / "Verification/Evidence/Review293/WorkerQualification.json"
PHONE = ROOT / "Verification/Evidence/Review292/Android/Phone/Review292_DeviceChecks.json"


def module(path: Path, name: str):
    spec = importlib.util.spec_from_file_location(name, path)
    loaded = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(loaded)
    return loaded


def phone_actions(turns: list[dict]) -> list[dict]:
    actions = []
    for index, turn in enumerate(turns):
        match = re.fullmatch(r"(swap|tap) (\d+)/(\d+)(?: to (\d+)/(\d+))?", turn["action"])
        if not match or (match[1] == "swap") != (match[4] is not None):
            raise ValueError("unrecognized phone action")
        actions.append({"index": index, "kind": "Swap" if match[1] == "swap" else "Tap",
                        "ax": int(match[2]), "ay": int(match[3]),
                        "bx": int(match[4]) if match[4] else -1,
                        "by": int(match[5]) if match[5] else -1,
                        "tool": -1, "movesAfter": 0, "receiptId": ""})
    return actions


def qualify() -> dict:
    older = module(ROOT / "Verification/Tools/Review272/qualify_candidate.py",
                   "review272_qualification")
    older.BASE = BASE
    older.BUNDLE = BASE / "Worker"
    older.APPROVAL = BASE / "Local_Approval.json"
    older.REPORT = REPORT
    baseline = older.qualify()
    phone = json.loads(PHONE.read_text(encoding="utf-8-sig"))
    if phone["status"] != "PASS_LEVEL14_VIOLET_ANDROID" or len(phone["turns"]) != 11:
        raise ValueError("Level 14 phone evidence changed")
    pins_path = BASE / "Worker/ReplayPins/manifest.json"
    pins = json.loads(pins_path.read_text(encoding="utf-8-sig"))
    pin = pins["levels"][13]
    worker = ApprovedWorker(BASE / "Worker", BASE / "Local_Approval.json",
                            older.sha(BASE / "Local_Approval.json"), BASE / "Jobs", enabled=True)
    output = worker.run(older.job(pin, older.sha(pins_path), pin["tileSeed"],
                                phone_actions(phone["turns"])))['result']
    if (output["outcome"] != "Won" or output["moves"] != 16
            or output["actions"] != 11 or output["remainingGoals"] != 0):
        raise ValueError("Level 14 phone path disagrees with Windows replay worker")
    baseline["phoneLevel14Replay"] = {
        "actions": output["actions"], "movesLeft": output["moves"],
        "outcome": output["outcome"], "checkpointSHA256": output["checkpointSHA256"]}
    baseline["scope"] = ("Actual Unity 2022 Windows worker: 50 synthetic openings, five "
                         "retained clear paths and the isolated phone Level 14 actions. "
                         "No hosted API, production catalog, or player settlement changed.")
    REPORT.write_text(json.dumps(baseline, indent=2) + "\n", encoding="utf-8")
    return {"status": baseline["status"], "openings": len(baseline["openings"]),
            "knownClearPaths": len(baseline["knownClearPaths"]),
            "phoneLevel14Replay": baseline["phoneLevel14Replay"]}


if __name__ == "__main__":
    print(json.dumps(qualify()))
