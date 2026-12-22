using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HeartOfTheRain.M46;
namespace HeartOfTheRain.App.Profile {
    [Serializable] public sealed class ContinueRules {
        public const int RewardedMoves = 5;
        public bool enabled;public int coinCost=900,extraMoves=5,maximumContinues=0,quoteSeconds=300;public string policy="NoMovesR2-Repeat-Development-v2";
        // Zero means no configured purchase limit; each quote still costs coins.
        public bool Allows(int count)=>maximumContinues==0||count<maximumContinues;
        public void Validate(){if(coinCost<1||extraMoves<1||extraMoves>99||maximumContinues<0||quoteSeconds<30||quoteSeconds>3600||string.IsNullOrEmpty(policy))throw new InvalidOperationException("Invalid continue policy");}
    }
    [Serializable] public sealed class ContinueReceipt {
        public string operation,attempt,quote,outcome,beforeHash,afterCheckpoint;public int cost,movesAfter,coinsAfter;
        public bool rewarded;
    }
    [Serializable] public sealed class ContinueJournal {
        public string phase="",checkpoint="",view="offer",quote="",policy="",pending="",pendingQuote="";
        public long expires;public int count,coinCost,extraMoves;public List<ContinueReceipt> receipts=new List<ContinueReceipt>();
        public static bool Restorable(AttemptRecord a)=>a.continuation!=null&&(a.continuation.phase=="Awaiting"||a.continuation.phase=="Purchased")&&!string.IsNullOrEmpty(a.continuation.checkpoint);
        public static void Validate(AttemptRecord a){
            if(a.continuation==null)a.continuation=new ContinueJournal();var j=a.continuation;
            j.phase=j.phase??"";j.view=string.IsNullOrEmpty(j.view)?"offer":j.view;
            if(j.receipts==null)j.receipts=new List<ContinueReceipt>();
            if(j.count<0||j.expires<0||j.receipts.Count>1024||j.coinCost<0||j.extraMoves<0||(j.checkpoint??"").Length>1000000||(j.phase!=""&&j.phase!="Awaiting"&&j.phase!="Purchased")||(j.view!="offer"&&j.view!="shop"))throw new InvalidOperationException("Invalid continue journal");
            if(j.phase!=""&&string.IsNullOrEmpty(j.checkpoint))throw new InvalidOperationException("Missing continue board");
            if(!string.IsNullOrEmpty(j.pending)&&string.IsNullOrEmpty(j.pendingQuote))throw new InvalidOperationException("Missing pending quote");
            var ids=new HashSet<string>();
            foreach(var r in j.receipts){
                if(r==null||string.IsNullOrEmpty(r.operation)||!ids.Add(r.operation)||r.attempt!=a.id||
                    string.IsNullOrEmpty(r.quote)||r.cost<0||r.coinsAfter<0||r.movesAfter<0)
                    throw new InvalidOperationException("Invalid continue receipt");
                bool applied=r.outcome=="Applied";
                if(!applied&&r.outcome!="InsufficientCoins"&&r.outcome!="StaleQuote"&&r.outcome!="Unavailable")
                    throw new InvalidOperationException("Invalid continue outcome");
                if(applied&&(r.movesAfter<1||string.IsNullOrEmpty(r.afterCheckpoint)||(!r.rewarded&&r.cost==0)))
                    throw new InvalidOperationException("Invalid applied continue");
                if(r.rewarded&&(!applied||r.cost!=0||r.movesAfter!=ContinueRules.RewardedMoves||
                    r.quote!=r.operation||string.IsNullOrEmpty(r.beforeHash)))
                    throw new InvalidOperationException("Invalid rewarded continue");
            }
        }
    }
    public sealed class ContinueOffer {
        public string id,attempt,policy;public int cost,moves,balance;public long expires;
    }
    public sealed class RewardedContinueOffer {
        internal readonly string attempt,operation,beforeHash;
        internal RewardedContinueOffer(string attempt,string beforeHash,string operation=null){
            this.attempt=attempt;this.beforeHash=beforeHash;this.operation=operation??Guid.NewGuid().ToString("N");
        }
    }
    // Local development authority, sharing the SAME atomic profile commit as
    // every wallet writer. This is not a remote trusted wallet or IAP validator.
    public sealed class DevelopmentContinueService {
        readonly ProfileService profiles;readonly ContinueRules rules;readonly Func<long> now;readonly Func<int,LevelData> level;readonly Func<AttemptRecord,LevelData> attemptLevel;readonly bool enabled;
        public DevelopmentContinueService(ProfileService profile,ContinueRules rules,Func<long> clock,Func<int,LevelData> level,bool enabled,Func<AttemptRecord,LevelData> attemptLevel=null){this.profiles=profile;this.rules=JsonUtility.FromJson<ContinueRules>(JsonUtility.ToJson(rules));this.rules.Validate();now=clock;this.level=level;this.attemptLevel=attemptLevel;this.enabled=enabled&&rules.enabled;}
        LevelData LevelFor(AttemptRecord attempt)=>attemptLevel!=null?attemptLevel(attempt):level(attempt.level);
        static AttemptRecord Find(PlayerProfile p,string id)=>p.attempts.First(a=>a.id==id);
        public AttemptRecord Read(string id)=>Find(profiles.Read(),id);
        static string EncodeExhaustedBoard(BoardCheckpoint board){
            if(board.board.status!="Out of moves"||board.board.moves!=0||
                board.board.goals.All(g=>g.count==0) && !BoardModel.HasBlossomReel(board.board.pieces))
                throw new InvalidOperationException("The board has not exhausted its moves");
            return JsonUtility.ToJson(board);
        }
        static bool CaptureBoard(AttemptRecord attempt,BoardCheckpoint board,string json,Func<LevelData> resolve){
            if(attempt.state!="Started")throw new InvalidOperationException("Attempt ended");
            var journal=attempt.continuation;
            if(journal.phase=="Awaiting"){
                if(journal.checkpoint!=json)throw new InvalidOperationException("Continue board changed");
                return false;
            }
            if(journal.phase=="Purchased"||!string.IsNullOrEmpty(journal.pending))throw new InvalidOperationException("Continue requires reconciliation");
            BoardModel.FromCheckpoint(resolve(),board).Validate();
            journal.phase="Awaiting";journal.checkpoint=json;journal.view="offer";journal.quote="";
            return true;
        }
        public void Capture(string id,BoardCheckpoint board){
            string json=EncodeExhaustedBoard(board);
            profiles.UpdateSnapshot(p=>{
                var attempt=Find(p,id);
                return CaptureBoard(attempt,board,json,()=>LevelFor(attempt));
            });
        }
        bool CanQuote(AttemptRecord attempt)=>enabled&&attempt.state=="Started"&&
            attempt.continuation.phase=="Awaiting"&&rules.Allows(attempt.continuation.count);
        bool UpdateQuote(ContinueJournal journal,long time){
            if(!string.IsNullOrEmpty(journal.quote)&&journal.expires>time)return false;
            if(!string.IsNullOrEmpty(journal.pending))throw new InvalidOperationException("Pending continue must be reconciled");
            journal.quote=Guid.NewGuid().ToString("N");journal.expires=checked(time+rules.quoteSeconds);
            journal.coinCost=rules.coinCost;journal.extraMoves=rules.extraMoves;journal.policy=rules.policy;
            return true;
        }
        static ContinueOffer ViewOffer(AttemptRecord attempt,int balance){
            var journal=attempt.continuation;
            return new ContinueOffer{id=journal.quote,attempt=attempt.id,cost=journal.coinCost,moves=journal.extraMoves,
                policy=journal.policy,expires=journal.expires,balance=balance};
        }
        public ContinueOffer Quote(string id){
            long time=now();
            var player=profiles.UpdateSnapshot(p=>{
                var attempt=Find(p,id);
                return CanQuote(attempt)&&UpdateQuote(attempt.continuation,time);
            });
            var saved=Find(player,id);
            return CanQuote(saved)?ViewOffer(saved,player.coins):null;
        }
        // All inputs come from the settled gameplay board. The worker does not
        // resolve Unity assets or call the gameplay clock.
        internal (ContinueOffer offer,int balance) PrepareExhaustion(string id,BoardCheckpoint board,LevelData definition,long time){
            string json=EncodeExhaustedBoard(board);
            var player=profiles.UpdateSnapshot(p=>{
                var attempt=Find(p,id);
                bool captured=CaptureBoard(attempt,board,json,()=>definition);
                bool quoted=CanQuote(attempt)&&UpdateQuote(attempt.continuation,time);
                return captured||quoted;
            });
            var saved=Find(player,id);
            return (CanQuote(saved)?ViewOffer(saved,player.coins):null,player.coins);
        }
        public void SetView(string id,string view){if(view!="offer"&&view!="shop")throw new ArgumentException("Invalid continue view");profiles.Change(p=>{var a=Find(p,id);if(a.state!="Started"||a.continuation.phase!="Awaiting"||!string.IsNullOrEmpty(a.continuation.pending))throw new InvalidOperationException("Continue is busy");a.continuation.view=view;return true;});}
        public string Prepare(string id,string quote){
            return profiles.Change(p=>{var a=Find(p,id);var j=a.continuation;if(!string.IsNullOrEmpty(j.pending)){if(j.pendingQuote!=quote)throw new InvalidOperationException("Pending command changed");return j.pending;}
                if(!enabled||a.state!="Started"||j.phase!="Awaiting"||j.quote!=quote||j.expires<=now()||!rules.Allows(j.count))throw new InvalidOperationException("Offer changed");
                if(p.coins<j.coinCost)throw new InvalidOperationException("Not enough coins");
                j.pending=Guid.NewGuid().ToString("N");j.pendingQuote=quote;return j.pending;});
        }
        bool CanReward(AttemptRecord attempt){
            var j=attempt.continuation;
            return enabled&&attempt.state=="Started"&&j.phase=="Awaiting"&&j.view=="offer"&&
                !string.IsNullOrEmpty(j.checkpoint)&&string.IsNullOrEmpty(j.pending)&&rules.Allows(j.count);
        }
        // The watch is bound to the saved exhausted board. Recovery uses this
        // same operation and checkpoint hash once Android records completion.
        public RewardedContinueOffer PrepareRewarded(string id){
            var attempt=Read(id);
            if(!CanReward(attempt))throw new InvalidOperationException("Rewarded continue is unavailable");
            return new RewardedContinueOffer(id,ProfileJson.Hash(attempt.continuation.checkpoint));
        }
        public ContinueReceipt GrantRewarded(RewardedContinueOffer watch) =>
            GrantRewarded(watch, null, false);
        internal ContinueReceipt GrantRewarded(RewardedContinueOffer watch,string owner) =>
            GrantRewarded(watch,owner,false);
        internal void RecoverRewarded(string owner,string attempt,string operation,string beforeHash) =>
            GrantRewarded(new RewardedContinueOffer(attempt,beforeHash,operation),owner,true);
        ContinueReceipt GrantRewarded(RewardedContinueOffer watch,string owner,bool recovering){
            if(watch==null)throw new ArgumentNullException(nameof(watch));
            return profiles.Change(p=>{
                if(owner!=null&&p.playerId!=owner)throw new InvalidOperationException("Rewarded continue profile changed");
                var attempt=Find(p,watch.attempt);var j=attempt.continuation;
                var prior=j.receipts.FirstOrDefault(r=>r.operation==watch.operation);
                if(prior!=null){
                    if(!prior.rewarded||prior.beforeHash!=watch.beforeHash)throw new InvalidOperationException("Rewarded continue receipt changed");
                    return prior;
                }
                if(!CanReward(attempt)||ProfileJson.Hash(j.checkpoint)!=watch.beforeHash){
                    if(recovering)return null;
                    throw new InvalidOperationException("Rewarded continue board changed");
                }
                var receipt=new ContinueReceipt{operation=watch.operation,attempt=watch.attempt,quote=watch.operation,
                    beforeHash=watch.beforeHash,coinsAfter=p.coins,rewarded=true};
                ApplyReceipt(attempt,receipt,ContinueRules.RewardedMoves);
                j.receipts.Add(receipt);
                return receipt;
            });
        }
        void ApplyReceipt(AttemptRecord attempt,ContinueReceipt receipt,int moves){
            var j=attempt.continuation;
            var board=BoardModel.FromCheckpoint(LevelFor(attempt),JsonUtility.FromJson<BoardCheckpoint>(j.checkpoint));
            board.ApplyContinue(receipt.operation,moves);
            receipt.outcome="Applied";receipt.movesAfter=board.Moves;receipt.afterCheckpoint=JsonUtility.ToJson(board.Checkpoint());
            j.count=checked(j.count+1);j.phase="Purchased";j.checkpoint=receipt.afterCheckpoint;j.view="offer";
        }
        public ContinueReceipt Purchase(string id,string operation){
            return profiles.Change(p=>{var a=Find(p,id);var j=a.continuation;var prior=j.receipts.FirstOrDefault(r=>r.operation==operation);if(prior!=null)return prior;
                if(string.IsNullOrEmpty(operation)||j.pending!=operation||string.IsNullOrEmpty(j.pendingQuote))throw new InvalidOperationException("Unprepared continue command");
                var r=new ContinueReceipt{operation=operation,attempt=id,quote=j.pendingQuote,outcome="Unavailable",coinsAfter=p.coins,beforeHash=ProfileJson.Hash(j.checkpoint)};
                if(enabled&&a.state=="Started"&&j.phase=="Awaiting"&&rules.Allows(j.count)){
                    if(j.pendingQuote!=j.quote||j.expires<=now())r.outcome="StaleQuote";
                    else if(p.coins<j.coinCost)r.outcome="InsufficientCoins";
                    else{
                        ApplyReceipt(a,r,j.extraMoves);
                        r.cost=j.coinCost;p.coins=checked(p.coins-r.cost);r.coinsAfter=p.coins;
                    }
                }
                j.receipts.Add(r);return r;});
        }
        public void Acknowledge(string id,string operation){profiles.Change(p=>{var a=Find(p,id);var j=a.continuation;var r=j.receipts.FirstOrDefault(v=>v.operation==operation);if(r==null)throw new InvalidOperationException("Receipt not committed");if(j.pending==operation){j.pending="";j.pendingQuote="";}return true;});}
    }
    public sealed partial class ProfileService {
        // Invalidate a resumable continue checkpoint before the next gameplay
        // command mutates the board. Normal interruption settlement then applies.
        public void LeaveContinueCheckpoint(string id){Change(p=>{var a=Find(p,id);var j=a.continuation;if(a.state!="Started"||j.phase!="Purchased"||!string.IsNullOrEmpty(j.pending))throw new InvalidOperationException("Continue has not been applied");j.phase="";j.checkpoint="";j.quote="";return true;});}
        // A saved continue board this app cannot rebuild would reopen on every launch. Settle each one with the
        // ordinary one-loss rule, as the server route does. Lose refuses while a continue purchase awaits
        // reconciliation, so a paid continue is never discarded here. Returns the number of attempts settled.
        public int AbandonUnrestorable(){var ids=Read().attempts.Where(a=>a.state=="Started"&&ContinueJournal.Restorable(a)).Select(a=>a.id).ToList();foreach(var id in ids)Lose(id);return ids.Count;}
    }
}
