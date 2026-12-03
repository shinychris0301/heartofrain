#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] public sealed class VaultNoHit {
            public string fixture,sourceKind,clockConvention="whole_turn";public int seed,actionIndex,rawStepIndex,rootId,hp,color,matchedColor,phaseIndex;
            public float phasePrefix,sourceTrackStart,sourceLead,sourceHoldAt,sourceHoldFor,contactGlobal;
        }
        static readonly List<VaultNoHit> vaultNoHits=new List<VaultNoHit>();
        static LevelData ComponentLevel(LevelData source,string name,int matchColor){
            var level=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(source));level.name="Level55 component "+name;
            var other=level.activeColors.Where(c=>c!=matchColor).Take(2).ToArray();
            foreach(var tile in level.initialTiles)tile.color=other[(tile.x+tile.y)%2];
            foreach(var cell in new[]{new Cell{x=5,y=9},new Cell{x=7,y=9},new Cell{x=6,y=8}})level.initialTiles.Single(t=>t.x==cell.x&&t.y==cell.y).color=matchColor;
            level.initialTiles.Single(t=>t.x==6&&t.y==9).color=other[0];return level;
        }
        static void PlacePower(LevelData level,int x,int y,int kind){
            level.initialTiles=level.initialTiles.Where(t=>t.x!=x||t.y!=y).ToArray();
            var old=level.obstacles.SingleOrDefault(p=>p.x==x&&p.y==y);if(old!=null){Check(old.family=="egg","Component power can replace only an ordinary tile or egg outside the vault.");level.obstacles=level.obstacles.Where(p=>!ReferenceEquals(p,old)).ToArray();level.goals.Single(g=>g.family=="egg").count--;}
            level.initialPowerUps=level.initialPowerUps.Concat(new[]{new OpeningPowerCell{x=x,y=y,kind=kind}}).ToArray();
        }
        static BoardCheckpoint PhaseState(LevelData level,int color,int hp){
            var board=new BoardModel(level);board.ValidateCampaignOpening();var state=board.Checkpoint();
            foreach(var piece in state.board.pieces.Where(p=>p.family=="referencevault")){piece.color=color;piece.hp=hp;}
            BoardModel.FromCheckpoint(level,state).Validate();return state;
        }
        static Case RunComponent(LevelData level,string name,BoardCheckpoint state,ReplayMove move,out TurnResult turn,out List<BoardStep> queue){
            var board=state==null?new BoardModel(level):BoardModel.FromCheckpoint(level,state);Conservation(board);string checkpoint=JsonUtility.ToJson(board.Checkpoint());move.before=CampaignReplayRules.Fingerprint(board);
            turn=move.kind=="tap"?board.Tap(move.ax,move.ay):board.Swap(move.ax,move.ay,move.bx,move.by);Check(turn.accepted,"Component command rejected: "+name+": "+turn.reason);move.after=CampaignReplayRules.Fingerprint(board);
            string output=Path.Combine(NativeOutput,"ComponentTurns");Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,name+".json"),JsonUtility.ToJson(turn,true));
            queue=BoardPlayback.Build(turn.steps,level);Check(queue.Count>0,"Component compiler returned no phases.");Conservation(board);Restore(level,board);
            var data=new Case{name=name,component=true,seed=level.tileSeed,caseType="vault",definitionJson=JsonUtility.ToJson(level),initialCheckpointJson=checkpoint,initialCheckpointSHA256=TextHash(checkpoint),recordVideo=true,videoRole="vault_phase",
                route=new CampaignReplay{level=55,seed=level.tileSeed,budget=level.movesProposal,expectedStatus=board.Status,actions=new[]{move}}};data.definitionSHA256=TextHash(data.definitionJson);
            data.expectations.AddRange(Observe(turn,queue,0));RecordVault(turn,queue,level,name,level.tileSeed,0);RecordItems(data,turn,queue,0);components.cases.Add(data);modelReport.components++;return data;
        }
        static ReplayMove MatchSwap()=>new ReplayMove{kind="swap",ax=6,ay=8,bx=6,by=9};
        static void VaultPhaseComponent(LevelData source,string name,int color,int requiredColor){
            var level=ComponentLevel(source,name,color);int hp=color==requiredColor?1:10;var state=PhaseState(level,requiredColor,hp);
            RunComponent(level,name,state,MatchSwap(),out var turn,out var queue);var match=turn.steps.First(s=>s.kind=="match");var root=match.before.pieces.Single(p=>p.family=="referencevault"&&p.IsAnchor);var hits=match.damage.Where(d=>d.id==root.id).ToArray();
            if(color!=requiredColor){
                Check(hits.Length==0&&match.after.pieces.Where(p=>p.ownerId==root.id).All(p=>p.hp==hp&&p.color==requiredColor),"Wrong-color source match changed the vault.");
                var owner=SourceOwner(queue,match);float contact=match.removed.Where(r=>r.cause=="match").Min(r=>r.time);
                vaultNoHits.Add(new VaultNoHit{fixture=name,seed=level.tileSeed,rawStepIndex=turn.steps.IndexOf(match),rootId=root.id,hp=hp,color=requiredColor,matchedColor=color,sourceKind=match.kind,phaseIndex=owner.phase,phasePrefix=owner.prefix,sourceTrackStart=owner.prefix+owner.track.start,sourceLead=owner.track.lead,sourceHoldAt=owner.track.holdAt,sourceHoldFor=owner.track.holdFor,contactGlobal=owner.prefix+EventTime(owner.track,contact)});
            }else{
                Check(hits.Length==1&&hits[0].beforeHP==1&&hits[0].beforeColor==requiredColor,"One remaining quota requires one matching source credit.");
                int index=Array.FindIndex(level.referenceVault.phases,p=>p.color==requiredColor);var next=index+1<level.referenceVault.phases.Length?level.referenceVault.phases[index+1]:null;
                Check(next==null?hits[0].afterHP==0: hits[0].afterHP==next.count&&hits[0].afterColor==next.color,"Unused old-color tiles must not debit the next phase.");
            }
        }
        static void RevealPowerComponent(LevelData source,bool child){
            string name=child?"RevealFreshChildHitsActors":"RevealParentRetiredOwner";var level=ComponentLevel(source,name,2);
            if(child){PlacePower(level,5,9,5);PlacePower(level,5,5,4);level.initialTiles.Single(p=>p.x==5&&p.y==8).color=2;}
            else{PlacePower(level,7,5,4);level.obstacles=level.obstacles.Where(p=>p.x!=8||p.y!=5).ToArray();level.goals.Single(g=>g.family=="egg").count--;level.initialTiles=level.initialTiles.Concat(new[]{new GemCell{x=8,y=5,color=2}}).ToArray();}
            var state=PhaseState(level,2,1);var data=RunComponent(level,name,state,new ReplayMove{kind="tap",ax=child?5:7,ay=child?9:5},out var turn,out var queue);
            data.caseType="vault_reveal_power";data.videoRole="vault_reveal_with_power";
            var reveal=turn.steps.Single(s=>s.removed.Any(r=>r.cause=="safe_open"));var ids=reveal.created.Where(p=>p.family=="millcart").Select(p=>p.id).ToArray();
            Check(ids.Length==2&&reveal.kind=="power"&&!reveal.before.pieces.Any(p=>ids.Contains(p.id)),"Power reveal must create its two deferred actors inside the actual source step.");
            Check(!reveal.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+reveal.powerActivationId)&&!reveal.damage.Any(d=>ids.Contains(d.id)),"The immutable old shared-owner plan must not invent a hit on a newborn payload actor.");
            if(child){var fresh=turn.steps.Where(s=>s.kind=="power"&&s.before.pieces.Count(p=>ids.Contains(p.id))==2&&s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+s.powerActivationId)).FirstOrDefault();
                Check(fresh!=null&&fresh.before.pieces.Where(p=>ids.Contains(p.id)).All(p=>p.family=="millcart"),"A queued child needs a fresh revealed-actor source snapshot.");
                Check(fresh.obstacleContacts.Count(c=>c.activation=="turtle_trigger/"+fresh.powerActivationId&&fresh.before.pieces.Any(p=>ids.Contains(p.id)&&p.x==c.x&&p.y==c.y))==2,"The fresh queued child must directly hit both original payload actors once.");
                Check(data.expectations.Count(e=>ids.Contains(e.actorId)&&e.sourceId==fresh.powerActivationId)==2,"Fresh-child actor/source clocks must remain separate.");
            }
        }
        static void PostRevealBlocker(LevelData source,string name,string leftFamily,int leftHP,string rightFamily,int rightHP){
            var level=ComponentLevel(source,name,2);var extra=new[]{new ObstacleCell{x=5,y=4,family=leftFamily,hp=leftHP},new ObstacleCell{x=5,y=5,family=rightFamily,hp=rightHP}};
            foreach(var obstacle in extra){level.obstacles=level.obstacles.Where(p=>p.x!=obstacle.x||p.y!=obstacle.y).Concat(new[]{obstacle}).ToArray();level.goals.Single(g=>g.family=="egg").count--;var goal=level.goals.SingleOrDefault(g=>g.family==obstacle.family);if(goal==null)level.goals=level.goals.Concat(new[]{new Goal{family=obstacle.family,count=1}}).ToArray();else goal.count++;}
            var setup=BoardModel.FromCheckpoint(level,PhaseState(level,2,1));var setupTurn=setup.Swap(6,8,6,9);Check(setupTurn.accepted&&!setup.Pieces.Values.Any(p=>p.family=="referencevault"),"Post-reveal component setup must unlock through the real model.");
            var state=setup.Checkpoint();var pieces=state.board.pieces.ToList();var actors=pieces.Where(p=>p.family=="millcart").OrderBy(p=>p.x).ToArray();Check(actors.Length==2&&actors[0].x==1&&actors[0].y==5&&actors[1].x==3&&actors[1].y==5,"Setup must retain both original revealed actor cells.");
            var blockers=extra.Select(o=>pieces.Single(p=>p.family==o.family&&p.x==o.x&&p.y==o.y)).ToArray();
            for(int i=0;i<2;i++){
                int x=i*2;var coin=pieces.Single(p=>p.x==x&&p.y==5);Check(coin.family=="coin","Controlled blocker destination must be an original payload coin.");pieces.Remove(coin);state.board.goals.Single(g=>g.family=="coin").count--;
                int fromX=blockers[i].x,fromY=blockers[i].y;blockers[i].x=x;blockers[i].y=5;pieces.Add(new Piece{id=state.nextId++,x=fromX,y=fromY,family="gem",color=i==0?4:5});
            }
            foreach(var entry in new[]{new GemCell{x=1,y=6,color=1},new GemCell{x=1,y=7,color=2},new GemCell{x=1,y=8,color=1},new GemCell{x=2,y=7,color=1}}){var old=pieces.Single(p=>p.x==entry.x&&p.y==entry.y);Check(old.family=="egg","Controlled adjacency replaces an intact egg with a fixture ordinary tile.");pieces.Remove(old);state.board.goals.Single(g=>g.family=="egg").count--;pieces.Add(new Piece{id=state.nextId++,x=entry.x,y=entry.y,family="gem",color=entry.color});}
            state.board.pieces=pieces.ToArray();BoardModel.FromCheckpoint(level,state).Validate();string setupDir=Path.Combine(NativeOutput,"ComponentSetup");Directory.CreateDirectory(setupDir);File.WriteAllText(Path.Combine(setupDir,name+"_ActualReveal.json"),JsonUtility.ToJson(setupTurn,true));
            var data=RunComponent(level,name,state,new ReplayMove{kind="swap",ax=2,ay=7,bx=1,by=7},out var turn,out var queue);data.caseType="revealed_blocker";data.videoRole="revealed_turtle_blocker";
            var match=turn.steps.First(s=>s.kind=="match");var roll=turn.steps.First(s=>s.turtleRoll?.actorId==actors[0].id);var r=roll.turtleRoll;
            Check(r.sourceKind=="match"&&r.row==5&&r.direction==-1,"Revealed actor must use the actual adjacent source match/current row.");
            var e=data.expectations.Single(e=>e.actorId==r.actorId&&e.sourceId==r.sourceId);e.barrierFamily=leftFamily;e.barrierX=0;e.barrierY=5;e.barrierHpBefore=leftHP;e.barrierHpAfter=leftFamily=="case"?leftHP:leftHP-1;e.barrierContact=leftFamily!="case";
            var hits=roll.damage.Where(d=>d.id==blockers[0].id).ToArray();
            if(leftFamily=="case")Check(r.fromX==r.toX&&hits.Length==0&&roll.before.pieces.Single(p=>p.id==blockers[0].id).hp==roll.after.pieces.Single(p=>p.id==blockers[0].id).hp,"Power-only obstacle must block without shell strike/damage.");
            else if(leftHP>1)Check(r.fromX==r.toX&&hits.Length==1&&hits[0].beforeHP==leftHP&&hits[0].afterHP==leftHP-1,"Revealed HP3 crate must take one shell strike and stop its survivor.");
            else Check(r.toX==0&&hits.Length==1&&hits[0].afterHP==0&&roll.removed.Count(v=>v.piece.id==blockers[0].id)==1,"One-hit crate must retire once and let the same shell reach its cell.");
            Check(!roll.damage.Any(d=>d.id==actors[1].id)&&roll.before.pieces.Single(p=>p.id==actors[1].id).x==roll.after.pieces.Single(p=>p.id==actors[1].id).x,"Sibling may not be damaged or pushed by another actor's pass.");
        }
        static void RunComponents(LevelData level){
            vaultNoHits.Clear();VaultPhaseComponent(level,"VaultWrongColor",4,5);VaultPhaseComponent(level,"VaultBlueBoundary",5,5);VaultPhaseComponent(level,"VaultGreenBoundary",1,1);VaultPhaseComponent(level,"VaultFinalReveal",2,2);
            RevealPowerComponent(level,false);RevealPowerComponent(level,true);
            PostRevealBlocker(level,"RevealedPowerOnlyBlock","case",1,"case",1);PostRevealBlocker(level,"RevealedHP3Brake","crate",3,"crate",3);PostRevealBlocker(level,"RevealedHP1Continue","crate",1,"case",1);
            RunBornMatchComponent(level);
        }
    }
}
#endif
