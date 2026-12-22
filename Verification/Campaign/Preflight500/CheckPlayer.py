"""Inspect the actual signed Unity player, including the scene-to-catalog reference chain.
Run with one argument, the path of the candidate APK. The result is a sibling Checks/Player.json.
"""
import json, hashlib, sys
from pathlib import Path
from collections import defaultdict
from zipfile import ZipFile

REPO = Path(__file__).resolve().parents[3]
GAME = REPO / "Unity/Assets/HeartOfTheRain"
sys.path.insert(0,str(REPO/"Release/RuStore"))
from VerifyStoryArtwork import UnityAsset, read_name, unpack, guid
ROOT = "assets/bin/Data/"

def need(condition, reason):
    if not condition:
        raise ValueError(reason)


def asset_id(path):
    return guid(path.with_name(path.name+".meta"))


def fields(asset, path_id=1):
    stream = asset.object(path_id,114)
    stream.seek(28)
    read_name(stream)
    return stream


def pptr(asset, stream):
    file_id, path_id = unpack(stream,"<iq")
    need(0 < file_id <= len(asset.externals) and path_id > 0, "Invalid external object reference")
    return asset.externals[file_id-1], path_id


def text_asset(archive, path, guid_value, path_id):
    data = UnityAsset(archive,guid_value).object(path_id,49)
    need(read_name(data) == path.stem, f"Unexpected TextAsset title for {path.name}")
    size, = unpack(data,"<I")
    raw = data.read(size)
    need(len(raw)==size and raw==path.read_bytes(),f"Serialized TextAsset payload differs for {path}")
    return hashlib.sha256(raw).hexdigest()


def campaign(archive):
    managers = UnityAsset(archive,"globalgamemanagers")
    classes = {cls:obj_id for obj_id,(cls,_) in managers.objects.items()}
    settings = managers.object(classes[141],141)
    scenes = [read_name(settings) for _ in range(unpack(settings,"<I")[0])]
    expected_scenes = [f"Assets/HeartOfTheRain/App/{name}" for name in
                       ("Launch/Scenes/Launch.unity","FirstStart/Scenes/M65_First_Start.unity")]
    need(scenes==expected_scenes,"Unexpected build scene order")
    for i in range(len(scenes)):
        need(ROOT+f"level{i}" in archive.namelist(),"Scene omitted from APK")
    level = UnityAsset(archive,"level1")
    targets = [asset_id(p) for p in (GAME/"App/PreLevel/PreLevelAssets.asset",
                GAME/"M48/M48GameplayUIAssets.asset",GAME/"M48/M48Chapter01Boards.asset")]
    links = []
    for object_id,(cls,_) in level.objects.items():
        if cls != 114: continue
        f = fields(level,object_id)
        if len(f.getvalue())-f.tell()<24: continue
        f.read(12)
        file_id,path_id=unpack(f,"<iq")
        if 0 < file_id <= len(level.externals) and level.externals[file_id-1]==targets[0]:
            links.append((object_id,path_id))
    need(len(links)==1,"First Start scene does not reference its PreLevel assets exactly once")
    pre = UnityAsset(archive,targets[0])
    f = fields(pre,links[0][1])
    f.read(12)
    ui_guid,ui_id = pptr(pre,f)
    ui = UnityAsset(archive,ui_guid)
    catalog_guid,catalog_id = pptr(ui,fields(ui,ui_id))
    need([ui_guid,catalog_guid]==targets[1:],"PreLevel to gameplay catalog linkage differs")
    catalog=UnityAsset(archive,catalog_guid)
    f=fields(catalog,catalog_id)
    count,=unpack(f,"<I")
    need(count==500,"Missing 500-level catalog")
    rows=[]
    for n in range(1,count+1):
        name=f"C{(n-1)//50+1:02d}_L{n:03d}"
        path=GAME/"M47/Data/Levels"/(name+".json")
        key,obj=pptr(catalog,f)
        need(key==asset_id(path) and json.loads(path.read_bytes())["globalLevel"]==n,"Ordered level mismatch "+name)
        rows.append(dict(level=n,assetGuid=key,sha256=text_asset(archive,path,key,obj)))
    need(len({r["assetGuid"] for r in rows})==500,"Duplicated level in catalog")
    return managers,dict(scenes=scenes,chain=["FirstStart scene","PreLevelAssets","M48GameplayUIAssets",
                      "M48Chapter01Boards"],chainGuids=targets,stageCount=count,levels=rows)


def resources(archive,managers):
    manager_id,=[i for i,(cls,_) in managers.objects.items() if cls==147]
    stream=managers.object(manager_id,147)
    index=defaultdict(list)
    for _ in range(unpack(stream,"<I")[0]):
        name=read_name(stream)
        file_id,obj=unpack(stream,"<iq")
        if 0 < file_id <= len(managers.externals):
            index[name].append((managers.externals[file_id-1],obj))
    root=GAME/"Resources"
    legacy=[]
    for path in sorted(root.glob("HOTR_LegacyLevels*/*.json")):
        key=asset_id(path)
        name=path.relative_to(root).with_suffix("").as_posix().lower()
        ids=[i for g,i in index.get(name,[]) if g==key]
        need(len(ids)==1,f"Missing Continue definition in Resources: {name}")
        legacy.append((name,text_asset(archive,path,key,ids[0])))
    grouped={}
    for chapter in sorted(p.name for p in root.glob("HOTR_Chapter*") if p.is_dir()):
        grouped[chapter]=[]
        for path in sorted((root/chapter).iterdir()):
            if path.suffix==".meta": continue
            expected={".png":{28,213},".shader":{48},".mat":{21}}[path.suffix]
            key=asset_id(path)
            name=path.relative_to(root).with_suffix("").as_posix().lower()
            payload=UnityAsset(archive,key)
            types={payload.objects[i][0] for g,i in index[name] if g==key}
            need(types==expected,f"Missing or incomplete new chapter resource {path.name}: {types}")
            grouped[chapter].append(dict(name=path.name,guid=key,classes=sorted(types)))
    return dict(legacyDefinitions=len(legacy),legacyNamesAndSHA256=hashlib.sha256(json.dumps(legacy).encode()).hexdigest(),
                newObstacleArtwork=grouped)


def main(target):
    with ZipFile(target) as apk:
        bad=apk.testzip()
        need(bad is None, "Damaged zip entry "+str(bad))
        managers, data=campaign(apk)
        data["resources"]=resources(apk, managers)
    with target.open("rb") as f:
        data["apkSHA256"]=hashlib.file_digest(f, "sha256").hexdigest()
    dest=target.parent/"Checks"/"Player.json"
    dest.parent.mkdir(exist_ok=True)
    dest.write_text(json.dumps(data,indent=2)+"\n", encoding="utf-8")
    print("Serialized player verified",data["stageCount"],data["resources"]["legacyDefinitions"],dest)

if __name__=="__main__":
    main(Path(sys.argv[1]).resolve(strict=True))
