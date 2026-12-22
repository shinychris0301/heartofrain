"""Extract reference frames for a dense local level-label search; preserve originals."""
from pathlib import Path
import datetime as dt
import hashlib
import json
import subprocess

ROOT=Path(__file__).resolve().parents[3]
BASE=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600'
OUT=BASE/'StorageTrace20261213/MarkerScan'
OUT.mkdir(exist_ok=True)
manifest=json.loads((BASE/'RecoverySearch/MediaManifest.json').read_bytes())
sources=[r for r in manifest if '/AndroidMedia/' in r['file'] and r['status']=='readable']
copy_manifest=json.loads((BASE/'StorageTrace20261213/RecoveredAdditional/CopyManifest.json').read_bytes())
for source in copy_manifest:
    if source['file'].endswith('.mp4') and '20261211T011139' not in source['file']:
        sources.append(source)
recovered=BASE/'RecoverySearch/AndroidMedia/MV600_20261212T071224Z_PartialElementary.h264'
sources.append(dict(file=recovered.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(recovered.read_bytes()).hexdigest(),raw_frame_order_only=True))
records=[]
for source in sources:
    file=ROOT/source['file']
    assert hashlib.sha256(file.read_bytes()).hexdigest()==source['sha256']
    folder=OUT/file.stem
    folder.mkdir(exist_ok=True)
    target=str(folder/'%06d.png')
    if not any(folder.glob('*.png')):
        cmd=['ffmpeg','-hide_banner','-loglevel','error','-i',str(file)]
        if not source.get('raw_frame_order_only'):cmd+=['-vf','fps=1']
        cmd+=['-fps_mode','passthrough','-start_number','0','-n',target]
        q=subprocess.run(cmd,capture_output=True,text=True)
        if q.returncode:
            print(json.dumps(dict(file=source['file'],extraction_error=q.stderr[-600:])),flush=True)
            continue
    frames=[dict(index=int(p.stem),file=p.relative_to(ROOT).as_posix(),absolute_file=str(p.resolve())) for p in sorted(folder.glob('*.png'))]
    records.append(dict(file=source['file'],sha256=source['sha256'],
        position_kind='decoded_frame_index_no_original_timing' if source.get('raw_frame_order_only') else 'sample_at_1fps_seconds',frames=frames))
    print(json.dumps(dict(phase='frames_prepared',file=source['file'],frames=len(frames))),flush=True)
report=OUT/'Manifest.json'
assert not report.exists()
report.write_text(json.dumps(dict(created_utc=dt.datetime.now(dt.timezone.utc).isoformat(),sources=records,
    qualification='One frame per second from readable historical gameplay recordings; all308decoded frames from the recovered elementary stream, with no claimed original timing. Local OCR is only a candidate finder; hits require native visual review. No original file overwritten/deleted.'),indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(manifest=str(report),sources=len(records),frames=sum(len(r['frames']) for r in records))),flush=True)
