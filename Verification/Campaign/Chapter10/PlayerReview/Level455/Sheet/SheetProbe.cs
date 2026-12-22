using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;

var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
string Digest(string file)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
var campaign=Path.Combine(root,"Verification/Campaign/Chapter10");
var levelFile=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L455.json");
var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(levelFile),options);
using var archive=ZipFile.OpenRead(Path.Combine(campaign,"WinningReplays.zip"));
using var routeStream=archive.GetEntry("Level455.json").Open();
var route=JsonSerializer.Deserialize<CampaignReplay>(routeStream,options);
void Check(bool ok,string detail) {if(!ok)throw new InvalidDataException(detail);}
int[] Sleeves(BoardSnapshot s)=>s.pieces.Where(p=>p.family=="emerald" && p.IsAnchor).OrderByDescending(p=>p.y).Select(p=>p.coverHP).ToArray();
int[] Hp(BoardSnapshot s)=>s.pieces.Where(p=>p.family=="emerald" && p.IsAnchor).OrderByDescending(p=>p.y).Select(p=>p.hp).ToArray();
object[] Contacts(TurnResult turn){
    var contacts=new List<object>();
    foreach(var step in turn.steps){
        if(step.winterChanges?.Count>0 || step.damage.Any(d=>d.family=="emerald" || d.family=="syrupbottle" || d.family=="camera")){
            contacts.Add(new {
                step.kind,plan=step.powerPlan?.kind,
                pinBefore=step.before.blueprintPins.Length,pinAfter=step.after.blueprintPins.Length,
                events=step.winterChanges?.Select(e=>new {e.kind,e.index,e.x,e.y,e.time}),
                hpBefore=Hp(step.before),hpAfter=Hp(step.after),sleeveBefore=Sleeves(step.before),sleeveAfter=Sleeves(step.after),
                damage=step.damage.Where(d=>d.family=="emerald" || d.family=="syrupbottle" || d.family=="camera").Select(d=>new {d.family,d.x,d.y,d.beforeHP,d.afterHP,d.beforeCoverHP,d.afterCoverHP,d.time})
            });
            if(step.before.blueprintPins.Length>0)Check(Hp(step.before).SequenceEqual(Hp(step.after)) && Sleeves(step.before).SequenceEqual(Sleeves(step.after)),"Hidden Emerald damaged.");
        }
    }
    return contacts.ToArray();
}
var board=new BoardModel(level,(uint)route.seed);
var primary=new List<object>();
foreach(var move in route.actions.Take(5)){
    var before=board.Snapshot();
    Check(CampaignReplayRules.Apply(board,move,out var turn,out string error),error);
    var after=board.Snapshot();
    primary.Add(new {turn=board.Turn, move, pinsBefore=before.blueprintPins.Select(c=>new {c.index,c.x,c.y}),before=before.blueprintPins.Length,after=after.blueprintPins.Length,
         hpBefore=Hp(before),hpAfter=Hp(after),contacts=Contacts(turn)});
}
var controls=new List<object>();
var starting=new BoardModel(level,(uint)route.seed);
int blocked=0;
foreach(var s in starting.Snapshot().pieces.Where(p=>p.x>=4)){
    Check(!starting.SwapEndpoint(s) && !starting.CanActivatePower(s),"Unintended input");
    blocked++;
}
foreach(var stock in new[]{12,3,1})
foreach(var mode in new[]{"Rocket","Rocket+Bomb","Bomb","Hammer","Ram","Axe"}){
    var save=starting.Checkpoint();
    save.board.blueprintPins=save.board.blueprintPins.OrderBy(c=>Math.Abs(c.y-1)).ThenByDescending(c=>c.index).Take(stock).ToArray();
    var b=BoardModel.FromCheckpoint(level,save);
    if(mode.StartsWith("Rocket"))Check(b.InjectReviewPower(3,5,4),"Rocket placement");
    if(mode=="Rocket+Bomb")Check(b.InjectReviewPower(3,4,21),"Bomb placement");
    if(mode=="Bomb")Check(b.InjectReviewPower(3,5,21),"Bomb placement");
    TurnResult turn=mode switch{
        "Rocket"=>b.Tap(3,5),
        "Rocket+Bomb"=>b.Swap(3,5,3,4),
        "Bomb"=>b.Tap(3,5),
        _=>b.UseBooster(Enum.Parse<BoosterKind>(mode),6,4,new BoosterInventory())
    };
    var first=turn.steps.FirstOrDefault(s=>s.winterChanges?.Any(e=>e.kind=="pin")==true);
    int pinHits=first?.winterChanges.Count(e=>e.kind=="pin")??0;
    int hits=turn.steps.Sum(s=>s.winterChanges?.Count(e=>e.kind=="pin")??0);
    var changed=turn.steps.FirstOrDefault(s=>s.damage.Any(d=>d.family=="emerald"));
    Console.WriteLine($"{mode} {stock} accepted {turn.accepted} first {pinHits} total {hits} unroll {b.Snapshot().blueprintPins.Length==0} damage {changed?.kind}");
    if(mode=="Rocket")Check(pinHits==1,"Unexpected Rocket hit count.");
    controls.Add(new{mode,stock,turn.accepted,turn.reason,firstWavePins=pinHits,pinsInTurn=hits,remaining=b.Snapshot().blueprintPins.Length,
           firstDamagePhase=changed?.kind, movesLeft=b.Moves, contacts=Contacts(turn)});
}
// Transcribe the visible left chamber, including the second Bomb at x1, y7.
// Other state (including subsequent random refills) stays local to Golden Heart.
string[] chamber={"BYYB","YGGR","RQYR","BYYG","GBGH","YBYQ","YYGG","BGGB","BYRB","YRRY"};
var contrasts=new List<object>();
var drawn=new BoardModel(level,(uint)route.seed);
foreach(var m in route.actions.Take(4)){Check(CampaignReplayRules.Apply(drawn,m,out var _,out string error),error);}
foreach(var stock in new[]{1,3,12})
foreach(var mode in new[]{"Rocket","Rocket+Bomb"}){
    var save=drawn.Checkpoint();
    save.board.blueprintPins=starting.Snapshot().blueprintPins.OrderBy(c=>Math.Abs(c.y-1)).ThenByDescending(c=>c.index).Take(stock).ToArray();
    save.board.turn=6;
    save.board.moves=17;
    foreach(var p in save.board.pieces.Where(p=>p.x<4)){
        var symbol=chamber[9-p.y][p.x];
        p.family=symbol=='Q'||symbol=='H'?"power":"gem";
        p.color=symbol switch{'G'=>1,'R'=>2,'Y'=>4,'B'=>5,_=>-1};
        p.power=symbol switch{'Q'=>21,'H'=>4,_=>-1};
        p.hp=0;
        p.ownerId=0;
    }
    var b=BoardModel.FromCheckpoint(level,save);
    var initial=b.Snapshot();
    var turn=mode=="Rocket"?b.Tap(3,5):b.Swap(3,5,3,4);
    var first=turn.steps.First(s=>s.winterChanges?.Any(e=>e.kind=="pin")==true);
    int pinHits=first.winterChanges.Count(e=>e.kind=="pin");
    var after=b.Snapshot();
    Console.WriteLine($"Visible {mode} {stock} first {pinHits} rest {after.blueprintPins.Length} sleeves {string.Join("",Sleeves(after))}");
    Check(turn.accepted && b.Moves==16,"Gesture failed");
    contrasts.Add(new{mode,stock,firstWavePins=pinHits,remaining=after.blueprintPins.Length,
           movesLeft=b.Moves,hpBefore=Hp(initial),hpAfter=Hp(after),sleeveBefore=Sleeves(initial),sleeveAfter=Sleeves(after),contacts=Contacts(turn)});
}
var receipt=new {chamber,contrasts,host="Managed .NET 10 using Assembly-CSharp.dll",seed=route.seed,blocked,primary,controls,
    assemblySha256=Digest(Path.Combine(output,"Assembly-CSharp.dll")),
    levelSha256=Digest(levelFile),probeSha256=Digest(Path.Combine(output,"SheetProbe.cs"))};
File.WriteAllText(Path.Combine(output,"SheetProbe.json"),JsonSerializer.Serialize(receipt,options)+Environment.NewLine);

