using System.Reflection;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
var path=Path.Combine(root,"Verification/Campaign/Chapter10");
string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
void Check(bool ok,string detail) {if(!ok) throw new InvalidDataException(detail);}
var results=new List<object>();
var detail=new List<object>();
var mismatch=0;
var archiveFile=Path.Combine(path,"WinningReplays.zip");
using var archive=ZipFile.OpenRead(archiveFile);
foreach(int n in new[]{455,465,470,480,490,495})
{
    var levelFile=Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{n}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(levelFile),options);
    int w=level.columns;
    foreach(var e in archive.Entries.Where(x=>x.Name.StartsWith($"Level{n}")))
    {
        using var stream=e.Open();
        var route=JsonSerializer.Deserialize<CampaignReplay>(stream,options);
        var board=new BoardModel(level,(uint)route.seed);
        var matchBoard=new BoardModel(level,(uint)route.seed);
        // Matches returns the same connected groups the engine iterates. Keep
        // only cells with a recorded removal or a power reward on this step.
        var matches=typeof(BoardModel).GetMethod("Matches",BindingFlags.NonPublic|BindingFlags.Instance);
        int nSteps=0,nPins=0,local=0,nDifferent=0,first=-1,firstStep=-1,nMiss=0;
        foreach(var m in route.actions)
        {
            Check(CampaignReplayRules.Apply(board,m,out var turn,out string message),message);
            int i=-1;
            foreach(var s in turn.steps)
            {
                i++;
                var actual=s.winterChanges?.Where(c=>c.kind=="pin").ToList();
                if(actual==null||actual.Count==0)continue;
                nSteps++;
                nPins+=actual.Count;
                var contacts=new List<(int x,int y,float t,string activation,bool direct)>();
                var before=s.before.pieces.ToDictionary(p=>p.x+w*p.y,p=>p);
                void Adjacent(int x,int y,float time,string id)
                {
                    contacts.Add((x-1,y,time,id,false));
                    contacts.Add((x+1,y,time,id,false));
                    contacts.Add((x,y-1,time,id,false));
                    contacts.Add((x,y+1,time,id,false));
                }
                if(s.kind=="match")
                {
                    var cells=s.removed.Where(r=>r.cause=="match").Select(r=>r.piece.x+w*r.piece.y).Concat(
                        s.created.Where(p=>p.family=="power").Select(p=>p.x+w*p.y)).ToHashSet();
                    matchBoard.Pieces.Clear();
                    foreach(var (k,p) in before) matchBoard.Pieces.Add(k,p);
                    int group=0;
                    foreach(var g in (System.Collections.IEnumerable)matches.Invoke(matchBoard,new object[]{null}))
                    {
                        var keys=(HashSet<int>)g.GetType().GetField("cells").GetValue(g);
                        string id="match_"+(group++);
                        foreach(int k in keys.Where(cells.Contains).Order())
                            Adjacent(k%w,k/w,.05f,id);
                    }
                }
                else if(s.kind=="power")
                {
                    var src=s.removed.Where(r=>r.cause=="source").Select(r=>r.piece).ToArray();
                    // Contacts uses the immutable plan, board dimensions and active
                    // cells, plus the partner power. No targets are reselected.
                    var live=new LiveBoardInput(board,src.FirstOrDefault()??s.powerSourceSnapshot,src.Skip(1).FirstOrDefault());
                    foreach(var c in LivePowerPlan.Contacts(s.powerPlan,live,"power"))
                    {
                        if(c.adjacentColorClear&&before.TryGetValue(c.x+w*c.y,out var gem)&&gem.family=="gem")
                            Adjacent(c.x,c.y,c.time,c.activation);
                        contacts.Add((c.x,c.y,c.time,c.activation,true));
                    }
                }
                // Mirror launch, lane and stacked-pin deduplication from HitBlueprint.
                // Strict locality changes only the candidate pin filter in Roll.
                var actions=new List<(int x,int y,float t,string activation,int sheet,int slot)>();
                foreach(var c in contacts)
                {
                    int sheet=Array.FindIndex(level.blueprints,d=>d.Contains(c.x,c.y));
                    if(sheet<0||!s.before.blueprintPins.Any(p=>p.sheet==sheet)) continue;
                    int slot=c.x+w*c.y;
                    if(c.direct)
                    {
                        var p=s.powerPlan;
                        if(p?.kind is 2 or 6)
                            slot=Math.Abs(c.x-p.originX)<=(p.kind==2?1:0)?c.x:w+c.y;
                        else if(s.booster!=null || p?.kind is 4 or 5 or 8 or 12 or 17) slot=0;
                    }
                    actions.Add((c.x,c.y,c.t,c.activation,sheet,slot));
                }
                List<(int x,int y,float t,string act,int sheet,int slot,int pin,int px,int py)> Roll(bool strict)
                {
                    var pins=s.before.blueprintPins.ToList();
                    var used=new HashSet<(string,int,int)>();
                    var hits=new List<(int,int,float,string,int,int,int,int,int)>();
                    foreach(var c in actions)
                    {
                        var pin=pins.Where(p=>p.sheet==c.sheet && (!strict || (p.x==c.x&&p.y==c.y)))
                            .OrderBy(p=>Math.Abs(c.x-p.x)+Math.Abs(c.y-p.y)).ThenBy(p=>p.index).FirstOrDefault();
                        if(pin==null||!used.Add((c.activation,c.sheet,c.slot)))continue;
                        pins.Remove(pin);
                        hits.Add((c.x,c.y,c.t,c.activation,c.sheet,c.slot,pin.index,pin.x,pin.y));
                    }
                    return hits;
                }
                var predicted=Roll(false);
                var exact=Roll(true);
                if(!actual.Select(p=>(p.sheet,p.index,p.time,p.x,p.y)).SequenceEqual(predicted.Select(p=>(p.sheet,p.pin,p.t,p.px,p.py))))
                {
                    mismatch++;
                    Console.WriteLine($"Miss {e.Name} T{board.Turn}#{i} {s.kind} {s.powerPlan?.kind}, actual {String.Join(' ',actual.Select(p=>(p.sheet,p.index,p.time)))}, predicted {String.Join(' ',predicted)}");
                    continue;
                }
                local+=exact.Count;
                bool changed=!actual.Select(p=>(p.sheet,p.index)).Order().SequenceEqual(exact.Select(p=>(p.sheet,p.pin)).Order());
                if(changed)
                {
                    if(first<0){first=board.Turn;firstStep=i;}
                    nDifferent++;
                }
                if(exact.Count<actual.Count)nMiss++;
                detail.Add(new{source=e.Name,turn=board.Turn,step=i,s.kind,power=s.powerPlan?.kind,
                  before=s.before.blueprintPins.Select(p=>new{p.sheet,p.index,p.x,p.y}),changed,
                  baseline=predicted.Select(p=>new{p.x,p.y,p.t,p.act,p.sheet,p.slot,p.pin,p.px,p.py}),
                  strict=exact.Select(p=>new{p.x,p.y,p.t,p.act,p.sheet,p.slot,p.pin,p.px,p.py}),
                  contacts=actions.Select(p=>new{p.x,p.y,p.t,p.activation,p.sheet,p.slot})});
            }
        }
        Check(board.Status=="Won",board.Status);
        results.Add(new{source=e.Name,level=n,route.seed,turns=board.Turn,pinSteps=nSteps,baselinePins=nPins,localOnArchivedSteps=local,
          changedPinSteps=nDifferent,stepsWithFewerPins=nMiss,firstTurn=first,firstStep,levelSha256=Hash(levelFile)});
        Console.WriteLine($"{e.Name} T{first}#{firstStep} changed {nDifferent}/{nSteps} fewer {nMiss} baselinePins={nPins} localOnArchivedSteps={local}");
    }
}
Check(results.Count==18,"Missing archive entries");
Check(mismatch==0,$"Projection invalid for {mismatch} baseline steps");
var receipt=new {host="Managed baseline, step-local contact projection, no changes to simulation",archiveSha256=Hash(archiveFile),
    assemblySha256=Hash(Path.Combine(output,"Assembly-CSharp.dll")),
    auditSha256=Hash(Path.Combine(output,"ContactAudit.cs")),results,detail};
File.WriteAllText(Path.Combine(output,"ContactAudit.json"),JsonSerializer.Serialize(receipt,options)+"\n");

