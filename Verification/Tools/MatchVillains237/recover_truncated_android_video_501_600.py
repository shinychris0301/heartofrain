"""Recover frame order from one truncated external-storage MP4, preserving it."""
from pathlib import Path
import hashlib
import json
import re
import struct
import subprocess

ROOT=Path(__file__).resolve().parents[3]
BASE=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/RecoverySearch'
MEDIA=BASE/'AndroidMedia'
source=MEDIA/'MV600_20261212T071224Z.mp4'
reference=MEDIA/'MV600_20261212T005141Z.mp4'
manifest=json.loads((BASE/'MediaManifest.json').read_bytes())
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
for path in (source,reference):
    witness=next(r for r in manifest if r['file']==path.relative_to(ROOT).as_posix())
    assert sha(path)==witness['sha256']
header=MEDIA/'RepairReferenceFrame.h264'
if not header.exists():
    subprocess.run(['ffmpeg','-v','error','-i',str(reference),'-map','0:v:0','-c:v','copy',
                    '-bsf:v','h264_mp4toannexb','-frames:v','1','-n',str(header)],check=True)
headers=[]
for nal in re.split(b'\x00\x00\x01',header.read_bytes()):
    nal=nal.strip(b'\x00')
    if nal and (nal[0]&31) in (7,8):headers.append(nal)
assert len(headers)==2
raw=source.read_bytes()
offset=0
while offset+16<=len(raw):
    size,kind=struct.unpack_from('>I4s',raw,offset)
    length=16 if size==1 else 8
    if kind==b'mdat':
        # This unfinished writer left the extended length as a placeholder.
        payload=offset+length
        break
    assert size>=length
    offset+=size
else:raise RuntimeError('No video media payload')
nals=[]
offset=payload
while offset+5<=len(raw):
    size=struct.unpack_from('>I',raw,offset)[0]
    assert 0<size<=2000000 and offset+4+size<=len(raw)
    nal=raw[offset+4:offset+4+size]
    assert nal[0]<128 and (nal[0]&31) in (1,5,6,7,8,9)
    nals.append(nal)
    offset+=4+size
assert offset==len(raw),'Unparsed payload; no invented gap repair'
elementary=MEDIA/'MV600_20261212T071224Z_PartialElementary.h264'
recovered=b''.join(b'\x00\x00\x00\x01'+n for n in headers+nals)
if elementary.exists():assert elementary.read_bytes()==recovered
else:elementary.write_bytes(recovered)
probe=subprocess.run(['ffprobe','-v','error','-count_frames','-select_streams','v:0',
                      '-show_entries','stream=codec_name,width,height,nb_read_frames',
                      '-of','json',str(elementary)],check=True,capture_output=True,text=True)
decoded=json.loads(probe.stdout)['streams'][0]
assert decoded['codec_name']=='h264' and int(decoded['nb_read_frames'])==len(nals)==308
assert sha(source)==next(r['sha256'] for r in manifest if r['file']==source.relative_to(ROOT).as_posix())
pin=lambda p:dict(file=p.relative_to(ROOT).as_posix(),sha256=sha(p))
report=dict(original=pin(source),reference_container=pin(reference),reference_header=pin(header),
            recovered_elementary=pin(elementary),payload_offset=payload,nal_units=len(nals),
            skipped_bytes=0,decoded=decoded,original_unchanged=True,timestamps_recovered=False,
            reviewed_samples=[dict(frame_index=n,**pin(MEDIA/f'PartialRecovery_{i:02}.png'))
                              for i,n in enumerate((0,150,300),1)],
            contact_sheet=pin(MEDIA/'PartialRecovery_Contact.jpg'),
            visual_review='Silver Power Cards selection/tutorial, bronze +2 selected, then logo/loading. No level marker or clear in the sampled frames.',
            qualification='Derived H264 uses SPS/PPS from a separate retained recording with matching decoded dimensions. Frame order is recovered without skipping payload bytes. Original MP4 remains truncated. No original timestamps, duration, level identity or gameplay outcome are restored.')
(MEDIA/'PartialRepairValidated.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(decoded_frames=308,original_unchanged=True,timestamps_recovered=False,
                      report=(MEDIA/'PartialRepairValidated.json').relative_to(ROOT).as_posix())))
