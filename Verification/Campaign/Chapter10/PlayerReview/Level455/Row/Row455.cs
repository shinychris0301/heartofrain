using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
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
var board=new BoardModel(level,(uint)route.seed);
var allPins=board.Snapshot().blueprintPins;
foreach(var move in route.actions.Take(4))
    Check(CampaignReplayRules.Apply(board,move,out _,out string message),message);
Check(board.Turn==4 && board.Moves==19 && board.Goals["goldenegg"]==0,"Local checkpoint must have a clear left chamber");
var screenshot=Path.Combine(root,"Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_6d847c08-7eea-4097-bb74-73b06588a0d5/Screens");
string before="20261209T225600_304134200_Continuous_L455_A1_G0_4_after_2.png";
string after="20261209T225603_436763300_Continuous_L455_A1_G0_5_after_0.png";
// Rows in reference order from the top. H = horizontal Rocket, Q = Bomb.
string[] chamber={"YYBY","YBGB","GBGQ","GYBG","RHHB","YGRG","BYBB","BYRY","YRYR","BBYY"};
// 233 generates B B G Y in the four newly vacated top cells in our refill
// stream. This is a separate control matching the next visible screen.
string[] observedRows={"BBGY","YYBY","YBGB","GBGQ","GYBG","YGRG","BYBB","BYRY","YRYR","BBYY"};
string[] Left(BoardSnapshot snap)=>Enumerable.Range(0,10).Reverse().Select(y=>string.Concat(Enumerable.Range(0,4).Select(x=>{
    var p=snap.pieces.FirstOrDefault(q=>q.x==x&&q.y==y);
    if(p==null)return '.';
    if(p.family=="power")return p.power switch {4=>'H',21=>'Q',_=>'P'};
    return p.color switch{1=>'G',2=>'R',4=>'Y',5=>'B',_=>'?'};
}))).ToArray();
var cases=new List<object>();
foreach(var mode in new[]{"recordedRow5","observedRefillRow5","singleRow5","singleRow9","pairRow9","finalPinRow9"})
{
    var grid=(string[])chamber.Clone();
    int y=mode.EndsWith("Row9")?1:5;
    if(mode=="singleRow5")grid[4]="RHBB";
    if(y==1)grid[8]=mode=="pairRow9"?"YHHR":"YHYR";
    var saved=board.Checkpoint();
    if(mode!="recordedRow5") saved.random=233;
    int stock=mode=="finalPinRow9"?1:2;
    saved.board.blueprintPins=allPins.Where(c=>c.index==4 || stock==2 && c.index==10).ToArray();
    Check(saved.board.blueprintPins.Length==stock && saved.board.blueprintPins.All(c=>c.x==4&&c.y==1),"Wrong pin indices");
    foreach(var p in saved.board.pieces.Where(p=>p.x<4))
    {
        char symbol=grid[9-p.y][p.x];
        p.family=symbol=='Q'||symbol=='H'?"power":"gem";
        p.color=symbol switch{'G'=>1,'R'=>2,'Y'=>4,'B'=>5,_=>-1};
        p.power=symbol switch{'Q'=>21,'H'=>4,_=>-1};
        p.hp=0;
        p.ownerId=0;
    }
    var b=BoardModel.FromCheckpoint(level,saved);
    Check(b.At(1,y).power==4 && b.At(3,7).power==21,"Tap or Bomb placement");
    var initial=b.Snapshot();
    Check(Left(initial).SequenceEqual(grid),"Transcription drift");
    var turn=b.Tap(1,y);
    Check(turn.accepted && b.Moves==18 && b.Turn==5,"Input rejected");
    b.Validate();
    var steps=turn.steps.Select((s,i)=>new {
        index=i,s.kind,power=s.powerPlan?.kind,
        originX=s.powerPlan?.originX, originY=s.powerPlan?.originY, s.triggerOriginId,
        before=s.before.blueprintPins.Length,after=s.after.blueprintPins.Length,
        pins=s.winterChanges?.Where(e=>e.kind=="pin").Select(e=>new {e.index,e.x,e.y,e.time}),
        opened=s.winterChanges?.Any(e=>e.kind=="unroll")==true,
        emeraldDamage=s.damage.Count(d=>d.family=="emerald")
    }).ToArray();
    var shots=steps.Where(s=>s.power==4).ToArray();
    Check(shots.Length>=1 && shots[0].originY==y,"Expected horizontal sweep");
    int remain=b.Snapshot().blueprintPins.Length;
    Console.WriteLine($"{mode}: {stock} pins, {shots.Length} Rockets, steps {string.Join(" ",steps.Select(s=>$"{s.kind}{s.power}:{s.before}>{s.after}"))}, final={remain}");
    var refill=Left(turn.steps.First(s=>s.kind=="gravity").after);
    bool sameRefill=refill.SequenceEqual(observedRows);
    Console.WriteLine($"   refill {string.Join("/",refill)} matches all forty cells={sameRefill}");
    cases.Add(new{mode,grid,stream=saved.random,refill,sameRefill,tapX=1,tapY=y,pinsBefore=initial.blueprintPins.Select(c=>new {c.index,c.x,c.y}),
        shots=shots.Length,remaining=remain,unrolled=steps.Any(s=>s.opened),steps,
        emeraldGoal=b.Goals["emerald"],cameraGoal=b.Goals["camera"]});
}
var receipt=new {host="Managed .NET 10 using Assembly-CSharp.dll",seed=route.seed,
    observedRows,before,beforeSha256=Digest(Path.Combine(screenshot,before)),after,afterSha256=Digest(Path.Combine(screenshot,after)),
    assemblySha256=Digest(Path.Combine(output,"Assembly-CSharp.dll")),levelSha256=Digest(levelFile),
    probeSha256=Digest(Path.Combine(output,"Row455.cs")),cases};
File.WriteAllText(Path.Combine(output,"Row455.json"),JsonSerializer.Serialize(receipt,options)+Environment.NewLine);
