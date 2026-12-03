"""Source-bound combo-hint pose variants for the strict native power bank.

No device/window calls or inputs. The original native_powers.py bank is extended without modification.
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
ADDITIONAL_POSES = (
    ("Orb", "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T120659_725872600_BS_L008_Q02_TempLeftExclusion_5_before_0.png",
     "a0edf10901f9c58cb74a83f0dbd7c23abe6ad21bdcf971ec2946cd144f62cc4a", (720, 1090), (7, 7),
     "reviewed_native_Orb_glow_tilt_and_neighbor_hint_context"),
    ("TNT", "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T133943_530346600_BS_L013_Q02_FullNative_Syrup_7_after_retry_4.png",
     "50b3e4e057614ac9621d3d66b141579c89ea8e13092939b81eff5bae694f9a2b", (90, 688), (3, 0),
     "reviewed_native_TNT_on_Syrup_adjacent_RocketH_context"),
    ("Flyer", "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T140837_726571900_BS_L015_RootQ02_OpenedPayload_FullActiveBoard_4_after_retry_0.png",
     "ce67b599016f0af6dda06ca9ab4d45bbf4580a98a6332461adf28404f11502bf", (630, 868), (5, 6),
     "reviewed_native_purple_Flyer_vertical_pair_hint_context"),
)


class HintPosePowers(NativePowers):
    """Unchanged .075/.025 strict gates; fallback prohibited."""

    def __init__(self, allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        path = EVIDENCE / POSE_FILE
        if hashlib.sha256(path.read_bytes()).hexdigest() != POSE_SHA256:
            raise ValueError("Pinned hint-pose source changed")
        picture = Image.open(path).convert("RGB")
        if picture.size != (900, 1600):
            raise ValueError("Pinned hint-pose geometry changed")
        self.hint_pose_evidence = []
        for kind, center, cell in POSES:
            evidence = dict(type=kind, file=POSE_FILE, sha256=POSE_SHA256,
                            center=list(center), cell=list(cell), cell_size=90,
                            variant="reviewed_native_vertical_RocketV_Flyer_combo_hint_context",
                            scope="Full-cell observed pose only; no general animation-phase or activation-rule inference")
            self.templates.append(dict(kind=kind, feature=patch_feature(picture, *center, 90), evidence=evidence))
            self.hint_pose_evidence.append(evidence)
        for kind, center, _ in POSES:
            result = self.classify(picture, *center, 90)
            if not result["accepted"] or result["accepted_tier"] != "strict" or result["type"] != kind:
                raise ValueError("Hint pose fails strict type comparison")
        self.additional_pose_evidence = []
        for kind, filename, expected, center, cell, variant in ADDITIONAL_POSES:
            path = EVIDENCE / filename
            if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
                raise ValueError("Pinned additional power pose source changed")
            picture = Image.open(path).convert("RGB")
            if picture.size != (900, 1600):
                raise ValueError("Pinned additional power pose geometry changed")
            evidence = dict(type=kind, file=filename, sha256=expected, center=list(center),
                            cell=list(cell), cell_size=90, variant=variant,
                            scope="Full-cell observed appearance only; no activation or animation-phase inference")
            self.templates.append(dict(kind=kind, feature=patch_feature(picture, *center, 90), evidence=evidence))
            self.additional_pose_evidence.append(evidence)
            self.hint_pose_evidence.append(evidence)
            result = self.classify(picture, *center, 90)
            if not result["accepted"] or result["accepted_tier"] != "strict" or result["type"] != kind:
                raise ValueError("Additional power pose fails strict type comparison")


# Strict source-bound native TNT pose; original hint bank bytes remain intact.
from io import BytesIO
from native_violet import Sample
from play_visual_moves import feature_distance, POWER_SYMBOLS

PREFIX="ADBBlueStacks/Boot_0f415119-3164-452e-8305-369785ae5694/Screens/"
VARIANTS=(Sample(PREFIX+"20261109T191126_445165200_BS_L028_PilotQ06_LastSyrup_3_after_retry_4.png",
    "0a4b307ece53f207b8ab9cf99ddbaaac5d87d318aa4bd5e630fd44ea8cccf011",(180,1180),90,
    "Native L28 TNT barrel on covered floor, source-bound lower-board pose"),)
WITNESSES=(
    Sample(PREFIX+"20261109T191245_281092100_BS_L028_PilotQ06Review.png",
        "f60188aca55853a2c5bba7d493c6a8fa00a7a923a572719ec29069df33db588c",(450,1180),90,
        "Native L28 separate-frame same-attempt neighboring TNT witness"),
    Sample(PREFIX+"20261109T193912_466555200_BS_L028_PilotQ08Review.png",
        "0253225699d89e1a80604be948e643156df9497ee8919d766f9925602bf68461",(90,1270),90,
        "Native L28 same-attempt lower-edge TNT witness"),
)


def picture_for(sample):
    p=(EVIDENCE/sample.file).resolve()
    if not p.is_relative_to(EVIDENCE.resolve()):raise ValueError("TNT source leaves evidence")
    data=p.read_bytes()
    if hashlib.sha256(data).hexdigest()!=sample.sha256:raise ValueError("Pinned TNT source changed")
    with Image.open(BytesIO(data))as opened:
        if opened.format!='PNG'or opened.size!=(900,1600):raise ValueError("Pinned TNT geometry changed")
        return opened.convert('RGB')


class StrictTNTVariants(HintPosePowers):
    def __init__(self,allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        self.strict_tnt_variants=[]
        self.strict_tnt_variant_evidence=[]
        for sample in VARIANTS:
            picture=picture_for(sample)
            feature=patch_feature(picture,*sample.center,sample.cell_size);picture.close()
            evidence=dict(type='TNT',**sample.proof(),variant='strict_source_bound_native_TNT_lower_board_pose')
            self.strict_tnt_variants.append(dict(kind='TNT',feature=feature,evidence=evidence))
            self.strict_tnt_variant_evidence.append(evidence)
        self.strict_tnt_validation_evidence=[]
        for sample in WITNESSES:
            picture=picture_for(sample);result=self.classify(picture,*sample.center,sample.cell_size);picture.close()
            if not result['accepted']or result['accepted_tier']!='strict'or result['type']!='TNT':
                raise ValueError("Pinned TNT witness fails unchanged strict gates")
            self.strict_tnt_validation_evidence.append(dict(query=sample.proof(),**result))

    def classify(self,picture,x,y,cell_size=52):
        original=super().classify(picture,x,y,cell_size)
        variants=getattr(self,'strict_tnt_variants',())
        if original['accepted']or original['type']!='TNT'or picture.size!=(900,1600)or cell_size!=90 or not variants:
            return original
        queries=[patch_feature(picture,x,y,cell_size,offset)
                 for offset in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        distance,index=min((min(feature_distance(q,t['feature'])for q in queries),i)for i,t in enumerate(variants))
        if distance>.075:return original
        negative=min(feature_distance(q,n['feature'])for q in queries for n in self.negatives)
        other=min(feature_distance(q,t['feature'])for q in queries for t in self.templates if t['kind']!='TNT')
        alternative=min(other,negative);margin=alternative-distance
        if not(distance<=.075 and margin>=.025):return original
        template=variants[index]
        return dict(accepted=True,type='TNT',symbol=POWER_SYMBOLS['TNT'],
            confidence=round(min(.99,.85+.14*(1-distance/.075)),3),accepted_tier='strict',
            confidence_qualification='Heuristic tier marker, not a calibrated accuracy probability',
            template_distance=round(distance,5),alternative_distance=round(alternative,5),
            ordinary_negative_distance=round(negative,5),best_margin=round(margin,5),
            evidence=template['evidence'],negative_evidence=self.negative_evidence,strict_native_variant=True)


# Export the unchanged-gate strict extension as the default native power bank.
HintPosePowers = StrictTNTVariants


# Strict source-bound native Flyer pose; prior hint-bank bytes remain intact.
"""Offline-only strict source-bound Flyer appearance proposal.

No threshold, power rule, scene gate or existing result is replaced. This is
an unadopted descriptor for one observed full-cell Flyer-on-brown-floor pose.
"""
from io import BytesIO
import hashlib
from PIL import Image
PreviousHintPowers = HintPosePowers
from native_violet import Sample, EVIDENCE
from play_visual_moves import patch_feature, feature_distance, POWER_SYMBOLS

FLYER_PREFIX = 'ADBBlueStacks/Boot_0be74dd5-3570-407a-b938-f3c46382b1ff/Screens/'
FLYER_VARIANTS = (Sample(
    FLYER_PREFIX + '20261109T213103_385929900_BS_L031_PilotSoilGuide_after.png',
    '66100c1a8badd1694d4d73ada583679680f201f39c2fb293e051a77e2f511f59',
    (450, 778), 90, 'Native L31 r3c4 Flyer on brown floor, 17 moves / Soil45'),)
FLYER_WITNESSES = (Sample(
    FLYER_PREFIX + '20261109T213220_029382500_BS_L031_PilotQ01Review.png',
    'f6e769c3b58774359bd060236a805b69e3a43ac2e4be2d234b24ef055f0fb9c6',
    (450, 778), 90, 'Native L31 separate-frame same-attempt same-cell Flyer witness'),)


def flyer_picture_for(sample):
    path = (EVIDENCE / sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):
        raise ValueError('Flyer source leaves evidence')
    data = path.read_bytes()
    if hashlib.sha256(data).hexdigest() != sample.sha256:
        raise ValueError('Pinned Flyer source changed')
    with Image.open(BytesIO(data)) as opened:
        if opened.format != 'PNG' or opened.size != (900, 1600):
            raise ValueError('Pinned Flyer geometry changed')
        return opened.convert('RGB')


class StrictSoilFlyerVariants(PreviousHintPowers):
    def __init__(self, allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        self.strict_soil_flyer_variants = []
        self.strict_soil_flyer_evidence = []
        for sample in FLYER_VARIANTS:
            picture = flyer_picture_for(sample)
            feature = patch_feature(picture, *sample.center, sample.cell_size)
            picture.close()
            evidence = dict(type='Flyer', **sample.proof(),
                            variant='strict_source_bound_native_Flyer_brown_floor_pose')
            self.strict_soil_flyer_variants.append(dict(kind='Flyer', feature=feature, evidence=evidence))
            self.strict_soil_flyer_evidence.append(evidence)
        self.strict_soil_flyer_validation = []
        for sample in FLYER_WITNESSES:
            picture = flyer_picture_for(sample)
            result = self.classify(picture, *sample.center, sample.cell_size)
            picture.close()
            if not result['accepted'] or result['accepted_tier'] != 'strict' or result['type'] != 'Flyer':
                raise ValueError('Pinned Flyer witness fails unchanged strict gates')
            self.strict_soil_flyer_validation.append(dict(query=sample.proof(), **result))

    def classify(self, picture, x, y, cell_size=52):
        original = super().classify(picture, x, y, cell_size)
        variants = getattr(self, 'strict_soil_flyer_variants', ())
        if (original['accepted'] or original['type'] != 'Flyer' or picture.size != (900, 1600)
                or cell_size != 90 or not variants):
            return original
        queries = [patch_feature(picture, x, y, cell_size, offset)
                   for offset in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        distance, index = min((min(feature_distance(q,t['feature']) for q in queries),i)
                              for i,t in enumerate(variants))
        if distance > .075:
            return original
        negative = min(feature_distance(q,n['feature']) for q in queries for n in self.negatives)
        alternatives = [t for t in self.templates if t['kind'] != 'Flyer']
        alternatives += list(getattr(self, 'strict_tnt_variants', ()))
        other = min(feature_distance(q,t['feature']) for q in queries for t in alternatives)
        alternative = min(other, negative)
        margin = alternative - distance
        if not (distance <= .075 and margin >= .025):
            return original
        template = variants[index]
        return dict(accepted=True, type='Flyer', symbol=POWER_SYMBOLS['Flyer'],
                    confidence=round(min(.99,.85+.14*(1-distance/.075)),3), accepted_tier='strict',
                    confidence_qualification='Heuristic tier marker, not a calibrated accuracy probability',
                    template_distance=round(distance,5), alternative_distance=round(alternative,5),
                    ordinary_negative_distance=round(negative,5), best_margin=round(margin,5),
                    evidence=template['evidence'], negative_evidence=self.negative_evidence,
                    strict_native_variant=True)


# Export the unchanged-gate strict Flyer extension.
HintPosePowers = StrictSoilFlyerVariants


# Strict source-bound native Orb pose; prior hint-bank bytes remain intact.
"""Separate unadopted Orb appearance proposal; no device or scene changes."""
from io import BytesIO
import hashlib
from PIL import Image
PreviousHintPowers = HintPosePowers
from native_violet import Sample,EVIDENCE
from play_visual_moves import patch_feature,feature_distance,POWER_SYMBOLS

ORB_SOIL_PREFIX='ADBBlueStacks/Boot_0be74dd5-3570-407a-b938-f3c46382b1ff/Screens/'
ORB_SOIL_VARIANTS=(Sample(
    ORB_SOIL_PREFIX+'20261109T221834_450182600_BS_L033_PilotQ02Review.png',
    'c629424e07b6c7ed0a3aec701e301b620a728f378c1286648d0ebebe797fd0c3',
    (270,1180),90,'Native L33 r8c2 Orb on brown floor; 3 moves / Ghost complete / Soil39'),)
ORB_SOIL_WITNESSES=(Sample(
    ORB_SOIL_PREFIX+'20261109T221805_909645200_BS_L033_PilotQ02_LastSeven_4_after_retry_4.png',
    '3c62e2bc3946d66c2a12ec3a0f0a9af3d36fe9beb08c03900758c62995466d7d',
    (270,1180),90,'Native L33 separate-frame same-attempt same-cell stable Orb witness'),)

def orb_soil_picture_for(sample):
    path=(EVIDENCE/sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):raise ValueError('Orb pose source leaves evidence')
    data=path.read_bytes()
    if hashlib.sha256(data).hexdigest()!=sample.sha256:raise ValueError('Pinned Orb pose source changed')
    with Image.open(BytesIO(data))as opened:
        if opened.format!='PNG'or opened.size!=(900,1600):raise ValueError('Pinned Orb pose geometry changed')
        return opened.convert('RGB')

class StrictSoilOrbVariants(PreviousHintPowers):
    def __init__(self,allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        self.strict_soil_orb_variants=[];self.strict_soil_orb_evidence=[]
        for sample in ORB_SOIL_VARIANTS:
            picture=orb_soil_picture_for(sample)
            feature=patch_feature(picture,*sample.center,sample.cell_size);picture.close()
            evidence=dict(type='Orb',**sample.proof(),variant='strict_source_bound_native_Orb_brown_floor_pose')
            self.strict_soil_orb_variants.append(dict(kind='Orb',feature=feature,evidence=evidence))
            self.strict_soil_orb_evidence.append(evidence)
        self.strict_soil_orb_validation=[]
        for sample in ORB_SOIL_WITNESSES:
            picture=orb_soil_picture_for(sample);result=self.classify(picture,*sample.center,sample.cell_size);picture.close()
            if not result['accepted']or result['accepted_tier']!='strict'or result['type']!='Orb':
                raise ValueError('Pinned Orb pose witness fails unchanged strict gates')
            self.strict_soil_orb_validation.append(dict(query=sample.proof(),**result))

    def classify(self,picture,x,y,cell_size=52):
        original=super().classify(picture,x,y,cell_size)
        variants=getattr(self,'strict_soil_orb_variants',())
        if(original['accepted']or original['type']!='Orb'or picture.size!=(900,1600)
                or cell_size!=90 or not variants):return original
        queries=[patch_feature(picture,x,y,cell_size,offset)for offset in((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        distance,index=min((min(feature_distance(q,t['feature'])for q in queries),i)for i,t in enumerate(variants))
        if distance>.075:return original
        negative=min(feature_distance(q,n['feature'])for q in queries for n in self.negatives)
        alternatives=[t for t in self.templates if t['kind']!='Orb']
        alternatives+=list(getattr(self,'strict_tnt_variants',()))
        alternatives+=list(getattr(self,'strict_soil_flyer_variants',()))
        alternatives+=list(getattr(self,'strict_bottom_flyer_variants',()))
        other=min(feature_distance(q,t['feature'])for q in queries for t in alternatives)
        alternative=min(other,negative);margin=alternative-distance
        if not(distance<=.075 and margin>=.025):return original
        template=variants[index]
        return dict(accepted=True,type='Orb',symbol=POWER_SYMBOLS['Orb'],
            confidence=round(min(.99,.85+.14*(1-distance/.075)),3),accepted_tier='strict',
            confidence_qualification='Heuristic tier marker, not a calibrated accuracy probability',
            template_distance=round(distance,5),alternative_distance=round(alternative,5),
            ordinary_negative_distance=round(negative,5),best_margin=round(margin,5),
            evidence=template['evidence'],negative_evidence=self.negative_evidence,strict_native_variant=True)


# Export the unchanged-gate strict Orb extension.
HintPosePowers = StrictSoilOrbVariants


# Strict source-bound bottom-row Flyer; all prior bank bytes remain intact.
"""Offline-only strict source-bound Flyer appearance proposal.

No threshold, power rule, scene gate or existing result is replaced. This is
an unadopted descriptor for one observed full-cell bottom-row Flyer pose.
"""
from io import BytesIO
import hashlib
from PIL import Image
PreviousHintPowers = HintPosePowers
from native_violet import Sample, EVIDENCE
from play_visual_moves import patch_feature, feature_distance, POWER_SYMBOLS

BOTTOM_FLYER_PREFIX = 'ADBBlueStacks/Boot_0be74dd5-3570-407a-b938-f3c46382b1ff/Screens/'
BOTTOM_FLYER_VARIANTS = (Sample(
    BOTTOM_FLYER_PREFIX + '20261109T221834_450182600_BS_L033_PilotQ02Review.png',
    'c629424e07b6c7ed0a3aec701e301b620a728f378c1286648d0ebebe797fd0c3',
    (630, 1270), 90, 'Native L33 r9c6 bottom-row Flyer, 3 moves / Ghost complete / Soil39'),)
BOTTOM_FLYER_WITNESSES = (Sample(
    BOTTOM_FLYER_PREFIX + '20261109T221800_594736700_BS_L033_PilotQ02_LastSeven_4_after_retry_3.png',
    'f4e91c8bb3d2515e77453fad4a5785cec201ce128ac5b1534dd9cdf4cc7c0bf4',
    (630, 1270), 90, 'Native L33 separate-frame same-attempt same-cell bottom-row Flyer witness'),)


def bottom_flyer_picture_for(sample):
    path = (EVIDENCE / sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):
        raise ValueError('Flyer source leaves evidence')
    data = path.read_bytes()
    if hashlib.sha256(data).hexdigest() != sample.sha256:
        raise ValueError('Pinned Flyer source changed')
    with Image.open(BytesIO(data)) as opened:
        if opened.format != 'PNG' or opened.size != (900, 1600):
            raise ValueError('Pinned Flyer geometry changed')
        return opened.convert('RGB')


class StrictBottomFlyerVariants(PreviousHintPowers):
    def __init__(self, allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        self.strict_bottom_flyer_variants = []
        self.strict_bottom_flyer_evidence = []
        for sample in BOTTOM_FLYER_VARIANTS:
            picture = bottom_flyer_picture_for(sample)
            feature = patch_feature(picture, *sample.center, sample.cell_size)
            picture.close()
            evidence = dict(type='Flyer', **sample.proof(),
                            variant='strict_source_bound_native_Flyer_bottom_row_pose')
            self.strict_bottom_flyer_variants.append(dict(kind='Flyer', feature=feature, evidence=evidence))
            self.strict_bottom_flyer_evidence.append(evidence)
        self.strict_bottom_flyer_validation = []
        for sample in BOTTOM_FLYER_WITNESSES:
            picture = bottom_flyer_picture_for(sample)
            result = self.classify(picture, *sample.center, sample.cell_size)
            picture.close()
            if not result['accepted'] or result['accepted_tier'] != 'strict' or result['type'] != 'Flyer':
                raise ValueError('Pinned Flyer witness fails unchanged strict gates')
            self.strict_bottom_flyer_validation.append(dict(query=sample.proof(), **result))

    def classify(self, picture, x, y, cell_size=52):
        original = super().classify(picture, x, y, cell_size)
        variants = getattr(self, 'strict_bottom_flyer_variants', ())
        if (original['accepted'] or original['type'] != 'Flyer' or picture.size != (900, 1600)
                or cell_size != 90 or not variants):
            return original
        queries = [patch_feature(picture, x, y, cell_size, offset)
                   for offset in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        distance, index = min((min(feature_distance(q,t['feature']) for q in queries),i)
                              for i,t in enumerate(variants))
        if distance > .075:
            return original
        negative = min(feature_distance(q,n['feature']) for q in queries for n in self.negatives)
        alternatives = [t for t in self.templates if t['kind'] != 'Flyer']
        alternatives += list(getattr(self, 'strict_tnt_variants', ()))
        alternatives += list(getattr(self, 'strict_soil_orb_variants', ()))
        other = min(feature_distance(q,t['feature']) for q in queries for t in alternatives)
        alternative = min(other, negative)
        margin = alternative - distance
        if not (distance <= .075 and margin >= .025):
            return original
        template = variants[index]
        return dict(accepted=True, type='Flyer', symbol=POWER_SYMBOLS['Flyer'],
                    confidence=round(min(.99,.85+.14*(1-distance/.075)),3), accepted_tier='strict',
                    confidence_qualification='Heuristic tier marker, not a calibrated accuracy probability',
                    template_distance=round(distance,5), alternative_distance=round(alternative,5),
                    ordinary_negative_distance=round(negative,5), best_margin=round(margin,5),
                    evidence=template['evidence'], negative_evidence=self.negative_evidence,
                    strict_native_variant=True)


# Export the ordered strict Orb and bottom-row Flyer composition.
HintPosePowers = StrictBottomFlyerVariants
