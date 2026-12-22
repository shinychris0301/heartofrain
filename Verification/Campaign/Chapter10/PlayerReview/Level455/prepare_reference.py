'''Reproduce the counts from source screens and prepare short, muted review clips.'''
from pathlib import Path
import hashlib, json, os, subprocess, sys
import imageio_ffmpeg
O = Path(__file__).resolve().parent
R = O.parents[4]
D = R / 'Verification/Evidence/MatchVillains237/Derived/Campaign401_500'
Vdirs = [D.parents[1]/'ADBBlueStacks'/('Boot_'+i) for i in
         ('6d847c08-7eea-4097-bb74-73b06588a0d5','399642f8-e332-4301-bd12-df3a25ffb605')]
spread = json.loads((D/'ObstacleSequences/Level455_WinningSyrupSpread.json').read_bytes())
import numpy as np
from PIL import Image
def measurements(a):
 a=a[373:1312,410:475,:]
 r,g,b=a.astype(int).transpose(2,0,1)
 bright=(r>210)&(g>40)&(g<170)&(b<70)
 z=bright.sum(axis=1)
 ix=np.flatnonzero(z>3)
 lines=[]
 for chunk in np.split(ix,np.flatnonzero(np.diff(ix)>3)+1):
  if len(chunk)>=8 and z[chunk].sum()>=86:
   lines.append((int(round(np.average(chunk,weights=z[chunk])))+373,int(z[chunk].sum())))
 return lines
def pins(f):
 with Image.open(f) as im: return measurements(np.asarray(im.convert('RGB')))
Vdirs.append((R/spread['frames'][0]['source']['file']).parents[1])

indices=[[1,2,0,2,0,2,4],[0]*8+[1,1],[0,3,0,0,0,0]]
def frames(i):
 d=Vdirs[i-1]/'Screens'
 def pick(s):
  return sorted(d.glob(f'*L455_A{i}_G{s}.png'))[0]
 return [pick('0_1_before_1')]+[pick(f'{"1_1" if (i,m)==(1,7) else "0_"+str(m)}_after_{n}') for m,n in enumerate(indices[i-1],1)]

def relative(f):
 return Path(os.path.relpath(f,O)).as_posix()
def digest(f):
 return hashlib.sha256(f.read_bytes()).hexdigest()
videos = [next((v/'Video').glob('MV237_*T'+n+'*.mp4')) for v,n in zip(Vdirs,['225514','230152','231151'])]
ranges = [(1,5,45.9,49.5),(1,7,62.2,67.1),(2,10,20.8,25.15),
          (3,4,6.45,9.3),(3,5,10.45,13.3),(3,6,15.2,18.3)]
expected = [[12,12,6,4,2,2,1,0],[12]*9+[10,0],[12,12,10,8,2,1,0]]
report = dict(method='Orange-red area on settled 900×1600 screenshots at the left edge of the Blueprint. Y coordinates in pixels from the top. Each attached pin is counted separately. Opening counts at move zero. Film times in seconds from clip start.',attempts=[],clips=[])
folder=O/'Reference'
folder.mkdir(exist_ok=True)
for i in [1,2,3]:
 v=Vdirs[i-1]
 journal=[json.loads(line) for line in (v/'Actions.jsonl').read_text('utf-8-sig').splitlines()]
 stamps={Path(d['file']).name:d['sha256'] for d in journal if d.get('file') and d.get('sha256')}
 moves=[]
 for m,f in enumerate(frames(i)):
  assert digest(f)==stamps[f.name],f
  label=f.name.split('_Continuous_')[1].split('_after')[0]
  cmd=next((x for x in journal if x.get('label')=='Continuous_'+label and x.get('values')),None) if m else None
  assert m==0 or cmd, f
  centers=[y for y,n in pins(f)]
  assert len(centers)==expected[i-1][m], (f,centers)
  moves.append(dict(move=m,remaining=23-m,pins=len(centers),y=centers,screen=relative(f),sha256=digest(f),
                    gesture=cmd['values'] if m else [],utc=cmd['utc'] if m else ''))
 report['attempts'].append(dict(attempt=i,actions=relative(v/'Actions.jsonl'),moves=moves))
for i,m,start,end in ranges:
 clip=videos[i-1]
 out=folder/f'A{i}-Move{m}.mp4'
 if '--verify' not in sys.argv:
  subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-nostdin','-threads','2','-loglevel','error',
                  '-ss',str(start),'-i',str(clip),'-t',str(round(end-start,3)),
                  '-vf','fps=30','-an','-c:v','libx264','-preset','veryfast','-threads','2',
                  '-crf','17','-pix_fmt','yuv420p','-movflags','+faststart','-y',str(out)],check=True)
 info=imageio_ffmpeg.read_frames(str(out),pix_fmt='rgb24',input_params=['-threads','1'])
 meta=next(info)
 assert meta['size']==(900,1600) and abs(meta['duration']-(end-start))<.08
 next(info)
 info.close()
 report['clips'].append(dict(attempt=i,move=m,source=relative(clip),start=start,end=end,
                             clip=relative(out),sha256=digest(out)))
result=O/'Reference.json'
if '--verify' in sys.argv:
 assert report==json.loads(result.read_bytes())
else:
 result.write_text(json.dumps(report,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
print('Source screenshots checked:',sum(len(t['moves']) for t in report['attempts']),'Clips:',len(ranges))
