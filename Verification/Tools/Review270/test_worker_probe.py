import hashlib
import json
from pathlib import Path
import tempfile
import unittest

from probe_hosted_worker import _backup_versions


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


class WorkerBackupInventoryTests(unittest.TestCase):
    def test_backup_hash_chain_must_be_consistent(self):
        with tempfile.TemporaryDirectory(prefix="review270-") as root:
            folder = Path(root) / "backup"
            folder.mkdir()
            level = b'{"level":17}'
            pins = json.dumps({"levels": [{}] * 16 + [{"sha256": sha(level)}]}).encode()
            approval = json.dumps({"files": {"ReplayPins/manifest.json": sha(pins),
                                              "ReplayPins/Levels/C01_L017.json": sha(level)}}).encode()
            manifest = json.dumps({"replay": {"approvalSHA256": sha(approval)}}).encode()
            for name, raw in (("C01_L017.json", level), ("pins.json", pins),
                              ("approval.json", approval), ("staging-manifest.json", manifest)):
                (folder / name).write_bytes(raw)
            self.assertTrue(_backup_versions(Path(root))[0]["internallyConsistent"])
            (folder / "C01_L017.json").write_bytes(b"altered")
            self.assertFalse(_backup_versions(Path(root))[0]["internallyConsistent"])


if __name__ == "__main__":
    unittest.main()
