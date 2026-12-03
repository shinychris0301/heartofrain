using System.Linq;
using UnityEngine;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.M47 {
    public sealed partial class GameplayScreen {
        bool UseFinaleSafeCounter => board.Level.FloorRevealedBySafe && board.Level.cabinetColorVersion == 1;

        void CreateSafeCounter(){
            if(UseFinaleSafeCounter)hud.SafeDesign416=true;
            hud.SetSafeCounter(null,Vector2.zero);
            hud.SetSecondVaultCounter(null,Vector2.zero);
        }

        void UpdateSafeCounter(){
            if(board==null||board.Level.obstacles==null||!board.Level.obstacles.Any(o=>o.family=="safe"||o.family=="referencevault"))return;
            BoardSnapshot shown=current==null?idle:current.before;
            if(current!=null&&clock-started>=.12f&&current.damage.Any(d=>d.family=="safe"))
                shown=current.after;
            bool finaleLock=UseFinaleSafeCounter;
            var safe=finaleLock||SafePresentation416.EnabledFor(board.Level)
                ?SafePresentation416.Visible(idle,current,clock-started,finaleLock)
                :shown.pieces.FirstOrDefault(p=>(p.family=="safe"||p.family=="referencevault")&&p.IsAnchor);
            if(safe!=null&&safe.family=="referencevault"&&current!=null){
                var contact=current.damage.Where(d=>d.id==safe.id&&clock-started>=d.time).OrderBy(d=>d.time).LastOrDefault();
                if(contact!=null){safe=safe.Copy();safe.hp=contact.afterHP;safe.color=contact.afterColor;if(safe.hp<=0)safe=null;}
            }
            if(safe==null){hud.SetSafeCounter(null,Vector2.zero);hud.SetSecondVaultCounter(null,Vector2.zero);return;}
            var cell=finaleLock||safeVisual!=null?SafePresentation416.CounterCell(safe):new Vector2(safe.x+(safe.safeWidth-1)*.5f,safe.y+(safe.safeWidth==4?2.55f:3.55f));
            if(safe.family=="referencevault"){
                var definition=board.Level.VaultAt(safe.x,safe.y);
                cell=new Vector2(safe.x+(definition.width-1)*.5f,safe.y+(definition.height-1)*.5f);
            }
            var world=root.TransformPoint(Position(cell.x,cell.y));
            hud.SetSafeCounter(safe,view.WorldToScreenPoint(world));
            if(board.Level.additionalReferenceVaults?.Length>0){
                var other=shown.pieces.FirstOrDefault(p=>p.family=="referencevault" && p.IsAnchor && p.id!=safe.id);
                Vector2 position=Vector2.zero;
                if(other!=null){
                    var def=board.Level.VaultAt(other.x,other.y);
                    position=view.WorldToScreenPoint(root.TransformPoint(Position(other.x+(def.width-1)*.5f,other.y+(def.height-1)*.5f)));
                }
                hud.SetSecondVaultCounter(other,position);
            }
        }
    }
}
