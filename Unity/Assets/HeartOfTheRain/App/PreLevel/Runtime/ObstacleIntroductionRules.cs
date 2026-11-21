using System;
using System.Collections.Generic;
using HeartOfTheRain.M46;

namespace HeartOfTheRain.App.PreLevel
{
    // Presentation descriptors only. No attempt, wallet, inventory or save writes.
    public sealed class ObstacleIntroductionCard
    {
        public readonly string Family, ArtKey;public readonly int FirstLevel;
        readonly string[] titles, instructions;readonly double readSeconds;
        internal ObstacleIntroductionCard(string family,string artKey,int firstLevel,string[] titles,string[] instructions,double readSeconds=0)
        {Family=family;ArtKey=artKey;FirstLevel=firstLevel;this.titles=titles;this.instructions=instructions;this.readSeconds=readSeconds;}
        static int Locale(int locale)=>locale>=0&&locale<5?locale:4;
        public string Title(int locale)=>titles[Locale(locale)];
        public string Instruction(int locale)=>instructions[Locale(locale)];
        public double ReadSeconds=>readSeconds>0?readSeconds:Family=="emeraldSleeve"||Family=="safeVault"||Family=="ghostbox"?7:ObstacleIntroductionClock.VisibleSeconds;
    }

    // A monotonic presentation clock only; it never starts/settles an attempt.
    // Sampling the pause/focus transition anchors prevents background catch-up.
    public sealed class ObstacleIntroductionClock
    {
        public const double RevealSeconds=.18, VisibleSeconds=1.5;
        public double MinimumVisibleSeconds=VisibleSeconds;
        double anchor,elapsed;bool sampled,foreground;
        public double ForegroundSeconds=>elapsed;
        public double FullyVisibleSeconds=>Math.Max(0,elapsed-RevealSeconds);
        public float RevealProgress=>(float)Math.Max(0,Math.Min(1,elapsed/RevealSeconds));
        public bool Finished=>elapsed>=RevealSeconds+MinimumVisibleSeconds;
        public void Reset(double now,bool visible)
        {anchor=now;elapsed=0;sampled=true;foreground=visible;}
        public void Sample(double now,bool visible)
        {
            if(double.IsNaN(now)||double.IsInfinity(now)||now<0)return;
            if(!sampled){Reset(now,visible);return;}
            double delta=Math.Max(0,now-anchor);anchor=Math.Max(anchor,now);
            if(foreground)elapsed+=delta;
            foreground=visible;
        }
    }

    public static class ObstacleIntroductionRules
    {
        static ObstacleIntroductionCard Vault422()=>new ObstacleIntroductionCard("safeVault","safeLocked",15,
            new[]{"The treasure vault","La cámara del tesoro","La chambre au trésor","Die Schatzkammer","Сокровищница"},
            new[]{"Collect Suns, then Water Drops as shown on the lock. The vault reveals 20 coins and three emeralds. Clear the crates and spread rainwater across the board.",
            "Recoge soles y después gotas según el cierre. La cámara revela 20 monedas y tres esmeraldas. Elimina las cajas y extiende el agua de lluvia por el tablero.",
            "Collectez les soleils, puis les gouttes du verrou. Le coffre révèle 20 pièces et trois émeraudes. Retirez les caisses et répandez l’eau de pluie sur le plateau.",
            "Sammle Sonnen, dann die Wassertropfen am Schloss. Die Kammer enthält 20 Münzen und drei Smaragde. Entferne Kisten und verteile das Regenwasser auf dem Feld.",
            "Собирайте солнца, затем капли воды по счётчику замка. Внутри — 20 монет и три изумруда. Уберите ящики и распределите дождевую воду по полю."});
        static ObstacleIntroductionCard Columns421()=>new ObstacleIntroductionCard("emeraldSleeve","emeraldSleeve419",14,
            new[]{"Opposing emerald grinders","Trituradores opuestos","Broyeurs opposés","Gegenläufige Smaragdmühlen","Встречные дробильники"},
            new[]{"Two hits crack and remove each purple casing. Then shorten the green cores toward their grinders: the left one is at the top. Clear both pillars and all green beds.",
            "Dos golpes retiran cada cubierta. Acorta los cristales hacia sus trituradores; el izquierdo está arriba. Elimina ambos pilares y los parterres verdes.",
            "Deux coups retirent chaque coque. Raccourcissez les cristaux vers leur broyeur ; celui de gauche est en haut. Éliminez les deux piliers et les massifs verts.",
            "Zwei Treffer entfernen jede Hülle. Verkürze die Kristalle zur Mühle; links ist sie oben. Entferne beide Säulen und alle grünen Beete.",
            "Два удара снимут каждую оболочку. Зелёные кристаллы уходят в дробильники: левый расположен сверху. Уберите оба столба и все зелёные клумбы."});
        static ObstacleIntroductionCard Sleeve419()=>new ObstacleIntroductionCard("emeraldSleeve","emeraldSleeve419",13,
            new[]{"Covered emeralds","Esmeraldas cubiertas","Émeraudes protégées","Geschützte Smaragde","Изумруды под оболочкой"},
            new[]{"Match beside a covered bar or hit it with a power-up. Two hits crack and remove the purple cover. Then shorten the green crystal into its grinder. Clear all eight crystals and spread rainwater across the board.",
            "Combina al lado o usa potenciadores. Dos golpes rompen la cubierta morada. Después acorta el cristal verde en el triturador. Elimina ocho cristales y extiende el agua de lluvia por el tablero.",
            "Alignez des pièces à côté ou utilisez des bonus. Deux coups retirent la coque violette. Raccourcissez ensuite le cristal vert dans son broyeur. Éliminez huit cristaux et répandez l’eau de pluie sur le plateau.",
            "Bilde Kombinationen daneben oder nutze Extras. Zwei Treffer entfernen die violette Hülle. Danach zieht sich der grüne Kristall in die Mühle zurück. Entferne acht Kristalle und verteile das Regenwasser auf dem Feld.",
            "Собирайте комбинации рядом или бейте усилителями. Два удара расколют и снимут фиолетовую оболочку. Затем зелёный кристалл будет уходить в дробильник. Уберите восемь кристаллов и распределите дождевую воду по полю."});
        // Locale order matches the existing stable indices: English, Spanish,
        // French, German, Russian. Artwork keys already exist in M48GameplayUIAssets.
                static ObstacleIntroductionCard ForLevel(ObstacleIntroductionCard card,LevelData level){
            if(card.Family=="egg"&&level.globalLevel==41&&level.fallingEggs)return new ObstacleIntroductionCard("egg","egg_1",41,
                new[]{"Rainstone Eggs","Huevos de piedra de lluvia","Oeufs de pierre de pluie","Regensteineier","Яйца дождевого камня"},
                new[]{"Match beside an egg or hit it with a power-up to break it. Eggs fall into empty spaces. Clear all the eggs.",
                "Combina junto a un huevo o usa un potenciador para romperlo. Los huevos caen a las casillas vacías. Elimínalos todos.",
                "Alignez des pièces près d'un oeuf ou frappez-le avec un bonus. Les oeufs tombent dans les cases vides. Éliminez-les tous.",
                "Bilde Kombinationen neben einem Ei oder triff es mit Extras. Eier fallen in freie Felder. Entferne alle Eier.",
                "Собирайте комбинации рядом с яйцом или разбивайте его усилителями. Яйца падают в свободные клетки. Уберите все яйца."},7);
            if(card.Family=="cabinet"&&level.cabinetColorVersion==1)return new ObstacleIntroductionCard("cabinet","cabinetClosed431",21,
                new[]{"Colored rainlights","Luces de colores","Lumières colorées","Farbige Regenlichter","Цветной дождевой свет"},
                new[]{"Open the doors with a nearby match or power-up. Then match the color of a remaining light beside the cabinet. Power-ups can release lights too.",
                "Abre las puertas con una combinación cercana o un potenciador. Después combina junto al armario el color de una luz restante. Los potenciadores también liberan luces.",
                "Ouvrez les portes avec un alignement voisin ou un bonus. Alignez ensuite près de l’armoire la couleur d’une lumière restante. Les bonus libèrent aussi les lumières.",
                "Öffne die Türen mit einer benachbarten Kombination oder einem Extra. Kombiniere danach die Farbe eines verbleibenden Lichts neben dem Schrank. Auch Extras befreien Lichter.",
                "Откройте дверцы комбинацией рядом или усилителем. Затем собирайте рядом со шкафом фишки цвета оставшегося огонька. Усилители тоже выпускают огоньки."},7);
            if(card.Family=="emerald"&&level.globalLevel==11)return new ObstacleIntroductionCard("emerald","emeraldIcon",11,
 new[]{"Emerald grinders","Trituradores de esmeraldas","Broyeurs d’émeraude","Smaragdmühlen","Изумрудные столбы"},
 new[]{"Match beside a pillar or hit it with power-ups. The crystal feeds into its grinder and gets shorter. Clear all five pillars; freed spaces refill with tiles.",
 "Combina junto a un pilar o golpéalo con potenciadores. El cristal entra en el triturador y se acorta. Elimina los cinco pilares; las casillas libres se rellenan.",
 "Alignez des pièces près d’un pilier ou frappez-le avec des bonus. Le cristal descend dans son broyeur. Éliminez les cinq piliers pour libérer les cases.",
 "Bilde Kombinationen neben einer Säule oder triff sie mit Extras. Der Kristall wird in die Mühle gezogen. Entferne alle fünf Säulen; freie Felder werden aufgefüllt.",
 "Собирайте комбинации рядом со столбом или бейте усилителями. Кристалл уходит в дробильник и становится короче. Уберите все пять столбов; свободные клетки заполнятся фишками."});
            if(card.Family!="safe"||level.globalLevel!=10)return card;
            return new ObstacleIntroductionCard("safe","safeLocked",10,
                new[]{"Two color locks","Dos cierres de color","Deux verrous de couleur","Zwei Farbschlösser","Два цветных замка"},
                new[]{"Collect 20 Hearts, then 20 Leaves anywhere on the board. The doors reveal 25 coins: clear them with nearby matches or power-ups. Hitting the closed safe does not open it.",
                "Recoge 20 corazones y luego 20 hojas en el tablero. Se revelan 25 monedas: recógelas con combinaciones cercanas o potenciadores. Golpear la caja cerrada no la abre.",
                "Collectez 20 cœurs, puis 20 feuilles sur le plateau. Les portes révèlent 25 pièces : récupérez-les avec des alignements voisins ou des bonus. Frapper le coffre fermé ne l’ouvre pas.",
                "Sammle 20 Herzen, dann 20 Blätter auf dem Brett. Sammle die 25 freigelegten Münzen mit benachbarten Kombinationen oder Extras. Treffer öffnen den geschlossenen Tresor nicht.",
                "Соберите 20 сердец, затем 20 листьев в любой части поля. Дверцы откроют 25 монет: убирайте их комбинациями рядом или усилителями. Удары по закрытому сейфу его не открывают."});
        }
        static readonly ObstacleIntroductionCard[] Cards={
            new ObstacleIntroductionCard("crate","crate_1",1,
                new[]{"Supply crates","Cajas de suministros","Caisses de provisions","Vorratskisten","Ящики с припасами"},
                new[]{"Match beside crates or use power-ups to break their layers.",
                    "Combina junto a las cajas o usa potenciadores para romper sus capas.",
                    "Alignez des pièces près des caisses ou utilisez des bonus pour les briser.",
                    "Bilde Kombinationen neben Kisten oder nutze Extras, um ihre Schichten zu entfernen.",
                    "Собирайте комбинации рядом с ящиками или разбивайте их усилителями."}),
            new ObstacleIntroductionCard("floor","coveredFloor",4,
                new[]{"Rain-seal floor","Suelo del sello de lluvia","Sol du sceau de pluie","Regensiegelboden","Дождевое покрытие"},
                new[]{"Make matches or activate power-ups on covered cells to spread the floor across the board.",
                    "Haz combinaciones o activa potenciadores en casillas cubiertas para extender el suelo por el tablero.",
                    "Alignez des pièces ou activez des bonus sur les cases couvertes pour étendre le sol sur le plateau.",
                    "Bilde Kombinationen oder aktiviere Extras auf bedeckten Feldern, um den Boden auszubreiten.",
                    "Собирайте комбинации или активируйте усилители на покрытых клетках, чтобы распространить покрытие по полю."}),
            new ObstacleIntroductionCard("violet","violet_1",7,
                new[]{"Violet beds","Macizos de violetas","Massifs de violettes","Veilchenbeete","Клумбы фиалок"},
                new[]{"Match beside the flowers or use power-ups to clear their layers.",
                    "Combina junto a las flores o usa potenciadores para quitar sus capas.",
                    "Alignez des pièces près des fleurs ou utilisez des bonus pour retirer leurs couches.",
                    "Bilde Kombinationen neben den Blumen oder nutze Extras, um ihre Schichten zu entfernen.",
                    "Собирайте комбинации рядом с цветами или убирайте их слои усилителями."}),
            new ObstacleIntroductionCard("safe","safeLocked",10,
                new[]{"The Safe","La caja fuerte","Le coffre","Der Tresor","Сейф"},
                new[]{"Collect tiles of the color shown on the lock. Open the Safe, then clear the coins.",
                    "Recoge fichas del color del cierre. Abre la caja fuerte y luego recoge las monedas.",
                    "Collectez les pièces de la couleur du verrou. Ouvrez le coffre, puis récupérez les pièces d'or.",
                    "Sammle Steine in der Farbe des Schlosses. Öffne den Tresor und sammle dann die Münzen.",
                    "Собирайте фишки цвета замка. Откройте сейф, затем уберите появившиеся монеты."}),
            new ObstacleIntroductionCard("moss","moss_1",48,
                new[]{"Well overgrowth","Maleza del pozo","Végétation du puits","Brunnenbewuchs","Заросли у колодца"},
                new[]{"Match beside the overgrowth or hit it with power-ups to clear it.",
                    "Combina junto a la maleza o golpéala con potenciadores para quitarla.",
                    "Alignez des pièces près de la végétation ou frappez-la avec des bonus.",
                    "Bilde Kombinationen neben dem Bewuchs oder entferne ihn mit Extras.",
                    "Собирайте комбинации рядом с зарослями или убирайте их усилителями."}),
            new ObstacleIntroductionCard("stone","stone_1",40,
                new[]{"Rune stones","Piedras rúnicas","Pierres runiques","Runensteine","Рунные камни"},
                new[]{"Match beside the stones or use power-ups to clear their layers.",
                    "Combina junto a las piedras o usa potenciadores para quitar sus capas.",
                    "Alignez des pièces près des pierres ou utilisez des bonus pour les briser.",
                    "Bilde Kombinationen neben Steinen oder entferne ihre Schichten mit Extras.",
                    "Собирайте комбинации рядом с камнями или разбивайте их слои усилителями."}),
            new ObstacleIntroductionCard("pail","pail_Full",42,
                new[]{"Restoration jars","Jarras de restauración","Jarres de restauration","Wiederaufbaukrüge","Сосуды восстановления"},
                new[]{"Clear tiles below a restoration jar to guide it to a marked exit.",
                    "Quita las fichas bajo la jarra para llevarla hasta una salida marcada.",
                    "Retirez les pièces sous la jarre pour la guider vers une sortie indiquée.",
                    "Entferne Steine unter dem Krug, um ihn zu einem markierten Ausgang zu bringen.",
                    "Убирайте фишки под сосудом, чтобы опустить его к отмеченному выходу."}),
            new ObstacleIntroductionCard("case","case_1",39,
                new[]{"Sealed supply cases","Cajas selladas","Caisses scellées","Versiegelte Kisten","Запечатанные ящики"},
                new[]{"Break sealed cases with power-ups or tools. Nearby matches cannot damage them.",
                    "Rompe las cajas selladas con potenciadores o herramientas, no con combinaciones cercanas.",
                    "Brisez ces caisses avec des bonus ou des outils. Les alignements voisins sont sans effet.",
                    "Öffne versiegelte Kisten mit Extras oder Werkzeugen. Benachbarte Kombinationen helfen nicht.",
                    "Разбивайте запечатанные ящики усилителями или инструментами. Комбинации рядом не помогают."}),
            new ObstacleIntroductionCard("ghostbox","ghostbox_1",16,
                new[]{"Spirit boxes","Cajas de espíritus","Boîtes à esprits","Geisterkisten","Шкатулки духов"},
                new[]{"Match beside a box or hit it with a power-up to release a spirit. Boxes stay until the spirit goal is complete.",
                    "Combina junto a una caja o golpéala con un potenciador para liberar un espíritu. Las cajas permanecen hasta completar el objetivo.",
                    "Alignez près d'une boîte ou touchez-la avec un bonus pour libérer un esprit. Les boîtes restent jusqu'à la fin de l'objectif.",
                    "Bilde Kombinationen neben einer Kiste oder triff sie mit Extras, um einen Geist zu befreien. Die Kisten bleiben bis zum Abschluss des Geisterziels.",
                    "Собирайте комбинации рядом со шкатулкой или попадайте по ней усилителем, чтобы выпустить духа. Шкатулки исчезнут, когда все духи будут собраны."}),
            new ObstacleIntroductionCard("gate","gate_1",47,
                new[]{"Water sluices","Compuertas","Écluses","Wasserschleusen","Водяные затворы"},
                new[]{"Match water drops beside a sluice, or hit it with power-ups, to open it.",
                    "Combina gotas de agua junto a la compuerta o golpéala con potenciadores para abrirla.",
                    "Alignez des gouttes près de l’écluse ou frappez-la avec des bonus pour l’ouvrir.",
                    "Kombiniere Wassertropfen neben der Schleuse oder öffne sie mit Extras.",
                    "Собирайте капли воды рядом с затвором или открывайте его усилителями."}),
            new ObstacleIntroductionCard("emerald","emeraldIcon",11,
                new[]{"Emerald columns","Columnas de esmeralda","Colonnes d'émeraude","Smaragdsäulen","Изумрудные столбы"},
                new[]{"Matches beside a column and power-ups remove its sections. Clear all five columns.",
                    "Las combinaciones junto a una columna y los potenciadores quitan sus secciones. Despeja las cinco columnas.",
                    "Les combinaisons près d'une colonne et les bonus retirent ses sections. Détruisez les cinq colonnes.",
                    "Kombinationen neben einer Säule und Extras entfernen ihre Abschnitte. Räume alle fünf Säulen ab.",
                    "Комбинации рядом со столбом и усилители убирают его секции. Разрушьте все пять столбов."}),
            new ObstacleIntroductionCard("crystal","crystalIcon",50,
                new[]{"Storm Crystals","Cristales de tormenta","Cristaux de tempête","Sturmkristalle","Грозовые кристаллы"},
                new[]{"Nearby matches and power-ups remove one section at a time. Clear the whole column.",
                    "Las combinaciones cercanas y los potenciadores quitan una sección. Despeja toda la columna.",
                    "Les alignements voisins et les bonus retirent une section. Détruisez toute la colonne.",
                    "Benachbarte Kombinationen und Extras entfernen je einen Abschnitt. Räume die ganze Säule ab.",
                    "Комбинации рядом и усилители убирают по одной секции. Разрушьте весь столб."}),
            new ObstacleIntroductionCard("pod","pod_3",50,
                new[]{"Water Spirit Pods","Cápsulas de espíritus","Cocons d’esprits d’eau","Wassergeistkapseln","Коконы водяных духов"},
                new[]{"Match beside the pod or use power-ups to release the water spirit inside.",
                    "Combina junto a la cápsula o usa potenciadores para liberar al espíritu de agua.",
                    "Alignez des pièces près du cocon ou utilisez des bonus pour libérer l’esprit d’eau.",
                    "Bilde Kombinationen neben der Kapsel oder befreie den Wassergeist mit Extras.",
                    "Собирайте комбинации рядом с коконом или используйте усилители, чтобы освободить духа."}),
            new ObstacleIntroductionCard("cabinet","cabinet_5",21,
                new[]{"Rainlight Cabinets","Armarios de luz de lluvia","Armoires de lumière","Regenlichtschränke","Шкафы дождевого света"},
                new[]{"Match beside the cabinet or use power-ups to open it and release its rainlights.",
                    "Combina junto al armario o usa potenciadores para abrirlo y liberar sus luces.",
                    "Alignez des pièces près de l’armoire ou utilisez des bonus pour libérer ses lumières.",
                    "Bilde Kombinationen neben dem Schrank oder öffne ihn mit Extras und befreie die Regenlichter.",
                    "Собирайте комбинации рядом со шкафом или используйте усилители, чтобы выпустить дождевой свет."})
            ,new ObstacleIntroductionCard("laser","guardian_3",30,
                new[]{"Guardian Seal","Sello guardian","Sceau du gardien","Wachtersiegel","\u041e\u0431\u0435\u0440\u0435\u0433 \u0441\u0442\u0440\u0430\u0436\u0430"},
                new[]{"Three direct power-up hits break the seal. Its thread catches falling power-ups; ordinary tiles pass through.","Tres golpes de potenciadores rompen el sello. Su hilo atrapa los potenciadores que caen, pero deja pasar fichas.","Trois coups de bonus brisent le sceau. Son fil arrete les bonus qui tombent, mais pas les pieces.","Drei direkte Extratreffer brechen das Siegel. Sein Faden fangt fallende Extras ab, normale Steine passieren.","\u0422\u0440\u0438 \u043f\u0440\u044f\u043c\u044b\u0445 \u0443\u0434\u0430\u0440\u0430 \u0443\u0441\u0438\u043b\u0438\u0442\u0435\u043b\u044f\u043c\u0438 \u0440\u0430\u0437\u0440\u0443\u0448\u0430\u0442 \u043e\u0431\u0435\u0440\u0435\u0433. \u0415\u0433\u043e \u043d\u0438\u0442\u044c \u043b\u043e\u0432\u0438\u0442 \u043f\u0430\u0434\u0430\u044e\u0449\u0438\u0435 \u0443\u0441\u0438\u043b\u0438\u0442\u0435\u043b\u0438, \u043d\u043e \u043f\u0440\u043e\u043f\u0443\u0441\u043a\u0430\u0435\u0442 \u043e\u0431\u044b\u0447\u043d\u044b\u0435 \u0444\u0438\u0448\u043a\u0438."},7)
            ,new ObstacleIntroductionCard("soil","soil_cell",31,
                new[]{"Garden soil","Tierra de jardin","Terre du jardin","Gartenerde","\u0421\u0430\u0434\u043e\u0432\u0430\u044f \u043f\u043e\u0447\u0432\u0430"},
                new[]{"Match tiles on the soil, or hit it with power-ups, to clear it.",
                    "Combina fichas sobre la tierra o golpeala con potenciadores para quitarla.",
                    "Alignez les pieces sur la terre ou frappez-la avec des bonus pour la retirer.",
                    "Kombiniere Steine auf der Erde oder triff sie mit Extras, um sie zu entfernen.",
                    "\u0421\u043e\u0431\u0438\u0440\u0430\u0439\u0442\u0435 \u0444\u0438\u0448\u043a\u0438 \u043d\u0430 \u043f\u043e\u0447\u0432\u0435 \u0438\u043b\u0438 \u0443\u0434\u0430\u0440\u044f\u0439\u0442\u0435 \u043f\u043e \u043d\u0435\u0439 \u0443\u0441\u0438\u043b\u0438\u0442\u0435\u043b\u044f\u043c\u0438, \u0447\u0442\u043e\u0431\u044b \u0435\u0451 \u0443\u0431\u0440\u0430\u0442\u044c."},7)
            ,new ObstacleIntroductionCard("egg","egg_1",41,
                new[]{"Rainstone Eggs","Huevos de piedra de lluvia","Oeufs de pierre de pluie","Regensteineier","\u042f\u0439\u0446\u0430 \u0434\u043e\u0436\u0434\u0435\u0432\u043e\u0433\u043e \u043a\u0430\u043c\u043d\u044f"},
                new[]{"Match beside an egg or use a power-up to crack it and reveal a tile.",
                    "Combina junto a un huevo o usa un potenciador para romperlo y revelar una ficha.",
                    "Alignez des pi\u00e8ces pr\u00e8s d'un oeuf ou utilisez un bonus pour r\u00e9v\u00e9ler une pi\u00e8ce.",
                    "Bilde Kombinationen neben einem Ei oder nutze Extras, um einen Spielstein freizulegen.",
                    "\u0421\u043e\u0431\u0438\u0440\u0430\u0439\u0442\u0435 \u043a\u043e\u043c\u0431\u0438\u043d\u0430\u0446\u0438\u0438 \u0440\u044f\u0434\u043e\u043c \u0441 \u044f\u0439\u0446\u043e\u043c \u0438\u043b\u0438 \u043f\u0440\u0438\u043c\u0435\u043d\u044f\u0439\u0442\u0435 \u0443\u0441\u0438\u043b\u0438\u0442\u0435\u043b\u044c, \u0447\u0442\u043e\u0431\u044b \u0440\u0430\u0437\u0431\u0438\u0442\u044c \u0435\u0433\u043e."})
        };

        public static ObstacleIntroductionCard[] All=>(ObstacleIntroductionCard[])Cards.Clone();

        // Cheap launch path. The native campaign audit below verifies this
        // explicit family index against every actual live level asset.
        public static ObstacleIntroductionCard[] Plan(LevelData current,int completedLevels,bool retry,bool previouslyStarted)
        {
            if(current==null||current.globalLevel<1||retry||previouslyStarted
                ||current.globalLevel<=Math.Max(0,completedLevels))return new ObstacleIntroductionCard[0];
            var present=new HashSet<string>(StringComparer.Ordinal);
            if(current.obstacles!=null)foreach(var obstacle in current.obstacles)
                if(obstacle!=null&&obstacle.family!=null)present.Add(obstacle.family);
            if(current.soilMode)present.Add("soil");
            else if(current.coveredFloorCells!=null&&Array.Exists(current.coveredFloorCells,c=>c!=null))present.Add("floor");
            var result=new List<ObstacleIntroductionCard>();
            foreach(var card in Cards)if(card.Family!="crate"&&card.Family!="moss"
                &&card.FirstLevel==current.globalLevel&&present.Contains(card.Family))result.Add(ForLevel(card,current));
            if(current.globalLevel==13&&current.emeraldSleeveLayers==2)result.Add(Sleeve419());
            if(current.globalLevel==14&&current.emeraldSleeveLayers==2)result.Add(Columns421());
            if(current.globalLevel==15&&current.safeLockVersion==1)result.Add(Vault422());
            return result.ToArray();
        }

        // The caller supplies real campaign data and durable progression/attempt
        // history. The current Reserved attempt is not a previously started one.
        // Crates and moss are covered by the existing first-time match tutorial.
        public static ObstacleIntroductionCard[] Plan(LevelData current,IEnumerable<LevelData> campaign,
            int completedLevels,bool retry,bool previouslyStarted)
        {
            if(current==null||campaign==null||current.globalLevel<1||retry||previouslyStarted
                ||current.globalLevel<=Math.Max(0,completedLevels))return new ObstacleIntroductionCard[0];
            var present=new HashSet<string>(StringComparer.Ordinal);
            if(current.obstacles!=null)foreach(var obstacle in current.obstacles)
                if(obstacle!=null&&obstacle.family!=null)present.Add(obstacle.family);
            if(current.soilMode)present.Add("soil");
            else if(current.coveredFloorCells!=null&&Array.Exists(current.coveredFloorCells,c=>c!=null))present.Add("floor");
            var first=new Dictionary<string,int>(StringComparer.Ordinal);
            foreach(var level in campaign)
            {
                if(level==null||level.globalLevel<1)continue;
                if(level.soilMode){int before;if(!first.TryGetValue("soil",out before)||level.globalLevel<before)first["soil"]=level.globalLevel;}
                else if(level.coveredFloorCells!=null&&Array.Exists(level.coveredFloorCells,c=>c!=null)){
                    int before;if(!first.TryGetValue("floor",out before)||level.globalLevel<before)first["floor"]=level.globalLevel;
                }
                if(level.obstacles==null)continue;
                foreach(var obstacle in level.obstacles)
                {
                    if(obstacle==null||obstacle.family==null)continue;
                    int before;if(!first.TryGetValue(obstacle.family,out before)||level.globalLevel<before)
                        first[obstacle.family]=level.globalLevel;
                }
            }
            var result=new List<ObstacleIntroductionCard>();
            foreach(var card in Cards)
            {
                int earliest;
                if(card.Family!="crate"&&card.Family!="moss"&&present.Contains(card.Family)
                    &&first.TryGetValue(card.Family,out earliest)&&earliest==current.globalLevel)result.Add(ForLevel(card,current));
            }
            if(current.globalLevel==13&&current.emeraldSleeveLayers==2)result.Add(Sleeve419());
            if(current.globalLevel==14&&current.emeraldSleeveLayers==2)result.Add(Columns421());
            if(current.globalLevel==15&&current.safeLockVersion==1)result.Add(Vault422());
            return result.ToArray();
        }
    }
}
