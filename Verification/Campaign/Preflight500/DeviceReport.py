"""Verify the receipts and native screenshots from the single-guest tests. No device input."""
import json
from PIL import Image
from Report import P, O, load, require, save_csv

w=P/'Device/Release425/Evidence'
fr=w/'Android'
apk=load(P/'Checks/Build.json')
install=load(P/'LDPlayer/Install.json')
restore=load(P/'LDPlayer/Restored.json')
system=load(P/'LDPlayer/Health.json')
require(install["installedBaseApkSHA256"]==restore["hash"]==apk["sha256"] and install["slot"]==1,'Installed APK')
require(all(install[k] for k in ('firstInstallTimeUnchanged','allProfileHashesMatch','preferencesMatch'))
        and all(restore["matched"].values()),'Restoration')
intro=load(w/"Onboarding.json")
require(intro["stage"]==6 and all(intro[k] for k in ["level1Preview","incorrectMoveBlocked","rocketResume","musicToggle","languageMenu"]),'Onboarding')
art=load(w/'Loading.json')
require(art['currentFaces']<art['priorFaces'] and art['current']<art['prior'],'Loading art')
checks=[]
for f in sorted(fr.glob("*.json")):
    item=load(f)
    require(item['passed'] and item['versionCode']==425 and item['checks'], f)
    for check in item['checks']:
        require(check["passed"],f)
        checks.append(dict(suite=f.stem,check=check["check"],result="Passed"))
require(len({r['suite'] for r in checks})==15,'Menu coverage')
save_csv('DeviceChecks.csv',checks)
for n in (10,11):
    item=load(w/f'Chapter{n}.json')
    require(item['chapterChest']==n-1 and item['completed']==(n-1)*50 and item['noNewAttempt'] and
        item['confirmed'] and item['credit']==1000 and item['extraPerStarter']==item['extraPerTool']==3,n)
    require((n==11)==(item['interruptedAndRecoveredChest'] and item['frontierNotice']),n)
screens=list(w.rglob("*.webp"))
for f in screens:
    with Image.open(f) as im:
        require(im.size==(900,1600),f)
        im.load()
replay=[]
for n in (12,17,22,29,31,251,500):
    item=load(w/f'Gameplay/L{n:03d}/Result.json')
    require(item['status']=='Passed' and item['installedAPK']==apk['sha256'] and item['emulatorSlot']==1,n)
    obs={x['name']:x for x in item["observations"]}
    turns=item["inputs"]
    record=dict(level=n,commandCountAfterGuidance=len(turns),powerPairCounts=item["predictedPairCounts"])
    if n in [12,17,22,29]:
        free=item["freeLesson"]
        require(free["startingInventory"]==free["afterInventory"]==[0]*4 and
            len(turns)==1 and turns[0]["moveCounterRead"]==free['moveCounter']-1,n)
        record.update(freeLesson=free["tool"],counterAfterLesson=free["moveCounter"],counterAfterSwap=turns[0]['moveCounterRead'])
    if n==31:
        end=obs["VerifiedAfterReturn"]
        require(end['completed']==31 and end['coins']==obs["Initial"]["coins"]+50 and end['lives']==5,n)
        record.update(result="Won",movesRemaining=turns[-1]['expectedMoves'])
    if n==251:
        for name in ('ToolsSpent','BeforeBackground','ExitCancelled','Lost'):
            require(obs[name]['tools']==obs[name]['starting']==[2]*4,name)
        require(obs["ExitCancelled"]['lives']==5 and obs["Lost"]['lives']==4 and obs['Lost']['completed']==250,n)
        record.update(result="Intentional quit after resume and cancelled exit")
    if n==500:
        final=obs["RecheckedEnd"]
        require(len(turns)==18 and item["boardCoins"]+50==obs["Win"]["coins"]-obs["Initial"]["coins"],n)
        require(obs["Win"]["pendingChapterOpening"]==11 and final["pendingChapterOpening"]==0 and
                final['coins']==obs["Chest"]["coins"]==obs["Win"]["coins"]+1000 and
                final['tools']==final["starting"]==[3]*4 and len(final['attempts'])==1 and final["completed"]==500,n)
        record.update(result="Won",boardCoins=item['boardCoins'],chest=1000,firstClear=50,attemptsAfterNotice=1)
    replay.append(record)
summary=dict(apkSHA256=apk["sha256"],versionCode=425,android=14,guestSlot=1,screen="900 x 1600",captures=len(screens),
    firstInstallTimePreserved=True,checkedProfiles=restore["profileFiles"],restored=True,
    menusAndLocalCurrencyChecks=len(checks),menuSections=15,systemEvents=system["systemEvents"],
    loadingFaceError=art["currentFaces"],previousFaceError=art["priorFaces"],practice=intro["lessons"],
    isolatedAndroidSamples=replay)
(O/'AndroidResults.json').write_text(json.dumps(summary,indent=2)+"\n",encoding='utf-8')
print("Verified",len(checks),"checks,",len(screens),"device frames and",len(replay),"sampled levels")
