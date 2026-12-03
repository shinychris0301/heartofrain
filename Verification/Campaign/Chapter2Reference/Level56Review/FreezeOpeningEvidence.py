from pathlib import Path
import hashlib,json,colorsys,statistics
from PIL import Image
OUT=Path(__file__).resolve().parent
ROOT=next(p for p in OUT.parents if (p/'Codex_Handoff').is_dir())
def bind(p): return dict(path=p.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest(),bytes=p.stat().st_size)
def write(n,o): (OUT/n).write_text(json.dumps(o,indent=2,allow_nan=False)+'\n',encoding='utf-8')
frame=OUT/'SourceFrames/OpeningCleanCandidate/Frame_0001415985.png'
selection=json.loads((frame.parent/'Selection.json').read_text())
video=ROOT/selection['video']['path']
assert bind(video)['sha256']==selection['video']['sha256']
img=Image.open(frame).convert('RGB')
cells=[]
for row,letters in enumerate(['ggyy','yyr','rg','g']):
 for x,c in enumerate(letters):
  px,py=round(89+x*90.3),round(416+row*90.3)
  samples=[colorsys.rgb_to_hsv(*(v/255 for v in img.getpixel((u,v)))) for u in range(px-6,px+7) for v in range(py-6,py+7)]
  med=[statistics.median(s[i] for s in samples) for i in range(3)]
  h=med[0]*360
  inferred=2 if h<20 or h>345 else 4 if 30<h<65 else 1 if 80<h<145 else None
  color={'g':1,'r':2,'y':4}[c]
  assert inferred==color,(x,row,h,color)
  cells.append(dict(x=x,y=10-row,rowTopDown=row,color=color,source=bind(frame),pts=1415985,timeBase='1/90000',seconds=15.733167,
   centerPixels=[px,py],roiPixels=[px-6,py-6,13,13],medianHSV=dict(hDegrees=h,s=med[1],v=med[2]),
   provenance='Direct clean settled opening before external Orb placement; no board translation at selected frame.'))
sources=[bind(frame),bind(video),bind(ROOT/'Verification/Campaign/Chapter2Reference/Layouts/Level056.json')]
common=dict(version=1,level=56,status='PASS',sources=sources,geometry=dict(columns=9,rows=11,firstCellCenterPixels=[89,416],pitchPixels=[90.3,90.3],coordinateConvention='runtime y increases upward; source rowTopDown increases downward'),
 scope='Retained original source media only. All10ordinary cells directly visible before Orb; no replay/refill/RNG inference. Originalledger/data unchanged by this audit.')
write('OpeningColorEvidence.json',dict(**common,ordinaryCells=10,confirmedCells=cells,regularPalette=[1,2,4,5],reservedRegularIDsExcluded=[0,3],
 correctedUnknown=dict(x=0,y=8,color=2,previousUnverifiedLocalColor=5),
 caveats=['Purple casing/flower art is obstacle color, not regulartileID3. The chosen frame contains no starting power item; the later Orb is visibly inserted by an external event.']))
write('RecoveredOpeningColors.json',dict(level=56,status='PASS',sources=[dict(path=s['path'],sha256=s['sha256']) for s in sources[:2]],
 recoveredCells=[dict(x=0,y=8,color=2,sourceSymbol='r')],cleanGridTopDown=['ggyyFFFF#','yyrFFFF##','rgFFFF##R','gFFFF##RR','FFFF##RRR','FFF##RRRR','FF##RRRRR','F##RRRRRR','##RRRRRRR','#RRRRRRRR','#RRRRRRRR']))
print(json.dumps({n:bind(OUT/n)['sha256'] for n in ['OpeningColorEvidence.json','RecoveredOpeningColors.json']}))
