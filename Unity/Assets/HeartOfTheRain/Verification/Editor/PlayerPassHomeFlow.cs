#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.EndLevel;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.NoMoves;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Settings;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string HomeWitnessMode="HOTR_PLAYER_PASS_HOME";
        const BindingFlags HomePrivate=BindingFlags.Instance|BindingFlags.NonPublic;

        [Serializable] sealed class HomeWitnessReceipt
        {
            public int level, budget, gestures, accepted, settled, movesLeft, coinsBefore, coinsAfter, livesBefore, livesAfter;
            public int completedBefore, completedAfter, starsBefore, starsAfter, quoteCost, quoteMoves;
            public uint refillSeed;
            public bool preview, visibleTerminal, durableSettlement;
            public string attemptId, boardStatus, profileStatus, terminalFingerprint;
        }

        [InitializeOnLoadMethod]
        static void ResumeHomeWitness()
        {
            if(SessionState.GetBool(CaptureKey,false)&&Environment.GetEnvironmentVariable(HomeWitnessMode)=="1")
                capture=HomeWitnesses();
        }

        public static void PlayHomeAttemptWitnesses()
        {
            Environment.SetEnvironmentVariable(HomeWitnessMode,"1");
            capture=HomeWitnesses();
            CaptureOpenings();
        }

        static IEnumerator HomeWitnesses()
        {
            Require(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Home witnesses require graphics.");
            Application.runInBackground=true;
            Application.targetFrameRate=240;
            GameLocale.Select(0);
            while(Screen.width!=CaptureWidth||Screen.height!=CaptureHeight)yield return null;
            foreach(int number in new[] {269,282})
            {
                string route=Environment.GetEnvironmentVariable("HOTR_HOME_ROUTE_"+number);
                string identity=Path.Combine(Path.GetDirectoryName(route),"Level"+number+"-attempt.txt");
                var steps=PlayHomeWitness(JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(route)),File.ReadAllText(identity).Trim());
                while(steps.MoveNext())yield return steps.Current;
            }
        }

        static Button HomeActionButton(Component owner,string action)
        {
            var control=owner.GetComponentsInChildren<HomeControlLabel>().FirstOrDefault(c=>c.action==action && c.GetComponent<Button>().IsInteractable());
            Require(control,"Visible button missing: "+action);
            return control.GetComponent<Button>();
        }

        static void ResumeHomeEditorPause(GameplayScreen game,GameplayHUD hud)
        {
            if(!game.Paused)return;
            var resume=hud.GetComponentsInChildren<Text>().FirstOrDefault(t=>t.text=="Resume" && t.GetComponentInParent<Button>());
            if(resume)resume.GetComponentInParent<Button>().onClick.Invoke();
        }

        static IEnumerator PlayHomeWitness(CampaignReplay replay,string id)
        {
            double deadline=EditorApplication.timeSinceStartup+80;
            void CheckClock(string phase){captureDeadline=deadline+5;Require(EditorApplication.timeSinceStartup<deadline,"Home witness timed out waiting for "+phase);}
            var assets=ChapterThreeAssets();
            var root=new GameObject("Local Home flow "+replay.level);
            root.SetActive(false);
            var home=root.AddComponent<HomePage>();
            typeof(HomePage).GetField("assets",HomePrivate).SetValue(home,assets.home);
            typeof(HomePage).GetField("usePreviewState",HomePrivate).SetValue(home,false);
            var profile=root.AddComponent<PlayerProfileHost>();
            var starting=PlayerProfile.New(assets.initialStock);
            starting.completed=replay.level-1;
            starting.currentLevel=replay.level;
            // Each run owns a new F: repository and can exercise the normal local journal and transaction code.
            string folder=Path.Combine(ScreenshotFolder,"Profiles",Guid.NewGuid().ToString("N"));
            var repository=new FileProfileRepository(folder,()=>starting);
            var setup=new ProfileService(repository);
            for(int chapter=1;chapter<=starting.completed/50;chapter++)
            {
                setup.OpenChapterChest(chapter);
                setup.AcknowledgeChapterChest(chapter);
            }
            profile.VerificationRepository=repository;
            var flow=root.AddComponent<HomeLevelFlow>();
            flow.home=home;flow.assets=assets;
            flow.settingsAssets=AssetDatabase.LoadAssetAtPath<GameplaySettingsAssets>("Assets/HeartOfTheRain/App/Settings/GameplaySettingsAssets.asset");
            flow.endLevelAssets=AssetDatabase.LoadAssetAtPath<EndLevelAssets>("Assets/HeartOfTheRain/App/EndLevel/EndLevelAssets.asset");
            var row=new HomeWitnessReceipt{level=replay.level,budget=replay.budget,attemptId=id,refillSeed=ProfileService.AttemptSeed(id)};
            root.SetActive(true);
            do{yield return null;CheckClock("local Home initialization");}while(!profile.Ready||!flow.CanOpenAppSettings);
            Require(!profile.ServerSession&&profile.VerificationRepository==repository,"Isolated local Home account required");
            var before=profile.Service.Read();
            row.completedBefore=before.completed;row.coinsBefore=before.coins;row.livesBefore=before.lives;row.starsBefore=before.stars;
            Debug.Log("PLAYER_HOME_READY "+replay.level);
            HomeActionButton(home,"prelevel").onClick.Invoke();
            var modal=root.GetComponent<PreLevelModal>();
            Require(modal&&modal.IsVisible&&flow.Preview.level==replay.level,"Home did not open the requested level preview");
            row.preview=true;
            HomeActionButton(modal,"play").onClick.Invoke();
            // The ID, originally generated by a fresh visible-player attempt, is supplied between
            // the Play click and reservation. Home derives its own seed and reserves its own attempt.
            typeof(HomeLevelFlow).GetField("attemptId",HomePrivate).SetValue(flow,id);
            ((ToolSpendReconciliation)typeof(HomeLevelFlow).GetField("toolSpend",HomePrivate).GetValue(flow)).BeginAttempt(id);
            GameplayScreen game;
            do{yield return null;CheckClock("Home attempt launch");game=(GameplayScreen)typeof(HomeLevelFlow).GetField("gameplay",HomePrivate).GetValue(flow);}
            while(!game||!game.InitializationComplete||!game.CanAct);
            Require(game.CurrentSeed==row.refillSeed&&unchecked((uint)replay.seed)==row.refillSeed&&game.CurrentLevel==replay.level &&
                profile.Service.Read().attempts.Single().state=="Started","Home reservation/board seed mismatch");
            var hud=game.GetComponent<GameplayHUD>();
            var cam=ArtField<Camera>(game,"view");
            var boardRoot=ArtField<Transform>(game,"root");
            var model=game.Model;
            Vector2 Point(int x,int y)=>cam.WorldToScreenPoint(boardRoot.TransformPoint(new Vector3(x-(model.Level.columns-1)*.5f,y-(model.Level.rows-1)*.5f)));
            Debug.Log("PLAYER_HOME_LAUNCHED "+replay.level);
            game.playbackSpeed=48;
            game.ModelTurnAccepted+=turn=>{if(turn.accepted)row.accepted++;};
            game.TurnSettled+=s=>row.settled++;
            foreach(var move in replay.actions)
            {
                deadline=EditorApplication.timeSinceStartup+65;
                while(!game.CanAct){ResumeHomeEditorPause(game,hud);yield return null;CheckClock("player control");}
                Require(CampaignReplayRules.Fingerprint(model)==move.before,"Witness opening differs before turn "+(row.gestures+1));
                Require(game.VerificationPlayerGesture(Point(move.ax,move.ay),Point(move.kind=="tap"?move.ax:move.bx,move.kind=="tap"?move.ay:move.by)),
                    "Home gameplay rejected player input");
                row.gestures++;
                if(row.gestures%8==0)Debug.Log("PLAYER_HOME_INPUT "+replay.level+" "+row.gestures);
                while(row.settled<row.gestures){ResumeHomeEditorPause(game,hud);yield return null;CheckClock("gesture "+row.gestures);}
                Require(row.accepted==row.gestures && model.Moves==replay.budget-row.gestures &&
                    CampaignReplayRules.Fingerprint(model)==move.after,"Home turn or debit differs after turn "+row.gestures);
            }
            row.boardStatus=model.Status;row.terminalFingerprint=CampaignReplayRules.Fingerprint(model);row.movesLeft=model.Moves;
            if(replay.level==269)
            {
                VictoryCelebrationPlayer celebration;
                do{yield return null;CheckClock("Home victory celebration");celebration=home.GetComponent<VictoryCelebrationPlayer>();}
                while(!celebration||!celebration.IsVisible);
                Require(model.Status=="Won"&&!model.Goals.Values.Any(v=>v>0),"Celebration started before the level cleared");
                var wait=Time.realtimeSinceStartup+.85f;
                while(Time.realtimeSinceStartup<wait)yield return null;
                Require(celebration.IsVisible,"Could not sample visible victory celebration");
                var photo=CapturePlate("Home269Celebration.png");while(photo.MoveNext())yield return photo.Current;
                row.visibleTerminal=true;
                while(!flow.CanOpenAppSettings){yield return null;CheckClock("celebration return to Home");}
            }
            else
            {
                var controller=game.GetComponent<NoMovesController>();
                do{yield return null;CheckClock("out-of-moves offer");}while(!controller.Active||!controller.Page.Visible||controller.Page.Screen!="offer"||controller.Offer==null);
                var offered=profile.Service.Read();
                Require(model.Status=="Out of moves"&&model.Moves==0&&offered.lives==row.livesBefore &&
                    controller.Offer.attempt==id && offered.attempts.Single().continuation.phase=="Awaiting","Loss was charged before player declined");
                row.quoteCost=controller.Offer.cost;row.quoteMoves=controller.Offer.moves;
                var photo=CapturePlate("Home282Continue.png");while(photo.MoveNext())yield return photo.Current;
                row.visibleTerminal=true;
                controller.Page.Requested("back");
                Require(controller.Page.Screen=="confirm","Home offer did not present confirmation");
                controller.Page.Requested("end");
                while(!flow.RetryVisible){yield return null;CheckClock("Home retry after confirmed loss");}
            }
            var disk=new ProfileService(new FileProfileRepository(folder,()=>throw new InvalidOperationException("Missing durable profile"))).Read();
            var settled=disk.attempts.Single();
            row.profileStatus=settled.state;row.completedAfter=disk.completed;row.coinsAfter=disk.coins;row.livesAfter=disk.lives;row.starsAfter=disk.stars;
            Require(settled.id==id && (replay.level==269?
                settled.state=="Won"&&settled.firstClear&&disk.completed==replay.level&&disk.coins-row.coinsBefore==assets.rewardCoins&&
                disk.stars-row.starsBefore==assets.rewardStars&&disk.lives==row.livesBefore:
                settled.state=="Lost"&&disk.completed==row.completedBefore&&disk.coins==row.coinsBefore&&disk.lives==row.livesBefore-1),
                "Home did not settle the attempt once");
            row.durableSettlement=true;
            File.WriteAllText(Path.Combine(ScreenshotFolder,"Home"+replay.level+".json"),JsonUtility.ToJson(row,true));
            Debug.Log($"PLAYER_HOME_WITNESS_OK level={row.level} gestures={row.gestures} visual={row.visibleTerminal} receipt={row.profileStatus}");
            UnityEngine.Object.Destroy(root);
            yield return null;
        }
    }
}
#endif