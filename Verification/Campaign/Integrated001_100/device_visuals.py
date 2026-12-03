"""Read the rendered move counter and ordinary tile colors on the 900 x 1600 review emulator."""
import json
import hashlib
import os
import uuid
from pathlib import Path

import numpy as np
from PIL import Image

HERE=Path(__file__).resolve().parent


def digit_masks(frame):
    box=np.asarray(frame.crop((62,145,184,222)).convert("RGB"),dtype=np.float32)
    # The dark outline is preserved when a first-encounter spotlight dims the whole HUD.
    background=np.percentile(box[:,:,0],65)
    mask=box[:,:,0]<background*.56
    indices=np.flatnonzero(mask.sum(axis=0)>=3)
    if not len(indices):return []
    groups=np.split(indices,np.where(np.diff(indices)>2)[0]+1)
    if len(groups)==1 and 68<=len(groups[0])<=108:
        # Adjacent outlines touch in pairs such as 34, 36 and 39.
        group=groups[0]
        center=(group[0]+group[-1]+1)//2
        groups=[group[group<center],group[group>=center]]
    result=[]
    for group in groups:
        if len(group)<5:continue
        cropped=mask[:,group[0]:group[-1]+1]
        rows=np.flatnonzero(cropped.sum(axis=1)>=2)
        if not len(rows) or not 26<=rows[-1]-rows[0]<=65 or len(group)>59:return []
        glyph=Image.fromarray(cropped[rows[0]:rows[-1]+1].astype("uint8")*255)
        result.append(np.asarray(glyph.resize((33,48),Image.Resampling.BILINEAR),dtype=np.float32)/255)
    return result


class Visuals:
    def __init__(self,work):
        home=work/"OldHome.png";preview=work/"OldPreview.png"
        self.home=Image.open(home if home.is_file() else HERE/"Images/L001-UpgradedHome.webp").convert("RGB")
        self.preview=Image.open(preview if preview.is_file() else HERE/"Images/L001-Preview.webp").convert("RGB")
        roots=(HERE.parent/"PlayerReview001_100/Android",HERE.parent/"Chapter2Draft/PlayerReview051_100/Android")
        key=hashlib.sha256(Path(__file__).read_bytes()+b"".join((root/"TouchConfirmations.json").read_bytes() for root in roots)).hexdigest()[:16]
        cache=work/f"CounterTemplates-{key}.npz"
        if cache.is_file():
            with np.load(cache,allow_pickle=False) as saved:self.digits={char:saved[char] for char in saved.files}
            return
        self.digits={str(i):[] for i in range(10)}
        for root in roots:
            for stage in json.loads((root/"TouchConfirmations.json").read_bytes())["stages"]:
                for name in ("Opening","Terminal"):
                    expected=str(stage[name.lower()]["moves"])
                    with Image.open(root/stage["captures"][name]["path"]) as picture:
                        glyphs=digit_masks(picture)
                    if len(glyphs)==len(expected):
                        for char,mask in zip(expected,glyphs):
                            if not any(np.array_equal(mask,other) for other in self.digits[char]):
                                self.digits[char].append(mask)
        if not all(self.digits.values()):raise RuntimeError("Incomplete move counter reference")
        work.mkdir(exist_ok=True,parents=True)
        temp=cache.with_name(f"{cache.stem}-{uuid.uuid4().hex}.npz")
        np.savez_compressed(temp,**{char:np.stack(masks) for char,masks in self.digits.items()})
        os.replace(temp,cache)

    def moves(self,frame):
        glyphs=digit_masks(frame)
        if not 1<=len(glyphs)<=2:return None
        chars=[]
        for mask in glyphs:
            err,char=min((float(np.abs(mask-other).mean()),char) for char,templates in self.digits.items() for other in templates)
            if err>.17:return None
            chars.append(char)
        return int("".join(chars))

    @staticmethod
    def distance(frame,reference,boxes):
        diffs=[]
        for box in boxes:
            a=np.asarray(frame.crop(box).convert("RGB"),dtype=np.float32)
            b=np.asarray(reference.crop(box),dtype=np.float32)
            diffs.append(float(np.abs(a-b).mean()))
        return max(diffs)

    def is_home(self,frame):
        return self.distance(frame,self.home,[(16,1400,82,1504),(821,1399,884,1497),(30,61,93,104)])<25

    def is_preview(self,frame):
        # The retry button and the life counter have different text. The panel rims
        # and the sides of the green play button have the same production geometry.
        return self.distance(frame,self.preview,[(62,401,82,550),(811,401,831,550),(227,1245,255,1298),(644,1245,672,1298)])<22


def point(columns,rows,x,y):
    cell=min(676/9,(1600*720/900-460)/rows)*900/720
    return round(450+(x-(columns-1)/2)*cell),round(825+((rows-1)/2-y)*cell)


def matching_colors(image,columns,rows,expected):
    pixels=image.convert("RGB")
    total=correct=0
    for index,kind in enumerate(expected):
        if kind<0:continue
        x,y=point(columns,rows,index%columns,index//columns)
        r,g,b=pixels.getpixel((x+3,y+4))
        if max(r,g,b)-min(r,g,b)<20:continue
        if b>1.1*r and b>g:color=5
        elif g>1.12*r and g>b:color=1
        elif r>1.5*g and r>1.5*b:color=2
        elif r>=g*.96 and g>b*1.35:color=4
        else:continue
        total+=1
        correct+=color==kind
    return correct,total
