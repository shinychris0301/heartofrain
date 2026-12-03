"""Verify Unity's serialized assets in the signed APK, independently of the build receipt."""
import hashlib
import json
from pathlib import Path
import re
import struct
import sys
from zipfile import ZipFile

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
GAME=ROOT/"Unity/Assets/HeartOfTheRain"
sys.path.insert(0,str(ROOT/"Release/RuStore"))
from BuildCampaignUpdate import campaign_inputs


def guid(file):
    return re.search(rb"(?m)^guid: ([a-f0-9]{32})",Path(str(file)+".meta").read_bytes())[1].decode()


def audio_bindings(archive,ui):
    settings=GAME/"App/Settings/GameplaySettingsAssets.asset"
    celebration=GAME/"App/Celebrations/Resources/M68_RuntimeAssets.asset"
    clips={guid(p):p for ext in ("*.wav","*.mp3","*.ogg","*.aiff") for p in GAME.rglob(ext)}
    result=[]
    for asset in (ui,settings,celebration):
        data=asset.read_text(encoding="utf-8-sig")
        pattern=(r"- id: ([^\n]+)\n\s+clip: \{fileID: 8300000, guid: ([a-f0-9]{32})" if asset==ui else
                 r"(?m)^  (\w+): \{fileID: 8300000, guid: ([a-f0-9]{32})")
        for label,asset_id in re.findall(pattern,data):
            path=clips[asset_id]
            name="assets/bin/Data/"+asset_id
            header=archive.read(name);samples=archive.read(name+".resource")
            assert path.stem.encode() in header and (asset_id+".resource").encode() in header
            assert samples.startswith(b"FSB5") and len(samples)>256
            result.append(dict(binding=label,source=path.relative_to(ROOT).as_posix(),assetGUID=asset_id,
                               sampleBytes=len(samples),sampleSHA256=hashlib.sha256(samples).hexdigest()))
    assert len(result)==41 and len({r["binding"] for r in result})==41
    return result


def verify(report=HERE, expected_levels=100):
    build=json.loads((report/"Build.json").read_bytes())
    apk=ROOT/f"Release/RuStore/Builds/GoldenHeart_{build['version']}_{build['versionCode']}.apk"
    with apk.open("rb") as reader:
        assert hashlib.file_digest(reader,"sha256").hexdigest()==build["sha256"]
    rows=[]
    sprites=[]
    ui=GAME/"M48/M48GameplayUIAssets.asset"
    entry=GAME/"App/PreLevel/PreLevelAssets.asset"
    boards=GAME/"M48/M48Chapter01Boards.asset"
    assert guid(ui) in entry.read_text(encoding="utf-8-sig") and guid(boards) in ui.read_text(encoding="utf-8-sig")
    catalog=re.search(r"(?m)^  levels:\s*\n((?:  - .+\n)+)",boards.read_text(encoding="utf-8-sig"))[1]
    ids=re.findall(r"guid: ([a-f0-9]{32})",catalog)
    assert len(ids)==len(set(ids))==expected_levels
    with ZipFile(apk) as archive:
        assert archive.testzip() is None
        for asset in (ui,entry,boards):
            assert "assets/bin/Data/"+guid(asset) in archive.namelist()
        packaged_catalog=archive.read("assets/bin/Data/"+guid(boards))
        offsets=[packaged_catalog.index(asset_id.encode()) for asset_id in ids]
        assert offsets==sorted(offsets)
        audio=audio_bindings(archive,ui)
        for file in campaign_inputs():
            if file.suffix.lower()!=".png" or "Resources" not in file.parts:continue
            asset_id=guid(file)
            data=archive.read("assets/bin/Data/"+asset_id)
            assert file.stem.encode("utf8") in data,file
            sprites.append(dict(path=file.relative_to(ROOT).as_posix(),assetGUID=asset_id,
                                sourceSHA256=hashlib.sha256(file.read_bytes()).hexdigest(),
                                packagedAssetSHA256=hashlib.sha256(data).hexdigest()))
        for i,asset_id in enumerate(ids,1):
            item=GAME/f"M47/Data/Levels/C{(i-1)//50+1:02d}_L{i:03d}.json"
            assert guid(item)==asset_id
            source=item.read_bytes().removeprefix(b"\xef\xbb\xbf")
            data=archive.read("assets/bin/Data/"+asset_id)
            assert struct.pack("<I",len(source))+source in data,i
            d=json.loads(source)
            assert d["globalLevel"]==i and d["id"]==item.stem
            rows.append(dict(level=i,assetGUID=asset_id,sha256=hashlib.sha256(source).hexdigest(),
                             columns=d["columns"],rows=d["rows"],cells=len(d["activeCells"]),moves=d["movesProposal"]))
        metadata=archive.read("assets/bin/Data/Managed/Metadata/global-metadata.dat")
        assert b"DirectShopCheckoutHost132" in metadata and b"BeginMatchLesson" in metadata
        assert all(k not in metadata for k in (b"CampaignAssetProbe",b"DeviceRoutes",b"HOTR_INTERNAL_LEVEL_PREVIEW264"))
        if expected_levels>=150:
            assert b"HitChapterThree" in metadata
            assert len([s for s in sprites if "/HOTR_ChapterThreeObstacles/" in s["path"]])==8
            assert not any("matchvillains" in name.lower() for name in archive.namelist())
            locale=(GAME/"App/Localization/Runtime/LocaleCatalog.cs").read_text(encoding="utf8")
            for number in (101,121,141,145):
                definition=json.loads((GAME/f"M47/Data/Levels/C03_L{number}.json").read_bytes())
                for key in ("introductionTitle","introductionInstruction"):
                    match=re.search(r'^\{"'+re.escape(definition[key])+r'",new\[\]\{(.*?)\}\},',locale,re.M)
                    assert match,definition[key]
                    translations=json.loads("["+match[1]+"]")
                    assert len(translations)==5 and all(text and "?" not in text and text.encode("utf8") in metadata for text in translations),definition[key]
        sdk=[b"Lru/rustore/sdk/pay/RuStorePayClient;",b"Lcom/yandex/mobile/ads/rewarded/RewardedAdLoader;",b"Lcom/yandex/mobile/ads/interstitial/InterstitialAdLoader;"]
        for path in archive.namelist():
            if re.fullmatch(r"classes\d*\.dex",path):
                code=archive.read(path)
                sdk=[k for k in sdk if k not in code]
        assert not sdk
    (report/"PackagedLevels.json").write_text(json.dumps(dict(status="PASS",apkSHA256=build["sha256"],
        bindings=[guid(entry),guid(ui),guid(boards)],ruStorePay=True,yandexAds=True,levels=rows),indent=2)+"\n",encoding="utf8")
    (report/"PackagedArtwork.json").write_text(json.dumps(dict(apkSHA256=build["sha256"],resources=sprites),indent=2)+"\n",encoding="utf8")
    (report/"PackagedAudio.json").write_text(json.dumps(dict(apkSHA256=build["sha256"],bindings=audio),indent=2)+"\n",encoding="utf8")
    print(f"Verified all {expected_levels} bound TextAssets, {len(sprites)} imported texture resources, {len(audio)} audio bindings, production SDKs and archive integrity")


if __name__=="__main__":
    import argparse
    parser=argparse.ArgumentParser()
    parser.add_argument("--report",type=Path,default=HERE)
    parser.add_argument("--levels",type=int,default=100)
    args=parser.parse_args()
    verify(args.report,args.levels)
