using System;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayScreen
    {
        ObstacleCell[] vaultCounterAnchors = Array.Empty<ObstacleCell>();

        void CreateSafeCounter()
        {
            var concealedCases = board.Level.AllReferenceVaults().SelectMany(v => v.payload ?? Array.Empty<ObstacleCell>())
                .Where(o => o.family==ChapterSevenArtwork.Case);
            vaultCounterAnchors = board.Level.obstacles.Concat(concealedCases).Where(o => o.family=="safe" || o.family=="referencevault" ||
                o.family==ChapterSevenArtwork.Case).ToArray();
            hud.PrepareVaultCounters(vaultCounterAnchors.Length);
        }

        void UpdateSafeCounter()
        {
            var shown = current == null ? idle : current.before;
            if (shown == null || vaultCounterAnchors.Length == 0) return;
            for (int i=0; i<vaultCounterAnchors.Length; i++)
            {
                var location = vaultCounterAnchors[i];
                Piece source = null;
                foreach (var piece in shown.pieces)
                    if (piece.x==location.x && piece.y==location.y && piece.family==location.family && piece.IsAnchor)
                    {
                        source=piece;
                        break;
                    }
                float age = clock-started;
                if (source == null && current != null && location.family == ChapterSevenArtwork.Case)
                {
                    foreach (var cover in shown.pieces)
                        if (cover.x==location.x && cover.y==location.y && cover.family=="referencevault" &&
                            current.removed.Exists(r => r.piece.id==cover.ownerId && r.time<=age))
                        {
                            source = current.created.Find(p=>p.family==location.family && p.x==location.x && p.y==location.y);
                            break;
                        }
                }
                var visible = SafePresentation416.VisibleAnchor(source,current,age,board.Level.FloorRevealedBySafe);
                Vector2 screen = Vector2.zero;
                float cellPixels = 0;
                if (visible != null)
                {
                    var definition = visible.family=="referencevault" ? board.Level.VaultAt(visible.x,visible.y) : null;
                    bool jewelCase = visible.family == ChapterSevenArtwork.Case;
                    Vector2 cell = jewelCase ? new Vector2(visible.x + 1, visible.y + .05f) :
                        definition == null ? SafePresentation416.CounterCell(visible) :
                        new Vector2(visible.x+(definition.width-1)*.5f,visible.y+(definition.height-1)*.5f);
                    screen = view.WorldToScreenPoint(root.TransformPoint(Position(cell.x,cell.y)));
                    if (jewelCase)
                        cellPixels = Mathf.Abs(view.WorldToScreenPoint(root.TransformPoint(Position(cell.x+1,cell.y))).x-screen.x);
                }
                hud.ShowVaultCounter(i,visible,screen,cellPixels);
            }
        }
    }
}
