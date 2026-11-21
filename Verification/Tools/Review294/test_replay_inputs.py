"""Guard exact phone actions before passing them to the replay worker."""

import json
from pathlib import Path
import sys
import unittest


HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "Review293"))
from qualify_candidate import phone_actions  # noqa: E402


class ReplayInputTests(unittest.TestCase):
    def test_level14_phone_actions_are_complete(self):
        root = HERE.parents[2]
        path = root / "Verification/Evidence/Review292/Android/Phone/Review292_DeviceChecks.json"
        phone = json.loads(path.read_text(encoding="utf-8-sig"))
        actions = phone_actions(phone["turns"])
        self.assertEqual(len(actions), 11)
        self.assertEqual(actions[-1]["kind"], "Tap")
        self.assertEqual([action["index"] for action in actions], list(range(11)))

    def test_reject_malformed_or_incomplete_swap(self):
        for action in ("swap 0/0", "tap 0/0 to 1/0", "swap 0/0 to 1/0 trailing"):
            with self.subTest(action=action), self.assertRaises(ValueError):
                phone_actions([{"action": action}])


if __name__ == "__main__":
    unittest.main()
