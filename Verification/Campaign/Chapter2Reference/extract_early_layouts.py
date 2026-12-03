"""Evidence transcriptions; grid coordinates are column and row from the top left."""
from pathlib import Path
import hashlib
import json

ROOT = Path(__file__).resolve().parents[3]
OUTPUT = Path(__file__).parent / 'Layouts'
OUTPUT.mkdir(parents=True, exist_ok=True)
LEGEND = {
    '#': 'outside board', '.': 'regular tile; color not transcribed',
    'b': 'blue regular tile', 'r': 'red regular tile', 'g': 'green regular tile',
    'y': 'yellow regular tile', '?': 'regular tile obscured or replaced by external starter/event power',
    'c': 'plain crate', 'C': 'reinforced crate', 'E': 'Gothic Egg',
    'A': 'Armadillo', 'F': 'flower/foliage cover', 'G': 'Ghost Box housing',
    'B': 'colored-bulb cabinet cell', 'P': 'pumpkin', 'K': 'Knight',
    'S': 'Sword Rack occupied cell', 'J': 'jar', 'V': 'safe or vault covered cell',
    'R': 'emerald/crystal pillar occupied cell',
    'o': 'coin exposed after vault opens',
    'D': 'two-cell side device/Guardian Seal',
    'Q': 'Camera occupied cell', '!': 'authored starting power',
}

def save(level, grid, moves, goals, source_paths, first_center, pitch, **extra):
    assert len({len(row) for row in grid}) == 1, (level, grid)
    data = dict(level=level, columns=len(grid[0]), rows=len(grid), gridTopDown=grid,
                legend={k: v for k,v in LEGEND.items() if any(k in row for row in grid)},
                moves=moves, goals=goals,
                sources=[dict(path=p, sha256=hashlib.sha256((ROOT/p).read_bytes()).hexdigest()) for p in source_paths],
                geometry=dict(firstCellCenter=first_center,pitch=pitch,coordinates='pixels in source PNG; rows downward'),
                actors=[], uncertainties=[])
    data.update(extra)
    if level in [56,58,60,66,75]:
        cased=level in [56,58]
        for value in data['actors']:
            if value['type']=='crystalPillar':
                value.update(color=3 if cased else 1,casingLayers=2 if cased else 0,
                             approvedVariant='Chapter1PurpleCasing419' if cased else 'Chapter1GreenCore417')
    bands={51:1,53:2,55:2,58:2,67:2,70:2,71:1,72:1}
    if level in bands:
        data['reinforcedCrateVisualBands']=bands[level]
        data['crateDurabilityEvidence']='Visible riveted-band count; the opening alone does not establish the universal contact damage rule.'
    (OUTPUT / f'Level{level:03d}.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    return data

if __name__ == '__main__':
    save(51, ['ccccccccA','brgbrybgr','rrgyrgrbg','gyygbygrg','ggygbgbrb']+['CCCCCCCCC']*4,
         23, {'crates':44,'armadillos':1},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_ab9b9fd5-ac90-4057-9947-83243da0c260/Screens/20261111T021318_455956600_BS_L051_ArmadilloTutorialDismiss_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_51_TUTORIAL_HOLD.md'],
         [89,506],[90.3,90.3], actors=[{'type':'armadillo','x':8,'row':0}],
         guidedSwapTopDown=[{'x':7,'row':1},{'x':8,'row':1}],
         uncertainties=['Blue regular tile at column 6 row 1 carries an external timed Rocket starter. Underlying blue tile is visible.',
                        'Reinforced-crate two-stage appearance is directly visible; exact general contact durability is not isolated by this opening.'])
    save(52,['gAEEEEEEE','gAEEEEEEE','bAEEEEEEE','gEEEEEEEE']+['EEEEEEEEE']*5,
         40, {'eggs':74,'armadillos':3},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_aac4cef0-cadc-4f31-8864-59796380a4c5/Screens/20261111T205302_190466400_BS_L052_BoardOpening.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_51_53_FIELD_NOTES.md'],
         [89,506],[90.3,90.3], actors=[{'type':'armadillo','x':1,'row':r} for r in range(3)],
         guidedSwapTopDown=[{'x':0,'row':2},{'x':0,'row':3}],
         uncertainties=['The tutorial banner occludes several lower eggs. The complete 81-cell rectangular mask, all 74 eggs and the seven non-egg cells reconcile the occluded cells.'])
    save(53,['######AAA','gbr?ryEEE','?brrgEEEE','bg?yEEEEE','?g?EEEEEE','gyEEEEEEC','yEEEEEECC','EEEEEECCC','EEEEECCCC','EEEECCCCC','EEECCCCCC'],
         18, {'eggs':48,'crates':21,'armadillos':3},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_aac4cef0-cadc-4f31-8864-59796380a4c5/Screens/20261111T205651_180103200_BS_L053_Play_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_51_53_FIELD_NOTES.md'],
         [89,416],[90.3,90.3], actors=[{'type':'armadillo','x':x,'row':0} for x in range(6,9)],
         externalPowers=[{'x':3,'row':1,'type':'winged'},{'x':0,'row':2,'type':'winged'},
                         {'x':2,'row':3,'type':'winged'},{'x':0,'row':4,'type':'winged'},
                         {'x':2,'row':4,'type':'winged'}],
         uncertainties=['Five regular-tile colors are hidden by entry event Winged powers, excluded from the underlying board transcription.',
                        'Reinforced-crate two-stage appearance is directly visible; no durability rule is inferred from count alone.'])
    save(54,['BBrgbbrA','BBbrrgyA','BBbbybbA','BByrbgbA','BBbbrby#','BByrbgr#','BBrgyrg#','BBrryyg#','BBBBBBBB','BBBBBBBB'],
         18, {'bulbs':32,'armadillos':4},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_a12b496f-bfb0-49eb-b936-afa9b3948a0a/Screens/20261111T220207_387455000_BS_L054_Opening.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_54_FIELD_NOTES.md'],
         [134,461],[90.3,90.3], actors=[{'type':'armadillo','x':7,'row':r} for r in range(4)]+[
            {'type':'bulbCabinet','x':x,'row':r,'width':2,'height':2} for x,r in [(0,0),(0,2),(0,4),(0,6),(0,8),(2,8),(4,8),(6,8)]])
    save(55,['EEEEEbbr?','EEEEEbyrr','EEEEEgrbg','EEEEEbbyy']+['VVVVVEEEE']*6,
         21, {'coins':18,'crates':10,'eggs':44,'armadillos':2},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_fb241dd1-ce44-47ee-beff-5c4b941d7e42/Screens/20261111T234857_482665700_BS_L055_Opening.png',
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_fb241dd1-ce44-47ee-beff-5c4b941d7e42/Screens/20261112T002046_081804600_BS_L055_A2_OrbRed_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_55_56_FIELD_NOTES.md'],
         [89,461],[90.3,90.3],actors=[{'type':'vault','x':0,'row':4,'width':5,'height':6,
           'stages':[{'color':'blue','count':10},{'color':'green','count':15},{'color':'red','count':10}],
           'payloadTopDown':['oAoAo']+['oCoCo']*5}],
         uncertainties=['The after-opening frame has already removed four of 18 coins. Payload column pattern reconstructs those four from the remaining alternating columns and exact 18+10+2 goals.',
                        'The timed Rocket starter at column8 row0 obscures the underlying regular color.'])
    save(56,['ggyyFFFF#','yyrFFFF##','?gFFFF##R','gFFFF##RR','FFFF##RRR','FFF##RRRR','FF##RRRRR','F##RRRRRR','##RRRRRRR','#RRRRRRRR','#RRRRRRRR'],
         26, {'crystals':8,'flowers':26,'darkFloor':74},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_fb241dd1-ce44-47ee-beff-5c4b941d7e42/Screens/20261112T003539_400676000_BS_L056_Opening.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_55_56_FIELD_NOTES.md'],
         [89,416],[90.3,90.3],actors=[{'type':'crystalPillar','x':x,'row':10-x,'width':1,'height':x+1,'baseRow':10} for x in range(1,9)],
         initialClearedFloorTopDown=[{'x':x,'row':r} for x in [6,7,8] for r in [9,10]],
         uncertainties=['External Orb starter hides color at column0 row2.',
                        'The six lower-right purple source cells are partially concealed by pillars, but the visible rectangle at source pixels584..850/1187..1360 and80 active cells minus74 targets reconcile their exact positions.'])
    save(57,['byyrGEEEE','rrgyGEEEE','rbryGEEEE','y?rrGEEEE','ryyrGEEEE','GGGGGGGGG','BBBB#BBBB','BBBB#BBBB','##BB#BB##','##BB#BB##'],
         19, {'bulbs':24,'ghosts':22,'eggs':20},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_fb241dd1-ce44-47ee-beff-5c4b941d7e42/Screens/20261112T012336_651332200_BS_L057_Play_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_57_FIELD_NOTES.md'],
         [89,461],[90.3,90.3],actors=[{'type':'bulbCabinet','x':x,'row':r,'width':2,'height':2} for x,r in [(0,6),(2,6),(5,6),(7,6),(2,8),(5,8)]],
         uncertainties=['Fourteen visible Ghost Box housings contain22 ghost goals; per-box release/HP is not established.',
                        'Timed Rocket starter hides underlying regular color at column1 row3.'])
    save(58,['cccccgy??','cccccgryr','ccccc??rr','cccccbbgb','RRRRRRRbb','RRRRRRRyg','RRRRRRRby','CCCCRRRgr','C..CRRRr?','C..CRRRrr','CCCCRRR##'],
         20, {'crates':32,'crystals':6,'darkFloor':93},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_f4e68404-5f3c-449c-a1e6-1b18bdce6e00/Screens/20261112T022746_378271500_BS_L058_Opening.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_58_60_FIELD_NOTES.md'],
         [89,416],[90.3,90.3],actors=[
             {'type':'crystalPillar','x':0,'row':4,'width':6,'height':1,'orientation':'horizontal'},
             {'type':'crystalPillar','x':0,'row':5,'width':5,'height':1,'orientation':'horizontal'},
             {'type':'crystalPillar','x':0,'row':6,'width':4,'height':1,'orientation':'horizontal'},
             {'type':'crystalPillar','x':4,'row':6,'width':1,'height':5},
             {'type':'crystalPillar','x':5,'row':5,'width':1,'height':6},
             {'type':'crystalPillar','x':6,'row':4,'width':1,'height':7}],
         initialClearedFloorTopDown=[{'x':x,'row':r} for x in [1,2] for r in [8,9]],
         initiallyEmptyCellsTopDown=[{'x':x,'row':r} for x in [1,2] for r in [8,9]],
         uncertainties=['Five external Winged powers obscure ordinary starting colors.',
                        'Four initial cleared-floor cells are empty in the opening screenshot; they are represented by . only as active cells, not regular tiles.'])
    save(59,['FFFFFFFFA','gFFFFFFAF','grFFFFAFF','yrbFFAFFF','bbygFFFFF','rbrrGFFFF','brgGFGFFF','brGFFFGFF','yGFFFFFGF','GFFFFFFFG'],
         22, {'ghosts':45,'armadillos':4,'foliage':57},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_f4e68404-5f3c-449c-a1e6-1b18bdce6e00/Screens/20261112T031154_728370300_BS_L059_BoardStart_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_58_60_FIELD_NOTES.md'],
         [89,461],[90.3,90.3], actors=[{'type':'armadillo','x':8-r,'row':r} for r in range(4)],
         uncertainties=['Foliage hides occupant colors and possibly additional Ghost Box housings. Nine uncovered Ghost Boxes are visible; total housing count and per-box release counts cannot be derived from45 spirit goals.'])
    save(60,['#Ayrgbryy','#Agrrbrbb']+['DEEEEEEEE']*4+['RRRRRRRRR']*4,
         23, {'crystals':4,'sideDevices':2,'eggs':32,'armadillos':2,'dirt':36},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_f4e68404-5f3c-449c-a1e6-1b18bdce6e00/Screens/20261112T071418_687208300_BS_L060_BoardStart_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_58_60_FIELD_NOTES.md'],
         [89,461],[90.3,90.3], actors=[{'type':'armadillo','x':1,'row':r} for r in range(2)]+[
           {'type':'sideDevice','x':0,'row':r,'width':1,'height':2,'direction':'right'} for r in [2,4]]+[
           {'type':'crystalPillar','x':0,'row':r,'width':9,'height':1,'orientation':'horizontal','reverse':r in [6,8]} for r in range(6,10)],
         dirtCellsTopDown=[{'x':x,'row':r} for x in range(9) for r in range(6,10)])
    save(61,['###...###']+['PPP...PPP']*7+['###...###'],
         24, {'pumpkins':42},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261117T234955_939456500_BS_L061_StartBoard_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_61_64_FIELD_NOTES.md'],
         [89,506],[90.3,90.3], uncertainties=['Center regular colors are partly obscured by tutorial artwork and external selected timed starters.',
          'Tutorial explicitly instructs two adjacent matches for a Pumpkin; staged unlit/lit/cleared appearances are observed.'])
    save(62,['PPPPPPPP']*4+['yyggygbb','byyrybgg','bggygbyy','gbbygyyb']+['BBBBBBBB']*2,
         18, {'bulbs':16,'pumpkins':32},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261118T001525_149203600_BS_L062_BoardSettled.png',
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261118T001555_134323700_BS_L062_TutorialYellowFour_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_61_64_FIELD_NOTES.md'],
         [134,461],[90.3,90.3],actors=[{'type':'bulbCabinet','x':x,'row':8,'width':2,'height':2} for x in [0,2,4,6]],
         guidedSwapTopDown=[{'x':3,'row':5},{'x':3,'row':6}],
         observedGravity={'family':'pumpkin','movesBefore':18,'movesAfter':17,'goalBefore':32,'goalAfter':32,
                          'columnsShiftedDownOneCell':[1,2,4],'lowerPumpkinRowBefore':3,'lowerPumpkinRowAfter':4,
                          'newTopColors':['blue','green','red'],'createdPower':{'x':3,'row':5,'type':'rocketVertical'}})
    save(63,['PPP#ggrgy','PPP#rrggr','PPP#yybrg','PPP#rrbrg']+['PPPcccccc']*5,
         21, {'pumpkins':27,'crates':30,'dirt':27},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261118T005036_106537500_BS_L063_RetryStart_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_61_64_FIELD_NOTES.md'],
         [89,506],[90.3,90.3],dirtCellsTopDown=[{'x':x,'row':r} for x in range(3) for r in range(9)],
         uncertainties=['Regular colors are from the clean second attempt; the obstacle mask and counts are unchanged from attempt1.'])
    save(64,['FFFFFFFAA','FFFFFFFPP','yrbgFFFPP','y?ggFFFPP','grgrFFFPP','grrgFFFPP','FFFFFFFPP','FFFFFFFPP','PPPPPPPPP','PPPPPPPPP'],
         18, {'pumpkins':32,'armadillos':2,'foliage':40},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1c23a416-a6e2-456c-bd03-c01367225877/Screens/20261118T011308_954336800_BS_L064_Start_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_61_64_FIELD_NOTES.md'],
         [89,461],[90.3,90.3],actors=[{'type':'armadillo','x':x,'row':0} for x in [7,8]],
         uncertainties=['External timed TNT starter hides color at column1 row3. Foliage conceals the other regular colors.'])
    save(65,['EEEEEEEE#','EEEEEEEE#','EEyb?gEE#','EEbrbyEED','EEbb?yEED','EEyybgEED','EEbyryEED','EEgrryEE#']+['PPPPPPPPP']*3,
         23, {'pumpkins':27,'eggs':40,'sideDevices':2,'darkFloor':92},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_1cc7bb23-5758-41c0-b149-a35a962a212a/Screens/20261118T023413_035841500_BS_L065_OpeningSettled.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_65_FIELD_NOTES.md'],
         [89,416],[90.3,90.3],actors=[{'type':'sideDevice','x':8,'row':r,'width':1,'height':2,'direction':'left'} for r in [3,5]],
         initialClearedFloorTopDown=[{'x':8,'row':r} for r in [8,9,10]],
         uncertainties=['Owned Rocket/TNT starters hide colors at column4 rows2 and4.','Ninety-five active cells minus three lower-right purple source cells reconcile92 floor targets.'])
    save(66,['###RRR###','ygyRRRrby','gryRRRyrg','bggRRRgyr','ygyRRRbgg','GGGRRRGGG','BBGRRRGBB','BBGRRRGBB','BBGRRRGBB','BBGGGGGBB'],
         20, {'bulbs':16,'ghosts':35,'crystals':3},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7ab0223b-451f-44f5-9552-aa4781c03531/Screens/20261118T045739_982532300_BS_L066_OpeningSettled.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_66_69_FIELD_NOTES.md'],
         [213,512],[59.3,59.3],actors=[{'type':'crystalPillar','x':x,'row':0,'width':1,'height':9} for x in [3,4,5]]+[
          {'type':'bulbCabinet','x':x,'row':r,'width':2,'height':2} for x,r in [(0,6),(7,6),(0,8),(7,8)]],
         uncertainties=['Seventeen visible Ghost Box housings contain35 spirit goals. Per-box release counts are not established.'])
    save(67,['AAFFFFFAA']+['CCFFFFFCC']*7+['##rryrg##','##rgyyb##','##grbyy##'],
         24, {'crates':28,'armadillos':4,'dirt':28,'foliage':40},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7ab0223b-451f-44f5-9552-aa4781c03531/Screens/20261118T052601_971495800_BS_L067_StartNoBoost_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_66_69_FIELD_NOTES.md'],
         [213,482],[59.3,59.3],actors=[{'type':'armadillo','x':x,'row':0} for x in [0,1,7,8]],
         dirtCellsTopDown=[{'x':x,'row':r} for x in [0,1,7,8] for r in range(1,8)],
         uncertainties=['Foliage hides its underlying regular colors.'])
    save(68,['BBEEEEE##']*4+['..EEEEE?r','..EEEEE??','##EEEEE?r','##EEEEEr?','##EEEEEbr','##EEEEErb'],
         19, {'eggs':50,'bulbs':8,'darkFloor':70},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7ab0223b-451f-44f5-9552-aa4781c03531/Screens/20261118T061208_137161100_BS_L068_StartNoBoost_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_66_69_FIELD_NOTES.md'],
         [213,512],[59.3,59.3],actors=[{'type':'bulbCabinet','x':0,'row':r,'width':2,'height':2} for r in [0,2]],
         initialClearedFloorTopDown=[{'x':x,'row':r} for x in [0,1] for r in [4,5]],
         initiallyEmptyCellsTopDown=[{'x':x,'row':r} for x in [0,1] for r in [4,5]],
         uncertainties=['External event Winged/Orb animation partly obscures the12-cell right regular lane. Unknown colors marked?.',
                        'The four initial purple source cells are empty, represented by . only as active cells.'])
    save(69,['FFFFFFFFF','FFFFFFFFF','FFFF!FFFF','FFFFFFFFF','FFFF!FFFF','FFFFFFFFF','FFFF!FFFF','FFFFFFFFF','FFFFFFFFF'],
         29, {'pumpkins':52,'foliage':78},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7ab0223b-451f-44f5-9552-aa4781c03531/Screens/20261118T072109_732200400_BS_L069_OpeningSettled.png',
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7ab0223b-451f-44f5-9552-aa4781c03531/Screens/20261118T072225_865870600_BS_L069_CenterTNTOpening_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_66_69_FIELD_NOTES.md'],
         [213,542],[59.3,59.3],authoredPowersTopDown=[{'x':4,'row':2,'type':'rocketVertical'},{'x':4,'row':4,'type':'bomb'},{'x':4,'row':6,'type':'rocketVertical'}],
         hiddenOccupantsTopDown=['PPPP.PPPP','PPPP.PPPP']+['PP.....PP']*5+['PPPP.PPPP','PPPP.PPPP'],
         hiddenOccupantInference='The first settled TNT clears26 foliage and no Pumpkins. Exactly52 foliage cells remain, with52 Pumpkin goals unchanged and no uncovered Pumpkin. All29 uncovered cells are regular tiles; every remaining covered cell must therefore contain one of the52 Pumpkins. The central regular region is the5x5 square at columns2-6/rows2-6 plus the four remaining column4 cells.',
         uncertainties=['The hidden Pumpkin positions are inferred from the complete settled first-action occupancy and unchanged52-Pumpkin counter, rather than directly visible at entry.',
                        'Three authored entry powers recur on the clean retry; they are not external starters.'])
    save(70,['brygrbbr','bygygryr','rybyrryb','rbygyygb','CCCCCCCC','CCCCCCCC','CC....CC','CC....CC','CC....CC','CC.QQ.CC','CC.QQ.CC'],
         35, {'crates':36,'cameras':1,'dirt':56},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_5a25fb37-d8f9-407d-8ec0-7e2e544f3a00/Screens/20261118T093907_516435100_BS_L070_GuidedTNTCreate_before.png',
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_5a25fb37-d8f9-407d-8ec0-7e2e544f3a00/Screens/20261118T093637_220309200_BS_L070_OpeningSettled.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_70_FIELD_NOTES.md'],
         [242,482],[59.3,59.3],actors=[{'type':'camera','x':3,'row':9,'width':2,'height':2,'requiredPowerHits':4}],
         dirtCellsTopDown=[{'x':x,'row':r} for x in range(8) for r in range(4,11)],
         initiallyEmptyCellsTopDown=[{'x':x,'row':r} for x in range(2,6) for r in range(6,11) if not(x in [3,4] and r>=9)],
         guidedSwapTopDown=[{'x':2,'row':3},{'x':3,'row':3}],
         uncertainties=['Camera catch/release timing and target selection remain unisolated. Tutorial explicitly states4powerhits and that it catches power-ups.',
                        'Dots on lower dirt are initially empty cells, not regular tiles.'])
    save(71,['CryycybbC','CyrycgrbC','Cy yrcgyrC'.replace(' ',''),'CbbycybbC','JyrrJygyJ','JbbyJbybJ','CbggcygbC','CgygcybyC','CybbcbbgC','CbbrcggbC'],
         20, {'crates':24,'syrupBottles':3,'darkFloor':90},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_5a25fb37-d8f9-407d-8ec0-7e2e544f3a00/Screens/20261118T110452_480253300_BS_L071_TutorialDismissed.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_71_FIELD_NOTES.md'],
         [213,512],[59.3,59.3],actors=[{'type':'syrupBottle','x':x,'row':4,'width':1,'height':2,'requiredAdjacentMatches':3} for x in [0,4,8]],
         uncertainties=['The tutorial states3adjacentmatches then spreading. Exact power/contact counting and spread timing require isolated tests.'])
    save(72,['CCCCryr##','CCCCrgb##','CCCCyryby','CCCCrg?gy','CCCC?gr?b','JJCCCCCCC','JJCCCCCCC','##JJCCCCC','##JJCCCCC'],
         23, {'syrupBottles':4,'crates':44,'darkFloor':73},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_da95614a-8410-46e4-9145-67340fcac4fe/Screens/20261118T234516_709059500_BS_L072_RetryAllStarterBoosters_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_72_FIELD_NOTES.md'],
         [213,542],[59.3,59.3],actors=[{'type':'syrupBottle','x':x,'row':5,'width':1,'height':2} for x in [0,1]]+[
           {'type':'syrupBottle','x':2,'row':r,'width':2,'height':1,'orientation':'horizontal'} for r in [7,8]],
         uncertainties=['Three selected starter powers hide original regular colors in this retry frame.'])
    save(73,['EEEEEEEEE']*4+['EEEJEJEEE','##!J!J!##']+['EEEEEEEEE']*4,
         18, {'eggs':79,'syrupBottles':2,'darkFloor':86},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_6d96a241-2976-4320-a410-6a340a36317e/Screens/20261119T012413_182008000_BS_L073_RetryWithRocket_after.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_73_FIELD_NOTES.md'],
         [213,512],[59.3,59.3],actors=[{'type':'syrupBottle','x':x,'row':4,'width':1,'height':2} for x in [3,5]],
         authoredPowersTopDown=[{'x':x,'row':5,'type':'rocketHorizontal'} for x in [2,4,6]],
         uncertainties=['First-attempt notes report three channel Rockets with no selected starter, supporting authored channel powers. Second attempt also selected an owned Rocket.'])
    save(74,['BBFFFFFBB']*6+['BBrrgrgBB','BBgbbgyBB','JBBrggBBJ','JBBbbrBBJ'],
         22, {'syrupBottles':2,'bulbs':40,'foliage':30,'darkFloor':90},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_7e7bd2ec-9444-4742-826d-2f9983c5b8c6/Screens/20261119T014806_214638700_BS_L074_OpeningBoard.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_74_FIELD_NOTES.md'],
         [213,512],[59.3,59.3],actors=[{'type':'syrupBottle','x':x,'row':8,'width':1,'height':2} for x in [0,8]]+[
           {'type':'bulbCabinet','x':x,'row':r,'width':2,'height':2} for x in [0,7] for r in [0,2,4,6]]+[
           {'type':'bulbCabinet','x':x,'row':8,'width':2,'height':2} for x in [1,6]],
         uncertainties=['Foliage conceals underlying regular colors.'])
    save(75,['ccryrybrg','cccrygyrb','ccccryrby','cccccrybg','ccccc####','RRRRRRRRR','RRRRRRRRR','RRRRRRRQQ','RRRRRRRQQ','RRRRRQQJJ','RRRRRQQJJ'],
         23, {'crystals':6,'cameras':2,'syrupBottles':2,'crates':19,'darkFloor':95},[
         'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_445786a4-23d8-4c58-895a-7355bcdcde02/Screens/20261119T023634_502429900_BS_L075_BigHeistOpening.png',
         'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVEL_75_FIELD_NOTES.md'],
         [213,482],[59.3,59.3],actors=[{'type':'crystalPillar','x':0,'row':r,'width':w,'height':1,'orientation':'horizontal','reverse':True} for r,w in [(5,9),(6,9),(7,7),(8,7),(9,5),(10,5)]]+[
           {'type':'camera','x':7,'row':7,'width':2,'height':2,'requiredPowerHits':4},
           {'type':'camera','x':5,'row':9,'width':2,'height':2,'requiredPowerHits':4}]+[
           {'type':'syrupBottle','x':x,'row':9,'width':1,'height':2} for x in [7,8]],
         uncertainties=['Camera capture target/rule and precise bottle contact behavior are not isolated.'])
