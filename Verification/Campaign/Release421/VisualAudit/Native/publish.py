"""Rebuild the portable Unity UI review from its raw fixture output and the signed build's input manifest."""

import argparse
import hashlib
import html
import json
import re
import zipfile
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
EDITOR = "Assets/HeartOfTheRain/Verification/Editor/"
SUITES = [
    ("Tools","A","Tool purchase dialogs","BoosterPurchaseModalPlayVerification","PlayMode.txt",
     ["Hammer_ru_393x852","Ram_fr_320x568","Atlas_ru_320x568"]),
    ("RewardedContinue","B","Out of moves and rewarded continuation","NoMovesPlayReview","NativePlay.json",
     ["Connected_Notice_EN","Connected_Offer_EN","Rewarded_Offer_RU","Rewarded_Resumed"]),
    ("ShopVideo","B","Shop video states and wallet reward","RewardedAdsUi85Verification","Native/RewardedAdsUi85.json",
     ["Loading_Russian_320x480","Unavailable_Russian_393x852","Ready_Russian_768x1024","Rewarded_coin_reveal","Rewarded_coin_increment_reduced_motion"]),
    ("Wheel","A","Prize Wheel segments, awards and coin shortage","PrizeWheelPlayVerification","PlayMode.txt",
     ["FreeStandardDial","PaidStandardDial","Award-Free-3-Rocket","Award-Paid-7-Bomb","Award-Paid-6-Ram","Award-Free-8-RainbowOrb","InsufficientCoinsRussian"]),
    ("Lives","A","Home lives, refill, loss and reduced motion","HomeLivesR1Review","Native_Review.json",
     ["View_ru_3_320x568","Zero_Lives_Refill_Flow","Confirmed_Loss","Confirmed_Refill","Reduced_Motion"]),
    ("Navigation","C","Bottom navigation","Navigation108Verification","Navigation108.json",
     ["Navigation160_ru_360_tab0","Navigation160_ru_393_tab2","Navigation160_ru_768_tab4"]),
    ("Responsive","C","Home layout and inset geometry","Display88Verification","Report.json",
     ["Home_actual_native_editor"]),
    ("Goals","C","Campaign goal previews","CampaignGoalPreviewVerification","PreviewGoals.json",
     ["L161-Preview","L201-Preview","L251-Preview","L261-Preview","L300-Preview"]),
]


def load(path):
    return json.loads(path.read_bytes())


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--raw",type=Path,default=Path("E:/HOTR_BuildTemp/Release421/UIPageReview"))
    parser.add_argument("--stages",type=Path,default=Path("E:/HOTR_BuildTemp/CampaignPlayerPass300"))
    parser.add_argument("--inputs",type=Path,default=Path("E:/HOTR_BuildTemp/IntegratedCampaign361/Build-xc841_d0/Inputs.json"))
    args=parser.parse_args()
    release=HERE.parents[1]
    package=load(release/"PackageAudit.json")
    assert digest(args.inputs)==package["inputsSHA256"]
    inputs=load(args.inputs)
    runtime={k:v for k,v in inputs.items() if k.endswith(".cs") and "Editor" not in Path(k).parts}
    assert len(runtime)==package["stagedRuntimeFilesCompared"]
    results={"engine":"2022.3.62f3","build":421,"signedAndroidAPK":package["apkSHA256"],
             "packageInputSHA256":digest(args.inputs),"matchingRuntimeFilesPerEditor":len(runtime),"suites":[]}
    for stage in "ABC":
        assets=args.stages/f"GPU{stage}"/"Assets"
        assert all(digest(assets/path)==sha for path,sha in runtime.items())
    screens=HERE/"Screens"
    screens.mkdir(exist_ok=True)
    sections=[]
    receipts=HERE/"UnityReceipts.zip"
    with zipfile.ZipFile(receipts,"w",zipfile.ZIP_DEFLATED) as archive:
        exit_codes=load(args.raw/"ProcessExitCodes.json")
        archive.write(args.raw/"ProcessExitCodes.json","ProcessExitCodes.json")
        for key,stage,title,fixture,mainfile,selected in SUITES:
            folder=args.raw/key
            supplied=folder/mainfile
            log=folder/"Unity.log"
            assert exit_codes[key]==0 and fixture in log.read_text(encoding="utf-8",errors="replace"),key
            if supplied.suffix==".txt":
                checks=int(re.search(r"PASS: (\d+) live Unity checks",supplied.read_text(encoding="utf-8")).group(1))
                summary={"checks":checks,"status":"PASS"}
            else:
                body=load(supplied)
                assert key=="Goals" and body["levels"]==300 or body.get("status","").startswith("PASS"),key
                assert not body.get("error") and not body.get("errors") and not body.get("failures"),key
                summary={k:v for k,v in body.items() if k in ("status","checks","cases","layouts","families","levels") and isinstance(v,(str,int))}
            entry=dict(name=key,fixture=fixture,stage=stage,exitCode=exit_codes[key],logSHA256=digest(log),summary=summary,
                       fixtureSHA256=digest(args.stages/f"GPU{stage}"/(EDITOR+fixture+".cs")),rawImages={},samples=[])
            names=[mainfile]
            if key=="Wheel":
                names.extend(["PrizeArtwork.json","SpinTiming.txt"])
                spins=load(folder/"PrizeArtwork.json")["spins"]
                assert len(spins)==18 and {r["cost"] for r in spins}=={0,100}
                for r in spins:
                    assert r["segmentAsset"]==r["awardAsset"]
                    if r["kind"] in ("Bomb","Rocket","RainbowOrb"):
                        assert r["segmentAsset"].endswith("GameplayIdle_"+r["kind"]+".png")
                summary["testedSpins"]=18
            for name in names:
                archive.write(folder/name,f"{key}/{name}")
            images={file.stem:file for file in folder.rglob("*.png") if "Temp" not in file.relative_to(folder).parts}
            for name,file in images.items():
                with Image.open(file) as im:
                    assert im.width>0 and im.height>0
                    entry["rawImages"][name]=[im.width,im.height,digest(file)]
            figures=[]
            for name in selected:
                file=images[name]
                converted=screens/f"{key}-{name}.webp"
                with Image.open(file) as im:
                    im.convert("RGB").save(converted,"WEBP",quality=88,method=4)
                href=converted.relative_to(HERE).as_posix()
                entry["samples"].append({"source":name,"file":href,"sha256":digest(converted)})
                caption=html.escape(name.replace("_"," ").replace("-"," "))
                figures.append(f'<figure><a href="{href}"><img loading="lazy" src="{href}" alt="{caption}"></a><figcaption>{caption}</figcaption></figure>')
            results["suites"].append(entry)
            sections.append(f"<section><h2>{title}</h2><div>{''.join(figures)}</div></section>")
    results["unityReceiptsSHA256"]=digest(receipts)
    (HERE/"Results.json").write_text(json.dumps(results,indent=2)+"\n",encoding="utf-8")
    (HERE/"Gallery.html").write_text(
        "<!doctype html><meta charset=utf-8><title>Build 421 · Native UI checks</title>"
        "<style>body{font:16px system-ui;margin:2em;background:#faf9f5;color:#282828}section div{display:grid;grid-template-columns:repeat(auto-fill,minmax(170px,1fr));gap:15px}figure{margin:0}img{width:100%;height:280px;object-fit:contain;background:#e8e7e2}figcaption{overflow-wrap:anywhere;margin-top:3px}</style>"
        "<h1>Build 421 · Unity UI verification</h1><p>Select a frame to inspect the full-size image.</p>"+"".join(sections),
        encoding="utf-8")


if __name__=="__main__":
    main()
