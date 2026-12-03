using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HeartOfTheRain.App.Profile {
    // Local configured events only. No schedule, reward, purchase entitlement or
    // board bonus is enabled by adding this service. A UI supplies a separately
    // approved definition; a future online authority needs its own adapter.
    [Serializable] public sealed class CampaignEventTier {
        public string id; public int wins; public RewardGrant grant=new RewardGrant();
    }
    [Serializable] public sealed class CampaignEventDefinition {
        public string eventId,instanceId,configVersion;
        public int unlockClears;
        public long startsAt,endsAt,claimGraceSeconds;
        public CampaignEventTier[] tiers=new CampaignEventTier[0];
        public void Validate(){
            if(!CampaignEventModel.Id(eventId)||!CampaignEventModel.Id(instanceId)||!CampaignEventModel.Id(configVersion)||
               unlockClears<0||unlockClears>=CampaignProgression.MaxSupportedLevel||startsAt<0||endsAt<=startsAt||endsAt>CampaignEventModel.MaxTime||
               claimGraceSeconds<0||claimGraceSeconds>CampaignEventModel.MaxTime-endsAt||tiers==null||tiers.Length<1||tiers.Length>50)
                throw new InvalidOperationException("Invalid local event definition");
            var ids=new HashSet<string>();int previous=0;
            foreach(var tier in tiers){
                if(tier==null||!CampaignEventModel.Id(tier.id)||!ids.Add(tier.id)||tier.wins<=previous||tier.wins>CampaignProgression.MaxSupportedLevel-unlockClears||tier.grant==null)
                    throw new InvalidOperationException("Invalid local event tier");
                tier.grant.Validate();
                if(tier.grant.stars!=0||tier.grant.coins==0&&!tier.grant.starting.Any(n=>n>0)&&!tier.grant.tools.Any(n=>n>0))
                    throw new InvalidOperationException("Event rewards cannot change story stars or be empty");
                previous=tier.wins;
            }
        }
        public CampaignEventDefinition Copy()=>JsonUtility.FromJson<CampaignEventDefinition>(JsonUtility.ToJson(this));
    }
    [Serializable] public sealed class CampaignEventContribution {
        public string attemptId,timeBasis; public int level; public long observedAt;
    }
    [Serializable] public sealed class PendingCampaignEventContribution {
        public string attemptId,state; public int level; public long lastKnownBeforeWin;
    }
    [Serializable] public sealed class CampaignEventRun {
        public string commandId,definitionHash;
        public long joinedAt,lastObserved;
        public int joinedCompleted;
        public CampaignEventDefinition definition;
        public List<CampaignEventContribution> contributions=new List<CampaignEventContribution>();
        public List<PendingCampaignEventContribution> pendingContributions=new List<PendingCampaignEventContribution>();
        public List<string> claimedTiers=new List<string>();
    }
    public sealed class CampaignEventSnapshot {
        public string state="Unavailable";
        public bool localPractice=true,clockAvailable,canJoin,canClaim;
        public int completed,progress,target,pendingContributions;
        public long observedNow,remaining,claimRemaining;
        public CampaignEventRun run;
    }
    public static class CampaignEventModel {
        public const long MaxTime=253402300799L;
        public const string RewardSource="campaign-event-local";
        public static bool Id(string value)=>!string.IsNullOrEmpty(value)&&value.Length<=64&&
            value.All(c=>c>='a'&&c<='z'||c>='0'&&c<='9'||c=='.'||c=='_'||c=='-')&&
            (value[0]>='a'&&value[0]<='z'||value[0]>='0'&&value[0]<='9');
        public static string Key(string eventId,string instanceId,string tierId){
            if(!Id(eventId)||!Id(instanceId)||!Id(tierId))throw new ArgumentException("Invalid event receipt identity");
            return "campaign-event/"+eventId+"/"+instanceId+"/"+tierId;
        }
        internal static bool Same(CampaignEventRun run,string eventId,string instanceId)=>
            run.definition.eventId==eventId&&run.definition.instanceId==instanceId;
        internal static bool Complete(CampaignEventRun run)=>run.claimedTiers.Count==run.definition.tiers.Length;
        internal static string Hash(CampaignEventDefinition definition)=>ProfileJson.Hash(JsonUtility.ToJson(definition));
        internal static long Time(long value){if(value<0||value>MaxTime)throw new InvalidOperationException("Local event time unavailable");return value;}
        internal static long Observe(CampaignEventRun run,long now){run.lastObserved=Math.Max(run.lastObserved,Time(now));return run.lastObserved;}
        internal static long ClaimUntil(CampaignEventRun run)=>checked(run.definition.endsAt+run.definition.claimGraceSeconds);
        internal static bool Reached(CampaignEventRun run,CampaignEventTier tier)=>run.contributions.Count>=tier.wins;
        static bool FirstClearReceipt(PlayerProfile p,AttemptRecord attempt)=>attempt.state=="Won"&&attempt.firstClear&&
            attempt.level==attempt.completedBefore+1&&attempt.completedAfter==attempt.level&&attempt.completedAfter<=p.completed&&
            attempt.awardedCoins==attempt.coins&&attempt.awardedStars==attempt.stars;
        internal static bool HasOpenRun(PlayerProfile p)=>p.campaignEvents.Any(r=>!Complete(r)&&r.contributions.Count<r.definition.tiers.Last().wins&&r.lastObserved<r.definition.endsAt);
        internal static void ResolvePending(CampaignEventRun run,long now){
            if(now>=run.definition.endsAt){
                foreach(var pending in run.pendingContributions)pending.state="WindowUnknown";
                return;
            }
            // The win occurred after enrollment and before this new observation.
            // Both ends are inside the open window. This timestamp is explicitly
            // a reconciliation observation, never an invented win occurrence.
            foreach(var pending in run.pendingContributions){
                if(run.contributions.Count>=run.definition.tiers.Last().wins)break;
                run.contributions.Add(new CampaignEventContribution{attemptId=pending.attemptId,level=pending.level,observedAt=now,timeBasis="reconciled_open_window"});
            }
            run.pendingContributions.Clear();
        }
        internal static void RecordWin(PlayerProfile p,AttemptRecord attempt,long? now){
            if(!attempt.firstClear)return;
            foreach(var run in p.campaignEvents){
                if(Complete(run)||run.contributions.Count>=run.definition.tiers.Last().wins||run.lastObserved>=run.definition.endsAt)continue;
                if(!now.HasValue){
                    run.pendingContributions.Add(new PendingCampaignEventContribution{attemptId=attempt.id,level=attempt.level,lastKnownBeforeWin=run.lastObserved,state="AwaitingClock"});
                    continue;
                }
                long at=Observe(run,now.Value);ResolvePending(run,at);
                if(at>=run.definition.endsAt||attempt.level<=run.joinedCompleted)continue;
                if(run.contributions.Count>=run.definition.tiers.Last().wins)continue;
                if(run.contributions.Any(c=>c.attemptId==attempt.id))continue;
                run.contributions.Add(new CampaignEventContribution{attemptId=attempt.id,level=attempt.level,observedAt=at,timeBasis="settlement_observation"});
            }
        }
        public static void Validate(PlayerProfile p){
            // Version-1 saves before this optional journal have no event runs.
            if(p.campaignEvents==null)p.campaignEvents=new List<CampaignEventRun>();
            if(p.campaignEvents.Count>100000)throw new InvalidOperationException("Invalid event journal");
            var identities=new HashSet<string>();var commands=new HashSet<string>();
            var attempts=p.attempts.ToDictionary(a=>a.id);
            foreach(var run in p.campaignEvents){
                Guid parsed;
                if(run==null||run.definition==null||!Guid.TryParseExact(run.commandId,"N",out parsed)||!commands.Add(run.commandId))
                    throw new InvalidOperationException("Invalid event enrollment");
                run.definition.Validate();var rules=run.definition;
                if(!identities.Add(rules.eventId+"/"+rules.instanceId)||run.definitionHash!=Hash(rules)||
                   run.joinedAt<rules.startsAt||run.joinedAt>=rules.endsAt||run.lastObserved<run.joinedAt||run.lastObserved>MaxTime||
                   run.joinedCompleted<rules.unlockClears||run.joinedCompleted>p.completed||
                   rules.tiers.Last().wins>CampaignProgression.MaxSupportedLevel-run.joinedCompleted||run.contributions==null||run.pendingContributions==null||run.claimedTiers==null||
                   run.contributions.Count>rules.tiers.Last().wins||run.claimedTiers.Distinct().Count()!=run.claimedTiers.Count)
                    throw new InvalidOperationException("Invalid frozen event run");
                var contributionIds=new HashSet<string>();long previous=run.joinedAt;int expected=run.joinedCompleted;
                foreach(var contribution in run.contributions){
                    AttemptRecord attempt;
                    if(contribution==null||!contributionIds.Add(contribution.attemptId)||!attempts.TryGetValue(contribution.attemptId,out attempt)||
                       !FirstClearReceipt(p,attempt)||attempt.level!=contribution.level||contribution.level!=++expected||
                       contribution.observedAt<previous||contribution.observedAt>=rules.endsAt||contribution.observedAt>run.lastObserved||
                       contribution.timeBasis!="settlement_observation"&&contribution.timeBasis!="reconciled_open_window")
                        throw new InvalidOperationException("Invalid event contribution receipt");
                    previous=contribution.observedAt;
                }
                if(run.pendingContributions.Count>CampaignProgression.MaxSupportedLevel-run.joinedCompleted-run.contributions.Count)throw new InvalidOperationException("Invalid pending event journal");
                if(run.pendingContributions.Count>0&&(Complete(run)||run.contributions.Count>=rules.tiers.Last().wins))throw new InvalidOperationException("Completed event retains pending points");
                foreach(var pending in run.pendingContributions){
                    AttemptRecord attempt;
                    if(pending==null||!contributionIds.Add(pending.attemptId)||!attempts.TryGetValue(pending.attemptId,out attempt)||
                       !FirstClearReceipt(p,attempt)||attempt.level!=pending.level||pending.level!=++expected||
                       pending.lastKnownBeforeWin<run.joinedAt||pending.lastKnownBeforeWin>run.lastObserved||pending.lastKnownBeforeWin>=rules.endsAt||
                       pending.state!="AwaitingClock"&&pending.state!="WindowUnknown"||pending.state=="WindowUnknown"&&run.lastObserved<rules.endsAt)
                        throw new InvalidOperationException("Invalid pending event contribution");
                }
                foreach(var tier in rules.tiers){
                    var receipt=p.rewards.FirstOrDefault(r=>r.key==Key(rules.eventId,rules.instanceId,tier.id));
                    bool claimed=run.claimedTiers.Contains(tier.id);
                    if(claimed!=(receipt!=null)||claimed&&!Reached(run,tier)||receipt!=null&&
                       (receipt.source!=RewardSource||JsonUtility.ToJson(receipt.grant)!=JsonUtility.ToJson(tier.grant)))
                        throw new InvalidOperationException("Event claim receipt mismatch");
                }
                if(run.claimedTiers.Any(id=>!rules.tiers.Any(t=>t.id==id)))throw new InvalidOperationException("Unknown claimed event tier");
            }
            foreach(var receipt in p.rewards.Where(r=>r.source==RewardSource))
                if(!p.campaignEvents.Any(r=>r.definition.tiers.Any(t=>receipt.key==Key(r.definition.eventId,r.definition.instanceId,t.id))))
                    throw new InvalidOperationException("Orphan event reward receipt");
        }
    }
    public sealed class CampaignEventService {
        readonly ProfileService profile;readonly bool enabled;
        public CampaignEventService(ProfileService profile,bool enabled=false){this.profile=profile??throw new ArgumentNullException(nameof(profile));this.enabled=enabled;}
        public bool Enabled=>enabled;
        public CampaignEventSnapshot View(CampaignEventDefinition definition){
            if(!enabled)return new CampaignEventSnapshot();
            if(definition==null)throw new ArgumentNullException(nameof(definition));definition.Validate();
            var p=profile.Read();
            if(p.campaignEvents.Any(r=>CampaignEventModel.Same(r,definition.eventId,definition.instanceId)))
                return View(definition.eventId,definition.instanceId);
            long? captured=profile.TryCampaignEventTime();
            if(!captured.HasValue)return new CampaignEventSnapshot{state="TimeUnavailable",completed=p.completed,target=definition.tiers.Last().wins,remaining=-1,claimRemaining=-1};
            long now=captured.Value;
            string state=p.completed<definition.unlockClears?"Locked":definition.tiers.Last().wins>CampaignProgression.MaxSupportedLevel-p.completed?"Exhausted":
                now<definition.startsAt?"Scheduled":now>=definition.endsAt?"Expired":"Ready";
            return new CampaignEventSnapshot{state=state,clockAvailable=true,canJoin=state=="Ready"&&!p.attempts.Any(a=>a.state=="Started"||a.state=="Reserved"),completed=p.completed,
                target=definition.tiers.Last().wins,observedNow=now,remaining=Math.Max(0,definition.endsAt-now)};
        }
        public CampaignEventRun Join(CampaignEventDefinition definition,string commandId){
            if(!enabled)throw new InvalidOperationException("Local events are unavailable");
            if(definition==null)throw new ArgumentNullException(nameof(definition));definition.Validate();
            Guid parsed;if(!Guid.TryParseExact(commandId,"N",out parsed))throw new ArgumentException("Invalid event command");
            var frozen=definition.Copy();string hash=CampaignEventModel.Hash(frozen);long? observed=null;
            return profile.Change(p=>{
                var old=p.campaignEvents.FirstOrDefault(r=>CampaignEventModel.Same(r,frozen.eventId,frozen.instanceId));
                var command=p.campaignEvents.FirstOrDefault(r=>r.commandId==commandId);
                if(old!=null){if(old.definitionHash!=hash||command!=null&&command!=old)throw new InvalidOperationException("Event instance was redefined");return old;}
                if(command!=null)throw new InvalidOperationException("Event command was reused");
                long now=observed??(observed=profile.CampaignEventTime()).Value;
                if(p.attempts.Any(a=>a.state=="Started"||a.state=="Reserved")||p.completed<frozen.unlockClears||
                   frozen.tiers.Last().wins>CampaignProgression.MaxSupportedLevel-p.completed||now<frozen.startsAt||now>=frozen.endsAt)
                    throw new InvalidOperationException("Cannot join this local event");
                var run=new CampaignEventRun{commandId=commandId,definition=frozen.Copy(),definitionHash=hash,joinedAt=now,lastObserved=now,joinedCompleted=p.completed};
                p.campaignEvents.Add(run);return run;
            });
        }
        public CampaignEventSnapshot View(string eventId,string instanceId){
            if(!enabled)return new CampaignEventSnapshot();
            if(!CampaignEventModel.Id(eventId)||!CampaignEventModel.Id(instanceId))throw new ArgumentException("Invalid event identity");
            var current=profile.Read();var existing=current.campaignEvents.FirstOrDefault(r=>CampaignEventModel.Same(r,eventId,instanceId));
            if(existing==null)return new CampaignEventSnapshot{state="NotJoined",completed=current.completed};
            if(CampaignEventModel.Complete(existing))return Snapshot(current,existing,existing.lastObserved,false);
            long? observed=profile.TryCampaignEventTime();
            if(!observed.HasValue)return Snapshot(current,existing,existing.lastObserved,false);
            long effective=Math.Max(existing.lastObserved,observed.Value);
            if(effective==existing.lastObserved&&!existing.pendingContributions.Any(v=>v.state=="AwaitingClock"))
                return Snapshot(current,existing,effective,true);
            return profile.Change(p=>{
                var run=p.campaignEvents.FirstOrDefault(r=>CampaignEventModel.Same(r,eventId,instanceId));
                if(run==null)return new CampaignEventSnapshot{state="NotJoined",completed=p.completed};
                if(CampaignEventModel.Complete(run))return Snapshot(p,run,run.lastObserved,false);
                long now=CampaignEventModel.Observe(run,observed.Value);CampaignEventModel.ResolvePending(run,now);
                return Snapshot(p,run,now,true);
            });
        }
        static CampaignEventSnapshot Snapshot(PlayerProfile p,CampaignEventRun run,long now,bool clock){
            bool complete=CampaignEventModel.Complete(run);
            bool ready=run.definition.tiers.Any(t=>CampaignEventModel.Reached(run,t)&&!run.claimedTiers.Contains(t.id));
            long until=CampaignEventModel.ClaimUntil(run);
            return new CampaignEventSnapshot{state=complete?"Completed":run.pendingContributions.Any(v=>v.state=="WindowUnknown")?"NeedsReconciliation":
                !clock?(run.pendingContributions.Count>0?"AwaitingTime":"TimeUnavailable"):now>=until?"Expired":now>=run.definition.endsAt?"Finished":ready?"Ready":"Active",
                completed=p.completed,progress=run.contributions.Count,target=run.definition.tiers.Last().wins,
                clockAvailable=clock,pendingContributions=run.pendingContributions.Count,
                observedNow=now,remaining=complete?0:clock?Math.Max(0,run.definition.endsAt-now):-1,claimRemaining=complete?0:clock?Math.Max(0,until-now):-1,
                canClaim=clock&&ready&&now<until,run=JsonUtility.FromJson<CampaignEventRun>(JsonUtility.ToJson(run))};
        }
        // Display-only countdown. Polling it never commits a profile revision.
        // Call View when opening/refreshing the panel and at lifecycle boundaries
        // so model-owned expiry/watermark and pending reconciliation are durable.
        public long Remaining(CampaignEventSnapshot snapshot){
            if(snapshot==null)throw new ArgumentNullException(nameof(snapshot));
            if(!enabled||snapshot.run==null||CampaignEventModel.Complete(snapshot.run))return 0;
            long? now=profile.TryCampaignEventTime();
            return now.HasValue?Math.Max(0,snapshot.run.definition.endsAt-Math.Max(snapshot.observedNow,now.Value)):-1;
        }
        sealed class ClaimOutcome {public RewardGrant grant;public bool rejected;}
        public RewardGrant Claim(string eventId,string instanceId,string tierId){
            if(!enabled)throw new InvalidOperationException("Local events are unavailable");
            string key=CampaignEventModel.Key(eventId,instanceId,tierId);long? observed=null;
            var outcome=profile.Change(p=>{
                var run=p.campaignEvents.FirstOrDefault(r=>CampaignEventModel.Same(r,eventId,instanceId));
                if(run==null)throw new InvalidOperationException("Unknown event instance");
                var tier=run.definition.tiers.FirstOrDefault(t=>t.id==tierId);if(tier==null)throw new InvalidOperationException("Unknown event tier");
                // A committed receipt stays final even after expiry or clock failure.
                if(run.claimedTiers.Contains(tierId))return new ClaimOutcome();
                long now=observed??(observed=profile.CampaignEventTime()).Value;now=CampaignEventModel.Observe(run,now);
                CampaignEventModel.ResolvePending(run,now);
                // A rejected claim still observed time. Commit that watermark and
                // pending-window decision before reporting the expected denial;
                // otherwise clock rollback could reopen this expired instance.
                if(now>=CampaignEventModel.ClaimUntil(run)||!CampaignEventModel.Reached(run,tier))return new ClaimOutcome{rejected=true};
                ProfileService.ApplyGrant(p,key,CampaignEventModel.RewardSource,tier.grant);run.claimedTiers.Add(tierId);return new ClaimOutcome{grant=tier.grant.Copy()};
            });
            if(outcome.rejected)throw new InvalidOperationException("Event reward is not claimable");
            return outcome.grant;
        }
    }
}
