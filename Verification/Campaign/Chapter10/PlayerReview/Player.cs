using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;

var root = args[0];
var work = args[1];
int samples=int.Parse(args[2]), first=int.Parse(args[4]);
int[] levels=args[3]=="all"?Enumerable.Range(451,50).ToArray():args[3].Split(',').Select(int.Parse).ToArray();
if (samples<1 || first<0 || levels.Distinct().Count()!=levels.Length || levels.Any(n=>n<451 || n>500))
    throw new ArgumentException("Expected 451 through 500 and positive trial counts.");
var options=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
string target=Path.Combine(work,$"Trials-{first}-{samples}");
Directory.CreateDirectory(target);
string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
string runtime=Hash(Path.Combine(work,"Assembly-CSharp.dll")), player=Hash(Path.Combine(work,"Player.cs"));
int faults=0;
Parallel.ForEach(levels,new ParallelOptions{MaxDegreeOfParallelism=Math.Clamp(int.Parse(args[5]),1,2)}, n=>
{
    var definition=Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{n}.json");
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(definition),options);
    if (!level.IsChapterTen || level.globalLevel!=n) throw new InvalidDataException(definition);
    var trials=new List<Trial>();
    for(int sample=first;sample<first+samples;sample++)
    {
        foreach(bool combo in new[]{false,true})
        {
            var trial=Trial.Play(level,sample,combo);
            trials.Add(trial);
            if(trial.error!=null)
            {
                Interlocked.Increment(ref faults);
                File.WriteAllText(Path.Combine(target,$"Error-{n}-{sample}-{combo}.json"),JsonSerializer.Serialize(trial,options));
                Console.WriteLine($"ERROR L{n} sample={sample} combo={combo} seed={trial.seed} {trial.error}");
            }
        }
    }
    var record=new{level=n,limit=level.movesProposal,definition=Hash(definition),runtime,player,trials};
    File.WriteAllText(Path.Combine(target,$"Level{n}.json"),JsonSerializer.Serialize(record,new JsonSerializerOptions{IncludeFields=true}));
    Console.WriteLine($"L{n} wins={trials.Count(t=>t.status=="Won")}/{trials.Count} pairs={trials.Sum(t=>t.pairs.Count)} faults={trials.Count(t=>t.error!=null)}");
});
return faults>0?1:0;

class Trial
{
    public int sample,style,decisionSeed,movesLeft,pins,syrupCells;
    public uint seed;
    public int eggFlights, henChanges, reward;
    public string attemptId,status,terminal,error;
    public bool combo;
    public List<string> inputs=new();
    public Dictionary<int,string> pairs=new();
    public Dictionary<string,int> objectives,events=new();

    static void Check(bool ok,string detail) { if(!ok)throw new InvalidOperationException(detail); }

    public static Trial Play(LevelData level,int sample,bool combo)
    {
        byte[] d=SHA256.HashData(Encoding.ASCII.GetBytes($"HOTR/visible/451-500/v1/{level.globalLevel}/{sample}"));
        string id=Convert.ToHexStringLower(d.AsSpan(0,16));
        var t=new Trial {sample=sample,combo=combo,style=sample%3,decisionSeed=BitConverter.ToInt32(d,16)&int.MaxValue,
            seed=ProfileService.AttemptSeed(id), attemptId=id};
        try
        {
            var b=new BoardModel(level,t.seed);
            b.ValidateCampaignOpening();
            var rand=new Random(t.decisionSeed);
            while(b.Status=="Playing")
            {
                var opening=b.Snapshot();
                var m=new VisibleBoard(b,opening).Pick(rand,combo,t.style);
                int budget=b.Moves;
                Piece a=b.At(m.x,m.y), z=b.At(m.u,m.v);
                int kind=!m.tap && a.family=="power" && z.family=="power" ? BoardModel.Combo(a.power,z.power) : -1;
                if(kind>=0)t.pairs.Add(b.Turn+1,$"{Math.Min(a.power,z.power)}+{Math.Max(a.power,z.power)}");
                t.inputs.Add(m.tap?$"t{m.x},{m.y}":$"s{m.x},{m.y},{m.u},{m.v}");
                var turn=m.tap?b.Tap(m.x,m.y):b.Swap(m.x,m.y,m.u,m.v);
                Check(turn.accepted && b.Moves==budget-1 && b.Turn==t.inputs.Count,"Move rejection or debit "+turn.reason);
                b.Validate();
                if(kind>=0)
                {
                    Check(turn.steps.Any(s=>s.powerPlan?.kind==kind),"Missing combo plan "+kind);
                    var copy=BoardModel.FromCheckpoint(level,b.Checkpoint());
                    Check(CampaignReplayRules.Fingerprint(copy)==CampaignReplayRules.Fingerprint(b),"Combo checkpoint diverged");
                }
                var end=b.Snapshot();
                if(b.Goals.ContainsKey("goldenegg"))
                {
                    int eggs=turn.steps.Sum(s=>s.collections.Count(c=>c.family=="goldenegg"));
                    Check(opening.goals.Single(g=>g.family=="goldenegg").count-b.Goals["goldenegg"]==eggs,
                        "Golden Egg counter");
                    int changes=turn.steps.Count(s=>s.kind=="coopShift");
                    Check(changes==(end.pieces.Any(p=>p.family=="coop")?1:0),"Hen shift");
                    t.eggFlights+=eggs;
                    t.henChanges+=changes;
                }
                if(level.IsRewardRound)
                {
                    t.reward+=turn.steps.Sum(s=>s.collections.Count(c=>c.family==BoardModel.RewardCoin));
                    Check(t.reward==b.Goals[BoardModel.RewardCoin],"Coin collection counter");
                }
                if(level.floorTransportVersion>=3)
                {
                    int Key(Cell c)=>b.Key(c.x,c.y);
                    var covered=(opening.coveredFloorCells??Array.Empty<Cell>()).Select(Key).ToHashSet();
                    void Floor(BoardSnapshot state)
                    {
                        Check(covered.SetEquals((state.coveredFloorCells??Array.Empty<Cell>()).Select(Key)),"Syrup layers");
                        Check(state.goals.Single(g=>g.family=="floor").count==b.Active.Count-covered.Count,"Syrup counter");
                    }
                    foreach(var step in turn.steps)
                    {
                        Floor(step.before);
                        foreach(var c in step.floorChanges)
                        {
                            int k=b.Key(c.x,c.y);
                            Check(covered.Add(k) && b.Active.Contains(k) && float.IsFinite(c.time) && c.time>=0,"Syrup event");
                            t.syrupCells++;
                        }
                        Floor(step.after);
                    }
                    Floor(end);
                }
                var effects=turn.steps.Where(s=>s.winterChanges!=null).SelectMany(s=>s.winterChanges).ToArray();
                foreach(var e in effects)t.events[e.kind]=t.events.GetValueOrDefault(e.kind)+1;
                int Count(string key)=>effects.Count(e=>e.kind==key);
                Check((opening.snowCells?.Length??0)-Count("snow")== (end.snowCells?.Length??0) &&
                    b.Goals.GetValueOrDefault("snow")== (end.snowCells?.Length??0),"Snow ground counter");
                Check((opening.snowmanCells?.Length??0)-Count("snowman")+Count("grow")== (end.snowmanCells?.Length??0),"Snowman delta");
                var pins=(opening.blueprintPins??Array.Empty<BlueprintPin>()).Select(p=>(p.sheet,p.index)).ToHashSet();
                foreach(var e in effects.Where(e=>e.kind=="pin"))Check(pins.Remove((e.sheet,e.index)),"Duplicate pin event");
                Check(pins.SetEquals((end.blueprintPins??Array.Empty<BlueprintPin>()).Select(p=>(p.sheet,p.index))),"Pin delta");
                Check((opening.blueprintPins?.Select(p=>p.sheet).Distinct().Count()??0)-Count("unroll")==pins.Select(p=>p.sheet).Distinct().Count(),"Sheet delta");
                t.pins=pins.Count;
            }
            t.movesLeft=b.Moves;
            t.terminal=CampaignReplayRules.Fingerprint(b);
            t.objectives=b.Goals.Where(g=>g.Key!=BoardModel.RewardCoin && g.Value>0).ToDictionary(g=>g.Key,g=>g.Value);
            if (b.Goals.ContainsKey("petal") && BoardModel.HasBlossomReel(b.Pieces.Values))t.objectives.Add("pendingReel",1);
            Check(b.Status=="Won" ? t.objectives.Count==0 : b.Status=="Out of moves" && b.Moves==0 && t.objectives.Count>0,"Terminal "+b.Status);
            if(level.IsRewardRound)Check(t.reward>0 && t.reward==b.CollectedRewardCoins && b.Moves==0,"Reward endpoint");
            t.status=b.Status;
        }
        catch(Exception ex){t.status="Fault";t.error=ex.ToString();}
        return t;
    }
}

record struct Move(int x,int y,int u,int v)
{
    internal bool tap=>x==u && y==v;
}

// No call to Tap, Swap, checkpoint or the refill generator in this policy.
// A candidate match reads only the visible grid after interchanging its two endpoints.
sealed class VisibleBoard
{
    readonly int w,h,moves;
    readonly Piece[] grid,powers;
    readonly Dictionary<string,int> goals;
    readonly List<Move> actions=new();
    readonly double[] layers;
    readonly HashSet<int> syrup;
    readonly int[] colors=new int[7];
    static readonly (int dx,int dy)[] directions={(1,0),(-1,0),(0,1),(0,-1)};
    int Key(int x,int y)=>x+y*w;
    Piece Get(int x,int y)=>x>=0 && y>=0 && x<w && y<h?grid[Key(x,y)]:null;
    bool Need(string family)=>goals.GetValueOrDefault(family)>0;
    internal VisibleBoard(BoardModel b, BoardSnapshot s)
    {
        w=b.Level.columns;h=b.Level.rows;moves=b.Moves;
        goals=s.goals.ToDictionary(g=>g.family,g=>g.count);
        grid=new Piece[w*h];layers=new double[w*h];
        foreach(var p in s.pieces)grid[Key(p.x,p.y)]=p;
        if(s.blueprintPins!=null)
        foreach(int sheet in s.blueprintPins.Select(p=>p.sheet).Distinct())
        {
            var rect=b.Level.blueprints[sheet];
            for(int y=rect.y;y<rect.y+rect.height;y++)
            for(int x=rect.x;x<rect.x+rect.width;x++)
                if(rect.Contains(x,y))grid[Key(x,y)]=new Piece{family="sheet",id=-1-Key(x,y),x=x,y=y};
        }
        foreach(var c in s.snowCells??Array.Empty<Cell>())
            if(Get(c.x,c.y)?.family is "gem" or "power" or "volt")layers[Key(c.x,c.y)]+=6;
        foreach(int k in b.Active)
        {
            var p=grid[k];
            if(p?.family=="sheet")continue;
            if(p?.IsMatchPiece==true && p.color>=0 && p.color<7)colors[p.color]++;
            if(b.Petals.Contains(k))layers[k]+=6;
            if(Need("floor") && b.Level.soilMode && !b.CoveredFloor.Contains(k))layers[k]+=4;
        }
        powers=grid.Where(p=>p?.family=="power"&&!p.CameraBound).ToArray();
        if (Need("floor") && b.Level.floorTransportVersion>=3)
            syrup=b.CoveredFloor.Where(k=>grid[k]?.family!="sheet").ToHashSet();
        foreach(var cells in b.LegalSwaps())
        {
            var a=cells[0];var z=cells[1];
            actions.Add(new Move(a.x,a.y,z.x,z.y));actions.Add(new Move(z.x,z.y,a.x,a.y));
        }
        foreach(var p in powers)if(b.CanActivatePower(b.At(p.x,p.y)))actions.Add(new Move(p.x,p.y,p.x,p.y));
    }

    internal Move Pick(Random rand,bool combo,int style)
    {
        if(actions.Count==0) throw new InvalidOperationException("Settled without a legal move.");
        return actions.MaxBy(m=>Score(m,combo,style)+rand.NextDouble()*2.2);
    }

    double Hit(Piece p,bool blast)
    {
        if(p==null || p.family=="gem")return 0;
        if(p.family=="sheet")return 5;
        if(p.family=="coop")return p.occupied && Need("goldenegg") ? 8 : 0;
        if(p.family=="coin" && goals.ContainsKey(BoardModel.RewardCoin))return 5;
        if(p.family=="power")return blast?3:0;
        if(!blast && (p.family is "camera" or "ironseal" or "laser" or "stormbell" or "locker" or "sculpture" or "volt"
            || p.family=="crownlion"&&p.hp>1))return 0;
        string objective=p.family switch {
            "springreservoir" or "fishcapsule"=>"riverfish","swordrack"=>"sword","ghostbox"=>"ghost",
            "cabinet"=>"rainlight","coil"=>"volt","blossomreel"=>"petal","locker"=>"lockergem",
            "syrupbottle" when Need("floor")=>"floor", _=>p.family};
        if(p.family=="bloom"&&p.hp==0)return 0;
        return (Need(objective)?5.5:1)+(p.hp==1?1.5:0);
    }

    double Score(Move m,bool combo,int style)
    {
        Piece a=Get(m.x,m.y),b=Get(m.u,m.v);
        Piece At(int x,int y)=>x==m.x && y==m.y?b:x==m.u && y==m.v?a:Get(x,y);
        bool carry=syrup!=null && (syrup.Contains(Key(m.x,m.y)) || syrup.Contains(Key(m.u,m.v)));
        if(a.family=="power" || b.family=="power")
        {
            bool pair=!m.tap && a.family=="power" && b.family=="power";
            var p=a.family=="power"?a:b;
            var other=p==a?b:a;
            int kind=pair?BoardModel.Combo(a.power,b.power):p.power;
            int cx=p==a?m.u:m.x,cy=p==a?m.v:m.y;
            int color=other.IsMatchPiece?other.color:Array.IndexOf(colors,colors.Max());
            double cells=0, seek=0;
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                var t=At(x,y);
                int dx=Math.Abs(x-cx),dy=Math.Abs(y-cy);
                bool hit=kind switch {4=>dy==0,5=>dx==0,21=>dx<=2 && dy<=2,6=>dx==0||dy==0,
                    2=>dx<=1||dy<=1,3=>dx<=3&&dy<=3,7=>t?.IsMatchPiece==true && t.color==color,
                    10=>true,_=>dx+dy<=1};
                double value=layers[Key(x,y)]+(t?.IsMatchPiece==true ? .28 : 0)+Hit(t,true);
                if(carry && t!=null && t.family!="sheet" && !syrup.Contains(Key(x,y))) value+=3.8;
                if(hit)cells+=value;
                if(kind>=11 && kind<=19)seek=Math.Max(seek,value);
            }
            double score=Math.Min(cells,62)+seek+1;
            if(pair)score+=(combo?250:0)+(kind is 8 or 9 or 10 or 15 or 20?55:13);
            else if(moves>2 && powers.Any(q=>q!=p && Math.Abs(q.x-p.x)+Math.Abs(q.y-p.y)<=2))score-=8;
            return score;
        }
        var matched=new HashSet<int>();
        int line=0;bool cross=false,square=false;
        foreach(var (x,y) in new[]{(m.x,m.y),(m.u,m.v)})
        {
            var c=At(x,y);
            if(!c.IsMatchPiece)continue;
            bool Same(int i,int j)=>At(i,j)?.IsMatchPiece==true && At(i,j).color==c.color;
            int axes=0;
            foreach(var (dx,dy) in new[]{(1,0),(0,1)})
            {
                int lo=0,hi=0;
                while(Same(x+(lo-1)*dx,y+(lo-1)*dy))lo--;
                while(Same(x+(hi+1)*dx,y+(hi+1)*dy))hi++;
                if(hi-lo<2)continue;
                for(int d=lo;d<=hi;d++)matched.Add(Key(x+d*dx,y+d*dy));
                if(c.family!="volt"){axes++;line=Math.Max(line,hi-lo+1);}
            }
            cross|=axes==2;
            foreach(int i in new[]{-1,1})
            foreach(int j in new[]{-1,1})
            if(Same(x+i,y)&&Same(x,y+j)&&Same(x+i,y+j))
            {
                square|=c.family!="volt";
                matched.UnionWith(new[]{Key(x,y),Key(x+i,y),Key(x,y+j),Key(x+i,y+j)});
            }
        }
        double progress=0;
        if(syrup!=null && (carry || matched.Any(syrup.Contains)))
            progress+=3.8*matched.Count(k=>!syrup.Contains(k));
        var seen=new HashSet<int>();
        foreach(int k in matched)
        {
            int x=k%w,y=k/w;
            progress+=layers[k]+(At(x,y).family=="volt"?6:0);
            if(At(x,y+1)?.family is "millcart" or "watchlantern")progress+=6;
            foreach(var (dx,dy) in directions)
            {
                var t=At(x+dx,y+dy);
                if(t!=null && seen.Add(t.id))progress+=Hit(t,false);
            }
        }
        double create=line>=5?26:cross?14:line==4?8:square?8.5:0;
        if(create>0)
        {
            int born=matched.Contains(Key(m.u,m.v))?Key(m.u,m.v):Key(m.x,m.y);
            int nearest=powers.Select(p=>Math.Abs(p.x-born%w)+Math.Abs(p.y-born/w)).DefaultIfEmpty(99).Min();
            if(nearest==1)create+=18;
            if(nearest==2)create+=4;
            if(combo && moves>1)create+=nearest==1?42:nearest==2?18:8;
            if(moves<=2 && nearest!=1)create*=.4;
        }
        return create*(style==1?1.3:1)+Math.Min(45,progress*(style==2?1.25:1))+matched.Count*.4;
    }
}
