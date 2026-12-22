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
        static ObstacleIntroductionCard Reservoir201()=>new ObstacleIntroductionCard("springreservoir","springreservoir",201,
            new[]{"Spring Reservoir","Estanque del manantial","Bassin de la source","Quellbecken","Родниковый бассейн"},
            new[]{"Hit the reservoir four times with nearby matches or power-ups. Open the capsules, then free the fish.",
            "Golpea el estanque cuatro veces con combinaciones cercanas o potenciadores. Abre las cápsulas y libera los peces.",
            "Touchez le bassin quatre fois avec des alignements voisins ou des bonus. Ouvrez les capsules, puis libérez les poissons.",
            "Triff das Becken viermal mit benachbarten Kombinationen oder Extras. Öffne die Kapseln und befreie die Fische.",
            "Четырежды ударьте по бассейну комбинациями рядом или усилителями. Откройте капсулы, чтобы освободить рыбок."},7);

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
            if(card.Family=="camera"&&level.cameraBindingVersion==1)return new ObstacleIntroductionCard("camera","camera_4",70,
                new[]{"Camera","Cámara","Appareil photo","Kamera","Камера"},
                new[]{"The Camera marks power-ups and locks them on the next move. Match beside a lock or hit it with a power-up to free the item. Four power-up hits break the Camera.",
                "La cámara marca potenciadores y los bloquea en la jugada siguiente. Combina junto al candado o golpéalo con un potenciador para liberar el objeto. Cuatro golpes de potenciadores rompen la cámara.",
                "L’appareil photo marque les bonus et les verrouille au coup suivant. Faites un alignement à côté du cadenas ou touchez-le avec un bonus pour libérer l’objet. Quatre coups de bonus brisent l’appareil.",
                "Die Kamera markiert Extras und sperrt sie im nächsten Zug. Kombiniere neben dem Schloss oder triff es mit einem Extra, um es zu öffnen. Vier Treffer mit Extras zerstören die Kamera.",
                "Камера метит усилители и блокирует их на следующем ходу. Соберите комбинацию рядом с замком или ударьте по нему усилителем, чтобы снять замок. Четыре удара усилителями ломают камеру."},9);
            if(card.Family=="millcart"&&level.turtleRollVersion==1)return new ObstacleIntroductionCard("millcart","turtle_1",51,
                new[]{"Turtle","Tortuga","Tortue","Schildkröte","Черепаха"},
                new[]{"Match beside it or hit it directly. The Turtle rolls in its shell, clears tiles, hits obstacles and triggers power-ups in its path. Clear below it to reach the bottom.",
                "Combina a su lado o golpéala. La tortuga rueda en su caparazón, quita fichas, golpea obstáculos y activa los potenciadores que cruza. Despeja debajo para llevarla al fondo.",
                "Alignez à côté ou frappez-la. La tortue roule dans sa carapace, retire les pièces, frappe les obstacles et active les bonus sur son trajet. Dégagez le chemin vers le bas.",
                "Bilde eine Kombination neben ihr oder triff sie. Die Schildkröte rollt im Panzer, räumt Steine, trifft Hindernisse und aktiviert dabei Power-ups. Räume den Weg nach unten frei.",
                "Соберите комбинацию рядом или ударьте черепаху. Она катится в панцире, убирает фишки, бьёт препятствия и активирует бонусы на пути. Освободите путь под ней до нижнего края."},7);
            if(card.Family=="ironseal"&&level.chapterTwoReferenceVersion==1)return new ObstacleIntroductionCard("ironseal","knight_1",level.globalLevel,
                new[]{"Knight","Caballero","Chevalier","Ritter","Рыцарь"},
                new[]{"Hit Knights with power-ups to clear them. Ordinary matches beside them do not break their armour.",
                "Golpea a los caballeros con potenciadores. Las combinaciones normales no rompen su armadura.",
                "Frappez les chevaliers avec des bonus. Les alignements voisins ne brisent pas leur armure.",
                "Triff Ritter mit Extras. Normale Kombinationen daneben brechen ihre Rüstung nicht.",
                "Убирайте рыцарей усилителями. Обычные комбинации рядом не пробивают их доспехи."},7);
            if(card.Family=="millcart"&&level.chapterTwoReferenceVersion==1)return new ObstacleIntroductionCard("millcart","armadillo_1",level.globalLevel,
                new[]{"Armadillo","Armadillo","Tatou","Gürteltier","Броненосец"},
                new[]{"Make a match next to the armadillo to roll it across the row. Clear its path down to the bottom of the board to collect it.",
                "Combina junto al armadillo para que ruede por la fila. Despeja el camino hasta el fondo del tablero para recogerlo.",
                "Alignez des pièces près du tatou pour le faire rouler sur la rangée. Dégagez son chemin jusqu'en bas du plateau pour le récupérer.",
                "Bilde eine Kombination neben dem Gürteltier, damit es durch die Reihe rollt. Räume den Weg bis zum unteren Spielfeldrand frei.",
                "Соберите комбинацию рядом с броненосцем, чтобы он прокатился по ряду. Освободите ему путь до нижнего края поля, чтобы собрать его."},7);
            if(card.Family=="millcart"&&level.IsChapterTwo&&level.millCartEggSweep)return new ObstacleIntroductionCard("millcart","millcart_1",level.globalLevel,
                new[]{"Two Mill Carts","Dos carros del molino","Deux chariots du moulin","Zwei Mühlenkarren","Две мельничные тележки"},
                new[]{"Swap the highlighted tiles to send both carts through the eggs. Clear the lanes beneath them to collect both carts at the bottom.",
                "Intercambia las fichas marcadas para que ambos carros atraviesen los huevos. Despeja sus columnas y recógelos al fondo.",
                "Échangez les pièces marquées pour lancer les deux chariots à travers les œufs. Dégagez leurs colonnes pour les récupérer en bas.",
                "Tausche die markierten Steine. Beide Karren rollen durch die Eier. Räume die Spalten unter ihnen frei und sammle die Karren unten ein.",
                "Поменяйте выделенные фишки, чтобы обе тележки покатились через яйца. Расчистите путь под тележками и соберите их внизу."},7);
            if(card.Family=="millcart"&&level.IsChapterTwo&&level.millCartCrateSweep)return new ObstacleIntroductionCard("millcart","millcart_1",level.globalLevel,
                new[]{card.Title(0),card.Title(1),card.Title(2),card.Title(3),card.Title(4)},
                new[]{"Swap the highlighted tiles to send the cart through the crates. Reinforced crates stop it after a hit. Clear a path for the cart to reach the bottom.",
                "Intercambia las fichas marcadas para que el carro atraviese las cajas. Las cajas reforzadas lo frenan tras un golpe. Abre un camino hasta el fondo.",
                "Échangez les pièces marquées pour lancer le chariot à travers les caisses. Les caisses renforcées le freinent après un choc. Ouvrez un chemin jusqu’en bas.",
                "Tausche die markierten Steine, damit der Karren durch die Kisten rollt. Verstärkte Kisten stoppen ihn nach einem Treffer. Räume den Weg nach unten frei.",
                "Поменяйте выделенные фишки, чтобы тележка покатилась через ящики. Усиленный ящик останавливает её после удара. Освободите путь до нижней клетки."},7);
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
            new ObstacleIntroductionCard("coop","coop",451,
                new[]{"Hen","Gallina","Poule","Henne","Курочка"},
                new[]{"Match beside a hen to collect a Golden Egg. Hens change coops after each move.",
                    "Combina junto a una gallina para recoger un huevo de oro. Cambian de nido en cada turno.",
                    "Alignez des pièces près d’une poule pour obtenir un œuf d’or. Elles changent de nid à chaque coup.",
                    "Kombiniere neben einer Henne für ein goldenes Ei. Die Hennen wechseln nach jedem Zug das Nest.",
                    "Собирайте комбинации рядом с курочкой, чтобы получить золотое яйцо. Каждый ход курочки меняют гнёзда."},7),
            new ObstacleIntroductionCard("snow","snow_figure",401,
                new[]{"Snowman","Muñeco de nieve","Bonhomme de neige","Schneemann","Снеговик"},
                new[]{"Clear snow with a match or power-up before a snowman grows. Snowmen take an extra hit.",
                    "Quita la nieve con combinaciones o potenciadores. Si aparece un muñeco, necesitarás un golpe más.",
                    "Retirez la neige avec un alignement ou un bonus. Si un bonhomme de neige apparaît, il faudra un coup de plus.",
                    "Räume Schnee mit Kombinationen oder Extras weg, bevor ein Schneemann wächst. Er braucht einen Treffer mehr.",
                    "Уберите снег комбинацией или усилителем, пока не вырос снеговик. На него нужен ещё один удар."},7),
            new ObstacleIntroductionCard("blueprint","blueprint",405,
                new[]{"Blueprint","Plano","Plan","Bauplan","Чертёж"},
                new[]{"Match beside the blueprint or hit it with power-ups. Remove all the pins to roll it up.",
                    "Haz combinaciones junto al plano o usa potenciadores. Quita todas las chinchetas para enrollarlo.",
                    "Alignez des pièces près du plan ou utilisez des bonus. Retirez toutes les punaises pour l’enrouler.",
                    "Kombiniere neben dem Bauplan oder triff ihn mit Extras. Entferne alle Nadeln, um ihn aufzurollen.",
                    "Собирайте комбинации рядом с чертежом или бейте по нему усилителями. Снимите все кнопки, чтобы свернуть его."},7),
            new ObstacleIntroductionCard("stormbell","stormBell",351,
                new[]{"Storm Bell","Campana de tormenta","Cloche d’orage","Sturmglocke","Грозовой колокол"},
                new[]{"Hit the bell five times with power-ups. Lightning strikes a row and a column.",
                    "Golpea la campana cinco veces con potenciadores. Un rayo recorre una fila y una columna.",
                    "Touchez la cloche cinq fois avec des bonus. Un éclair frappe une ligne et une colonne.",
                    "Triff die Glocke fünfmal mit Extras. Ein Blitz trifft eine Reihe und eine Spalte.",
                    "Пять раз ударьте по колоколу усилителями. Молния поразит ряд и столбец."},7),
            new ObstacleIntroductionCard("crownlion","crownlion_2",301,
                new[]{"Crowned Guardian","Guardián coronado","Gardien couronné","Gekrönter Wächter","Коронованный страж"},
                new[]{"Knock off the crown with a power-up. Then make a match beside the guardian to collect it.",
                    "Derriba la corona con un potenciador. Luego haz una combinación junto al guardián para recogerlo.",
                    "Faites tomber la couronne avec un bonus. Formez ensuite un alignement près du gardien pour le récupérer.",
                    "Schlage die Krone mit einem Extra herunter. Bilde dann eine Kombination neben dem Wächter, um ihn einzusammeln.",
                    "Сбейте корону усилителем. Затем соберите комбинацию рядом со стражем, чтобы забрать его."},7),
            new ObstacleIntroductionCard("diamondcase","diamondcase",305,
                new[]{"Rose Jewel Case","Vitrina de la gema rosa","Écrin du joyau rose","Roséjuwel-Vitrine","Витрина с розовым самоцветом"},
                new[]{"Uncover each Rain Key from end to end. Each complete key lowers the counter. The last one opens the case.",
                    "Descubre cada llave de lluvia de un extremo al otro. Cada llave completa baja el contador. La última abre la vitrina.",
                    "Dégagez chaque clé de pluie d’un bout à l’autre. Chaque clé découverte fait baisser le compteur. La dernière ouvre l’écrin.",
                    "Lege jeden Regenschlüssel vollständig frei. Jeder freie Schlüssel senkt den Zähler. Der letzte öffnet die Vitrine.",
                    "Полностью откройте каждый дождевой ключ. Каждый открытый ключ уменьшает счётчик. Последний откроет витрину."},8),
            new ObstacleIntroductionCard("mummy","mummy_3",261,
                new[]{"Linen Sprout","Brote de lino","Pousse emmaillotée","Leinenspross","Росток в пелёнке"},
                new[]{"Make three matches beside the wrapped sprout to free it.",
                "Haz tres combinaciones junto al brote envuelto para liberarlo.",
                "Faites trois alignements à côté de la pousse emmaillotée pour la libérer.",
                "Bilde drei Kombinationen neben dem eingewickelten Spross, um ihn zu befreien.",
                "Соберите три комбинации рядом с запелёнатым ростком, чтобы его освободить."},5),
            new ObstacleIntroductionCard("bloom","bloom",231,
                new[]{"Snap Bloom","Flor mordedora","Fleur mordante","Schnappblüte","Цветок-ловушка"},
                new[]{"Match beside a bloom to remove it and free any power-up inside.",
                "Combina junto a la flor para eliminarla y liberar el potenciador atrapado.",
                "Alignez des pièces près de la fleur pour la retirer et libérer le bonus capturé.",
                "Bilde Kombinationen neben der Blüte, um sie zu entfernen und das gefangene Extra zu befreien.",
                "Собирайте комбинации рядом с цветком, чтобы убрать его и освободить усилитель."},7),
            new ObstacleIntroductionCard("spiketrap","spiketrap_raised",235,
                new[]{"Briar Plate","Placa de espinas","Plaque à épines","Dornenplatte","Шипастая плита"},
                new[]{"Hit a plate with a power-up to raise its thorns. Hit the raised thorns with another power-up to clear them.",
                "Golpea una placa con un potenciador para alzar sus espinas. Usa otro potenciador para eliminarlas.",
                "Touchez une plaque avec un bonus pour lever ses épines. Un autre bonus les élimine.",
                "Triff die Platte mit einem Extra, um die Dornen anzuheben. Ein weiterer Treffer mit einem Extra entfernt sie.",
                "Ударьте по плите усилителем, чтобы поднять шипы. Ещё один удар усилителем уберёт их."},7),
            new ObstacleIntroductionCard("coil","coil",101,
                new[]{"Rain Coil","Bobina de lluvia","Bobine de pluie","Regenspule","Дождевая катушка"},
                new[]{"Make three matches beside a Coil to release Volts. Match Volts or hit them with a power-up to collect them.",
                "Haz tres combinaciones junto a una bobina para liberar rayos. Combina los rayos o golpéalos con un potenciador para recogerlos.",
                "Faites trois alignements près d’une bobine pour libérer des éclairs. Alignez les éclairs ou touchez-les avec un bonus pour les collecter.",
                "Bilde drei Kombinationen neben einer Spule, um Blitze freizusetzen. Sammle die Blitze durch Kombinationen oder mit Extras.",
                "Составьте три комбинации рядом с катушкой, чтобы выпустить молнии. Собирайте молнии в комбинации или ударяйте по ним усилителем."},7),
            new ObstacleIntroductionCard("launcher","launcher",121,
                new[]{"Seed Launcher","Lanzasemillas","Lance-graines","Samenwerfer","Семенная пушка"},
                new[]{"Make four matches beside the launcher to send its seed pods across the board.",
                "Haz cuatro combinaciones junto al lanzasemillas para que dispare sus semillas por el tablero.",
                "Faites quatre alignements près du lance-graines pour lancer ses capsules sur le plateau.",
                "Bilde vier Kombinationen neben dem Samenwerfer, damit er seine Samenkapseln über das Feld schießt.",
                "Составьте четыре комбинации рядом с пушкой, чтобы она выстрелила семенными коробочками по полю."},6),
            new ObstacleIntroductionCard("sculpture","sculpture_3",141,
                new[]{"Kingfisher Sculpture","Escultura de martín pescador","Sculpture de martin-pêcheur","Eisvogel-Skulptur","Скульптура зимородка"},
                new[]{"Hit the sandstone three times with power-ups to finish the kingfisher.",
                "Golpea la arenisca tres veces con potenciadores para tallar el martín pescador.",
                "Frappez le grès trois fois avec des bonus pour sculpter le martin-pêcheur.",
                "Triff den Sandstein dreimal mit Extras, um den Eisvogel zu meißeln.",
                "Трижды ударьте по песчанику усилителями, чтобы высечь зимородка."},5),
            new ObstacleIntroductionCard("locker","locker",145,
                new[]{"Jewel Locker","Joyero","Coffret à bijoux","Schmuckfach","Шкатулка"},
                new[]{"Hit lockers with Rockets or other power-ups to collect jewels. A shining locker releases a Golden Seeker.",
                "Golpea los joyeros con cohetes u otros potenciadores para recoger joyas. Un joyero brillante libera un buscador dorado.",
                "Touchez les coffrets avec des fusées ou d’autres bonus pour récolter des bijoux. Un coffret brillant libère un chercheur doré.",
                "Triff Schmuckfächer mit Raketen oder anderen Extras, um Juwelen zu sammeln. Ein glänzendes Fach setzt einen goldenen Sucher frei.",
                "Ударяйте по шкатулкам ракетами и другими усилителями, чтобы собирать самоцветы. Сияющая шкатулка выпускает золотого искателя."},7),
            new ObstacleIntroductionCard("frosttrellis","frostGoal",161,
                new[]{"Frost Trellis","Enrejado helado","Treillis givré","Frostspalier","Морозная решётка"},
                new[]{"Match beside the ice or use a power-up. Hit one spot four times to break the wall. Each missed move heals that spot a little.",
                "Combina junto al hielo o usa un potenciador. Cuatro golpes en el mismo punto rompen el muro. Cada turno sin golpear lo repara un poco.",
                "Alignez des pièces près de la glace ou utilisez un bonus. Quatre impacts au même endroit brisent le mur. Un coup sans impact le répare un peu.",
                "Bilde Kombinationen neben dem Eis oder nutze ein Extra. Vier Treffer an derselben Stelle brechen die Wand. Ohne Treffer heilt die Stelle etwas.",
                "Собирайте комбинации рядом со льдом или используйте усилитель. Четыре удара в одно место разбивают стену. Без удара трещина частично затянется."},7),
            new ObstacleIntroductionCard("blossomreel","blossomreel",181,
                new[]{"Blossom Reel","Carrete florido","Bobine fleurie","Blütenspule","Цветочная катушка"},
                new[]{"Match beside the reel to wind it up. When the blossom reaches the base, it strikes along its row or column. Clear the petals it leaves.",
                "Combina junto al carrete para enrollarlo. Cuando la flor alcanza la base, golpea en línea recta. Elimina los pétalos que deja.",
                "Alignez des pièces près de la bobine pour l’enrouler. Quand la fleur atteint la base, elle frappe en ligne droite. Retirez les pétales.",
                "Bilde Kombinationen neben der Spule. Erreicht die Blüte die Basis, trifft sie die Felder in ihrer Richtung. Räume die Blütenblätter weg.",
                "Собирайте комбинации рядом с катушкой. Когда цветок дойдёт до основания, он ударит по линии. Уберите оставшиеся лепестки."},7),
            new ObstacleIntroductionCard("watchlantern","watchlantern_2",185,
                new[]{"Watch Lantern","Farol guardián","Lanterne de veille","Wachlaterne","Дозорный фонарь"},
                new[]{"Drop the lantern to an exit. It locks power-ups directly to its left or right. Hit it with a power-up to free them for your next move.",
                "Lleva el farol a una salida. Bloquea los potenciadores justo a su izquierda o derecha. Golpéalo con un potenciador para liberarlos durante tu próxima jugada.",
                "Faites descendre la lanterne jusqu’à une sortie. Elle bloque les bonus juste à sa gauche ou à sa droite. Touchez-la avec un bonus pour les libérer au prochain coup.",
                "Lass die Laterne bis zum Ausgang fallen. Sie sperrt Extras direkt links oder rechts neben sich. Triff sie mit einem Extra, um sie für deinen nächsten Zug freizugeben.",
                "Опустите фонарь к выходу. Он блокирует усилители сразу слева и справа. Попадите по нему усилителем, чтобы освободить их на следующий ход."},8),
            new ObstacleIntroductionCard("pumpkin","pumpkin_2",61,
                new[]{"Pumpkin","Calabaza","Citrouille","Kürbis","Тыква"},
                new[]{"Match beside a Pumpkin twice or hit it with power-ups. The first hit lights it; the second clears it. Pumpkins fall into empty spaces.",
                "Combina dos veces junto a una calabaza o usa potenciadores. El primer golpe la ilumina y el segundo la elimina. Las calabazas caen a las casillas vacías.",
                "Alignez deux fois près d'une citrouille ou utilisez des bonus. Le premier coup l'allume, le second l'élimine. Les citrouilles tombent dans les cases vides.",
                "Triff Kürbisse mit zwei benachbarten Kombinationen oder Extras. Der erste Treffer lässt sie leuchten, der zweite entfernt sie. Kürbisse fallen in freie Felder.",
                "Ударьте тыкву дважды комбинациями рядом или усилителями. Первый удар зажигает её, второй убирает. Тыквы падают в свободные клетки."},7),
            new ObstacleIntroductionCard("camera","camera_4",70,
                new[]{"Camera","Cámara","Appareil photo","Kamera","Камера"},
                new[]{"Hit the Camera four times with power-ups to break it and open the cells beneath it.",
                "Golpea la cámara cuatro veces con potenciadores para romperla y abrir las casillas de debajo.",
                "Frappez quatre fois l'appareil photo avec des bonus pour libérer les cases qu'il occupe.",
                "Triff die Kamera viermal mit Extras, um die Felder darunter freizugeben.",
                "Ударьте камеру усилителями четыре раза, чтобы разбить её и освободить клетки под ней."},7),
            new ObstacleIntroductionCard("syrupbottle","syrupbottle_3",71,
                new[]{"Syrup Bottle","Botella de sirope","Bouteille de sirop","Sirupflasche","Бутылка сиропа"},
                new[]{"Hit the bottle three times with nearby matches or power-ups. It clears its row or column and releases syrup. Match on covered cells to spread it.",
                "Golpea la botella tres veces con combinaciones cercanas o potenciadores. Despeja su fila o columna y libera sirope. Combina sobre él para extenderlo.",
                "Touchez trois fois la bouteille avec des alignements voisins ou des bonus. Elle dégage sa ligne ou colonne et libère le sirop. Alignez sur le sirop pour le répandre.",
                "Triff die Flasche dreimal mit benachbarten Kombinationen oder Extras. Sie räumt ihre Reihe oder Spalte und setzt Sirup frei. Verteile ihn mit Kombinationen auf bedeckten Feldern.",
                "Ударьте бутылку трижды комбинациями рядом или усилителями. Она очистит свой ряд или столбец и выпустит сироп. Собирайте комбинации на сиропе, чтобы распространить его."},7),
            new ObstacleIntroductionCard("swordrack","swordrack_closed",91,
                new[]{"Sword Rack","Armero","Râtelier d'épées","Schwertständer","Стойка с мечами"},
                new[]{"Make a match beside the Sword Rack to open it. Keep matching beside it or use power-ups to collect its ten swords.",
                "Combina junto al armero para abrirlo. Sigue combinando a su lado o usa potenciadores para recoger sus diez espadas.",
                "Alignez des pièces près du râtelier pour l'ouvrir. Continuez ou utilisez des bonus pour récupérer ses dix épées.",
                "Öffne den Schwertständer mit einer Kombination daneben. Sammle seine zehn Schwerter mit weiteren Kombinationen oder Extras.",
                "Соберите комбинацию рядом со стойкой, чтобы открыть её. Продолжайте собирать комбинации рядом или используйте усилители, чтобы забрать десять мечей."},7),
            new ObstacleIntroductionCard("millcart","millcart_1",59,
                new[]{"Mill Cart","Carro del molino","Chariot du moulin","Mühlenkarren","Мельничная тележка"},
                new[]{"Match beside the cart to make it roll and clear tiles in its path. Collect it at the bottom of a lane or by hitting it with a power-up.",
                    "Combina junto al carro para que avance y despeje fichas. Recógelo al fondo de una columna o golpéalo con un potenciador.",
                    "Alignez des pièces près du chariot pour le faire avancer. Récupérez-le en bas d'une colonne ou touchez-le avec un bonus.",
                    "Bilde eine Kombination neben dem Karren, damit er den Weg räumt. Sammle ihn unten in einer Spalte ein oder triff ihn mit einem Extra.",
                    "Соберите комбинацию рядом с тележкой, чтобы она покатилась и убрала фишки на пути. Доведите её до низа столбца или ударьте усилителем."}),
            new ObstacleIntroductionCard("ironseal","ironseal_1",81,
                new[]{"Iron Seal","Sello de hierro","Sceau de fer","Eisensiegel","Железная печать"},
                new[]{"Create a power-up and aim it at the seal. A match beside it leaves it intact. Reinforced seals take two direct hits.",
                    "Crea un potenciador y apunta al sello. Las combinaciones cercanas no lo dañan. Los sellos reforzados necesitan dos golpes directos.",
                    "Créez un bonus et visez le sceau. Un alignement voisin le laisse intact. Les sceaux renforcés demandent deux coups directs.",
                    "Erzeuge ein Extra und ziele auf das Siegel. Kombinationen daneben lassen es intakt. Verstärkte Siegel brauchen zwei direkte Treffer.",
                    "Создайте усилитель и направьте его на печать. Обычная комбинация рядом её не повредит. Усиленная печать выдерживает два прямых удара."}),
            new ObstacleIntroductionCard("cistern","cistern_2",53,
                new[]{"Rainwater Cistern","Cisterna de lluvia","Citerne de pluie","Regenzisterne","Дождевая чаша"},
                new[]{"Match beside the cistern or hit it with a power-up. The first hit charges it. The second wets nearby cells. Match on wet cells to spread the water.",
                    "Combina junto a la cisterna o usa un potenciador. El primer golpe la carga. El segundo moja las casillas vecinas. Combina en ellas para extender el agua.",
                    "Alignez des pièces près de la citerne ou utilisez un bonus. Le premier coup la charge. Le second mouille les cases voisines. Alignez-y des pièces pour répandre l'eau.",
                    "Bilde Kombinationen neben der Zisterne oder nutze ein Extra. Der erste Treffer lädt sie auf. Der zweite benetzt Nachbarfelder. Verteile das Wasser mit Kombinationen.",
                    "Соберите комбинацию рядом с чашей или примените усилитель. Первый удар заряжает чашу. Второй заливает соседние клетки. Распространяйте воду комбинациями."}),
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
            if(current.spikeTrapCells?.Length>0)present.Add("spiketrap");
            if(current.snowCells?.Length>0)present.Add("snow");
            if(current.blueprints?.Length>0)present.Add("blueprint");
            if(current.soilMode)present.Add("soil");
            else if(current.coveredFloorCells!=null&&Array.Exists(current.coveredFloorCells,c=>c!=null))present.Add("floor");
            var result=new List<ObstacleIntroductionCard>();
            foreach(var card in Cards)if(card.Family!="crate"&&card.Family!="moss"&&present.Contains(card.Family)&&!(card.Family=="millcart"&&current.chapterTwoReferenceVersion==1&&current.globalLevel>52)
                &&(card.FirstLevel==current.globalLevel||card.Family=="millcart"&&current.IsChapterTwo&&current.MillCartSweepCourse&&(current.chapterTwoReferenceVersion!=1||current.globalLevel<=52)))result.Add(ForLevel(card,current));
            if(current.globalLevel==13&&current.emeraldSleeveLayers==2)result.Add(Sleeve419());
            if(current.globalLevel==14&&current.emeraldSleeveLayers==2)result.Add(Columns421());
            if(current.globalLevel==15&&current.safeLockVersion==1)result.Add(Vault422());
            if(current.globalLevel==201&&present.Contains("springreservoir"))result.Add(Reservoir201());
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
            if(current.spikeTrapCells?.Length>0)present.Add("spiketrap");
            if(current.snowCells?.Length>0)present.Add("snow");
            if(current.blueprints?.Length>0)present.Add("blueprint");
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
                if(level.spikeTrapCells?.Length>0 && (!first.TryGetValue("spiketrap",out int priorTrap) || level.globalLevel<priorTrap))first["spiketrap"]=level.globalLevel;
                if(level.snowCells?.Length>0 && (!first.TryGetValue("snow",out int priorSnow) || level.globalLevel<priorSnow))first["snow"]=level.globalLevel;
                if(level.blueprints?.Length>0 && (!first.TryGetValue("blueprint",out int priorSheet) || level.globalLevel<priorSheet))first["blueprint"]=level.globalLevel;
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
                if(card.Family!="crate"&&card.Family!="moss"&&present.Contains(card.Family)&&!(card.Family=="millcart"&&current.chapterTwoReferenceVersion==1&&current.globalLevel>52)
                    &&first.TryGetValue(card.Family,out earliest)
                    &&(earliest==current.globalLevel||card.Family=="millcart"&&
                        (card.FirstLevel==current.globalLevel||current.IsChapterTwo&&current.MillCartSweepCourse&&(current.chapterTwoReferenceVersion!=1||current.globalLevel<=52))))result.Add(ForLevel(card,current));
            }
            if(current.globalLevel==13&&current.emeraldSleeveLayers==2)result.Add(Sleeve419());
            if(current.globalLevel==14&&current.emeraldSleeveLayers==2)result.Add(Columns421());
            if(current.globalLevel==15&&current.safeLockVersion==1)result.Add(Vault422());
            if(current.globalLevel==201&&present.Contains("springreservoir"))result.Add(Reservoir201());
            return result.ToArray();
        }
    }
}
