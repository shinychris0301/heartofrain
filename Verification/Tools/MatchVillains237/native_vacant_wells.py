"""Pinned native vacant Bulb-well appearance; never a board-mask inference.

File/image comparisons only. A match is an unswappable '.' planning cell, not
Syrup, a target, a movable tile, an actor state, health or a refill prediction.
The caller must enable both native blockers and empty appearances explicitly.
"""
from __future__ import annotations

import math
import numpy as np

from native_violet import Sample
from play_visual_moves import feature_distance, patch_feature


_PREFIX = "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
_A02 = _PREFIX+"20261109T160829_856993500_BS_L021_RootA02_BlueV3_LowerShutters_after.png"
_A02_SHA = "7766066d6a161a620e3bb4096abbb8d800537f6cd4edb4d5efe3b965971b7667"
_A04 = _PREFIX+"20261109T161101_774364700_BS_L021_RootA04_RocketV_Col2_after.png"
_A04_SHA = "d813beadec9baa513beaffed0b6eac2da62a699fa3d92a715163bcf816343445"
TEMPLATES = (
    Sample(_A02, _A02_SHA, (540, 998), 90, "Native L21 vacant well upper-left patch"),
    Sample(_A04, _A04_SHA, (360, 638), 90, "Native L21 vacant well upper-right patch"),
    Sample(_A04, _A04_SHA, (270, 728), 90, "Native L21 vacant well lower-left patch"),
    Sample(_A02, _A02_SHA, (360, 728), 90, "Native L21 vacant well lower-right patch"),
)
VALIDATION_SAMPLES = tuple(Sample(_A04, _A04_SHA, center, 90, label) for center, label in (
    ((630, 728), "Native L21 same-scene lower-right vacant-well witness"),
    ((360, 998), "Native L21 same-scene upper-right vacant-well witness"),
    ((540, 998), "Native L21 separate-frame upper-left vacant-well witness"),
    ((270, 1088), "Native L21 same-scene lower-left vacant-well witness"),
    ((360, 1088), "Native L21 same-scene lower-right vacant-well witness"),
))

# L22's outer-board top-left vacant well has a distinct visible frame pose.
# This single pinned variant does not infer empty cells outside the grid.
_L022_PREFIX = "ADBBlueStacks/Boot_0f415119-3164-452e-8305-369785ae5694/Screens/"
TEMPLATES += (Sample(
    _L022_PREFIX+"20261109T164023_825014500_BS_L022_RootQ01Review.png",
    "427f1d24b65541b42c0e5a1b70bed84c882c0327e4ef7da959fcec82bd0777d7",
    (90, 1048), 90, "Native L22 outer-board top-left vacant-well frame pose"),)
VALIDATION_SAMPLES += (Sample(
    _L022_PREFIX+"20261109T163955_388181500_BS_L022_RootQ01_12_after_retry_4.png",
    "c47ab0d94dcb8050d1293eaf31368a426d1df7fba145eb7f211cc8f108b0cc25",
    (90, 1048), 90, "Native L22 separate-frame same-attempt outer vacant-well witness"),)


class KnownVacantWells:
    allow_fallback = False
    native_validated = False

    def __init__(self, blockers):
        if not blockers.native_validated or blockers.allow_fallback:
            raise ValueError("Strict native blocker alternatives required")
        self.templates = []
        for sample in TEMPLATES:
            picture = blockers._picture(sample)
            if picture.size != (900, 1600):
                raise ValueError("Vacant well source geometry changed")
            self.templates.append((sample, patch_feature(picture, *sample.center, sample.cell_size)))
        self.negatives = [(sample, feature) for sample, feature in blockers.negatives]
        self.negatives += [(variant.sample, feature) for variant, feature in blockers.templates]
        self.evidence = [sample.proof() for sample, _ in self.templates]
        self.native_validation_evidence = []
        for witness in VALIDATION_SAMPLES:
            result = self.classify(blockers._picture(witness), *witness.center, witness.cell_size)
            if not result["accepted"]:
                raise ValueError("Pinned native vacant-well witness failed strict comparison")
            self.native_validation_evidence.append(dict(query=witness.proof(), **result))
        self.native_validated = True

    def classify(self, picture, x, y, cell_size=90):
        base = dict(accepted=False, accepted_tier="rejected", confidence=0., symbol=".",
                    qualification="Unswappable vacant-well appearance only; no mask, target, actor state or refill inference")
        if picture.size != (900, 1600) or not all(math.isfinite(v) for v in (x, y, cell_size)) or not 12 <= cell_size <= 150:
            return {**base, "reason": "Unsupported vacant-well geometry"}
        radius = cell_size*.45
        if x-radius-1 < 0 or y-radius-1 < 0 or x+radius+1 >= picture.width or y+radius+1 >= picture.height:
            return {**base, "reason": "Vacant-well query leaves the image"}
        queries = [patch_feature(picture, x, y, cell_size, offset)
                   for offset in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1))]
        positives = [min(feature_distance(q, feature) for q in queries) for _, feature in self.templates]
        negatives = [min(feature_distance(q, feature) for q in queries) for _, feature in self.negatives]
        index = int(np.argmin(positives)); ni = int(np.argmin(negatives))
        distance, alternative = positives[index], negatives[ni]
        brightness = float(np.median(queries[0][1][..., 2]))
        template_brightness = float(np.median(self.templates[index][1][1][..., 2]))
        brightness_difference = abs(brightness-template_brightness)
        accepted = distance <= .035 and alternative-distance >= .025 and brightness_difference <= .025
        return {**base, "accepted": accepted, "accepted_tier": "strict" if accepted else "rejected",
                "confidence": .96 if accepted else 0., "template_distance": round(distance, 6),
                "alternative_distance": round(alternative, 6), "best_margin": round(alternative-distance, 6),
                "brightness_difference": round(brightness_difference, 6),
                "evidence": self.templates[index][0].proof(), "negative_evidence": self.negatives[ni][0].proof()}


# Strict source-pinned L29 actor-well pose; bare Syrup bank remains separate.
PREFIX='ADBBlueStacks/Boot_0f415119-3164-452e-8305-369785ae5694/Screens/'
VARIANTS=(Sample(PREFIX+'20261109T195817_329557400_BS_L029_PilotQ01Review.png',
    '841bbe93922a3f55f26de3fece40fcad8da39842064ba16deddb14b6bc46d042',(765,688),90,
    'Native L29 right-edge top-right vacant actor-well frame'),)
WITNESSES=(Sample(PREFIX+'20261109T200251_433007600_BS_L029_PilotQ02_1_before_6.png',
    '763498a4b00d870f3857a16517e94069b6a4a03505749a4d717a60f76a53d0d1',(765,868),90,
    'Native L29 separate-frame different-panel right-edge vacant actor-well witness'),)


class L029WellVariants(KnownVacantWells):
    def __init__(self,blockers):
        super().__init__(blockers)
        self.strict_well_variants=[]
        for sample in VARIANTS:
            picture=blockers._picture(sample)
            if picture.size!=(900,1600):raise ValueError('Native well variant source geometry changed')
            self.strict_well_variants.append((sample,patch_feature(picture,*sample.center,sample.cell_size)))
        self.strict_well_variant_evidence=[s.proof()for s,_ in self.strict_well_variants]
        self.evidence+=self.strict_well_variant_evidence
        for sample in WITNESSES:
            result=self.classify(blockers._picture(sample),*sample.center,sample.cell_size)
            if not result['accepted']:raise ValueError('Pinned actor-well witness fails unchanged strict gates')
            self.native_validation_evidence.append(dict(query=sample.proof(),**result))

    def classify(self,picture,x,y,cell_size=90):
        original=super().classify(picture,x,y,cell_size)
        variants=getattr(self,'strict_well_variants',())
        if original['accepted']or picture.size!=(900,1600)or cell_size!=90 or'template_distance'not in original or not variants:
            return original
        queries=[patch_feature(picture,x,y,cell_size,offset)for offset in((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        positives=[min(feature_distance(q,f)for q in queries)for _,f in variants]
        index=int(np.argmin(positives));distance=positives[index]
        if distance>.035:return original
        negatives=[min(feature_distance(q,f)for q in queries)for _,f in self.negatives]
        ni=int(np.argmin(negatives));alternative=negatives[ni]
        brightness=float(np.median(queries[0][1][...,2]))
        template_brightness=float(np.median(variants[index][1][1][...,2]))
        difference=abs(brightness-template_brightness)
        if not(alternative-distance>=.025 and difference<=.025):return original
        return dict(accepted=True,accepted_tier='strict',confidence=.96,symbol='.',
            qualification=original['qualification'],template_distance=round(distance,6),alternative_distance=round(alternative,6),
            best_margin=round(alternative-distance,6),brightness_difference=round(difference,6),
            evidence=variants[index][0].proof(),negative_evidence=self.negatives[ni][0].proof(),strict_native_variant=True)


# Keep the original comparison intact and export its strict pose extension.
KnownVacantWells = L029WellVariants
