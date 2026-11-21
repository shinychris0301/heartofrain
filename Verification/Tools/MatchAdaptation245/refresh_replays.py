"""Bind the five existing campaign regression replays to current nine-column boards.

The old resource still had 11-column moves for Levels 21/28/49/50 and caused
the active native campaign validation to fail. Source replays below were
replayed by Unity's model solver; they are not player difficulty evidence.
"""

from __future__ import annotations

import hashlib
import json
from pathlib import Path

from build_campaign import ROOT


LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
REPORT = ROOT / "Verification/Evidence/Review228/NineColumnsSolver/CampaignSolver117.json"
TARGET = ROOT / "Unity/Assets/HeartOfTheRain/M48/Resources/HOTR_Playtests/Campaign_Replays.json"
REQUIRED = (21, 28, 36, 49, 50)


def main() -> None:
    rows = {item["level"]: item for item in json.loads(REPORT.read_text())["levels"]}
    runs = []
    for number in REQUIRED:
        row = rows[number]
        level_bytes = (LEVELS / f"C01_L{number:03d}.json").read_bytes()
        level = json.loads(level_bytes)
        assert row["levelSHA256"] == hashlib.sha256(level_bytes).hexdigest()
        assert row["status"] == "WIN_REPLAY_VERIFIED"
        replay = row["replay"]
        assert replay["level"] == number and replay["budget"] == level["movesProposal"]
        assert replay["expectedStatus"] == "Won" and 0 < len(replay["actions"]) <= replay["budget"]
        runs.append(replay)
    payload = {
        "milestone": "Nine-column Chapter 1 / native Unity replay-verified regression paths",
        "scope": "Five deterministic clears through current authored boards; no human balance claim.",
        "runs": runs,
    }
    TARGET.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
    print("Refreshed 5 campaign regression replays against active board hashes.")


if __name__ == "__main__":
    main()
