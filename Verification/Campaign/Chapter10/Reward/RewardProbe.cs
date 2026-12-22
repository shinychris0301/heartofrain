using System.Security.Cryptography;
using System.Text.Json;
using HeartOfTheRain.M46;

// Checks the compiled model and presentation clocks. This process renders no frames.
var root=args[0];
var output=args[1];
var options=new JsonSerializerOptions { IncludeFields=true, WriteIndented=true };
string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
string source=Path.Combine(root,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L500.json");
var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(source),options);
var opening=new BoardModel(level);
var taps=opening.Pieces.Values.Where(p=>p.family=="power")
    .OrderBy(p=>p.x==2 && p.y==4 ? 0 : p.id).ToArray();
const int attempts=250;
int moves=0, checkpoints=0, pairs=0, coins=0, samples=0, grants=0;
var recorded=new List<int>();
var seeded=level.retryOpeningSeeds.Prepend(level.tileSeed).ToArray();
for(int n=0;n<attempts;n++)
{
    int seed=n<seeded.Length ? seeded[n] : n;
    var random=new Random(seed);
    var board=new BoardModel(level,(uint)seed);
    void Check(bool ok,string detail)
    {
        if(!ok)throw new InvalidDataException($"Round {n}, seed {seed}, turn {board.Turn}. {detail}");
    }
    void Restore()
    {
        board=BoardModel.FromCheckpoint(level,board.Checkpoint());
        checkpoints++;
    }
    board.ValidateCampaignOpening();
    var tap=taps[n%taps.Length];
    int selection=n<taps.Length ? 0 : 1+(n-taps.Length)%15;
    var stock=new[]{4,21,7,16}.Where((_,i)=>(selection & (1<<i))!=0).ToArray();
    Check(board.TryPlaceStartingPowers(stock,out string error),error);
    Restore();
    for(int t=1;t<=18;t++)
    {
        int prior=board.Goals[BoardModel.RewardCoin];
        TurnResult turn;
        if(t==1)turn=board.Tap(tap.x,tap.y);
        else if(n==0 && t==2){turn=board.Swap(3,4,4,4);pairs++;}
        else
        {
            var swaps=board.LegalSwaps();
            var powers=board.Pieces.Values.Where(board.CanActivatePower).ToArray();
            if(swaps.Count>0 && (powers.Length==0 || random.Next(3)>0))
            {
                var m=swaps[random.Next(swaps.Count)];
                if(m.All(c=>board.At(c.x,c.y).family=="power"))pairs++;
                turn=board.Swap(m[0].x,m[0].y,m[1].x,m[1].y);
            }
            else
            {
                Check(powers.Length>0,"No legal gesture");
                var p=powers[random.Next(powers.Length)];
                turn=board.Tap(p.x,p.y);
            }
        }
        Check(turn.accepted && board.Moves==18-t && board.Turn==t &&
            board.Status==(t==18?"Won":"Playing"),"Unexpected turn or result");
        var deliveries=turn.steps.Where(r=>r.kind=="startingPowers").SelectMany(r=>r.created).Select(p=>p.power).ToArray();
        Check(t==1 ? deliveries.SequenceEqual(stock) : deliveries.Length==0,"Starter mismatch");
        grants+=deliveries.Length;
        var s=board.Pieces.Values;
        Check(s.Count==59 && !s.Any(p=>p.family=="laser") && s.Count(p=>p.family=="coin")>=34 &&
            s.All(p=>p.family!="gem" || (p.x>=3 && p.x<=5 && (p.color==4 || p.color==5))),"Refill");
        int score=board.Goals[BoardModel.RewardCoin];
        int hits=turn.steps.Sum(x=>x.removed.Count(r=>r.piece.family=="coin"));
        int flights=turn.steps.Sum(x=>x.collections.Count(r=>r.family==BoardModel.RewardCoin));
        Check(score-prior==hits && flights==hits,"Collection count");
        if(n==0 && t<=2)recorded.Add(score);
        if(n==0 && t==1)Check(score==20 && board.At(3,4)?.power==4 && board.At(4,4)?.power==4,"Opening pair");
        var presentation=new BoardPresentation { columns=9,rows=11 };
        int last=prior;
        float start=0;
        foreach(var step in BoardPlayback.Build(turn.steps,level))
        {
            presentation.Add(step,start);
            for(float age=0;age<step.duration;age+=1/24f)
            {
                int visible=presentation.DisplayGoalsLive(step,null,age,start+age).Single().count;
                Check(visible>=last && visible<=score,"Counter regressed or credited extra coins");
                last=visible;
                samples++;
            }
            start+=step.duration;
        }
        Check(presentation.DisplayGoalsLive(null,board.Snapshot(),0,start+2f).Single().count==score,"Final counter");
        moves++;
        Restore();
        Check(score==board.Goals[BoardModel.RewardCoin],"Balance changed after restore");
    }
    coins+=board.CollectedRewardCoins;
}
var receipt=new {
    host="Stand-alone .NET 10 using Assembly-CSharp.dll",
    sourceSHA256=Hash(Path.Combine(output,"RewardProbe.cs")),
    assemblySHA256=Hash(Path.Combine(output,"Assembly-CSharp.dll")),
    definitionSHA256=Hash(source), attempts, moves, checkpoints, pairs, coins,
    openingTaps=taps.Length, startingSelections=16, startingItems=grants,
    counterSamples=samples, firstTwoBalances=recorded
};
File.WriteAllText(Path.Combine(output,"RewardChecks.json"), JsonSerializer.Serialize(receipt,options)+"\n");
Console.WriteLine($"Reward stage passed {attempts} rounds, {moves} moves and {samples} samples.");
