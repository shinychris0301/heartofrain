import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest import mock

import archive_worker_vps as target

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "Backend"))


class ArchiveWorkerTests(unittest.TestCase):
    def test_verified_archive_is_inactive_and_single_use(self):
        with tempfile.TemporaryDirectory(prefix="review271-") as root:
            root = Path(root)
            backend = root / "Backend"
            catalog_dir = backend / "config"
            catalog_dir.mkdir(parents=True)
            jobs = root / "data" / "replay-jobs"
            jobs.mkdir(parents=True)
            worker = root / "source-worker"
            level_dir = worker / "ReplayPins" / "Levels"
            level_dir.mkdir(parents=True)
            (worker / "PinnedReplayWorker.exe").write_bytes(b"fixture only")
            pins = []
            catalog = []
            for level in range(1, 51):
                name = f"C01_L{level:03}.json"
                path = level_dir / name
                path.write_text(json.dumps({"level": level}), encoding="utf-8")
                digest = target.sha(path)
                pins.append({"level": level, "id": f"C01_L{level:03}", "path": f"Levels/{name}",
                             "sha256": digest, "moves": 25})
                catalog.append({"level": level, "configHash": digest, "moves": 25})
            pin_file = worker / "ReplayPins" / "manifest.json"
            pin_file.write_text(json.dumps({"version": 1, "unity": "2022.3.62f3", "levels": pins}), encoding="utf-8")
            catalog_file = catalog_dir / "levels.json"
            catalog_file.write_text(json.dumps({"levels": catalog}), encoding="utf-8")
            files = {path.relative_to(worker).as_posix(): target.sha(path)
                     for path in worker.rglob("*") if path.is_file()}
            approval = root / "approval.json"
            approval.write_text(json.dumps({"version": 1, "kind": "PinnedUnityReplayWorker",
                "unity": "2022.3.62f3", "executable": "PinnedReplayWorker.exe",
                "pins": "ReplayPins/manifest.json", "files": files}), encoding="utf-8")
            manifest = root / "staging-manifest.json"
            manifest.write_text(json.dumps({"dataDirectory": str(jobs.parent), "replay": {
                "enabled": True, "bundle": str(worker), "approvalFile": str(approval),
                "approvalSHA256": target.sha(approval)}}), encoding="utf-8")
            output = root / "archive"
            with mock.patch.multiple(target, APPROVAL=target.sha(approval), PINS=target.sha(pin_file),
                                     CATALOG=target.sha(catalog_file), LEVEL17=pins[16]["sha256"]):
                original_catalog = catalog_file.read_bytes()
                catalog_file.write_bytes(original_catalog + b" ")
                with self.assertRaisesRegex(RuntimeError, "hosted_worker_or_catalog_changed"):
                    target.archive(manifest, backend, output)
                self.assertFalse(output.exists())
                catalog_file.write_bytes(original_catalog)
                receipt = target.archive(manifest, backend, output)
                self.assertEqual(receipt["status"], "verified_inactive_worker_archive")
                self.assertFalse(receipt["serviceChanged"])
                self.assertFalse(receipt["databaseChanged"])
                self.assertEqual(target.sha(output / "approval.json"), target.sha(approval))
                self.assertEqual(target.sha(output / "Worker" / "ReplayPins" / "manifest.json"), target.sha(pin_file))
                self.assertEqual(json.loads((output / "receipt.json").read_text())["workerFiles"], len(files))
                with self.assertRaisesRegex(RuntimeError, "archive_destination_exists"):
                    target.archive(manifest, backend, output)


if __name__ == "__main__":
    unittest.main()
