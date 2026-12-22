"""Collect a redacted receipt from the isolated Unity reward review."""
from hashlib import sha256
import json
from pathlib import Path
import re

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[3]
VERIFY = PROJECT / ".verification-cache/Chapter10/Verify"
REFERENCE = PROJECT / "Verification/Evidence/MatchVillains237/Derived/Campaign401_500"
LAYOUT = json.loads((REFERENCE / "Layouts/Level500.json").read_bytes())
SHOTS = (PROJECT / LAYOUT["reviewed_source"]["file"]).parent


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def source(fragment):
    path, = SHOTS.glob("*_L500" + fragment + ".png")
    return dict(file=path.relative_to(PROJECT).as_posix(), sha256=digest(path))


def main():
    log = (VERIFY / "Unity.log").read_text("utf-8", errors="replace")
    assert "Initialize engine version: 2022.3.62f3" in log and "CHAPTER10_VERIFIED" in log
    match = re.search(r"CHAPTER10_REWARD_OK opening=(\d+) moves=(\d+) earned=(\d+) awarded=(\d+) replay=(\d+) starters=(\d+)", log)
    assert match
    opening, moves, earned, paid, replay, starters = map(int, match.groups())
    assert (opening, moves, paid, replay, starters) == (20, 18, earned + 50, 0, 4)
    disk = max((VERIFY / "RewardService").glob("*/profile.json"), key=lambda file: file.stat().st_mtime_ns)
    envelope = json.loads(disk.read_bytes())
    assert sha256(envelope["payload"].encode()).hexdigest() == envelope["sha256"].lower()
    profile = json.loads(envelope["payload"])
    assert profile["completed"] == 500
    assert [(a["state"], a["firstClear"], a["awardedCoins"]) for a in profile["attempts"]] == [
        ("Won", True, paid), ("Won", False, 0)]
    sources = dict(preview=source("_OpenPrelevel_after"), opening=source("_OpeningReview_7"),
                   afterTap=source("_A1_G0_1_after_4"), afterPair=source("_A1_G0_2_after_2"),
                   lastFlight=source("_A1_G0_18_after_0"), welcome=source("ClaimJungleWelcome_after"),
                   credited=source("VerifiedNextHome"))
    assert sources["opening"] == LAYOUT["reviewed_source"]
    result = dict(host="Unity Editor 2022.3.62f3", logSHA256=digest(VERIFY / "Unity.log"),
                  definitionSHA256=digest(PROJECT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L500.json"),
                  openingCoinsAfterTap=opening, moves=moves, earned=earned, firstAward=paid,
                  replayAward=replay, savedCoins=profile["coins"], startersRestored=starters, sources=sources)
    (HERE / "UnityReward.json").write_text(json.dumps(result, indent=2)+"\n", encoding="utf-8")
    print(match.group())


if __name__ == "__main__":
    main()
