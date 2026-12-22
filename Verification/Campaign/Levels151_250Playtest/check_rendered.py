"""Verify ordered GameplayScreen wins against the archived inputs and goals, after all graphics stages exit."""
import hashlib
import json
import re
from pathlib import Path
from zipfile import ZipFile


ROOT = Path(__file__).resolve().parent
WORK = Path("F:/HOTR_BuildTemp/Levels151_250Playtest")


def digest(contents):
    return hashlib.sha256(contents).hexdigest()


def check(log, chapter, numbers, read_replay):
    contents=log.read_bytes()
    text=contents.decode("utf-8",errors="replace")
    assert "2022.3.62f3" in text and "Input System polling thread exited." in text
    gpu=re.search(r"^\s*Renderer:\s*([^\r\n]+)",text,re.M)
    assert gpu and "Direct3D 11" in text
    assert not re.search(r"^\w*Exception:|^.*?error CS\d+:",text,re.M)
    wins=[tuple(map(int,m)) for m in re.findall(rf"^CHAPTER{chapter}_SCREEN_WIN (\d+) (\d+)/(\d+)",text,re.M)]
    assert [n for n,_,_ in wins]==list(numbers)
    records=[]
    for level,moves,budget in wins:
        raw=read_replay(level)
        replay=json.loads(raw)
        assert replay["level"]==level and replay["budget"]==budget and replay["expectedStatus"]=="Won"
        assert len(replay["actions"])==moves and moves<=budget
        records.append(dict(level=level,seed=replay["seed"],used=moves,budget=budget,
                            terminalFingerprint=replay["actions"][-1]["after"],replaySHA256=digest(raw)))
    return dict(unityLog=str(log),nativeLogSHA256=digest(contents),graphics="Direct3D 11",gpu=gpu[1],
                clears=len(wins),
                moves=sum(m for _,m,_ in wins),levels=records)


def main():
    def canonical(chapter,number):
        return (ROOT.parent/f"Chapter{chapter}/Replays/Level{number}.json").read_bytes()
    ch4=check(WORK/"Play4/Unity.log",4,range(151,201),lambda n:canonical(4,n))
    ch5=check(WORK/"Play5/Unity.log",5,range(201,251),lambda n:canonical(5,n))
    levels_dir=ROOT.parents[2]/"Unity/Assets/HeartOfTheRain/M47/Data/Levels"
    definitions={n: (levels_dir/f"C{(n-1)//50+1:02}_L{n}.json").read_bytes() for n in range(151,251)}
    plates=[n for n,raw in definitions.items() if json.loads(raw).get("spikeTrapCells")]
    blooms=[n for n,raw in definitions.items() if json.loads(raw).get("bloomBeds")]
    assert plates==[235,240,245,250]
    assert blooms==[231,232,233,234,239,240,242,244,246,249]
    original_by_level={r["level"]:r for r in ch5["levels"]}

    def rerun(numbers,change,snapshot,description):
        stage="Play5-"+"_".join(map(str,numbers))
        result=check(WORK/stage/"Unity.log",5,numbers,lambda n:canonical(5,n))
        for record in result["levels"]:
            n=record["level"]
            assert record==original_by_level[n]
            marker=f"CHAPTER5_SCREEN_WIN {n} {record['used']}/{record['budget']}"
            record["screenWinMarker"]=marker
            record["markerSHA256"]=digest(marker.encode("utf-8"))
            record["levelDefinitionSHA256"]=digest(definitions[n])
        result["change"]=change
        result["markerHashBasis"]="UTF-8 bytes of the screen-win marker excluding its line terminator, with the full Unity log SHA-256 recorded above."
        result["presentationSourceSnapshot"]=description
        result["presentationSourceSHA256"]=json.loads((WORK/snapshot).read_bytes())
        return result

    briar=rerun(plates,"First-hit thorns stay hidden until contact and the origin lid debris appears on the first visible frame.",
                "BriarSourceSnapshot.json","Matching isolated routes project synchronized at the start of the Briar playback.")
    bloom=rerun(blooms,"A Bloom power stays fully formed after its delivery animation reaches the destination cell.",
                "BloomSourceSnapshot.json","Canonical sources at the start of the Bloom playback.")
    with ZipFile(ROOT/"FirstVisitReplays.zip") as guided:
        first=check(WORK/"Play4-161_181_182_185/Unity.log",4,[161,181,182,185],lambda n:guided.read(f"Level{n}.json"))
        for n in (231,235):
            assert json.loads(guided.read(f"Level{n}.json"))==json.loads(canonical(5,n))
    report={"engine":"2022.3.62f3","scope":"Rendered GameplayScreen wins in native Unity Editor, accelerated verification clock.",
            "standardClears":ch4["clears"]+ch5["clears"],"standardMoves":ch4["moves"]+ch5["moves"],
            "sequence":"Initial 100 standard wins and four extra first-visit wins, followed by four Briar board reruns after the first-strike correction and ten Bloom board reruns after the delivery correction. Level 240 appears in both sets.",
            "chapter4Standard":ch4,"chapter5Standard":ch5,"chapter4FirstVisit":first,
            "postBriarFix":briar,"postBloomFix":bloom,
            "chapter5FirstVisitWithinStandard":[231,235]}
    (ROOT/"RenderedRoutes.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
    print(f"{report['standardClears']} standard wins in {report['standardMoves']} moves; "
          f"{first['clears']} additional guide-first screen wins in {first['moves']} moves, "
          f"{briar['clears']} Briar reruns in {briar['moves']} moves and "
          f"{bloom['clears']} Bloom reruns in {bloom['moves']} moves.")


if __name__=="__main__":
    main()
