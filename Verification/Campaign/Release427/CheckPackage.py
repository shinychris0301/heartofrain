"""Verify the actual release APK, its ordered level catalog and the managed build inputs."""
from pathlib import Path
import hashlib, json, sys, zipfile

out = Path(__file__).resolve().parent
repo = out.parents[2]
sys.path.insert(0,str(out.parent/'Preflight500'))
import CheckPlayer

def load(file):
    return json.loads(file.read_bytes())
def sha(file):
    with file.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def require(ok, label):
    if not ok:
        raise ValueError(label)
def check():
    build=load(out/'Build.json')
    require((build['version'],build['versionCode'])==('0.9.238',427),'Unexpected build')
    apk=repo/'Release/RuStore/Builds'/f"GoldenHeart_{build['version']}_{build['versionCode']}.apk"
    content=load(out/'Content.json')
    workspace=Path(content['run'])
    staged=load(workspace/'Inputs.json')
    require(build['package']=='com.heartoftherain.game' and build['arm64'] and build['aligned16KB']
            and not build['debuggable'] and not build['errors'] and content['zipCRC'],'Release properties')
    require(build['certificate']=='7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d','Update certificate')
    require(sha(apk)==build['sha256'] and apk.stat().st_size==build['bytes'],'APK changed')
    story=load(out/'StoryArtwork.json')
    require(story['apkSHA256']==build['sha256'] and len(story['chapters'])==11,'Artwork proof')
    for key in ('M47/Runtime/PlaybackPreparationJob79.cs','M48/Runtime/ChapterNineObstacleRules.cs','App/Profile/Runtime/DailyGiftPage.cs'):
        path='HeartOfTheRain/'+key
        require(staged[path]==sha(repo/'Unity/Assets'/path),key)
    previous = load(Path(load(out.parent/'Release426/Content.json')['run'])/'Inputs.json')
    changed = sorted(k for k in set(staged)|set(previous) if staged.get(k)!=previous.get(k))
    require(changed==['HeartOfTheRain/App/Profile/Runtime/DailyGiftPage.cs'], 'Unexpected changed release inputs')
    require(content['wrapperSHA256']==sha(repo/'Release/RuStore/BuildCampaignUpdate.py'),'Wrapper changed')
    require(content['versionSettingsSHA256']==sha(repo/'Unity/ProjectSettings/ProjectSettings.asset'),'Settings changed')
    require(build['warnings']==0 and content['sourceLevels']==500, 'Build flags')
    (out/'StagedChanges.json').write_text(json.dumps(dict(old=426,current=427,inputCount=len(staged),changed=changed),indent=2)+'\n',encoding='utf-8')
    with zipfile.ZipFile(apk) as ar:
        require(ar.testzip() is None,'Archive CRC')
        require(len(ar.namelist())==len(set(ar.namelist())),'Duplicate ZIP member')
        managers, data=CheckPlayer.campaign(ar)
        data['resources']=CheckPlayer.resources(ar,managers)
    require(data['stageCount']==500,'Catalog length')
    data['apkSHA256']=build['sha256']
    (out/'Player.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf-8')
    print('Verified',data['stageCount'],'levels,',data['resources']['legacyDefinitions'],'legacy records,',len(story['chapters']),'images')
if __name__=='__main__':
    check()
