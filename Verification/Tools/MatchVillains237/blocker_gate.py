"""Screen native blocker candidates with a conservative descriptor bound."""
import numpy as np
from play_visual_moves import patch_feature


class StrictBlockerGate:
    """Reject impossible visual matches before the full native classification."""

    def __init__(self, blockers):
        self.blockers = blockers
        positives = list(blockers.templates)
        for name, variants in vars(blockers).items():
            if name.startswith('strict_') and name.endswith('_variants'):
                positives.extend(variants)
        self.pooled = np.stack([self.pool(features) for _, features in positives])

    @staticmethod
    def pool(features):
        # A difference between patch means bounds the mean absolute difference.
        # Each of the 16 blocks has equal area in the 24 x 24 native descriptor.
        return np.stack([channel.reshape(4, 6, 4, 6, 3).mean(axis=(1, 3))
                         for channel in features])

    def matches(self, picture, x, y, pitch):
        for offset in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)):
            query = self.pool(patch_feature(picture, x, y, pitch, offset))
            error = np.abs(self.pooled - query).mean(axis=(2, 3, 4))
            lower = .70 * error[:, 0] + .15 * error[:, 1]
            if np.any(lower <= .07501):
                return self.blockers.classify(picture, x, y, pitch).get('strict_feature_match')
        return False
