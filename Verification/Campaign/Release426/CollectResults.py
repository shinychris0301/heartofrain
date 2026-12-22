"""Build the campaign evidence tables, checking Android, QA, Unity receipts and rewards together.
Run in the project virtual environment with the path to the build's test workspace.
"""
from pathlib import Path
from collections import Counter
import csv, hashlib, json, statistics, re, sys, shutil
import numpy as np
from PIL import Image

out=Path(__file__).resolve().parent
repo=out.parents[2]
work=Path(sys.argv[1]).resolve()
screens=work/'ScreenRun'
android=work/'ModelAndroid'
qa=work/'ModelQA'
definitions=repo/'Unity/Assets/HeartOfTheRain/M47/Data/Levels'
def check(result, detail):
    if not result:
        raise ValueError(detail)
def load(p):
    return json.loads(p.read_bytes())
def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def save(name, value):
    (out/name).write_text(json.dumps(value,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
def table(name, rows):
    with (out/name).open('w',encoding='utf-8-sig',newline='') as f:
        csvout=csv.DictWriter(f,fieldnames=list(rows[0]))
        csvout.writeheader()
        csvout.writerows(rows)

def trials(n, definition, assembly, extra=False):
    first,count=(30,100) if extra else (0,30)
    record=load(work/f'Difficulty/Trials-{first}-{count}/Level{n}.json')
    check(record['runtime']==assembly and record['definition']==definition and record['level']==n, f'L{n} source')
    tests=record['trials']
    check(len(tests)==count*2 and {(x['sample'],x['combo']) for x in tests}=={
        (i,j) for i in range(first,first+count) for j in (True,False)},f'L{n} trials')
    check(all(x['error'] is None and x['status'] in ['Out of moves','Won'] for x in tests), f'L{n} exception or bad status')
    return tests

def rating(n,w):
    if n==500:
        return 'Reward'
    return next(label for limit,label in [(5,'Very hard'),(14,'Hard'),(29,'Challenging'),
                                          (44,'Moderate'),(60,'Accessible')] if w<=limit)

def model():
    data=load(android/'Sequential/Clears.json')
    control=load(qa/'Sequential/Clears.json')
    for key in ('routeHash','inputs','pairs','frontier','last','summary'):
        check(control[key]==data[key], 'Assembly outputs differ for '+key)
    for path in ['CheckPlayback/Phases.json','CheckPlayback/Issues.json','ContactAudit/Contacts.json','Updated/Survey.zip']:
        check(sha(android/path)==sha(qa/path),path)
    for path in ['Row455/Row455.json','Payload/Payload.json','SheetProbe/SheetProbe.json']:
        a=load(android/path)
        b=load(qa/path)
        check(a.pop('assemblySha256')==data['runtime'] and b.pop('assemblySha256')==control['runtime'] and a==b,path)
        check(a['levelSha256']==data['summary'][454]['definition'],path)
    check(data['runtime']==sha(work/'ReleaseGame/Library/Bee/PlayerScriptAssemblies/Assembly-CSharp.dll'),'Android assembly')
    check(control['runtime']==sha(work/'Difficulty/Assembly-CSharp.dll'),'QA assembly')
    check(data['routeHash']==sha(android/'Sequential/VerifiedRoutes.zip'),'Inputs changed')
    check(data['frontier']==len(data['summary'])==500,'Wrong level count')
    payload=load(android/'Payload/Payload.json')
    check(all(s['after']==0 and s['removed']==10 and s['sleeveDamage']==0 and s['released'] for s in payload['samples']),'Seeker delivery')
    check([s['settled'] for s in payload['winChecks']]==[3,1,0],'Pair and match controls')
    sheet=load(android/'SheetProbe/SheetProbe.json')
    check(sheet['blocked']==50 and len(sheet['controls'])==18 and all(x['accepted'] for x in sheet['controls']),'Covered cell gesture')
    for p in (qa,android):
        check(load(p/'Updated/Summary.json')['levels']==500,'Seeker coverage')
    phases=load(android/'CheckPlayback/Phases.json')
    results=load(android/'Results.json')
    check(results['assembly']==data['runtime'] and results['phaseErrors']==0,'Assembly identity')
    check(load(android/'CheckPlayback/Issues.json')==[],'Animation mismatch')
    stats, counts, totals, families, failure= [], Counter(), Counter(), Counter(), Counter()
    last='start'
    for n,r in enumerate(data['summary'],1):
        path=android/f'Sequential/Chain/Win{n:03}.json'
        row=load(path)
        level=definitions/f'C{(n-1)//50+1:02}_L{n:03}.json'
        spec=load(level)
        check(row['result']==r and r['previous']==last and r['status']=='Won' and r['level']==n and r['definition']==sha(level),f'L{n} win chain')
        last=sha(path)
        phase=phases[n-1]
        check(phase['level']==n and phase['raw']==sum(m['steps'] for m in row['actions']) and
              phase['worker']==phase['phases'] and phase['cart']==phase['workerCart'],f'L{n} playback')
        samples=trials(n,r['definition'],control['runtime'])
        wins=sum(x['status']=='Won' for x in samples)
        additional=trials(n,r['definition'],control['runtime'],True) if wins==0 else []
        extra=sum(x['status']=='Won' for x in additional)
        misses=Counter(k for t in samples+additional if t['status']!='Won' for k,v in t['objectives'].items() if v>0)
        common,num=misses.most_common(1)[0] if misses else ('',0)
        if wins==0 and extra==0:
            failure[common]+=1
        counts.update(r['hits'].keys())
        totals.update(r['hits'])
        types=sorted(set(x['family'] for x in spec.get('obstacles',[])))
        families.update(types)
        tape=load(work/f'Inputs500/Level{n:03}.json')
        check(r['budget']==tape['budget']==spec['movesProposal'] and r['remaining']==tape['remaining'] and r['charged']+r['remaining']==r['budget'],n)
        check(all(x['sample']<30 for x in samples),n)
        stats.append(dict(level=n,chapter=(n-1)//50+1,rating=rating(n,wins) if wins else ('Extra wins' if extra else 'Priority review'),goals=', '.join(f'{k} {v}' for k,v in r['goals'].items()),
            obstacles=', '.join(types+(['blueprint'] if spec.get('blueprints') else [])),budget=r['budget'],charged=r['charged'],
            remaining=r['remaining'],combos=r['combos'],route=tape['source'],gestures=r['inputs'],phases=phase['phases'],
            winsOf60=wins,objectiveWins=sum(x['status']=='Won' and not x['combo'] for x in samples),
            comboWins=sum(x['status']=='Won' and x['combo'] for x in samples),extraTrials=len(additional),extraWins=extra,
            commonUnfinished=common,lossesWithGoal=num,allLosses=len(samples)+len(additional)-wins-extra,
            samplePairs=sum(len(x['pairs']) for x in samples),extraPairs=sum(len(x['pairs']) for x in additional),
            sampleMoves=sum(len(x['inputs']) for x in samples),extraMoves=sum(len(x['inputs']) for x in additional),
            status=r['status']))
    check(last==data['last'] and sum(v for k,v in totals.items() if k.startswith('pair/'))==data['pairs'],'Terminal digest')
    events=[]
    for family,stages in sorted(families.items()):
        key={'millcart':'step/cartTravel','coop':'step/coopShift'}.get(family,'damage/'+family)
        check(counts[key]>0,'Missing gameplay event '+family)
        events.append(dict(family=family,openingLevels=stages,event=key,eventLevels=counts[key],totalEvents=totals[key]))
    stats0=[s['level'] for s in stats if not s['winsOf60'] and not s['extraWins']]
    results.update(qaAssembly=control['runtime'],verifiedChain=last,openingFamilies=len(events),
        strategyTrials=60*len(stats),additionalTrials=sum(s['extraTrials'] for s in stats),
        basicWins=sum(s['winsOf60'] for s in stats),winsExtra=sum(s['extraWins'] for s in stats),
        trialMoves=sum(s['sampleMoves']+s['extraMoves'] for s in stats),trialPairs=sum(s['samplePairs']+s['extraPairs'] for s in stats),
        zeroIn60=sum(not s['winsOf60'] for s in stats),veryHard=sum(0<s['winsOf60']<=5 for s in stats),
        zeroIn260=stats0,mostFrequentOutstanding=dict(failure),lookahead=sum(s['route']=='search' for s in stats))
    print('Model',results['levels'],'wins,',len(events),'families,',len(stats0),'priorities')
    return data,stats,events,results

def validate_screen(data,stats,results):
    saved=load(screens/'TestProfile/profile.json')
    check(hashlib.sha256(saved['payload'].encode()).hexdigest()==saved['sha256'],'Save checksum')
    p=json.loads(saved['payload'])
    final=load(screens/'Final.json')
    check(len(p['attempts'])==p['completed']==p['currentLevel']==p['stars']==500 and
          final['level']==final['completed']==500 and final['status']=='PASS' and p['coins']==final['coins'],'Final state')
    chestkeys={r['key'] for r in p['rewards'] if r['chapterChestConfirmed']}
    check(len(p['rewards'])==10 and chestkeys=={f'chapter-completion/{i}' for i in range(1,11)},'Chests')
    logs='\n'.join(f.read_text(encoding='utf-8',errors='replace') for f in sorted(work.glob('Gameplay-*.log')))
    retries,opened,resumes=[],0,[]
    for event,n in re.findall(r'^P500_(OPEN|WON) (\d+) ',logs,re.M):
        n=int(n)
        if event=='OPEN':
            check(n==opened+1 or n==opened, 'Out-of-order start')
            if n==opened:
                retries.append(n)
            opened=n
        else:
            check(n==opened,'Out-of-order end')
    check([int(n) for n in re.findall(r'^P500_WON (\d+) ',logs,re.M)]==list(range(1,501)) and
          'P500_ALL_CLEAR' in logs,'Missing or repeated wins')
    check(len(re.findall('^TimeoutException:',logs,re.M))==len(retries),'Review interrupted passes')
    resumes=list(map(int,re.findall(r'^QA_RESUME L(\d+)',logs,re.M)))
    check(not re.search(r'^(?!TimeoutException:)(\w+Exception:|.*?: error CS\d+|Assertion failed|Fatal error|Crash!!!)',logs,re.M),
          'Unexpected Unity exception')
    frames=[]
    for i,(r,a,s) in enumerate(zip(data['summary'],p['attempts'],stats),1):
        recap=load(screens/f'Receipts/L{i:03}.json')
        check(i==r['level']==a['level']==a['completedAfter']==a['completedBefore']+1==recap['level']==recap['completed'] and
              a['state']==recap['status']=='Won' and a['firstClear'] and not any(a['selected']) and
              not a['toolCommands'] and not a['continuation']['count'] and not a['continuation']['receipts'],f'L{i} settlement')
        check(a['awardedStars']==1 and a['awardedCoins']==50+r['reward'] and a['livesAfter']==5 and
              a['seed']==r['seed']==recap['seed'] and a['config']==r['definition'],f'L{i} rewards')
        check(all(recap[k]==r[k] for k in ('inputs','terminal','remaining','charged')) and
              recap['settled']==r['inputs'] and recap['steps']==s['phases'] and recap['pairs']==r['combos'],f'L{i} playback')
        pic=screens/f'Openings/L{i:03}.png'
        with Image.open(pic) as im:
            check(im.size==(720,1600),'Frame size')
            pixels=np.asarray(im)
            view=pixels[400:1220,:,:3]
            pink=np.count_nonzero((view[:,:,0]>248)&(view[:,:,2]>248)&(view[:,:,1]<7))
            check(view.std()>10 and pink<1500, f'Suspicious frame {i}')
        frames.append(sha(pic))
        s.update(guided=recap['guided'],screenSteps=recap['steps'],screenSettled=recap['settled'],openingSHA256=frames[-1])
    check(len(frames)==500,'Screen count')
    lessons=[i for i in range(1,501) if (screens/f'Guide{i:03}.png').is_file()]
    check(lessons==[12,17,22,29],'Free booster guide captures')
    for n in lessons:
        r=stats[n-1]
        check(r['gestures']==r['charged']+1 and r['guided']>0,n)
    results.update(screenWins=500,screenPhases=sum(r['screenSteps'] for r in stats),guides=lessons,
        guidedInputs=sum(r['guided'] for r in stats),guidedLevels=sum(r['guided']>0 for r in stats),confirmedChests=len(chestkeys),
        retriedOpenings=retries,resumedMenus=resumes,openingFrames=len(frames),distinctFrames=len(set(frames)),finalCoins=p['coins'],finalStars=p['stars'])

def publish():
    data,stats,events,results=model()
    build=load(out/'Build.json')
    apk=load(out/'Player.json')
    check(build['sha256']==apk['apkSHA256'] and len(apk['levels'])==500 and all(
        a['level']==b['level'] and a['sha256']==b['definition'] for a,b in zip(apk['levels'],data['summary'])),'APK catalog')
    validate_screen(data,stats,results)
    results.update(package=build['package'],version=build['version'],versionCode=build['versionCode'],apkSHA256=build['sha256'])
    for filename in ['Install.json','Smoke.json']:
        device=load(work/'Device'/filename)
        check(device['apkSHA256']==build['sha256'],filename)
        save(filename,device)
    chapters=[]
    for c in range(1,11):
        sub=stats[50*(c-1):50*c]
        chapters.append(dict(chapter=c,cleared=len(sub),testedMoves=sum(r['gestures'] for r in sub),
            pairs=sum(r['combos'] for r in sub),winsOf3000=sum(r['winsOf60'] for r in sub),
            zeroOf60=sum(not r['winsOf60'] for r in sub),zeroOf260=sum(r['level'] in results['zeroIn260'] for r in sub)))
    table('Levels.csv',stats)
    table('Priorities.csv',[r for r in stats if r['level'] in results['zeroIn260']])
    table('Families.csv',events)
    table('Chapters.csv',chapters)
    save('Campaign.json',results)
    shutil.copyfile(android/'Sequential/VerifiedRoutes.zip',out/'VerifiedRoutes.zip')
    save('VerifiedSummary.json',dict(sha256=data['routeHash'],levels=500,inputs=data['inputs'],pairs=data['pairs']))
    for path in ['Row455/Row455.json','Payload/Payload.json','SheetProbe/SheetProbe.json','Updated/Summary.json']:
        shutil.copyfile(android/path,out/('Seeker.json' if 'Updated' in path else Path(path).name))
    review=dict(levels=stats,summary=results,screens=screens.as_uri())
    (out/'review-data.js').write_text('const campaign='+json.dumps(review,ensure_ascii=True,separators=(',',':'))+';\n',encoding='utf-8')
    print('Checks passed',results['version'],results['screenWins'],results['confirmedChests'])
if __name__=='__main__':
    publish()
