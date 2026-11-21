using System.Linq;
using UnityEngine;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.M47 {
    public sealed partial class GameplayScreen {
        bool UseFinaleSafeCounter => board.Level.FloorRevealedBySafe && board.Level.cabinetColorVersion == 1;

        void CreateSafeCounter(){
            if(UseFinaleSafeCounter)hud.SafeDesign416=true;
            hud.SetSafeCounter(null,Vector2.zero);
        }

        void UpdateSafeCounter(){
            if(board==null||board.Level.obstacles==null||!board.Level.obstacles.Any(o=>o.family=="safe"))return;
            BoardSnapshot shown=current==null?idle:current.before;
            if(current!=null&&clock-started>=.12f&&current.damage.Any(d=>d.family=="safe"))
                shown=current.after;
            bool finaleLock=UseFinaleSafeCounter;
            var safe=finaleLock||SafePresentation416.EnabledFor(board.Level)
                ?SafePresentation416.Visible(idle,current,clock-started,finaleLock)
                :shown.pieces.FirstOrDefault(p=>p.family=="safe"&&p.IsAnchor);
            if(safe==null){hud.SetSafeCounter(null,Vector2.zero);return;}
            var cell=finaleLock||safeVisual!=null?SafePresentation416.CounterCell(safe):new Vector2(safe.x+(safe.safeWidth-1)*.5f,safe.y+(safe.safeWidth==4?2.55f:3.55f));
            var world=root.TransformPoint(Position(cell.x,cell.y));
            hud.SetSafeCounter(safe,view.WorldToScreenPoint(world));
        }
    }
}
