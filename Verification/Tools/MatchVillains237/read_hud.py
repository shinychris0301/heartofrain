"""Read the move counter from retained, fixed-size game-window screenshots.

Read-only advisory vision: no window/device/game calls, input, or ledger edits.
Verified screenshot glyphs provide numeric descriptors, not exported game art.
Uncertain readings abstain. An OCR result never establishes level completion.
"""
from __future__ import annotations

import argparse
import hashlib
import itertools
import json
from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[3]
SCREENS = ROOT / "Verification/Evidence/MatchVillains237/Windows/Screens"
SOURCES = (
    (30,"20261108T160135_534452400_L003_PreLevelPlay_NoBoosters_after.png"),
    (29,"20261108T162403_401913600_L004_A01_SyrupTutorialSwap_after.png"),
    (28,"20261108T162502_560750100_L004_A02_YellowFourOnSyrup_after.png"),
    (27,"20261108T162513_419175200_L004_A03_RocketOnSyrup_after.png"),
    (26,"20261108T162554_017028700_L004_A04_YellowSquareOnSyrup_after.png"),
    (25,"20261108T162612_819452600_L004_A05_Settled.png"),
    (24,"20261108T162626_016031600_L004_A06_SecondTNTRocketCombo_after.png"),
    (23,"20261108T162644_609741600_L004_A07_RocketOutsideSyrupControl_after.png"),
    (19,"20261108T171327_313597300_L008_B02_AfterReview.png"),
)
ANCHOR_BOX = (99,80,173,100)
COUNTER_BOX = (101,110,173,154)
PINNED_SINGLE_GLYPHS=((5,"20261108T230820_175886400_L024_A2_WGCOnly_A23_Snitch_ExactFive_before_WGConly.png",
                      "5413474ecd7b3e9b5d79961d7d99c55bcb2cf0865764bad5235ab32c4c119abd"),
                     (4,"20261109T010331_865534600_L025_A2_A18_TNT_IntoCoveredBlue_SnitchChain_after.png",
                      "354af18afccf8457cf3577150d7baae865ab4bd02ea6143a5b16400e5566b428"))
PINNED_NUMERIC_VARIANTS=((21,"20261108T232450_075779900_L025_A01_YellowThree_SafeOpening_after.png",
                          "4871e3bc25e061674dc3911356c26e4f644e86eeb49f15334f380910e87f7852"),
                         (20,"20261108T234157_964054500_L025_A02_Control_ManualSameGreenIntoBlue_after.png",
                          "c6732015122ae71c3b779705f61ffe7e36fa4125a51ac1a7867c4e0ebcc4ea26"),
                         # Documented client crop of an exact-index retained WGC frame.
                         (19,"../../Derived/L025_ThirdDebitReview/Frame_006_Client567.png",
                          "8c847ada472184cf698b8f4ead16008f688a661262d1d67e7c7aea34f71d82db"),
                         (21,"20261109T012624_751646100_L025_A3_B01_Expected21_1_before_stability0.png",
                          "93fdd5d683310c51d40898241df84a4810f9fa337027c6e46f38d6abaeb809f1"),
                         (19,"20261109T013201_768638500_L025_A3_B03_Expected19_1_before_stability0.png",
                          "a6fd661cdb3ca69986a6484b597f0693cde62ccea4ae02edb0f9bdb1ee30907e"),
                         (16,"20261109T025533_292972800_L026_B04_Expected16_ReviewedSixBars_1_before_stability0.png",
                          "a71f18d07106193ffa0d892822a12ee2586f8f33a52078e3c1af6633c2072c58"))


def glyph(mask):
    """Normalize the largest dark stroke component; ignore neighboring slivers."""
    seen = np.zeros_like(mask)
    components = []
    for yy, xx in zip(*np.where(mask)):
        if seen[yy,xx]:
            continue
        stack, cells = [(int(yy),int(xx))], []
        seen[yy,xx] = True
        while stack:
            y,x = stack.pop()
            cells.append((y,x))
            for dy,dx in ((0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,1),(1,-1),(-1,-1)):
                ny,nx = y+dy,x+dx
                if 0 <= ny < mask.shape[0] and 0 <= nx < mask.shape[1] and mask[ny,nx] and not seen[ny,nx]:
                    seen[ny,nx] = True
                    stack.append((ny,nx))
        components.append(cells)
    if not components:
        return None
    cells = max(components,key=len)
    ys,xs = zip(*cells)
    if len(cells) < 60 or max(ys)-min(ys) < 20 or max(xs)-min(xs) < 6:
        return None
    clean = np.zeros_like(mask,dtype=np.uint8)
    for y,x in cells:
        clean[y,x] = 255
    image = Image.fromarray(clean).crop((min(xs),min(ys),max(xs)+1,max(ys)+1))
    return np.asarray(image.resize((24,40),Image.Resampling.BILINEAR),dtype=np.float32)/255


def counter_mask(picture):
    rgb = np.asarray(picture.crop(COUNTER_BOX).convert("RGB"))
    return (rgb[...,0] < 150) & (rgb[...,1] < 110) & (rgb[...,2] < 170)


class MoveReader:
    def __init__(self):
        self.bank = {str(number): [] for number in range(10)}
        self.sources = []
        self.anchor = None
        for value, name in SOURCES:
            path = SCREENS/name
            picture = Image.open(path).convert("RGB")
            if picture.size != (567,934):
                raise ValueError("Training screenshot dimensions differ from reviewed geometry")
            if self.anchor is None:
                self.anchor = np.asarray(picture.crop(ANCHOR_BOX),dtype=np.float32)/255
            mask = counter_mask(picture)
            for digit, part in zip(str(value),(mask[:,:35],mask[:,35:])):
                feature = glyph(part)
                if feature is None:
                    raise ValueError("Verified glyph cannot be extracted: "+name)
                self.bank[digit].append(feature)
            self.sources.append(dict(file=str(path),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),reviewed_moves=value))
        # Reuse already reviewed/pinned bright HUD families, without broadening the label threshold.
        from play_visual_moves import ReviewedHUD
        self.anchors=[];self.anchor_sources=[]
        for family,name,expected in ReviewedHUD.TRUSTED_FAMILIES:
            path=SCREENS/name;digest=hashlib.sha256(path.read_bytes()).hexdigest()
            if digest!=expected:raise ValueError("Pinned trusted Moves anchor changed: "+name)
            picture=Image.open(path).convert("RGB")
            self.anchors.append((family,np.asarray(picture.crop(ANCHOR_BOX),dtype=np.float32)/255))
            self.anchor_sources.append(dict(family=family,file=str(path),sha256=digest))
        for value,name,expected in PINNED_SINGLE_GLYPHS:
            path=SCREENS/name;digest=hashlib.sha256(path.read_bytes()).hexdigest()
            if digest!=expected:raise ValueError("Pinned reviewed single-digit glyph changed: "+name)
            picture=Image.open(path).convert("RGB")
            if picture.size!=(567,934):raise ValueError("Single-digit source geometry changed")
            feature=glyph(counter_mask(picture))
            if feature is None:raise ValueError("Pinned single-digit strokes unavailable")
            self.bank[str(value)].append(feature)
            self.sources.append(dict(file=str(path),sha256=digest,reviewed_moves=value,kind="reviewed_single_digit_variant"))
        for value,name,expected in PINNED_NUMERIC_VARIANTS:
            path=SCREENS/name;digest=hashlib.sha256(path.read_bytes()).hexdigest()
            if digest!=expected:raise ValueError("Pinned reviewed numeric glyphs changed: "+name)
            picture=Image.open(path).convert("RGB")
            if picture.size!=(567,934):raise ValueError("Numeric variant source geometry changed")
            mask=counter_mask(picture)
            for digit,part in zip(str(value),(mask[:,:35],mask[:,35:])):
                feature=glyph(part)
                if feature is None:raise ValueError("Pinned numeric strokes unavailable: "+name)
                self.bank[digit].append(feature)
            self.sources.append(dict(file=str(path),sha256=digest,reviewed_moves=value,kind="reviewed_two_digit_variant"))

    def ranked(self, feature):
        return sorted((min(float(np.abs(feature-template).mean()) for template in variants), digit)
                      for digit,variants in self.bank.items())

    def read(self, path):
        path = Path(path).resolve()
        picture = Image.open(path).convert("RGB")
        result = dict(file=str(path),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                      qualification="Advisory screenshot-template estimate; not native game state or a completion assertion",
                      status="unreadable",moves=None)
        if picture.size not in ((567,934),(568,934)):
            return {**result,"reason":"Unsupported geometry"}
        anchor = np.asarray(picture.crop(ANCHOR_BOX),dtype=np.float32)/255
        contexts=sorted((float(np.abs(anchor-template).mean()),family) for family,template in self.anchors)
        distance,family=contexts[0]
        result["moves_label_distance"] = round(distance,5)
        result["trusted_anchor_family"]=family
        if distance > .045:
            return {**result,"reason":"Bright gameplay Moves label does not match reviewed anchor"}
        mask = counter_mask(picture)
        rows,cols = np.where(mask)
        if not len(cols):
            return {**result,"reason":"No counter strokes"}
        candidates = {}
        if int(cols.max()-cols.min()+1) <= 34:
            feature = glyph(mask)
            if feature is not None:
                for score,digit in self.ranked(feature):
                    candidates[int(digit)] = dict(score=score,digit_distances=[score],split=None)
        else:
            # Proportional 1/7 glyphs need a different split from 2/9. Search
            # neighboring splits; group equivalent values before taking margin.
            for split in range(28,44):
                left,right = glyph(mask[:,:split]),glyph(mask[:,split:])
                if left is None or right is None:
                    continue
                for a,b in itertools.product(self.ranked(left)[:2],self.ranked(right)[:2]):
                    if a[1] == "0":
                        continue
                    value = int(a[1]+b[1])
                    score = (a[0]+b[0])/2
                    if value not in candidates or score < candidates[value]["score"]:
                        candidates[value] = dict(score=score,digit_distances=[a[0],b[0]],split=split)
        if len(candidates) < 2:
            return {**result,"reason":"Counter cannot be segmented confidently"}
        ranked = sorted(candidates.items(),key=lambda item:item[1]["score"])
        value,best = ranked[0]
        margin = ranked[1][1]["score"]-best["score"]
        result.update(candidate=value,score=round(best["score"],5),margin=round(margin,5),
                      digit_distances=[round(v,5) for v in best["digit_distances"]],split=best["split"])
        if max(best["digit_distances"]) > .075 or margin < .025:
            return {**result,"reason":"Digit distance or alternative-value margin is ambiguous"}
        return {**result,"status":"read","moves":value,"reason":"Reviewed anchor and glyph thresholds passed"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("image",type=Path,nargs="+")
    parser.add_argument("--include-source-proofs",action="store_true")
    args = parser.parse_args()
    reader = MoveReader()
    result = dict(readings=[reader.read(path) for path in args.image])
    if args.include_source_proofs:
        result["reviewed_source_glyphs"] = reader.sources
        result["trusted_anchor_sources"] = reader.anchor_sources
    print(json.dumps(result))


if __name__ == "__main__":
    main()
