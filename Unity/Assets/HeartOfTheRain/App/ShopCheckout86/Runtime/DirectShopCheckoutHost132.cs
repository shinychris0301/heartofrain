using System;
using System.Collections.Concurrent;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.RuStore;
using UnityEngine;

namespace HeartOfTheRain.App.ShopCheckout86 {
    // Only the explicitly built local-economy channel can select this host.
    // It never creates an HTTP order or asks the game backend to credit a sale.
    [DisallowMultipleComponent] public sealed class DirectShopCheckoutHost132:MonoBehaviour {
        readonly ConcurrentQueue<Action> callbacks=new ConcurrentQueue<Action>();
        HomePage home;PlayerProfileHost profile;DirectPurchaseCoordinator flow;bool reading,canDefer,prewarming,backgroundRecovery,startupCatalogRequested;int displayedLocalDay;float nextDayCheck,nextAuditAt,nextDeferredScanAt,nextEmptyCatalogRetryAt;
        // A failed startup discovery (RuStore still binding, offline, signed out)
        // must not leave every pack Unavailable until the app restarts. Opening
        // a checkout surface retries only while no quote exists, at most this often.
        const float EmptyCatalogRetrySeconds=10f;
        public event Action Changed;
        public event Action Deferred;
        public bool Configured=>flow!=null;public bool Busy=>flow!=null&&flow.Busy;public bool Reading=>reading;public bool BackgroundRecovery=>backgroundRecovery;
        public bool Pending=>flow!=null&&flow.PendingProduct!=null;public string PendingProduct=>flow?.PendingProduct;
        public bool CanDefer=>canDefer&&flow!=null&&flow.CanDefer;
        public bool HasDeferred=>flow!=null&&flow.HasDeferred;
        public bool Credited=>flow!=null&&flow.Credited;public string CreditedOfferId=>flow?.CreditedOfferId;public string Error=>flow?.Error;
        public string Price(string id)=>flow?.Price(id);
        public string Eligibility(string id)=>flow?.Eligibility(id)??"Unavailable";
        public bool CanBuy(string id)=>flow!=null&&flow.CanBuy(id);
        public static DirectShopCheckoutHost132 Select(HomePage home){
#if HOTR_DIRECT_PAY132 && !HOTR_FIRST_MODERATION130
            if(!home)return null;var profile=home.GetComponent<PlayerProfileHost>();
            if(!profile||!profile.Ready||!profile.LocalEconomyMode)return null;
            var existing=home.GetComponent<DirectShopCheckoutHost132>();if(existing)return existing;
            var host=home.gameObject.AddComponent<DirectShopCheckoutHost132>();host.home=home;host.profile=profile;return host;
#else
            return null;
#endif
        }
        void Post(Action value){if(value!=null)callbacks.Enqueue(value);}
        static string SafeCode(string value){if(string.IsNullOrEmpty(value))return "OK";var code="";foreach(char c in value){if(code.Length>=48)break;if(c<128&&(char.IsLetterOrDigit(c)||c=='_'))code+=c;}return code.Length==0?"Other":code;}
        void Update(){for(int i=0;i<64&&callbacks.TryDequeue(out var callback);i++)callback();
            if(flow==null||Time.unscaledTime<nextDayCheck)return;nextDayCheck=Time.unscaledTime+15f;
            int day=flow.LocalDay;if(displayedLocalDay!=day){displayedLocalDay=day;Changed?.Invoke();}
            // Reconcile unresolved orders only while Home is visible. A Shop
            // tab switch must not start another provider scan or hold ad status.
            if(home&&home.PresentationInteractable&&!flow.Busy&&!Pending&&HasDeferred&&
               Time.realtimeSinceStartup>=nextDeferredScanAt)RecoverPendingAtHome();
        }
        void OnApplicationFocus(bool focused){if(focused)nextDeferredScanAt=0;}
        void Bind(){if(flow!=null)return;
            var ledger=new DirectPurchaseLedger(profile.Service);
            bool sandbox=false;
#if HOTR_DIRECT_SANDBOX132
            sandbox=true;
#endif
            flow=new DirectPurchaseCoordinator(ledger,new MainThreadStore(new RuStorePayAdapter(true),Post),sandbox);
            flow.WalletCredited+=()=>{profile.Refresh();Changed?.Invoke();};
            displayedLocalDay=flow.LocalDay;
        }
        // Deliver an interrupted purchase before optional Home catalog prewarming.
        // Recovery never waits for price discovery or asks the player to open Shop.
        public void RecoverPendingAtHome(){Bind();bool pending=Pending,deferred=!pending&&HasDeferred;
            if(flow.Busy||!pending&&(!deferred||Time.realtimeSinceStartup<nextDeferredScanAt))return;
            if(deferred)nextDeferredScanAt=Time.realtimeSinceStartup+120f;
            backgroundRecovery=true;flow.Recover((ok,error)=>{backgroundRecovery=false;
                if(deferred)nextDeferredScanAt=Time.realtimeSinceStartup+120f;
                if(flow.Credited)profile.Refresh();Changed?.Invoke();Prewarm();});
        }
        // Product discovery belongs to app startup, not to Shop navigation.
        // A purchase still obtains a fresh quote for its selected SKU at Buy.
        public void Prewarm(){Bind();if(flow==null||flow.Busy||Pending||startupCatalogRequested)return;
            startupCatalogRequested=true;if(flow.CatalogFresh)return;
            prewarming=true;flow.Refresh((ok,error)=>{prewarming=false;reading=false;Changed?.Invoke();AuditReceiptsIfDue();});
        }
        public void Show(){Bind();canDefer=false;reading=Pending||prewarming;Changed?.Invoke();
            // Recovery must not depend on product discovery or availability:
            // neither is needed to deliver an already completed purchase.
            if(Pending&&!flow.Busy)flow.Recover((recovered,why)=>{
                if(flow.Credited)profile.Refresh();
                canDefer=!recovered&&Pending&&flow.CanDefer;
                Changed?.Invoke();Prewarm();
            });
            else if(!flow.Busy&&!prewarming&&!flow.HasPrices&&Time.realtimeSinceStartup>=nextEmptyCatalogRetryAt){
                nextEmptyCatalogRetryAt=Time.realtimeSinceStartup+EmptyCatalogRetrySeconds;RefreshPrices();}
            // The bundled offer catalogue paints immediately. Once any quote is
            // loaded, no provider call is started by a tab switch, even after it ages.
            AuditReceiptsIfDue();
        }
        void RefreshPrices(){if(flow.Busy)return;reading=true;Changed?.Invoke();
            flow.Refresh((ok,error)=>{reading=false;Changed?.Invoke();AuditReceiptsIfDue();});}
        void AuditReceiptsIfDue(){
            if(!home||Time.realtimeSinceStartup<nextAuditAt||flow.Busy||Pending||HasDeferred)return;
            var shop=home.GetComponent<HeartOfTheRain.App.Shop.ShopPage>();if(!shop||!shop.IsVisible)return;
            nextAuditAt=Time.realtimeSinceStartup+300f;
            string key="HOTR_RUSTORE_AUDIT_CURSOR_v1_"+profile.Service.Read().playerId;
            flow.AuditAcknowledged(PlayerPrefs.GetInt(key,0),16,(next,flagged)=>{
                PlayerPrefs.SetInt(key,next);
#if HOTR_DIRECT_SANDBOX132
                Debug.Log("HOTR_DirectReceiptAudit refundFlags="+flagged);
#if UNITY_ANDROID && !UNITY_EDITOR
                try{using(var androidLog=new AndroidJavaClass("android.util.Log"))
                    androidLog.CallStatic<int>("e","HOTR_QA","receiptAuditRefundFlags="+flagged);}
                catch(Exception){/* QA observation must not interrupt the Shop. */}
#endif
#endif
                if(flagged>0){profile.Refresh();Changed?.Invoke();}
            });
        }
        public void Request(string action){if(string.IsNullOrEmpty(action))return;Bind();
            if(action=="checkout:retry"){canDefer=false;if(Pending||HasDeferred){
                if(!Pending)nextDeferredScanAt=Time.realtimeSinceStartup+120f;
                flow.Recover((ok,error)=>{if(flow.Credited)profile.Refresh();
#if HOTR_DIRECT_SANDBOX132
                canDefer=!ok&&Pending&&flow.CanDefer;
                Debug.Log("HOTR_DirectRecovery code="+SafeCode(error)+" hasLocator="+flow.PendingHasLocator);
#else
                canDefer=!ok&&Pending&&flow.CanDefer;
#endif
                Changed?.Invoke();});}else RefreshPrices();Changed?.Invoke();return;}
            if(action=="checkout:defer"){
                if(canDefer){canDefer=false;flow.DeferUnmatched((ok,error)=>{
                    if(ok)Deferred?.Invoke();Changed?.Invoke();
                });Changed?.Invoke();}
                return;
            }
            const string prefix="checkout:buy:";if(!action.StartsWith(prefix,StringComparison.Ordinal))return;
            flow.Buy(action.Substring(prefix.Length),(ok,error)=>{if(flow.Credited)profile.Refresh();Changed?.Invoke();});Changed?.Invoke();
        }
        sealed class MainThreadStore:IDirectPurchaseStore {
            readonly IDirectPurchaseStore inner;readonly Action<Action> post;
            public MainThreadStore(IDirectPurchaseStore inner,Action<Action> post){this.inner=inner;this.post=post;}
            Action<PayReply<T>> Marshal<T>(Action<PayReply<T>> done)where T:class=>value=>post(()=>done(value));
            public bool SdkCompiled=>inner.SdkCompiled;public bool Configured=>inner.Configured;
            public void GetPurchaseAvailability(Action<PayReply<PayAvailability>> done)=>inner.GetPurchaseAvailability(Marshal(done));
            public void GetProducts(string[] ids,Action<PayReply<PayProduct[]>> done)=>inner.GetProducts(ids,Marshal(done));
            public void PurchaseDirect(PayRequest request,Action<PayReply<PayLocator>> done)=>inner.PurchaseDirect(request,Marshal(done));
            public void GetPurchase(string id,Action<PayReply<PayPurchase>> done)=>inner.GetPurchase(id,Marshal(done));
            public void GetPurchases(Action<PayReply<PayPurchase[]>> done)=>inner.GetPurchases(Marshal(done));
            public void AcknowledgeDirect(PayRequest request,PayPurchase purchase,DirectPurchaseReceipt receipt,Action<PayReply<PayAvailability>> done)=>inner.AcknowledgeDirect(request,purchase,receipt,Marshal(done));
        }
    }
}
