using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;

var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,WriteIndented=true};
string Digest(string file)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
var levelFile=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L455.json");
var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(levelFile),options);
void Check(bool ok,string detail) {if(!ok)throw new InvalidDataException(detail);}
// The four exposed columns in A2 before move 10. Top row first.
// B water, G leaf, Y sun, R heart, S Golden Seeker, V vertical Rocket, s Rain Seeker, T Bomb.
var rows=new[]{"BYGY","BGYG","YBGY","YSGG","GVYB","YBsY","GGBG","BRGT","YGRG","GRYY"};
BoardModel Before(bool swapped=false,string[] visible=null,int[] keep=null,int turn=9) {
    var save=new BoardModel(level,455037u).Checkpoint();
    save.board.moves=23-turn;
    save.board.turn=turn;
    save.board.goals.Single(g=>g.family=="goldenegg").count=0;
    // The top and fourth occupied rows each lost one pin.
    save.board.blueprintPins=save.board.blueprintPins.Where(p=>keep!=null?keep.Contains(p.index):p.index!=6 && p.index!=9).ToArray();
    foreach(var p in save.board.pieces.Where(p=>p.x<4)){
        char symbol=(visible??rows)[9-p.y][p.x];
        if(swapped && p.x==1 && (p.y==5||p.y==6))symbol=p.y==5?'S':'V';
        p.color=symbol switch{'B'=>5,'G'=>1,'Y'=>4,'R'=>2,_=>-1};
        p.power=symbol switch{'S'=>16,'V'=>5,'s'=>11,'T'=>21,_=>-1};
        p.family=p.color<0?"power":"gem";
        p.ownerId=0;p.hp=0;p.coverHP=0;
    }
    return BoardModel.FromCheckpoint(level,save);
}
var samples=new List<object>();
void Record(string mode,BoardStep s,LiveBoardInput live){
    var plan=s.powerPlan;
    var contacts=LivePowerPlan.Contacts(plan,live,"swap");
    var covered=contacts.Where(c=>c.x>=4).ToList();
    var pins=s.winterChanges?.Where(e=>e.kind=="pin").Select(e=>new {e.x,e.y,e.index,e.time}).ToArray();
    var targets=plan.flights.Select(f=>new {column=f.targetX+1,row=10-f.targetY,arrival=f.start+f.travel}).ToArray();
    var pinCount=s.after.blueprintPins.Length;
    var sleeveDamage=s.damage.Count(d=>d.family=="emerald"||d.family=="camera"||d.family=="syrupbottle");
    Check(s.before.blueprintPins.Length==10 && targets.Length==2 && plan.kind==17 && plan.rocketVertical,"Unexpected activation");
    Check(sleeveDamage==0,"Hit through the cover");
    if(mode=="pin column")Check(covered.Select(c=>c.y).Distinct().Count()==10 && covered.All(c=>c.x==4),"Incomplete lane");
    samples.Add(new{mode,plan.kind,plan.rocketVertical,targets,coveredContacts=covered.Count,
         distinctCoveredCells=covered.Select(c=>c.y*9+c.x).Distinct().Count(),
         children=covered.GroupBy(c=>c.activation).Select(g=>new{key=g.Key,count=g.Count(),uniqueCells=g.Select(c=>c.y*9+c.x).Distinct().Count()}),
         before=10,removed=10-pinCount,after=pinCount,pins,sleeveDamage,
         released=s.winterChanges?.Any(e=>e.kind=="unroll")??false});
    Console.WriteLine($"{mode} {string.Join(" ",targets.Select(t=>$"C{t.column}R{t.row}"))} covered contacts {covered.Count} pins 10 -> {pinCount}");
}
var auto=Before();
var result=auto.Swap(1,6,1,5);
Check(result.accepted,result.reason);
var first=result.steps.First(s=>s.powerPlan!=null);
var snapshot=Before(true);
Record("normal swap",first,new LiveBoardInput(snapshot,snapshot.At(1,5),snapshot.At(1,6)));
// Isolate targeting. Replay only the initial activation with the same plan and
// vertical payloads, moving both endpoints onto the pin lane. These two rows
// approximate the incoming rockets. All ten cells of the lane are traversed.
var board=Before(true);
var a=board.At(1,5);var b=board.At(1,6);
var live=new LiveBoardInput(board,a,b);
var request=new Activation{kind=17,originId=a.id,partnerId=b.id,playerTriggered=true,vertical=true};
var plan=LivePowerPlan.Build(board,request,live);
for(int i=0;i<plan.flights.Length;i++){
    plan.flights[i].targetX=4;
    plan.flights[i].targetY=i==0?8:5;
}
request.consumedPlan=plan;
request.consumedInput=live;
var isolated=new TurnResult();
const BindingFlags method=BindingFlags.NonPublic|BindingFlags.Instance;
typeof(BoardModel).GetMethod("BeginTurn",method).Invoke(board,new object[]{isolated});
typeof(BoardModel).GetMethod("ResolveActivation",method).Invoke(board,new object[]{request,isolated,new HashSet<int>{a.id,b.id}});
Record("pin column",isolated.steps.Single(s=>s.powerPlan!=null),live);
var winChecks=new List<object>();
void WinningMove(int move,string[] visible,int[] pins,int x,int y,int u,int v,int referenceAfter) {
    var stage=Before(false,visible,pins,move-1);
    var played=stage.Swap(x,y,u,v);
    Check(played.accepted,played.reason);
    var actions=played.steps.Where(s=>s.powerPlan!=null || s.kind=="match" || s.winterChanges?.Count>0)
         .Select(s=>new{s.kind,plan=s.powerPlan?.kind,flights=s.powerPlan?.flights?.Select(f=>new{column=f.targetX+1,row=10-f.targetY}),
         events=s.winterChanges?.Select(e=>new {e.kind,e.index,e.time}),left=s.after.blueprintPins.Length}).ToArray();
    Console.WriteLine($"A3 move {move} {pins.Length} -> {actions.First().left} after first event -> {stage.Snapshot().blueprintPins.Length} at rest");
    winChecks.Add(new{move,visible,pins,x,y,u,v,referenceAfter,firstWave=actions.First().left,settled=stage.Snapshot().blueprintPins.Length,actions});
}
WinningMove(4,new[]{"YBBY","YBRG","BYSB","VRSR","YsBB","RBGY","BRYY","GBBG","GYYB","RBSY"},new[]{0,1,3,4,5,9,10,11},2,7,2,6,2);
WinningMove(5,new[]{"GRGR","YRGY","YBRG","VYBB","YsRB","RBGY","BRYY","GBBG","GYYB","RBSY"},new[]{3,4},3,2,3,1,1);
WinningMove(6,new[]{"GBGB","YRYR","YRGY","VBRG","YYBB","RsRB","BBGY","GRYY","GYYG","RBSY"},new[]{4},2,1,3,1,0);
var receipt=new {host="Managed .NET 10 using the compiled Unity assembly",rows,
    description="A2 move 10 visible board and ten pins reconstructed. First power wave only. Hidden RNG state unknown. Second control forces both deliveries into column 5.",
    samples,winChecks,assemblySha256=Digest(Path.Combine(output,"Assembly-CSharp.dll")),
    levelSha256=Digest(levelFile),probeSha256=Digest(Path.Combine(output,"Payload.cs"))};
File.WriteAllText(Path.Combine(output,"Payload.json"),JsonSerializer.Serialize(receipt,options)+Environment.NewLine);
