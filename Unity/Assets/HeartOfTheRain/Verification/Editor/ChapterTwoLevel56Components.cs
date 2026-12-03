#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoLevel56Verification {
        [Serializable] sealed class ComponentControl {
            public string fixture,mode,parentNatural,family,activation,initialCheckpointSHA256;
            public int seed,parentActionIndex,rootId,beforeHP,afterHP,beforeCoverHP,afterCoverHP,sourceRawStepIndex=-1,rawDamageIndex=-1,contactedMembers;
        }
        [Serializable] sealed class NegativeControl {public string mutation,error;public bool rejected;}
        [Serializable] sealed class ComponentControls {
            public string status="RUNNING",scope="Focused normal-handler components use exact settled checkpoints from the qualified current natural routes, with the unchanged authored definition. No injected powers, inventory or alternate layout. Native floor-wave controls are separately labelled algorithm checks, not playable device cases.";
            public List<ComponentControl> targets=new List<ComponentControl>();public List<NegativeControl> negatives=new List<NegativeControl>();public int floorWaveChecks;
        }
        sealed class Selection {public string mode;public StageDamage[] damage;public StageSource source;}
        static ComponentControls componentControls;
        static IEnumerable<StageDamage[]> NaturalDamageGroups()=>stage.damageFacts.GroupBy(d=>stage.sources[d.sourceIndex].fixture+"/"+stage.sources[d.sourceIndex].actionIndex+"/"+d.rootId).Select(g=>g.ToArray());
        static Selection Select(string name,Func<StageDamage,StageDamage,bool> predicate){var matches=NaturalDamageGroups().Where(g=>predicate(g.First(),g.Last())).ToArray();Require(matches.Length>0,"Actual current natural routes must contain the requested component stage: "+name);var group=matches.First();return new Selection{mode=name,damage=group,source=stage.sources[group.First().sourceIndex]};}
        static List<Contact> Contacts56(LevelData level,BoardStep raw,string activation){
            var partner=raw.removed.Where(r=>r.cause=="source"&&r.piece.family=="power"&&(r.piece.x!=raw.powerPlan.originX||r.piece.y!=raw.powerPlan.originY)).Select(r=>r.piece.power).DefaultIfEmpty(-1).Single();
            var method=typeof(LivePowerPlan).GetMethod("Contacts",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(ReviewPlan),typeof(int),typeof(int),typeof(ISet<int>),typeof(int),typeof(string)},null);
            Require(method!=null,"Native full-event contact planner API is required for root-alias proof.");string root=activation.Split('/')[0];return (List<Contact>)method.Invoke(null,new object[]{raw.powerPlan,level.columns,level.rows,new HashSet<int>(level.activeCells.Select(c=>c.y*level.columns+c.x)),partner,root});
        }
        static Selection AliasSelection(LevelData level){
            foreach(var d in stage.damageFacts.Where(d=>d.family=="emerald"&&d.beforeHP>=2)){
                var s=stage.sources[d.sourceIndex];if(s.kind!="power"||s.powerKind!=21||d.activation.Contains("/"))continue;
                var turn=JsonUtility.FromJson<TurnResult>(File.ReadAllText(Path.Combine(Native56,"RawTurns",s.fixture+"_A"+s.actionIndex+".json")));var raw=turn.steps[s.rawStepIndex];var members=new HashSet<int>(raw.before.pieces.Where(p=>p.ownerId==d.rootId).Select(p=>p.y*level.columns+p.x));
                int contacts=Contacts56(level,raw,d.activation).Where(c=>c.activation==d.activation&&members.Contains(c.y*level.columns+c.x)).Select(c=>c.y*level.columns+c.x).Distinct().Count();
                if(contacts>=2)return new Selection{mode="SharedRootAlias",damage=new[]{d},source=s};
            }
            throw new InvalidOperationException("A real broad solo-power hit must contact multiple members of one Emerald root.");
        }
        static void Component56(LevelData level,Selection selection){
            var parent=currentCases.cases.Single(c=>c.name==selection.source.fixture);var board=new BoardModel(level,(uint)parent.seed);
            for(int i=0;i<selection.source.actionIndex;i++){string state=JsonUtility.ToJson(board.Checkpoint());board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(state));Require(CampaignReplayRules.Apply(board,parent.route.actions[i],out _,out string why),why);Require(CampaignReplayRules.Fingerprint(board)==parent.route.actions[i].after,"Component prefix must match the original qualified route.");}
            string checkpoint=JsonUtility.ToJson(board.Checkpoint());var rootBefore=board.Pieces.Values.Single(p=>p.id==selection.damage.First().rootId&&p.IsAnchor);var move=parent.route.actions[selection.source.actionIndex];int budget=board.Moves;
            var c=new CurrentCase{name="Component_"+selection.mode,caseType="stage_component",component=true,seed=parent.seed,definitionJson=File.ReadAllText(Draft(56)),definitionSHA256=Hash(Draft(56)),initialCheckpointJson=checkpoint,initialCheckpointSHA256=TextHash(checkpoint),videoRole=selection.mode};
            board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(checkpoint));Require(JsonUtility.ToJson(board.Checkpoint())==checkpoint&&CampaignReplayRules.Fingerprint(board)==move.before,"Component exact checkpoint/RNG/opening differs.");
            Require(CampaignReplayRules.Apply(board,move,out var turn,out string error),error);Require(CampaignReplayRules.Fingerprint(board)==move.after,"Component command must retain its original exact terminal.");board.Validate();string terminal=JsonUtility.ToJson(board.Checkpoint());
            var queue=BoardPlayback.Build(turn.steps,level);Require(queue.Count>0&&JsonUtility.ToJson(board.Checkpoint())==terminal,"Component preparation changed model/RNG.");
            c.route=new CampaignReplay{level=56,seed=parent.seed,budget=budget,expectedStatus=board.Status,actions=new[]{move}};var rootAfter=board.Pieces.Values.SingleOrDefault(p=>p.id==rootBefore.id);var target=new ComponentControl{fixture=c.name,mode=selection.mode,parentNatural=parent.name,seed=c.seed,parentActionIndex=selection.source.actionIndex,rootId=rootBefore.id,family=rootBefore.family,beforeHP=rootBefore.hp,beforeCoverHP=rootBefore.coverHP,afterHP=rootAfter?.hp??0,afterCoverHP=rootAfter?.coverHP??0,initialCheckpointSHA256=c.initialCheckpointSHA256};
            if(selection.mode=="SharedRootAlias"){
                var d=selection.damage.Single();var raw=turn.steps[selection.source.rawStepIndex];var members=new HashSet<int>(raw.before.pieces.Where(p=>p.ownerId==d.rootId).Select(p=>p.y*level.columns+p.x));
                int count=Contacts56(level,raw,d.activation).Where(p=>p.activation==d.activation&&members.Contains(p.y*level.columns+p.x)).Select(p=>p.y*level.columns+p.x).Distinct().Count();Require(count>=2&&raw.damage.Count(x=>x.id==d.rootId&&x.activation==d.activation)==1,"Two or more actual footprint contacts must cause exactly one change for the full activation/root.");target.contactedMembers=count;target.activation=d.activation;target.sourceRawStepIndex=selection.source.rawStepIndex;target.rawDamageIndex=raw.damage.FindIndex(x=>x.id==d.rootId&&x.activation==d.activation);
            }else{
                var first=selection.damage.First();var last=selection.damage.Last();Require(rootBefore.hp==first.beforeHP&&rootBefore.coverHP==first.beforeCoverHP&&(rootAfter?.hp??0)==last.afterHP&&(rootAfter?.coverHP??0)==last.afterCoverHP,"Focused before/final stage must be an actual positive isolated natural window.");
            }
            RecordStages(c,turn,queue,0);currentCases.cases.Add(c);componentControls.targets.Add(target);File.WriteAllText(Path.Combine(Native56,"ComponentTurns",c.name+"_A0.json"),JsonUtility.ToJson(turn,true));
            if(selection.mode=="CasingOuter"){
                var source=turn.steps.First(s=>s.damage.Any(d=>d.family=="emerald"&&d.beforeCoverHP==2));string original=JsonUtility.ToJson(source);
                for(int mode=0;mode<3;mode++){
                    var bad=JsonUtility.FromJson<BoardStep>(original);var damage=bad.damage.First(d=>d.family=="emerald"&&d.beforeCoverHP==2);string mutation=mode==0?"duplicate_full_activation_root":mode==1?"remove_two_casings_at_once":"divergent_member_final_hp";
                    if(mode==0)bad.damage.Add(JsonUtility.FromJson<Damage>(JsonUtility.ToJson(damage)));if(mode==1)damage.afterCoverHP=0;if(mode==2)bad.after.pieces.First(p=>p.ownerId==damage.id&&!p.IsAnchor).hp--;
                    bool rejected=false;string failure="";try{ValidateStageChain(bad);}catch(InvalidOperationException e){rejected=true;failure=e.Message;}Require(rejected,"Forged stage metadata must be rejected: "+mutation);componentControls.negatives.Add(new NegativeControl{mutation=mutation,rejected=rejected,error=failure});
                }
                Require(JsonUtility.ToJson(source)==original,"Negative controls must not mutate the valid source.");
            }
        }
        static void FloorControls56(LevelData level){
            var active=new HashSet<int>(level.activeCells.Select(c=>c.y*level.columns+c.x));int K(int x,int y)=>y*level.columns+x;
            void Check(bool yes,string why){Require(yes,why);componentControls.floorWaveChecks++;}
            var plan=new ReviewPlan{originX=3,originY=10,effects=new[]{new ReviewFx{atlas=9,clip="Flight",x=3,y=10,vx=14,start=1,duration=1},new ReviewFx{atlas=9,clip="Flight",x=3,y=10,vx=-14,start=1,duration=1}}};var step=new BoardStep{powerPlan=plan};var wave=new FloorWave409(step,Array.Empty<Contact>(),9,11,active,K(3,10),-1,false);
            var arrived=wave.Evaluate(k=>k==K(5,10)?0:float.PositiveInfinity);Check(arrived.Keys.OrderBy(x=>x).SequenceEqual(new[]{K(6,10),K(7,10)}),"A right ray picks up existing coverage without repainting already-passed or opposite-ray cells.");Check(wave.Evaluate(k=>k==K(5,10)?2:float.PositiveInfinity).Count==0,"Future coverage cannot seed a departed projectile.");
            var vertical=new FloorWave409(new BoardStep{powerPlan=new ReviewPlan{originX=7,originY=10,effects=new[]{new ReviewFx{atlas=10,clip="Flight",x=7,y=10,vy=-14,start=1,duration=1}}}},Array.Empty<Contact>(),9,11,active,K(7,10),-1,false);var across=vertical.Evaluate(k=>k==K(7,10)?0:float.PositiveInfinity);Check(across.Count==8&&across.Keys.All(active.Contains)&&!across.ContainsKey(K(7,9))&&!across.ContainsKey(K(7,8)),"Floor rays cross voids but never create inactive floor cells.");Check(Math.Abs(across[K(7,7)]-(1+3/14f))<.0002f,"A mask gap cannot compress the physical ray contact clock.");
            var beam=new FloorWave409(new BoardStep{powerPlan=new ReviewPlan{originX=0,originY=10,beams=new[]{new ReviewBeam{start=1.5f,travel=.2f,targetX=4,targetY=8}},tiles=new[]{new ReviewTile{x=4,y=8,hit=2}},effects=Array.Empty<ReviewFx>()}},Array.Empty<Contact>(),9,11,active,K(0,10),-1,false);Check(beam.Evaluate(k=>k==K(0,10)?1.4f:float.PositiveInfinity).ContainsKey(K(4,8)),"A covered emission carries floor to its exact target.");Check(beam.Evaluate(k=>k==K(0,10)?1.6f:float.PositiveInfinity).Count==0,"A clean emitted beam cannot pick up later origin coverage.");
        }
        public static void RunComponents(){
            int exit=1;componentControls=new ComponentControls();Directory.CreateDirectory(Path.Combine(Native56,"ComponentTurns"));
            try{
                currentReport=JsonUtility.FromJson<CurrentReport>(File.ReadAllText(Path.Combine(Native56,"Verification.json")));Require(currentReport.status=="PASS_LEVEL56_CURRENT_NATURAL_MODEL_AND_STAGE_SOURCES","Preserved passed current natural packet required before additive components.");
                currentCases=JsonUtility.FromJson<CurrentCases>(File.ReadAllText(Path.Combine(Native56,"Coverage.json")));stage=JsonUtility.FromJson<StagePacket>(File.ReadAllText(Path.Combine(Native56,"StageCoverage.json")));Require(currentCases.cases.Count==3&&stage.sources.Count==164&&stage.damageFacts.Count==336&&stage.floorFacts.Count==222,"Original current natural packet must remain complete and unreplaced.");var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(56)));
                var selected=new[]{Select("CasingOuter",(a,b)=>a.family=="emerald"&&a.beforeCoverHP==2&&b.afterCoverHP==1&&a.beforeHP==b.afterHP),Select("CasingInner",(a,b)=>a.family=="emerald"&&a.beforeCoverHP==1&&b.afterCoverHP==0&&a.beforeHP==b.afterHP),Select("BareShorten",(a,b)=>a.family=="emerald"&&a.beforeCoverHP==0&&a.beforeHP>1&&b.afterHP==a.beforeHP-1),Select("FinalUnit",(a,b)=>a.family=="emerald"&&a.beforeCoverHP==0&&a.beforeHP==1&&b.afterHP==0),Select("FlowerToGrass",(a,b)=>a.family=="violet"&&a.beforeHP==2&&b.afterHP==1),Select("GrassRetire",(a,b)=>a.family=="violet"&&a.beforeHP==1&&b.afterHP==0),AliasSelection(level)};
                foreach(var selection in selected)Component56(level,selection);FloorControls56(level);Require(componentControls.targets.Count==7&&componentControls.negatives.Count==3&&componentControls.floorWaveChecks==6,"All bounded positive/negative/casual floor controls must execute.");
                stage.declaredCases=currentCases.cases.Select(c=>c.name).ToArray();currentReport.emeraldDamageFacts=stage.damageFacts.Count(d=>d.family=="emerald");currentReport.violetDamageFacts=stage.damageFacts.Count(d=>d.family=="violet");currentReport.floorFacts=stage.floorFacts.Count;currentReport.status="PASS_LEVEL56_CURRENT_NATURALS_AND_FOCUSED_COMPONENTS";componentControls.status="PASS_LEVEL56_FOCUSED_COMPONENTS_AND_FLOOR_CONTROLS";exit=0;
            }catch(Exception error){if(currentReport==null)currentReport=new CurrentReport();currentReport.status="FAIL_LEVEL56_FOCUSED_COMPONENTS";currentReport.error=error.ToString();componentControls.status="FAIL_LEVEL56_FOCUSED_COMPONENTS";Debug.LogException(error);}
            File.WriteAllText(Path.Combine(Native56,"Verification.json"),JsonUtility.ToJson(currentReport,true));File.WriteAllText(Path.Combine(Native56,"ComponentControls.json"),JsonUtility.ToJson(componentControls,true));File.WriteAllText(Path.Combine(Native56,"ComponentScenarios.json"),JsonUtility.ToJson(new CurrentCases{definitionSHA256=currentReport.definitionSHA256,cases=(currentCases?.cases??new List<CurrentCase>()).Where(c=>c.component).ToList()},true));File.WriteAllText(Path.Combine(Native56,"StageCoverage.json"),JsonUtility.ToJson(stage,true));
            if(exit==0){var audit=JsonUtility.FromJson<FirstAction56>(File.ReadAllText(Path.Combine(Native56,"FirstActionAudit.json")));audit.nativeReportSHA256=Hash(Path.Combine(Native56,"Verification.json"));File.WriteAllText(Path.Combine(Native56,"FirstActionAudit.json"),JsonUtility.ToJson(audit,true));}
            Debug.Log(currentReport.status+" checks="+currentReport.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
