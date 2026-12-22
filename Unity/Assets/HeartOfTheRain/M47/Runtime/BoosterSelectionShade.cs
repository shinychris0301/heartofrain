using HeartOfTheRain.App.Home;
using HeartOfTheRain.M46;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayScreen
    {
        int FocusedBooster()
        {
            if (pause || ReviewInputBlocked || hud.IsBlocking || board.Status != "Playing") return -1;
            // Keep the tap focused through the book's arrival. Clear the shade when it lifts.
            if (current?.booster?.kind == BoosterKind.Atlas)
                return clock - started < BoosterTimeline.AtlasLiftStart ? (int)BoosterKind.Atlas : -1;
            if (!CanAct) return -1;
            if (board.OpeningHammerPending && hammerStage > 0) return (int)BoosterKind.Hammer;
            if (board.GuidedOpeningAxePending && hud.OpeningAxeExplanationSeen432) return (int)BoosterKind.Axe;
            if (board.GuidedOpeningRamPending && hud.OpeningRamExplanationSeen425) return (int)BoosterKind.Ram;
            if (board.OpeningAtlasPending && hud.OpeningAtlasExplanationSeen441) return (int)BoosterKind.Atlas;
            return boosterSelection;
        }
    }

    public sealed partial class GameplayHUD
    {
        BoosterSelectionShade selectionShade;
        int focusedBooster = -1;
        int previousButtonIndex;

        public void SetBoosterFocus(int kind, BoardModel model, Rect boardScreen)
        {
            if (kind != focusedBooster)
            {
                if (focusedBooster >= 0)
                    boosterButtons[focusedBooster].transform.SetSiblingIndex(previousButtonIndex);
                focusedBooster = kind;
                if (kind < 0)
                {
                    selectionShade.gameObject.SetActive(false);
                    return;
                }
                if (!selectionShade)
                {
                    selectionShade = GO("Booster selection shade", bar).AddComponent<BoosterSelectionShade>();
                    selectionShade.color = new Color(0, 0, 0, .76f);
                }
                selectionShade.gameObject.SetActive(true);
                selectionShade.transform.SetAsLastSibling();
                var button = boosterButtons[kind].transform;
                previousButtonIndex = button.GetSiblingIndex();
                // Draw the real panel, icon and stock badge over the shade.
                // Its transparent corners still show the dimmed garden.
                button.SetAsLastSibling();
                PageBackdrop90.Fill(selectionShade, canvas);
            }
            if (kind >= 0) selectionShade.SetBoard(model, boardScreen);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BoosterSelectionShade : MaskableGraphic
    {
        BoardModel board;
        Rect bounds;

        public void SetBoard(BoardModel model, Rect screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen.min, null, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen.max, null, out var max);
            var local = new Rect(min, max - min);
            if (board == model && bounds == local) return;
            board = model;
            bounds = local;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (board == null) return;
            foreach (var part in RamSpotlight425.PaintedRects(rectTransform.rect, bounds, default, false))
                BoosterBoardShade.Quad(mesh, part, color);

            var level = board.Level;
            float width = bounds.width / level.columns, height = bounds.height / level.rows;
            for (int y = 0; y < level.rows; y++)
            for (int x = 0; x < level.columns; x++)
                if (!board.Inside(x, y))
                    BoosterBoardShade.Quad(mesh, new Rect(bounds.xMin + x * width, bounds.yMin + y * height, width, height), color);
        }
    }
}
