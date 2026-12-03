#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.ShopCheckout86;
using HeartOfTheRain.App.Shop;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.App.RuStore.Editor {
    public static class DirectPurchase132Verification {
        public static void EnableIsolatedSandboxDefines(){
            string expected=Environment.GetEnvironmentVariable("HOTR_DIRECT132_CLONE");
            if(string.IsNullOrEmpty(expected)||Path.GetFullPath(expected).TrimEnd(Path.DirectorySeparatorChar)!=Path.GetFullPath(Directory.GetCurrentDirectory()).TrimEnd(Path.DirectorySeparatorChar))
                throw new InvalidOperationException("IsolatedCloneRequired");
            string defines="HOTR_DIRECT_PAY132;HOTR_DIRECT_SANDBOX132";
            if(Directory.Exists(Path.Combine(expected,"Assets","RustoreSDK")))defines+=";HOTR_RUSTORE_PAY";
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,defines);
        }
        sealed class FakeStore:IDirectPurchaseStore {
            public bool SdkCompiled=>true;public bool Configured=>true;
            public bool ackFails,callbackLost,wrongPrice,doubleCallback,emptyPurchases,purchaseListFails,productReadFails,preflightRejected,livePurchase,omitOrderId,omitPayload;public int observedPriceDelta,lastProductCount;public string status="CONFIRMED",productType,purchaseType="ONE_STEP";public int purchaseCalls,ackCalls,lookups,purchaseListReads,productReads;
            public PayRequest request;public string purchaseId=Guid.NewGuid().ToString("D");
            public void GetPurchaseAvailability(Action<PayReply<PayAvailability>> done)=>done(PayReply<PayAvailability>.Ok(new PayAvailability(true)));
            public void GetProducts(string[] ids,Action<PayReply<PayProduct[]>> done){productReads++;lastProductCount=ids.Length;if(productReadFails){done(PayReply<PayProduct[]>.Fail("ProductReadFailed"));return;}done(PayReply<PayProduct[]>.Ok(DirectPurchaseCatalog.Offers.Where(o=>ids.Contains(o.sku)).Select(o=>new PayProduct(o.sku,"99 RUB","RUB",o.amountMinor+(wrongPrice?100:0),productType??o.productType??"CONSUMABLE_PRODUCT")).ToArray()));}
            public void PurchaseDirect(PayRequest value,Action<PayReply<PayLocator>> done){if(preflightRejected){done(PayReply<PayLocator>.Fail("RuStoreUserUnauthorized"));return;}purchaseCalls++;request=value;
                if(callbackLost){done(PayReply<PayLocator>.Fail("SyntheticCallbackLost",true));return;}
                done(PayReply<PayLocator>.Ok(Locator()));if(doubleCallback)done(PayReply<PayLocator>.Ok(Locator()));
            }
            PayLocator Locator()=>new PayLocator(purchaseId,"123456",omitOrderId?null:request.orderId,request.productId,1,livePurchase?false:request.sandbox);
            PayPurchase Purchase()=>new PayPurchase(Locator(),omitPayload?null:request.developerPayload,status,purchaseType,"NOT_ACKNOWLEDGED","CONSUMABLE_PRODUCT",DirectPurchaseCatalog.Offers.Single(o=>o.sku==request.productId).amountMinor+observedPriceDelta,"RUB");
            public void GetPurchase(string id,Action<PayReply<PayPurchase>> done){lookups++;done(id==purchaseId?PayReply<PayPurchase>.Ok(Purchase()):PayReply<PayPurchase>.Fail("Unknown"));}
            public void GetPurchases(Action<PayReply<PayPurchase[]>> done){purchaseListReads++;done(purchaseListFails?PayReply<PayPurchase[]>.Fail("PurchaseRecoveryUnavailable"):PayReply<PayPurchase[]>.Ok(emptyPurchases||request==null?new PayPurchase[0]:new[]{Purchase()}));}
            public void AcknowledgeDirect(PayRequest r,PayPurchase p,DirectPurchaseReceipt receipt,Action<PayReply<PayAvailability>> done){ackCalls++;done(ackFails?PayReply<PayAvailability>.Fail("SyntheticAckFailure",true):PayReply<PayAvailability>.Ok(new PayAvailability(true)));}
            public void ConfirmTwoStep(PayRequest r,PayPurchase p,PayCaptureAuthorization a,Action<PayReply<PayAvailability>> d)=>throw new InvalidOperationException();
        }
        static int checks;static void Check(bool yes,string name){checks++;if(!yes)throw new InvalidOperationException(name);}
        // Native compile and installation smoke only. This verification package
        // is not registered in RuStore Console and cannot test a real charge.
        public static void BuildAndroidSmoke(){
            string project=Path.GetFullPath(Directory.GetCurrentDirectory()).TrimEnd(Path.DirectorySeparatorChar);
            string pinned=Environment.GetEnvironmentVariable("HOTR_DIRECT132_CLONE");
            string output=Environment.GetEnvironmentVariable("HOTR_DIRECT132_APK");
            if(string.IsNullOrEmpty(pinned)||!string.Equals(project,Path.GetFullPath(pinned).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase)||
                string.IsNullOrEmpty(output)||!Path.GetFullPath(output).StartsWith(project+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("PinnedDirect132VerificationCloneRequired");
            string[] defines=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android||
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)!="com.heartoftherain.directsmoke"||
                !new[]{"HOTR_DIRECT_PAY132","HOTR_DIRECT_SANDBOX132","HOTR_RUSTORE_PAY"}.All(defines.Contains)||
                defines.Contains("HOTR_FIRST_MODERATION130")||defines.Contains("HOTR_PRODUCTION122"))
                throw new BuildFailedException("Direct132SmokeProfileInvalid");
            if(File.Exists(output))throw new BuildFailedException("FreshSmokeApkRequired");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=output,target=BuildTarget.Android,options=BuildOptions.Development});
            bool ok=report.summary.result==BuildResult.Succeeded&&report.summary.totalErrors==0&&File.Exists(output);
            Debug.Log("HOTR Direct132 Android smoke "+(ok?"PASS":"FAIL")+" warnings="+report.summary.totalWarnings);
            if(!ok)throw new BuildFailedException("Direct132AndroidSmokeFailed");
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        static DirectPurchaseCoordinator Ready(DirectPurchaseLedger ledger,FakeStore store){var flow=new DirectPurchaseCoordinator(ledger,store,true);bool ok=false;flow.Refresh((value,error)=>ok=value);Check(ok,"SDKProductsReady");return flow;}
        [MenuItem("Heart of the Rain/Verification/Direct Purchase 132")]
        public static void Run(){checks=0;string root=Path.Combine(Path.GetTempPath(),"hotr-direct132-"+Guid.NewGuid().ToString("N"));
            try{
                var slide=new ShopCarouselMotion();slide.Reset(3,0);slide.BeginDrag();slide.Drag(.9f);slide.EndDrag();
                Check(slide.Index==1&&slide.Sliding,"CarouselCommitsVisibleSkuAtDragEnd");
                slide.Tick(.5f,false,false);Check(slide.Index==1&&!slide.Sliding&&Math.Abs(slide.Position-2)<.001f,"CarouselSettlesToCommittedSku");
                int originalLocale=GameLocale.Current;
                try{GameLocale.Select(4);Check(CheckoutText86.T("buy")=="Купить"&&CheckoutText86.DeviceOnlyNote().Contains("Покупки"),"RussianDirectShopCopy");}
                finally{GameLocale.Select(originalLocale);}
                Check(DirectPurchaseCatalog.Offers.Select(o=>o.id+":"+o.amountMinor).SequenceEqual(new[]{
                    "coins-1000:9900","coins-5000:29900","coins-10000:49900","coins-25000:89900",
                    "coins-50000:159900","coins-100000:299900","wellkeeper:9900","rainy-day:19900",
                    "rainlight:29900","village:39900","festival:59900","keepers:99900"}),"OwnerApprovedRubPriceTable");
                var repository=new FileProfileRepository(root,()=>PlayerProfile.New(new[]{5,5,3,2}));var ledger=new DirectPurchaseLedger(new ProfileService(repository));var store=new FakeStore();
                var flow=Ready(ledger,store);Check(store.lastProductCount==12&&flow.CatalogFresh,"AllTwelveProductsRequestedAndFreshInProcess");int before=ledger.Read().coins;bool delivered=false;
                flow.Buy("coins-1000",(ok,error)=>delivered=ok);Check(delivered,"ConfirmedPurchaseDelivered");
                Check(ledger.Read().coins==before+1000&&ledger.Read().directPurchaseReceipts.Count==1&&store.purchaseCalls==1&&store.lookups==1&&store.ackCalls==1,"OneAtomicGrantAndAck");
                var receipt=ledger.Read().directPurchaseReceipts.Single();Check(receipt.phase=="Acknowledged","DurableAcknowledgement");
                Check(!ledger.Credit(receipt.orderId,new PayPurchase(new PayLocator(receipt.purchaseId,receipt.invoiceId,receipt.orderId,receipt.storeProductId,1,true),store.request.developerPayload,"CONFIRMED","ONE_STEP","ACKNOWLEDGED","CONSUMABLE_PRODUCT",receipt.amountMinor,"RUB")),"DuplicateReceiptNoGrant");
                Check(new FileProfileRepository(root,()=>throw new Exception()).Read().coins==before+1000,"DiskRestartRetainsGrant");
                var liveLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var liveStore=new FakeStore{livePurchase=true};
                var liveFlow=new DirectPurchaseCoordinator(liveLedger,liveStore,false);bool liveReady=false,liveDelivered=false;
                liveFlow.Refresh((ok,error)=>liveReady=ok);Check(liveReady,"LiveCatalogFetched");
                liveFlow.Buy("coins-1000",(ok,error)=>liveDelivered=ok);
                Check(liveDelivered&&!liveStore.request.sandbox&&liveLedger.Read().directPurchaseReceipts.Single().sandbox==false,
                    "LivePurchaseIntentAndReceiptAreNotSandbox");
                Check(liveLedger.Read().coins==2250&&liveStore.ackCalls==1,"LivePurchaseCreditsOnceAndAcknowledges");
                liveFlow.Recover((ok,error)=>Check(ok,"LiveRecoveryCompletes"));
                Check(liveLedger.Read().coins==2250&&liveLedger.Read().directPurchaseReceipts.Count==1,"LiveRecoveryNeverGrantsTwice");
                var lost=new FakeStore{callbackLost=true,ackFails=true};var resumed=Ready(ledger,lost);resumed.Buy("village",(ok,error)=>Check(!ok,"CallbackLostRemainsPending"));
                Check(ledger.Read().directPurchaseReceipts.Count==1&&lost.purchaseCalls==1,"CallbackLossDoesNotGrantOrRepurchase");
                resumed.Recover((ok,error)=>Check(!ok&&error=="SyntheticAckFailure","AckFailureRecoverable"));
                Check(ledger.Read().coins==before+6000&&ledger.Read().directPurchaseReceipts.Count==2&&lost.purchaseCalls==1,"RecoveryCreditsOnceWithoutPurchase");
                lost.ackFails=false;new DirectPurchaseCoordinator(new DirectPurchaseLedger(new ProfileService(new FileProfileRepository(root,()=>throw new Exception()))),lost,true)
                    .Recover((ok,error)=>Check(ok,"RestartAcknowledgesExistingGrant"));
                Check(ledger.Read().coins==before+6000&&lost.purchaseCalls==1,"AckRetryNoSecondGrant");
                var held=new FakeStore{status="PAID"};var heldFlow=Ready(ledger,held);heldFlow.Buy("coins-5000",(ok,error)=>Check(!ok&&error=="PaymentHeld","PaidHoldNoGrant"));
                Check(ledger.Read().coins==before+6000,"PaidHoldBalanceUnchanged");held.status="CONFIRMED";heldFlow.Recover((ok,error)=>Check(ok,"PaidHoldLaterConfirmed"));
                Check(ledger.Read().coins==before+11000,"HeldPurchaseCreditedOnce");
                var mismatch=new FakeStore{wrongPrice=true};var mismatchFlow=Ready(ledger,mismatch);Check(mismatchFlow.Price("coins-1000")==null,"PriceMismatchNotQuoted");
                mismatchFlow.Buy("coins-1000",(ok,error)=>Check(!ok,"PriceMismatchCannotBuy"));Check(mismatch.purchaseCalls==0,"NoSDKDispatchOnPriceMismatch");
                var changedStore=new FakeStore();var changedLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var changedFlow=Ready(changedLedger,changedStore);Check(changedFlow.CatalogFresh&&changedFlow.Price("coins-1000")!=null,"PrewarmedQuoteIsDisplayOnly");
                changedStore.wrongPrice=true;changedFlow.Buy("coins-1000",(ok,error)=>Check(!ok&&error=="ProductPriceChanged","PrewarmedQuoteRecheckedAtBuy"));
                Check(changedStore.purchaseCalls==0&&changedLedger.Read().coins==1250&&changedLedger.Pending()==null,"ChangedPriceCannotDispatchOrMutateWallet");
                var launchStore=new FakeStore();var launchLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var launchFlow=new DirectPurchaseCoordinator(launchLedger,launchStore,true);
                var launchObject=new GameObject("LaunchCatalogVerification");
                try{
                    var launchHost=launchObject.AddComponent<DirectShopCheckoutHost132>();
                    typeof(DirectShopCheckoutHost132).GetField("flow",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(launchHost,launchFlow);
                    launchHost.Prewarm();launchHost.Prewarm();Check(launchStore.productReads==1&&launchHost.Price("coins-1000")!=null,"StartupReadsProductsOnce");
                    typeof(DirectPurchaseCoordinator).GetField("quotedAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(launchFlow,
                        System.Diagnostics.Stopwatch.GetTimestamp()-System.Diagnostics.Stopwatch.Frequency*121L);
                    launchHost.Show();launchHost.Show();Check(launchStore.productReads==1&&launchHost.Price("coins-1000")!=null,"ShopReentryUsesLoadedCatalogEvenAfterQuoteAges");
                    launchHost.Request("checkout:retry");Check(launchStore.productReads==2,"ExplicitPriceRetryFetchesOnce");
                    launchStore.productReadFails=true;launchHost.Request("checkout:retry");
                    Check(launchStore.productReads==3&&launchHost.Price("coins-1000")!=null,"FailedRefreshKeepsLastVerifiedDisplayPrice");
                    launchStore.productReadFails=false;launchStore.wrongPrice=true;launchHost.Request("checkout:retry");
                    Check(launchHost.Price("coins-1000")==null&&!launchFlow.CanBuy("coins-1000"),"ChangedUnapprovedPriceRemovesOldQuote");
                }finally{UnityEngine.Object.DestroyImmediate(launchObject);}
                // Startup discovery can fail while RuStore is still binding. The coin
                // shop opened from Play On has no retry button, so opening it must retry.
                var emptyStore=new FakeStore{productReadFails=true};var emptyLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var emptyFlow=new DirectPurchaseCoordinator(emptyLedger,emptyStore,true);var emptyObject=new GameObject("EmptyCatalogRetryVerification");
                try{
                    var emptyHost=emptyObject.AddComponent<DirectShopCheckoutHost132>();
                    typeof(DirectShopCheckoutHost132).GetField("flow",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(emptyHost,emptyFlow);
                    emptyHost.Prewarm();Check(emptyStore.productReads==1&&!emptyFlow.HasPrices&&!emptyFlow.CanBuy("coins-1000"),"FailedStartupDiscoveryLeavesNoQuote");
                    emptyHost.Show();Check(emptyStore.productReads==2,"CheckoutOpenRetriesFailedStartupDiscovery");
                    emptyHost.Show();Check(emptyStore.productReads==2,"EmptyCatalogRetryIsThrottled");
                    emptyStore.productReadFails=false;
                    typeof(DirectShopCheckoutHost132).GetField("nextEmptyCatalogRetryAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(emptyHost,0f);
                    emptyHost.Show();Check(emptyStore.productReads==3&&emptyHost.Price("coins-1000")!=null&&emptyFlow.CanBuy("coins-1000"),"RetriedDiscoveryEnablesPurchase");
                    emptyHost.Show();emptyHost.Show();Check(emptyStore.productReads==3,"LoadedCatalogStopsOpenRetries");
                }finally{UnityEngine.Object.DestroyImmediate(emptyObject);}
                var builtInSession=new ShopSession(new ShopCatalog{schemaVersion=2,isPreview=false,offers=new[]{new ShopOffer{
                    id="coins-1000",title="1,000 Coins",section="coins",art="RewardCoin",coins=1000,priceLabel="99 ₽",available=true}}});
                var offlineView=new CheckoutUiState86{configured=true,deviceOnly=true,sandbox=false,price=_=>null,canBuy=_=>false};
                var offlineFrame=ShopLayout.Build(360,640,builtInSession,1250);ShopCheckoutUi86.Apply(offlineFrame,builtInSession,offlineView);
                Check(offlineFrame.content.elements.Single(e=>e.id=="preview-note").text==CheckoutText86.DeviceOnlyNote(),"DirectShopFooterDoesNotClaimSamplePrices");
                Check(offlineFrame.content.elements.Single(e=>e.id=="offer-coins-1000-view-label").text=="99 ₽","BundledPricePaintsWithoutNetwork");
                Check(builtInSession.Open("coins-1000"),"OfflineOfferCanOpenForInspection");
                var offlineDetail=ShopLayout.Build(360,640,builtInSession,1250);ShopCheckoutUi86.Apply(offlineDetail,builtInSession,offlineView);
                Check(offlineDetail.overlay.elements.Single(e=>e.id=="detail-price").text=="99 ₽"&&
                    offlineDetail.overlay.elements.Single(e=>e.id=="detail-price-note").text==CheckoutText86.BundledPriceNote()&&
                    offlineDetail.overlay.elements.Single(e=>e.id=="detail-back").action=="checkout:retry","BundledPriceIsDisplayOnlyUntilProviderCheck");
                var wrongType=new FakeStore{productType="NON_CONSUMABLE_PRODUCT"};var wrongTypeFlow=Ready(ledger,wrongType);
                Check(wrongTypeFlow.Price("coins-1000")==null,"NonConsumableCatalogRejected");
                wrongTypeFlow.Buy("coins-1000",(ok,error)=>Check(!ok,"NonConsumableCannotBuy"));Check(wrongType.purchaseCalls==0,"NoSDKDispatchForWrongType");
                var last=ledger.Read().directPurchaseReceipts.Last();ledger.MarkRefundReview(last.purchaseId);Check(ledger.Read().directPurchaseReceipts.Last().phase=="RefundReview","RefundFlagDurable");
                var auditLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var auditStore=new FakeStore();var auditFlow=Ready(auditLedger,auditStore);
                auditFlow.Buy("coins-1000",(ok,error)=>Check(ok,"AuditFixturePurchaseDelivered"));
                int auditBalance=auditLedger.Read().coins;int auditLookups=auditStore.lookups;
                auditStore.status="REFUNDING";
                auditFlow.AuditAcknowledged(0,16,(next,flagged)=>Check(flagged==0,"RefundInProgressNotFinal"));
                Check(auditLedger.Read().directPurchaseReceipts.Single().phase=="Acknowledged","RefundInProgressKeepsReceipt");
                auditStore.status="REFUNDED";auditStore.observedPriceDelta=100;
                auditFlow.AuditAcknowledged(0,16,(next,flagged)=>Check(flagged==0,"RefundPriceMismatchNotTrusted"));
                Check(auditLedger.Read().directPurchaseReceipts.Single().phase=="Acknowledged","RefundPriceMismatchKeepsReceipt");
                auditStore.observedPriceDelta=0;
                auditFlow.AuditAcknowledged(0,16,(next,flagged)=>Check(next==0&&flagged==1,"RefundDetectedByBoundGetPurchase"));
                Check(auditStore.lookups==auditLookups+3&&auditLedger.Read().directPurchaseReceipts.Single().phase=="RefundReview"&&
                    auditLedger.Read().directPurchaseIntents.Single().phase=="RefundReview","RefundReviewDurable");
                Check(auditLedger.Read().coins==auditBalance,"RefundDoesNotSilentlyClawBackWallet");
                auditFlow.AuditAcknowledged(0,16,(next,flagged)=>Check(flagged==0,"ReviewedReceiptNotReaudited"));
                Check(auditStore.lookups==auditLookups+3,"ReviewedReceiptNoExtraLookup");
                var reversedLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var reversedStore=new FakeStore();var reversedFlow=Ready(reversedLedger,reversedStore);
                reversedFlow.Buy("coins-1000",(ok,error)=>Check(ok,"ReversalFixturePurchaseDelivered"));
                reversedStore.status="REVERSED";
                reversedFlow.AuditAcknowledged(0,1,(next,flagged)=>Check(flagged==1,"ReversalDetected"));
                Check(reversedLedger.Read().coins==2250,"ReversalDoesNotSilentlyClawBackWallet");
                var refundLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var refundStore=new FakeStore{callbackLost=true};var refundFlow=Ready(refundLedger,refundStore);int refundCoins=refundLedger.Read().coins;
                refundFlow.Buy("coins-1000",(ok,error)=>Check(!ok,"UncreditedRefundFixtureLosesCallback"));
                Check(refundLedger.Pending()!=null&&!refundFlow.CanBuy("coins-1000"),"UncreditedRefundFixtureHoldsShop");
                refundStore.callbackLost=false;refundStore.status="REFUNDED";
                refundFlow.Recover((ok,error)=>Check(!ok&&error=="RefundReview","UncreditedRefundReported"));
                Check(refundLedger.Pending()==null&&refundFlow.CanBuy("coins-1000"),"UncreditedRefundReleasesShop");
                Check(refundLedger.Read().coins==refundCoins&&refundLedger.Read().directPurchaseReceipts.Count==0&&
                    refundLedger.Read().directPurchaseIntents.Single().phase=="RefundReview","UncreditedRefundGrantsNothing");
                refundFlow.Recover((ok,error)=>Check(ok,"ClosedRefundNotRecheckedOnNextLaunch"));
                var rotatingLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var rotatingStore=new FakeStore();var rotatingFlow=Ready(rotatingLedger,rotatingStore);
                for(int n=0;n<3;n++){rotatingStore.purchaseId=Guid.NewGuid().ToString("D");
                    rotatingFlow.Buy("coins-1000",(ok,error)=>Check(ok,"RotatingAuditFixturePurchase"));}
                string latestPurchase=rotatingLedger.Read().directPurchaseReceipts.Last().purchaseId;
                rotatingStore.status="REFUNDED";
                rotatingFlow.AuditAcknowledged(1,2,(next,flagged)=>Check(flagged==1&&next==0,"NewestReceiptAuditedBeforeOlderCursor"));
                Check(rotatingLedger.Read().directPurchaseReceipts.Single(r=>r.purchaseId==latestPurchase).phase=="RefundReview"&&
                    rotatingLedger.Read().coins==4250,"NewestRefundFlaggedWithoutClawback");
                Check(DirectPurchaseCatalog.Offers.Length==12&&DirectPurchaseCatalog.Offers.Count(o=>o.dailyLimit)==3&&
                    DirectPurchaseCatalog.Offers.All(o=>o.purchasable&&o.productType=="CONSUMABLE_PRODUCT"),"DailySpecialsRequireConsumableProducts");
                var specials=Ready(ledger,new FakeStore());Check(specials.Price("wellkeeper")!=null&&specials.Price("rainy-day")!=null&&specials.Price("rainlight")!=null,"SpecialPricesFromProvider");
                Check(specials.CanBuy("wellkeeper")&&specials.CanBuy("rainy-day")&&specials.CanBuy("rainlight"),"EachSpecialInitiallyEligible");
                var wrongSpecialType=Ready(new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2})))),new FakeStore{productType="NON_CONSUMABLE_PRODUCT"});
                Check(wrongSpecialType.Price("wellkeeper")==null&&!wrongSpecialType.CanBuy("wellkeeper"),"NonConsumableSpecialNeverStartsCheckout");
                foreach(var offer in DirectPurchaseCatalog.Offers.Where(o=>o.purchasable)){
                    var stock=new[]{5,5,3,2};var p=PlayerProfile.New(stock);var matrixLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(p)));
                    var matrixStore=new FakeStore{doubleCallback=true};var matrixFlow=Ready(matrixLedger,matrixStore);bool matrixOk=false;
                    matrixFlow.Buy(offer.id,(ok,error)=>matrixOk=ok);var after=matrixLedger.Read();
                    Check(matrixOk&&after.coins==1250+offer.grant.coins&&after.directPurchaseReceipts.Count==1&&matrixStore.ackCalls==1,"ProductCreditsOnce_"+offer.id);
                    Check(matrixFlow.CreditedOfferId==offer.id,"ConfirmedOfferIdentity_"+offer.id);
                    Check(after.starting.SequenceEqual(stock.Select((n,index)=>n+offer.grant.starting[index]))&&
                        after.tools.SequenceEqual(new[]{3,3,3,3}.Select((n,index)=>n+offer.grant.tools[index])),"FullGrant_"+offer.id);
                }
                var slowAckStore=new FakeStore{ackFails=true,purchaseType="UNDEFINED"};
                var slowAckLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var slowAckFlow=Ready(slowAckLedger,slowAckStore);int balanceAtGrant=0;
                slowAckFlow.WalletCredited+=()=>balanceAtGrant=slowAckLedger.Read().coins;
                slowAckFlow.Buy("coins-1000",(ok,error)=>Check(!ok&&error=="SyntheticAckFailure","AckFailureAfterDurableGrant"));
                Check(balanceAtGrant==2250&&slowAckLedger.Read().coins==2250&&slowAckLedger.Pending()!=null,"WalletVisibleBeforeProviderAck");
                slowAckStore.ackFails=false;slowAckFlow.Recover((ok,error)=>Check(ok,"AckRetryFinishesWithoutSecondGrant"));
                Check(slowAckLedger.Read().coins==2250&&slowAckLedger.Read().directPurchaseReceipts.Count==1,"AckRetryNeverDuplicatesCoins");
                foreach(var omitOrder in new[]{false,true})foreach(var omitDeveloper in new[]{false,true}){
                    var nullableStore=new FakeStore{omitOrderId=omitOrder,omitPayload=omitDeveloper};
                    var nullableLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                    var nullableFlow=Ready(nullableLedger,nullableStore);bool succeeded=false;
                    nullableFlow.Buy("coins-1000",(ok,error)=>succeeded=ok);
                    Check(succeeded==!(omitOrder&&omitDeveloper),"NullableProviderFieldsRequireOneOrderProof");
                    Check(nullableLedger.Read().coins==(succeeded?2250:1250),"NullableProviderFieldsDoNotInventCredit");
                }
                var localInstant=new DateTimeOffset(2026,11,2,23,30,0,TimeSpan.FromHours(10));
                string dailyPath=Path.Combine(root,"special-daily");
                var dailyService=new ProfileService(new FileProfileRepository(dailyPath,()=>PlayerProfile.New(new[]{5,5,3,2})));
                var dailyLedger=new DirectPurchaseLedger(dailyService,()=>localInstant);var dailyStore=new FakeStore();var dailyFlow=Ready(dailyLedger,dailyStore);
                dailyFlow.Buy("wellkeeper",(ok,error)=>Check(ok,"FirstSpecialPurchaseConfirmed"));
                Check(dailyLedger.Read().directPurchaseReceipts.Single().localDay==20261102&&dailyLedger.Read().coins==3250,"SpecialDayFrozenWithAtomicGrant");
                dailyFlow.Buy("wellkeeper",(ok,error)=>Check(!ok&&error=="SpecialDailyLimitReached","SecondSameDayPurchaseRefused"));
                Check(dailyStore.purchaseCalls==1&&dailyLedger.Pending()==null,"DailyLimitStopsSdkDispatch");
                bool bypass=false;try{dailyLedger.Begin(DirectPurchaseCatalog.Find("wellkeeper"),true);}catch(InvalidOperationException e){bypass=e.Message=="SpecialDailyLimitReached";}
                Check(bypass,"DailyLimitCannotBypassCoordinator");
                var reopenedService=new ProfileService(new FileProfileRepository(dailyPath,()=>throw new Exception("SavedProfileExpected")));
                var reopenedLedger=new DirectPurchaseLedger(reopenedService,()=>localInstant);var reopenedStore=new FakeStore();var reopenedFlow=Ready(reopenedLedger,reopenedStore);
                Check(!reopenedFlow.CanBuy("wellkeeper")&&reopenedFlow.Eligibility("wellkeeper")=="PurchasedToday","DailyLimitSurvivesRestart");
                reopenedFlow.Buy("rainy-day",(ok,error)=>Check(ok,"DifferentSpecialAllowedSameDay"));
                Check(reopenedLedger.Read().directPurchaseReceipts.Count==2&&reopenedLedger.Read().coins==6750,"EachSpecialHasIndependentLimit");
                localInstant=new DateTimeOffset(2026,11,2,22,0,0,TimeSpan.FromHours(10));
                Check(!reopenedFlow.CanBuy("wellkeeper"),"ClockRollbackCannotReopenDailySpecial");
                localInstant=new DateTimeOffset(2026,11,3,0,5,0,TimeSpan.FromHours(10));
                Check(reopenedFlow.CanBuy("wellkeeper")&&reopenedFlow.Eligibility("wellkeeper")=="Available","LocalMidnightReopensSpecial");
                reopenedStore.purchaseId=Guid.NewGuid().ToString("D");
                reopenedFlow.Buy("wellkeeper",(ok,error)=>Check(ok,"NextLocalDayPurchaseConfirmed"));
                Check(reopenedLedger.Read().directPurchaseReceipts.Count(r=>r.productId=="wellkeeper")==2&&
                    reopenedLedger.Read().directPurchaseReceipts.Last().localDay==20261103&&reopenedLedger.Read().coins==8750,"NextDayGrantExactlyOnce");
                var cancelledSpecialStore=new FakeStore{status="CANCELLED"};var cancelledSpecialLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))),()=>localInstant);
                var cancelledSpecialFlow=Ready(cancelledSpecialLedger,cancelledSpecialStore);
                cancelledSpecialFlow.Buy("rainlight",(ok,error)=>Check(!ok&&error=="PurchaseNotCompleted","CancelledSpecialDoesNotCount"));
                Check(cancelledSpecialFlow.CanBuy("rainlight")&&cancelledSpecialLedger.Read().directPurchaseReceipts.Count==0,"CancelledSpecialCanRetrySameDay");
                cancelledSpecialStore.status="CONFIRMED";cancelledSpecialStore.purchaseId=Guid.NewGuid().ToString("D");
                cancelledSpecialFlow.Buy("rainlight",(ok,error)=>Check(ok,"CancelledSpecialRetryConfirmed"));
                Check(cancelledSpecialLedger.Read().directPurchaseReceipts.Single().localDay==20261103&&cancelledSpecialStore.purchaseCalls==2,"RetryConsumesDailySlotOnlyAfterGrant");
                var deferredSpecialStore=new FakeStore{emptyPurchases=true};
                var deferredSpecialLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))),()=>localInstant);
                var deferredSpecialIntent=deferredSpecialLedger.Begin(DirectPurchaseCatalog.Find("rainlight"),true);
                deferredSpecialLedger.MarkDispatched(deferredSpecialIntent.orderId);deferredSpecialLedger.MarkUnknown(deferredSpecialIntent.orderId);
                var deferredSpecialFlow=Ready(deferredSpecialLedger,deferredSpecialStore);
                deferredSpecialFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseOutcomeUnknown","SpecialUnknownNeedsProviderCheck"));
                deferredSpecialFlow.DeferUnmatched((ok,error)=>Check(ok,"SpecialCanBeDeferredWithoutLosingOrder"));
                Check(!deferredSpecialFlow.CanBuy("rainlight")&&deferredSpecialFlow.Eligibility("rainlight")=="PendingEarlierPurchase","DeferredSpecialCannotDoublePurchaseSameDay");
                bool deferredBypass=false;try{deferredSpecialLedger.Begin(DirectPurchaseCatalog.Find("rainlight"),true);}catch(InvalidOperationException e){deferredBypass=e.Message=="SpecialPurchaseUnresolved";}
                Check(deferredBypass,"DeferredSpecialLimitCannotBypassCoordinator");
                Check(deferredSpecialFlow.CanBuy("coins-1000"),"OtherOffersAvailableWhileSpecialDeferred");
                var failedRepository=new FileProfileRepository(Path.Combine(root,"atomic"),()=>PlayerProfile.New(new[]{5,5,3,2}));
                var atomicLedger=new DirectPurchaseLedger(new ProfileService(failedRepository));var atomicStore=new FakeStore();var atomicFlow=Ready(atomicLedger,atomicStore);
                failedRepository.Checkpoint=phase=>{if(phase=="TempFlushed")throw new IOException("SyntheticPowerLossBeforeCommit");};
                atomicFlow.Buy("coins-1000",(ok,error)=>Check(!ok&&error=="PurchaseJournalUnavailable","IntentWriteFailureStopsSdk"));
                Check(atomicStore.purchaseCalls==0&&atomicLedger.Read().directPurchaseReceipts.Count==0,"NoPaymentBeforeDurableDispatch");
                failedRepository.Checkpoint=null;
                atomicFlow.Recover((ok,error)=>Check(ok,"UnsentIntentClearedOnRecovery"));
                Check(atomicLedger.Pending()==null&&atomicStore.purchaseCalls==0,"UnsentRecoveryCannotStartPayment");
                var secondRepository=new FileProfileRepository(Path.Combine(root,"second-commit"),()=>PlayerProfile.New(new[]{5,5,3,2}));
                var secondLedger=new DirectPurchaseLedger(new ProfileService(secondRepository));var secondStore=new FakeStore();var secondFlow=Ready(secondLedger,secondStore);
                int flushed=0;secondRepository.Checkpoint=phase=>{if(phase=="TempFlushed"&&++flushed==2)throw new IOException("SyntheticDispatchCommitFailure");};
                secondFlow.Buy("coins-1000",(ok,error)=>Check(!ok&&error=="PurchaseJournalUnavailable","DispatchWriteFailureStopsSdk"));
                Check(secondStore.purchaseCalls==0&&secondLedger.Pending()?.phase=="Intent","DurableUnsentIntentRetained");
                secondRepository.Checkpoint=null;secondFlow.Recover((ok,error)=>Check(ok,"DurableUnsentIntentRecovered"));
                Check(secondLedger.Pending()==null,"RecoveredIntentClosedWithoutCharge");
                var mismatchReceipt=new FakeStore{observedPriceDelta=100};var mismatchLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var mismatchReceiptFlow=Ready(mismatchLedger,mismatchReceipt);mismatchReceiptFlow.Buy("coins-1000",(ok,error)=>Check(!ok&&error=="PurchaseNotConfirmed","ObservedPriceMismatchBlocked"));
                Check(mismatchLedger.Read().directPurchaseReceipts.Count==0,"PriceMismatchNoReceipt");
                mismatchReceipt.observedPriceDelta=0;mismatchReceiptFlow.Recover((ok,error)=>Check(ok,"CorrectedFreshObservationCredits"));
                var cancelled=new FakeStore{status="CANCELLED"};var cancelledLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var cancelledFlow=Ready(cancelledLedger,cancelled);cancelledFlow.Buy("coins-5000",(ok,error)=>Check(!ok&&error=="PurchaseNotCompleted","BoundCancellation"));
                Check(cancelledLedger.Read().coins==1250&&cancelledLedger.Pending()==null&&cancelledLedger.Read().directPurchaseReceipts.Count==0,"CancellationNoGrantAndClosesIntent");
                Check(new CheckoutUiState86{configured=true,deviceOnly=true,error=cancelledFlow.Error}.StatusForOffer("coins-5000")==CheckoutText86.T("closed"),"TerminalPurchaseShowsNotCompletedInsteadOfStoreUnavailable");
                var absentStore=new FakeStore{emptyPurchases=true};
                var absentLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var absentIntent=absentLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),true);
                absentLedger.MarkDispatched(absentIntent.orderId);absentLedger.MarkUnknown(absentIntent.orderId);
                var absentFlow=Ready(absentLedger,absentStore);
                absentFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseOutcomeUnknown","UnlocatedSandboxCancellationNeedsExplicitRecovery"));
                Check(absentLedger.Pending()!=null&&absentLedger.Read().coins==1250,"UnknownAttemptNotAutoDiscarded");
                int checkedReads=absentStore.purchaseListReads;
                absentFlow.DeferUnmatched((ok,error)=>Check(ok,"UnmatchedAttemptDeferredAfterFreshList"));
                Check(absentStore.purchaseListReads==checkedReads,"DeferralDoesNotRepeatProviderRead");
                Check(absentLedger.Pending()==null&&absentLedger.Read().coins==1250&&absentLedger.Read().directPurchaseIntents.Single().phase=="Deferred","DeferredAttemptRetainsCorrelationWithoutGrant");
                var hostObject=new GameObject("DeferredShopRecoveryVerification");
                try{
                    var host=hostObject.AddComponent<DirectShopCheckoutHost132>();
                    typeof(DirectShopCheckoutHost132).GetField("flow",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(host,absentFlow);
                    int beforeHomeScan=absentStore.purchaseListReads;
                    host.RecoverPendingAtHome();
                    Check(absentStore.purchaseListReads==beforeHomeScan+1,"HomeChecksDeferredPurchaseOnce");
                    host.Show();host.RecoverPendingAtHome();
                    Check(absentStore.purchaseListReads==beforeHomeScan+1,"ShopSwitchAndHomeCooldownDoNotRescanDeferredPurchase");
                    host.Request("checkout:retry");
                    Check(absentStore.purchaseListReads==beforeHomeScan+2,"ExplicitStatusCheckBypassesDeferredCooldown");
                    Check(absentLedger.Read().coins==1250&&absentLedger.Pending()==null,"StatusChecksDoNotGrantWithoutConfirmation");
                }finally{UnityEngine.Object.DestroyImmediate(hostObject);}
                var deferredSession=new ShopSession(new ShopCatalog{schemaVersion=2,isPreview=false,offers=new[]{new ShopOffer{
                    id="rainlight",title="Rainlight",section="special",art="SP_CoinPouch",priceLabel="299 RUB",coins=6000,available=true}}});
                Check(deferredSession.Open("rainlight"),"DeferredSpecialDetailOpens");
                var deferredView=new CheckoutUiState86{configured=true,deviceOnly=true,hasDeferred=true,
                    eligibility=_=>"PendingEarlierPurchase",price=_=>"299 RUB",canBuy=_=>false};
                var deferredFrame=ShopLayout.Build(360,640,deferredSession,1250);
                ShopCheckoutUi86.Apply(deferredFrame,deferredSession,deferredView);
                var deferredButton=deferredFrame.overlay.elements.Single(e=>e.id=="detail-back");
                Check(deferredButton.action=="checkout:retry"&&deferredButton.label==CheckoutText86.CheckStatus(),"DeferredSpecialOffersExplicitStatusCheck");
                deferredView.eligibility=_=>"PurchasedToday";
                var purchasedFrame=ShopLayout.Build(360,640,deferredSession,1250);
                ShopCheckoutUi86.Apply(purchasedFrame,deferredSession,deferredView);
                Check(purchasedFrame.overlay.elements.Single(e=>e.id=="detail-back").action=="disabled","PurchasedSpecialCannotBypassDailyLimit");
                var interruptedStore=new FakeStore{emptyPurchases=true};
                var interruptedLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var interruptedIntent=interruptedLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),true);
                interruptedLedger.MarkDispatched(interruptedIntent.orderId);
                var interruptedFlow=Ready(interruptedLedger,interruptedStore);
                interruptedFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseOutcomeUnknown","DispatchedWithoutCallbackRemainsUnknown"));
                Check(interruptedLedger.Pending()?.phase=="OutcomeUnknown"&&interruptedFlow.CanDefer,"InterruptedDispatchBecomesDeferEligible");
                interruptedFlow.DeferUnmatched((ok,error)=>Check(ok,"InterruptedAttemptDeferredAfterProviderRead"));
                Check(interruptedLedger.Pending()==null&&interruptedLedger.Read().coins==1250&&interruptedLedger.Read().directPurchaseIntents.Single().phase=="Deferred","InterruptedDeferralDoesNotGrant");
                var readFailureStore=new FakeStore{emptyPurchases=true,purchaseListFails=true};
                var readFailureLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var readFailureIntent=readFailureLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),true);
                readFailureLedger.MarkDispatched(readFailureIntent.orderId);readFailureLedger.MarkUnknown(readFailureIntent.orderId);
                var readFailureFlow=Ready(readFailureLedger,readFailureStore);
                readFailureFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseRecoveryUnavailable","ProviderListFailureReported"));
                readFailureFlow.DeferUnmatched((ok,error)=>Check(!ok&&error=="PurchaseDeferUnavailable","ProviderListFailureBlocksDeferral"));
                Check(readFailureLedger.Pending()!=null&&readFailureLedger.Read().coins==1250,"ProviderFailureKeepsPendingAndWallet");
                Check(new CheckoutUiState86{deviceOnly=true,sandbox=true,pending=true,error="PurchaseRecoveryUnavailable"}.Status==CheckoutText86.T("pending"),"PendingUsesPlayerFacingText");
                Check(new CheckoutUiState86{deviceOnly=true,sandbox=true,pending=true,error="private-secret-value"}.Status==CheckoutText86.T("pending"),"PendingHidesUnknownProviderText");
                var readingUi=new CheckoutUiState86{configured=true,busy=true,reading=true,price=_=>null};
                Check(readingUi.PriceOrState("coins-1000")==CheckoutText86.T("price-check")&&readingUi.Status==CheckoutText86.T("price-check"),"CatalogDiscoveryDoesNotClaimStoreIsUnavailable");
                Check(new CheckoutUiState86{configured=true,reading=false,price=_=>null}.PriceOrState("coins-1000")==CheckoutText86.T("unavailable"),"FailedCatalogKeepsUnavailableState");
                Check(new CheckoutUiState86{configured=true,busy=true,reading=true,pending=true}.Status==CheckoutText86.T("busy"),"PendingRecoveryKeepsPurchaseStatus");
                var creditedUi=new CheckoutUiState86{credited=true,creditedOfferId="coins-1000"};
                Check(creditedUi.StatusForOffer("coins-1000")==CheckoutText86.T("success")&&creditedUi.StatusForOffer("coins-5000")==CheckoutText86.T("ready"),"ReceiptMessageIsOfferScoped");
                Check(new CheckoutUiState86{credited=true}.StatusForOffer("coins-1000")==CheckoutText86.T("ready"),"UnknownReceiptDoesNotPaintAnotherOfferAsConfirmed");
                Check(new CheckoutUiState86{deviceOnly=true,sandbox=false,pending=true,error="PurchaseRecoveryUnavailable"}.Status==CheckoutText86.T("pending"),"ProductionKeepsGenericPendingText");
                absentStore.emptyPurchases=false;
                absentFlow.Buy("coins-1000",(ok,error)=>Check(ok,"SandboxCanRetryWithNewOrder"));
                Check(absentLedger.Read().coins==2250&&absentLedger.Read().directPurchaseReceipts.Count==1,"OnlyNewSandboxPaymentCredited");
                absentStore.request=DirectPurchaseLedger.Request(absentLedger.Read().playerId,absentIntent);
                absentStore.purchaseId=Guid.NewGuid().ToString("D");
                absentFlow.Recover((ok,error)=>Check(ok,"OldDeferredOrderCanSettleAfterNewOrder"));
                Check(absentLedger.Read().coins==3250&&absentLedger.Read().directPurchaseReceipts.Count==2,"BothDistinctOrdersCreditedExactlyOnce");
                var signedOutStore=new FakeStore{preflightRejected=true};
                var signedOutLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var signedOutFlow=Ready(signedOutLedger,signedOutStore);
                signedOutFlow.Buy("coins-1000",(ok,error)=>Check(!ok&&error=="RuStoreUserUnauthorized","AuthorizationPreflightStopsPurchase"));
                Check(signedOutStore.purchaseCalls==0&&signedOutLedger.Pending()==null&&signedOutLedger.Read().directPurchaseIntents.Single().phase=="Terminal","NotSentAuthorizationFailureClosesIntent");
                Check(signedOutLedger.Read().coins==1250&&signedOutLedger.Read().directPurchaseReceipts.Count==0,"NoGrantOnAuthorizationFailure");
                var productionStore=new FakeStore{emptyPurchases=true};
                var productionLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var productionIntent=productionLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),false);
                productionLedger.MarkDispatched(productionIntent.orderId);productionLedger.MarkUnknown(productionIntent.orderId);
                var productionFlow=new DirectPurchaseCoordinator(productionLedger,productionStore,false);
                productionFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseOutcomeUnknown","ProductionUnknownOutcomeNeedsCheck"));
                productionFlow.DeferUnmatched((ok,error)=>Check(ok,"ProductionDeferralRetainsCorrelation"));
                Check(productionLedger.Deferred().Length==1,"ProductionUnknownNeverDiscarded");
                var lateStore=new FakeStore{emptyPurchases=true};
                var lateLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var lateIntent=lateLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),true);
                lateLedger.MarkDispatched(lateIntent.orderId);lateLedger.MarkUnknown(lateIntent.orderId);
                lateStore.request=DirectPurchaseLedger.Request(lateLedger.Read().playerId,lateIntent);
                var lateFlow=Ready(lateLedger,lateStore);
                lateFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseOutcomeUnknown","InitialListHasNoLatePayment"));
                lateFlow.DeferUnmatched((ok,error)=>Check(ok,"LatePaymentIntentDeferredBeforeSettlement"));
                Check(lateLedger.Deferred().Length==1&&lateLedger.Read().coins==1250,"LatePaymentIntentRetainedWithoutPrematureGrant");
                lateStore.emptyPurchases=false;
                lateFlow.Recover((ok,error)=>Check(ok,"DeferredLatePaymentDelivered"));
                Check(lateLedger.Read().coins==2250&&lateLedger.Read().directPurchaseReceipts.Count==1,"DeferredPaymentCreditedOnce");
                lateFlow.Recover((ok,error)=>Check(ok,"DeferredRecoveryIdempotent"));
                Check(lateLedger.Read().coins==2250&&lateLedger.Read().directPurchaseReceipts.Count==1,"DeferredPaymentNeverCreditedTwice");
                string deferredPath=Path.Combine(root,"deferred-restart");
                var savedLedger=new DirectPurchaseLedger(new ProfileService(new FileProfileRepository(deferredPath,()=>PlayerProfile.New(new[]{5,5,3,2}))));
                var savedIntent=savedLedger.Begin(DirectPurchaseCatalog.Find("coins-5000"),true);
                savedLedger.MarkDispatched(savedIntent.orderId);savedLedger.MarkUnknown(savedIntent.orderId);
                var savedStore=new FakeStore{emptyPurchases=true};savedStore.request=DirectPurchaseLedger.Request(savedLedger.Read().playerId,savedIntent);
                var savedFlow=Ready(savedLedger,savedStore);
                savedFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseOutcomeUnknown","SavedUnknownCheckedBeforeDeferral"));
                savedFlow.DeferUnmatched((ok,error)=>Check(ok,"SavedUnknownDeferred"));
                var restoredLedger=new DirectPurchaseLedger(new ProfileService(new FileProfileRepository(deferredPath,()=>throw new Exception("SavedProfileExpected"))));
                var restoredFlow=Ready(restoredLedger,savedStore);savedStore.emptyPurchases=false;
                restoredFlow.Recover((ok,error)=>Check(ok,"DeferredPurchaseDeliveredAfterProcessRestart"));
                Check(restoredLedger.Read().coins==6250&&restoredLedger.Read().directPurchaseReceipts.Count==1,"RestartedDeferredGrantDurableOnce");
                var knownStore=new FakeStore{status="INVOICE_CREATED",emptyPurchases=true};
                var knownLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var knownIntent=knownLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),true);
                knownLedger.MarkDispatched(knownIntent.orderId);knownLedger.MarkUnknown(knownIntent.orderId,knownStore.purchaseId);
                knownStore.request=DirectPurchaseLedger.Request(knownLedger.Read().playerId,knownIntent);
                var knownFlow=Ready(knownLedger,knownStore);
                knownFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseNotConfirmed","KnownUnpaidInvoiceRetained"));
                knownFlow.DeferUnmatched((ok,error)=>Check(ok,"KnownUnpaidInvoiceDeferredAfterFreshList"));
                Check(knownLedger.Pending()==null&&knownLedger.Read().coins==1250&&knownLedger.Read().directPurchaseIntents.Single().phase=="Deferred","KnownInvoiceRetainedWithoutGrant");
                knownStore.status="CONFIRMED";
                knownFlow.Recover((ok,error)=>Check(ok,"KnownDeferredInvoiceLateSettlementDelivered"));
                Check(knownLedger.Read().coins==2250&&knownLedger.Read().directPurchaseReceipts.Count==1,"KnownDeferredInvoiceExactlyOnce");
                var priorLiveStore=new FakeStore{status="INVOICE_CREATED",emptyPurchases=true};
                var priorLiveLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var liveIntent=priorLiveLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),true);
                priorLiveLedger.MarkDispatched(liveIntent.orderId);priorLiveLedger.MarkUnknown(liveIntent.orderId,priorLiveStore.purchaseId);
                priorLiveStore.request=DirectPurchaseLedger.Request(priorLiveLedger.Read().playerId,liveIntent);
                var priorLiveFlow=Ready(priorLiveLedger,priorLiveStore);
                priorLiveFlow.Recover((ok,error)=>Check(!ok&&error=="PurchaseNotConfirmed","PriorUnpaidInvoiceObserved"));
                priorLiveStore.emptyPurchases=false;priorLiveStore.livePurchase=true;priorLiveStore.status="CONFIRMED";
                priorLiveFlow.DeferUnmatched((ok,error)=>Check(ok,"PriorLiveOrderDeferredWithDurableCorrelation"));
                Check(priorLiveLedger.Deferred().Length==1&&priorLiveLedger.Read().coins==1250,"PriorLiveOrderRetainedForReview");
                priorLiveFlow.Recover((ok,error)=>Check(ok,"ConfirmedLivePaymentRecoveredFromSandboxIntent"));
                Check(priorLiveLedger.Read().coins==2250&&priorLiveLedger.Read().directPurchaseReceipts.Single().sandbox==false&&
                    priorLiveLedger.Pending()==null,"LivePaymentCreditedOnceWithObservedMode");
                var conflictingLedger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
                var conflicting=conflictingLedger.Begin(DirectPurchaseCatalog.Find("coins-1000"),true);conflictingLedger.MarkDispatched(conflicting.orderId);
                string originalId=Guid.NewGuid().ToString("D");conflictingLedger.MarkUnknown(conflicting.orderId,originalId);
                var otherCancellation=new PayPurchase(new PayLocator(Guid.NewGuid().ToString("D"),"123456",conflicting.orderId,conflicting.storeProductId,1,true),
                    conflicting.developerPayload,"CANCELLED","ONE_STEP","NOT_ACKNOWLEDGED");
                bool wrongCancellationBlocked=false;try{conflictingLedger.MarkTerminal(conflicting.orderId,otherCancellation);}catch(InvalidOperationException){wrongCancellationBlocked=true;}
                Check(wrongCancellationBlocked&&conflictingLedger.Pending().purchaseId==originalId,"OtherPurchaseCannotClosePendingIntent");
                var wallet=new RuStoreServerWallet{playerId=Guid.NewGuid().ToString("N"),coins=850,stars=7,lives=3,maxLives=5,
                    completed=2,currentLevel=3,starting=new[]{4,5,6,7},tools=new[]{1,2,3,4},nextLifeAt=123456};
                var migrated=DirectEconomyMigration132.Create(wallet,true,false);
                Check(migrated.playerId==wallet.playerId&&migrated.coins==850&&migrated.completed==2&&migrated.currentLevel==3&&
                    migrated.starting.SequenceEqual(wallet.starting)&&migrated.tools.SequenceEqual(wallet.tools)&&migrated.livesRefillDueUnix==wallet.nextLifeAt,"ExactWalletCutover");
                bool blocked=false;try{DirectEconomyMigration132.Create(wallet,false,false);}catch(InvalidOperationException){blocked=true;}Check(blocked,"NoOfflineFirstCutover");
                blocked=false;try{DirectEconomyMigration132.Create(wallet,true,true);}catch(InvalidOperationException){blocked=true;}Check(blocked,"NoCutoverDuringAttempt");
                string output=Environment.GetEnvironmentVariable("HOTR_DIRECT132_OUT");if(!string.IsNullOrEmpty(output))File.WriteAllText(output,JsonUtility.ToJson(new Result{status="PASS",checks=checks}));
                Debug.Log("HOTR DirectPurchase132 PASS "+checks);
            }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
        }
        [Serializable] sealed class Result {public string status;public int checks;}

        const string ShopOpenKey = "HOTR.Verification.ShopOpen";
        const BindingFlags ShopFixtureFields = BindingFlags.Instance | BindingFlags.NonPublic;

        [Serializable] sealed class ShopOpenResult {
            public string status, unity, error;
            public string scope = "Unity Play Mode, actual Shop page and checkout callbacks with a scripted store. Timings measure Editor main-thread work and canvas updates.";
            public bool baseline, firstOpenNotificationRetained, unchangedReopenRetained, offerOpenRetained, offerCloseRetained;
            public bool scrollRetained, localeUpdated, quoteApplied, quoteEnabledBuy;
            public double firstShowMs, firstNotifyAndLateUpdateMs, reopenMs, offerOpenMs, offerCloseMs;
            public float scrollBefore, scrollAfter;
            public int firstNodeCount, catalogReads;
            public List<string> observedErrors = new List<string>();
        }

        static ShopOpenResult shopOpen;

        public static void RunShopOpen(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use the batch runner to isolate the Shop opening test.");
            if(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOTR_SHOP_OPEN_OUTPUT")))
                throw new InvalidOperationException("Set HOTR_SHOP_OPEN_OUTPUT to the report directory.");
            EditorSceneManager.OpenScene("Assets/HeartOfTheRain/App/Shop/Scenes/M63_Shop_Review.unity");
            var page=UnityEngine.Object.FindFirstObjectByType<ShopPage>();
            if(!page)throw new InvalidOperationException("The review scene is missing its Shop page.");
            page.openOnStart=false;
            SessionState.SetBool(ShopOpenKey,true);
            SessionState.SetFloat(ShopOpenKey+".started",(float)EditorApplication.timeSinceStartup);
            AttachShopOpen();
            EditorApplication.isPlaying=true;
        }

        [InitializeOnLoadMethod]
        static void AttachShopOpen(){
            if(!SessionState.GetBool(ShopOpenKey,false))return;
            shopOpen=new ShopOpenResult{
                unity=Application.unityVersion,baseline=Environment.GetEnvironmentVariable("HOTR_SHOP_OPEN_BASELINE")=="1"
            };
            Application.logMessageReceived-=ShopOpenLog;
            Application.logMessageReceived+=ShopOpenLog;
            EditorApplication.update-=RunReadyShopOpen;
            EditorApplication.update+=RunReadyShopOpen;
        }

        static void ShopOpenLog(string message,string stack,LogType type){
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)
                shopOpen.observedErrors.Add(message);
        }

        static void RunReadyShopOpen(){
            try{
                if(EditorApplication.timeSinceStartup-SessionState.GetFloat(ShopOpenKey+".started",0)>45)
                    throw new TimeoutException("Shop review scene did not initialize.");
                if(!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
                var page=UnityEngine.Object.FindFirstObjectByType<ShopPage>();
                if(!page||page.ReviewSession==null)return;
                VerifyShopOpen(page);
                RequireShop(shopOpen.observedErrors.Count==0,"Unity logged an error during the Shop review.");
                shopOpen.status=shopOpen.baseline?"OBSERVED_NATIVE_SHOP_OPEN_BASELINE":"PASS_NATIVE_SHOP_OPEN";
                FinishShopOpen(0);
            }catch(Exception error){
                shopOpen.status="FAIL_NATIVE_SHOP_OPEN";
                shopOpen.error=error.ToString();
                FinishShopOpen(1);
            }
        }

        static void VerifyShopOpen(ShopPage page){
            RequireShop(!page.IsVisible,"Expected Shop to open from Home during the test.");
            const string bodyId="offer-coins-1000-view";
            const string labelId="offer-coins-1000-view-label";
            var pageType=typeof(ShopPage);
            var lateUpdate=pageType.GetMethod("LateUpdate",ShopFixtureFields);
            var nodes=(Dictionary<string,RectTransform>)pageType.GetField("nodes",ShopFixtureFields).GetValue(page);
            RequireShop(lateUpdate!=null&&nodes!=null,"Shop lifecycle fixture seam is missing.");
            var store=new FakeStore{productReadFails=true};
            var ledger=new DirectPurchaseLedger(new ProfileService(new MemoryProfileRepository(PlayerProfile.New(new[]{5,5,3,2}))));
            var direct=page.gameObject.AddComponent<DirectShopCheckoutHost132>();
            typeof(DirectShopCheckoutHost132).GetField("flow",ShopFixtureFields)
                .SetValue(direct,new DirectPurchaseCoordinator(ledger,store,false));
            pageType.GetField("directCheckout",ShopFixtureFields).SetValue(page,direct);
            var checkoutChanged=pageType.GetMethod("CheckoutChanged",ShopFixtureFields);
            direct.Changed+=(Action)Delegate.CreateDelegate(typeof(Action),page,checkoutChanged);
            direct.Prewarm();
            RequireShop(store.productReads==1&&direct.Price("coins-1000")==null,"Failed startup discovery should leave the catalogue unquoted.");

            int previousLocale=GameLocale.Current;
            try{
                GameLocale.Select(4);
                shopOpen.firstShowMs=TimeShop(page.Show);
                RequireShop(page.IsVisible&&nodes.ContainsKey(bodyId),"The first Shop entry did not build the offer controls.");
                var firstBody=nodes[bodyId];
                var firstHeader=nodes["title"];
                shopOpen.firstNodeCount=nodes.Count;
                // Emit the real host's opening state event even if production schedules it after the first paint.
                shopOpen.firstNotifyAndLateUpdateMs=TimeShop(()=>{direct.Show();lateUpdate.Invoke(page,null);});
                shopOpen.firstOpenNotificationRetained=firstBody==nodes[bodyId]&&firstHeader==nodes["title"];
                var scroll=(ScrollRect)pageType.GetField("scroll",ShopFixtureFields).GetValue(page);
                scroll.verticalNormalizedPosition=.41f;
                shopOpen.scrollBefore=scroll.verticalNormalizedPosition;
                var beforeHide=nodes[bodyId];
                var headerBeforeHide=nodes["title"];
                page.Hide();
                RequireShop(!page.IsVisible&&page.home.PresentationInteractable,"Closing Shop did not restore Home.");
                shopOpen.reopenMs=TimeShop(()=>{page.Show();lateUpdate.Invoke(page,null);});
                shopOpen.unchangedReopenRetained=beforeHide==nodes[bodyId]&&headerBeforeHide==nodes["title"];
                shopOpen.scrollAfter=scroll.verticalNormalizedPosition;
                shopOpen.scrollRetained=Mathf.Abs(shopOpen.scrollAfter-shopOpen.scrollBefore)<.015f;
                RequireShop(shopOpen.scrollRetained,"Reopening Shop changed the saved scroll position.");
                RequireShop(store.productReads==2,"An empty catalogue should retry once and throttle the immediate reopen.");

                var beforeOpen=nodes[bodyId];
                var headerBeforeOpen=nodes["title"];
                shopOpen.offerOpenMs=TimeShop(()=>page.Request("offer:coins-1000"));
                RequireShop(page.ReviewSession.OpenOfferId=="coins-1000"&&nodes.ContainsKey("detail-close")&&!scroll.enabled,
                    "Opening an offer did not show and focus its modal.");
                shopOpen.offerOpenRetained=beforeOpen==nodes[bodyId]&&headerBeforeOpen==nodes["title"];
                RequireShop(nodes["detail-back"].GetComponent<HomeControlLabel>().action=="checkout:retry",
                    "An offer without a provider quote authorized purchase.");
                store.productReadFails=false;
                page.Request("checkout:retry");
                lateUpdate.Invoke(page,null);
                Canvas.ForceUpdateCanvases();
                string price=direct.Price("coins-1000");
                shopOpen.quoteApplied=!string.IsNullOrEmpty(price)&&nodes[labelId].GetComponent<Text>().text==price&&
                    nodes["detail-price"].GetComponent<Text>().text==price;
                shopOpen.quoteEnabledBuy=nodes["detail-back"].GetComponent<HomeControlLabel>().action=="checkout:buy:coins-1000"&&
                    nodes["detail-back"].GetComponent<Button>().interactable;
                RequireShop(shopOpen.quoteApplied&&shopOpen.quoteEnabledBuy,"A newly validated quote did not update the offer and its action.");

                var beforeClose=nodes[bodyId];
                var headerBeforeClose=nodes["title"];
                shopOpen.offerCloseMs=TimeShop(()=>page.Request("close"));
                RequireShop(!page.ReviewSession.Modal&&!nodes.ContainsKey("detail-close")&&scroll.enabled,
                    "Closing the offer did not restore scrolling.");
                shopOpen.offerCloseRetained=beforeClose==nodes[bodyId]&&headerBeforeClose==nodes["title"];
                RequireShop(Mathf.Abs(scroll.verticalNormalizedPosition-shopOpen.scrollBefore)<.015f,
                    "Opening and closing an offer changed the scroll position.");
                GameLocale.Select(0);
                page.Hide();
                page.Show();
                lateUpdate.Invoke(page,null);
                var title=nodes["title"].GetComponent<TMPro.TMP_Text>();
                shopOpen.localeUpdated=title?title.text=="Shop":nodes["title"].GetComponent<Text>().text=="Shop";
                RequireShop(shopOpen.localeUpdated,"Reopening Shop used the previous language.");
                shopOpen.catalogReads=store.productReads;
                RequireShop(store.productReads==3&&store.purchaseCalls==0,"Startup, the empty-open retry and the explicit retry are the only catalogue reads. Warm navigation must not refetch or buy.");
                if(!shopOpen.baseline){
                    RequireShop(shopOpen.firstOpenNotificationRetained,"An unchanged checkout notification rebuilt the first Shop panel.");
                    RequireShop(shopOpen.unchangedReopenRetained,"An unchanged reopen rebuilt the Shop panel.");
                    RequireShop(shopOpen.offerOpenRetained&&shopOpen.offerCloseRetained,"An offer detail transition rebuilt the Shop panel.");
                }
            }finally{
                page.Hide();
                GameLocale.Select(previousLocale);
            }
        }
        static double TimeShop(Action action){
            var watch=System.Diagnostics.Stopwatch.StartNew();
            action();
            Canvas.ForceUpdateCanvases();
            return watch.Elapsed.TotalMilliseconds;
        }
        static void RequireShop(bool condition,string message){
            if(!condition)throw new InvalidOperationException(message);
        }
        static void FinishShopOpen(int code){
            EditorApplication.update-=RunReadyShopOpen;
            Application.logMessageReceived-=ShopOpenLog;
            SessionState.EraseBool(ShopOpenKey);
            string directory=Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_SHOP_OPEN_OUTPUT"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,"ShopOpen.json"),JsonUtility.ToJson(shopOpen,true));
            EditorApplication.Exit(code);
        }
    }
}
#endif
