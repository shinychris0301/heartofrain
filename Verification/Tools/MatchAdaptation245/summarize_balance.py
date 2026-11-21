"""Compare equal-seed Unity model samples before and after the FTUE retune.

The agent policies are random and bounded objective search; this report is a
regression signal, not a human win-rate or competitor parity estimate.
"""

from __future__ import annotations

import hashlib
import json

from build_campaign import OUTPUT, ROOT


EVIDENCE = OUTPUT.parent


def rows(name: str) -> dict[int, dict]:
    report = json.loads((EVIDENCE / name / "CampaignSolver117.json").read_text())
    assert report["errors"] == 0
    return {row["level"]: row for row in report["levels"]}


def main() -> None:
    before = rows("BalanceSamplingPrior")
    final = rows("BalanceSamplingFinal")
    result = {"scope": "Eight equal-seed automated Unity model trials per level; not a human playtest.", "levels": []}
    for number in range(1, 11):
        current = final[number]
        payload = (OUTPUT / f"C01_L{number:03d}.json").read_bytes()
        assert current["levelSHA256"] == hashlib.sha256(payload).hexdigest()
        old = before[number]
        assert [t["seed"] for t in old["trials"]] == [t["seed"] for t in current["trials"]]
        prior_wins = sum(t["status"] == "Won" for t in old["trials"])
        current_wins = sum(t["status"] == "Won" for t in current["trials"])
        result["levels"].append({
            "level": number, "hash": current["levelSHA256"], "trials": 8,
            "priorWins": prior_wins, "currentWins": current_wins,
        })
    result["priorWins"] = sum(row["priorWins"] for row in result["levels"])
    result["currentWins"] = sum(row["currentWins"] for row in result["levels"])
    assert all(row["currentWins"] >= row["priorWins"] for row in result["levels"])
    assert result["currentWins"] > result["priorWins"]
    (EVIDENCE / "BalanceComparison.json").write_text(json.dumps(result, indent=2) + "\n")
    print(f"Same-seed model clears: {result['priorWins']}/80 to {result['currentWins']}/80; no sampled level regressed.")


if __name__ == "__main__":
    main()
