using System;
using System.Collections.Generic;
using HeartOfTheRain.App.Localization;
namespace HeartOfTheRain.App.Celebrations
{
    public static class CelebrationText
    {
        static readonly Dictionary<string,string[]> Text=new Dictionary<string,string[]> {
            {"Well done!",new[]{"Well done!","¡Muy bien!","Bravo !","Gut gemacht!","Отлично!"}},
            {"Wonderful!",new[]{"Wonderful!","¡Maravilloso!","Magnifique !","Wunderbar!","Прекрасно!"}},
            {"You did it!",new[]{"You did it!","¡Lo lograste!","Tu as réussi !","Geschafft!","Получилось!"}},
            {"The village well is restored.",new[]{"The village well is restored.","El pozo del pueblo está restaurado.","Le puits du village est restauré.","Der Dorfbrunnen ist wiederhergestellt.","Деревенский колодец восстановлен."}},
            {"You did it! The well is working again.",new[]{"You did it! The well is working again.","¡Lo lograste! El pozo vuelve a funcionar.","Tu as réussi ! Le puits fonctionne à nouveau.","Geschafft! Der Brunnen funktioniert wieder.","Получилось! Колодец снова работает."}},
            {"Watch celebration",new[]{"Watch celebration","Ver celebración","Voir la célébration","Feier ansehen","Смотреть празднование"}},
            {"Village restored",new[]{"Village restored","Pueblo restaurado","Village restauré","Dorf wiederhergestellt","Деревня восстановлена"}},
            {"Daria",new[]{"Daria","Daria","Daria","Daria","Дарья"}},
            {"The Golden Heart",new[]{"The Golden Heart","El Corazón Dorado","Le Cœur d'or","Das Goldene Herz","Золотое Сердце"}},
            {"The Golden Heart welcomes Peter and Daria to the royal courtyard.",new[]{"The Golden Heart welcomes Peter and Daria to the royal courtyard.","El Corazón Dorado recibe a Piotr y Daria en el patio real.","Le Cœur d'or accueille Pierre et Daria dans la cour royale.","Das Goldene Herz empfängt Peter und Darja im königlichen Hof.","Золотое Сердце встречает Петра и Дарью на княжеском дворе."}},
            {"Levels {0}–{1}",new[]{"Levels {0}–{1}","Niveles {0}–{1}","Niveaux {0}–{1}","Level {0}–{1}","Уровни {0}–{1}"}},
            {"Chapter {0} complete",new[]{"Chapter {0} complete","Capítulo {0} completado","Chapitre {0} terminé","Kapitel {0} abgeschlossen","Глава {0} завершена"}},
            {"Skip",new[]{"Skip","Omitir","Passer","Überspringen","Пропустить"}},
            {"Continue",new[]{"Continue","Continuar","Continuer","Weiter","Продолжить"}}
        };
        public static string T(string key) {string[] row;return Text.TryGetValue(key,out row)?row[GameLocale.Current]:GameLocale.T(key);}
        public static string Format(string key,params object[] args) {return string.Format(T(key),args);}
        public static string Praise(int level) {return T(new[]{"Well done!","Wonderful!","You did it!"}[Math.Abs(level%3)]);}
        public static IEnumerable<KeyValuePair<string,string[]>> Entries=>Text;
    }
}
