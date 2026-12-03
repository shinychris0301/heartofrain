"""Offline proposal for an observed purple Flyer/Flyer pair-hint pose.

The source is the transiently rejected retry0 frame. Its adjacent retry1 frame
already passes the live bank. No thresholds or activation rules are changed.
"""
from __future__ import annotations

import hashlib

from PIL import Image

from native_powers import EVIDENCE
from native_powers_hint import HintPosePowers
from play_visual_moves import patch_feature


FLYER_PAIR_FILE = "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T140837_726571900_BS_L015_RootQ02_OpenedPayload_FullActiveBoard_4_after_retry_0.png"
FLYER_PAIR_SHA256 = "ce67b599016f0af6dda06ca9ab4d45bbf4580a98a6332461adf28404f11502bf"
FLYER_PAIR_CENTER = (630, 868)


class FlyerPairPosePowers(HintPosePowers):
    def __init__(self, allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        path = EVIDENCE/FLYER_PAIR_FILE
        if hashlib.sha256(path.read_bytes()).hexdigest() != FLYER_PAIR_SHA256:
            raise ValueError("Pinned Flyer pair-hint source changed")
        picture = Image.open(path).convert("RGB")
        if picture.size != (900, 1600):
            raise ValueError("Pinned Flyer pair-hint geometry changed")
        self.flyer_pair_pose_evidence = dict(type="Flyer", file=FLYER_PAIR_FILE, sha256=FLYER_PAIR_SHA256,
            center=list(FLYER_PAIR_CENTER), cell=[5, 6], cell_size=90,
            variant="reviewed_native_purple_Flyer_vertical_pair_hint_context",
            scope="Full-cell retained pose only; no general animation-phase or activation inference")
        self.templates.append(dict(kind="Flyer", feature=patch_feature(picture, *FLYER_PAIR_CENTER, 90),
                                   evidence=self.flyer_pair_pose_evidence))
        result = self.classify(picture, *FLYER_PAIR_CENTER, 90)
        if not result["accepted"] or result["accepted_tier"] != "strict" or result["type"] != "Flyer":
            raise ValueError("Flyer pair-hint pose fails strict comparison")
