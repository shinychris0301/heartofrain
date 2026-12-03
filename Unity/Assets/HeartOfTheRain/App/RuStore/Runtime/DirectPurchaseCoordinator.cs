using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HeartOfTheRain.App.Profile;

namespace HeartOfTheRain.App.RuStore {
    // SDK callbacks are observations. Only the local profile transaction can
    // turn a confirmed observation into spendable currency and inventory.
    public sealed class DirectPurchaseCoordinator {
        readonly DirectPurchaseLedger ledger;readonly IDirectPurchaseStore store;readonly string player;readonly bool sandbox;
        readonly Dictionary<string,string> prices=new Dictionary<string,string>(StringComparer.Ordinal);
        long quotedAt;
        string checkedUnmatchedOrder;bool auditBusy,auditCancelled;
        public bool Busy{get;private set;}public string Error{get;private set;}public bool Credited{get;private set;}
        // Shop offer ID, not the RuStore SKU. This scopes the success message.
        public string CreditedOfferId{get;private set;}
        // Fired after the durable wallet commit, before the optional provider
        // acknowledgement. The Shop can paint the balance immediately.
        public event Action WalletCredited;
        public string Price(string offer)=>prices.TryGetValue(offer,out var price)?price:null;
        // True once any provider quote was verified in this process.
        public bool HasPrices=>prices.Count>0;
        // Only a quote fetched in this process can avoid another discovery pass.
        // Buy always checks its SKU with RuStore again before opening checkout.
        public bool CatalogFresh {
            get {long now=Stopwatch.GetTimestamp();return quotedAt>0&&now>=quotedAt&&
                now-quotedAt<Stopwatch.Frequency*120L&&prices.Count>0;}
        }
        public int LocalDay=>ledger.Today;
        public string PendingProduct=>ledger.Pending()?.productId;
        public bool HasDeferred=>ledger.Deferred().Length>0;
        public bool PendingHasLocator=>!string.IsNullOrEmpty(ledger.Pending()?.purchaseId);
        public bool CanDefer=>!Busy&&ledger.Pending() is DirectPurchaseIntent intent&&
            intent.phase=="OutcomeUnknown"&&checkedUnmatchedOrder==intent.orderId;
        public string Eligibility(string offerId){var offer=DirectPurchaseCatalog.Find(offerId);
            return offer==null||!offer.purchasable?"Unavailable":ledger.PurchasedToday(offer)?"PurchasedToday":
                offer.dailyLimit&&ledger.Deferred().Any(i=>i.productId==offer.id&&i.localDay>=ledger.Today)?"PendingEarlierPurchase":"Available";
        }
        public bool CanBuy(string offer)=>!Busy&&PendingProduct==null&&Eligibility(offer)=="Available"&&prices.ContainsKey(offer);
        public DirectPurchaseCoordinator(DirectPurchaseLedger ledger,IDirectPurchaseStore store,bool sandbox){
            this.ledger=ledger??throw new ArgumentNullException(nameof(ledger));this.store=store??throw new ArgumentNullException(nameof(store));this.sandbox=sandbox;
            player=ledger.Read().playerId;
        }
        static Action<PayReply<T>> Once<T>(Action<PayReply<T>> callback) where T:class {bool called=false;return value=>{if(called)return;called=true;callback(value);};}
        void End(Action<bool,string> done,bool ok,string error=null){Busy=false;Error=error;done(ok,error);}
        public void Refresh(Action<bool,string> done){
            if(Busy){done(false,"PurchaseBusy");return;}Busy=true;Credited=false;CreditedOfferId=null;Error=null;
            if(!store.Configured||!store.SdkCompiled){End(done,false,"RuStoreUnavailable");return;}
            store.GetPurchaseAvailability(Once<PayAvailability>(available=>{
                if(!available.Succeeded||!available.value.available){End(done,false,available.error?.code??"RuStoreUnavailable");return;}
                store.GetProducts(DirectPurchaseCatalog.Offers.Select(o=>o.sku).ToArray(),Once<PayProduct[]>(result=>{
                    if(!result.Succeeded){End(done,false,result.error?.code??"ProductReadFailed");return;}
                    var found=result.value??new PayProduct[0];var unique=new HashSet<string>(StringComparer.Ordinal);
                    var updated=new Dictionary<string,string>(StringComparer.Ordinal);
                    foreach(var item in found){
                        var offer=DirectPurchaseCatalog.Offers.FirstOrDefault(o=>o.sku==item?.productId);
                        if(offer==null||!unique.Add(item.productId)){prices.Clear();quotedAt=0;End(done,false,"ProductCatalogMismatch");return;}
                        if(offer.Matches(item))updated.Add(offer.id,item.amountLabel);
                    }
                    prices.Clear();foreach(var pair in updated)prices.Add(pair.Key,pair.Value);
                    if(prices.Count>0)quotedAt=Stopwatch.GetTimestamp();
                    else quotedAt=0;
                    End(done,true);
                }));
            }));
        }
        public void Buy(string offerId,Action<bool,string> done){
            if(Eligibility(offerId)=="PurchasedToday"){done(false,"SpecialDailyLimitReached");return;}
            if(Eligibility(offerId)=="PendingEarlierPurchase"){done(false,"PurchaseOutcomeUnknown");return;}
            if(Busy||!CanBuy(offerId)){done(false,"PurchaseUnavailable");return;}
            var offer=DirectPurchaseCatalog.Find(offerId);if(offer==null){done(false,"UnknownOffer");return;}
            auditCancelled=true;Busy=true;Credited=false;CreditedOfferId=null;Error=null;checkedUnmatchedOrder=null;
            // The Shop may have been open for minutes. A fresh SDK quote must
            // still match the baked terms at the exact Buy decision.
            store.GetProducts(new[]{offer.sku},Once<PayProduct[]>(quote=>{
                if(!quote.Succeeded||quote.value.Length!=1||!offer.Matches(quote.value[0])){End(done,false,"ProductPriceChanged");return;}
                DispatchPurchase(offer,done);
            }));
        }
        void DispatchPurchase(DirectOffer offer,Action<bool,string> done){
            DirectPurchaseIntent intent;
            try{intent=ledger.Begin(offer,sandbox);ledger.MarkDispatched(intent.orderId);}
            catch(InvalidOperationException error) when(error.Message=="SpecialDailyLimitReached"){End(done,false,"SpecialDailyLimitReached");return;}
            catch(Exception){End(done,false,"PurchaseJournalUnavailable");return;}
            PayRequest request=DirectPurchaseLedger.Request(player,intent);
            store.PurchaseDirect(request,Once<PayLocator>(result=>{
                if(!result.Succeeded&&result.error!=null&&!result.error.outcomeUnknown){
                    try{ledger.MarkNotSent(intent.orderId);}catch(Exception){End(done,false,"PurchaseJournalUnavailable");return;}
                    End(done,false,result.error.code);return;
                }
                try{ledger.MarkUnknown(intent.orderId,result.Succeeded?result.value.purchaseId:result.error?.recoveryPurchaseId);}
                catch(Exception){End(done,false,"PurchaseJournalUnavailable");return;}
                if(!result.Succeeded||!result.value.MatchesDirect(request)){End(done,false,result.error?.code??"PurchaseOutcomeUnknown");return;}
                Lookup(intent,done);
            }));
        }
        public void Recover(Action<bool,string> done){
            if(Busy){done(false,"PurchaseBusy");return;}auditCancelled=true;Busy=true;Credited=false;CreditedOfferId=null;Error=null;checkedUnmatchedOrder=null;
            var intent=ledger.Pending();if(intent==null){ScanDeferred(done);return;}
            if(intent.phase=="Intent"){
                try{ledger.AbortUnsent(intent.orderId);End(done,true);}catch(Exception){End(done,false,"PurchaseJournalUnavailable");}
                return;
            }
            // A process death after dispatch may leave no SDK callback at all.
            // Persist that uncertainty before offering any sandbox-only reset.
            if(intent.phase=="Dispatched"){
                try{ledger.MarkUnknown(intent.orderId,intent.purchaseId);intent=ledger.Pending();}
                catch(Exception){End(done,false,"PurchaseJournalUnavailable");return;}
            }
            if(!string.IsNullOrEmpty(intent.purchaseId)){Lookup(intent,done);return;}
            store.GetPurchases(Once<PayPurchase[]>(result=>{
                if(!result.Succeeded){End(done,false,result.error?.code??"PurchaseRecoveryUnavailable");return;}
                var request=DirectPurchaseLedger.Request(player,intent);
                var matches=(result.value??new PayPurchase[0]).Where(p=>p!=null&&p.MatchesDirect(request)).ToArray();
                if(matches.Length!=1){if(matches.Length==0)checkedUnmatchedOrder=intent.orderId;
                    End(done,false,matches.Length==0?"PurchaseOutcomeUnknown":"AmbiguousPurchaseRecovery");return;}
                try{ledger.MarkUnknown(intent.orderId,matches[0].locator.purchaseId);}catch(Exception){End(done,false,"PurchaseJournalUnavailable");return;}
                Lookup(intent,done);
            }));
        }
        // A cancelled SDK curtain does not prove that a payment failed. This
        // keeps the intent for future reconciliation while unblocking the Shop.
        public void DeferUnmatched(Action<bool,string> done){
            if(Busy){done(false,"PurchaseBusy");return;}
            var intent=ledger.Pending();
            if(!CanDefer||intent==null){
                Error="PurchaseDeferUnavailable";done(false,Error);return;
            }
            Busy=true;Error=null;Credited=false;checkedUnmatchedOrder=null;
            SaveDeferred(intent,done);
        }
        void SaveDeferred(DirectPurchaseIntent intent,Action<bool,string> done){
            try{ledger.DeferUnmatched(intent.orderId);}
            catch(Exception){End(done,false,"PurchaseJournalUnavailable");return;}
            End(done,true);
        }
        void ScanDeferred(Action<bool,string> done){
            var deferred=ledger.Deferred();if(deferred.Length==0){End(done,true);return;}
            store.GetPurchases(Once<PayPurchase[]>(result=>{
                if(!result.Succeeded){End(done,false,result.error?.code??"PurchaseRecoveryUnavailable");return;}
                var purchases=result.value??new PayPurchase[0];
                ScanDeferredNext(deferred,purchases,0,done);
            }));
        }
        void ScanDeferredNext(DirectPurchaseIntent[] intents,PayPurchase[] purchases,int index,Action<bool,string> done){
            if(index==intents.Length){End(done,true);return;}
            var intent=intents[index];var request=DirectPurchaseLedger.Request(player,intent);
            var matches=purchases.Where(p=>p!=null&&p.MatchesDirect(request)).ToArray();
            if(matches.Length>1){End(done,false,"AmbiguousPurchaseRecovery");return;}
            if(matches.Length==0&&string.IsNullOrEmpty(intent.purchaseId)){
                ScanDeferredNext(intents,purchases,index+1,done);return;
            }
            if(matches.Length==1&&string.IsNullOrEmpty(intent.purchaseId)){
                try{ledger.MarkUnknown(intent.orderId,matches[0].locator.purchaseId);}
                catch(Exception){End(done,false,"PurchaseJournalUnavailable");return;}
            }
            // A known locator is checked even when absent from GetPurchases:
            // the list is not terminal evidence and can lag behind settlement.
            Lookup(intent,(ok,error)=>{
                if(!ok&&ledger.Pending()!=null){done(false,error);return;}
                Busy=true;ScanDeferredNext(intents,purchases,index+1,done);
            });
        }
        void Lookup(DirectPurchaseIntent intent,Action<bool,string> done){
            var current=ledger.Read().directPurchaseIntents.Single(i=>i.orderId==intent.orderId);
            if(string.IsNullOrEmpty(current.purchaseId)){End(done,false,"PurchaseOutcomeUnknown");return;}
            store.GetPurchase(current.purchaseId,Once<PayPurchase>(result=>{
                if(!result.Succeeded){End(done,false,result.error?.code??"PurchaseLookupUnavailable");return;}
                var observed=result.value;var request=DirectPurchaseLedger.Request(player,current);
                if(!observed.MatchesDirect(request)||observed.locator.purchaseId!=current.purchaseId){End(done,false,"PurchaseCorrelationMismatch");return;}
                if(observed.status=="REFUNDED"||observed.status=="REVERSED"){
                    try{if(ledger.Read().directPurchaseReceipts.Any(r=>r.purchaseId==current.purchaseId))ledger.MarkRefundReview(current.purchaseId);
                        else ledger.MarkRefundedUncredited(current.orderId,observed);}
                    catch(Exception){End(done,false,"RefundJournalUnavailable");return;}
                    End(done,false,"RefundReview");return;
                }
                if(new[]{"CANCELLED","REJECTED","EXPIRED"}.Contains(observed.status)){
                    try{ledger.MarkTerminal(current.orderId,observed);}catch(Exception){End(done,false,"TerminalJournalUnavailable");return;}
                    End(done,false,"PurchaseNotCompleted");return;
                }
                var offer=DirectPurchaseCatalog.Find(current.productId);
                if(!DirectPurchaseLedger.Confirmed(request,observed,offer)){
                    if(observed.status=="INVOICE_CREATED")checkedUnmatchedOrder=current.orderId;
                    End(done,false,observed.status=="PAID"?"PaymentHeld":"PurchaseNotConfirmed");return;
                }
                try{Credited=ledger.Credit(current.orderId,observed)||ledger.Read().directPurchaseReceipts.Any(r=>r.orderId==current.orderId);}
                catch(Exception){End(done,false,"PurchaseGrantUnavailable");return;}
                if(Credited){CreditedOfferId=offer.id;try{WalletCredited?.Invoke();}catch(Exception){/* The durable grant remains recoverable if presentation fails. */}}
                var receipt=ledger.Read().directPurchaseReceipts.Single(r=>r.orderId==current.orderId&&r.purchaseId==current.purchaseId);
                store.AcknowledgeDirect(request,observed,receipt,Once<PayAvailability>(ack=>{
                    if(!ack.Succeeded||!ack.value.available){End(done,false,ack.error?.code??"AcknowledgementPending");return;}
                    try{ledger.MarkAcknowledged(current.orderId);}catch(Exception){End(done,false,"AcknowledgementJournalUnavailable");return;}
                    End(done,true);
                }));
            }));
        }
        // Shop-only, best-effort post-sale check. GetPurchases omits refunded
        // purchases, so absence from that list is never refund evidence.
        // The cursor lets successive Shop visits cover long receipt histories.
        public void AuditAcknowledged(int startCursor,int maxLookups,Action<int,int> done){
            if(done==null)throw new ArgumentNullException(nameof(done));
            if(Busy||auditBusy||maxLookups<=0||!store.Configured||!store.SdkCompiled){done(startCursor,0);return;}
            var profile=ledger.Read();var receipts=profile.directPurchaseReceipts
                .Where(r=>r.phase=="Acknowledged").Reverse().ToArray();
            if(receipts.Length==0){done(0,0);return;}
            int count=Math.Min(Math.Min(maxLookups,16),receipts.Length);
            // Always revisit the newest receipt. A purchase made after the
            // previous cursor was saved must not wait a full history rotation.
            int olderLength=receipts.Length-1;
            int start=olderLength==0?0:((startCursor%olderLength)+olderLength)%olderLength;
            var selected=new DirectPurchaseReceipt[count];selected[0]=receipts[0];
            for(int n=1;n<count;n++)selected[n]=receipts[1+(start+n-1)%olderLength];
            auditBusy=true;auditCancelled=false;
            AuditNext(profile,selected,start,olderLength,0,0,done);
        }
        void AuditNext(PlayerProfile snapshot,DirectPurchaseReceipt[] selected,int start,int olderLength,int checkedCount,int flagged,Action<int,int> done){
            if(checkedCount>=selected.Length||auditCancelled||Busy){
                int olderChecked=Math.Max(0,checkedCount-1);
                auditBusy=false;done(olderLength==0?0:(start+olderChecked)%olderLength,flagged);return;
            }
            var receipt=selected[checkedCount];
            var intent=snapshot.directPurchaseIntents.FirstOrDefault(i=>i.orderId==receipt.orderId);
            if(intent==null||intent.purchaseId!=receipt.purchaseId||intent.phase!="Acknowledged"||
                intent.storeProductId!=receipt.storeProductId||intent.amountMinor!=receipt.amountMinor||
                intent.sandbox!=receipt.sandbox||intent.invoiceId!=receipt.invoiceId){
                AuditNext(snapshot,selected,start,olderLength,checkedCount+1,flagged,done);return;
            }
            var request=DirectPurchaseLedger.Request(player,intent);
            store.GetPurchase(receipt.purchaseId,Once<PayPurchase>(result=>{
                var observed=result.value;
                if(result.Succeeded&&observed.MatchesDirect(request)&&
                    observed.locator.purchaseId==receipt.purchaseId&&observed.locator.invoiceId==receipt.invoiceId&&
                    observed.locator.sandbox==receipt.sandbox&&observed.currency=="RUB"&&
                    observed.amountMinor==receipt.amountMinor&&
                    (observed.status=="REFUNDED"||observed.status=="REVERSED")){
                    try{ledger.MarkRefundReview(receipt.purchaseId);flagged++;}
                    catch(Exception){/* Keep the receipt for the next audit. */}
                }
                AuditNext(snapshot,selected,start,olderLength,checkedCount+1,flagged,done);
            }));
        }
    }
}
