using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

string root=args[0],work=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString};
var levels=args[2]=="all"?Enumerable.Range(1,500).ToArray():args[2].Split(',').Select(int.Parse).ToArray();
string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
var begin=typeof(BoardModel).GetMethod("BeginTurn",BindingFlags.Instance|BindingFlags.NonPublic);
var resolve=typeof(BoardModel).GetMethod("ResolveActivation",BindingFlags.Instance|BindingFlags.NonPublic);
void Check(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
const int Rain=11;
bool Candidate(BoardModel board,Piece p){
    if(p.family!="gem"||!board.SwapEndpoint(p))return false;
    var injection=p.Copy();injection.family="power";injection.power=Rain;injection.color=-1;
    return board.CanActivatePower(injection);
}
var cases=new(int source,int partner,string label)[]{(11,-1,"Rain"),(16,-1,"Golden"),(11,11,"RainPair"),(16,16,"GoldenPair"),(16,11,"Mixed"),(16,5,"GoldenVertical"),(11,4,"RainHorizontal"),(16,21,"GoldenBomb"),(11,21,"RainBomb"),(11,5,"RainVertical"),(16,4,"GoldenHorizontal"),(11,7,"RainOrb"),(16,7,"GoldenOrb")};
var all=new List<Probe>();
var observations=new List<object>();
var faults=new List<string>();
var levelsPath=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels");
var frozen=new List<CaseBoard>();
var previous=Path.Combine(root,"Verification/Campaign/SeekerReview/Coverage/Original.zip");
if(Path.GetFileName(work)=="Updated"){
    using var baseline=ZipFile.OpenRead(previous);
    using var input=baseline.GetEntry("Checkpoints.json").Open();
    frozen=JsonSerializer.Deserialize<List<CaseBoard>>(input,options);
}
foreach(var n in levels){
    try { Run(n); }
    catch(Exception ex){Console.WriteLine($"Failure {n} {ex.GetBaseException()}");faults.Add(n+" "+ex.GetBaseException().Message);}
    if(n%50==0)Console.WriteLine($"{n} checked, cases {all.Count}, suspect {all.Count(r=>r.skipped.Length>0)}");
}
var grouped=all.GroupBy(r=>r.kind).Select(group=>new {
    test=group.Key, cases=group.Count(),flights=group.Sum(t=>t.targets.Length),
    offered=group.Count(t=>t.available>0),unserved=group.Count(t=>t.skipped.Length>0),
    noObstacleEvent=group.Count(t=>t.available>0 && t.effects.Length==0),
    uncovered=group.Count(t=>t.remaining.Length>0),repeatable=group.Count(t=>t.repeat.Length>0),lowerTier=group.Count(t=>t.overBody.Length>0),
    barePaper=group.Count(t=>t.targets.Any(p=>p.site=="paper")),fallback=group.Count(t=>t.targets.Any(p=>!p.useful)),
    examples=group.Where(t=>t.skipped.Length>0).Select(t=>t.level).Take(20).ToArray()
}).ToArray();
using(var package=new ZipArchive(File.Create(Path.Combine(work,"Survey.zip")),ZipArchiveMode.Create)){
    void Save(string name,object value){
        var file=package.CreateEntry(name,CompressionLevel.Optimal);file.LastWriteTime=new DateTimeOffset(2026,12,16,0,0,0,TimeSpan.Zero);
        using var entry=file.Open();JsonSerializer.Serialize(entry,value,options);
    }
    Save("Checkpoints.json",frozen);Save("Boards.json",observations);Save("Inputs.json",all);
}
var summary=new{host="Managed .NET 10 using Assembly-CSharp.dll",assembly=Hash(Path.Combine(work,"Assembly-CSharp.dll")),source=Hash(Path.Combine(work,"Survey.cs")),levels=all.Select(r=>r.level).Distinct().Count(),cases=all.Count,flights=all.Sum(t=>t.targets.Length),unserved=all.Count(r=>r.skipped.Length>0),uncovered=all.Count(r=>r.remaining.Length>0),repeatable=all.Count(r=>r.repeat.Length>0),lowerTier=all.Count(r=>r.overBody.Length>0),grouped,faults};
var serialized=JsonSerializer.Serialize(summary,new JsonSerializerOptions{WriteIndented=true});
File.WriteAllText(Path.Combine(work,"Summary.json"),serialized+Environment.NewLine);
Console.WriteLine($"Cases {all.Count}, flights {summary.flights}, suspect {summary.unserved}, exceptions {faults.Count}");
return faults.Count>0?1:0;

void Run(int n){
    var file=Path.Combine(levelsPath,$"C{(n-1)/50+1:00}_L{n:000}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(file),options);
    if(Path.GetFileName(work)=="Original")Prepare(n,level);
    foreach(var scenario in frozen.Where(b=>b.level==n))Inspect(n,level,file,scenario);
}
void Prepare(int n,LevelData level){
    var initial=new BoardModel(level);
    int w=level.columns,h=level.rows;
    int Key(Cell c)=>c.x+w*c.y;
    var pref=new List<string>();
    for(int count=0;count<10;count++){
        Piece guide=initial.LockerLessonRocket();
        TurnResult command=null;
        if(initial.OpeningHammerPending)command=initial.UseFreeOpeningHammer(level.freeOpeningHammerX,level.freeOpeningHammerY);
        else if(initial.OpeningAxePending)command=initial.UseFreeOpeningAxe();
        else if(initial.OpeningAtlasPending)command=initial.UseFreeOpeningAtlas();
        else if(initial.OpeningRamPending)command=initial.UseFreeOpeningRam();
        else if(guide!=null)command=initial.Tap(guide.x,guide.y);
        else if(initial.LaserOpeningPending442)command=initial.Turn==0?initial.Swap(2,5,3,5):initial.Swap(3,0,4,0);
        else if(initial.MillCartOpeningPending){var s=level.millCartOpeningSwap;command=initial.Swap(s[0].x,s[0].y,s[1].x,s[1].y);}
        else if(!initial.Pieces.Values.Any(p=>p.family=="gem"&&initial.SwapEndpoint(p))){
            var source=initial.Pieces.Values.FirstOrDefault(initial.CanActivatePower);
            if(source!=null) command=initial.Tap(source.x,source.y);
        }
        if(command==null)break;
        Check(command.accepted,command.reason);
        pref.Add(command.steps[0].kind);
    }
    Check(initial.Status=="Playing","Opening complete before Seeker setup");
    var cp=initial.Checkpoint();
    frozen.Add(new CaseBoard(n,"open",pref.ToArray(),cp));
    // Sweep from a central pair or a single Bomb to uncover lower layers.
    // Prefer a live position with few remaining bodies and room for a decoy.
    var later=new List<(string command,BoardCheckpoint state)>();
    int Center(Piece p)=>Math.Abs(2*p.x-w+1)+Math.Abs(2*p.y-h+1);
    var cells=initial.Pieces.Values.Where(p=>Candidate(initial,p)).OrderBy(Center).ThenBy(Key).ToArray();
    foreach(var style in new[]{(7,7),(4,21),(21,-1)}){
        var a=cells.FirstOrDefault(x=>style.Item2<0||cells.Any(y=>Math.Abs(x.x-y.x)+Math.Abs(x.y-y.y)==1));
        if(a==null)continue;
        var b=style.Item2<0?null:cells.First(y=>Math.Abs(a.x-y.x)+Math.Abs(a.y-y.y)==1);
        var board=BoardModel.FromCheckpoint(level,cp);
        board.InjectReviewPower(a.x,a.y,style.Item1);
        if(b!=null)board.InjectReviewPower(b.x,b.y,style.Item2);
        var turn=b!=null?board.Swap(a.x,a.y,b.x,b.y):board.Tap(a.x,a.y);
        if(!turn.accepted||board.Status!="Playing")continue;
        var gems=board.Pieces.Values.Where(p=>Candidate(board,p)).ToArray();
        if(gems.Length<3)continue;
        int k=b==null?-1:Key(b);
        later.Add(($"{style.Item1}@{Key(a)}+{style.Item2}@{k}",board.Checkpoint()));
    }
    var follow=later.OrderByDescending(s=>s.state.board.pieces.Any(p=>p.family is "egg" or "vault" or "riverfish" or "volt" or "power" or "pail") || s.state.board.petalCells?.Length>0 || s.state.board.snowCells?.Length>0)
         .ThenBy(s=>s.state.board.pieces.Count(p=>p.family is not ("gem" or "power"))).FirstOrDefault();
    if(follow.state!=null)frozen.Add(new CaseBoard(n,"advanced",pref.Append(follow.command).ToArray(),follow.state));
    if(level.cameraBindingVersion==1){
        // Control for a caged power competing with an exposed camera. Keep
        // geometry fixed and run just the real camera transitions, twice.
        var record=frozen.Last(b=>b.level==n);
        var board=BoardModel.FromCheckpoint(level,record.state);
        var spot=board.Pieces.Values.Where(p=>Candidate(board,p)).OrderByDescending(Center).ThenBy(Key).FirstOrDefault();
        if(spot!=null&&board.InjectReviewPower(spot.x,spot.y,21)){
            var bind=typeof(BoardModel).GetMethod("AdvanceCameraBinding",BindingFlags.Instance|BindingFlags.NonPublic);
            for(int i=0;i<2;i++)bind.Invoke(board,new object[]{new TurnResult()});
            if(board.Pieces.Values.Any(p=>p.CameraBound))
                frozen.Add(new CaseBoard(n,"cage",record.prefix.Append($"21@{Key(spot)},bind,bind").ToArray(),board.Checkpoint()));
        }
    }
}
void Inspect(int n,LevelData level,string file,CaseBoard scenario){
    var cp=scenario.state;
    var initial=BoardModel.FromCheckpoint(level,cp);
    int w=level.columns,h=level.rows;
    int Key(Cell c)=>c.x+w*c.y;
    var opening=cp.board;
    var available=opening.pieces.Where(p=>Candidate(initial,p)).ToArray();
    var pinSites=(opening.blueprintPins??Array.Empty<BlueprintPin>()).Select(Key).ToHashSet();
    var sheets=(opening.blueprintPins??Array.Empty<BlueprintPin>()).Select(p=>p.sheet).Distinct().Select(i=>level.blueprints[i]).ToArray();
    var snow=(opening.snowCells??Array.Empty<Cell>()).Select(Key).ToHashSet();
    var petals=(opening.petalCells??Array.Empty<Cell>()).Select(Key).ToHashSet();
    var spikes=(opening.spikeTrapCells??Array.Empty<Cell>()).Select(Key).ToHashSet();
    var floor=(opening.coveredFloorCells??Array.Empty<Cell>()).Select(Key).ToHashSet();
    string Site(Piece p){
        int key=Key(p);
        if(pinSites.Contains(key))return "pin";
        if(sheets.Any(s=>s.Contains(p.x,p.y)))return "paper";
        if(p.family=="coop")return p.occupied?"coop":"emptyCoop";
        if(p.family=="power"&&p.CameraBound)return "bound";
        if(p.family is not ("gem" or "power" or "empty"))return p.family;
        if(snow.Contains(key))return "snowGround";
        if(spikes.Contains(key))return "spikeTrap";
        if(petals.Contains(key))return "petal";
        if(level.soilMode&&!floor.Contains(key))return "soil";
        return p.family;
    }
    int Dist(Cell p,Cell q)=>Math.Abs(p.x-q.x)+Math.Abs(p.y-q.y);
    var choices=available.OrderBy(p=>Site(p)=="gem"?0:1).ThenBy(p=>Math.Abs(2*p.x-w+1)+Math.Abs(2*p.y-h+1)).ThenBy(Key).ToArray();
    var sourceCell=choices.FirstOrDefault(a=>choices.Any(b=>Dist(a,b)==1))??choices.FirstOrDefault();
    Check(sourceCell!=null,"No swappable ordinary cell");
    var partnerCell=choices.FirstOrDefault(a=>Dist(a,sourceCell)==1);
    var decoy=scenario.position=="advanced" ? choices.Where(p=>p!=sourceCell&&p!=partnerCell&&Site(p)=="gem").OrderByDescending(p=>Dist(p,sourceCell)).FirstOrDefault():null;
    if(decoy!=null){
        Check(initial.InjectReviewPower(decoy.x,decoy.y,21),"Decoy");
        cp=initial.Checkpoint();
        opening=cp.board;
    }
    var control=BoardModel.FromCheckpoint(level,cp);
    Check(control.InjectReviewPower(sourceCell.x,sourceCell.y,Rain),"Probe origin");
    var probeState=control.Checkpoint();
    var cells=new Dictionary<int,SiteInfo>();
    string[] Effects(BoardStep s,TurnResult turn){
        var e=s.damage.Where(d=>d.family!="watchlantern"||d.beforeHP!=d.afterHP).Select(d=>d.family).Concat(s.collections.Select(t=>t.family)).Concat(s.removed.Where(r=>r.piece.family is not ("gem" or "power")).Select(r=>r.piece.family)).ToList();
        if(s.winterChanges!=null)e.AddRange(s.winterChanges.Select(c=>c.kind));
        if(s.petalChanges?.Count>0)e.Add("petal");
        if(s.floorChanges.Count>0)e.Add(level.soilMode?"soil":"floor");
        if(s.obstacleContacts.Any(c=>c.activation?.StartsWith("turtle_trigger/")==true)&&turn.steps.Any(t=>t.turtleRoll!=null&&(t.turtleRoll.fromX!=t.turtleRoll.toX||t.damage.Count>0)))e.Add("millcart");
        if(s.before.spikeTrapCells?.Length!= (s.after.spikeTrapCells?.Length))e.Add("spikeTrap");
        if(s.emissions?.Count>0)e.Add("emission");
        return e.Order().ToArray();
    }
    // A single real Rain flight with all launch contacts suppressed. Comparing
    // against the same source with no flight isolates the tested destination.
    string[] Delivered(Piece p,int color=-1){
        var board=BoardModel.FromCheckpoint(level,probeState);
        var origin=board.At(sourceCell.x,sourceCell.y);
        var plan=new ReviewPlan{kind=Rain,targetColor=color,columns=w,rows=h,originX=origin.x,originY=origin.y,
            tiles=Array.Empty<ReviewTile>(),flights=p==null?Array.Empty<ReviewFlight>():new[]{new ReviewFlight{targetX=p.x,targetY=p.y,start=.1f,travel=.3f}}};
        var a=new Activation{kind=Rain,color=color,originId=origin.id,playerTriggered=true,consumedPlan=plan};
        var result=new TurnResult();
        begin.Invoke(board,new object[]{result});
        resolve.Invoke(board,new object[]{a,result,new HashSet<int>()});
        return Effects(result.steps.Single(t=>t.powerPlan==plan),result);
    }
    var empty=Delivered(null);
    var vacant=initial.Active.Where(k=>initial.At(k%w,k/w)==null).Order().Select(k=>new Piece{x=k%w,y=k/w,id=~k,family="empty"});
    foreach(var p in opening.pieces.Concat(vacant)){
        var name=Site(p);
        var outcomes=new List<string>();
        if(p.id!=sourceCell.id && name is not ("paper" or "gem" or "power" or "empty")){
            outcomes.AddRange(Delivered(p));foreach(var e in empty)outcomes.Remove(e);
        }
        cells[Key(p)]=new SiteInfo(p.x,p.y,name is "paper" or "pin"?~Key(p):p.IsAnchor?p.id:p.FootprintOwnerId,name,outcomes.ToArray());
    }
    observations.Add(new{level=n,scenario.position,definition=Hash(file),prefix=scenario.prefix,width=w,height=h,source=Key(sourceCell),partner=partnerCell==null?-1:Key(partnerCell),decoy=decoy==null?-1:Key(decoy),cells=cells.Values});
    var colored=new Dictionary<(int key,int color),bool>();
    foreach(var (source,partner,name) in cases){
        if(partner>=0&&partnerCell==null)continue;
        int expected=partner<0?source:BoardModel.Combo(source,partner);
        var board=BoardModel.FromCheckpoint(level,cp);
        var a=partner<0?sourceCell:partnerCell;
        Check(board.InjectReviewPower(a.x,a.y,source),"Seeker");
        if(partner>=0)Check(board.InjectReviewPower(sourceCell.x,sourceCell.y,partner),"Pair");
        var turn=partner<0?board.Tap(a.x,a.y):board.Swap(a.x,a.y,sourceCell.x,sourceCell.y);
        Check(turn.accepted,name+": "+turn.reason);
        var step=turn.steps.First(t=>t.powerPlan!=null);
        var plan=step.powerPlan;
        Check(plan.kind==expected,"Pair activation");
        var origin=step.before.pieces.Single(p=>p.x==plan.originX&&p.y==plan.originY);
        var second=partner<0?null:step.before.pieces.Single(p=>p.id!=origin.id&&(Key(p)==Key(a)||Key(p)==Key(sourceCell)));
        var live=new LiveBoardInput(control,origin,second);
        var contacts=LivePowerPlan.Contacts(plan,live,"root");
        var used=contacts.Select(Key).Append(Key(origin)).ToHashSet();
        if(second!=null)used.Add(Key(second));
        int Owner(int k)=>cells.TryGetValue(k,out var v)?v.owner:-1;
        var launched=contacts.Where(c=>c.activation.StartsWith("root/launch")).Select(Key).Append(Key(origin)).ToHashSet();
        if(second!=null)launched.Add(Key(second));
        var spent=used.Select(Owner).ToHashSet();
        bool Useful(int key){
            if(!cells.TryGetValue(key,out var cell)||cell.outcomes.Length==0)return false;
            if(cell.site!="cabinet"||level.cabinetColorVersion!=1||plan.targetColor<0)return true;
            var pair=(key,plan.targetColor);
            if(!colored.TryGetValue(pair,out var hit)){
                var real=Delivered(initial.At(cell.x,cell.y),plan.targetColor).ToList();
                foreach(var e in empty)real.Remove(e);
                colored[pair]=hit=real.Count>0;
            }
            return hit;
        }
        var pool=cells.Where(kv=>Useful(kv.Key)&&!launched.Contains(kv.Key)).Select(kv=>kv.Value).ToArray();
        var flights=plan.flight==null?plan.flights??Array.Empty<ReviewFlight>():new[]{plan.flight};
        // First-wave response at this coordinate or its shared body. This
        // does not attribute a hit to a specific child when contacts overlap.
        bool Responded(SiteInfo p){
            bool Here(Cell c)=>c.x==p.x&&c.y==p.y;
            switch(p.site){
                case "pin": return step.winterChanges?.Any(c=>c.kind=="pin"&&Here(c))==true;
                case "coop": return step.collections.Any(c=>c.family=="goldenegg"&&Here(c));
                case "bound": return step.damage.Any(c=>c.family=="cameraBinding"&&Here(c)&&c.beforeCoverHP==1&&c.afterCoverHP==0);
                case "soil": return step.floorChanges.Any(Here);
                case "snowGround": return step.winterChanges?.Any(c=>c.kind=="snow"&&Here(c))==true;
                case "spikeTrap": return step.after.spikeTrapCells?.Any(Here)!=true;
                case "petal": return step.collections.Any(c=>c.family=="petal"&&Here(c));
                case "millcart": return turn.steps.Any(t=>t.turtleRoll?.actorId==p.owner);
                case "power": case "gem": case "paper": return false;
                default: return step.damage.Any(d=>d.id==p.owner&&(d.family!="watchlantern"||d.beforeHP!=d.afterHP))||
                           step.removed.Any(r=>r.piece.id==p.owner)||step.collections.Any(Here);
            }
        }
        var targets=flights.Select(f=>{
            var p=cells[f.targetX+w*f.targetY];
            return new Target(f.targetX,f.targetY,p.site,Useful(f.targetX+w*f.targetY),Responded(p),p.site=="millcart"&&
                turn.steps.Any(t=>t.turtleRoll?.actorId==p.owner&&t.turtleRoll.fromX==t.turtleRoll.toX&&t.damage.Count==0));
        }).ToArray();
        // A shared quota can be exhausted by other boxes before this one
        // is touched. Any box removed with the group is no longer available.
        bool Untouched(SiteInfo cell){
            if(spent.Contains(cell.owner))return false;
            if(cell.site=="ghostbox"){
                var limit=level.ghostReleaseLimitPerTurn==0?6:level.ghostReleaseLimitPerTurn;
                if(!step.after.pieces.Any(p=>p.family=="ghostbox")||
                   limit>0&&step.collections.Count(c=>c.family=="ghost")>=limit)return false;
            }
            return true;
        }
        var fallback=targets.Any(t=>!t.useful)||targets.Length==0;
        var skipped=!fallback?Array.Empty<string>():pool.Where(Untouched).Select(x=>x.site).Distinct().Order().ToArray();
        // Test a second hit after all passengers have arrived. This checks
        // residual health and reusable emitters separately from untouched sites.
        bool Repeat(SiteInfo cell){
            var stage=BoardModel.FromCheckpoint(level,cp);
            stage.InjectReviewPower(origin.x,origin.y,origin.power);
            if(second!=null)stage.InjectReviewPower(second.x,second.y,second.power);
            var modified=(ReviewPlan)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(plan,null);
            modified.flight=null;
            float time=contacts.Select(c=>c.time).DefaultIfEmpty(0).Max()+1;
            modified.flights=flights.Append(new ReviewFlight{targetX=cell.x,targetY=cell.y,start=time,travel=.3f}).ToArray();
            var replay=new TurnResult();
            begin.Invoke(stage,new object[]{replay});
            var fire=new Activation{kind=plan.kind,originId=stage.At(origin.x,origin.y).id,
                partnerId=second==null?-1:stage.At(second.x,second.y).id,playerTriggered=true,consumedPlan=modified};
            resolve.Invoke(stage,new object[]{fire,replay,new HashSet<int>()});
            var extra=replay.steps.First(t=>t.powerPlan==modified);
            // Visual delays can put an earlier cabinet hit after this trial's
            // arrival. Count additional effects instead of comparing times.
            bool Damaged(Damage d)=>(d.id==cell.owner||d.x==cell.x&&d.y==cell.y)&&
                                    (d.family!="watchlantern"||d.beforeHP!=d.afterHP);
            bool Here(Cell c)=>c.x==cell.x&&c.y==cell.y;
            int Pins(BoardStep s)=>s.winterChanges?.Count(c=>c.kind=="pin"&&Here(c))??0;
            return extra.damage.Count(Damaged)>step.damage.Count(Damaged)||
                   extra.collections.Count(Here)>step.collections.Count(Here)||Pins(extra)>Pins(step);
        }
        var residual=(!fallback&&!targets.Any(t=>t.site is "bound" or "millcart"))?Array.Empty<SiteInfo>():cells.Where(kv=>Useful(kv.Key)&&spent.Contains(kv.Value.owner))
            .Select(kv=>kv.Value).Where(x=>x.site is not ("millcart" or "bound" or "soil" or "snowGround" or "spikeTrap" or "petal"))
            .Where(x=>x.site=="pin" ? step.after.blueprintPins?.Any(p=>p.x==x.x&&p.y==x.y)==true : step.after.pieces.Any(p=>p.id==x.owner))
            .DistinctBy(x=>x.owner).Where(Repeat).ToArray();
        // One active owner may occupy several cells. A launch or a flight
        // on one cell does not rule out a legal distinct seat on another.
        var remaining=residual.SelectMany(anchor=>pool.Where(cell=>cell.owner==anchor.owner&&!used.Contains(cell.x+w*cell.y)))
            .Where(Repeat).Select(cell=>cell.site).Distinct().Order().ToArray();
        var repeat=residual.Select(cell=>cell.site).Except(remaining).Distinct().Order().ToArray();
        var assigned=targets.Select(t=>t.x+w*t.y).ToArray();
        Check(assigned.Length==assigned.Distinct().Count(),"Duplicate landing "+name);
        Check(!assigned.Any(launched.Contains),"Launch overlap "+name);
        var overBody=targets.Any(t=>t.site is "bound" or "millcart")?pool.Where(x=>Untouched(x)&&x.site is not ("millcart" or "bound" or "soil")).Select(x=>x.site).Distinct().Order().ToArray():Array.Empty<string>();
        var effects=Effects(step,turn);
        var modes=targets.Select(t=>t.site).Distinct().Order().ToArray();
        all.Add(new Probe(n,scenario.position,name,pool.Length,targets,skipped,repeat,remaining,overBody,launched.Order().ToArray(),effects,modes,turn.steps.Count,CampaignReplayRules.Fingerprint(board)));
    }
}
record SiteInfo(int x,int y,int owner,string site,string[] outcomes);
record Target(int x,int y,string site,bool useful,bool responded,bool stationaryTurtle);
record CaseBoard(int level,string position,string[] prefix,BoardCheckpoint state);
record Probe(int level,string position,string kind,int available,Target[] targets,string[] skipped,string[] repeat,string[] remaining,string[] overBody,int[] launched,string[] effects,string[] modes,int steps,string terminal);

