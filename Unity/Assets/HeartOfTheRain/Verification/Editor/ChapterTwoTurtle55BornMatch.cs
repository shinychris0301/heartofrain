#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] sealed class BornMatchReport55 {
            public string status="RUNNING",error="",sourceManifestSHA256,definitionJson,initialCheckpointJson,sourceId;
            public int checks,sourceRawStepIndex,actorId;public float sourceContactTime;
            public bool actorAbsentBefore,actorCreatedInSource,validModelCommand,compiled;
            public TurnResult turn;
            public string scope="Actual native model and live compiler reproduction of a payload actor contacted by a later gem in its own reveal match. Controlled component only; no authored-layout or actual-renderer claim.";
        }
        public static void RunBornMatchRepro(){
            string output=Environment.GetEnvironmentVariable("HOTR_TURTLE55_BIRTH_OUTPUT")??Path.Combine(ReviewRoot,"BornMatchBefore");Directory.CreateDirectory(output);int code=1;
            var report=new BornMatchReport55{sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level055DeviceReview/SourceManifest.json"))};modelReport=new ModelReport();
            try{
                var source=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(55)));var level=ComponentLevel(source,"RevealSameMatchActorContact",2);
                foreach(var tile in new[]{new GemCell{x=1,y=6,color=2},new GemCell{x=2,y=6,color=1},new GemCell{x=3,y=6,color=2},new GemCell{x=2,y=7,color=2}}){
                    var egg=level.obstacles.Single(p=>p.x==tile.x&&p.y==tile.y&&p.family=="egg");level.obstacles=level.obstacles.Where(p=>!ReferenceEquals(p,egg)).ToArray();level.goals.Single(g=>g.family=="egg").count--;level.initialTiles=level.initialTiles.Concat(new[]{tile}).ToArray();
                }
                var checkpoint=PhaseState(level,2,1);report.definitionJson=JsonUtility.ToJson(level);report.initialCheckpointJson=JsonUtility.ToJson(checkpoint);
                var board=BoardModel.FromCheckpoint(level,checkpoint);int moves=board.Moves,turn=board.Turn;report.turn=board.Swap(2,7,2,6);
                report.validModelCommand=report.turn.accepted&&board.Moves==moves-1&&board.Turn==turn+1&&board.Status!="Resolution limit";Check(report.validModelCommand,"Controlled birth-contact model command must be valid and spend once.");board.Validate();
                File.WriteAllText(Path.Combine(output,"RawTurn.json"),JsonUtility.ToJson(report.turn,true));
                var raw=report.turn.steps.First(s=>s.kind=="match"&&s.removed.Any(r=>r.cause=="safe_open"));var actor=raw.created.Single(p=>p.family=="millcart"&&p.x==3&&p.y==5);
                var roll=report.turn.steps.FirstOrDefault(s=>s.turtleRoll!=null&&s.turtleRoll.actorId==actor.id);
                Check(roll!=null,"A later matched gem must produce the actual newborn actor contact before this reproduction tests compilation.");
                report.sourceRawStepIndex=report.turn.steps.IndexOf(raw);report.actorId=actor.id;report.sourceId=roll.turtleRoll.sourceId;
                var contact=raw.obstacleContacts.Single(c=>c.x==actor.x&&c.y==actor.y&&c.activation=="turtle_trigger/"+report.sourceId);report.sourceContactTime=contact.time;
                report.actorAbsentBefore=!raw.before.pieces.Any(p=>p.id==actor.id);report.actorCreatedInSource=raw.created.Count(p=>p.id==actor.id&&p.family=="millcart")==1;
                Check(report.actorAbsentBefore&&report.actorCreatedInSource,"This candidate must genuinely create the contacted actor in the same raw source.");
                var queue=BoardPlayback.Build(report.turn.steps,level);Check(queue.Count>0,"The valid birth-contact command must compile.");report.compiled=true;report.status="PASS_LEVEL55_CREATED_MATCH_SOURCE_ACTOR_COMPILES";code=0;
            }catch(Exception error){report.status="FAIL_LEVEL55_CREATED_MATCH_SOURCE_ACTOR_COMPILATION";report.error=error.ToString();Debug.LogException(error);}
            report.checks=modelReport.checks;File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status);EditorApplication.Exit(code);
        }
        [Serializable] sealed class BornNegative55 {public string mutation,error;public bool rejected;}
        [Serializable] sealed class BornNegatives55 {public string scope="Actual native compiler rejection of copied same-source birth metadata; the original valid model turn remains unchanged.";public List<BornNegative55> cases=new List<BornNegative55>();}
        static BoardStep CopyBornSource55(BoardStep source){
            var copy=(BoardStep)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(source,null);
            copy.created=source.created.Select(p=>p.Copy()).ToList();copy.removed=source.removed.Select(r=>new Removed{piece=r.piece.Copy(),time=r.time,cause=r.cause}).ToList();
            copy.obstacleContacts=source.obstacleContacts.Select(c=>new Contact{x=c.x,y=c.y,time=c.time,activation=c.activation,color=c.color,adjacentColorClear=c.adjacentColorClear}).ToList();return copy;
        }
        static void BornNegatives(LevelData level,TurnResult turn,Expectation expected){
            var raw=turn.steps.Single(s=>s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+expected.sourceId)&&s.created.Any(p=>p.id==expected.actorId));int rawIndex=turn.steps.IndexOf(raw);
            var report=new BornNegatives55();string original=TextHash(JsonUtility.ToJson(turn));
            foreach(string mutation in new[]{"wrong_created_actor_id","contact_before_reveal","missing_same_source_safe_open"}){
                var copy=CopyBornSource55(raw);if(mutation=="wrong_created_actor_id")copy.created[expected.sourceActorCreatedIndex].id+=1000000;
                if(mutation=="contact_before_reveal")copy.obstacleContacts.Single(c=>c.activation=="turtle_trigger/"+expected.sourceId).time=expected.sourceActorCreationTime-.01f;
                if(mutation=="missing_same_source_safe_open")copy.removed.RemoveAt(expected.sourceVaultRemovalIndex);
                var steps=turn.steps.ToList();steps[rawIndex]=copy;var row=new BornNegative55{mutation=mutation};
                try{BoardPlayback.Build(steps,level);}catch(InvalidOperationException error){row.rejected=true;row.error=error.Message;}
                Check(row.rejected,"Copied invalid born-source metadata was accepted: "+mutation);report.cases.Add(row);
            }
            Check(TextHash(JsonUtility.ToJson(turn))==original,"Copied negative cases changed the original valid turn.");File.WriteAllText(Path.Combine(NativeOutput,"BornSourceNegatives.json"),JsonUtility.ToJson(report,true));
        }
        static void RunBornMatchComponent(LevelData source){
            var proof=JsonUtility.FromJson<BornMatchReport55>(File.ReadAllText(Path.Combine(ReviewRoot,"BornMatchAfter/Verification.json")));Check(proof.compiled&&proof.actorAbsentBefore&&proof.actorCreatedInSource,"The isolated actual native born-source proof must pass first.");
            var level=JsonUtility.FromJson<LevelData>(proof.definitionJson);Check(level.globalLevel==55&&level.turtleRollVersion==1,"Born-source component must retain the reviewed55 scope.");
            var state=JsonUtility.FromJson<BoardCheckpoint>(proof.initialCheckpointJson);var data=RunComponent(level,"RevealSameMatchActorContact",state,new ReplayMove{kind="swap",ax=2,ay=7,bx=2,by=6},out var turn,out var queue);
            data.caseType="same_match_vault_created";data.videoRole="same_match_vault_birth";var expected=data.expectations.Single(e=>e.actorId==proof.actorId&&e.sourceId==proof.sourceId);
            Check(expected.sourceActorScope=="same_match_vault_created"&&expected.sourceActorCreatedIndex>=0&&expected.sourceVaultRootId>0&&expected.sourceVaultRemovalIndex>=0&&expected.sourceActorCreationTime==proof.sourceContactTime,"Newborn source must export its independent same-source ordinal/root/clock proof.");
            BornNegatives(level,turn,expected);
        }
    }
}
#endif
