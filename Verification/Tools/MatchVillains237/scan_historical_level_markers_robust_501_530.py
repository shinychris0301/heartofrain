"""OCR candidate scan with explicit positive controls and native Home-button crops."""
from pathlib import Path
import asyncio
import hashlib
import json
import re
import sys
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'.verification-cache/MatchVillains237/StorageReadOnlyModules'))
from winrt.windows.storage import StorageFile
from winrt.windows.graphics.imaging import (BitmapDecoder,BitmapTransform,BitmapBounds,
    BitmapPixelFormat,BitmapAlphaMode,ExifOrientationMode,ColorManagementMode)
from winrt.windows.media.ocr import OcrEngine
from winrt.windows.globalization import Language

BASE=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/StorageTrace20261213/MarkerScan'
manifest=json.loads((BASE/'Manifest.json').read_bytes())
out=BASE/'LevelMarkerOCRRobust.jsonl'
assert not out.exists()
engine=OcrEngine.try_create_from_language(Language('en-US'))
pattern=re.compile(r'(?i)\b(?:level|leve[1i|]|lev4|lev|lvl)\s*[:#-]?\s*([0-9soizl|]{1,4})\b')
mapping=str.maketrans({'s':'5','o':'0','i':'1','z':'2','l':'1','|':'1'})

async def inspect(path):
    with Image.open(path) as im:
        width,height=im.size
    regions=[None]
    if (width,height)==(900,1600):
        regions.extend([(150,1150,600,220),(100,300,700,400)])
    file=await StorageFile.get_file_from_path_async(str(path.resolve()))
    stream=await file.open_read_async()
    matches=[]
    try:
        decoder=await BitmapDecoder.create_async(stream)
        for region in dict.fromkeys(regions):
            if region is None:bitmap=await decoder.get_software_bitmap_async()
            else:
                transform=BitmapTransform()
                transform.bounds=BitmapBounds(*region)
                bitmap=await decoder.get_software_bitmap_async(BitmapPixelFormat.BGRA8,BitmapAlphaMode.IGNORE,
                    transform,ExifOrientationMode.IGNORE_EXIF_ORIENTATION,ColorManagementMode.DO_NOT_COLOR_MANAGE)
            try:
                text=(await engine.recognize_async(bitmap)).text
                for token in pattern.findall(text):
                    value=int(token.lower().translate(mapping))
                    if 500<=value<=550:matches.append(dict(level=value,region=region))
            finally:bitmap.close()
    finally:stream.close()
    return matches

async def main():
    controls=[]
    for relative,expected in [('MV600_20261211T173124Z/000032.png',507),('MV600_20261211T174424Z/000052.png',508)]:
        path=BASE/relative
        matches=await inspect(path)
        assert expected in {m['level'] for m in matches},(relative,matches)
        controls.append(dict(file=path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),expected=expected,matches=matches))
    (BASE/'RobustOCRPositiveControls.json').write_text(json.dumps(controls,indent=2)+'\n',encoding='utf-8')
    count=0
    hits=0
    with out.open('x',encoding='utf-8') as log:
        for source in manifest['sources']:
            for frame in source['frames']:
                matches=await inspect(Path(frame['absolute_file']))
                row=dict(source=source['file'],frame=frame['file'],index=frame['index'],
                    position_kind=source['position_kind'],candidates=matches)
                log.write(json.dumps(row)+'\n')
                count+=1
                hits+=bool(matches)
                if count%50==0:
                    log.flush()
                    print(json.dumps(dict(phase='controlled_local_marker_scan',frames=count,candidate_frames=hits)),flush=True)
    print(json.dumps(dict(phase='complete',frames=count,candidate_frames=hits)),flush=True)

asyncio.run(main())
