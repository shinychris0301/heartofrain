"""Compare fresh Unity framebuffers with the reviewed Chapter 4 and 5 openings."""

import argparse
import hashlib
import json
import re
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check(chapter, folder, report):
    campaign = Path(__file__).resolve().parents[1]
    original = campaign / f"Chapter{chapter}"
    manifest = json.loads((original / "CaptureManifest.json").read_bytes())
    captures = (folder / "Unity.log").read_text(encoding="utf-8", errors="replace")
    numbers = [int(n) for n in re.findall(rf"^CHAPTER{chapter}_CAPTURE_OK (\d+)", captures, re.M)]
    assert numbers == [item["level"] for item in manifest["levels"]]
    assert "Input System polling thread exited." in captures
    assert not re.search(r"^\w*Exception:|error CS\d{4}", captures, re.M)
    target = report / "Openings"
    target.mkdir(parents=True, exist_ok=True)
    rows = []
    for item in manifest["levels"]:
        number = item["level"]
        path = folder / f"Level{number}.png"
        baseline = original / item["opening"]
        assert sha(baseline) == item["webpSHA256"]
        render = Image.open(path).convert("RGB")
        previous = Image.open(baseline).convert("RGB")
        assert render.size == previous.size == (720, 1600)
        current = np.asarray(render, dtype=np.int16)
        prior = np.asarray(previous, dtype=np.int16)
        delta = np.abs(current - prior)
        board = delta[360:1310]
        magenta = (current[:,:,0] > 245) & (current[:,:,1] < 12) & (current[:,:,2] > 245)
        # A Unity missing-material rectangle is solid magenta. A single hot pixel can be painted art.
        has_patch = any(np.all(magenta[y:y+5,x:x+5]) for y,x in zip(*magenta.nonzero()) if y+5<=1600 and x+5<=720)
        assert not has_patch, f"L{number} has a 5 × 5 missing-material-colored patch"
        webp = target / f"Level{number}.webp"
        render.save(webp, quality=86, method=3)
        rows.append(dict(level=number, cells=item["cells"], moves=item["moves"],
                         definitionSHA256=item["definitionSHA256"], framebufferSHA256=sha(path),
                         baselineWebpSHA256=sha(baseline), openingFile=f"Openings/{webp.name}",
                         openingWebpSHA256=sha(webp), meanChannelDeltaBoard=round(float(board.mean()),3),
                         fractionBoardPixelsWithDeltaOver40=round(float((board.max(2)>40).mean()),5),
                         solidMissingMaterialPatch=bool(has_patch)))
    return dict(chapter=chapter, logSHA256=sha(folder/"Unity.log"), levels=rows)


def sheets(rows, output):
    font = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 17)
    for offset in range(0,len(rows),10):
        group = rows[offset:offset+10]
        canvas = Image.new("RGB",(1150,712),"#20332f")
        pen = ImageDraw.Draw(canvas)
        for i,row in enumerate(group):
            image = Image.open(output/row["openingFile"])
            # Retain move/goal HUD and board. Full mobile captures are available separately.
            tile = image.crop((0,35,720,1350)).resize((177,323),Image.Resampling.LANCZOS)
            x,y = i%5*230, i//5*356
            canvas.paste(tile,(x+26,y+4))
            pen.text((x+26,y+328),f'{row["level"]}  ·  {row["moves"]} moves',font=font,fill="#f3efe0")
        canvas.save(output/f'Boards{group[0]["level"]}-{group[-1]["level"]}.webp',quality=90)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("work",type=Path)
    parser.add_argument("--chapter",type=int,choices=(4,5),required=True)
    parser.add_argument("--output",type=Path,default=Path(__file__).resolve().parent)
    args = parser.parse_args()
    result = check(args.chapter,args.work,args.output)
    (args.output/f"OpeningChecks{args.chapter}.json").write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    sheets(result["levels"],args.output)
    print(f'Checked {len(result["levels"])} rendered openings. Largest changed area:',
          sorted([(row["fractionBoardPixelsWithDeltaOver40"],row["level"]) for row in result["levels"]],reverse=True)[:5])
