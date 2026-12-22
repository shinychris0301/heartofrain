using System;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.M47
{
    public sealed partial class GameplayScreen
    {
        static bool IsChapterFourMatchLesson(int number) => number == 161 || number == 181 || number == 182 || number == 185;

        void BeginChapterFourMatchLesson()
        {
            if (board.Level.chapterFourReferenceVersion != 1) return;
            var checkpoint = board.Checkpoint();
            Cell[][] candidates;
            switch (CurrentLevel)
            {
                case 161:
                    int row = board.Turn == 0 ? 7 : 8;
                    candidates = new[] { new[] { new Cell(6, row), new Cell(5, row) } };
                    break;
                case 185:
                    int column = board.Turn == 0 ? 5 : 2;
                    candidates = new[] { new[] { new Cell(column, 7), new Cell(column, 8) } };
                    break;
                default:
                    candidates = board.LegalSwaps().Where(pair =>
                        pair.All(cell => board.At(cell.x, cell.y)?.family == "gem")).ToArray();
                    break;
            }
            foreach (var pair in candidates)
            {
                var from = pair[0];
                var to = pair[1];
                var trial = BoardModel.FromCheckpoint(board.Level, checkpoint);
                var turn = trial.Swap(from.x, from.y, to.x, to.y);
                if (!turn.accepted || !ShowsChapterFourLesson(trial, turn)) continue;
                lessonFrom = from;
                lessonTo = to;
                ResetHint();
                return;
            }
        }

        bool ShowsChapterFourLesson(BoardModel trial, TurnResult turn)
        {
            var impacts = turn.steps.SelectMany(step => step.damage);
            switch (CurrentLevel)
            {
                case 161:
                    return board.Turn == 0
                        ? impacts.Any(hit => hit.family == "frosttrellis" && hit.afterHP < hit.beforeHP)
                        : turn.steps.Any(step => step.kind == "trellisMend");
                case 181:
                    return impacts.Any(hit => hit.family == "blossomreel" && hit.afterHP < hit.beforeHP);
                case 182:
                    return trial.Goals.TryGetValue("petal", out int petals) && petals > 0;
                case 185:
                    return board.Turn == 0
                        ? turn.steps.SelectMany(step => step.created).Where(p => p.family == "power" && (p.power == 4 || p.power == 5))
                              .Any(rocket => trial.Pieces.Values.Any(piece => piece.id == rocket.id && trial.WatchLanternLocksPower(piece)))
                        : impacts.Any(hit => hit.family == "watchlantern" && hit.afterHP < hit.beforeHP) &&
                          board.Pieces.Values.Where(board.WatchLanternLocksPower)
                            .Any(held => trial.Pieces.Values.Any(piece => piece.id == held.id && trial.CanActivatePower(piece)));
                default:
                    return false;
            }
        }

        static readonly string[][] chapterFourInstructions =
        {
            new[] { "Make a match beside the frost to crack it.", "Combina junto a la escarcha para agrietarla.",
                "Alignez des pièces près du givre pour le fissurer.", "Bilde eine Reihe neben dem Frost, um ihn aufzubrechen.",
                "Соберите ряд рядом с инеем, чтобы он треснул." },
            new[] { "Match farther away and watch the frost repair itself.", "Combina más lejos y observa cómo se regenera la escarcha.",
                "Alignez des pièces plus loin et regardez le givre se reformer.", "Bilde weiter entfernt eine Reihe und beobachte, wie der Frost zurückkehrt.",
                "Соберите ряд подальше и посмотрите, как иней восстановится." },
            new[] { "Match beside the Blossom Reel to wind it back.", "Combina junto al carrete florido para enrollarlo.",
                "Alignez des pièces près de la bobine fleurie pour l’enrouler.", "Bilde eine Reihe neben der Blütenspule, um sie aufzuwickeln.",
                "Соберите ряд рядом с цветочной катушкой, чтобы смотать её." },
            new[] { "Match here to release the reels and scatter petals.", "Combina aquí para soltar los carretes y esparcir pétalos.",
                "Alignez des pièces ici pour libérer les bobines et disperser les pétales.", "Bilde hier eine Reihe, um die Spulen auszulösen und Blütenblätter zu verstreuen.",
                "Соберите ряд здесь, чтобы освободить катушки и рассыпать лепестки." },
            new[] { "Make a Rocket beside the Watch Lantern to see it get caught.", "Crea un cohete junto al farol guardián para ver cómo lo atrapa.",
                "Créez une fusée près de la lanterne pour la voir la capturer.", "Erzeuge eine Rakete neben der Wachlaterne und beobachte, wie sie sie einfängt.",
                "Создайте ракету рядом с дозорным фонарём и посмотрите, как он её поймает." },
            new[] { "Slide this Rocket up to free the caught Rocket.", "Desliza este cohete hacia arriba para liberar el cohete atrapado.",
                "Faites glisser cette fusée vers le haut pour libérer la fusée capturée.", "Schiebe diese Rakete nach oben, um die gefangene Rakete zu befreien.",
                "Сдвиньте эту ракету вверх, чтобы освободить пойманную ракету." }
        };

        string ChapterFourMatchLessonCaption()
        {
            int index = CurrentLevel == 161 ? board.Turn : CurrentLevel == 181 ? 2 :
                CurrentLevel == 182 ? 3 : 4 + board.Turn;
            return chapterFourInstructions[index][Math.Max(0, Math.Min(4, GameLocale.Current))];
        }
    }
}
