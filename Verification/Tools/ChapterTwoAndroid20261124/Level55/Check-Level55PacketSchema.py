"""Static packet rejection controls only; no Unity, ADB or player execution."""
import argparse
import copy
import hashlib
import json
import subprocess
import sys
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--native-directory", required=True)
    parser.add_argument("--definition", required=True)
    parser.add_argument("--output-directory", required=True)
    parser.add_argument("--queued-supplement", required=True)
    args = parser.parse_args()
    native = Path(args.native_directory).resolve()
    definition = Path(args.definition).resolve()
    output = Path(args.output_directory).resolve()
    assert all(str(path).lower().startswith("e:") for path in (native, definition, output))
    output.mkdir(parents=True, exist_ok=True)
    names = ["Coverage", "ComponentScenarios", "VaultCoverage", "VaultRenderWindows", "MotionCoverage", "EggCoverage", "ItemOwnershipCoverage"]
    paths = [native / (name + ".json") for name in names]
    paths.append(Path(args.queued_supplement).resolve())
    originals = {path: path.read_bytes() for path in paths}
    packets = [json.loads(originals[path].decode("utf-8-sig")) for path in paths]
    support = Path(__file__).with_name("BuildLevel55Support.py")
    def run(inputs, target):
        return subprocess.run([sys.executable, str(support), "merge-fixtures", *map(str, inputs), str(definition), str(target)], capture_output=True, text=True)
    positive = run(paths, output / "PositiveMerged.json")
    assert positive.returncode == 0, positive.stderr
    tests = []
    def reject(name, packet_index, mutation):
        value = copy.deepcopy(packets[packet_index])
        mutation(value)
        malformed = output / (name + ".json")
        malformed.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")
        inputs = list(paths)
        inputs[packet_index] = malformed
        result = run(inputs, output / (name + "_UNEXPECTED_ACCEPTANCE.json"))
        assert result.returncode != 0, "Malformed packet unexpectedly merged: " + name
        tests.append(dict(name=name, rejected=True, diagnostic=result.stderr.splitlines()[-1]))
    reject("MissingEggChannel", 5, lambda p: [case.pop("eggExpectations") for case in p["cases"]])
    reject("WrongEggFamily", 5, lambda p: next(e for case in p["cases"] for e in case["eggExpectations"]).__setitem__("family", "millcart"))
    reject("MissingMotionHold", 4, lambda p: next(e for case in p["cases"] for e in case["motionExpectations"]).pop("motionHoldFor"))
    reject("ForgedBornScope", 0, lambda p: p["cases"][0]["expectations"][0].__setitem__("sourceActorScope", "same_match_vault_created"))
    reject("DuplicateVaultCreditWindow", 3, lambda p: next(w for w in p["windows"] if w["contactIndices"])["contactIndices"].append(next(w for w in p["windows"] if w["contactIndices"])["contactIndices"][0]))
    reject("WrongVaultPacketBinding", 3, lambda p: p.__setitem__("vaultCoverageSHA256", "0" * 64))
    reject("ExpiredItemWorldWindow", 6, lambda p: next(o for case in p["cases"] for o in case["itemOwnershipExpectations"]).__setitem__("preHandoffStaticEnd", next(o for case in p["cases"] for o in case["itemOwnershipExpectations"])["worldHandoffGlobal"] + 1))
    reject("BorrowedItemFixture", 6, lambda p: next(o for case in p["cases"] for o in case["itemOwnershipExpectations"]).__setitem__("fixture", "ForgedOtherCase"))
    assert all(path.read_bytes() == value for path, value in originals.items())
    receipt = dict(status="PASS_STATIC_LEVEL55_PACKET_REJECTION_CONTROLS", scope="Explicit packet/schema/hash rejection checks using copied malformed inputs. No C# execution, Unity native/GPU, Android player or owner-approval claim.", positiveMerge=True, rejectedCases=len(tests), tests=tests, nativeInputs=[dict(path=str(path), sha256=hashlib.sha256(value).hexdigest()) for path, value in originals.items()], nativeInputsUnchanged=True)
    (output / "Verification.json").write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(dict(status=receipt["status"], rejectedCases=len(tests), nativeInputsUnchanged=True)))


if __name__ == "__main__":
    main()
