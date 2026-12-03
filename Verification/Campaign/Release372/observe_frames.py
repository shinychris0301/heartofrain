"""Sample Android's Unity surface during the uninterrupted signed campaign."""
import json
import os
import re
import shlex
import statistics
import sys
import time
from pathlib import Path

os.environ["HOTR_CAMPAIGN_QA_BUILD"]="372"
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/"Release371"))
import play_release as release

game=release.game


def sample(level):
    path=release.HERE/"Stages"/f"L{level:03}.json"
    while True:
        if path.exists():
            row=json.loads(path.read_bytes())
            if row["inputs"] and row.get("status")!="Won":
                break
            if row.get("status")=="Won":
                raise RuntimeError(f"The level {level} sample window has ended")
        time.sleep(1)
    profile,_=game.profile()
    attempt=profile["attempts"][-1]
    assert attempt["level"]==level and attempt["seed"]==row["seed"] and attempt["state"]=="Started"
    pid=game.adb("shell","pidof",game.PACKAGE).decode().strip()
    listed=game.adb("shell","dumpsys SurfaceFlinger --list").decode().splitlines()
    layer=next(s.strip() for s in listed if s.startswith("SurfaceView["+game.PACKAGE+"/") and "(BLAST)#" in s)
    raw=game.adb("shell","dumpsys SurfaceFlinger --latency "+shlex.quote(layer)).decode().splitlines()
    refresh=int(raw[0])/1e6
    presented=[int(line.split()[1]) for line in raw[1:] if len(line.split())==3]
    presented=[t for t in presented if 0<t<2**63-1]
    intervals=[(b-a)/1e6 for a,b in zip(presented,presented[1:]) if b>a]
    assert len(intervals)>15
    memory=game.adb("shell","dumpsys meminfo "+game.PACKAGE).decode()
    totals=re.search(r"TOTAL PSS:\s*(\d+)\s+TOTAL RSS:\s*(\d+)",memory)
    assert totals and game.profile()[0]["attempts"][-1]["seed"]==attempt["seed"]
    return dict(level=level,seed=attempt["seed"],pid=pid,surface=layer,refreshMs=round(refresh,3),
        presentationIntervals=len(intervals),medianMs=round(statistics.median(intervals),2),
        p95Ms=round(statistics.quantiles(intervals,n=100,method="inclusive")[94],2),maxMs=round(max(intervals),2),
        totalPssKiB=int(totals[1]),totalRssKiB=int(totals[2]))


if __name__=="__main__":
    game.identity()
    sha=release.installed_hash()
    assert sha==json.loads(release.BUILD.read_bytes())["sha256"]
    output=release.HERE/"AndroidFrameSamples.json"
    record=json.loads(output.read_bytes()) if output.exists() else dict(apkSHA256=sha,device=release.DEVICE,samples=[])
    for level in (55,75,99):
        if not any(s["level"]==level for s in record["samples"]):
            record["samples"].append(sample(level))
            game.write(output,record)
            print(record["samples"][-1],flush=True)
