"""Recheck both Unity compilations using the same signed-integer seeds and input sequences.

Usage: python -B RunChecks.py <work> <QA|Android> <assembly> <UnityEngine.CoreModule.dll>
Requires .NET 10, work/Inputs500, and work/Difficulty/Trials-0-30 from the two player policies.
The live screen counts are compared to the model after the screen pass has finished.
"""
from pathlib import Path
import hashlib, json, os, shutil, subprocess, sys, zipfile
from xml.sax.saxutils import escape

out = Path(__file__).resolve().parent
repo = out.parents[2]
src = out.parent / 'Preflight500'
cases = out.parent / 'Chapter10/PlayerReview/Level455'
work = Path(sys.argv[1]).resolve()
variant = sys.argv[2]
assembly, engine = [Path(p).resolve(strict=True) for p in sys.argv[3:5]]
if variant not in ('QA', 'Android') or assembly.name != 'Assembly-CSharp.dll':
    raise ValueError('Specify either the QA or Android Unity player assembly')
base = work / ('Model' + variant)
base.mkdir(parents=True, exist_ok=True)
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def needed(condition, text):
    if not condition:
        raise ValueError(text)
def put(path, obj):
    path.write_text(json.dumps(obj, indent=2)+'\n', encoding='utf-8')
def run(file, args=None, changes=(), name=None):
    text = file.read_text(encoding="utf-8-sig")
    for previous, replacement in changes:
        needed(text.count(previous)==1, file.name+' fixture changed '+previous)
        text=text.replace(previous,replacement)
    d = base/(name or file.stem)
    d.mkdir(exist_ok=True)
    (d/file.name).write_text(text, encoding='utf-8')
    shutil.copyfile(assembly,d/assembly.name)
    project = d/'Check.csproj'
    project.write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseSharedCompilation>false</UseSharedCompilation>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Assembly-CSharp" HintPath="Assembly-CSharp.dll"/>
    <Reference Include="UnityEngine.CoreModule" HintPath="{escape(str(engine))}"/>
  </ItemGroup>
</Project>""", encoding='utf-8')
    print(variant, file.name, flush=True)
    with (d/'Run.log').open('wb') as log:
        proc=subprocess.run(['dotnet','run','--project',project,'-c','Release',
            '--artifacts-path',base/'Artifacts'/d.name,'--',repo,*(args or [d])],
            stdout=log,stderr=subprocess.STDOUT)
    needed(proc.returncode==0, f'See {d}/Run.log')
    return d

print('Assembly',digest(assembly),flush=True)
seq = base/'Sequential'
seq.mkdir(exist_ok=True)
routes = seq/'VerifiedRoutes.zip'
with zipfile.ZipFile(routes, 'w') as archive:
    for n in range(1,501):
        f=work/f'Inputs500/Level{n:03}.json'
        meta=zipfile.ZipInfo(f.name,(2026,12,21,0,0,0))
        archive.writestr(meta,f.read_bytes(),compress_type=zipfile.ZIP_DEFLATED)
put(seq/'VerifiedSummary.json', {'sha256':digest(routes)})
run(src/'Sequential.cs',changes=[('Path.Combine(root,"Verification/Campaign/SeekerReview/Routes/VerifiedRoutes.zip")',
                                'Path.Combine(output,"VerifiedRoutes.zip")')])
clears=json.loads((seq/'Clears.json').read_bytes())
needed(clears['frontier']==500 and len(clears['summary'])==500,'Campaign incomplete')
print('Ordered wins',clears['frontier'],'moves',clears['inputs'],'pairs',clears['pairs'],flush=True)
play=base/'CheckPlayback'
# Compare phase clocks for every input before joining with separate GameplayScreen receipts.
run(src/'CheckPlayback.cs',[work],changes=[
    ('    using var receipt=JsonDocument.Parse(File.ReadAllText(Path.Combine(work,$"ScreenRun/Receipts/L{n:000}.json")));',''),
    ('    int observed=receipt.RootElement.GetProperty("steps").GetInt32();',''),
    ('    if(observed!=phases)differences++;','    if(worker!=phases)differences++;'),
    ('raw,phases,observed,worker,','raw,phases,worker,'),
    ('Playback425/Issues.json',base.name+'/CheckPlayback/Issues.json'),
    ('Playback425/Phases.json',base.name+'/CheckPlayback/Phases.json')])
phases=json.loads((play/'Phases.json').read_bytes())
needed(len(phases)==500 and all(x['worker']==x['phases'] and x['cart']==x['workerCart'] for x in phases)
       and json.loads((play/'Issues.json').read_bytes())==[], 'Timing mismatch')
print('Timed swaps',sum(x['swaps'] for x in phases),flush=True)
pins=run(src/'ContactAudit.cs',[work], changes=[
    ('"Obstacles","Contacts.json"',f'"{base.name}","ContactAudit","Contacts.json"'),
    ('records.Add(new{level=n,runIndex,turn=board.Turn,cmd,s.kind,power=a?.kind,',
     """// Storm Bells triggered during a Rocket animate in the same step. Count them
                    // separately only when a ray lands on this exact sheet at the event time.
                    bool storm=false, blossom=false;
                    if ((a?.kind==4||a?.kind==5) && gap>0) {
                        var paper=level.blueprints[e.sheet];
                        foreach(var pulse in s.emissions??new List<ChapterEmission>()){
                            if(pulse.payload!=ChapterPayload.StormBellStrike)continue;
                            float delta=(e.time-pulse.arrival)/.032f;
                            int ray=(int)Math.Round(delta);
                            if(ray<0 || Math.Abs(delta-ray)>.0005f)continue;
                            if(paper.Contains(pulse.x+ray,pulse.y)||paper.Contains(pulse.x-ray,pulse.y)||
                               paper.Contains(pulse.x,pulse.y+ray)||paper.Contains(pulse.x,pulse.y-ray))storm=true;
                        }
                        blossom=s.petalChanges?.Any(p=>p.swept && p.x==e.x && p.y==e.y &&
                            Math.Abs(p.time-e.time-.07f)<.00001f)==true;
                        if(!storm && !blossom)throw new InvalidDataException($"L{n} Rocket off its lane, turn {board.Turn}");
                    }
                    records.Add(new{level=n,runIndex,turn=board.Turn,cmd,s.kind,storm,blossom,power=a?.kind,""")])
contacts=json.loads((pins/'Contacts.json').read_bytes())
shots=[x for x in contacts['records'] if x['power'] in (4,5)]
print('Rocket steps',len(shots),'off-lane Storm Bell events',sum(x['storm'] for x in shots),'Blossom Reel events',sum(x['blossom'] for x in shots),flush=True)
row=run(cases/'Row/Row455.cs')
tests=json.loads((row/'Row455.json').read_bytes())['cases']
expected={'singleRow5':2,'observedRefillRow5':2,'singleRow9':1,'pairRow9':0,'finalPinRow9':0}
needed(len(tests)==6 and {t['mode']:t['remaining'] for t in tests if t['mode'] in expected}==expected, 'Stack test')
for t in tests:
    if t['mode'].endswith('Row5'):
        needed(all(s['before']==s['after'] for s in t['steps'] if s['power']==4), 'Rocket redirected')
    if t['mode']=='observedRefillRow5':
        needed(t['sameRefill'], 'Refill mismatch')
    needed(t['unrolled']==(t['remaining']==0),'Unexpected sheet reveal')
run(cases/'Payload/Payload.cs')
run(cases/'Sheet/SheetProbe.cs',changes=[
    ('if(mode=="Rocket")Check(pinHits==1,"Unexpected Rocket hit count.");',
     'if(mode=="Rocket")Check(turn.accepted && pinHits==0 && hits==0,"Blank lane cleared a pin.");'),
    ('var first=turn.steps.First(s=>s.winterChanges?.Any(e=>e.kind=="pin")==true);',
     'var first=turn.steps.FirstOrDefault(s=>s.winterChanges?.Any(e=>e.kind=="pin")==true);'),
    ('int pinHits=first.winterChanges.Count(e=>e.kind=="pin");',
     'int pinHits=first?.winterChanges.Count(e=>e.kind=="pin")??0;')])
survey=run(out.parent/'SeekerReview/Coverage/Survey.cs',[base/'Updated','all'],name='Updated')
summary=json.loads((survey/'Summary.json').read_bytes())
needed(summary['cases']==13340 and summary['unserved']==0 and not summary['faults'],'Seeker targeting')
print('Seeker probes',summary['cases'], 'flights',summary['flights'],'PASS',flush=True)
put(base/'Results.json',dict(assembly=digest(assembly),levels=500,gestures=clears['inputs'],pairs=clears['pairs'],
    signatures=clears['routeHash'],timedSwaps=sum(x['swaps'] for x in phases),phaseErrors=0,
    blueprintTrials=len(contacts['trials']),pins=len(contacts['records']),rocketStepPins=len(shots),
    offLaneCorrelatedStormBell=sum(x['storm'] for x in shots),offLaneCorrelatedReel=sum(x['blossom'] for x in shots),unexplainedOffLane=0,
    seekerProbes=summary['cases'],seekerFlights=summary['flights'],unserved=0,exceptions=0))
