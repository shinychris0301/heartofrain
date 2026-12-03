"""Independently inspect the signed APK and the three public release-information links."""
import hashlib
import json
import os
from pathlib import Path
import re
import struct
import subprocess
import sys
from urllib.request import urlopen
from zipfile import ZIP_STORED, ZipFile

CODE = int(os.environ.get("HOTR_CAMPAIGN_QA_BUILD", "371"))
HERE = Path(__file__).resolve().parent.with_name(f"Release{CODE}")
ROOT = HERE.parents[2]
sys.path.insert(0,str(ROOT/"Release/RuStore"))
import BuildCampaignUpdate as builder


def check_local():
    build=json.loads((HERE/"Build.json").read_bytes())
    assert build["versionCode"]==CODE
    apk=ROOT/f"Release/RuStore/Builds/GoldenHeart_{build['version']}_{build['versionCode']}.apk"
    assert builder.sha(apk)==build["sha256"]
    previous=json.loads((ROOT/"Verification/Campaign/ChapterTwoFinale/Build.json").read_bytes())
    assert build["certificate"]==previous["certificate"] and build["versionCode"]>previous["versionCode"]
    env=os.environ.copy()
    env["JAVA_HOME"]=str(builder.KIT/"OpenJDK")
    env["JAVA_TOOL_OPTIONS"]=f"-Duser.home=E:/HOTR_BuildTemp/CampaignRelease{CODE}/JavaHome"
    sdk=builder.KIT/"SDK/build-tools/36.0.0"
    def result(tool,*args):
        return subprocess.check_output([str(sdk/tool),*map(str,args)],env=env,stderr=subprocess.STDOUT).decode("utf8",errors="replace")
    badge=result("aapt.exe","dump","badging",apk)
    name=re.search(r"(?m)^application-label:'(.+?)'\r?$",badge)[1]
    assert name=="Золотое сердце: Легенда Мурома"
    assert "targetSdkVersion:'36'" in badge and "sdkVersion:'26'" in badge
    assert "application-debuggable" not in badge and "native-code: 'arm64-v8a'" in badge
    cert=result("apksigner.bat","verify","--verbose","--print-certs",apk)
    assert build["certificate"] in cert and "Verified using v2 scheme (APK Signature Scheme v2): true" in cert
    result("zipalign.exe","-c","-P","16","4",apk)
    def permissions(package):
        return set(re.findall(r"uses-permission(?:-sdk-\d+)?: name='([^']+)'",result("aapt.exe","dump","permissions",package)))
    old=ROOT/"Release/RuStore/Builds/GoldenHeart_0.9.171_360.apk"
    old_permissions=permissions(old)
    new_permissions=permissions(apk)
    assert new_permissions==old_permissions,(new_permissions-old_permissions,old_permissions-new_permissions)
    libraries=[]
    with ZipFile(apk) as archive,apk.open("rb") as stream:
        for info in archive.infolist():
            if not info.filename.startswith("lib/") or not info.filename.endswith(".so"):
                continue
            stream.seek(info.header_offset+26)
            name_len,extra_len=struct.unpack("<HH",stream.read(4))
            offset=info.header_offset+30+name_len+extra_len
            assert info.compress_type!=ZIP_STORED or offset%16384==0,info.filename
            with archive.open(info) as so:
                elf=so.read(64)
                assert elf[:6]==b"\x7fELF\x02\x01",info.filename
                phoff=struct.unpack_from("<Q",elf,32)[0]
                size,count=struct.unpack_from("<HH",elf,54)
                so.seek(phoff)
                segments=[so.read(size) for _ in range(count)]
                loads=[struct.unpack_from("<Q",s,48)[0] for s in segments if struct.unpack_from("<I",s)[0]==1]
            assert loads and all(a>=16384 for a in loads),(info.filename,loads)
            libraries.append(dict(name=info.filename,loadSegmentAlignments=loads))
    assert libraries
    return dict(version=build["version"],code=build["versionCode"],apkSHA256=build["sha256"],label=name,
                labelLength=len(name),package=build["package"],certificate=build["certificate"],minSDK=26,targetSDK=36,
                apkSignatureV2=True,debuggable=False,permissions=sorted(new_permissions),
                samePermissionsAs360=True,arm64Libraries=libraries)


def public_pages():
    expected=json.loads((ROOT/"Release/PolicyLaunch20261122/public/pages.sha256.json").read_bytes())
    pages={}
    for filename,digest in expected.items():
        url="https://api.novamind-it.ru/"+Path(filename).stem
        with urlopen(url,timeout=20) as response:
            observed=hashlib.sha256(response.read()).hexdigest()
            assert response.status==200 and observed==digest,(url,response.status,observed)
            pages[url]=dict(status=response.status,sha256=observed)
    return pages


if __name__=="__main__":
    if sys.argv[1:] == ["--public"]:
        builder.write(HERE/"PublicPages.json",public_pages())
    else:
        builder.write(HERE/"Package.json",check_local())
