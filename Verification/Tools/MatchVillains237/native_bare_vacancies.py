"""Unadopted, explicit native bare-floor vacancy appearance proposal.

Reuses the existing KnownEmptySyrup six descriptors and every numeric gate.
Source bytes are hard-pinned before decoding. Native admission is restricted
to retained 900x1600 / 90-pixel cells, with a 29-pixel central color sample.
The caller would require a NEW opt-in; existing empty/objective flags stay as
they are. Unknown-only recognition marks '.', never a floor bit or a mask.
"""
from __future__ import annotations

import hashlib
from io import BytesIO
import math
import numpy as np
from PIL import Image

from native_violet import EVIDENCE,Sample
from play_visual_moves import feature_distance,patch_feature


SOURCE = Sample("Windows/Screens/20261108T163454_408639100_L006_PreLevelPlay_NoBoosters_after.png",
    "bbfb5a89a55f88e2ad486bc2f0ed77f072c4a074a01a09601bd4cd5c00462d80",(106,693.8),52,
    "Existing six empty-Syrup descriptor source, unchanged")
CENTERS=tuple((106+52.5*c,277+52.1*r)for r,c in ((8,0),(8,4),(8,8),(9,0),(9,4),(9,8)))
PREFIX="ADBBlueStacks/Boot_0f415119-3164-452e-8305-369785ae5694/Screens/"
WITNESSES=(
    Sample(PREFIX+"20261109T173358_280239100_BS_L026_PilotA02_GreenV3_OuterEmerald_after.png",
        "e7d4d3a3988598244dffb82f54ff83503560e2af60bdafb5259f6453a3a6a1f2",(270,1228),90,"Native26 bare9c2 witness"),
    Sample(PREFIX+"20261109T173358_280239100_BS_L026_PilotA02_GreenV3_OuterEmerald_after.png",
        "e7d4d3a3988598244dffb82f54ff83503560e2af60bdafb5259f6453a3a6a1f2",(630,1228),90,"Native26 bare9c6 witness"),
    Sample(PREFIX+"20261109T173649_632666200_BS_L026_PilotQ01_8_after_retry_4.png",
        "02644056cfe8e2382d221a35a71d4c9cd0771d092262b86dd6ad79584951adbb",(270,1228),90,"Native26 later bare9c2 witness"),
    Sample(PREFIX+"20261109T182138_713480800_BS_L028_PilotPlay_NoOwnedStarters_after.png",
        "f3f4561231ec627593a11d5f98ce456be1da341ba2b4181e92ee6dd30cb6c20f",(720,820),90,"Native28 bare4c7 witness"),
    Sample(PREFIX+"20261109T182138_713480800_BS_L028_PilotPlay_NoOwnedStarters_after.png",
        "f3f4561231ec627593a11d5f98ce456be1da341ba2b4181e92ee6dd30cb6c20f",(720,910),90,"Native28 bare5c7 witness"),
)


def pinned_picture(sample,expected_size):
    path=(EVIDENCE/sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):raise ValueError("Vacancy source leaves retained evidence")
    data=path.read_bytes()
    if hashlib.sha256(data).hexdigest()!=sample.sha256:raise ValueError("Pinned vacancy source bytes changed")
    with Image.open(BytesIO(data))as opened:
        if opened.format!="PNG"or opened.size!=expected_size:raise ValueError("Pinned vacancy source geometry changed")
        return opened.convert('RGB')


class KnownNativeBareVacancies:
    allow_fallback=False
    native_validated=False

    def __init__(self):
        picture=pinned_picture(SOURCE,(567,934))
        self.features=[patch_feature(picture,x,y,52)for x,y in CENTERS]
        picture.close()
        self.evidence=[dict(file=SOURCE.file,sha256=SOURCE.sha256,centers=[list(c)for c in CENTERS],cell_size=52,
                            qualification="Existing KnownEmptySyrup descriptors and gates, source-pinned before decoding")]
        self.native_validation_evidence=[]
        grouped={}
        for sample in WITNESSES:grouped.setdefault((sample.file,sample.sha256),[]).append(sample)
        for samples in grouped.values():
            picture=pinned_picture(samples[0],(900,1600))
            for sample in samples:
                result=self.classify(picture,*sample.center,sample.cell_size)
                if not result['accepted']:raise ValueError("Pinned native bare-floor witness failed unchanged gates")
                self.native_validation_evidence.append(dict(query=sample.proof(),**result))
            picture.close()
        self.native_validated=True

    def classify(self,picture,x,y,cell_size=90):
        base=dict(accepted=False,accepted_tier="rejected",confidence=0.,symbol=".",
            qualification="Unswappable bare-floor appearance only, no floor bit, authored mask, refill, actor, HP or interaction endpoint")
        if picture.size!=(900,1600)or not all(math.isfinite(v)for v in (x,y,cell_size))or cell_size!=90:
            return {**base,'reason':'Unreviewed native vacancy geometry'}
        if x-cell_size*.45-1<0 or y-cell_size*.45-1<0 or x+cell_size*.45+1>=picture.width or y+cell_size*.45+1>=picture.height:
            return {**base,'reason':'Vacancy query leaves the screenshot'}
        radius=29
        patch=picture.crop((round(x)-radius,round(y)-radius,round(x)+radius+1,round(y)+radius+1))
        rgb=np.asarray(patch.convert('RGB'),dtype=np.float32)/255
        hsv=np.asarray(patch.convert('HSV'),dtype=np.float32)/255
        hue=hsv[...,0]*360
        floor=(hue>=305)&(hue<=322)&(hsv[...,1]>=.68)&(hsv[...,1]<=.86)&(hsv[...,2]>=.28)&(hsv[...,2]<=.46)
        fraction=float(floor.mean())
        texture=float(np.max(np.std(rgb,axis=(0,1))))
        feature=patch_feature(picture,x,y,cell_size)
        distance=min(feature_distance(feature,reference)for reference in self.features)
        accepted=fraction>=.90 and texture<=.045 and distance<=.035
        return {**base,'accepted':accepted,'accepted_tier':'strict'if accepted else'rejected',
            'confidence':.96 if accepted else 0.,'floor_fraction':round(fraction,4),
            'texture_std':round(texture,4),'template_distance':round(distance,5),'evidence':self.evidence[0]}
