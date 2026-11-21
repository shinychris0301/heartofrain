using System;
using System.Globalization;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.Shop;

namespace HeartOfTheRain.App.Advertising {
    public static class AdText85 {
        public static string T(string key,int coins=LocalRewardedPolicy143.RewardCoins){int n=GameLocale.Current;string[] text;
            switch(key){
                case "policy":text=new[]{"{0} coins for each completed video","{0} monedas por cada vídeo completo","{0} pièces par vidéo regardée en entier","{0} Münzen für jedes vollständig angesehene Video","{0} монет за каждое досмотренное видео"};break;
                case "unavailable":text=new[]{"Video ads are currently unavailable.","Los vídeos no están disponibles.","Les vidéos sont indisponibles.","Videos sind derzeit nicht verfügbar.","Рекламные видео пока недоступны."};break;
                case "unavailableAction":text=new[]{"Unavailable","No disponible","Indisponible","Nicht verfügbar","Недоступно"};break;
                case "watch":text=new[]{"Watch video","Ver vídeo","Voir la vidéo","Video ansehen","Смотреть видео"};break;
                case "retry":text=new[]{"Check again","Comprobar","Vérifier","Erneut prüfen","Проверить"};break;
                case "pending":text=new[]{"Checking your pending video reward.","Comprobando el premio pendiente.","Vérification de la récompense en attente.","Ausstehende Belohnung wird geprüft.","Проверяем ожидающую награду за видео."};break;
                case "checking":text=new[]{"Checking video rewards…","Comprobando premios de vídeo…","Vérification des récompenses vidéo…","Videobelohnungen werden geprüft…","Проверяем награды за видео…"};break;
                case "checkFailed":text=new[]{"Could not check rewards. Please try again.","No se pudieron comprobar los premios. Inténtalo de nuevo.","Impossible de vérifier les récompenses. Réessayez.","Belohnungen konnten nicht geprüft werden. Erneut versuchen.","Не удалось проверить награды. Попробуйте ещё раз."};break;
                case "loading":text=new[]{"Loading video… Use Next and Close when shown.","Cargando vídeo… Usa la flecha y el botón de cierre cuando aparezcan.","Chargement… Utilisez la flèche et le bouton de fermeture lorsqu’ils apparaissent.","Video lädt… Pfeil und Schließen nutzen, sobald sie erscheinen.","Загружаем видео… Используйте стрелку и кнопку закрытия, когда они появятся."};break;
                case "blocked":text=new[]{"Please finish your current game action first.","Termina primero la acción actual del juego.","Terminez d’abord l’action en cours.","Beende zuerst die aktuelle Spielaktion.","Сначала завершите текущее действие в игре."};break;
                case "cooldownIn":text=new[]{"Next free reward in {0}","Próximo premio gratis en {0}","Prochaine récompense dans {0}","Nächste Gratis-Belohnung in {0}","Следующая награда через {0}"};break;
                case "busy":text=new[]{"Please wait…","Espera…","Veuillez patienter…","Bitte warten…","Подождите…"};break;
                case "failed":text=new[]{"No reward confirmed. Please try again.","Premio no confirmado. Inténtalo de nuevo.","Récompense non confirmée. Réessayez.","Keine Belohnung bestätigt. Erneut versuchen.","Награда не подтверждена. Попробуйте ещё раз."};break;
                case "received":text=new[]{"{0} coins added to your wallet.","{0} monedas añadidas al monedero.","{0} pièces ajoutées au portefeuille.","{0} Münzen wurden gutgeschrieben.","На баланс зачислено {0} монет."};break;
                case "limit":text=new[]{"Today's three rewards have been collected.","Ya has recibido los tres premios de hoy.","Les trois récompenses du jour sont reçues.","Die drei Tagesbelohnungen sind abgeholt.","Все три награды за сегодня уже получены."};break;
                case "cooldown":text=new[]{"Next free reward available soon.","Próximo premio gratis disponible pronto.","Prochaine récompense bientôt disponible.","Nächste Gratis-Belohnung bald verfügbar.","Следующая награда скоро появится."};break;
                default:return key;
            }
            string value=text[Math.Max(0,Math.Min(4,n))];
            return key=="policy"||key=="received"?string.Format(CultureInfo.InvariantCulture,value,coins):value;
        }
    }
    // What the card needs from its host, so the wording rules stay plain data.
    public sealed class AdCardState85 {public bool present,local,pending,installed,busy,reading,loading,ready,idle,readFailed,rewarded;public string error;public AdStatus85 status;public int receivedCoins;public long now;}
    public sealed class AdShopView85 {
        public string message,button,action;
        public int rewardCoins=LocalRewardedPolicy143.RewardCoins;
        public static AdShopView85 From(RewardedShop85 host)=>Build(host?host.Card():new AdCardState85());
        public static AdShopView85 Build(AdCardState85 s){
            var v=new AdShopView85{message=AdText85.T("unavailable"),button=AdText85.T("unavailableAction"),action="disabled"};
            if(s.status!=null&&s.status.rewardCoins>0)v.rewardCoins=s.status.rewardCoins;
            if(!s.present)return v;
            // An uninstalled provider cannot open a video. Keep any durable
            // pending claim recoverable, but do not show a transient wait while
            // the unavailable staging offer reconciles in the background.
            if(s.pending&&!s.busy){v.message=AdText85.T("pending");v.button=AdText85.T("retry");v.action="ad:retry";return v;}
            if(!s.installed)return v;
            if(s.busy){v.message=AdText85.T(s.loading?"loading":s.pending&&!s.reading?"pending":"checking");v.button=AdText85.T("busy");return v;}
            if(!s.ready){
                // A direct-wallet profile can become ready after a temporary
                // migration/network failure. The existing retry action must
                // remain reachable without promising or granting a video.
                if(s.local){v.message=AdText85.T("checkFailed");v.button=AdText85.T("retry");v.action="ad:retry";}
                return v;
            }
            v.button=AdText85.T("retry");v.action="ad:retry";
            if(s.readFailed){v.message=AdText85.T("checkFailed");return v;}
            if(s.status==null){v.message=s.rewarded?AdText85.T("received",s.receivedCoins>0?s.receivedCoins:v.rewardCoins):AdText85.T(s.error!=null?"failed":"checking");return v;}
            if(s.status.available){v.message=s.error!=null?AdText85.T("failed"):"";v.button=AdText85.T("watch");v.action="ad:watch";if(!s.idle){v.message=AdText85.T("blocked");v.action="disabled";}}
            else if(s.status.reason=="daily_limit")v.message=AdText85.T("limit");
            else if(s.status.reason=="cooldown"){long left=s.status.nextEligibleAt-s.now;v.message=s.now>0&&left>0?string.Format(AdText85.T("cooldownIn"),left/60+":"+(left%60).ToString("00")):s.now>0?AdText85.T("checking"):AdText85.T("cooldown");}
            return v;
        }
        public static bool Expired(AdStatus85 status,long now)=>status!=null&&now>0&&(status.reason=="cooldown"&&now>=status.nextEligibleAt||status.reason=="daily_limit"&&now>=status.nextDayAt);
        // The Home plate, from the last status and the server clock. A failed read is never shown as Ready.
        public static string HomePlate(bool visible,bool installed,bool busy,bool pending,bool readFailed,AdStatus85 status,long now,out bool eligible){
            eligible=visible&&status!=null&&status.enabled&&status.available&&!busy&&installed&&!readFailed;
            if(!visible)return "";if(eligible)return "Ready";if(busy||pending||Expired(status,now))return "...";if(readFailed||status==null)return "-";
            return status.reason=="daily_limit"?status.remainingToday+"/"+status.dailyLimit:status.reason=="cooldown"?"Later":"-";
        }
    }
    public static class RewardedAdsLayout85 {
        const float VisualHeight=116;
        public const int StatusFontSize=12;
        // Keep the reward control close to its localized caption while retaining
        // at least a 44 px touch height and room for longer unavailable labels.
        public static float ActionWidth(float cardWidth,string label)=>Math.Min(cardWidth-24,Math.Max(136,32+(label??"").Length*8));
        static HomeElement Add(HomeFrame f,string id,string kind,float x,float y,float w,float h,string text="",int size=14,string asset="",string action=""){
            var e=new HomeElement{id=id,kind=kind,x=x,y=y,width=w,height=h,text=text,fontSize=size,asset=asset,color=kind=="text"||kind=="subtext"?"#21465E":"#FFFFFF",action=action,sliced=kind=="sprite"};f.elements.Add(e);return e;
        }
        public static float AddCard(HomeFrame f,float x,float y,float w,AdShopView85 v){
            bool hasStatus=!string.IsNullOrEmpty(v.message);
            float height=VisualHeight+(hasStatus?36:0);
            Add(f,"ad-card","sprite",x,y,w,height,asset:"SP_Mega");
            const float artInset=5;
            Add(f,"ad-card-background","cover",artInset,artInset,w-2*artInset,height-2*artInset,
                asset:"SP_VideoRewardBackground").parent="ad-card";

            float visualWidth=Math.Min(w,388),visualX=x+(w-visualWidth)/2;
            float artSize=Math.Min(106,visualWidth*.36f),rightX=visualX+artSize+22,rightWidth=visualWidth-artSize-36;
            Art(f,"ad-video-art","Rewarded_Video_Icon",visualX+14,y+(VisualHeight-artSize)/2,artSize);
            float rewardX=rightX+(rightWidth-106)/2;
            Art(f,"ad-reward-coin","RewardCoin",rewardX,y+12,36);
            var amount=Add(f,"ad-reward-count","lefttext",rewardX+42,y+7,64,46,
                "+"+v.rewardCoins.ToString(CultureInfo.InvariantCulture),33);
            amount.color="#183E58";

            float bw=Math.Min(rightWidth,ActionWidth(w,v.button)),bx=rightX+(rightWidth-bw)/2,by=y+57;
            Add(f,"ad-action-art","sprite",bx,by,bw,46,asset:v.action=="disabled"?ShopButtonStyle.Disabled:ShopButtonStyle.Action);
            var label=Add(f,"ad-action-label","text",bx+11,by+5,bw-22,34,v.button,16);label.color=v.action=="disabled"?"#F3F0E9":"#FFFFFF";
            var hit=Add(f,"ad-action","group",bx,by,bw,46,action:v.action);
            hit.label=v.action=="ad:watch"?v.button+". "+AdText85.T("policy",v.rewardCoins):v.button;
            if(hasStatus)Add(f,"ad-status","adparagraph",x+16,y+111,w-32,33,v.message,StatusFontSize).color="#526D7D";
            return height+12;
        }
        static void Art(HomeFrame f,string id,string asset,float x,float y,float size){
            var icon=Add(f,id,"sprite",x,y,size,size,asset:asset);
            icon.sliced=false;icon.preserveAspect=true;
        }
    }
}
