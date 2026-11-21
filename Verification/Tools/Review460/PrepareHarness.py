"""Adapt the checked crate and floor harness to Lantern Passage."""
from pathlib import Path

here = Path(__file__).resolve().parent
src = here.parent/'Review450/FourTileDeviceReview450.cs'
code = src.read_text(encoding='utf-8-sig')
code = (code.replace('450', '460')
        .replace('Level38', 'Level47').replace('LEVEL38', 'LEVEL47')
        .replace('initialLevel=38', 'initialLevel=47').replace('level==38', 'level==47')
        .replace('C01_L038', 'C01_L047').replace(' 38");', ' 47");')
        .replace('firstBulbs', 'firstGhosts').replace('bulbsRemaining', 'ghostsRemaining')
        .replace('"rainlight"', '"ghost"')
        .replace('level,seed,movesLeft,', 'level,seed,openingMoves,movesLeft,')
        .replace('99-cell', '93-cell').replace('<=99', '<=93')
        .replace('opened,collected,retired,', 'spirits,retiredBoxes,topSpawns,')
        .replace('closedFrames,openFrames,flightFrames,cabinetRetirementFrames', 'closedFrames,openFrames,spiritFrames,retirementFrames'))

def substitute(old, new):
    global code
    assert old in code, old
    code = code.replace(old, new)

substitute('report.collected+=t.steps.Sum(s=>s.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount));report.opened+=t.steps.Sum(s=>s.damage.Count(d=>d.family=="cabinet"&&d.beforeHP==5));report.retired+=t.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="cabinet"));',
'''report.spirits += t.steps.Sum(s => s.collections.Where(c => c.family == "ghost").Sum(c => c.amount));
   report.retiredBoxes += t.steps.Sum(s => s.removed.Count(p => p.cause == "ghost_release"));
   foreach (var spawn in t.steps.SelectMany(s => s.motion).Where(m => m.spawned)) {
       report.topSpawns++;
       var entry = game.Model.Level.spawnPoints.Single(point => point.x == spawn.fromX);
       Need(spawn.fromY > entry.y, "New tiles enter above their column's authored entry");
   }
   ''')
substitute('fixed crates,colored cabinets and spreading floor', 'crates, Spirit Boxes and spreading floor')
substitute('game.Model.Level.initialTiles.Length==35', 'game.Model.Level.initialTiles.Length==17')
substitute('35 ordinary tiles,no copied event powers', '17 ordinary tiles without preset powers')
substitute('report.legacyResourcePassed=saved!=null&&ProfileJson.Hash(saved.text)=="a1c7e58becb586f2d20eb5496c915298003ec5e25ee6cb79a6ec408534ea8ebb";',
'''report.legacyResourcePassed = saved != null &&
       JsonUtility.FromJson<LevelData>(saved.text).initialPowerUps.Length == 5 &&
       JsonUtility.FromJson<LevelData>(saved.text).refillBelowFixedObstacles;''')
substitute('Plan(game.Model.Level,37', 'Plan(game.Model.Level,46')
substitute('SequenceEqual(new[]{"crate","ghost","floor"})', 'SequenceEqual(new[]{"crate","floor","ghost"})')
substitute('game.Model.Moves==27', 'game.Model.Moves==route.openingMoves')
substitute('game.Model.Moves==26', 'game.Model.Moves==route.openingMoves-1')
substitute('game.Model.Goals["crate"]==40', 'game.Model.Goals["crate"]==32')
substitute('game.Model.Goals["ghost"]==20', 'game.Model.Goals["ghost"]==30')
substitute('game.Model.Goals["floor"]==95', 'game.Model.Goals["floor"]==40')
substitute('game.Model.CoveredFloor.Count==4', 'game.Model.CoveredFloor.Count==53')
substitute('game.Model.Pieces.Count==95', 'game.Model.Pieces.Count==93')
substitute('Fresh27-move opening preserves40/20/95 goals,four empty seed cells and stock', 'Lantern Passage opening matches its definition')
substitute('Point(0,11)', 'Point(4,7)')
start = code.index('if(draws.Any(d=>d.key=="cabinetClosed431"))')
end = code.index('var floor=(ConnectedFloorSurface407)', start)
code = code[:start] + '''if(draws.Any(d => d.key == "ghostbox_1")) { report.closedFrames++; Shot("Opening.png"); }
   if(draws.Any(d => d.key == "ghostbox_open" && d.order==10)) { report.openFrames++; Shot("SpiritBoxOpen.png"); }
   if(draws.Any(d => d.key == "ghostSpirit325")) { report.spiritFrames++; Shot("SpiritFlight.png"); }
   if(draws.Any(d => d.key == "ghostbox_open" && d.order==42)) { report.retirementFrames++; Shot("SpiritBankRetirement.png"); }
   if(step != null && step.floorChanges.Count > 0) { report.floorFrames++; Shot("FloorSpread.png"); }
   var fragments = draws.Where(d => d.bank=="obstacle" && d.key.StartsWith("crate/") && d.order==43).ToArray();
   if(fragments.Length>0) { report.crateDebrisFrames++; Shot("CrateDebris.png"); }
   if(fragments.Any(d => !d.masked) || draws.Any(d => d.key.StartsWith("ghostbox") && !d.masked) ||
       draws.Any(d => d.key == "tile0" || d.key == "tile3")) report.boundsViolations++;
   ''' + code[end:]
substitute('report.crates==40&&report.crateHits==52&&report.opened==5&&report.collected==20&&report.retired==5&&report.floorCells==95',
           'report.crates==32&&report.crateHits==64&&report.spirits==30&&report.retiredBoxes==44&&report.floorCells==40&&report.topSpawns>0')
substitute('All40 crates/52 layers,five cabinets,20 lights and95 floor cells settle once without owned tools',
           'All 32 crates, 30 spirits and 40 floor cells clear without tools')
substitute('report.flightFrames>0&&report.cabinetRetirementFrames>0', 'report.spiritFrames>0&&report.retirementFrames>0')
substitute('All cabinet,floor,crate-debris and earned-power phases visible', 'Spirit Box, floor and crate debris phases visible')
substitute('Retry restores27 moves,40/20/95 goals,four empty seeds,no powers and all stock', 'Retry restores the complete clean opening')
assert 'Level38' not in code and '"rainlight"' not in code
(here/'FourTileDeviceReview460.cs').write_text(code, encoding='utf-8')
