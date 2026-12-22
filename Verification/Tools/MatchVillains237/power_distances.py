"""Batch the existing RGB and circular-HSV patch distances across a fixed template bank."""
import numpy as np


class PowerDistances:
    def __init__(self, templates, negatives):
        examples = [*templates, *negatives]
        self.positive_count = len(templates)
        self.negative_count = len(negatives)
        self.rgb = np.stack([e["feature"][0] for e in examples])
        self.hsv = np.stack([e["feature"][1] for e in examples])

    def read(self, queries):
        best = np.full(len(self.rgb), np.inf)
        for rgb, hsv in queries:
            rgb_error = np.abs(self.rgb-rgb).mean(axis=(1, 2, 3)).astype(np.float64)
            hsv_error = np.abs(self.hsv-hsv).mean(axis=(1, 2, 3)).astype(np.float64)
            np.minimum(best, .70*rgb_error + .30*hsv_error/2, out=best)
        return best[:self.positive_count], float(best[self.positive_count:].min())
