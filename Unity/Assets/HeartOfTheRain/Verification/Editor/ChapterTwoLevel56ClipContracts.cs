#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoLevel56Verification {
        [Serializable] sealed class ClipContractReport {
            public string status="RUNNING",error="",sourceManifestSHA256,definitionSHA256;
            public string scope="Native56 clipping-only regression against the same compiler with its56 reference opt-in disabled. Complete compiled queue signatures must match after normalizing only spawnTop. Actual approved51-55 routes and55 born/queued cases are replayed separately. This is not an actual GPU, GameplayScreen or Android result.";
            public int checks,cases,actions,compiledBirths,changedClipBirths,approvedChecks,approvedRoutes,approvedCommands,bornSourceRegressions,queuedSourceRegressions;
        }
        static string ClipSignature(IEnumerable<BoardStep> queue){
            var text=new StringBuilder();
            foreach(var s in queue)foreach(var t in CurrentTracks(s)){
                text.Append(Regex.Replace(JsonUtility.ToJson(t.step),"\"spawnTop\":[-+0-9.eE]+","\"spawnTop\":0"));
                foreach(float f in new[]{t.start,t.lead,t.holdAt,t.holdFor})text.Append(f.ToString("R",CultureInfo.InvariantCulture));
            }
            return TextHash(text.ToString());
        }
        public static void RunClipContracts(){
            string output=Path.Combine(Review,"ClipContracts");Directory.CreateDirectory(output);
            var report=new ClipContractReport{sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level056DeviceReview/SourceManifest.json")),definitionSHA256=Hash(Draft(56))};int exit=1;
            void Check(bool yes,string why){report.checks++;if(!yes)throw new InvalidOperationException(why);}
            try{
                Check(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 required.");
                var all=JsonUtility.FromJson<CurrentCases>(File.ReadAllText(Path.Combine(Native56,"Coverage.json"))).cases.Concat(JsonUtility.FromJson<CurrentCases>(File.ReadAllText(Path.Combine(Native56,"ComponentScenarios.json"))).cases).ToArray();
                foreach(var c in all){
                    var level=JsonUtility.FromJson<LevelData>(c.component?c.definitionJson:File.ReadAllText(Draft(56)));
                    var oldGeometry=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(level));oldGeometry.chapterTwoReferenceVersion=0;
                    var board=string.IsNullOrEmpty(c.initialCheckpointJson)?new BoardModel(level,(uint)c.seed):BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));
                    for(int action=0;action<c.route.actions.Length;action++){
                        Check(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].before,"Clip case before fingerprint differs.");
                        Check(CampaignReplayRules.Apply(board,c.route.actions[action],out var turn,out string why),why);
                        string raw=JsonUtility.ToJson(turn),state=JsonUtility.ToJson(board.Checkpoint());
                        var before=BoardPlayback.Build(turn.steps,oldGeometry);var after=BoardPlayback.Build(turn.steps,level);
                        Check(ClipSignature(before)==ClipSignature(after),"A compiled clock/path/source field other than spawnTop changed.");
                        Check(JsonUtility.ToJson(turn)==raw&&JsonUtility.ToJson(board.Checkpoint())==state,"Clipping compiler altered raw/model/checkpoint/RNG.");
                        foreach(var m in after.SelectMany(s=>CurrentTracks(s)).SelectMany(t=>t.step.motion).Where(m=>m.spawned&&m.clipSpawn)){
                            int top=level.activeCells.Where(p=>p.x==(int)m.fromX).Max(p=>p.y);
                            Check(m.spawnTop==top,"Newborn clip top must be its actual highest active source-column entry.");report.compiledBirths++;
                        }
                        var old=before.SelectMany(s=>CurrentTracks(s)).SelectMany(t=>t.step.motion).Where(m=>m.spawned&&m.clipSpawn).ToArray();
                        var current=after.SelectMany(s=>CurrentTracks(s)).SelectMany(t=>t.step.motion).Where(m=>m.spawned&&m.clipSpawn).ToArray();
                        Check(old.Length==current.Length,"Compiled newborn count changed.");
                        report.changedClipBirths+=old.Zip(current,(a,b)=>a.spawnTop!=b.spawnTop?1:0).Sum();
                        Check(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].after,"Clip case terminal fingerprint differs.");report.actions++;
                    }report.cases++;
                }
                Check(report.cases==all.Length&&report.changedClipBirths>0,"No actual clipping-only correction exercised.");
                baseline=new BaselineReport();
                string supplement=Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level55Review/QueuedMetadataSupplement/QueuedMetadata.json");var queued=JsonUtility.FromJson<QueuedPacket>(File.ReadAllText(supplement));
                foreach(int n in new[]{51,52,53,54,55}){var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(n)));foreach(var route in JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Routes(n))).runs)Replay(definition,route,true,queued);}
                string components=Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level55Review/Native/ComponentScenarios.json");var born=JsonUtility.FromJson<Cases>(File.ReadAllText(components)).cases.Single(c=>c.name=="RevealSameMatchActorContact");Replay(JsonUtility.FromJson<LevelData>(born.definitionJson),born.route,false,null,JsonUtility.FromJson<BoardCheckpoint>(born.initialCheckpointJson));
                report.approvedChecks=baseline.checks;report.approvedRoutes=baseline.approvedRoutes;report.approvedCommands=baseline.approvedCommands;report.bornSourceRegressions=baseline.bornSourceRegressions;report.queuedSourceRegressions=baseline.queuedSourceRegressions;
                // Doc 486: re-recorded approved51-55 routes total 100 commands (was 101).
                Check(report.approvedRoutes==15&&report.approvedCommands==100&&report.bornSourceRegressions==1&&report.queuedSourceRegressions==2,"Approved51-55 regression coverage incomplete.");
                report.status="PASS_LEVEL56_CLIP_ONLY_AND_APPROVED51_55";exit=0;
            }catch(Exception e){report.status="FAIL_LEVEL56_CLIP_ONLY_AND_APPROVED51_55";report.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
