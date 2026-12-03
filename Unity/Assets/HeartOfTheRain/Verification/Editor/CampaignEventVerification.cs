#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class CampaignEventVerification {
        [Serializable] sealed class Report {public string utc,status,scope="Native Unity2022 local campaign-event service checks; no new event UI, automatic board bonus, payment, server or Android claim.";public int checks;public List<string> failures=new List<string>();}
        static Report report;static string root;
        static string Id()=>Guid.NewGuid().ToString("N");
        static void Check(bool valid,string message){report.checks++;if(!valid)throw new Exception(message);}
        static void Throws<T>(Action action,string message) where T:Exception {bool caught=false;try{action();}catch(T){caught=true;}Check(caught,message);}
        static void Case(string name,Action action){try{action();}catch(Exception error){report.failures.Add(name+": "+error);}}
        static CampaignEventDefinition Definition(string instance="run-1")=>new CampaignEventDefinition{
            eventId="native-verification",instanceId=instance,configVersion="v1",unlockClears=0,startsAt=100,endsAt=200,claimGraceSeconds=20,
            tiers=new[]{new CampaignEventTier{id="one",wins=1,grant=new RewardGrant{coins=7}},new CampaignEventTier{id="three",wins=3,grant=new RewardGrant{tools=new[]{1,0,0,0}}}}};
        static FileProfileRepository Files(string name,PlayerProfile initial=null)=>new FileProfileRepository(Path.Combine(root,name),()=>initial??PlayerProfile.New(new[]{5,5,3,2}));
        static string Start(ProfileService p,int level){string id=Id();p.Reserve(id,level,"event-verification/v1",new int[4],50,0);p.CommitStart(id);return id;}
        static AttemptRecord Win(ProfileService p,int level)=>p.Win(Start(p,level));
        static CampaignEventService Events(ProfileService p)=>new CampaignEventService(p,true);
        sealed class ConflictOnce:IProfileRepository {
            public IProfileRepository inner;public bool conflict=true;
            public PlayerProfile Read()=>inner.Read();
            public PlayerProfile Commit(long revision,PlayerProfile next){if(conflict){conflict=false;throw new ProfileConflictException();}return inner.Commit(revision,next);}
        }
        public static void Run(){
            report=new Report{utc=DateTime.UtcNow.ToString("o")};
            string output=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_EVENT_FOUNDATION_OUT")??"../Verification/Evidence/EventFramework/Native");
            root=Path.Combine(output,"Profiles-"+Id());Directory.CreateDirectory(root);
            Case("Empty defaults and old version-one JSON",()=>{
                var p=PlayerProfile.New(new[]{5,5,3,2});Check(p.campaignEvents.Count==0,"No configured event by default");
                string old=JsonUtility.ToJson(p).Replace("\"campaignEvents\":[],","").Replace(",\"campaignEvents\":[]","");
                var loaded=JsonUtility.FromJson<PlayerProfile>(old);loaded.campaignEvents=null;loaded.Validate();Check(loaded.schemaVersion==1&&loaded.campaignEvents.Count==0,"Missing list normalized without schema rewrite");
                Check(typeof(ProfileService).GetConstructor(new[]{typeof(IProfileRepository)})!=null,"Existing repository-only constructor remains available");
                var profile=new ProfileService(Files("empty"),()=>throw new Exception("No event clock expected"));
                Win(profile,1);Check(profile.Read().completed==1,"Ordinary campaign needs no event clock");
                var disabled=new CampaignEventService(profile);Check(disabled.View(Definition()).state=="Unavailable","Disabled service has no event view");
                Throws<InvalidOperationException>(()=>disabled.Join(Definition(),Id()),"Disabled service cannot enroll");
            });
            Case("Eligibility and explicit enrollment",()=>{
                long now=90;var p=new ProfileService(Files("eligibility"),()=>now);var e=Events(p);var d=Definition();
                Check(e.View(d).state=="Scheduled"&&!e.View(d).canJoin,"Before start is scheduled");
                Throws<InvalidOperationException>(()=>e.Join(d,Id()),"Before start rejects enrollment");now=100;d.unlockClears=1;
                Check(e.View(d).state=="Locked","Unlock gate projects");Throws<InvalidOperationException>(()=>e.Join(d,Id()),"Locked rejects enrollment");
                d.unlockClears=0;Check(e.View(d).canJoin,"Explicit ready state");string active=Id();p.Reserve(active,1,"event-verification/v1",new int[4],50,0);
                Check(!e.View(d).canJoin,"Reserved attempt disables projected enrollment");
                Throws<InvalidOperationException>(()=>e.Join(d,Id()),"Cannot enroll a reserved attempt");p.CommitStart(active);
                Check(!e.View(d).canJoin,"Started attempt disables projected enrollment");
                Throws<InvalidOperationException>(()=>e.Join(d,Id()),"Cannot enroll an already-started attempt");p.Win(active);
                var joined=e.Join(d,Id());Check(joined.joinedCompleted==1&&joined.contributions.Count==0,"Old settled win not counted");
                Win(p,1);Check(e.View(d).progress==0,"Replay is not a first clear");Win(p,2);Check(e.View(d).progress==1,"Only a new first clear contributes");
                var mature=PlayerProfile.New(new[]{5,5,3,2});mature.currentLevel=CampaignProgression.MaxSupportedLevel;mature.completed=mature.currentLevel-1;
                var matureEvents=Events(new ProfileService(Files("exhausted",mature),()=>110));Check(matureEvents.View(Definition()).state=="Exhausted","Remaining campaign cannot reach configured target");
                Throws<InvalidOperationException>(()=>matureEvents.Join(Definition(),Id()),"Unreachable late enrollment rejected");
            });
            Case("Atomic settled wins, idempotent claims and audit compatibility",()=>{
                long now=100;var repository=Files("settlement");var p=new ProfileService(repository,()=>now);var e=Events(p);var d=Definition();
                var definitionCopy=d.Copy();var run=e.Join(d,Id());d.tiers[0].grant.coins=999;
                Check(run.definition.tiers[0].grant.coins==7,"Enrollment freezes caller input");
                run.definition.tiers[0].grant.coins=888;var detached=e.View(definitionCopy);detached.run.definition.tiers[0].grant.coins=777;
                Check(p.Read().campaignEvents[0].definition.tiers[0].grant.coins==7,"Returned run and view do not alias saved definition");
                string attempt=Start(p,1);var before=p.Read();now=110;p.Win(attempt);p.Win(attempt);
                Check(p.Read().completed==1&&e.View(definitionCopy).progress==1,"Duplicate Win contributes once");
                Check(p.Read().revision>=before.revision+1,"Win committed campaign and event together");
                int coins=p.Read().coins;var grant=e.Claim(definitionCopy.eventId,definitionCopy.instanceId,"one");
                Check(grant.coins==7&&p.Read().coins==coins+7,"Existing wallet grant path");
                now=CampaignEventModel.MaxTime;Check(e.Claim(definitionCopy.eventId,definitionCopy.instanceId,"one")==null&&p.Read().coins==coins+7,"Claim replay after expiry grants nothing");
                var snapshot=ProfileEventFeed.Project(p.Read());Check(snapshot.current[0]==p.Read().coins,"Audit current wallet reconciles");
                Check(snapshot.events.Count(v=>v.kind=="reward_granted"&&v.category=="other")==1,"Local event reward uses compatible other category");
                Check(snapshot.opening[0]==1250,"No invented audit opening income");
                var changed=definitionCopy.Copy();changed.configVersion="v2";Throws<InvalidOperationException>(()=>e.Join(changed,Id()),"Claimed instance cannot reopen under another config revision");
                Check(e.Claim(changed.eventId,changed.instanceId,"one")==null&&p.Read().coins==coins+7,"Old frozen claim remains final");
            });
            Case("Frozen instance identity and receipt namespaces",()=>{
                var p=new ProfileService(Files("identity"),()=>110);var e=Events(p);var d=Definition();string command=Id();e.Join(d,command);
                Check(e.Join(d,Id()).definitionHash==p.Read().campaignEvents[0].definitionHash,"Same instance idempotent with new UI command");
                var changed=d.Copy();changed.configVersion="v2";changed.tiers[0].grant.coins=70;
                Throws<InvalidOperationException>(()=>e.Join(changed,Id()),"Config revision cannot redefine instance");
                var next=Definition("run-2");Throws<InvalidOperationException>(()=>e.Join(next,command),"Enrollment command cannot change instance");
                e.Join(next,Id());var other=Definition();other.eventId="other-event";e.Join(other,Id());
                Win(p,1);Check(p.Read().campaignEvents.All(r=>r.contributions.Count==1),"One settlement can contribute once to each explicit event");
                foreach(var run in p.Read().campaignEvents)e.Claim(run.definition.eventId,run.definition.instanceId,"one");
                Check(p.Read().rewards.Count(r=>r.source==CampaignEventModel.RewardSource)==3,"Namespaced event/instance/tier receipts do not collide");
                Throws<ArgumentException>(()=>CampaignEventModel.Key("event/x","run","tier"),"No delimiter collision");
            });
            Case("Expiry, grace and persistent rollback watermark",()=>{
                long now=100;var repository=Files("expiry");var p=new ProfileService(repository,()=>now);var e=Events(p);var d=Definition();e.Join(d,Id());
                now=199;Win(p,1);Check(e.View(d).state=="Ready","Reached tier is ready");
                now=200;Check(e.View(d).state=="Finished"&&e.View(d).canClaim,"Claimable during configured grace");Win(p,2);
                Check(e.View(d).progress==1,"At-end settlement is not eligible");
                now=90;p=new ProfileService(repository,()=>now);e=Events(p);Check(e.View(d).state=="Finished","Restart plus rollback cannot reopen progress");
                Check(e.Claim(d.eventId,d.instanceId,"one").coins==7,"Reached tier can claim within persisted grace");
                now=220;Check(e.View(d).state=="Expired","Exact grace boundary expires unclaimed tiers");
                Throws<InvalidOperationException>(()=>e.Claim(d.eventId,d.instanceId,"three"),"Unreached tier never claimable");
                now=100;Check(e.View(d).state=="Expired","Rollback cannot reopen expired run");
            });
            Case("Loss retention and progress cap",()=>{
                var p=new ProfileService(Files("loss"),()=>110);var e=Events(p);var d=Definition();e.Join(d,Id());Win(p,1);
                p.Lose(Start(p,2));Check(e.View(d).progress==1,"Win-count event retains progress on loss");
                Win(p,2);Win(p,3);Win(p,4);Check(e.View(d).progress==3,"Charge stops at final configured target");
                e.Claim(d.eventId,d.instanceId,"one");e.Claim(d.eventId,d.instanceId,"three");Check(e.View(d).state=="Completed","All claims finalize instance");
                Win(p,5);Check(e.View(d).progress==3,"Completed event does not absorb new wins");
            });
            Case("Direct rejected claims persist time and disputed-window decisions",()=>{
                foreach(bool pending in new[]{false,true}){
                    string name=pending?"direct-pending":"direct-expiry";long now=110;
                    var p=new ProfileService(Files(name),()=>now);var e=Events(p);var d=Definition();e.Join(d,Id());
                    if(pending)now=-1;Win(p,1);int coins=p.Read().coins;long revision=p.Read().revision;now=pending?200:220;
                    Throws<InvalidOperationException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Direct claim denial surfaces after observation");
                    var saved=Files(name).Read();var run=saved.campaignEvents[0];
                    Check(saved.revision==revision+1&&run.lastObserved==now,"Denied direct claim commits its boundary watermark");
                    Check(saved.coins==coins&&run.claimedTiers.Count==0,"Denied direct claim never grants a reward");
                    Check(pending?run.contributions.Count==0&&run.pendingContributions.Single().state=="WindowUnknown":run.contributions.Count==1,"Direct claim freezes expired uncertainty without fabricating credit");
                    now=pending?150:210;p=new ProfileService(Files(name),()=>now);p.RecoverInterrupted();e=Events(p);
                    Throws<InvalidOperationException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Cold restart and rollback cannot reopen a direct-claim denial");
                    saved=Files(name).Read();run=saved.campaignEvents[0];
                    Check(saved.coins==coins&&run.claimedTiers.Count==0&&run.lastObserved==(pending?200:220),"Rollback preserves direct-claim watermark and wallet");
                    Check(pending?run.pendingContributions.Single().state=="WindowUnknown"&&run.contributions.Count==0:e.View(d).state=="Expired","Denied state remains final after cold recovery");
                }
            });
            Case("Rejected-claim saves and lost acknowledgments preserve durable decisions",()=>{
                foreach(bool pending in new[]{false,true}){
                    string name=pending?"denied-pending-save":"denied-expiry-save";long now=110;var repository=Files(name);
                    var p=new ProfileService(repository,()=>now);var e=Events(p);var d=Definition();e.Join(d,Id());
                    if(pending)now=-1;Win(p,1);int coins=p.Read().coins;long revision=p.Read().revision;now=pending?200:220;
                    repository.Checkpoint=phase=>{if(phase=="TempFlushed")throw new IOException("Denied claim before replace");};
                    Throws<IOException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Failed denial save surfaces storage failure before expected rejection");
                    var saved=Files(name).Read();var run=saved.campaignEvents[0];
                    Check(saved.revision==revision&&run.lastObserved==110&&saved.coins==coins&&run.claimedTiers.Count==0,"Precommit failure cannot claim a durable denial or reward");
                    Check(!pending||run.pendingContributions.Single().state=="AwaitingClock","Failed denial does not half-resolve pending progress");
                    repository.Checkpoint=phase=>{if(phase=="Committed")throw new IOException("Lost denied-claim confirmation");};
                    Throws<IOException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Lost denial acknowledgment surfaces as storage uncertainty");
                    saved=Files(name).Read();run=saved.campaignEvents[0];
                    Check(run.lastObserved==now&&saved.coins==coins&&run.claimedTiers.Count==0,"Lost acknowledgment retains committed denial without reward");
                    Check(!pending||run.pendingContributions.Single().state=="WindowUnknown","Committed denial retains disputed-window decision");
                    now=pending?150:210;p=new ProfileService(Files(name),()=>now);p.RecoverInterrupted();e=Events(p);
                    Throws<InvalidOperationException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Cold retry after lost denial acknowledgment cannot reopen window");
                    saved=Files(name).Read();run=saved.campaignEvents[0];
                    Check(saved.coins==coins&&run.claimedTiers.Count==0&&run.lastObserved==(pending?200:220),"Cold retry preserves wallet and denial boundary");
                    Check(!pending||run.contributions.Count==0&&run.pendingContributions.Single().state=="WindowUnknown","Rollback after lost acknowledgment cannot credit disputed win");
                }
            });
            Case("Unreached direct claim preserves valid open-window reconciliation",()=>{
                long now=110;var p=new ProfileService(Files("denied-open"),()=>now);var e=Events(p);var d=Definition();e.Join(d,Id());
                now=-1;Win(p,1);int coins=p.Read().coins;now=150;
                Throws<InvalidOperationException>(()=>e.Claim(d.eventId,d.instanceId,"three"),"Unreached higher tier is denied after reconciliation");
                var saved=Files("denied-open").Read();var run=saved.campaignEvents[0];
                Check(run.lastObserved==150&&run.contributions.Count==1&&run.pendingContributions.Count==0,"Denied higher-tier claim commits valid pending reconciliation");
                Check(run.contributions[0].timeBasis=="reconciled_open_window"&&run.contributions[0].observedAt==150,"Denied claim keeps truthful reconciliation timestamp");
                Check(saved.coins==coins&&run.claimedTiers.Count==0,"Higher-tier denial does not grant either tier");
                now=-1;p=new ProfileService(Files("denied-open"),()=>now);p.RecoverInterrupted();e=Events(p);
                Check(p.Read().campaignEvents[0].contributions.Count==1&&p.Read().attempts.Last().state=="Won","Reconciled point survives cold restart with unavailable clock");
                now=150;Check(e.Claim(d.eventId,d.instanceId,"one").coins==7&&p.Read().coins==coins+7,"Reached lower tier remains claimable once after higher-tier denial");
            });
            Case("Views do not write unchanged profiles and countdown polling is read-only",()=>{
                long now=100;var p=new ProfileService(Files("read-stability"),()=>now);var e=Events(p);var d=Definition();long revision=p.Read().revision;
                Check(e.View(d.eventId,d.instanceId).state=="NotJoined","Unknown instance has a read-only view");e.View(d.eventId,d.instanceId);
                Check(p.Read().revision==revision,"Repeated NotJoined views do not write");
                e.Join(d,Id());revision=p.Read().revision;var snapshot=e.View(d);e.View(d);
                Check(p.Read().revision==revision,"Same-clock views do not write");
                now=110;snapshot=e.View(d);Check(p.Read().revision==revision+1,"Advancing clock durably updates watermark once");revision=p.Read().revision;e.View(d);
                Check(p.Read().revision==revision,"Repeated observed watermark does not write");
                now=120;Check(e.Remaining(snapshot)==80&&e.Remaining(snapshot)==80,"Read-only countdown projects current time");
                Check(p.Read().revision==revision,"Countdown polling never writes");
                now=-1;Check(e.View(d).state=="TimeUnavailable"&&p.Read().revision==revision,"Unavailable view does not write unchanged state");
                now=125;Win(p,1);Win(p,2);Win(p,3);e.Claim(d.eventId,d.instanceId,"one");e.Claim(d.eventId,d.instanceId,"three");revision=p.Read().revision;
                now=300;Check(e.View(d).state=="Completed"&&e.Remaining(e.View(d))==0,"Completed runs require no future clock mutation");
                Check(p.Read().revision==revision,"Completed repeated views do not write");
            });
            Case("Native file restart and lost acknowledgments",()=>{
                long now=110;var repository=Files("restart");var p=new ProfileService(repository,()=>now);var e=Events(p);var d=Definition();e.Join(d,Id());string attempt=Start(p,1);
                repository.Checkpoint=phase=>{if(phase=="Committed")throw new IOException("Lost win confirmation");};
                Throws<IOException>(()=>p.Win(attempt),"Lost win acknowledgment surfaced");
                p=new ProfileService(Files("restart"),()=>now);e=Events(p);p.Win(attempt);
                Check(p.Read().completed==1&&e.View(d).progress==1,"Restart recovers one atomic win and point");
                int coins=p.Read().coins;var files=Files("restart");p=new ProfileService(files,()=>now);e=Events(p);
                files.Checkpoint=phase=>{if(phase=="Committed")throw new IOException("Lost claim confirmation");};
                Throws<IOException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Lost claim acknowledgment surfaced");
                p=new ProfileService(Files("restart"),()=>now);e=Events(p);Check(e.Claim(d.eventId,d.instanceId,"one")==null&&p.Read().coins==coins+7,"Restart does not grant claim twice");
            });
            Case("Failed saves and CAS conflicts preserve atomicity",()=>{
                var repository=Files("save-failure");var p=new ProfileService(repository,()=>110);var e=Events(p);var d=Definition();e.Join(d,Id());string attempt=Start(p,1);int coins=p.Read().coins;
                repository.Checkpoint=phase=>{if(phase=="TempFlushed")throw new IOException("Before replace");};
                Throws<IOException>(()=>p.Win(attempt),"Failed win save surfaced");
                var saved=Files("save-failure").Read();Check(saved.completed==0&&saved.coins==coins&&saved.campaignEvents[0].contributions.Count==0&&saved.attempts.Last().state=="Started","No half-settled win");
                repository.Checkpoint=null;p.Win(attempt);coins=p.Read().coins;repository.Checkpoint=phase=>{if(phase=="TempFlushed")throw new IOException("Before replace");};
                Throws<IOException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Failed claim save surfaced");
                saved=Files("save-failure").Read();Check(saved.coins==coins&&saved.campaignEvents[0].claimedTiers.Count==0,"No half-claimed reward");
                repository.Checkpoint=null;var conflict=new ConflictOnce{inner=repository};p=new ProfileService(conflict,()=>110);e=Events(p);e.Claim(d.eventId,d.instanceId,"one");
                Check(p.Read().coins==coins+7&&p.Read().campaignEvents[0].claimedTiers.Count==1,"CAS retry grants once");
            });
            Case("Enrollment acknowledgment and unavailable-clock CAS recovery",()=>{
                long now=110;int clockCalls=0;var repository=Files("enrollment-recovery");
                var p=new ProfileService(repository,()=>{clockCalls++;return now;});var e=Events(p);var d=Definition();string command=Id();
                repository.Checkpoint=phase=>{if(phase=="Committed")throw new IOException("Lost enrollment confirmation");};
                Throws<IOException>(()=>e.Join(d,command),"Enrollment lost acknowledgment surfaced");
                repository=Files("enrollment-recovery");p=new ProfileService(repository,()=>{clockCalls++;return now;});e=Events(p);e.Join(d,command);
                Check(p.Read().campaignEvents.Count==1,"Restart and enrollment retry keep one frozen run");
                string attempt=Start(p,1);now=-1;int beforeCalls=clockCalls;
                var conflict=new ConflictOnce{inner=repository};p=new ProfileService(conflict,()=>{clockCalls++;return now;});p.Win(attempt);
                Check(clockCalls==beforeCalls+1&&p.Read().campaignEvents[0].pendingContributions.Count==1,"CAS retry captures unavailable time once and queues one receipt");
                Check(p.Read().completed==1&&p.Read().attempts.Last().state=="Won","Clock plus CAS cannot strand a campaign outcome");
            });
            Case("Optional clock failure survives cold recovery without losing a campaign win",()=>{
                long now=110;var repository=Files("invalid");var p=new ProfileService(repository,()=>now);var e=Events(p);var d=Definition();e.Join(d,Id());string attempt=Start(p,1);now=-1;
                int coins=p.Read().coins,lives=p.Read().lives;p.Win(attempt);
                Check(repository.Read().attempts.Last().state=="Won"&&repository.Read().completed==1&&repository.Read().coins==coins+50,"Campaign wins even while optional clock is unavailable");
                Check(repository.Read().campaignEvents[0].pendingContributions.Count==1&&repository.Read().campaignEvents[0].contributions.Count==0,"Pending receipt is atomic with campaign outcome");
                p=new ProfileService(Files("invalid"),()=>now);p.RecoverInterrupted();e=Events(p);
                Check(p.Read().attempts.Last().state=="Won"&&p.Read().lives==lives&&p.Read().coins==coins+50,"Cold recovery cannot convert the won attempt into a loss");
                Check(e.View(d).state=="AwaitingTime"&&!e.View(d).canClaim,"Unknown event time does not invent credit");
                now=111;Check(e.View(d).progress==1&&e.View(d).pendingContributions==0,"Open-window recovery resolves pending point once");
                Check(e.View(d).run.contributions[0].timeBasis=="reconciled_open_window"&&e.View(d).run.contributions[0].observedAt==111,"Reconciliation time is explicitly labelled");
                p.Win(attempt);Check(e.View(d).progress==1,"Repeated Win after reconciliation does not add a second point");
                Check(ProfileEventFeed.Project(p.Read()).opening[0]==1250,"Pending event path preserves campaign audit balance");
            });
            Case("Clock recovery after the window retains disputed progress without credit",()=>{
                long now=110;var p=new ProfileService(Files("late-clock"),()=>now);var e=Events(p);var d=Definition();e.Join(d,Id());now=-1;Win(p,1);
                now=200;p=new ProfileService(Files("late-clock"),()=>now);p.RecoverInterrupted();e=Events(p);var view=e.View(d);
                Check(p.Read().completed==1&&p.Read().attempts.Last().state=="Won","Late recovery preserves normal campaign win");
                Check(view.progress==0&&view.pendingContributions==1&&view.state=="NeedsReconciliation","Disputed timing remains durable and uncredited");
                Check(view.run.pendingContributions[0].state=="WindowUnknown","No fabricated event occurrence time");
                now=150;Check(e.View(d).state=="NeedsReconciliation"&&e.View(d).progress==0,"Clock rollback cannot resolve an expired uncertainty");
                Throws<InvalidOperationException>(()=>e.Claim(d.eventId,d.instanceId,"one"),"Disputed win cannot create a reward");
            });
            Case("Corrupted journals and invalid definitions fail closed",()=>{
                var p=new ProfileService(Files("corrupt"),()=>110);var e=Events(p);var d=Definition();e.Join(d,Id());Win(p,1);
                var corrupt=p.Read();corrupt.campaignEvents[0].definition.configVersion="changed";Throws<InvalidOperationException>(()=>corrupt.Validate(),"Frozen definition hash protected");
                corrupt=p.Read();corrupt.campaignEvents[0].contributions.Add(corrupt.campaignEvents[0].contributions[0]);Throws<InvalidOperationException>(()=>corrupt.Validate(),"Duplicate contribution rejected");
                corrupt=p.Read();corrupt.campaignEvents[0].claimedTiers.Add("one");Throws<InvalidOperationException>(()=>corrupt.Validate(),"Claim without wallet receipt rejected");
                corrupt=p.Read();corrupt.campaignEvents[0].contributions[0].observedAt=200;Throws<InvalidOperationException>(()=>corrupt.Validate(),"Expired contribution rejected");
                corrupt=p.Read();corrupt.attempts.Last().completedAfter=0;Throws<InvalidOperationException>(()=>corrupt.Validate(),"Point requires internally consistent first-clear settlement");
                corrupt=p.Read();corrupt.attempts.Last().awardedCoins=0;Throws<InvalidOperationException>(()=>corrupt.Validate(),"Point requires matching campaign settlement grant");
                e.Claim(d.eventId,d.instanceId,"one");corrupt=p.Read();corrupt.rewards.Last().grant.coins++;Throws<InvalidOperationException>(()=>corrupt.Validate(),"Claimed grant must match frozen tier");
                corrupt=p.Read();corrupt.rewards.Last().source="other";Throws<InvalidOperationException>(()=>corrupt.Validate(),"Claim source cannot change");
                foreach(var invalid in new[]{"", "../run", "run/one", "Run",new string('a',65)}){var bad=d.Copy();bad.instanceId=invalid;Throws<InvalidOperationException>(()=>bad.Validate(),"Unsafe event id rejected");}
                var stars=d.Copy();stars.tiers[0].grant.stars=1;Throws<InvalidOperationException>(()=>stars.Validate(),"Event cannot inject story stars");
            });
            report.status=report.failures.Count==0?"PASS_NATIVE_CAMPAIGN_EVENTS":"FAIL_NATIVE_CAMPAIGN_EVENTS";
            Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"Native_Checks.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.failures.Count==0?0:1);
        }
    }
}
#endif
