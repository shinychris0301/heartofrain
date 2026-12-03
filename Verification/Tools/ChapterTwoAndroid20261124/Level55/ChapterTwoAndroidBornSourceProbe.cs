#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using UnityEngine;
using HeartOfTheRain.M46;
namespace HeartOfTheRain.Verification {
    public sealed partial class ChapterTwoAndroidProbe {
        public static bool TurtleSourceContactMatches(BoardStep source,Contact contact,TurtleExpectation e) {
            if(contact.activation!="turtle_trigger/"+e.sourceId)return false;
            if(e.sourceActorScope=="before")return source.before.pieces.Any(p=>p.id==e.actorId&&p.family=="millcart"&&p.x==contact.x&&p.y==contact.y);
            if(e.sourceActorScope!="same_match_vault_created"||e.sourceActorCreatedIndex<0||e.sourceActorCreatedIndex>=source.created.Count)return false;
            var p=source.created[e.sourceActorCreatedIndex];return p.id==e.actorId&&p.family=="millcart"&&p.x==contact.x&&p.y==contact.y;
        }
        public static int ValidateCreatedSourceNegativeCases(LevelData level,BoardStep source,TurtleExpectation e,Action<bool,string> check) {
            check(e.sourceActorScope=="same_match_vault_created","Created-source controls need their positive native source witness.");
            var contact=source.obstacleContacts.Single(c=>TurtleSourceContactMatches(source,c,e));ValidateTurtleSourceActor(level,source,contact,e,check);int count=0;
            void Strict(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
            for(int mode=0;mode<9;mode++) {
                var bad=JsonUtility.FromJson<BoardStep>(JsonUtility.ToJson(source));var metadata=JsonUtility.FromJson<TurtleExpectation>(JsonUtility.ToJson(e));var hit=JsonUtility.FromJson<Contact>(JsonUtility.ToJson(contact));var definition=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(level));
                if(mode==0)bad.created[metadata.sourceActorCreatedIndex].hp=2;
                if(mode==1)bad.removed[metadata.sourceVaultRemovalIndex].cause="match";
                if(mode==2)bad.created[metadata.sourceActorCreatedIndex].x++;
                if(mode==3)bad.before.pieces=bad.before.pieces.Concat(new[]{bad.created[metadata.sourceActorCreatedIndex].Copy()}).ToArray();
                if(mode==4)bad.after.pieces=bad.after.pieces.Concat(new[]{bad.before.pieces.First(p=>p.family=="referencevault"&&p.ownerId==metadata.sourceVaultRootId).Copy()}).ToArray();
                if(mode==5)hit.time=metadata.sourceActorCreationTime-.1f;
                if(mode==6){bad.kind="power";metadata.sourceKind="power";}
                if(mode==7)definition.globalLevel=54;
                if(mode==8){var members=bad.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==metadata.sourceVaultRootId).ToArray();members[1].x=members[0].x;members[1].y=members[0].y;}
                bool rejected=false;try{ValidateTurtleSourceActor(definition,bad,hit,metadata,Strict);}catch(InvalidOperationException){rejected=true;}
                check(rejected,"Forged created-source HP/retirement/cell/freshness/old-ID/time/power/legacy/footprint-shape scope passed.");count++;
            }
            return count;
        }
        public static Piece ValidateTurtleSourceActor(LevelData level,BoardStep source,Contact contact,TurtleExpectation e,Action<bool,string> check) {
            check(source.kind==e.sourceKind&&contact.activation=="turtle_trigger/"+e.sourceId,"Actor proof must belong to its actual full contact source.");
            var before=source.before.pieces.SingleOrDefault(p=>p.id==e.actorId&&p.family=="millcart"&&p.x==contact.x&&p.y==contact.y);
            if(e.sourceActorScope=="before") {
                check(before!=null&&e.sourceActorCreatedIndex==-1&&e.sourceVaultRootId==0&&e.sourceVaultRemovalIndex==-1&&Math.Abs(e.sourceActorCreationTime)<.0002f,"Declared before-snapshot source actor/provenance differs.");return before;
            }
            check(level!=null&&level.globalLevel==55&&level.chapterTwoReferenceVersion==1&&level.turtleRollVersion==1&&source.kind=="match"&&e.sourceActorScope=="same_match_vault_created"&&before==null&&!source.before.pieces.Any(p=>p.id==e.actorId),"Created actor proof is restricted to the reviewed55 same-MATCH reveal, never a power/live/after lookup.");
            check(e.sourceActorCreatedIndex>=0&&e.sourceActorCreatedIndex<source.created.Count,"Created actor ordinal is absent.");var actor=source.created[e.sourceActorCreatedIndex];
            check(actor.id==e.actorId&&actor.family=="millcart"&&actor.hp==1&&actor.ownerId==0&&actor.x==contact.x&&actor.y==contact.y&&source.created.Count(p=>p.id==e.actorId)==1,"Created actor identity/HP/ownership/contact cell is not unique.");
            var root=source.before.pieces.SingleOrDefault(p=>p.id==e.sourceVaultRootId&&p.IsAnchor&&p.family=="referencevault");
            check(root!=null,"Created actor must belong to a real same-source before-vault root.");var members=source.before.pieces.Where(p=>p.family=="referencevault"&&p.ownerId==root.id).ToArray();
            check(members.Length==30&&members.Select(p=>p.id).Distinct().Count()==30&&members.Select(p=>p.x+","+p.y).Distinct().Count()==30&&members.All(p=>p.x>=root.x&&p.x<root.x+5&&p.y>=root.y&&p.y<root.y+6&&p.hp==root.hp&&p.color==root.color)&&members.Count(p=>p.IsAnchor)==1&&members.Any(p=>p.x==actor.x&&p.y==actor.y)&&!source.after.pieces.Any(p=>members.Any(m=>m.id==p.id)),"Same source must retire the complete unique5x6 shared-HP/color footprint and all30 old IDs; actor position comes only from created, not after.");
            check(e.sourceVaultRemovalIndex>=0&&e.sourceVaultRemovalIndex<source.removed.Count,"Same-source root retirement ordinal is absent.");var retired=source.removed[e.sourceVaultRemovalIndex];
            check(retired.piece.id==root.id&&retired.piece.family=="referencevault"&&retired.cause=="safe_open"&&Math.Abs(retired.time-e.sourceActorCreationTime)<.0002f&&retired.time<=contact.time+.0002f&&source.removed.Count(r=>r.piece.id==root.id&&r.cause=="safe_open")==1,"Created actor contact precedes or lacks its exact same-source Safe retirement.");
            return actor;
        }
    }
}
#endif
