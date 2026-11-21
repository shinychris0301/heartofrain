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
