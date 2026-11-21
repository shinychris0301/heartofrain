"""The candidate builder must reject a catalog/file mismatch before making a project."""

import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch


SCRIPT = Path(__file__).with_name("prepare_candidate.py")
SPEC = importlib.util.spec_from_file_location("candidate_prepare272", SCRIPT)
MODULE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(MODULE)


class CandidatePreflightTests(unittest.TestCase):
    def test_current_draft_matches_all_authored_sources(self):
        sources, levels = MODULE.checked_inputs()
        self.assertEqual((len(sources), len(levels)), (15, 50))
        self.assertEqual({pin["columns"] for pin in levels}, {9})
        self.assertEqual({pin["rows"] for pin in levels}, {9, 10, 11})

    def test_tampered_draft_fails_before_project_creation(self):
        with tempfile.TemporaryDirectory(dir=MODULE.ROOT / ".verification-cache/Review272") as temp:
            catalog = Path(temp) / "draft.json"
            data = json.loads(MODULE.CATALOG.read_text(encoding="utf-8-sig"))
            data["levels"][0]["sourceSHA256"] = "0" * 64
            catalog.write_text(json.dumps(data), encoding="utf-8")
            output = Path(temp) / "Project"
            with patch.object(MODULE, "CATALOG", catalog), patch.object(MODULE, "OUTPUT", output):
                with self.assertRaisesRegex(ValueError, "draft_authored_level_mismatch"):
                    MODULE.prepare()
            self.assertFalse(output.exists())


if __name__ == "__main__":
    unittest.main()
