"""Cross-check every classified pair of reference frames against the coop cycle."""
from collections import Counter
import hashlib
import json
import subprocess

import imageio_ffmpeg

from level_reports import HERE, LEVELS, REFERENCE, check_frame, read

ROOT = HERE.parents[2]
BOOT = ROOT / "Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7110fe3f-ffca-4158-987a-7313e68bd45b"
MID = BOOT / "Screens/20261209T235054_428227800_Continuous_L462_A2_G0_6_after_0.png"
VIDEO = BOOT / "Video/MV237_20261209T235037_116290900_0001.mp4"
SETTLED = ROOT / ".verification-cache/Chapter10/Frames462/Settled.png"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    source = REFERENCE / "GoldenEggCollection.json"
    ledger = read(source)
    levels = {n: read(LEVELS / f"C10_L{n}.json") for n in ledger["source_levels"]}
    # Both affected pairs use the same screen grab while the Orb is still
    # clearing tiles. Read the actual intervening bank from the recording.
    SETTLED.parent.mkdir(exist_ok=True, parents=True)
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-nostdin", "-loglevel", "error", "-threads", "2",
                    "-ss", "17.65", "-i", str(VIDEO), "-frames:v", "1", "-y", str(SETTLED)], check=True)
    layout = read(REFERENCE / "Layouts/Level462.json")
    check_frame(dict(level=462, path=str(SETTLED), sha256=digest(SETTLED), coopBank=0), layout, levels[462])
    check_frame(dict(level=462, path=str(MID), sha256=digest(MID), coopBank=1), layout, levels[462])
    counts = Counter()
    recovered = []
    for row in ledger["observations"]:
        if not row.get("coop_banks"):
            continue
        n = row["level"]
        level = levels[n]
        bank = row["coop_banks"]
        turn = level["movesProposal"] - row["moves_before"]
        sources = level["obstacles"] + level.get("referenceVault", {}).get("payload", [])
        coops = {(level["rows"] - p["y"] - 1, p["x"]):p["color"] for p in sources if p["family"] == "coop"}
        period = max(2, 1 + max(coops.values()))
        for i, key in enumerate(("before", "after")):
            expected = {p for p,v in coops.items() if v == (turn+i) % period}
            actual = set(map(tuple, bank[key]))
            if ROOT / row["source_" + key] == MID:
                if n != 462 or turn+i != 6 or actual != {p for p,v in coops.items() if v == 1}:
                    raise ValueError("Unexpected mid-cascade frame")
                actual = {p for p,v in coops.items() if v == 0}
                recovered.append([turn,key])
            if expected != actual:
                raise ValueError(f"{n} attempt {row['attempt']} turn {turn} {key}")
        counts[n] += 1
    if sum(counts.values()) != ledger["coop_transitions"]["fully_classified"] or sorted(recovered) != [[5,"after"],[6,"before"]]:
        raise ValueError("Incomplete coverage")
    result = dict(sourceSHA256=digest(source), classified=sum(counts.values()), byLevel=dict(sorted(counts.items())),
                  unchanged=sum(counts.values())-len(recovered), resolvedOnVideo=len(recovered),
                  sharedFrame=MID.relative_to(ROOT).as_posix(), originalSHA256=digest(MID),
                  recording=VIDEO.relative_to(ROOT).as_posix(), recordingSHA256=digest(VIDEO), seconds=17.65,
                  frameSHA256=digest(SETTLED))
    (HERE / "Checks/HenCycles.json").write_text(json.dumps(result, indent=2)+"\n", encoding="utf-8")
    print(f"Matched {sum(counts.values())} reference transitions on {len(counts)} boards.")


if __name__ == "__main__":
    main()
