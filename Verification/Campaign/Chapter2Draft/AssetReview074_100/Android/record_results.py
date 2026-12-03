"""Publish completed Android touch evidence after comparing it with current assets and Unity routes."""
import argparse
import json
from pathlib import Path
import shutil

from build_player import DRAFT, HERE, ROOT, sha, write


def read(path):
    return json.loads(path.read_bytes())


def record(run):
    evidence = run / "Evidence"
    package = read(evidence / "Apk.json")
    assert sha(Path(package["apk"])) == package["sha256"]
    assert sha(evidence / "CompiledInputs.json") == package["compiledInputsSHA256"]
    assert all(sha(ROOT / path) == digest for path, digest in read(evidence / "CompiledInputs.json").items())
    native = read(HERE.parent / "GameplayResults.json")
    assert native["status"] == "PASS"
    routes = {(r["level"], r["seed"]): r for r in read(run / "ProbeSource/CheckedRoutes.json")["runs"]}
    models = {(r["level"], r["seed"]): r for r in native["routes"]}

    def check(level, device_row, source):
        path = source / f"Level{level}.json"
        assert sha(path) == device_row["touchRecordSHA256"]
        assert sha(source / f"Level{level}.png") == device_row["openingPngSHA256"]
        moves = routes[level, device_row["seed"]]["actions"]
        model = models[level, device_row["seed"]]
        assert model["won"] and model["moves"] == device_row["moves"] == len(moves)
        assert sha(DRAFT / f"C02_L{level:03}.json") == model["definitionSHA256"] == device_row["sourceSHA256"]
        observed = read(path)
        assert len(observed) == len(moves) + 1 and model["openingFingerprint"] == observed[0]["fingerprint"]
        for i, action in enumerate(moves):
            assert observed[i]["fingerprint"] == action["before"] and observed[i + 1]["fingerprint"] == action["after"]
            assert observed[i]["kind"] == action["kind"] and observed[i + 1]["moves"] == observed[i]["moves"] - 1
        assert observed[-1]["status"] == "Won" and observed[-1]["remainingGoals"] == 0
        return observed

    source = evidence / "Touch"
    rows, traces = {}, {}
    for name in sorted(source.glob("DeviceRunFrom*.json")):
        result = read(name)
        assert result["apkSHA256"] == package["sha256"]
        for row in result["levels"]:
            n = row["level"]
            traces[str(n)] = check(n, row, source)
            rows[n] = row
    assert sorted(rows) == list(range(74, 101))
    retry_seed = read(DRAFT / "C02_L098.json")["retryOpeningSeeds"][0]
    retry_folder = evidence / f"Retry98_{retry_seed}"
    retry_run = read(retry_folder / "DeviceRunFrom98.json")
    assert retry_run["apkSHA256"] == package["sha256"]
    retry = retry_run["levels"][0]
    assert retry["level"] == 98 and retry["seed"] == retry_seed
    traces["98-retry"] = check(98, retry, retry_folder)
    recovery = {}
    if retry_seed == 198276:
        recovered = retry_folder / "Retry98Recovered.png"
        assert traces["98-retry"][3]["status"] == "Playing" and traces["98-retry"][3]["moves"] == 20
        shutil.copy2(recovered, HERE / recovered.name)
        recovery["retryRecoveredImageSHA256"] = sha(recovered)
    for name in ("Apk.json", "CompiledInputs.json", "UnityExportReceipt.json"):
        shutil.copy2(evidence / name, HERE / name)
    for n in (81, 91):
        shutil.copy2(source / f"Level{n}.png", HERE / f"Level{n}.png")
    write(HERE / "TouchRecords.json", traces)
    write(HERE / "DeviceResults.json", {
        "status": "PASS", "package": package["package"], "apkSHA256": package["sha256"],
        "compiledInputsSHA256": package["compiledInputsSHA256"], "touchRecordsSHA256": sha(HERE / "TouchRecords.json"),
        "unity": result["unity"], "android": result["android"], "serial": result["serial"], "graphics": result["graphics"],
        "scope": result["scope"], "apk": package["apk"], "rawEvidence": str(evidence),
        "levels": [rows[n] for n in sorted(rows)], "retry98": retry, **recovery,
    })


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    record(parser.parse_args().output.resolve())
