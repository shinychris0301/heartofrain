#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Runs in the desktop model project. The signed app receives only ordinary Android touches.
    public static class DeviceRoutes
    {
        [Serializable] sealed class Request { public int level; public long seed; public bool retry,lose; public string config; }
        [Serializable] sealed class LegacyDefinitions { public string[] hashes; }
        [Serializable] sealed class Move
        {
            public string kind, fingerprint;
            public int ax,ay,bx,by,moves,turn;
            public int[] colors;
            public Goal[] goals;
        }
        [Serializable] sealed class Result
        {
            public int level,columns,rows,budget;
            public long seed;
            public string config,status,error;
            public int[] openingColors;
            public Goal[] openingGoals;
            public List<Move> moves=new List<Move>();
        }
        static Goal[] Goals(BoardModel b)=>b.Goals.OrderBy(p=>p.Key).Select(p=>new Goal{family=p.Key,count=p.Value}).ToArray();
        static int[] Colors(BoardModel b)
        {
            var values=new int[b.Level.columns*b.Level.rows];
            for(int y=0;y<b.Level.rows;y++)for(int x=0;x<b.Level.columns;x++)
            {
                var p=b.At(x,y);
                values[y*b.Level.columns+x]=p?.family=="gem" && !p.CameraBound?p.color:-1;
            }
            return values;
        }
        static TurnResult Play(BoardModel b,Result result,string kind,int x=0,int y=0,int tx=0,int ty=0)
        {
            TurnResult turn;
            switch(kind)
            {
                case "hammer":turn=b.UseFreeOpeningHammer(x,y);break;
                case "axe":turn=b.UseFreeOpeningAxe();break;
                case "ram":turn=b.UseFreeOpeningRam();break;
                case "atlas":turn=b.UseFreeOpeningAtlas();break;
                case "tap":turn=b.Tap(x,y);break;
                default:turn=b.Swap(x,y,tx,ty);break;
            }
            if(!turn.accepted)throw new InvalidDataException(kind+" rejected: "+turn.reason);
            result.moves.Add(new Move{kind=kind,ax=x,ay=y,bx=tx,by=ty,moves=b.Moves,turn=b.Turn,
                fingerprint=CampaignReplayRules.Fingerprint(b),colors=Colors(b),goals=Goals(b)});
            return turn;
        }
        static void Opening(BoardModel b,Result result,bool retry)
        {
            var l=b.Level;
            if(b.OpeningHammerPending)Play(b,result,"hammer",l.freeOpeningHammerX,l.freeOpeningHammerY);
            if(b.GuidedOpeningRamPending)Play(b,result,"ram",l.columns/2,l.freeOpeningRamRow);
            if(b.GuidedOpeningAxePending)Play(b,result,"axe",l.freeOpeningAxeColumn,l.rows/2);
            if(b.OpeningAtlasPending)Play(b,result,"atlas");
            if(retry)return;
            switch(l.globalLevel)
            {
                case 1:Play(b,result,"swap",5,6,5,5);break;
                case 4:Play(b,result,"swap",4,4,4,3);break;
                case 10:Play(b,result,"swap",2,7,3,7);break;
                case 5:
                    var step=Play(b,result,"swap",4,6,4,5);
                    var ids=step.steps.SelectMany(s=>s.created).Where(p=>p.family=="power"&&p.power==11).Select(p=>p.id);
                    var seeker=b.Pieces.Values.First(p=>ids.Contains(p.id)&&p.power==11);
                    Play(b,result,"tap",seeker.x,seeker.y);
                    break;
            }
        }
        static void Plan(Request request,Result result,string source)
        {
            int n=request.level;
            if(n<1||n>100||request.seed<1||request.seed>uint.MaxValue)throw new InvalidDataException("Invalid attempt identity");
            string path=Path.Combine(source,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:D2}_L{n:D3}.json");
            string text=File.ReadAllText(path);
            string hash=HeartOfTheRain.App.Profile.ProfileJson.Hash(text);
            if(request.config!=hash)throw new InvalidDataException("The installed attempt definition differs from the reviewed board");
            var level=JsonUtility.FromJson<LevelData>(text);
            var b=new BoardModel(level,(uint)request.seed);
            result.level=n;result.config=hash;result.seed=request.seed;result.columns=level.columns;result.rows=level.rows;
            result.budget=b.Moves;result.openingColors=Colors(b);result.openingGoals=Goals(b);
            Opening(b,result,request.retry);
            if(request.lose)
            {
                // Exercise a genuine out-of-moves loss without changing stock, the clock or a board state.
                while(b.Moves>0 && b.Status=="Playing")
                {
                    var state=b.Checkpoint();
                    var choices=b.LegalSwaps();
                    if(b.LaserOpeningPending442)
                        choices=choices.Where(c=>b.IsLaserOpeningSwap442(c[0].x,c[0].y,c[1].x,c[1].y)).ToList();
                    Cell[] selected=null;
                    int mostGoals=-1;
                    foreach(var c in choices)
                    {
                        var test=BoardModel.FromCheckpoint(level,state);
                        var t=test.Swap(c[0].x,c[0].y,c[1].x,c[1].y);
                        int remaining=test.Goals.Values.Sum();
                        if(t.accepted && remaining>mostGoals){mostGoals=remaining;selected=c;}
                    }
                    if(selected==null)throw new InvalidOperationException("No ordinary loss-test swap");
                    Play(b,result,"swap",selected[0].x,selected[0].y,selected[1].x,selected[1].y);
                }
                if(b.Moves!=0 || !b.Goals.Values.Any(v=>v>0))throw new InvalidOperationException("Loss path did not exhaust moves");
                result.status="OutOfMoves";
                return;
            }
            var route=ChapterTwoReferenceSolver.FindDeviceClear(b,18000,1,8) ??
                      ChapterTwoReferenceSolver.FindDeviceClear(b,90000,4,16) ??
                      ChapterTwoReferenceSolver.FindDeviceClear(b,240000,10,30);
            if(route==null)throw new InvalidDataException("No winning path within the search budget");
            foreach(var m in route)Play(b,result,m.kind,m.ax,m.ay,m.bx,m.by);
            if(b.Status!="Won"||b.Goals.Values.Any(v=>v!=0))throw new InvalidDataException("Did not clear real board");
            result.status="Won";
        }
        public static void Serve()
        {
            string queue=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            string source=Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            Directory.CreateDirectory(queue);
            File.WriteAllText(Path.Combine(queue,"ready.txt"),Application.unityVersion);
            while(!File.Exists(Path.Combine(queue,"stop")))
            {
                string fixture=Path.Combine(queue,"Legacy50.fixture");
                if(File.Exists(fixture)&&!File.Exists(fixture+".done")){
                    var definitions=JsonUtility.FromJson<LegacyDefinitions>(File.ReadAllText(fixture)).hashes;
                    if(definitions?.Length!=50)throw new InvalidDataException("Expected the 50 previous signed definitions");
                    string location=Path.GetFullPath(Path.Combine(queue,"../Legacy50/Profile"));
                    var repository=new FileProfileRepository(location,()=>PlayerProfile.New(new[]{5,5,3,2}));
                    var service=new ProfileService(repository);
                    for(int n=service.Read().completed+1;n<=50;n++){
                        string id=Guid.NewGuid().ToString("N");
                        var selected=new int[4];if(n==10)selected[0]=1;if(n==49)selected[1]=1;
                        service.Reserve(id,n,definitions[n-1],selected,50,1);service.CommitStart(id);service.Win(id);
                    }
                    // Version 360 stored the old playable cap alongside a completed first chapter.
                    service.Change(p=>{p.currentLevel=50;return true;});
                    var profile=service.Read();
                    if(profile.completed!=50||profile.attempts.Count!=50||profile.stars!=50)throw new InvalidDataException("Invalid legacy fixture");
                    File.WriteAllText(fixture+".done","Prepared a legacy upgrade fixture using fifty service transactions.");
                }
                foreach(var input in Directory.GetFiles(queue,"*.request"))
                {
                    string output=Path.ChangeExtension(input,".result");
                    if(File.Exists(output))continue;
                    var r=new Result();
                    try{Plan(JsonUtility.FromJson<Request>(File.ReadAllText(input)),r,source);}
                    catch(Exception ex){r.error=ex.ToString();r.status="Failed";}
                    File.WriteAllText(output+".part",JsonUtility.ToJson(r));File.Move(output+".part",output);
                }
                Thread.Sleep(100);
            }
            EditorApplication.Exit(0);
        }
    }
}
#endif
