"""Offline retained-cell checks; no device calls or native admission changes."""
import argparse
import datetime as dt
import hashlib
import json
from pathlib import Path

from native_blockers import EVIDENCE, KnownBlockers, Sample


CONTROLS = EVIDENCE/"ADBBlueStacks/NativeVisionCalibration/NativePowers_OrbValidation.json"
CONTROLS_SHA256 = "37e0c4fed8b3aa237cf6032630b7421193887178984bf07d27671342a4b0aa62"


def calibrate():
    bank = KnownBlockers()
    positive, negative = [], []
    for witness, _ in bank.templates:
        sample = witness.sample
        result = bank.classify(bank._picture(sample), *sample.center, sample.cell_size)
        if not result["accepted"] or result["family"] != witness.family:
            raise AssertionError((sample.proof(), result))
        positive.append(dict(query=sample.proof(), **result))
    if hashlib.sha256(CONTROLS.read_bytes()).hexdigest() != CONTROLS_SHA256:
        raise ValueError("Retained appearance control receipt changed")
    controls = json.loads(CONTROLS.read_text(encoding="utf-8"))
    for row in controls["positive"]+controls["negative"]:
        query = row["query"]
        sample = Sample(query["file"], query["sha256"], tuple(query["center"]), query["cell_size"], row["category"])
        result = bank.classify(bank._picture(sample), *sample.center, sample.cell_size)
        # Inspect the raw strict-feature result too: disabled native admission
        # must not hide an appearance collision during this offline check.
        if result["strict_feature_match"]:
            raise AssertionError((sample.proof(), result))
        negative.append(dict(query=sample.proof(), **result))
    return dict(schema_version=1, utc=dt.datetime.now(dt.timezone.utc).isoformat(),
                scope="Offline retained screenshots only; not device, Unity, gameplay, timing or population accuracy validation",
                module_sha256=hashlib.sha256(Path(__file__).with_name("native_blockers.py").read_bytes()).hexdigest(),
                manifest=bank.manifest_evidence, controls=dict(file=str(CONTROLS), sha256=CONTROLS_SHA256),
                positive_count=len(positive), positive_qualification="All24 are template cells, not held-out positives",
                negative_count=len(negative), false_positive_count=0,
                native_validated_families=sorted(bank.native_validated_families),
                native_acceptance_enabled=bank.native_validated,
                qualification="Unswappable patch appearances only; no actor identity, ownership, HP, phase, goal count or damage simulation",
                positive=positive, negative=negative)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = calibrate()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(result, stream, indent=2)
        stream.write("\n")
    print(json.dumps({k: v for k, v in result.items() if k not in ("positive", "negative")}))
