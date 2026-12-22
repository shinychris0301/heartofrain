"""Cross-check the two Unity runs, compiled baseline and turn clocks."""
import csv
import hashlib
import io
import json
from pathlib import Path
import zipfile


HERE = Path(__file__).resolve().parent


def read(source, trial):
    return [d for d in csv.DictReader(io.StringIO(source.decode("utf-8-sig"))) if int(d["trial"]) == trial]


def report():
    baseline = json.loads((HERE.parent / "BeforeTracks.json").read_bytes())
    proof = {}
    for version in ("Before", "After"):
        folder = HERE / version
        receipt = json.loads((folder / "Capture.json").read_bytes())
        assert (receipt["assemblySHA256"] == baseline["assemblySha256"]) == (version == "Before")
        for key, spec in (receipt["clips"] | receipt["stills"]).items():
            assert hashlib.sha256((folder / key).read_bytes()).hexdigest() == spec["sha256"]
        proof[version] = []
        for trial, event, key in [(78, "emerald", "emeraldSleeveChip419"), (33, "camera", "cameraBindingHalo")]:
            with zipfile.ZipFile(folder / "Draws.zip") as z:
                draws = read(z.read("Draws.csv"), trial)
            clock = read((folder / "Clock.csv").read_bytes(), trial)
            samples = read((folder / "Samples.csv").read_bytes(), trial)
            model = read((folder / "Model.csv").read_bytes(), trial)
            stamp = lambda e: float(next(r for r in clock if r["event"] == e)["seconds"])
            assert int(model[0]["step"]) < int(model[1]["step"]) and model[0]["kind"] == "unroll"
            bodies = {int(r["frame"]) for r in draws if r["key"] == "blueprint"}
            fx = [r for r in draws if r["key"] == key]
            onset = min(int(r["frame"]) for r in fx)
            overlap = {int(r["frame"]) for r in fx} & bodies
            assert bool(overlap) == (version == "Before")
            if version == "After":
                assert abs(stamp(event) - stamp("unroll") - .19) < .0001
            evidence = {"trial": trial, "event": event, "roll": stamp("unroll"),
                        "hit": stamp(event), "delta": round(stamp(event) - stamp("unroll"), 6),
                        "lastPaperSample": max(bodies), "firstDraw": onset, "key": key,
                        "firstDrawAge": float(samples[onset]["rollAge"]),
                        "framesWithEffectAndAnyPaper": len(overlap)}
            print(version, evidence)
            proof[version].append(evidence)
    assert (HERE / "Before/Model.csv").read_bytes() == (HERE / "After/Model.csv").read_bytes()
    (HERE / "Comparison.json").write_text(json.dumps(proof, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    report()
