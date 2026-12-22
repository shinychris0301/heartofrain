#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string HingedVaultReplay = "HOTR_VAULT_REPLAY55";

        [InitializeOnLoadMethod]
        static void ResumeHingedVaultReview()
        {
            if (SessionState.GetBool(CaptureKey, false) && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(HingedVaultReplay)))
                capture = CaptureHingedVaultMotion();
        }

        public static void CheckHingedVaultMotion()
        {
            Require(File.Exists(Environment.GetEnvironmentVariable(HingedVaultReplay)), "Provide the recorded level 55 replay.");
            capture = CaptureHingedVaultMotion();
            CaptureOpenings();
        }

        [Serializable] sealed class HingedVaultEvidence
        {
            public int level, seed, releaseMove, foldSamples, createdCoins, createdCrates, createdCarts;
            public float markedAge, leftWidthRatio, rightWidthRatio, maxPivotDrift, firstHiddenAge;
        }

        static int VisibleVaultBadges(GameplayHUD hud) => hud.GetComponentsInChildren<RectTransform>()
            .Count(node => node.name == "Safe centered active color lock" || node.name == "Safe color counter" ||
                node.name == "Second vault counter");

        static IEnumerator CaptureHingedVaultMotion()
        {
            Application.runInBackground = true;
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight) yield return null;
            var assets = ChapterThreeAssets();
            var level = JsonUtility.FromJson<LevelData>(assets.gameplay.boards.levels[54].text);
            var source = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Environment.GetEnvironmentVariable(HingedVaultReplay)));
            var route = source.runs.Single(run => run.level == 55 && run.seed == level.tileSeed);
            var probe = new BoardModel(level,(uint)route.seed);
            var game = new GameObject("Level 55 hinged vault motion review").AddComponent<GameplayScreen>();
            game.uiAssets = assets.gameplay; game.initialLevel = 55; game.showLevelIntro = false;
            game.HintsEnabled = false; game.ReviewInputBlocked = true; game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy) yield return null;
            Require(game.Model.Level.id == level.id && game.Model.Turn == 0, "Opening level 55");
            var safe = ArtField<SafeVisual416>(game,"safeVisual");
            var hud = game.GetComponent<GameplayHUD>();
            var meshes = ArtField<Transform>(game,"root").GetComponentsInChildren<MeshFilter>();
            var frame = meshes.Single(m => m.name=="Fixed safe frame").sharedMesh;
            var left = meshes.Single(m => m.name=="Left safe door").sharedMesh;
            var right = meshes.Single(m => m.name=="Right safe door").sharedMesh;
            var closedFrame = frame.vertices;
            var closedLeft = left.bounds; var closedRight = right.bounds;
            Require(safe.Visible && hud.SafeLocks416.Visible && VisibleVaultBadges(hud)==1, "Exactly one locked vault counter");
            var closed = CapturePlate("Level055-Closed.png");
            while (closed.MoveNext()) yield return closed.Current;
            var record = new HingedVaultEvidence { level=55, seed=route.seed };
            foreach (var m in route.actions)
            {
                captureDeadline = EditorApplication.timeSinceStartup + 120;
                var before = CampaignReplayRules.Fingerprint(probe);
                var turn = m.kind=="tap" ? probe.Tap(m.ax,m.ay) : probe.Swap(m.ax,m.ay,m.bx,m.by);
                Require(turn.accepted, "Recorded level 55 gesture was rejected on the current board");
                var reveal = turn.steps.SingleOrDefault(s=>s.removed.Any(r=>r.cause=="safe_open"));
                var replay = new ReplayMove { kind=m.kind, ax=m.ax, ay=m.ay, bx=m.bx, by=m.by,
                    before=before, after=CampaignReplayRules.Fingerprint(probe) };
                game.playbackSpeed = reveal==null ? 36 : 1;
                Require(game.ReviewReplayMove(replay,out var error),error);
                if (reveal==null)
                {
                    do {yield return null;} while (game.Busy);
                    continue;
                }
                record.releaseMove=probe.Turn;
                record.createdCoins=reveal.created.Count(p=>p.family=="coin");
                record.createdCrates=reveal.created.Count(p=>p.family=="crate");
                record.createdCarts=reveal.created.Count(p=>p.family=="millcart");
                Require(record.createdCoins==18 && record.createdCrates==10 && record.createdCarts==2,
                    "One paid color lock opens the authored thirty-cell payload");
                float leftPivot=0, rightPivot=0, openingClock=-1;
                bool captured=false;
                do
                {
                    yield return null;
                    float clock=ArtField<float>(game,"clock");
                    if (safe.Opening && openingClock<0) openingClock=clock-safe.OpeningAge;
                    if (!safe.Visible && openingClock>=0 && record.firstHiddenAge==0)
                        record.firstHiddenAge=clock-openingClock;
                    if (!safe.Opening || safe.OpeningAge<.075f || safe.OpeningAge>.46f) continue;
                    Require(closedFrame.SequenceEqual(frame.vertices),"The frame and its painted hinges must stay fixed");
                    Require(!hud.SafeLocks416.Visible && VisibleVaultBadges(hud)==0,"The paid lock must leave during the fold");
                    float l=left.bounds.size.x/closedLeft.size.x, r=right.bounds.size.x/closedRight.size.x;
                    Require(l<1 && l>0 && Mathf.Abs(l-r)<.001f && Mathf.Abs(closedLeft.size.y-left.bounds.size.y)<.001f &&
                        Mathf.Abs(closedRight.size.y-right.bounds.size.y)<.001f,"The two leaves must fold inward without height changes");
                    float lp=(left.bounds.center.x-l*closedLeft.center.x)/(1-l);
                    float rp=(right.bounds.center.x-r*closedRight.center.x)/(1-r);
                    if (record.foldSamples==0) {leftPivot=lp; rightPivot=rp;}
                    record.maxPivotDrift=Mathf.Max(record.maxPivotDrift,Mathf.Abs(lp-leftPivot),Mathf.Abs(rp-rightPivot));
                    Require(lp<closedLeft.center.x && rp>closedRight.center.x && record.maxPivotDrift<.002f,"Door pivot drift");
                    record.foldSamples++;
                    if (!captured && safe.OpeningAge>=.20f)
                    {
                        captured=true; record.markedAge=safe.OpeningAge; record.leftWidthRatio=l; record.rightWidthRatio=r;
                        var folding=CapturePlate("Level055-Folding.png");
                        while (folding.MoveNext()) yield return folding.Current;
                    }
                } while (game.Busy || safe.Opening);
                Require(captured && record.foldSamples>=2 && !safe.Visible && VisibleVaultBadges(hud)==0,
                    "A complete fold must leave the revealed cells and no vault counter");
                Require(record.firstHiddenAge>=SafeVisual416.OpenSeconds-.002f &&
                    record.firstHiddenAge<SafeVisual416.OpenSeconds+.12f,"The frame must disappear on the release timeline");
                var after=CapturePlate("Level055-Revealed.png");
                while (after.MoveNext()) yield return after.Current;
                File.WriteAllText(Path.Combine(ScreenshotFolder,"HingedVault55.json"),JsonUtility.ToJson(record,true));
                Debug.Log($"HINGED_VAULT_OK 55 natural move {record.releaseMove}, {record.foldSamples} mid-fold samples");
                yield break;
            }
            throw new InvalidOperationException("The level 55 route never opened its reference vault");
        }
    }
}
#endif
