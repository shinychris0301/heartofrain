using System;
using System.Collections.Generic;
using HeartOfTheRain.App.Localization;
namespace HeartOfTheRain.App.Celebrations
{
    public static class CelebrationText
    {
        static readonly Dictionary<string,string[]> Text=new Dictionary<string,string[]> {
            {"Boris",new[]{"Boris","Borís","Boris","Boris","Борис"}},
            {"Chapter 4 · The First Clear Stream",new[]{"Chapter 4 · The First Clear Stream","Capítulo 4 · La primera corriente clara","Chapitre 4 · Le premier ruisseau limpide","Kapitel 4 · Der erste klare Wasserlauf","Глава 4 · Первый чистый поток"}},
            {"By evening, the first trickle reaches a dry furrow.",new[]{"By evening, the first trickle reaches a dry furrow.","Al anochecer, un hilo de agua llega al surco seco.","Le soir venu, un filet d’eau atteint le sillon asséché.","Am Abend erreicht das erste Rinnsal eine trockene Furche.","К вечеру первая струйка воды доходит до сухой борозды."}},
            {"A good canal begins with a truthful measure.",new[]{"A good canal begins with a truthful measure.","Un buen canal empieza con una medida exacta.","Un bon canal commence par une mesure juste.","Ein guter Kanal beginnt mit einem genauen Maß.","Хороший канал начинается с верной мерки."}},
            {"Daria designs a gate to share the water. Boris forges its hinges.",new[]{"Daria designs a gate to share the water. Boris forges its hinges.","Daria diseña una compuerta para repartir el agua. Borís forja las bisagras.","Daria dessine une vanne pour répartir l’eau. Boris en forge les gonds.","Darja entwirft ein Wehr, um das Wasser zu verteilen. Boris schmiedet die Scharniere.","Дарья чертит затвор, чтобы делить воду поровну. Борис куёт петли."}},
            {"Congratulations",new[]{"Congratulations","Felicidades","Félicitations","Glückwunsch","Поздравляем"}},
            {"Well done!",new[]{"Well done!","¡Muy bien!","Bravo !","Gut gemacht!","Отлично!"}},
            {"Wonderful!",new[]{"Wonderful!","¡Maravilloso!","Magnifique !","Wunderbar!","Прекрасно!"}},
            {"You did it!",new[]{"You did it!","¡Lo lograste!","Tu as réussi !","Geschafft!","Получилось!"}},
            {"The village well is restored.",new[]{"The village well is restored.","El pozo del pueblo está restaurado.","Le puits du village est restauré.","Der Dorfbrunnen ist wiederhergestellt.","Деревенский колодец восстановлен."}},
            {"You did it! The well is working again.",new[]{"You did it! The well is working again.","¡Lo lograste! El pozo vuelve a funcionar.","Tu as réussi ! Le puits fonctionne à nouveau.","Geschafft! Der Brunnen funktioniert wieder.","Получилось! Колодец снова работает."}},
            {"Watch celebration",new[]{"Watch celebration","Ver celebración","Voir la célébration","Feier ansehen","Смотреть празднование"}},
            {"Village restored",new[]{"Village restored","Pueblo restaurado","Village restauré","Dorf wiederhergestellt","Деревня восстановлена"}},
            {"Keeper Orel",new[]{"Keeper Orel","El guardián Orel","Le gardien Orel","Hüter Orel","Хранитель Орёл"}},
            {"The Heart shines brightest when its blessing reaches everyone.",new[]{"The Heart shines brightest when its blessing reaches everyone.","El Corazón brilla más cuando su bendición llega a todos.","Le Cœur brille le plus fort quand sa bénédiction atteint tout le monde.","Das Herz leuchtet am hellsten, wenn sein Segen alle erreicht.","Сердце сияет ярче всего, когда его благословение достигает каждого."}},
            {"Let's bring the Heart's blessing to the farms beyond Murom.",new[]{"Let's bring the Heart's blessing to the farms beyond Murom.","Llevemos la bendición del Corazón a las granjas de las afueras de Múrom.","Portons la bénédiction du Cœur aux fermes au-delà de Mourom.","Bringen wir den Segen des Herzens zu den Höfen vor Murom.","Пусть дар Сердца дойдёт и до хуторов за Муромом."}},
            {"Chapter 3 · A Channel Toward Home",new[]{"Chapter 3 · A Channel Toward Home","Capítulo 3 · Un canal hacia casa","Chapitre 3 · Un canal vers le village","Kapitel 3 · Ein Kanal in die Heimat","Глава 3 · Канал, ведущий к дому"}},
            {"Daria maps a channel from the river to the farms. Boris checks the slope.",new[]{"Daria maps a channel from the river to the farms. Boris checks the slope.","Daria traza un canal del río a las granjas. Borís comprueba la pendiente.","Daria trace un canal de la rivière aux fermes. Boris en vérifie la pente.","Darja plant einen Kanal vom Fluss zu den Höfen. Boris prüft das Gefälle.","Дарья намечает путь канала от реки к полям. Борис проверяет уклон."}},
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
