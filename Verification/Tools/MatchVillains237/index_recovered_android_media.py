"""Preserve hashes and sample recovered public gameplay recordings and card previews."""
from pathlib import Path
import hashlib
import json
import subprocess
from PIL import Image,ImageDraw

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/RecoverySearch'
reports=[]
for folder in ('AndroidMedia','CardPreviewCache'):
    base=OUT/folder
    guest={}
    for line in (base/'GuestSHA256.txt').read_text(encoding='utf-8-sig').splitlines():
        parts=line.split(maxsplit=1)
        if len(parts)==2:
            guest[Path(parts[1]).name]=parts[0]
    for file in sorted(base.glob('*.mp4')):
        digest=hashlib.sha256(file.read_bytes()).hexdigest()
        assert guest.get(file.name)==digest,'Guest and copied media hash differ'
        probe=subprocess.run(['ffprobe','-v','error','-show_entries','format=duration:stream=width,height','-of','json',str(file)],capture_output=True,text=True)
        row=dict(file=file.relative_to(ROOT).as_posix(),sha256=digest,bytes=file.stat().st_size,guest_hash_matches=True)
        if probe.returncode:
            row.update(status='container_unreadable_preserved',error=probe.stderr.strip())
            reports.append(row)
            continue
        data=json.loads(probe.stdout)
        duration=float(data['format']['duration'])
        row.update(status='readable',duration=duration,streams=data['streams'])
        frame_dir=base/'Frames'
        frame_dir.mkdir(exist_ok=True)
        times=sorted(set([min(.5,duration/4),duration/2,duration*.8]))
        samples=[]
        sheet=Image.new('RGB',(900,575),'#f4f2ee')
        draw=ImageDraw.Draw(sheet)
        draw.text((10,5),file.name,fill='black')
        for i,seconds in enumerate(times):
            frame=frame_dir/f'{file.stem}_t{seconds:.3f}.png'
            subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-ss',str(seconds),'-i',str(file),'-frames:v','1',str(frame)],check=True)
            if not frame.is_file():
                samples.append(dict(seconds=seconds,status='No decoded frame at this seek position'))
                continue
            image=Image.open(frame).convert('RGB')
            image.thumbnail((300,533))
            sheet.paste(image,(i*300,40))
            draw.text((i*300+5,23),f'{seconds:.3f}s',fill='black')
            samples.append(dict(seconds=seconds,file=frame.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(frame.read_bytes()).hexdigest()))
        contact=base/f'{file.stem}_Samples.jpg'
        sheet.save(contact,quality=92)
        row.update(samples=samples,contact_sheet=contact.relative_to(ROOT).as_posix(),qualification='Sampling only; level identification and provenance require visual review. CardPreviewCache files are cached ability demonstrations, not playthrough footage.')
        reports.append(row)
(OUT/'MediaManifest.json').write_text(json.dumps(reports,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(files=len(reports),readable=sum(r['status']=='readable' for r in reports),hashes_match=True)))
