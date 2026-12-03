"""Send actual Android taps through the level 29 tutorial on the previously failing seed."""
import argparse
import hashlib
import json
from pathlib import Path
import sys

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/"Chapter2Draft/PlayerReview051_100/Android"))
from confirm_personal_play import Android, PACKAGE, verify_playback


def tap(device,x,y):
    device.shell(f"input tap {round(x)} {round(y)} && sleep 0.45")


def run(output,device_name,build_root):
    output.mkdir(parents=True,exist_ok=True)
    device=Android(device_name,4)
    installed=device.shell(f"pm path {PACKAGE}").decode().strip().splitlines()[0].removeprefix("package:")
    apk=device.shell(f"sha256sum {installed}").decode().split()[0]
    playback=verify_playback(build_root,apk,4)
    manifest=json.loads((build_root/playback["apkBuild"]/"Evidence/CompiledInputs.json").read_bytes())
    model="Unity/Assets/HeartOfTheRain/Boosters/Runtime/BoosterRulesPure.cs"
    if hashlib.sha256((HERE.parents[2]/model).read_bytes()).hexdigest()!=manifest[model]:
        raise ValueError("The installed player must contain the current Atlas fix")
    device.start()
    report={"apkSHA256":apk,"playback":playback,"seed":14,"visits":[]}
    for serial,retry in ((1,False),(2,True)):
        entry=device.select(29,serial,seed=14,retry=retry)
        assert entry["freeTool"]==3 and entry["seed"]==14
        tap(device,entry["freeX"],entry["freeY"])
        guided=device.inspect(serial)
        assert guided["confirmX"]>0 and guided["confirmY"]>0
        label="Retry" if retry else "First"
        before=device.screenshot(output/f"Atlas-{label}-Explain.png")
        tap(device,guided["confirmX"],guided["confirmY"])
        done=device.inspect(serial)
        assert done["freeTool"]==-1 and done["turn"]==0
        assert all(done[k]==entry[k] for k in ("moves","hammer","axe","ram","atlas","goals"))
        after=device.screenshot(output/f"Atlas-{label}-Settled.png")
        report["visits"].append(dict(retry=retry,opening=entry,settled=done,
                                     explainSHA256=before,settledSHA256=after))
    (output/"AtlasDevice.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--device",default="emulator-5554")
    parser.add_argument("--build-root",type=Path,default=Path("E:/HOTR_BuildTemp/ChapterTwo20261123"))
    args=parser.parse_args()
    run(args.output,args.device,args.build_root)
