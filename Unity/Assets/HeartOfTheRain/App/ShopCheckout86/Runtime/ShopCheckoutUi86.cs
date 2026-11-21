using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Shop;

namespace HeartOfTheRain.App.ShopCheckout86 {
    public static class CheckoutText86 {
        static readonly Dictionary<string,string[]> Words=new Dictionary<string,string[]> {
            {"buy",new[]{"Buy","Comprar","Acheter","Kaufen","Купить"}},
            {"retry",new[]{"Continue purchase","Continuar compra","Continuer l’achat","Kauf fortsetzen","Продолжить покупку"}},
            {"reload",new[]{"Try again","Reintentar","Réessayer","Erneut versuchen","Повторить"}},
            {"sandbox",new[]{"Sandbox purchases","Compras de prueba","Achats de test","Testk\u00e4ufe","\u0422\u0435\u0441\u0442\u043e\u0432\u044b\u0435 \u043f\u043e\u043a\u0443\u043f\u043a\u0438"}},
            {"ready",new[]{"Purchase through RuStore","Comprar con RuStore","Acheter via RuStore","Über RuStore kaufen","Покупка через RuStore"}},
            {"pending",new[]{"A purchase needs checking.","Hay una compra pendiente.","Un achat reste à vérifier.","Ein Kauf wird noch geprüft.","Нужно проверить покупку."}},
            {"busy",new[]{"Checking purchase…","Comprobando compra…","Vérification de l’achat…","Kauf wird geprüft…","Проверяем покупку…"}},
            {"success",new[]{"Purchase confirmed","Compra confirmada","Achat confirmé","Kauf bestätigt","Покупка подтверждена"}},
            {"closed",new[]{"Purchase not completed","Compra no completada","Achat non effectué","Kauf nicht abgeschlossen","Покупка не завершена"}},
            {"unavailable",new[]{"Store unavailable","Tienda no disponible","Boutique indisponible","Shop nicht verfügbar","Магазин недоступен"}},
            {"price-check",new[]{"Checking RuStore prices…","Consultando precios de RuStore…","Vérification des prix RuStore…","RuStore-Preise werden geprüft…","Проверяем цены RuStore…"}},
            {"once",new[]{"Once per account","Una vez por cuenta","Une fois par compte","Einmal pro Konto","\u041e\u0434\u0438\u043d \u0440\u0430\u0437 \u043d\u0430 \u0430\u043a\u043a\u0430\u0443\u043d\u0442"}},
            {"purchased",new[]{"Already purchased","Ya comprado","D\u00e9j\u00e0 achet\u00e9","Bereits gekauft","\u0423\u0436\u0435 \u043a\u0443\u043f\u043b\u0435\u043d\u043e"}},
            {"explicit",new[]{"Extra moves require a separate Play On tap.","Pulsa Jugar para comprar movimientos.","Touchez Jouer pour acheter des coups.","Extra-Züge separat mit Weiterspielen kaufen.","Ходы покупаются отдельно кнопкой «Играть»."}}
        };
        static readonly Dictionary<string,string> Russian=new Dictionary<string,string> {
            {"buy","Купить"},{"retry","Продолжить покупку"},{"reload","Повторить"},
            {"sandbox","Тестовые покупки"},{"ready","Покупка через RuStore"},
            {"pending","Покупку нужно проверить."},{"busy","Проверяем покупку…"},
            {"success","Покупка подтверждена"},{"closed","Покупка не завершена"},
            {"unavailable","Магазин недоступен"},{"once","Один раз на аккаунт"},
            {"price-check","Проверяем цены RuStore…"},
            {"purchased","Уже куплено"},{"explicit","Дополнительные ходы покупаются отдельным нажатием «Играть»."}
        };
        public static string T(string key)=>GameLocale.Current==4&&Russian.TryGetValue(key,out var value)?value:Words.TryGetValue(key,out var values)?values[GameLocale.Current]:key;
        public static string DeviceOnly()=>new[]{"This device only","Solo en este dispositivo","Sur cet appareil","Nur auf diesem Gerat","\u0422\u043e\u043b\u044c\u043a\u043e \u043d\u0430 \u044d\u0442\u043e\u043c \u0443\u0441\u0442\u0440\u043e\u0439\u0441\u0442\u0432\u0435"}[GameLocale.Current];
        public static string DeviceOnlyNote()=>new[]{"Purchases stay on this device","Las compras quedan en este dispositivo","Achats conserves sur cet appareil","Kaufe bleiben auf diesem Gerat","\u041f\u043e\u043a\u0443\u043f\u043a\u0438 \u043e\u0441\u0442\u0430\u044e\u0442\u0441\u044f \u043d\u0430 \u044d\u0442\u043e\u043c \u0443\u0441\u0442\u0440\u043e\u0439\u0441\u0442\u0432\u0435"}[GameLocale.Current];
        // A sandbox build cannot prove that this device is signed into a RuStore tester account.
        // Only the provider's own payment sheet can show that the payment is a test purchase.
        public static string SandboxCaution()=>new[]{"Check RuStore's Test purchase label","Compruebe la etiqueta de prueba de RuStore","Vérifiez la mention de test RuStore","RuStore-Testkennzeichnung prüfen","\u041f\u0440\u043e\u0432\u0435\u0440\u044c\u0442\u0435 \u00ab\u0422\u0435\u0441\u0442\u043e\u0432\u0430\u044f \u043f\u043e\u043a\u0443\u043f\u043a\u0430\u00bb"}[GameLocale.Current];
        public static string CheckStatus()=>new[]{"Check purchase status","Comprobar compra","Vérifier l'achat","Kaufstatus prüfen","\u041f\u0440\u043e\u0432\u0435\u0440\u0438\u0442\u044c \u0441\u0442\u0430\u0442\u0443\u0441"}[GameLocale.Current];
        public static string ContinueShopping()=>new[]{"Continue shopping","Seguir comprando","Continuer les achats","Weiter einkaufen","\u0412\u0435\u0440\u043d\u0443\u0442\u044c\u0441\u044f \u0432 \u043c\u0430\u0433\u0430\u0437\u0438\u043d"}[GameLocale.Current];
        public static string DeferredNote()=>new[]{"We will keep checking the earlier purchase.","Seguiremos comprobando la compra anterior.","Nous continuerons à vérifier l'achat précédent.","Wir prüfen den früheren Kauf weiter.","\u041f\u0440\u0435\u0436\u043d\u044e\u044e \u043f\u043e\u043a\u0443\u043f\u043a\u0443 \u043f\u0440\u043e\u0432\u0435\u0440\u0438\u043c \u043f\u043e\u0437\u0436\u0435."}[GameLocale.Current];
        public static string SignInToRuStore()=>new[]{"Sign in to RuStore to buy.","Inicia sesión en RuStore para comprar.","Connectez-vous à RuStore pour acheter.","Zum Kauf bei RuStore anmelden.","\u0412\u043e\u0439\u0434\u0438\u0442\u0435 \u0432 RuStore \u0434\u043b\u044f \u043f\u043e\u043a\u0443\u043f\u043a\u0438."}[GameLocale.Current];
        public static string SpecialDailyNote()=>new[]{"Each Special: once per day","Cada especial: una vez al día","Chaque offre spéciale : une fois par jour","Jedes Spezialangebot: einmal täglich","\u041a\u0430\u0436\u0434\u043e\u0435 \u0441\u043f\u0435\u0446\u043f\u0440\u0435\u0434\u043b\u043e\u0436\u0435\u043d\u0438\u0435: \u0440\u0430\u0437 \u0432 \u0434\u0435\u043d\u044c"}[GameLocale.Current];
        public static string SpecialDailyLimit()=>new[]{"Daily limit reached","Límite diario alcanzado","Limite quotidienne atteinte","Tageslimit erreicht","\u0414\u043d\u0435\u0432\u043d\u043e\u0439 \u043b\u0438\u043c\u0438\u0442 \u0434\u043e\u0441\u0442\u0438\u0433\u043d\u0443\u0442"}[GameLocale.Current];
        public static string BundledPriceNote()=>new[]{"App price","Precio en app","Prix dans l'app","App-Preis","\u0426\u0435\u043d\u0430 \u0432 \u0438\u0433\u0440\u0435"}[GameLocale.Current];
        public static string Buy(string amount)=>T("buy")+" · "+amount;
    }
    public sealed class CheckoutUiState86 {
        public bool configured,busy,reading,pending,credited,deviceOnly,canDefer,hasDeferred;public bool sandbox=true;public string pendingProduct,creditedOfferId,error;
        public Func<string,string> price,eligibility;public Func<string,bool> canBuy;
        // A pending purchase must never be silently cleared or made purchasable here.
        // Provider and journal codes belong in diagnostics, not player-facing text.
        public string PriceOrState(string id)=>price?.Invoke(id)??CheckoutText86.T(reading?"price-check":"unavailable");
        public string Status=>reading&&!pending?CheckoutText86.T("price-check"):busy?CheckoutText86.T("busy"):credited?CheckoutText86.T("success"):
            pending&&error=="RuStoreUserUnauthorized"?CheckoutText86.SignInToRuStore():
            pending?CheckoutText86.T("pending"):error=="RuStoreUserUnauthorized"?CheckoutText86.SignInToRuStore():
            error=="CheckoutResolvedWithoutDelivery"||error=="PurchaseNotCompleted"?CheckoutText86.T("closed"):error!=null?CheckoutText86.T("unavailable"):hasDeferred?CheckoutText86.DeferredNote():CheckoutText86.T("ready");
        public string StatusForOffer(string id)=>credited&&!string.Equals(creditedOfferId,id,StringComparison.Ordinal)?CheckoutText86.T("ready"):Status;
        public static CheckoutUiState86 From(ShopCheckoutHost86 host)=>host?new CheckoutUiState86{configured=host.Configured,sandbox=host.Sandbox,busy=host.Busy,reading=host.Reading,pending=host.Pending,credited=host.Credited,pendingProduct=host.PendingProduct,error=host.Error,price=host.Price,eligibility=host.Eligibility,canBuy=host.CanBuy}:null;
        public static CheckoutUiState86 From(DirectShopCheckoutHost132 host,bool includeOfferDetails=true){
            if(!host)return null;
            var state=new CheckoutUiState86{configured=host.Configured,sandbox=DirectSandbox132,deviceOnly=true,reading=host.Reading,price=host.Price};
            if(includeOfferDetails){
                state.busy=host.Busy;state.credited=host.Credited;state.creditedOfferId=host.CreditedOfferId;
                state.pendingProduct=host.PendingProduct;state.pending=state.pendingProduct!=null;
                state.canDefer=host.CanDefer;state.hasDeferred=host.HasDeferred;state.error=host.Error;
                state.eligibility=host.Eligibility;state.canBuy=host.CanBuy;
            }
            return state;
        }
        static bool DirectSandbox132 {
            get {
#if HOTR_DIRECT_SANDBOX132
                return true;
#else
                return false;
#endif
            }
        }
    }
    // Reuses the existing approved controls and geometry. Default preview
    // frames are untouched when explicit sandbox checkout is not selected.
    public static class ShopCheckoutUi86 {
        static string DisplayPrice(CheckoutUiState86 state,ShopOffer offer){
            var quoted=state.price?.Invoke(offer.id);
            // The shipped catalogue is an immediate, display-only fallback.
            // It never authorizes a purchase: Buy requires a provider quote.
            return quoted??(state.deviceOnly&&!string.IsNullOrWhiteSpace(offer.priceLabel)?offer.priceLabel:state.PriceOrState(offer.id));
        }
        public static void Apply(ShopFrame frame,ShopSession session,CheckoutUiState86 state){
            if(state==null||!state.configured)return;
            foreach(var offer in session.Coins.Concat(session.Specials).Concat(session.Mega)){
                string suffix="offer-"+offer.id+"-view-label";string price=DisplayPrice(state,offer);
                foreach(var container in new[]{frame.content,frame.specials})foreach(var label in container.elements.Where(e=>e.id.EndsWith(suffix,StringComparison.Ordinal)))label.text=price;
            }
            var note=frame.content.elements.FirstOrDefault(e=>e.id=="preview-note");if(note!=null)note.text=state.sandbox?
                CheckoutText86.SandboxCaution():state.deviceOnly?CheckoutText86.DeviceOnlyNote():"";
            var selected=session.OpenOffer;if(selected==null||!CheckoutCatalogRules86.Known(selected.id))return;
            string amount=state.price?.Invoke(selected.id),eligibility=state.eligibility?.Invoke(selected.id);
            bool dailyBlocked=state.deviceOnly&&(eligibility=="PurchasedToday"||eligibility=="PendingEarlierPurchase");
            bool retry=state.pending&&state.pendingProduct==selected.id;bool defer=retry&&state.canDefer;
            bool deferredCheck=state.deviceOnly&&eligibility=="PendingEarlierPurchase"&&!state.pending;
            bool reload=!retry&&!dailyBlocked&&!state.busy&&amount==null;bool eligible=state.canBuy?.Invoke(selected.id)==true;
            bool enabled=!state.busy&&(retry||deferredCheck||reload||!dailyBlocked&&amount!=null&&eligible);
            string actionLabel=defer?CheckoutText86.ContinueShopping():retry?(state.deviceOnly?CheckoutText86.CheckStatus():CheckoutText86.T("retry")):dailyBlocked?(eligibility=="PendingEarlierPurchase"?CheckoutText86.CheckStatus():CheckoutText86.SpecialDailyLimit()):reload?CheckoutText86.T("reload"):amount==null?state.PriceOrState(selected.id):!eligible?CheckoutText86.T("unavailable"):CheckoutText86.Buy(amount);
            foreach(var element in frame.overlay.elements){
                if(element.id=="detail-price")element.text=DisplayPrice(state,selected);
                if(element.id=="detail-price-note")element.text=state.deviceOnly&&amount==null?CheckoutText86.BundledPriceNote():state.sandbox?CheckoutText86.SandboxCaution():"";
                if(element.id=="detail-status-1")element.text=state.canDefer?CheckoutText86.DeferredNote():
                    dailyBlocked&&!state.pending&&!state.busy?(eligibility=="PendingEarlierPurchase"?CheckoutText86.DeferredNote():CheckoutText86.SpecialDailyLimit()):
                    eligibility=="Purchased"&&!state.pending&&!state.busy?CheckoutText86.T("purchased"):
                    state.deviceOnly&&selected.section=="special"&&eligibility=="Available"&&!state.pending&&!state.busy&&state.error==null?CheckoutText86.SpecialDailyNote():state.StatusForOffer(selected.id);
                if(element.id=="detail-status-2")element.text=state.deviceOnly?CheckoutText86.DeviceOnly():selected.section=="special"?CheckoutText86.T("once"):"";
                if(element.id=="detail-back"){element.action=enabled?(defer?"checkout:defer":retry||deferredCheck||reload?"checkout:retry":"checkout:buy:"+selected.id):"disabled";element.label=actionLabel;}
                if(element.id=="detail-back-label")element.text=actionLabel;
            }
            var detailAction=frame.overlay.elements.First(e=>e.id=="detail-back").action;
            frame.overlay.elements.First(e=>e.id=="detail-back-art").asset=detailAction=="disabled"?ShopButtonStyle.Disabled:
                detailAction.StartsWith("checkout:buy:",StringComparison.Ordinal)?ShopButtonStyle.Action:ShopButtonStyle.Preview;
            frame.overlay.elements.First(e=>e.id=="detail-back-label").color=detailAction=="disabled"?"#F3F0E9":"#FFFFFF";
        }
    }
}
