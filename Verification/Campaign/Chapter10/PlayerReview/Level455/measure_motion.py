'''Measure the last orange pin in attempt 3 and the inward sweep of the two rolls.'''
from pathlib import Path
import csv, json, re
O=Path(__file__).resolve().parent
def load(p): return json.loads(p.read_bytes())
import numpy as np,subprocess,imageio_ffmpeg
report=load(O/'Reference.json')
sweeps=[]
def timing(i,start,dur):
 f=(O/report['clips'][i]['source']).resolve()
 w,h=60,468
 res=subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-nostdin','-threads','2','-ss',str(start),'-t',str(dur),'-i',str(f),'-vf',f'crop=120:936:596:374,scale={w}:{h},showinfo','-fps_mode','passthrough','-pix_fmt','rgb24','-an','-f','rawvideo','-'],capture_output=True,check=True)
 pts=[start+float(s) for s in re.findall(r'pts_time:([0-9.]+)',res.stderr.decode('utf-8',errors='ignore'))]
 imgs=np.frombuffer(res.stdout,dtype=np.uint8).reshape(-1,h,w,3)
 for t,a in zip(pts,imgs):
  r,g,b=a.astype(int).transpose(2,0,1)
  mask=((b-r>68)&(b-g>26)&(r<118)).sum(1)>25
  light=((r>195)&(g>195)&(b>185)).sum(1)>34

  rows=np.flatnonzero(light)
  sweeps.append(dict(attempt=report['clips'][i]['attempt'],seconds=round(t,4),
                     blueRows=int(mask.sum()),brightRows=len(rows),
                     top=int(rows.min()) if rows.size else None,bottom=int(rows.max()) if rows.size else None))
timing(1,64.4,.74)
timing(2,22.94,1.18)
timing(5,16.09,1.15)
track=[]
f=(O/report['clips'][5]['source']).resolve()
res=subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-nostdin','-threads','2','-ss','15.92','-t','0.78','-i',str(f),'-vf','crop=248:392:244:920,showinfo','-fps_mode','passthrough','-pix_fmt','rgb24','-an','-f','rawvideo','-'],capture_output=True,check=True)
pts=[15.92+float(s) for s in re.findall(r'pts_time:([0-9.]+)',res.stderr.decode('utf-8',errors='ignore'))]
imgs=np.frombuffer(res.stdout,dtype=np.uint8).reshape(-1,392,248,3)
for t,a in zip(pts,imgs):
 r,g,b=a.astype(int).transpose(2,0,1)
 y,x=np.where((r>218)&(g>52)&(g<134)&(b<54))
 x=x+244;y=y+920
 expected=[(438,1137),(438,1120),(400,1005),(386,983),(372,970),(360,970),(334,997),(323,1020),(311,1064),(300,1105),(280,1176),(261,1267)][len(track)]
 ix=(abs(x-expected[0])<25)&(abs(y-expected[1])<26)

 if ix.sum()<100: raise ValueError(f'Check orange region at {t}')
 track.append(dict(seconds=round(float(t),4),pixels=int(ix.sum()),x=round(float(x[ix].mean()),2),y=round(float(y[ix].mean()),2)))
# Derive displacement from the same functions that the Unity presentation uses.
assets=O.parents[4]/'Unity/Assets/HeartOfTheRain'
impacts=(assets/'M48/Runtime/ChapterNineImpactEffects.cs').read_text('utf-8-sig')
assert 'BlueprintWindingSeconds = .19f' in (assets/'M46/Runtime/BoardPlayback.cs').read_text('utf-8-sig')
noiseCode=(assets/'M48/Runtime/ChapterFourEffects.cs').read_text('utf-8-sig')
for token in ('e.y*193+e.x*41+e.index*17','(seed&1)==0 ? 1 : -1','normal.x*2.15f+side*(1.55f+1.4f*FrostNoise(seed))',
              '4.65f+normal.y*1.05f+1.4f*FrostNoise(seed+11)','age*(rise-age*11.7f)','RollInSeconds = BoardPlayback.BlueprintWindingSeconds'):
 assert token in impacts,token
assert '2654435761u' in noiseCode and '(hash >> 15)) & 65535' in noiseCode
def noise(n):
 h=(n*2654435761)&0xffffffff
 return ((h^(h>>15))&65535)/65535
sheet=load(assets/'M47/Data/Levels/C10_L455.json')['blueprints'][0]
assert sheet['pinEdge']=='left'
arcs=[]
for i,pin in enumerate(sheet['pins']):
 k=pin['y']*193+pin['x']*41+i*17
 vx=-2.15+(1 if k%2==0 else -1)*(1.55+1.4*noise(k))
 vy=4.65+1.4*noise(k+11)
 arcs.append(dict(index=i,x=pin['x'],y=pin['y'],seed=k,
                  vx=round(vx,4),peakTiles=round(vy*vy/(4*11.7),4),peakSeconds=round(vy/(2*11.7),4)))
assert all(a['vx']<0 for a in arcs)
for name,rows in [('ReferencePin',track),('ReferenceRolls',sweeps),('UnityArcs',arcs)]:
 with (O/(name+'.csv')).open('w',newline='',encoding='utf-8') as fp:
  w=csv.DictWriter(fp,fieldnames=rows[0].keys());w.writeheader();w.writerows(rows)
print('Orange head peak (approx. rows)',round((track[0]['y']-min(p['y'] for p in track))/93.5,2))
print('Unity standard motion',min(a['peakTiles'] for a in arcs),max(a['peakTiles'] for a in arcs))
