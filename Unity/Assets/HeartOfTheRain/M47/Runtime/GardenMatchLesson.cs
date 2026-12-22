using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayScreen
    {
        static bool IsGardenLesson(int level) => level == 231 || level == 235 || level == 305;

        void BeginGardenLesson()
        {
            if (CurrentLevel == 305)
            {
                BeginRainKeyLesson();
                return;
            }
            // Ledger coordinates are measured from the top of the reference board.
            var from = CurrentLevel == 235 ? new Cell(2,5) : board.Turn == 0 ? new Cell(5,6) : new Cell(7,5);
            var to = CurrentLevel == 235 ? new Cell(1,5) : new Cell(from.x,from.y-1);
            var recorded = new[] {from,to};
            var candidates = new[] {recorded}.AsEnumerable();
            if (CurrentLevel == 231 && board.Turn == 1)
                candidates = candidates.Concat(board.LegalSwaps());
            var checkpoint = board.Checkpoint();
            foreach (var pair in candidates)
            {
                var trial = BoardModel.FromCheckpoint(board.Level,checkpoint);
                var move = trial.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
                if (!move.accepted) continue;
                bool demonstratesLesson = CurrentLevel == 235
                    ? move.steps.SelectMany(s => s.created).Any(p => p.family=="spiketrap")
                    : board.Turn == 0 ? move.steps.Any(s => s.kind=="bloomCapture")
                    : move.steps.SelectMany(s => s.removed).Any(r => r.piece.family=="bloom" && r.piece.power>=0);
                if (!demonstratesLesson) continue;
                lessonFrom = pair[0];
                lessonTo = pair[1];
                ResetHint();
                return;
            }
        }

        static readonly string[][] gardenInstructions =
        {
            new[] { "Make a power-up beside the Snap Bloom.", "Crea un potenciador junto a la flor.", "Créez un bonus à côté de la fleur.", "Erzeuge einen Booster neben der Blüte.", "Создайте усилитель рядом с цветком." },
            new[] { "Match beside the closed flower to free its power-up.", "Combina junto a la flor cerrada para liberar el potenciador.", "Alignez des pièces près de la fleur fermée pour libérer son bonus.", "Bilde eine Reihe neben der geschlossenen Blüte, um den Booster zu befreien.", "Соберите ряд рядом с закрытым цветком, чтобы освободить усилитель." },
            new[] { "Slide the Rocket left to raise the thorns.", "Desliza el cohete hacia la izquierda para levantar las espinas.", "Faites glisser la fusée à gauche pour faire sortir les épines.", "Schiebe die Rakete nach links, um die Dornen anzuheben.", "Сдвиньте ракету влево, чтобы поднять шипы." }
        };

        void BeginRainKeyLesson()
        {
            // Both filmed swipes cross (5,9). Only guide a gesture if it still
            // uncovers the photographed key on this player's actual opening.
            var from = board.Turn == 0 ? new Cell(4,9) : new Cell(5,10);
            var to = new Cell(5,9);
            var tile = board.At(from.x,from.y);
            if (tile?.family != "gem" || tile.color != (board.Turn == 0 ? 4 : 5) || board.At(to.x,to.y)?.family != "gem") return;
            var trial = BoardModel.FromCheckpoint(board.Level,board.Checkpoint());
            var result = trial.Swap(from.x,from.y,to.x,to.y);
            if (!result.accepted) return;
            bool collected = result.steps.SelectMany(s => s.damage).Any(d => d.family == "diamondkey" && d.x == 5 && d.y == 9);
            bool revealed = !board.CoveredFloor.Contains(board.Key(5,9)) && trial.CoveredFloor.Contains(trial.Key(5,9)) &&
                !trial.CoveredFloor.Contains(trial.Key(4,9));
            if (board.Turn == 0 ? !revealed || collected : !collected) return;
            lessonFrom = from;
            lessonTo = to;
            ResetHint();
        }

        static readonly string[][] rainKeyInstructions =
        {
            new[] { "Match the Suns to uncover part of the Rain Key.", "Combina los soles para descubrir parte de la llave de lluvia.", "Alignez les soleils pour révéler une partie de la clé de pluie.", "Verbinde die Sonnen, um einen Teil des Regenschlüssels freizulegen.", "Соберите солнца и откройте часть дождевого ключа." },
            new[] { "Match the Water Drops to free the Rain Key.", "Combina las gotas de agua para liberar la llave de lluvia.", "Alignez les gouttes d’eau pour libérer la clé de pluie.", "Verbinde die Wassertropfen, um den Regenschlüssel freizulegen.", "Соберите капли и освободите дождевой ключ." }
        };

        string GardenLessonCaption() => CurrentLevel == 305 ? rainKeyInstructions[board.Turn == 0 ? 0 : 1][GameLocale.Current] :
            gardenInstructions[CurrentLevel==235 ? 2 : board.Turn==0 ? 0 : 1][GameLocale.Current];
    }
}
