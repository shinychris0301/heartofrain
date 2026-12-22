using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardModel
    {
        bool hasObstacleLayers;

        static bool ShieldsLowerLayer(Piece piece) =>
            piece != null && !piece.IsMatchPiece && (piece.family != "power" || piece.CameraBound);

        // A Rocket line, one Seeker impact or one tool stroke acts on the surface
        // it encountered. A separate impact in the same cascade gets a fresh view.
        void BeginLayerContact(BoardStep step, string activation)
        {
            if (!hasObstacleLayers || step == null || activation == null) return;
            if (step.obstacleSurfaces == null)
                step.obstacleSurfaces = new Dictionary<string, Dictionary<int, int>>(StringComparer.Ordinal);
            if (step.obstacleSurfaces.ContainsKey(activation)) return;
            var surface = new Dictionary<int, int>();
            foreach (var cell in Pieces)
                if (ShieldsLowerLayer(cell.Value))
                    surface.Add(cell.Key, cell.Value.FootprintOwnerId == 0 ? cell.Value.id : cell.Value.FootprintOwnerId);
            step.obstacleSurfaces.Add(activation, surface);
        }

        static int CoverAtStart(BoardStep step, string activation, int key)
        {
            if (activation != null && step?.obstacleSurfaces != null &&
                step.obstacleSurfaces.TryGetValue(activation, out var surface) && surface.TryGetValue(key, out int id))
                return id;
            return 0;
        }

        void InitializeObstacleLayers()
        {
            hasObstacleLayers = Level.snowCells?.Length > 0 || Level.diamondKeys?.Length > 0 || Level.concealedGuardianCells?.Length > 0 || Level.soilMode || Level.concealedPumpkinCells?.Length > 0 || Level.concealedMummyCells?.Length > 0 || Level.frostWalls?.Length > 0 ||
                Level.UsesChapterFiveObstacles && (Goals.ContainsKey("riverfish") || Goals.ContainsKey("spiketrap")) ||
                Level.UsesChapterFourObstacles && Goals.ContainsKey("petal") ||
                Level.obstacles.Any(p => p.family == "safe" || p.family == "referencevault");
        }
    }
}
