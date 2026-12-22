#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.FirstStart;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    // Copy into the separate QA player's Assets directory. This profile belongs
    // to the QA package. Board gestures are sent by Android's input tool.
    public sealed class ChapterFourPlayerProbe : MonoBehaviour
    {
        [Serializable] public sealed class StageRequest { public int level, stock; public float playback=1; }
        [Serializable] public sealed class Action
        {
            public string kind;
            public int ax, ay, bx, by;
            public float sx, sy, ex, ey;
        }
        [Serializable] sealed class ButtonState
        {
            public string name, label, action;
            public int x, y;
        }
        [Serializable] sealed class State
        {
            public int level, turn, moves, budget, completed, lives, coins, stars, preview, legal, unavailable, chapterChest;
            public float playback;
            public bool canAct, busy, paused, ready, retry, home;
            public string status, attempt, attemptState, fingerprint;
            public long seed;
            public int[] tools, starting;
            public Goal[] goals;
            public Piece[] pieces;
            public Cell[] active;
            public ButtonState[] buttons;
            public Action next;
            public string[] effects;
        }

        static string Folder => Application.persistentDataPath;
        static readonly Cell[] directions = { new Cell(-1,0), new Cell(1,0), new Cell(0,-1), new Cell(0,1) };
        readonly HashSet<string> effects = new HashSet<string>();
        GameplayScreen game;
        PlayerProfileHost host;
        BoardModel lastBoard;
        float nextPoll;
        bool profileDirty = true;
        PlayerProfile profile;
        string last;
        string terminal;
        int terminalLevel;
        static float playback = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SetUp()
        {
            if(Application.identifier!="com.heartoftherain.chapter4review" && !Application.isEditor) return;
            if(Application.isEditor) return;
            var request = Path.Combine(Folder,"stage.json");
            if (File.Exists(request))
            {
                var stage = JsonUtility.FromJson<StageRequest>(File.ReadAllText(request));
                if (stage.level<151 || stage.level>200 || stage.stock<0 || stage.stock>5)
                    throw new InvalidOperationException("Invalid Chapter 4 QA stage");
                playback=Mathf.Clamp(stage.playback,1,6);
                var repository = new FileProfileRepository(Path.Combine(Folder,"Profiles","Development-v1"),
                    ()=>PlayerProfile.New(new[]{stage.stock,stage.stock,stage.stock,stage.stock}));
                var p = repository.Read();
                p.completed=stage.level-1;
                p.currentLevel=stage.level;
                p.lives=p.maxLives;
                p.livesRefillDueUnix=0;
                p.coins=2500;
                p.stars=stage.level-1;
                p.attempts.Clear();
                p.rewards.Clear();
                repository.Commit(p.revision,p);
                var service = new ProfileService(repository);
                for(int chapter=1; chapter<=3; chapter++)
                {
                    service.OpenChapterChest(chapter);
                    service.AcknowledgeChapterChest(chapter);
                }
                p=repository.Read();
                p.starting=new[]{stage.stock,stage.stock,stage.stock,stage.stock};
                p.tools=(int[])p.starting.Clone();
                p.coins=2500;
                repository.Commit(p.revision,p);
                PlayerPrefs.SetInt(FirstStartSession.CompleteKey,1);
                PlayerPrefs.SetInt("HeartOfTheRain.DailyGift.v1.eligibleDay",
                    (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds()/86400)+1);
                PlayerPrefs.Save();
                File.Delete(request);
            }
            var go = new GameObject("Chapter 4 player review probe");
            DontDestroyOnLoad(go);
            go.AddComponent<ChapterFourPlayerProbe>();
        }

        void Observe(TurnResult turn)
        {
            profileDirty=true;
            foreach(var step in turn.steps)
            {
                foreach(var d in step.damage) effects.Add(d.family);
                if(step.emissions!=null) foreach(var e in step.emissions) effects.Add(e.payload.ToString());
                if(step.petalChanges?.Count>0) effects.Add("petal");
            }
        }

        void Update()
        {
            if (Time.unscaledTime<nextPoll) return;
            nextPoll=Time.unscaledTime+.26f;
            if (!host) host=FindObjectOfType<PlayerProfileHost>();
            if(host && host.Ready && (profileDirty || !game || game.Model?.Status!="Playing"))
            {
                profileDirty=false;
                profile=host.Service.Read();
            }
            if(!game)
            {
                game=FindObjectOfType<GameplayScreen>();
                if(game)
                {
                    game.playbackSpeed=playback;
                    game.ModelTurnAccepted+=Observe;
                    profileDirty=true;
                }
            }
            var board=game?game.Model:null;
            if (lastBoard!=board && board!=null)
            {
                lastBoard=board;
                effects.Clear();
                terminal=null;
                profileDirty=true;
            }
            if(board!=null && board.Status!="Playing")
            {
                terminal=board.Status;
                terminalLevel=board.Level.globalLevel;
                profileDirty=true;
            }
            var flow=FindObjectOfType<HomeLevelFlow>();
            var preview=flow?flow.Preview:null;
            var openPreview=flow && preview!=null && FindObjectOfType<PreLevelModal>()?.IsVisible==true && preview.level>0;
            var attempt=profile?.attempts.LastOrDefault();
            var state=new State
            {
                level=board?.Level.globalLevel??terminalLevel, turn=board?.Turn??0, moves=board?.Moves??0,
                budget=board?.Level.movesProposal??0, seed=attempt?.seed??0, completed=profile?.completed??0,
                lives=profile?.lives??0, stars=profile?.stars??0, coins=profile?.coins??0,
                attempt=attempt?.id, attemptState=attempt?.state, tools=profile?.tools, starting=profile?.starting,
                preview=openPreview?preview.level:0, retry=flow && flow.RetryVisible, home=flow && flow.CanOpenAppSettings,
                chapterChest=host?host.PendingChapterChest:0, ready=game && game.Ready, paused=game && game.Paused,
                canAct=game && game.CanAct, busy=game && game.Busy, status=board?.Status??terminal
            };
            state.playback=playback;
            // Only choose and report a board input when the settled board can
            // accept it. Menu controls are separate Android touches.
            if(board!=null && state.ready && !state.busy)
            {
                state.goals=board.Snapshot().goals;
                state.pieces=board.Pieces.Values.ToArray();
                state.active=board.Level.activeCells;
                state.fingerprint=HeartOfTheRain.M48.CampaignReplayRules.Fingerprint(board);
                state.effects=effects.OrderBy(s=>s).ToArray();
                if(state.canAct)
                {
                    var choices=Choices(board);
                    state.legal=choices.Count;
                    state.next=game.PlayerReviewGuide() ?? Pick(board,choices,1);
                    if (state.next!=null)
                    {
                        var a=game.PlayerReviewPoint(state.next.ax,state.next.ay);
                        var b=game.PlayerReviewPoint(state.next.bx,state.next.by);
                        state.next.sx=a.x;state.next.sy=a.y;
                        state.next.ex=b.x;state.next.ey=b.y;
                    }
                    state.unavailable=board.Active.Count-board.Pieces.Count;
                }
            }
            var labels=FindObjectsOfType<Button>().Where(b=>b.interactable).Select(Control).Where(b=>b!=null).ToArray();
            state.buttons=labels;
            string json=JsonUtility.ToJson(state);
            if(json==last)return;
            last=json;
            string target=Path.Combine(Folder,"chapter4-state.json");
            File.WriteAllText(target+".pending",json);
            if(File.Exists(target))File.Replace(target+".pending",target,null);
            else File.Move(target+".pending",target);
        }

        static ButtonState Control(Button b)
        {
            var root=b.transform as RectTransform;
            if(!root || !b.gameObject.activeInHierarchy) return null;
            var canvas=b.GetComponentInParent<Canvas>();
            if(!canvas)return null;
            var point=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,root.TransformPoint(root.rect.center));
            if(point.x<0||point.x>=Screen.width||point.y<0||point.y>=Screen.height)return null;
            var id=b.GetComponent<HomeControlLabel>();
            var label=b.GetComponentInChildren<TMPro.TMP_Text>();
            return new ButtonState {name=b.gameObject.name, action=id?id.action:null,label=label?label.text:null,
                x=Mathf.RoundToInt(point.x),y=Mathf.RoundToInt(Screen.height-point.y)};
        }

        public static List<Action> Choices(BoardModel board)
        {
            var choices=board.LegalSwaps().Select(pair=>new Action {kind="swap",
                ax=pair[0].x,ay=pair[0].y,bx=pair[1].x,by=pair[1].y}).ToList();
            foreach(var piece in board.Pieces.Values.Where(board.CanActivatePower).OrderBy(p=>p.id))
                choices.Add(new Action {kind="tap",ax=piece.x,ay=piece.y,bx=piece.x,by=piece.y});
            return choices;
        }

        public static Action Pick(BoardModel board, List<Action> choices, int style)
        {
            if(choices.Count==0)return null;
            int variation=unchecked((int)(board.Turn*92821u+board.Level.globalLevel*173u+style*1237u));
            var random=new System.Random(variation);
            return Pick(board,choices,style,random);
        }

        public static Action Pick(BoardModel board, List<Action> choices, int style, System.Random tieBreaks)
        {
            return choices.OrderByDescending(a=>Score(board,a,style)+tieBreaks.NextDouble()*1.7).FirstOrDefault();
        }

        static double Score(BoardModel board,Action a,int style)
        {
            var first=board.At(a.ax,a.ay);
            var second=board.At(a.bx,a.by);
            if(first.family=="power" || second.family=="power")
            {
                if(a.kind=="swap" && first.family=="power" && second.family=="power") return 51;
                var power=first.family=="power"?first:second;
                var impact=first==power && a.kind=="swap"?second:first;
                if(power.power==7) return (impact.family=="volt"?52:18)+style*2;
                double total=0;
                foreach(var p in board.Pieces.Values.Where(p=>p.IsAnchor))
                {
                    int dx=Math.Abs(p.x-impact.x),dy=Math.Abs(p.y-impact.y);
                    if(power.power==4 && dy!=0 || power.power==5 && dx!=0 ||
                        power.power==21 && dx+dy>3 || (power.power==11||power.power==16) && dx+dy>2) continue;
                    total+=TargetWeight(board,p,true);
                    if(board.CoveredFloor.Contains(p.y*board.Level.columns+p.x) &&
                        !board.Level.soilMode) total+=.5;
                }
                return 7+Math.Min(total,46)+style;
            }

            var matched=Matched(board,a);
            double result=matched.Count>=4?12:2;
            var targets=new HashSet<int>();
            foreach(int key in matched)
            {
                int x=key%board.Level.columns,y=key/board.Level.columns;
                var gem=After(board,a,x,y);
                if(gem.family=="volt")result+=4;
                if(board.Petals.Contains(key))result+=4;
                if(board.Goals.ContainsKey("floor"))
                {
                    if(board.Level.soilMode && !board.CoveredFloor.Contains(key))result+=3;
                    if(!board.Level.soilMode && board.CoveredFloor.Contains(key))result+=3;
                }
                foreach(var d in directions)
                {
                    var target=board.At(x+d.x,y+d.y);
                    if(target==null || !targets.Add(target.FootprintOwnerId==0?target.id:target.FootprintOwnerId))continue;
                    result+=TargetWeight(board,target,false);
                }
                foreach(var p in board.Pieces.Values)
                    if(p.IsAnchor && p.family=="referencevault" && p.color==gem.color)result+=2.8;
            }
            return result+matched.Count*.4;
        }

        static double TargetWeight(BoardModel b,Piece p,bool power)
        {
            switch(p.family)
            {
                case "gem": case "power": case "referencevault": return 0;
                case "volt": return power?3:0;
                case "ironseal": case "locker": case "sculpture": case "laser": case "camera":
                    return power?4:0;
                case "coil": return !b.Goals.TryGetValue("volt",out int remaining) || remaining>0 ? 2+(3-p.hp)*1.3:0;
                case "frosttrellis": return power?2:2+(4-p.hp)*1.1;
                case "blossomreel": return 4;
                case "watchlantern": return power?2:0;
                case "millcart": return 4;
                default: return 3;
            }
        }

        public static Piece After(BoardModel b,Action a,int x,int y)
        {
            if(x==a.ax&&y==a.ay)return b.At(a.bx,a.by);
            if(x==a.bx&&y==a.by)return b.At(a.ax,a.ay);
            return b.At(x,y);
        }

        public static HashSet<int> Matched(BoardModel b,Action a)
        {
            int Color(int x,int y)
            {
                var p=After(b,a,x,y);
                return p!=null && p.IsMatchPiece?p.color:-1;
            }
            var found=new HashSet<int>();
            foreach(var cell in new[]{new Cell(a.ax,a.ay),new Cell(a.bx,a.by)})
            {
                int color=Color(cell.x,cell.y);
                if(color<0)continue;
                int Key(int x,int y)=>x+y*b.Level.columns;
                for(int axis=0;axis<2;axis++)
                {
                    var run=new List<int>{Key(cell.x,cell.y)};
                    foreach(int sign in new[]{-1,1})
                        for(int n=1;n<Math.Max(b.Level.columns,b.Level.rows);n++)
                        {
                            int x=cell.x+(axis==0?sign*n:0),y=cell.y+(axis==1?sign*n:0);
                            if(!b.Inside(x,y)||Color(x,y)!=color)break;
                            run.Add(Key(x,y));
                        }
                    if(run.Count>=3)found.UnionWith(run);
                }
                for(int dx=-1;dx<=0;dx++)
                    for(int dy=-1;dy<=0;dy++)
                    {
                        int x=cell.x+dx,y=cell.y+dy;
                        if(Color(x,y)==color && Color(x+1,y)==color && Color(x,y+1)==color && Color(x+1,y+1)==color)
                            found.UnionWith(new[]{Key(x,y),Key(x+1,y),Key(x,y+1),Key(x+1,y+1)});
                    }
            }
            return found;
        }
    }
}

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayScreen
    {
        public HeartOfTheRain.Verification.ChapterFourPlayerProbe.Action PlayerReviewGuide()
        {
            if(!EarlyMatchActive || lessonFrom==null)return null;
            var target=lessonTo??lessonFrom;
            return new HeartOfTheRain.Verification.ChapterFourPlayerProbe.Action{kind=lessonTo==null?"tap":"swap",ax=lessonFrom.x,ay=lessonFrom.y,bx=target.x,by=target.y};
        }

        public Vector2 PlayerReviewPoint(int x,int y)
        {
            var point=view.WorldToScreenPoint(root.TransformPoint(Position(x,y)));
            return new Vector2(point.x,Screen.height-point.y);
        }
    }
}
#endif
