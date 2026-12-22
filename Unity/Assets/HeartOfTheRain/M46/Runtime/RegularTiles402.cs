using System;
using System.Linq;
namespace HeartOfTheRain.M46 {
    // Stable IDs retain every remaining texture, tint and color-sensitive rule.
    // Historical, non-gameplay model replays may still use palette version zero.
    public static class RegularTiles402 {
        static readonly int[] Colors={1,2,4,5};
        public static int[] Allowed=>(int[])Colors.Clone();
        public static bool Contains(int color)=>color==1||color==2||color==4||color==5;
        public static bool NeedsUpgrade(LevelData level)=>level==null||level.activeColors==null||level.activeColors.Length!=4||level.activeColors.Distinct().Count()!=4||level.activeColors.Any(c=>!Contains(c))||level.initialTiles.Any(t=>!Contains(t.color));
        public static int[] Mapping(LevelData level){
            var map=new[]{0,1,2,3,4,5};var source=level.activeColors??new[]{0,1,2,3,4,5};
            var used=source.Where(Contains).Distinct().ToList();
            foreach(int color in source.Where(c=>!Contains(c)).Distinct()){
                if(color<0||color>5)throw new ArgumentException("Invalid legacy tile color");
                int preferred=color==0?4:5;
                int target=!used.Contains(preferred)?preferred:Colors.FirstOrDefault(c=>!used.Contains(c));
                if(target==0)target=preferred;
                map[color]=target;if(!used.Contains(target))used.Add(target);
            }
            // Makes a second upgrade idempotent, including a saved checkpoint.
            if(map[0]==0)map[0]=4;if(map[3]==3)map[3]=5;return map;
        }
        public static LevelData Upgrade(LevelData source){
            if(source==null)throw new ArgumentNullException(nameof(source));
            if(source.tilePaletteVersion<0||source.tilePaletteVersion>1)throw new ArgumentException("Unsupported tile palette");
            if(source.tilePaletteVersion==1&&!NeedsUpgrade(source))return source;
            var map=Mapping(source);var level=source.CopyForPalette();level.tilePaletteVersion=1;
            var palette=(source.activeColors??Colors).Select(c=>map[c]).Distinct().ToList();
            foreach(int color in Colors)if(!palette.Contains(color))palette.Add(color);level.activeColors=palette.ToArray();
            level.initialTiles=source.initialTiles.Select(p=>new GemCell{x=p.x,y=p.y,color=map[p.color]}).ToArray();return level;
        }
    }
    public sealed partial class BoardModel {
        void ApplyChapterTwoRetryOpening(uint seed)
        {
            var retrySeeds = Level.retryOpeningSeeds;
            if (retrySeeds == null || retrySeeds.Length == 0) return;
            bool fixedChapterFive = Level.IsChapterFive && Level.retryOpeningStyle == "fixed";
            bool fixedOpeningPowers = (Level.chapterTwoReferenceVersion == 1 || fixedChapterFive) &&
                Level.retryOpeningStyle == "fixed" && Pieces.Values.Any(piece => piece.family == "power");
            if (!(Level.UsesReferenceCampaign || fixedChapterFive) || Level.tilePaletteVersion != 1 || Level.tileSeed <= 0 ||
                retrySeeds.Length != 2 || retrySeeds[0] == retrySeeds[1] ||
                retrySeeds.Any(candidate => candidate <= 0 || candidate == Level.tileSeed) ||
                Pieces.Values.Any(piece => piece.family == "power") && !fixedOpeningPowers ||
                OpeningAtlasPending || OpeningRamPending || OpeningAxePending || OpeningHammerPending)
                throw new ArgumentException("Invalid authored retry openings");
            if (seed != (uint)retrySeeds[0] && seed != (uint)retrySeeds[1]) return;
            if (fixedOpeningPowers) return;

            var gems = Pieces.Values.Where(piece => piece.family == "gem")
                .OrderBy(piece => piece.y).ThenBy(piece => piece.x).ToArray();
            var original = gems.Select(piece => piece.color).ToArray();
            if (gems.Length < 2) throw new ArgumentException("Retry opening requires ordinary tiles");
            string style = Level.retryOpeningStyle;
            if (style == "fixed") return;
            if (style == "recolored")
            {
                var palette = RegularTiles402.Allowed;
                int offset = seed == (uint)retrySeeds[0] ? 1 : 2;
                foreach (var gem in gems) gem.color = palette[(Array.IndexOf(palette, gem.color) + offset) % palette.Length];
                return;
            }
            if (style == "varied" || style == "anchored")
            {
                GenerateChapterTwoOpening(gems, original, seed, style == "anchored" ? Level.retryPinnedTiles : null);
                return;
            }
            ShuffleChapterTwoOpening(gems, original, seed);
        }

        void GenerateChapterTwoOpening(Piece[] gems, int[] original, uint seed, Cell[] anchors)
        {
            var pinned = (anchors ?? Array.Empty<Cell>()).Select(cell => Key(cell.x, cell.y)).ToHashSet();
            var candidates = gems.Where(gem => !pinned.Contains(Key(gem.x, gem.y))).ToArray();
            if (candidates.Length < 6) throw new ArgumentException("Retry opening needs flexible ordinary positions");
            var palette = RegularTiles402.Allowed;
            uint state = seed ^ 0x87A5123u;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                for (int i = 0; i < gems.Length; i++) gems[i].color = original[i];
                int changes = 0;
                for (int pick = 0; pick < 192 && changes < Math.Max(8, candidates.Length / 3); pick++)
                {
                    state = unchecked(state * 1664525u + 1013904223u);
                    var gem = candidates[(int)((state >> 8) % (uint)candidates.Length)];
                    int old = gem.color;
                    gem.color = palette[(int)(state >> 30)];
                    if (old == gem.color) continue;
                    if (HasMatchAt(gem)) gem.color = old;
                    else changes++;
                }
                int changed = gems.Where((gem, index) => gem.color != original[index]).Count();
                if (changed >= Math.Max(6, candidates.Length / 9) && HasLegalSwap() &&
                    palette.Any(color => gems.Count(gem => gem.color == color) != original.Count(c => c == color)) &&
                    palette.All(color => gems.Any(gem => gem.color == color))) return;
            }
            throw new InvalidOperationException($"Level {Level.globalLevel} could not generate its retry opening");
        }

        void ShuffleChapterTwoOpening(Piece[] gems, int[] original, uint seed)
        {
            // Change the opening independently of the saved stream used for top-edge refills.
            uint openingRandom = seed ^ 0x7E57A11u;
            int NextIndex()
            {
                openingRandom = unchecked(openingRandom * 1664525u + 1013904223u);
                return (int)((openingRandom >> 8) % (uint)gems.Length);
            }

            for (int attempt = 0; attempt < 8; attempt++)
            {
                for (int i = 0; i < gems.Length; i++) gems[i].color = original[i];
                int exchanges = 0;
                for (int pick = 0; pick < 192 && exchanges < Math.Max(6, gems.Length / 6); pick++)
                {
                    var a = gems[NextIndex()];
                    var b = gems[NextIndex()];
                    if (a.color == b.color) continue;
                    int color = a.color;
                    a.color = b.color;
                    b.color = color;
                    if (HasMatchAt(a) || HasMatchAt(b))
                    {
                        b.color = a.color;
                        a.color = color;
                        continue;
                    }
                    exchanges++;
                }

                int changed = gems.Where((piece, index) => piece.color != original[index]).Count();
                if (changed >= Math.Max(6, gems.Length / 10) && HasLegalSwap()) return;
            }
            throw new InvalidOperationException($"Level {Level.globalLevel} could not generate a playable retry opening");
        }

        // A one-time five/six-color save conversion can introduce a match.
        // Recolor regular pieces only; retain identities, positions, powers,
        // obstacles, moves, goals and the live RNG. No rewards or turns resolve.
        void RepairTilePalette402(){
            if(Matches(null).Count==0)return;
            var gems=Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.y).ThenBy(p=>p.x).ToArray();
            var original=gems.Select(p=>p.color).ToArray();var palette=RegularTiles402.Allowed;
            uint draft=random^0x402402u;if(draft==0)draft=1;
            for(int attempt=0;attempt<64;attempt++){
                for(int i=0;i<gems.Length;i++)gems[i].color=-1000-i;
                bool complete=true;
                foreach(var p in gems){
                    draft^=draft<<13;draft^=draft>>17;draft^=draft<<5;int start=(int)(draft%4);bool assigned=false;
                    for(int choice=0;choice<4;choice++){
                        p.color=palette[(start+choice)%4];int key=Key(p.x,p.y);
                        if(!Matches(null).Any(m=>m.cells.Contains(key))){assigned=true;break;}
                    }
                    if(!assigned){complete=false;break;}
                }
                if(complete&&Matches(null).Count==0&&(OpeningAtlasPending||OpeningRamPending||OpeningAxePending||OpeningHammerPending||Pieces.Values.Any(p=>p.family=="power")||HasLegalSwap()))return;
            }
            for(int i=0;i<gems.Length;i++)gems[i].color=original[i];
            throw new InvalidOperationException("Four-tile board conversion could not preserve a playable position");
        }
        public static BoardModel FromGameplayCheckpoint402(LevelData original,BoardCheckpoint checkpoint){
            var upgraded=RegularTiles402.Upgrade(original);
            return RestoreCheckpoint402(upgraded,checkpoint,RegularTiles402.Mapping(original));
        }
        static BoardModel RestoreCheckpoint402(LevelData level,BoardCheckpoint checkpoint,int[] map){
            // FromCheckpoint owns all copied pieces; the persisted object and
            // raw hash-addressed legacy definition remain unchanged.
            return FromCheckpointCore402(level,checkpoint,map);
        }
    }
}
