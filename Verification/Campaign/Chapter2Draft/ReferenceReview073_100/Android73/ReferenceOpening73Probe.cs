#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Collections;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.Localization;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public sealed class ReferenceOpening73Probe : MonoBehaviour
    {
        public const string Revision = "reference-opening-73";
        public GameplayUIAssets uiAssets;
        GameplayScreen game;
        TurnResult accepted;
        string definitionSHA256;

        [Serializable] sealed class Evidence
        {
            public string package, unity, graphics, definitionSHA256, stage, fingerprint;
            public int level, turn, moves, eggs, bottles, dryFloor, boardCells, horizontalRockets;
            public int[] uprightBottleColumns, rocketColumns, tapXY, bottleHits, dischargedColumns;
            public int eggsAfterDischarge, pixelWidth, pixelHeight;
        }

        IEnumerator Start()
        {
            var definition=uiAssets.boards.levels[72];
            var level=JsonUtility.FromJson<LevelData>(definition.text);
            definitionSHA256=HeartOfTheRain.App.Profile.ProfileJson.Hash(definition.text);
            Application.targetFrameRate=60;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
            GameLocale.Select(0);
            game=new GameObject("Level 73 reference opening").AddComponent<GameplayScreen>();
            game.enabled=false;
            game.uiAssets=uiAssets;
            game.initialLevel=73;
            game.initialSeed=(uint)level.tileSeed;
            game.showLevelIntro=false;
            game.playbackSpeed=1;
            game.HintsEnabled=false;
            game.ManualPlaytestProtected=true;
            game.ModelTurnAccepted += turn => accepted=turn;
            game.enabled=true;
            while (!game.InitializationComplete || game.Busy || game.Model==null) yield return null;
            HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
            yield return new WaitForSeconds(1);
            Publish("Opening");
            while (accepted==null || game.Busy) yield return null;
            yield return new WaitForSeconds(1);
            Publish("AfterTap");
        }

        void Publish(string stage)
        {
            const BindingFlags flags=BindingFlags.Instance | BindingFlags.NonPublic;
            var screen=typeof(GameplayScreen);
            var view=(Camera)screen.GetField("view",flags).GetValue(game);
            var root=(Transform)screen.GetField("root",flags).GetValue(game);
            var point=(Vector3)screen.GetMethod("Position",flags).Invoke(game,new object[]{4f,4f});
            var tap=view.WorldToScreenPoint(root.TransformPoint(point));
            var board=game.Model;
            var discharge=accepted?.steps.FirstOrDefault(s=>s.damage.Any(d=>d.family=="syrupbottle" && d.afterHP==0));
            var remaining=board.Pieces.Values;
            var rockets=remaining.Where(p=>p.family=="power" && p.power==4).ToArray();
            var result=new Evidence {
                package=Application.identifier,unity=Application.unityVersion, graphics=SystemInfo.graphicsDeviceType.ToString(),
                definitionSHA256=definitionSHA256, stage=stage,level=game.CurrentLevel,turn=board.Turn,moves=board.Moves,
                eggs=board.Goals["egg"],bottles=board.Goals["syrupbottle"],dryFloor=board.Goals["floor"],boardCells=board.Active.Count,
                horizontalRockets=rockets.Length,rocketColumns=rockets.Where(p=>p.y==4).Select(p=>p.x).OrderBy(x=>x).ToArray(),
                uprightBottleColumns=remaining.Where(p=>p.family=="syrupbottle" && p.IsAnchor && !p.horizontal && p.y==4)
                    .Select(p=>p.x).OrderBy(x=>x).ToArray(),tapXY=new[]{Mathf.RoundToInt(tap.x),Mathf.RoundToInt(Screen.height-tap.y)},
                bottleHits=accepted?.steps.SelectMany(s=>s.damage).Where(d=>d.family=="syrupbottle").GroupBy(d=>d.id).Select(g=>g.Count()).ToArray(),
                dischargedColumns=discharge?.obstacleContacts.Where(c=>(c.activation??"").StartsWith("bottle_axis/")).Select(c=>c.x).Distinct().OrderBy(x=>x).ToArray(),
                eggsAfterDischarge=discharge?.after.goals.Single(g=>g.family=="egg").count??-1,
                fingerprint=HeartOfTheRain.M48.CampaignReplayRules.Fingerprint(board), pixelWidth=Screen.width,pixelHeight=Screen.height
            };
            File.WriteAllText(Path.Combine(Application.persistentDataPath,stage+".json"),JsonUtility.ToJson(result,true));
            Debug.Log("HOTR reference level 73 "+stage+" "+result.fingerprint);
        }
    }
}
#endif
