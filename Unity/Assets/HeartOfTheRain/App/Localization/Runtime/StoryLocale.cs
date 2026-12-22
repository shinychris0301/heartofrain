using HeartOfTheRain.App.Journey;

namespace HeartOfTheRain.App.Localization
{
    // Story identity, unlocks and source attribution stay in JourneyCatalog.
    // Language changes select text only. English is the source fallback.
    public static class StoryLocale
    {
        // Translations for the first three chapters. Journey uses
        // the approved bilingual entries from its catalog when available.
        static readonly string[][][] Murom = {
            new[] {
                new[] {"Dos voces junto al pozo", "El príncipe Piotr vuelve de patrullar y encuentra a su hermana menor, la princesa Daria, midiendo el pozo de la aldea. Aunque pertenecen a la familia gobernante de Múrom, trabajan y ríen con sus vecinos.", "La luz de la mañana cae sobre el borde de piedra. Piotr ayuda a reparar las piedras sueltas, y todos ven al sagrado Corazón Dorado reflejado en el agua.\n\nDaria: «Una ciudad luminosa empieza con un buen pozo, hermano»."},
                new[] {"El Corazón Dorado de Múrom", "Daria acompaña a su hermano Piotr a una reunión en honor del Corazón Dorado. Caminan entre sus vecinos sin escolta. En el santuario abierto, un cristal dorado ilumina los canales bajo las calles de Múrom.", "El guardián Orel explica que el Corazón protege el sol, el agua pura y la tierra fértil. Piotr renueva su promesa de protegerlo y Daria planea llevar su bendición a las granjas lejanas.\n\nOrel: «El Corazón brilla más cuando su bendición llega a todos»."},
                new[] {"Un canal hacia casa", "Daria traza con cuidado el recorrido de un nuevo canal de riego desde el río de aguas claras hasta las granjas al otro lado de la aldea. Borís, viejo amigo de Piotr, comprueba la pendiente con un nivel de madera, mientras Yaroslav organiza a los voluntarios.", "Piotr carga piedras junto a los trabajadores, sin apartarse de ellos por su rango de general. Al anochecer, un hilo de agua llega al primer surco seco. Daria sonríe: el don del Corazón ya llega más allá de las murallas.\n\nBorís: «Un buen canal empieza con una medida exacta»."}
            },
            new[] {
                new[] {"Deux voix près du puits", "Le prince Pierre revient de patrouille et trouve sa jeune sœur, la princesse Daria, en train de mesurer le puits du village. Bien qu'ils soient de la famille régnante de Mourom, ils travaillent et rient avec leurs voisins.", "Le soleil du matin éclaire la margelle. Pierre aide à réparer les pierres descellées, et tous voient le Cœur d'or sacré se refléter dans l'eau.\n\nDaria : « Une ville lumineuse commence par un bon puits, mon frère. »"},
                new[] {"Le Cœur d'or de Mourom", "Daria accompagne son frère Pierre à une fête en l'honneur du Cœur d'or. Ils marchent sans escorte parmi leurs voisins. Dans le sanctuaire ouvert, un cristal doré illumine les canaux sous les rues de Mourom.", "Le gardien Orel explique que le Cœur protège le soleil, l'eau pure et la terre fertile. Pierre renouvelle sa promesse de le garder, tandis que Daria veut étendre sa bénédiction aux fermes lointaines.\n\nOrel : « Le Cœur brille davantage quand sa bénédiction atteint tout le monde. »"},
                new[] {"Un canal vers le village", "Daria dessine avec soin le tracé d’un nouveau canal d’irrigation. Il conduira l’eau claire de la rivière jusqu’aux fermes au-delà du village. Boris, un vieil ami de Pierre, vérifie la pente avec un niveau en bois, tandis que Iaroslav rassemble les volontaires.", "Pierre porte les pierres avec les ouvriers, sans se tenir à l’écart malgré son rang de général. Le soir venu, un premier filet d’eau atteint un sillon asséché. Daria sourit : le don du Cœur franchit enfin les murs de la ville.\n\nBoris : « Un bon canal commence par une mesure juste. »"}
            },
            new[] {
                new[] {"Zwei Stimmen am Brunnen", "Fürst Peter kehrt von seiner Patrouille zurück und findet seine jüngere Schwester, Prinzessin Darja, beim Vermessen des Dorfbrunnens. Obwohl sie Muroms Herrscherfamilie angehören, arbeiten und lachen sie mit ihren Nachbarn.", "Morgenlicht fällt auf den Steinrand. Peter hilft, lockere Steine zu reparieren, und alle sehen das heilige Goldene Herz im Wasser gespiegelt.\n\nDarja: „Eine strahlende Stadt beginnt mit einem guten Brunnen, Bruder.“"},
                new[] {"Das Goldene Herz von Murom", "Darja begleitet ihren Bruder Peter zu einer Feier für das Goldene Herz. Ohne Eskorte gehen sie unter ihren Nachbarn. Im offenen Heiligtum erleuchtet ein goldener Kristall die Kanäle unter Muroms Straßen.", "Hüter Orel erklärt, dass das Herz Sonnenlicht, reines Wasser und fruchtbare Erde schützt. Peter erneuert sein Versprechen, es zu bewachen, während Darja seinen Segen zu fernen Höfen bringen will.\n\nOrel: „Das Herz leuchtet am hellsten, wenn sein Segen alle erreicht.“"},
                new[] {"Ein Kanal in die Heimat", "Darja zeichnet sorgfältig den Verlauf eines neuen Bewässerungskanals ein, der vom klaren Fluss zu den Höfen jenseits des Dorfes führen soll. Boris, ein alter Freund von Peter, prüft das Gefälle mit einer hölzernen Wasserwaage. Jaroslaw teilt die Freiwilligen ein.", "Peter trägt zusammen mit den Arbeitern Steine, obwohl er ihr General ist. Am Abend erreicht ein erstes Rinnsal eine trockene Ackerfurche. Darja lächelt. Die Gabe des Herzens reicht nun über die Stadtmauern hinaus.\n\nBoris: „Ein guter Kanal beginnt mit einer genauen Messung.“"}
            },
            new[] {
                new[] {"Два голоса у колодца", "Князь Пётр возвращается из дозора и видит, как его младшая сестра княжна Дарья измеряет деревенский колодец. Хотя они принадлежат к правящей семье Мурома, они трудятся и смеются вместе с соседями.", "Утренний свет ложится на каменный край. Пётр помогает жителям укрепить расшатавшиеся камни, и все видят в чистой воде отражение священного Золотого Сердца.\n\nДарья: «Светлый город начинается с одного хорошего колодца, брат»."},
                new[] {"Золотое Сердце Мурома", "Дарья сопровождает брата, князя Петра, на праздник в честь Золотого Сердца. Они идут среди жителей без охраны. В открытом святилище золотой кристалл освещает каналы под улицами Мурома.", "Хранитель Орёл объясняет, что Сердце хранит солнечный свет, чистую воду и плодородную землю. Пётр вновь обещает защищать его, а Дарья хочет донести его дар до дальних полей.\n\nОрёл: «Сердце сияет ярче всего, когда его благословение достигает каждого»."},
                new[] {"Канал, ведущий к дому", "Дарья тщательно прокладывает на карте путь нового оросительного канала от чистой реки к полям за деревней. Борис, давний друг Петра, проверяет уклон деревянным уровнем, а Ярослав собирает добровольцев.", "Пётр носит камни наравне с рабочими, не держась особняком из-за своего звания. К вечеру первая струйка воды достигает пересохшей борозды. Дарья улыбается: теперь дар Сердца не будет останавливаться у городских стен.\n\nБорис: «Хороший канал начинается с точного измерения»."}
            }
        };
        static readonly string[] ChapterFourTitles = {
            "La primera corriente clara",
            "Le premier ruisseau limpide",
            "Der erste klare Wasserlauf",
            "Первый чистый поток"
        };
        public static string Title(int chapter, string source) { return Get(chapter, 0, source); }
        static readonly string[] ChapterFiveTitles = {
            "Pan para cada mesa", "Du pain pour chaque table", "Brot für jeden Tisch", "Хлеб для каждого стола"
        };
        static readonly string[] ChapterSixTitles = {
            "El jardín de agua clara", "Le jardin d’eau claire", "Der Garten des klaren Wassers", "Сад чистой воды"
        };
        static readonly string[] ChapterSevenTitles = {
            "El patio abierto de Yaroslav", "La cour ouverte de Iaroslav", "Jaroslaws offener Hof", "Открытый двор Ярослава"
        };
        static readonly string[] ChapterEightTitles = {
            "El puente de los buenos vecinos", "Le pont des bons voisins", "Die Brücke der guten Nachbarn", "Мост добрых соседей"
        };
        static readonly string[] ChapterNineTitles = {
            "Canciones en el huerto", "Chansons au verger", "Lieder im Obstgarten", "Песни в цветущем саду"
        };
        static readonly string[] ChapterElevenTitles = {
            "El segundo pozo", "Le deuxième puits", "Der zweite Brunnen", "Второй колодец"
        };
        static readonly string[] ChapterTenTitles = {
            "El pozo de nuestra promesa", "Le puits de notre promesse", "Der Brunnen unseres Versprechens", "Колодец нашего обещания"
        };
        public static string Opening(int chapter, string source) { return Get(chapter, 1, source); }
        public static string Ending(int chapter, string source) { return Get(chapter, 2, source); }
        public static string Title(JourneyChapter chapter) => Get(chapter.number, 0, chapter.title, chapter.russianTitle);
        public static string Opening(JourneyChapter chapter) => Get(chapter.number, 1, chapter.opening, chapter.russianOpening);
        public static string Ending(JourneyChapter chapter) => Get(chapter.number, 2, chapter.ending, chapter.russianEnding);
        static string Get(int chapter, int field, string source, string russian = null)
        {
            if (GameLocale.Current == 4 && !string.IsNullOrWhiteSpace(russian)) return russian;
            int locale = GameLocale.Current - 1;
            if (locale < 0 || locale >= Murom.Length || chapter < 1) return source;
            if (chapter == 4 && field == 0) return ChapterFourTitles[locale];
            if (chapter == 5 && field == 0) return ChapterFiveTitles[locale];
            if (chapter == 6 && field == 0) return ChapterSixTitles[locale];
            if (chapter == 7 && field == 0) return ChapterSevenTitles[locale];
            if (chapter == 8 && field == 0) return ChapterEightTitles[locale];
            if (chapter == 9 && field == 0) return ChapterNineTitles[locale];
            if (chapter == 10 && field == 0) return ChapterTenTitles[locale];
            if (chapter == 11 && field == 0) return ChapterElevenTitles[locale];
            if (chapter <= Murom[locale].Length) return Murom[locale][chapter - 1][field];
            return source;
        }
    }
}
