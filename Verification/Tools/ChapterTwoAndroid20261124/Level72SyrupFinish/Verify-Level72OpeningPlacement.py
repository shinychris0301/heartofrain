"""Compare each opening device coordinate independently with the authored level."""
from collections import Counter
import hashlib
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level072DeviceReview/ClusteredPlacementReview/SyrupFinishReview"
BUILD = REVIEW / "Android/Build072C"
DEVICE = BUILD / "Device"
LIVE = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L072.json"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def point(cell):
    return cell["x"], cell["y"]


def main():
    pin = read(BUILD / "ProductionSourceManifest.json")
    authored = BUILD / "FrozenNativeInputs/C02_L072.json"
    definition = read(authored)
    assert digest(authored) == digest(LIVE) == pin["definitionSHA256"]
    identity = read(BUILD / "ApkIdentity.json")
    installed = read(DEVICE / "InstalledApkIdentity.json")
    assert installed["versionCode"] == identity["versionCode"] == 51
    assert installed["installedSHA256"] == identity["sha256"]
    expected = {}
    for gem in definition["initialTiles"]:
        coordinate = point(gem)
        assert coordinate not in expected
        expected[coordinate] = {"family": "gem", "color": gem["color"]}
    for obstacle in definition["obstacles"]:
        root = point(obstacle)
        assert root not in expected
        family = obstacle["family"]
        expected[root] = {"family": family, "hp": obstacle["hp"]}
        if family == "syrupbottle":
            x, y = root
            horizontal = obstacle.get("horizontal", False)
            other = (x + 1, y) if horizontal else (x, y + 1)
            assert other not in expected
            expected[root]["orientation"] = "horizontal" if horizontal else "vertical"
            expected[root]["owner"] = list(root)
            expected[other] = {"family": family, "hp": obstacle["hp"], "owner": list(root)}
        else:
            assert family == "crate"
    assert set(expected) == {point(cell) for cell in definition["activeCells"]}
    board_rectangle = {(x, y) for x in range(definition["columns"]) for y in range(definition["rows"])}
    inactive = board_rectangle - expected.keys()
    assert len(expected) == 73 and len(inactive) == 8
    goals = {g["family"]: g["count"] for g in definition["goals"]}
    assert Counter(c["family"] for c in expected.values()) == {"gem": len(definition["initialTiles"]),
        "crate": goals["crate"], "syrupbottle": 2 * goals["syrupbottle"]}

    readings = [("InitialOpeningReport.json", "OpeningOs.png"),
                *[(f"RetryReport_{seed}.json", f"RetryOpening_{seed}Os.png") for seed in definition["retryOpeningSeeds"]],
                ("FinalManualReport.json", "FinalManualOpeningOs.png")]
    if (DEVICE / "ColdRestartAfterReplay.json").is_file():
        readings.append(("ColdStartFreshReport.json", "ColdStartOs.png"))
    samples = []
    for filename, image in readings:
        report, screenshot = DEVICE / filename, DEVICE / image
        opening = read(report)
        actual = {point(c): c for c in opening["cells"]}
        assert opening["activeCells"] == len(opening["cells"]) == len(actual) == len(expected)
        assert actual.keys() == expected.keys() and all(c["id"] > 0 for c in actual.values())
        assert board_rectangle - actual.keys() == inactive
        assert len({c["id"] for c in actual.values()}) == len(actual)
        assert opening["definitionSHA256"] == digest(authored)
        assert opening["level"] == 72 and opening["turn"] == 0 and opening["moves"] == definition["movesProposal"]
        assert opening["floor"] == goals["floor"] and not opening["coveredFloorCells"]
        for coordinate, placement in expected.items():
            displayed = actual[coordinate]
            assert displayed["family"] == placement["family"], coordinate
            for stage in ("color", "hp"):
                if stage in placement:
                    assert displayed[stage] == placement[stage], coordinate
            if "owner" in placement:
                assert displayed["ownerId"] == actual[tuple(placement["owner"])]["id"], coordinate
            else:
                assert displayed["ownerId"] == 0, coordinate
        samples.append({"report": filename, "reportSHA256": digest(report), "screenshot": image,
                        "screenshotSHA256": digest(screenshot), "seed": opening["seed"],
                        "cellsMatched": len(actual), "inactiveCellsMatched": len(inactive)})
    with (BUILD / "AndroidOpeningPlacement.json").open("x", encoding="utf-8") as stream:
        json.dump({"status": "PASS_LEVEL72_ANDROID_AUTHORED_PLACEMENT", "definitionSHA256": digest(authored),
                   "sourceManifestSHA256": digest(BUILD / "ProductionSourceManifest.json"), "apkSHA256": identity["sha256"],
                   "coordinateOrigin": "bottom left", "openings": samples,
                   "inactiveCells": [{"x": x, "y": y} for x, y in sorted(inactive)],
                   "gems": [{"x": x, "y": y, **cell} for (x, y), cell in sorted(expected.items()) if cell["family"] == "gem"],
                   "crates": [{"x": x, "y": y, **cell} for (x, y), cell in sorted(expected.items()) if cell["family"] == "crate"],
                   "bottles": [{"x": x, "y": y, **cell} for (x, y), cell in sorted(expected.items()) if "orientation" in cell],
                   "activeCells": len(expected), "cellComparisons": len(expected) * len(samples),
                   "inactiveCellComparisons": len(inactive) * len(samples), "mismatches": 0},
                  stream, indent=2)
        stream.write("\n")
    print(f"All {len(expected) * len(samples)} opening cell coordinates and footprints match the authored Level 72.")


if __name__ == "__main__":
    main()
