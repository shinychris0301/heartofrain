"""Local Windows OCR candidate scan; store only level numbers, never unrelated text."""
from pathlib import Path
import asyncio
import json
import re
import sys

ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'.verification-cache/MatchVillains237/StorageReadOnlyModules'))
from winrt.windows.storage import StorageFile
from winrt.windows.graphics.imaging import BitmapDecoder
from winrt.windows.media.ocr import OcrEngine
from winrt.windows.globalization import Language

BASE=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/StorageTrace20261213/MarkerScan'
manifest=json.loads((BASE/'Manifest.json').read_bytes())
out=BASE/'LevelMarkerOCR.jsonl'
if out.exists():
    assert out.stat().st_size==0,'Preserve an existing scan; do not overwrite'
engine=OcrEngine.try_create_from_language(Language('en-US'))
assert engine

async def main():
    count=0
    hits=0
    with out.open('w',encoding='utf-8') as log:
        for source in manifest['sources']:
            for frame in source['frames']:
                file=await StorageFile.get_file_from_path_async(frame['absolute_file'])
                stream=await file.open_read_async()
                bitmap=None
                try:
                    decoder=await BitmapDecoder.create_async(stream)
                    bitmap=await decoder.get_software_bitmap_async()
                    recognized=await engine.recognize_async(bitmap)
                    found=sorted(set(map(int,re.findall(r'(?i)\b(?:level|lvl)\s*[:#-]?\s*(\d{1,4})\b',recognized.text))))
                    row=dict(source=source['file'],frame=frame['file'],index=frame['index'],
                        position_kind=source['position_kind'],level_markers=found)
                    log.write(json.dumps(row)+'\n')
                    count+=1
                    hits+=bool(found)
                    if count%50==0:
                        log.flush()
                        print(json.dumps(dict(phase='local_level_marker_scan',frames=count,frames_with_markers=hits)),flush=True)
                finally:
                    if bitmap:bitmap.close()
                    stream.close()
    print(json.dumps(dict(phase='complete',frames=count,frames_with_markers=hits,report=out.relative_to(ROOT).as_posix())),flush=True)

asyncio.run(main())
