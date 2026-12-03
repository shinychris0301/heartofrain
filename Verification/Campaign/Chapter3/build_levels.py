"""Rebuild Chapter 3 from reviewed placements and the original opening photographs."""
from pathlib import Path
import hashlib
import importlib.util
import json
import re
import uuid

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
DEST = ROOT / 'Unity/Assets/HeartOfTheRain/M47/Data/Levels'
LEDGERS = ROOT / 'Verification/Evidence/MatchVillains237/Derived/Campaign101_200/Layouts'
NOTES = (ROOT / 'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_101_200_FIELD_NOTES.md').read_text('utf8')
spec = importlib.util.spec_from_file_location('chapter_two', HERE.parent/'Chapter2Reference/convert_layouts.py')
chapter_two = importlib.util.module_from_spec(spec)
spec.loader.exec_module(chapter_two)
COLORS = dict(leaf=1, heart=2, sun=4, water=5)
EARLY = {
    101:(27,'volt48','0-8 '*8+'0-1,3-5,7-8',213,542),
    102:(23,'crate52 volt36','0-8 '*6+'1-7 '*4,213,511),
    103:(21,'egg40 volt45','0-8 '*4+'0-3 '+'0-3,5-7 '*3+'0-3',213,542),
    104:(26,'ghost24 rainlight24 volt24','0-7 '*8+'1-6 0-7',242,511),
    105:(29,'camera3 pumpkin21 emerald3 volt30','0-7 '*5+'0-8 '*3+'1-6 0-7 0-1,6-7',213,482),
    106:(27,'crate30 ironseal32 syrupbottle1 floor79','0-8 '*7+'0-7 '*2,213,542),
    107:(20,'sword70 egg20 violet20','0-6 '*2+'0-8 '*2+'2-8 '*2+'0-8 '*2+'0-6 '*2,76.5,423),
    108:(22,'rainlight32 pumpkin45 millcart3 floor32','0-8 '*7+'1-8 '*2+'0-7 '*2,76.5,375),
    109:(26,'ironseal18 emerald9 volt99','2-5 '+'0-8 '*6+'- 0-8 0,2,4,6,8 0-8',76.5,375),
    110:(24,'egg45 ghost20 laser2 volt12','5-8 '+'0-8 '*8+'5-8',76.5,423),
}
EXTRA_GOALS = {124:'launcher4 emerald8 volt120',125:'sword40 launcher2 egg38 laser2 floor84',
    126:'rainlight24 ironseal31 millcart2 floor24',127:'sword30 rainlight12 ghost48 violet30 floor54',
    128:'emerald6 egg43 floor78',129:'launcher3 sword30 egg14 volt75'}
GOAL_FAMILY = {
    'swords':'sword','eggs':'egg','coins':'coin','crates':'crate','syrup':'floor','dirt':'floor',
    'syrupfloor':'floor','unpaintedfloor':'floor','floor':'floor','emeralds':'emerald',
    'bulbs':'rainlight','pumpkins':'pumpkin','purpleflowers':'violet','flowers':'violet','volts':'volt',
    'armadillos':'millcart','armadillo':'millcart','bottle':'syrupbottle','bottles':'syrupbottle',
    'grenadelaunchers':'launcher','launchers':'launcher','knights':'ironseal','ghosts':'ghost',
    'sculptures':'sculpture','lockergems':'lockergem','laser':'laser','lasers':'laser',
    'cameras':'camera','vacuums':'camera','batterymagnet':'laser'}
HP = dict(coil=3, launcher=4, locker=1, sculpture=3, pumpkin=2, ironseal=1, ghostbox=1,
          millcart=1, egg=1, cabinet=5, swordrack=11, camera=4, syrupbottle=3, laser=3, coin=1)
LESSONS={101:('Rain Coil','Make three matches beside a Coil to release Volts. Match Volts or hit them with a power-up to collect them.'),
    121:('Seed Launcher','Make four matches beside the launcher to send its seed pods across the board.'),
    141:('Kingfisher Sculpture','Hit the sandstone three times with power-ups to finish the kingfisher.'),
    145:('Jewel Locker','Hit lockers with Rockets or other power-ups to collect jewels. A shining locker releases a Golden Seeker.')}

def numbers(value):
    if value=='-': return []
    out=[]
    for part in value.split(','):
        ends=[int(s) for s in part.split('-')]
        out.extend(range(ends[0],ends[-1]+1))
    return out

def coordinates(fields):
    for field in fields:
        row,col=field.split(':')
        for r in numbers(row):
            for c in numbers(col): yield r,c

def goals_from_text(text):
    return {k:int(v) for k,v in re.findall(r'([a-z]+)(\d+)',text)}

def write_json(path, content):
    path.write_text(json.dumps(content,indent=2,ensure_ascii=False)+'\n',encoding='utf8')

def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL,'heartoftherain/chapter3/'+path.name).hex

def photo(n):
    if n in EARLY:
        links=re.findall(r'\[([^\]]{1,130})\]\(\.\./\.\./(Verification/[^)]+_L'+str(n)+r'_[^)]+\.png)\)',NOTES,re.I)
        source=next(path for label,path in links if label in ('opening board','first opening','opening'))
        return {},source
    d=json.loads((LEDGERS/f'Level{n}.json').read_text('utf-8-sig'))
    item=d.get('native_opening') or d['reviewed_source']
    assert hashlib.sha256((ROOT/item['file']).read_bytes()).hexdigest().lower()==item['sha256'].lower()
    if n==145:
        path=next((ROOT/item['file']).parent.glob('*M01_GuidedRocketLockerColumn_before.png'))
        return d,path.relative_to(ROOT).as_posix()
    return d,item['file']

def sample(image,x,y,pitch):
    a=pitch*.37
    return np.asarray(image.crop((round(x-a),round(y-a),round(x+a),round(y+a))).resize((12,12)),dtype=float)

def templates():
    _,path=photo(141)
    with Image.open(ROOT/path) as img:
        return [(symbol,sample(img.convert('RGB'),76.5+93.5*c,423,93.5))
                for symbol,c in [('r',8),('g',3),('b',1),('y',6)]]

def source_color(im,x,y,pitch,bank,dimmed):
    frame=sample(im,x,y,pitch)
    # Tutorial scrims dim all three channels together. Normalize intensity
    # before comparing the silhouettes and color gradients to known regulars.
    if dimmed: frame=np.minimum(255,frame*(230/max(1,np.percentile(frame,96))))
    scores=sorted((float(np.sqrt(np.mean((frame-template)**2))),symbol) for symbol,template in bank)
    return scores[0][1] if scores[0][0]<48 and scores[1][0]-scores[0][0]>12 else '?'

def build(n,commands,bank):
    d,path=photo(n)
    if n in EARLY:
        moves,goal_text,mask,x0,y0=EARLY[n]
        mask=[numbers(row) for row in mask.split()]
        rows=len(mask); cols=max(max(row,default=-1) for row in mask)+1
        pitch=59.3 if n<=106 else 93.5
        goals=goals_from_text(goal_text)
    else:
        moves=d['opening_moves']; geom=d['geometry']
        rows,cols,x0,y0,pitch=(geom[k] for k in ('rows','cols','x0','y0','dx'))
        mask=d['playable_rows']
        raw=d.get('goals') or d.get('observed_opening_goals') or d.get('opening_goals')
        goals=({GOAL_FAMILY[k.lower().replace('_','')]:v for k,v in raw.items()} if raw else goals_from_text(EXTRA_GOALS[n]))
        if n==130: goals={'camera' if k=='laser' else k:v for k,v in goals.items()}
    active={(r,c) for r,line in enumerate(mask) for c in line}
    def cell(r,c): return dict(x=c,y=rows-r-1)
    owned={}; actors=[]; vaults=[]; layers={}; powers=[]; empty=set(); soil=set(); paint=set()
    def add(name,r,c,w=1,h=1,**values):
        footprint={(a,b) for a in range(r,r+h) for b in range(c,c+w)}
        assert footprint<=active and not footprint.intersection(owned),(n,name,r,c,footprint-active,footprint.intersection(owned))
        base=name; hp=values.pop('hp',HP.get(name,1))
        anchor=cell(r+h-1,c)
        if values.get('reverse'): anchor=cell(r,c+w-1)
        obj=dict(**anchor,family=base,hp=hp,**values)
        owned.update(dict.fromkeys(footprint,obj));actors.append(obj)
        layers.setdefault(name,set()).update(footprint)
        return obj
    def add_family(name,r,c):
        if name.startswith('bar'):
            direction=name[3]; length=int(name[4:]);horizontal=direction in 'RL'
            return add('emerald',r,c,length if horizontal else 1,1 if horizontal else length,hp=length,color=1,
                       horizontal=horizontal,reverse=direction in 'RT')
        if name in ('swordrack','cabinet','launcher','camera'): return add(name,r,c,2,2)
        if name in ('laser','syrupbottle'): return add(name,r,c,1,2)
        if name=='bottleH':return add('syrupbottle',r,c,2,1,horizontal=True)
        if name.startswith(('crate','violet')): return add(name[:-1],r,c,hp=int(name[-1]))
        return add(name,r,c)
    for layer in d.get('obstacle_layers',[]):
        kind=layer['kind']
        if kind in ('ColorCollectionPanel','Dirt'): continue
        if kind=='InitiallyPaintedSyrup':
            paint.update(map(tuple,layer['cells']));empty.update(paint);continue
        alias={'Crate':'crate1','Pumpkin':'pumpkin','Knight':'ironseal','PurpleFlower':'violet1','StationaryCoil':'coil',
               'SwordRack':'swordrack','BulbCurtain':'cabinet','Egg':'egg','MovingArmadillo':'millcart','BottleCasing':'syrupbottle'}
        for rect in layer.get('rectangles',[]):
            r,c,h,w=(rect[k] for k in ('row','col','rows','cols'))
            if 'Emerald' in kind:
                obj=add_family('bar'+('R' if w>1 else 'B')+str(max(w,h)),r,c)
                if 'Armored' in kind:obj['color']=3
            elif kind in ('SwordRack','BulbCurtain','BottleCasing'): add_family(alias[kind],r,c)
            else:
                for a in range(r,r+h):
                    for b in range(c,c+w): add_family(alias[kind],a,b)
        for r,c in layer.get('cells',[]):add_family(alias[kind],r,c)
    for line in commands:
        name,*fields=line.split()
        if name=='vault':
            (r,c),=coordinates(fields[:1]);w,h=map(int,fields[1].split('x'))
            phases=[dict(color=COLORS[k],count=int(v)) for k,v in re.findall(r'([a-z]+)(\d+)',fields[2])]
            root=add('referencevault',r,c,w,h,hp=phases[0]['count'],color=phases[0]['color'])
            payload=[]
            coils={(9,2),(9,6),(10,1),(10,2),(10,3),(10,5),(10,6),(10,7)}
            for a in range(r,r+h):
                for b in range(c,c+w):
                    if fields[3]=='bottle' and (a,b)==(9,0):continue
                    f='syrupbottle' if fields[3]=='bottle' and (a,b)==(10,0) else 'coil' if fields[3]=='coils' and (a,b) in coils else 'coin'
                    payload.append(dict(**cell(a,b),family=f,hp=HP[f]))
            vaults.append(dict(x=root['x'],y=root['y'],width=w,height=h,phases=phases,payload=payload));continue
        if name in ('paint','empty','soil','armored','shining'):
            region=(set(owned) if fields==['all'] else set().union(*(layers[k] for k in fields[0].split(','))) if ':' not in fields[0] else set(coordinates(fields)))
            assert region<=active,(n,name,region-active)
            if name=='paint':paint.update(region)
            elif name=='empty':empty.update(region)
            elif name=='soil':soil.update(region)
            elif name=='shining':
                for point in region:owned[point]['color']=1
            else:
                for point in region:
                    if owned[point]['family']=='emerald':owned[point]['color']=3
            continue
        for r,c in coordinates(fields):
            if name in ('rocketV','rocketH'):powers.append(dict(**cell(r,c),kind=5 if name=='rocketV' else 4));empty.add((r,c))
            else:add_family(name,r,c)
    with Image.open(ROOT/path) as image:
        im=image.convert('RGB')
        grid=[''.join('#' if (r,c) not in active or (r,c) in owned or (r,c) in empty or (r,c) in paint and n not in (118,128) else
                    source_color(im,x0+c*pitch,y0+r*pitch,pitch,bank,n==145) for c in range(cols)) for r in range(rows)]
    seed=n*1000+23
    colors=chapter_two.tile_colors(grid,set(),seed)
    # The sources and lockers stay in place. The populated channels below
    # them and the islands below gaps must have their own refill entrances.
    fixed=layers.get('coil',set()) | layers.get('locker',set())
    entrances={(r,c) for r,c in active if (r-1,c) not in active or (r-1,c) in fixed and (r,c) not in fixed}
    if n in (138,146):
        # Feed the lower islands from the top of each column across mask gaps.
        # A local entrance cuts that fall path and strands the Turtle above it.
        entrances={(r,c) for r,c in entrances if not any((upper,c) in active for upper in range(r))}
    result=dict(id=f'C03_L{n:03}',name=LESSONS.get(n,(f'Rain Garden {n}',))[0],globalLevel=n,columns=cols,rows=rows,
            movesProposal=moves,difficulty='tutorial' if n in LESSONS else 'hard' if n%5==0 else 'normal',
            retryOpeningStyle='fixed',tileSeed=seed,retryOpeningSeeds=[seed+100019,seed+200033],
            tilePaletteVersion=1,activeColors=[1,2,4,5],chapterTwoReferenceVersion=1,chapterThreeReferenceVersion=1,
            activeCells=[cell(r,c) for r,c in sorted(active,key=lambda t:(-t[0],t[1]))],
            spawnPoints=[cell(r,c) for r,c in sorted(entrances)],deliveryExits=[],
            initialTiles=[dict(x=c,y=rows-r-1,color=color) for (c,r),color in sorted(colors.items())],
            initialPowerUps=powers,anchoredCrates=True,fallingEggs=True,obstacles=actors,goals=[dict(family=k,count=v) for k,v in goals.items()])
    if n in LESSONS:result.update(introductionTitle=LESSONS[n][0],introductionInstruction=LESSONS[n][1])
    if vaults:
        result['referenceVault']=vaults[0]
        if len(vaults)>1:result['additionalReferenceVaults']=vaults[1:]
    if 'floor' in goals:
        if soil:
            result.update(soilMode=True,soilStartsBare=True,soilClearVersion443=1);paint=active-soil
        else: result['floorTransportVersion']=3
        assert len(active)-len(paint)==goals['floor'],(n,'floor',len(active),len(paint),goals)
        result['coveredFloorCells']=[cell(r,c) for r,c in sorted(paint)]
    if 'millcart' in layers:result.update(millCartEggSweep=True,millCartSweepVersion=1,turtleRollVersion=1)
    if 'cabinet' in layers:result['cabinetColorVersion']=1
    if 'camera' in layers:result['cameraBindingVersion']=1
    if 'ghostbox' in layers:result['ghostReleaseLimitPerTurn']=-1
    if 'syrupbottle' in layers or n==115:result['timedSyrupDischarge']=True
    if 'laser' in layers:result.update(laserPowerBarriers=True,guardianSealVersion442=1,guardianRayDirection452=0 if n==150 else 1)
    if any(a['family']=='violet' and a['hp']==2 for a in actors):result['flowerGrassBeds']=True
    if any(a['family']=='emerald' and a['color']==3 for a in actors):result['emeraldSleeveLayers']=2
    if n==134:
        result['referenceKnightReserveByColumn']=[0,0,0,11,11,10,0,0,0]
        result['referenceKnightReserve']=sum(result['referenceKnightReserveByColumn'])
    # An objective may depend on durable emitters or deferred vault contents.
    supply={}
    for a in actors+[p for v in vaults for p in v['payload']]:
        f=a['family'];k={'cabinet':'rainlight','swordrack':'sword'}.get(f,f)
        supply[k]=supply.get(k,0)+{'swordrack':10,'cabinet':4}.get(f,1)
    for k,count in goals.items():
        if k in ('floor','ghost','volt','lockergem'):continue
        assert supply.get(k,0)+(result.get('referenceKnightReserve',0) if k=='ironseal' else 0)==count,(n,k,count,supply)
    return result,dict(level=n,reference=path,sha256=hashlib.sha256((ROOT/path).read_bytes()).hexdigest(),visibleRegulars=sum(s in 'rgb y'.replace(' ','') for line in grid for s in line),
                       obscuredRegulars=sum(line.count('?') for line in grid),colorGridTopDown=grid)

def main():
    groups={};bank=templates()
    for line in (HERE/'placements.txt').read_text().splitlines():
        if not line or line.startswith('#'):continue
        if line.startswith('['):level=int(line[1:-1]);groups[level]=[]
        else:groups[level].append(line)
    receipts=[]
    for n in range(101,151):
        data,receipt=build(n,groups[n],bank);receipts.append(receipt)
        target=DEST/(data['id']+'.json');write_json(target,data)
        meta=target.with_name(target.name+'.meta')
        if not meta.exists():meta.write_text(re.sub('guid: [0-9a-f]+','guid: '+guid(target),(DEST/'C02_L100.json.meta').read_text()),encoding='utf8')
    catalog=ROOT/'Unity/Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset'
    yaml=catalog.read_text('utf8')
    lines=''.join('  - {fileID: 4900000, guid: '+guid(DEST/f'C03_L{i}.json')+', type: 3}\n' for i in range(101,151))
    if lines not in yaml:
        assert guid(DEST/'C03_L101.json') not in yaml
        catalog.write_text(yaml.replace('  surfaces:\n',lines+'  surfaces:\n',1),encoding='utf8')
    write_json(HERE/'Sources.json',receipts)

if __name__=='__main__':main()
