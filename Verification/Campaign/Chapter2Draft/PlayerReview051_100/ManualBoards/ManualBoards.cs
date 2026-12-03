#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ManualBoards
    {
        [Serializable] sealed class Input { public int level, turn, x, y, x2, y2; public string reason; }
        [Serializable] sealed class Command { public string id; public bool stop; public Input[] inputs; }
        [Serializable] sealed class Outcome { public string request, reason, result; public int index, turn; public Input input; public bool accepted; }
        [Serializable] sealed class Record { public List<Outcome> inputs = new List<Outcome>(); }
        [Serializable] sealed class Reply { public string id, error; public List<Outcome> outcomes = new List<Outcome>(); }
        [Serializable] sealed class View {
            public string status, name; public int level, turn, moves, columns, rows;
            public string[] goals, cells, options; public List<Input> gestures = new List<Input>();
        }
        static readonly Dictionary<int, BoardModel> Boards = new Dictionary<int, BoardModel>();
        static readonly Dictionary<int, Record> Records = new Dictionary<int, Record>();
        static readonly (int x,int y)[] Neighbors = {(0,1),(1,0),(0,-1),(-1,0)};
        static string dir;
        public static Action<string> IdleReview;
        static int First => Environment.GetEnvironmentVariable("HOTR_MANUAL_CHAPTER")=="3"?101:
            Environment.GetEnvironmentVariable("HOTR_MANUAL_CHAPTER")=="1"?1:51;
        static string Definition(int n) => Path.Combine(Application.dataPath,$"HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:D2}_L{n:D3}.json");
        static string FileFor(int level, string kind) => Path.Combine(dir, $"L{level:D3}-{kind}.json");
        static void Save(string path, object data)
        {
            string temp=path+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(data,true));
            if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
        }
        static string Gem(int color) => color==1?"L":color==2?"H":color==4?"S":color==5?"W":color==BoardModel.VoltColor?"V":"?";
        static string Tile(BoardModel b,int x,int y,bool floor)
        {
            if(x<0||y<0||x>=b.Level.columns||y>=b.Level.rows||!b.Active.Contains(y*b.Level.columns+x)) return "#";
            var p=b.At(x,y);
            string value=".";
            if(p!=null)
            {
                switch(p.family)
                {
                    case "gem": value=Gem(p.color);break;
                    case "volt": value="V";break;
                    case "coil": value=p.color==0?"CoilOff":"Coil"+p.hp;break;
                    case "locker": value=p.color==1?"Shine":"Locker";break;
                    case "power": value=p.power==4?"RH":p.power==5?"RV":p.power==7?"Gold":p.power==11?"Seek":p.power==16?"GSeek":p.power==21?"Bomb":"P"+p.power;
                        if(p.CameraBound)value+="!";else if(p.CameraTargeted)value+="?";break;
                    case "millcart": value="Turtle";break;
                    case "violet": value="Grass"+p.hp;break;
                    case "cabinet": value="Cab"+Gem(p.color)+p.hp;break;
                    case "ghostbox": value="Spirit"+p.hp;break;
                    case "ironseal": value="Knight"+p.hp;break;
                    case "swordrack": value="Rack"+p.hp;break;
                    case "syrupbottle": value=(p.horizontal?"BotH":"BotV")+p.hp;break;
                    case "referencevault": value="Safe"+Gem(p.color)+p.hp;break;
                    default: value=p.family+p.hp;break;
                }
                if(p.coverHP>0)value+="/"+p.coverHP;
            }
            if(floor && b.Goals.ContainsKey("floor") && b.CoveredFloor.Contains(y*b.Level.columns+x))value+="~";
            return value;
        }
        static View Describe(BoardModel b,int level)
        {
            int h=b.Level.rows,w=b.Level.columns;
            var view=new View{level=level,turn=b.Turn,moves=b.Moves,status=b.Status,name=b.Level.name,columns=w,rows=h,
                goals=b.Goals.Where(g=>g.Value>0).Select(g=>g.Key+"="+g.Value).ToArray(),
                cells=Enumerable.Range(0,h).Select(row=>string.Join(" ",Enumerable.Range(0,w).Select(x=>Tile(b,x,h-1-row,true)))).ToArray()};
            var descriptions=new List<string>();
            void Add(Cell a,Cell z)
            {
                int x=a.x+1,y=h-a.y,x2=z.x+1,y2=h-z.y;
                bool tap=x==x2&&y==y2;
                var nearby=new SortedSet<string>();
                foreach(var c in new[]{a,z}) foreach(var d in Neighbors)
                {
                    var p=b.At(c.x+d.x,c.y+d.y);
                    if(p!=null && p.family!="gem" && p.family!="power")
                        nearby.Add(Tile(b,p.x,p.y,false));
                }
                string text=$"{x},{y}:{Tile(b,a.x,a.y,false)}";
                if(!tap)text+=$">{x2},{y2}:{Tile(b,z.x,z.y,false)}";
                if(nearby.Count>0)text+="["+string.Join(",",nearby)+"]";
                descriptions.Add(text);
                view.gestures.Add(new Input{level=level,turn=b.Turn,x=x,y=y,x2=x2,y2=y2});
            }
            if(b.Status=="Playing")
            {
                var guidedRocket=b.LockerLessonRocket();
                if(guidedRocket!=null){Add(guidedRocket,guidedRocket);view.options=descriptions.ToArray();return view;}
                if(b.OpeningAtlasPending || b.OpeningRamPending || b.OpeningAxePending || b.OpeningHammerPending)
                {
                    var target=b.OpeningHammerPending?new Cell(b.Level.freeOpeningHammerX,b.Level.freeOpeningHammerY):
                        b.OpeningRamPending?new Cell(w/2,b.Level.freeOpeningRamRow):
                        b.OpeningAxePending?new Cell(b.Level.freeOpeningAxeColumn,h/2):new Cell(w/2,h/2);
                    Add(target,target);
                }
                else foreach(var pair in b.LegalSwaps())
                    if(!b.LaserOpeningPending442 || b.IsLaserOpeningSwap442(pair[0].x,pair[0].y,pair[1].x,pair[1].y)) Add(pair[0],pair[1]);
                if(!b.MillCartOpeningPending&&!b.LaserOpeningPending442&&!b.OpeningAtlasPending&&!b.OpeningRamPending&&!b.OpeningAxePending&&!b.OpeningHammerPending)
                    foreach(var p in b.Pieces.Values.Where(p=>p.family=="power"&&!p.CameraBound).OrderBy(p=>p.y).ThenBy(p=>p.x)) Add(p,p);
            }
            view.options=descriptions.ToArray();return view;
        }
        static void Draw(int level) => Save(FileFor(level,"board"),Describe(Boards[level],level));
        static TurnResult Apply(BoardModel b,Input m)
        {
            if(b.OpeningAtlasPending && m.x==m.x2 && m.y==m.y2) return b.UseFreeOpeningAtlas();
            if(m.x==m.x2 && m.y==m.y2)return b.Tap(m.x-1,b.Level.rows-m.y);
            return b.Swap(m.x-1,b.Level.rows-m.y,m.x2-1,b.Level.rows-m.y2);
        }
        static bool FreeOpening(BoardModel board) => board.OpeningHammerPending || board.OpeningAxePending || board.OpeningRamPending || board.OpeningAtlasPending;
        static void Open(int n)
        {
            string path=Definition(n);
            var l=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));var b=new BoardModel(l,(uint)l.tileSeed);
            b.ValidateCampaignOpening();
            string journal=FileFor(n,"input");
            var r=File.Exists(journal)?JsonUtility.FromJson<Record>(File.ReadAllText(journal)):new Record();
            foreach(var row in r.inputs.Where(o=>o.accepted))
                if(b.Turn!=row.input.turn || !Apply(b,row.input).accepted || b.Turn!=row.turn)
                    throw new InvalidDataException($"Could not restore L{n}, turn {row.input.turn}.");
            Records.Add(n,r);Boards.Add(n,b);Draw(n);
        }
        static void Process(Command c,Reply reply)
        {
            for(int i=0;i<(c.inputs?.Length??0);i++)
            {
                var m=c.inputs[i];var b=Boards[m.level];var record=Records[m.level];
                var o=record.inputs.FirstOrDefault(v=>v.request==c.id&&v.index==i);
                if(o==null)
                {
                    o=new Outcome{request=c.id,index=i,input=m};
                    if(b.Turn!=m.turn)o.reason=$"Turn changed to {b.Turn}";
                    else if(b.Status!="Playing")o.reason=b.Status;
                    else {var result=Apply(b,m);o.accepted=result.accepted;o.reason=result.reason;}
                    o.turn=b.Turn;o.result=b.Status;b.Validate();record.inputs.Add(o);Save(FileFor(m.level,"input"),record);
                }
                Draw(m.level);reply.outcomes.Add(o);
            }
        }
        public static void Run()
        {
            dir=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            try
            {
                for(int n=First;n<First+50;n++)Open(n);
                File.WriteAllText(Path.Combine(dir,"ready.txt"),DateTime.UtcNow.ToString("O")+" Unity "+Application.unityVersion);
                bool stop=false;
                while(!stop)
                {
                    IdleReview?.Invoke(dir);
                    foreach(string path in Directory.GetFiles(dir,"*.request").OrderBy(p=>p,StringComparer.Ordinal))
                    {
                        string answer=Path.ChangeExtension(path,".reply");
                        if(File.Exists(answer))continue;
                        var r=new Reply();
                        try {var c=JsonUtility.FromJson<Command>(File.ReadAllText(path));r.id=c.id;Process(c,r);stop=c.stop;}
                        catch(Exception ex){r.error=ex.ToString();}
                        Save(answer,r);
                    }
                    Thread.Sleep(35);
                }
                EditorApplication.Exit(0);
            }
            catch(Exception ex){File.WriteAllText(Path.Combine(dir,"failure.txt"),ex.ToString());Debug.LogException(ex);EditorApplication.Exit(1);}
        }
        [Serializable] sealed class Proof {
            public string status, error, utc, unity, modelSHA256;
            public int played, wins, outOfMoves, acceptedInputs, rejectedInputs;
            public List<ProofLevel> levels=new List<ProofLevel>();
        }
        [Serializable] sealed class ProofLevel {
            public int level, seed, budget, movesUsed, movesLeft, rejected;
            public string status, sourceSHA256, openingFingerprint, terminalFingerprint;
            public string[] remainingGoals;
            public bool settledViewMatches;
            public List<string> gestures=new List<string>();
        }
        static void CheckArchived(Proof proof)
        {
            var archived=JsonUtility.FromJson<Proof>(File.ReadAllText(dir));
            if(archived.status!="PASS" || !archived.levels.Select(r=>r.level).SequenceEqual(Enumerable.Range(First,50)))throw new InvalidDataException("Incomplete manual archive");
            foreach(var result in archived.levels)
            {
                int n=result.level;
                string path=Definition(n);
                var l=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));var b=new BoardModel(l,(uint)l.tileSeed);
                b.ValidateCampaignOpening();
                if(result.budget!=b.Moves || result.seed!=l.tileSeed || result.sourceSHA256!=Digest(path)||result.openingFingerprint!=CampaignReplayRules.Fingerprint(b))
                    throw new InvalidDataException($"Opening differs L{n}");
                foreach(var gesture in result.gestures)
                {
                    var values=gesture.Split(new[]{' '},5);
                    var a=values[1].Split(',');var z=values[2].Split(',');
                    bool accepted=values[3]=="accepted";int moves=b.Moves,turn=b.Turn;
                    int cost=accepted && !FreeOpening(b)?1:0;
                    if(int.Parse(values[0])!=b.Turn || Apply(b,new Input{x=int.Parse(a[0]),y=int.Parse(a[1]),
                        x2=int.Parse(z[0]),y2=int.Parse(z[1])}).accepted!=accepted || moves-b.Moves!=cost || b.Turn-turn!=cost)
                        throw new InvalidDataException($"Gesture differs L{n} T{values[0]}");
                    b.Validate();
                    if(accepted)proof.acceptedInputs++;else proof.rejectedInputs++;
                }
                if(result.terminalFingerprint!=CampaignReplayRules.Fingerprint(b)||b.Status!=result.status||b.Moves!=result.movesLeft ||
                   b.Turn!=result.movesUsed || (b.Status!="Won"&&b.Status!="Out of moves"))
                    throw new InvalidDataException($"Terminal fingerprint differs L{n}");
                proof.played++;if(b.Status=="Won")proof.wins++;else proof.outOfMoves++;
                proof.levels.Add(result);
            }
        }
        static string Digest(string path)
        {
            using(var file=File.OpenRead(path))using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();
        }
        static bool AwaitingEnd(int level)
        {
            try
            {
                using(var stream=new FileStream(FileFor(level,"board"),FileMode.Open,FileAccess.Read,
                    FileShare.ReadWrite|FileShare.Delete))
                using(var reader=new StreamReader(stream))
                    return JsonUtility.FromJson<View>(reader.ReadToEnd()).status=="Playing";
            }
            catch(IOException){return true;}
        }
        // Starts in a fresh Editor process. No chooser participates in the replay.
        public static void Verify()
        {
            dir=Environment.GetEnvironmentVariable("HOTR_MANUAL_INPUT");
            string output=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            var proof=new Proof{status="RUNNING",utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,
                modelSHA256=Digest(typeof(BoardModel).Assembly.Location)};
            try {
                if(File.Exists(dir))CheckArchived(proof);
                else {
                if(Environment.GetEnvironmentVariable("HOTR_MANUAL_WAIT")=="1")
                    while(Enumerable.Range(First,50).Any(AwaitingEnd))
                        Thread.Sleep(1500);
                for(int n=First;n<First+50;n++)
                {
                    string path=Definition(n);
                    var l=JsonUtility.FromJson<LevelData>(File.ReadAllText(path));var b=new BoardModel(l,(uint)l.tileSeed);
                    b.ValidateCampaignOpening();
                    var expected=JsonUtility.FromJson<View>(File.ReadAllText(FileFor(n,"board")));
                    var record=JsonUtility.FromJson<Record>(File.ReadAllText(FileFor(n,"input")));
                    var result=new ProofLevel{level=n,seed=l.tileSeed,budget=b.Moves,sourceSHA256=Digest(path),
                        openingFingerprint=CampaignReplayRules.Fingerprint(b)};
                    foreach(var logged in record.inputs)
                    {
                        var m=logged.input;int before=b.Turn,moves=b.Moves;
                        if(m.turn!=before||m.level!=n)throw new InvalidDataException($"Stale or wrong input L{n} T{before}");
                        int cost=logged.accepted && !FreeOpening(b)?1:0;
                        var turn=Apply(b,m);
                        if(turn.accepted!=logged.accepted || b.Turn!=logged.turn || b.Status!=logged.result ||
                            b.Moves!=moves-cost || b.Turn-before!=cost)
                            throw new InvalidDataException($"Gesture or receipt differs L{n} T{before}");
                        result.gestures.Add($"{before} {m.x},{m.y} {m.x2},{m.y2} {(turn.accepted?"accepted":"rejected")} {m.reason}");
                        if(turn.accepted)proof.acceptedInputs++;else {proof.rejectedInputs++;result.rejected++;}
                        b.Validate();
                    }
                    result.settledViewMatches=JsonUtility.ToJson(expected)==JsonUtility.ToJson(Describe(b,n));
                    if(!result.settledViewMatches)throw new InvalidDataException($"Settled board differs L{n}");
                    result.movesUsed=b.Turn;result.movesLeft=b.Moves;result.status=b.Status;
                    result.remainingGoals=expected.goals;result.terminalFingerprint=CampaignReplayRules.Fingerprint(b);
                    if(b.Status=="Won")proof.wins++;else if(b.Status=="Out of moves")proof.outOfMoves++;
                    else throw new InvalidDataException($"Unexpected or unfinished final state L{n}: {b.Status}");
                    proof.levels.Add(result);proof.played++;
                }
                }
                proof.status="PASS";
            } catch(Exception ex){proof.status="FAIL";proof.error=ex.ToString();Debug.LogException(ex);}
            Save(Path.Combine(output,"ManualResults.json"),proof);
            EditorApplication.Exit(proof.status=="PASS"?0:1);
        }
    }
}
#endif
