"""Qualify Review 294's actual Windows replay executable."""

import importlib.util
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
SCRIPT = ROOT / "Verification/Tools/Review293/qualify_candidate.py"
SPEC = importlib.util.spec_from_file_location("review293_qualify_for_294", SCRIPT)
MODULE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MODULE)
MODULE.BASE = ROOT / ".verification-cache/Review294"
MODULE.REPORT = ROOT / "Verification/Evidence/Review294/WorkerQualification.json"


if __name__ == "__main__":
    print(json.dumps(MODULE.qualify()))
