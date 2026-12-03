"""OFFLINE DRAFT: source-bound combo-hint pose variants, not live adoption.

No device/window calls or inputs. The LIVE native_powers.py is unchanged.
These descriptors include the observed full-cell glow/tilt context; they do
not infer a general animation phase, direction, target or activation rule.
"""
from __future__ import annotations

import hashlib

from PIL import Image

from native_powers import EVIDENCE, NativePowers
from play_visual_moves import patch_feature


POSE_FILE = ("ADBBlueStacks/Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/"
             "20261109T105458_244292800_BS_L007_Q02_2_before_1.png")
POSE_SHA256 = "7d011f3c68a358073ab3374c27f535072c9a1e77ff96fdb8ebc047ac40d6bb88"
POSES = (("RocketV", (540, 1180), (8, 5)), ("Flyer", (540, 1270), (9, 5)))


class HintPosePowers(NativePowers):
    """Draft only; unchanged .075/.025 strict gates and fallback prohibited."""

    def __init__(self, allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        path = EVIDENCE / POSE_FILE
        if hashlib.sha256(path.read_bytes()).hexdigest() != POSE_SHA256:
            raise ValueError("Pinned draft hint-pose source changed")
        picture = Image.open(path).convert("RGB")
        if picture.size != (900, 1600):
            raise ValueError("Pinned draft hint-pose geometry changed")
        self.hint_pose_evidence = []
        for kind, center, cell in POSES:
            evidence = dict(type=kind, file=POSE_FILE, sha256=POSE_SHA256,
                            center=list(center), cell=list(cell), cell_size=90,
                            variant="reviewed_native_vertical_RocketV_Flyer_combo_hint_context",
                            scope="Full-cell observed pose only; offline draft, no activation admission")
            self.templates.append(dict(kind=kind, feature=patch_feature(picture, *center, 90), evidence=evidence))
            self.hint_pose_evidence.append(evidence)
        for kind, center, _ in POSES:
            result = self.classify(picture, *center, 90)
            if not result["accepted"] or result["accepted_tier"] != "strict" or result["type"] != kind:
                raise ValueError("Draft hint pose fails strict type comparison")
