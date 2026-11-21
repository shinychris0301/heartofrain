from pathlib import Path
root=Path(__file__).resolve().parents[3]
source=root/'Unity/Assets/HeartOfTheRain/Verification/Editor/LevelEighteenMixed427Verification.cs'
s=source.read_text(encoding='utf-8')
s=s.replace('LevelEighteenMixed427','LevelTwentySeven436').replace('REVIEW427','REVIEW436').replace('LegacyLevels427/C01_L018','LegacyLevels436/C01_L027').replace('LEVEL18_NATIVE427','LEVEL27_NATIVE436').replace('assets.levels[17]','assets.levels[26]').replace('level.globalLevel==18','level.globalLevel==27').replace('Resolve(assets,18,','Resolve(assets,27,')
a=s.index('  [Serializable] sealed class SeedProbe');b=s.index('  static void Need',a);s=s[:a]+s[b:]
s=s.replace('ax=2,ay=1,bx=2,by=0','ax=5,ay=1,bx=6,by=1')
s=s.replace('(35-test.Goals["ghost"])','(45-test.Goals["ghost"])').replace('(45-test.Goals["violet"])','(54-test.Goals["violet"])').replace('427018+trial','436027+trial').replace('path.Count<30','path.Count<16').replace('trial<5','trial<8')
s=s.replace('i<=35','i<=45').replace('amount)==35','amount)==45').replace('"ghost_release")==20','"ghost_release")==14')
s=s.replace('VisibleCells==45&&bed.Mesh.vertexCount==180','VisibleCells==54&&bed.Mesh.vertexCount==216').replace('Enumerable.Range(2,9)','Enumerable.Range(2,6)').replace('Enumerable.Range(0,4)','Enumerable.Range(0,8)')
s=s.replace('b.Pieces.Count==75','b.Pieces.Count==99').replace('All 75 active cells remain filled, outside notch empty','All99 active cells remain filled inside the full mask').replace('g.count<=35','g.count<=45').replace('g.count<=45),"Both','g.count<=54),"Both')
s=s.replace('b.Active.Count==75&&b.Moves==30','b.Active.Count==99&&b.Moves==16').replace('b.Inside(k%9,k/9)==(k/9>=6||k%9<5)','b.Inside(k%9,k/9)').replace('L-shaped board and 24-cell void','Full9x11 board has no holes').replace('b.Goals["ghost"]==35&&b.Goals["violet"]==45','b.Goals["ghost"]==45&&b.Goals["violet"]==54').replace('family=="ghostbox")==20&&level.initialTiles.Length==10','family=="ghostbox")==14&&level.initialTiles.Length==31').replace('All ten observed','All31 observed').replace('first.Moves==29&&first.Goals["ghost"]==35&&first.Goals["violet"]==41','first.Moves==15&&first.Goals["ghost"]==45&&first.Goals["violet"]==43').replace('r.released==35&&r.bedsRemoved==45&&r.boxesRemoved==20','r.released==45&&r.bedsRemoved==54&&r.boxesRemoved==14')
s=s.replace('Level18','Level27').replace('Level 18','Level 27')
(root/'Unity/Assets/HeartOfTheRain/Verification/Editor/LevelTwentySeven436Verification.cs').write_text(s,encoding='utf-8')
print('Prepared Level27 native spirit/bed qualification from the approved Level18 fixture.')
