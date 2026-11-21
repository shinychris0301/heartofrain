"""Keep the new candidate pinned to the seven locally revised openings."""

import unittest

from prepare_candidate import EXPECTED_CHANGED, candidate


class CatalogCandidateTests(unittest.TestCase):
    def test_only_locally_revised_levels_change(self):
        draft, report = candidate()
        self.assertEqual(report["changedSinceReview269"], EXPECTED_CHANGED)
        self.assertEqual(len(draft["levels"]), 50)
        self.assertEqual(draft["levels"][13]["moves"], 27)
        self.assertEqual(draft["levels"][13]["goals"], [
            {"family": "emerald", "count": 2},
            {"family": "violet", "count": 66}])
        self.assertFalse(report["hostedCatalogChanged"])
        self.assertFalse(report["workerApproved"])


if __name__ == "__main__":
    unittest.main()
