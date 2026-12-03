"""Separate strict native Purple counter fallback from reviewed screenshots.

Legacy numeric descriptors remain untouched. This reader requires its own
bright Purple Moves-label proof, and retains the .075 digit/.025 margin gates.
"""
from __future__ import annotations

import hashlib
import itertools
from pathlib import Path

import numpy as np
from PIL import Image

from gold_native_digits import counter_faces
from native_moves_label import MovesLabelInspector
from read_hud import glyph


ROOT = Path(__file__).resolve().parents[3]
NATIVE = ROOT / "Verification/Evidence/MatchVillains237/ADBBlueStacks"
SOURCES = (
    (29, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T073413_463063800_BS_L001_A01_Tutorial_GreenDown_after.png', 'd5278afdcc97245327c3f1e766559f41f9eea6e6fb01efd136b454b5ffdb13d7'),
    (28, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T073845_849046400_BS_L001_A02_YellowH4_after.png', 'dce04916466458232ab7b8e70ccab8f3da3c84b7849c7def20720788136ee4e3'),
    (27, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T073934_439732100_BS_L001_A03_RocketV_after.png', 'b13c8406f6e207aa92e3392fe61ba9e5b7aa510e9b490b3c86f808debb55038b'),
    (26, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T074021_277730000_BS_L001_A04b_DeepGreenV3_after.png', 'b40b72d6c33436699d1571c153d4871864388f9e9822b6be38efb617d3573f2f'),
    (25, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T074120_422972700_BS_L001_A05_YellowV4_after.png', '8da24628cb4657dac5ce1699aafefc83fac746dd76cc4cb898265b5fe25a733a'),
    (24, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T074240_828823500_BS_L001_A06b_RocketV_RocketH_after.png', '00f8353838941ed4360d3bb1f4255f45db8d8ffde66999e368fe11f516cfc1b8'),
    (23, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T074354_601999600_BS_L001_A07_LowerYellowH3_after.png', '43bfd7e4af6c9ce97ee65bd94f6beee9749fb7a87578c35c5f586a4fb7c8676a'),
    (22, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T074627_220906300_BS_L001_A08_Settled22_C11.png', '606547eaa3bd2f2f92a0191d5fae6d04c46784a6c068d77ffb256c3a045cc496'),
    (21, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T074711_657499800_BS_L001_A09_RightTNT_after.png', '1fbe0d99511c9347af03e8760c2d730983c307ee76afa0d263eab70600684f41'),
    (20, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T074854_993909600_BS_L001_A10_Settled20_C7.png', '42873cff7ef36386f18ede54c42aef3669d0c761db9a554a304af5bd27d42b1b'),
)


class PurpleNativeDigits:
    allow_fallback = False

    def __init__(self):
        self.bank = {str(n): [] for n in range(10)}
        self.label = MovesLabelInspector()
        self.module_sha256 = hashlib.sha256(Path(__file__).read_bytes()).hexdigest()
        self.sources = []
        for value, filename, expected in SOURCES:
            path = NATIVE/filename
            if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
                raise ValueError("Pinned native Purple numeric source changed")
            picture = Image.open(path).convert("RGB")
            label = self.label.inspect(picture)
            if not label["accepted"] or label["family"] != "purple":
                raise ValueError("Native Purple numeric source lacks its reviewed bright label")
            _, components = counter_faces(picture)
            if len(components) != len(str(value)):
                raise ValueError("Native Purple numeric source glyph count differs")
            for digit, component in zip(str(value), components):
                feature = glyph(component)
                if feature is None:
                    raise ValueError("Native Purple glyph unavailable")
                self.bank[digit].append(feature)
            self.sources.append(dict(reviewed_moves=value, file=filename, sha256=expected))
        if any(not variants for variants in self.bank.values()):
            raise ValueError("Native Purple bank requires all ten reviewed digits")

    def ranked(self, feature):
        return sorted((min(float(np.abs(feature-template).mean()) for template in variants), digit)
                      for digit, variants in self.bank.items())

    def read(self, picture):
        result = dict(status="unreadable", moves=None, numeric_descriptor="native_purple_enclosed_faces",
                      numeric_source_module_sha256=self.module_sha256,
                      qualification="Advisory retained-image counter estimate; no freshness or game-state inference")
        label = self.label.inspect(picture)
        if not label["accepted"]:
            label = self.label.inspect_rgb(picture)
        if not label["accepted"] or label["family"] != "purple":
            return {**result, "reason": "Reviewed bright Purple label required"}
        mask, components = counter_faces(picture)
        result["native_purple_raw_face_count"] = len(components)
        if components:
            heights = [int(np.ptp(np.where(component)[0]))+1 for component in components]
            # A shared counter font has aligned full-height glyph faces. Short
            # enclosed panel gaps between touching outlines are not digits.
            components = [component for component, height in zip(components, heights)
                          if height >= .90*max(heights)]
            mask = np.zeros_like(mask)
            for component in components:
                mask |= component
            result["native_purple_component_heights"] = heights
        result["native_purple_glyph_count"] = len(components)
        if len(components) not in (1, 2):
            return {**result, "reason": "Native counter requires one or two enclosed glyph faces"}
        ys, xs = np.where(mask)
        if not len(xs):
            return {**result, "reason": "No native counter faces"}
        width = int(xs.max()-xs.min()+1)
        candidates = {}
        if width <= 70 and len(components) == 1:
            feature = glyph(mask)
            if feature is not None:
                for score, digit in self.ranked(feature):
                    candidates[int(digit)] = dict(score=score, digit_distances=[score], split=None)
        for split in (range(48, 78) if len(components) == 2 else ()):
            left, right = glyph(mask[:, :split]), glyph(mask[:, split:])
            if left is None or right is None:
                continue
            for a, b in itertools.product(self.ranked(left)[:2], self.ranked(right)[:2]):
                if a[1] == "0":
                    continue
                value, score = int(a[1]+b[1]), (a[0]+b[0])/2
                if value not in candidates or score < candidates[value]["score"]:
                    candidates[value] = dict(score=score, digit_distances=[a[0], b[0]], split=split)
        if len(candidates) < 2:
            return {**result, "reason": "Native counter cannot be segmented confidently"}
        ranked = sorted(candidates.items(), key=lambda item: item[1]["score"])
        value, best = ranked[0]
        margin = ranked[1][1]["score"]-best["score"]
        result.update(candidate=value, score=round(best["score"], 5), margin=round(margin, 5),
                      digit_distances=[round(v, 5) for v in best["digit_distances"]], split=best["split"])
        if max(best["digit_distances"]) > .075 or margin < .025:
            return {**result, "reason": "Native digit distance or alternative-value margin ambiguous"}
        return {**result, "status": "read", "moves": value,
                "reason": "Reviewed bright Purple label and strict native face gates passed"}
