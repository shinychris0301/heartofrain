from pathlib import Path
import json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[3];SRC=ROOT/'Unity/Assets/HeartOfTheRain';OUT=ROOT/'Verification/Evidence/GoldenHeart/Review453';T=Path(__file__).parent
def read(p):return p.read_text(encoding='utf-8-sig')
def write(p,s):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(s,encoding='utf-8')
def edit(rel,a,b):
 p=SRC/rel;s=read(p);assert a in s,rel;write(p,s.replace(a,b))
receipt=json.loads(read(OUT/'SourceBaseline/Receipt.json'))
for rel in ['M46/Runtime/BoardPresentation.cs','M47/Runtime/GameplayScreen.cs']:
 assert rel not in [r['path'] for r in receipt];p=OUT/'SourceBaseline'/rel;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(SRC/rel,p);receipt.append(dict(path=rel,sha256=hashlib.sha256((SRC/rel).read_bytes()).hexdigest()))
write(OUT/'SourceBaseline/Receipt.json',json.dumps(receipt,indent=2))
archive=OUT/'PhoneA';archive.mkdir(exist_ok=True)
for name in ['DeviceChecks.json','ShellScatter.png','FallingShells.png','ShellFlightPeak.png','InstalledReceipt.json']:
 shutil.copy2(OUT/'Phone'/name,archive/name)
edit('M46/Runtime/BoardPresentation.cs','public bool laserPowerBarriers;public bool GuardianRight452;','public bool laserPowerBarriers;public bool GuardianRight452,EggScatter453;')
edit('M46/Runtime/BoardPresentation.cs','end=Mathf.Max(end,d.time+EggShellDuration+.08f);','end=Mathf.Max(end,d.time+(EggScatter453?1.08f:EggShellDuration)+.08f);')
edit('M46/Runtime/BoardPresentation.cs','if(d.afterHP==0&&t>=.04f&&t<EggShellDuration){','if(d.afterHP==0&&t>=.04f&&t<(EggScatter453?1.08f:EggShellDuration)){')
edit('M46/Runtime/BoardPresentation.cs','float vx=side*(.72f+.21f*(part%3));','float vx=side*(EggScatter453?1.15f+.28f*(part%3):.72f+.21f*(part%3));')
edit('M46/Runtime/BoardPresentation.cs','float x=d.x+side*.10f+vx*(1-Mathf.Exp(-age*1.7f))/1.7f;','float drag=EggScatter453?1.25f:1.7f;\n                        float x=d.x+side*(EggScatter453?.18f:.10f)+vx*(1-Mathf.Exp(-age*drag))/drag;')
edit('M46/Runtime/BoardPresentation.cs','43,.70f+.06f*(part%3));','43,EggScatter453?.82f+.08f*(part%3):.70f+.06f*(part%3));')
edit('M46/Runtime/BoardPresentation.cs','shell.alpha=1-Ease((age-.52f)/.30f);','shell.alpha=1-Ease((age-(EggScatter453?.72f:.52f))/.30f);')
edit('M47/Runtime/GameplayScreen.cs','SoilClear443=board.Level.soilClearVersion443==1,','SoilClear443=board.Level.soilClearVersion443==1,EggScatter453=board.Level.globalLevel==41&&board.Level.fallingEggs,')
edit('Verification/Editor/LevelFortyOne453Verification.cs','columns=9,rows=9,left=','columns=9,rows=9,EggScatter453=true,left=')
edit('Verification/Editor/LevelFortyOne453Verification.cs','v.Sample(s,s.before,.72f,0).Where(Shell)','v.Sample(s,s.before,.86f,0).Where(Shell)')
edit('Verification/Editor/LevelFortyOne453Verification.cs','v.Sample(s,s.before,.9f,0).Any(Shell)','v.Sample(s,s.before,1.12f,0).Any(Shell)')
edit('Verification/Editor/LevelFortyOne453Verification.cs','new[]{-1f,.08f,.30f,.72f}','new[]{-1f,.08f,.30f,.86f}')
edit('Verification/Editor/LevelFortyOne453Verification.cs','Need(v.Sample(s,s.before,.08f,0).Any','var legacyView=View();legacyView.EggScatter453=false;legacyView.Add(s,0);Need(!legacyView.Sample(s,s.before,.9f,0).Any(Shell)&&v.Sample(s,s.before,.9f,0).Any(Shell),"Older fixed-egg previews keep their original0.86-second effect;new41 retains its later scatter");Need(v.Sample(s,s.before,.08f,0).Any')
p=T/'CleanupPriorQA.ps1';s=read(p).replace("[string]$Folder='Phone')","[string]$Folder='Phone',[ValidatePattern('^[A-Za-z0-9]*$')][string]$BuildSuffix='A')").replace(r"'..\BuildA\BuildReceipt.json'",r"('..\Build'+$BuildSuffix+'\BuildReceipt.json')");write(p,s)
p=T/'WriteFindings.py';s=read(p).replace("BuildA/BuildReceipt.json","BuildB/BuildReceipt.json").replace('GoldenHeart_GameplayReview453A.apk','GoldenHeart_GameplayReview453B.apk').replace('Between0.12s and0.72s','Between0.12s and0.86s').replace('retire by0.9s','retire by1.08s').replace('Gameplay art,fragment physics andallGUIDs retained.','Gameplay art andallGUIDs retained;only new41 gets wider,larger,later-fading fragments.').replace('No redesign orart-file change was necessary for this pass.','Phone A revealed overlap andearly fading;B widens the arc,enlarges fragments anddelays their fade,with an exact legacy branch forolder levels. No art-file change.').replace('1.39-cell late drop','over-one-cell late drop');write(p,s)
print('New41-only scatter refinement prepared;A phone evidence preserved.')
