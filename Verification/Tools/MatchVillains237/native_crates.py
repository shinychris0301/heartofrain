"""Strict double-bar crate appearance for an unknown-cell planning fallback.

Reads pinned retained screenshots only; no device/window APIs or inputs.
Symbol A is an unswappable crate appearance, never HP or a removal prediction.
Existing plain/single-bar classifiers remain the caller's first authority.
"""
from __future__ import annotations

import hashlib
import math

import numpy as np
from PIL import Image

from native_violet import EVIDENCE, NEGATIVE_SAMPLES, VIOLET_SAMPLES, Sample
from play_visual_moves import feature_distance, patch_feature


NATIVE_FILE = ("ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
               "20261109T115829_284880800_BS_L008_Play_ThreeFreeStarters_after.png")
NATIVE_SHA256 = "8732830b0522b94fc68f9d504c380e44f2cb050cd46b72cea97091a06e5e2bf8"
LEGACY_FILE = "Windows/Screens/20261108T170136_844263500_L008_Opening_ThreeFreeBoosters_Settled.png"
LEGACY_SHA256 = "533dbc861eab85ef38a48bc0572d175f8e2488c345f2b1d243c82a4da8d0d452"
SINGLE_FILE = ("ADBBlueStacks/Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/"
               "20261109T100325_951027300_BS_L006_Play_NoStarters_after.png")
SINGLE_SHA256 = "9989ea5ae5b6cd0c6ca9ac3f1d41512e8f9954eb1bd9def08a31037d60943433"
DOUBLE_SAMPLES = tuple(Sample(NATIVE_FILE, NATIVE_SHA256, (90+90*c, 460+90*r), 90,
                              "DoubleBarCrateAppearance") for r, c in ((0, 0), (4, 1), (9, 0), (9, 1))) + tuple(
    Sample(LEGACY_FILE, LEGACY_SHA256, (106+52.5*c, 277+52.1*r), 52,
           "DoubleBarCrateAppearance") for r, c in ((0, 0), (9, 1)))
SINGLE_SAMPLES = tuple(Sample(SINGLE_FILE, SINGLE_SHA256, (90+90*c, 460+90*r), 90,
                              "SingleBarCrateAppearance") for r, c in ((4, 0), (4, 8), (7, 0), (7, 8)))


class KnownDoubleCrates:
    allow_fallback = False

    def __init__(self):
        self._pictures, self._hashes = {}, {}
        self.templates = [(sample, self._feature(sample)) for sample in DOUBLE_SAMPLES]
        self.negatives = [(sample, self._feature(sample))
                          for sample in NEGATIVE_SAMPLES + VIOLET_SAMPLES + SINGLE_SAMPLES]
        self.native_validation_evidence = [sample.proof() for sample in DOUBLE_SAMPLES if sample.cell_size == 90]
        self.native_validated = True

    def _picture(self, sample):
        if sample.file in self._hashes and self._hashes[sample.file] != sample.sha256:
            raise ValueError("Conflicting crate appearance source hash")
        if sample.file not in self._pictures:
            path = EVIDENCE / sample.file
            if hashlib.sha256(path.read_bytes()).hexdigest() != sample.sha256:
                raise ValueError("Pinned crate appearance source changed: " + sample.file)
            picture = Image.open(path).convert("RGB")
            expected = (900, 1600) if sample.cell_size == 90 else (567, 934)
            if picture.size != expected:
                raise ValueError("Pinned crate appearance geometry changed")
            self._pictures[sample.file], self._hashes[sample.file] = picture, sample.sha256
        return self._pictures[sample.file]

    def _feature(self, sample):
        return patch_feature(self._picture(sample), *sample.center, sample.cell_size)

    def classify(self, picture, x, y, cell_size=90):
        base = dict(accepted=False, strict=False, accepted_tier="rejected", symbol="A",
                    type="DoubleBarCrateAppearance", confidence=0., native_validated=True,
                    qualification="Unswappable appearance only; no HP, hit count or removal inference")
        if (picture.size not in ((900, 1600), (567, 934), (568, 934))
                or not all(math.isfinite(v) for v in (x, y, cell_size)) or not 12 <= cell_size <= 150):
            return {**base, "reason": "Unsupported crate sample geometry"}
        radius = cell_size*.45
        if x-radius-1 < 0 or y-radius-1 < 0 or x+radius+1 >= picture.width or y+radius+1 >= picture.height:
            return {**base, "reason": "Crate sample leaves supplied screenshot"}
        queries = [patch_feature(picture, x, y, cell_size, offset)
                   for offset in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1))]
        distance, ti = min((min(feature_distance(q, feature) for q in queries), i)
                           for i, (_, feature) in enumerate(self.templates))
        negative, ni = min((min(feature_distance(q, feature) for q in queries), i)
                           for i, (_, feature) in enumerate(self.negatives))
        margin = negative-distance
        brightness = float(np.median(queries[0][1][..., 2]))
        accepted = distance <= .075 and margin >= .025 and brightness >= .24
        return {**base, "accepted": accepted, "strict": accepted,
                "accepted_tier": "strict" if accepted else "rejected", "confidence": .96 if accepted else 0.,
                "confidence_qualification": "Strict appearance tier marker, not an accuracy probability",
                "template_distance": round(distance, 6), "alternative_distance": round(negative, 6),
                "best_margin": round(margin, 6), "value_median": round(brightness, 6),
                "evidence": self.templates[ti][0].proof(), "negative_evidence": self.negatives[ni][0].proof(),
                "reason": "Strict double-bar appearance" if accepted else "Distance, margin or bright-appearance gate failed"}
