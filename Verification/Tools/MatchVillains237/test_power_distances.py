import unittest

import numpy as np

from play_visual_moves import feature_distance
from power_distances import PowerDistances


class PowerDistanceTests(unittest.TestCase):
    def test_best_offset_and_negative_match_scalar_distances_exactly(self):
        rng = np.random.default_rng(317)
        patch = lambda: tuple(rng.random((24, 24, 3), dtype=np.float32) for _ in range(2))
        templates = [{"feature": patch()} for _ in range(7)]
        templates.append(templates[1])
        negatives = [{"feature": patch()} for _ in range(4)]
        bank = PowerDistances(templates, negatives)
        offsets = [patch(), templates[1]["feature"], patch(), negatives[2]["feature"], patch()]
        scores, negative = bank.read(offsets)
        expected = [min(feature_distance(query, row["feature"]) for query in offsets) for row in templates]
        self.assertEqual(list(scores), expected)
        self.assertEqual(negative, min(feature_distance(query, row["feature"]) for query in offsets for row in negatives))
        self.assertEqual(scores[1], scores[-1])

