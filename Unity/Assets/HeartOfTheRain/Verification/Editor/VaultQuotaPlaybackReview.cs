#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        [Serializable] sealed class VaultQuotaTurn
        {
            public int turn;
            public List<string> locks=new List<string>();
        }

        [Serializable] sealed class VaultQuotaReplay
        {
            public int level, seed, checkedFrames, powerFrames, contactFrames, photographedPhaseTurn, survivingTurn;
            public bool survivingCheckpointRestored;
            public string firstOpened, survivingAnchor;
            public List<VaultQuotaTurn> settled=new List<VaultQuotaTurn>();
        }

        static VaultQuotaTurn VerifyVisibleQuotas(GameplayScreen game,VaultQuotaReplay record)
        {
            // Read the accepted model's contact records on the compiled playback clock. The model
            // already contains the end of the move while the screen is still playing the turn.
            var step=ArtField<BoardStep>(game,"current");
            var snapshot=step==null?ArtField<BoardSnapshot>(game,"idle"):step.before;
            var level=game.Model.Level;
            var hud=game.GetComponent<GameplayHUD>();
            var badges=hud.GetComponentsInChildren<RectTransform>().Where(r=>r.name=="Safe centered active color lock").ToList();
            var camera=ArtField<Camera>(game,"view");
            var board=ArtField<Transform>(game,"root");
            var observed=new VaultQuotaTurn {turn=game.Model.Turn};
            if(step?.powerPlan!=null || step?.playbackTracks?.Any(t=>t.step?.powerPlan!=null)==true)
                record.powerFrames++;
            foreach(var root in snapshot.pieces.Where(p=>p.family=="referencevault"&&p.IsAnchor))
            {
                int remaining=root.hp, color=root.color;
                if(step!=null)
                {
                    var contacts=step.damage.Where(d=>d.family=="referencevault"&&d.id==root.id &&
                        d.time<=game.VerificationPlaybackAge+.00001f).OrderBy(d=>d.time).ToArray();
                    foreach(var hit in contacts){remaining=hit.afterHP;color=hit.afterColor;}
                    if(contacts.Length>0)record.contactFrames++;
                }
                if(remaining<=0)continue;
                var vault=level.VaultAt(root.x,root.y);
                var center=ProjectFootprint(level,root,vault.width,vault.height,camera,board).center;
                var badge=badges.SingleOrDefault(r=>Vector2.Distance(r.position,center)<1);
                Require(badge,$"Missing level {record.level} quota at ({root.x},{root.y}) during {step?.kind}");
                badges.Remove(badge);
                var icon=badge.Find("Required tile").GetComponent<Image>();
                var count=badge.Find("Remaining tiles").GetComponent<Text>();
                var art=color==BoardModel.VoltColor?GameplayHUD.GoalSprite("volt"):"tile"+color;
                Require(count.isActiveAndEnabled && count.text==remaining.ToString() &&
                    icon.isActiveAndEnabled && icon.sprite==hud.assets.Get(art),
                    $"Incorrect level {record.level} icon or quota at ({root.x},{root.y}) on {step?.kind}, expected {art} × {remaining}");
                observed.locks.Add($"{root.x},{root.y} {art} × {remaining}");
            }
            Require(badges.Count==0,"A released vault still shows a quota");
            record.checkedFrames++;
            return observed;
        }

        static void CheckIndependentVaultContacts(Piece a,Piece b)
        {
            var step=new BoardStep();
            // The second owner's contacts deliberately occur out of insertion order.
            step.damage.Add(new Damage{id=b.id,family=b.family,afterHP=8,afterColor=5,time=.65f});
            step.damage.Add(new Damage{id=a.id,family=a.family,afterHP=0,afterColor=a.color,time=.4f});
            step.damage.Add(new Damage{id=b.id,family=b.family,afterHP=10,afterColor=5,time=.25f});
            step.damage.Add(new Damage{id=b.id,family=b.family,afterHP=9,afterColor=5,time=.25f});
            Require(SafePresentation416.VisibleAnchor(a,step,.38f)?.hp==a.hp &&
                SafePresentation416.VisibleAnchor(b,step,.24f)?.hp==b.hp,"Vault changed before its own contact");
            var phase=SafePresentation416.VisibleAnchor(b,step,.25f);
            Require(phase?.hp==9 && phase.color==5,"Equal-time vault contacts must retain model order");
            Require(SafePresentation416.VisibleAnchor(a,step,.4f)==null &&
                SafePresentation416.VisibleAnchor(b,step,.4f)?.hp==9 &&
                SafePresentation416.VisibleAnchor(b,step,.65f)?.hp==8,"One unlock hid another owner's active quota");
        }

        static IEnumerator VerifyDualVaultQuotaPlayback(GameplayScreen game)
        {
            var level=game.Model.Level;
            var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(ScreenshotFolder,$"Route{level.globalLevel}.json")));
            if(route.seed!=game.CurrentSeed)
            {
                game.Load(level.globalLevel-1,(uint)route.seed);
                do{yield return null;}while(!game.InitializationComplete||game.Busy);
            }
            var roots=game.Model.Pieces.Values.Where(p=>p.family=="referencevault"&&p.IsAnchor).Select(p=>p.Copy()).ToArray();
            Require(roots.Length==2,"Expected both authored vaults before replay");
            CheckIndependentVaultContacts(roots[0],roots[1]);
            CheckIndependentVaultContacts(roots[1],roots[0]);
            var hud=game.GetComponent<GameplayHUD>();
            var record=new VaultQuotaReplay{level=level.globalLevel,seed=route.seed};
            var state=VerifyVisibleQuotas(game,record);
            record.settled.Add(state);
            hud.ShowPause();
            yield return null;
            Require(hud.IsBlocking && VisibleVaultBadges(hud)==0,"Vault requirements must move behind the open modal");
            hud.Close(true);
            yield return null;
            Require(VerifyVisibleQuotas(game,record).locks.SequenceEqual(state.locks),"Closing the modal lost a vault requirement");
            game.DeferTerminalPresentation=true;
            game.playbackSpeed=36;
            bool phaseCaptured=false;
            try
            {
                foreach(var move in route.actions)
                {
                    captureDeadline=EditorApplication.timeSinceStartup + 115;
                    Require(game.ReviewReplayMove(move,out string reason),reason);
                    do {yield return null; state=VerifyVisibleQuotas(game,record);} while(game.Busy);
                    record.settled.Add(state);
                    if(!phaseCaptured && state.locks.Count==2 && roots.Any(initial=>
                        game.Model.At(initial.x,initial.y)?.color!=initial.color))
                    {
                        var photo=CapturePlate($"Level{level.globalLevel}-QuotaPhase.png");
                        while(photo.MoveNext())yield return photo.Current;
                        record.photographedPhaseTurn=state.turn;
                        phaseCaptured=true;
                    }
                    if(record.firstOpened==null && state.locks.Count==1)
                    {
                        var paid=roots.Single(p=>game.Model.At(p.x,p.y)?.id!=p.id);
                        var survivor=roots.Single(p=>p.id!=paid.id);
                        record.firstOpened=$"{paid.x},{paid.y}";
                        record.survivingAnchor=$"{survivor.x},{survivor.y}";
                        record.survivingTurn=state.turn;
                        var photo=CapturePlate($"Level{level.globalLevel}-SurvivingQuota.png");
                        while(photo.MoveNext())yield return photo.Current;
                        game.pendingCheckpoint=game.Model.Checkpoint();
                        game.Load(level.globalLevel-1,(uint)route.seed);
                        do{yield return null;}while(!game.InitializationComplete||game.Busy);
                        var restored=VerifyVisibleQuotas(game,record);
                        Require(restored.turn==state.turn && restored.locks.SequenceEqual(state.locks),
                            "Restoring the earned checkpoint lost the surviving requirement");
                        record.survivingCheckpointRestored=true;
                    }
                    if(state.locks.Count==0)break;
                }
                Require(phaseCaptured && state.locks.Count==0 && record.contactFrames>0,
                    "Expected a photographed phase change, timed quota updates and both completed releases");
                File.WriteAllText(Path.Combine(ScreenshotFolder,$"Level{level.globalLevel}-QuotaPlayback.json"),JsonUtility.ToJson(record,true));
                Debug.Log($"VAULT_QUOTA_PLAYBACK_OK {level.globalLevel} frames={record.checkedFrames} survivor={record.survivingAnchor}");
            }
            finally {game.playbackSpeed=1;game.DeferTerminalPresentation=false;}
        }
    }
}
#endif
