"""Verify the signed candidate and compare the shipped boards, artwork, audio and staged sources."""
import hashlib
import json
import os
from pathlib import Path
import sys

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
os.environ["HOTR_CAMPAIGN_QA_BUILD"]="372"
sys.path.insert(0,str(HERE.with_name("Release371")))
import verify_release
sys.path.insert(0,str(HERE.with_name("Integrated001_100")))
import check_package


def read(path):
    return json.loads(path.read_bytes())


def main():
    check_package.HERE=HERE
    check_package.verify()
    builder=verify_release.builder
    builder.write(HERE/"Package.json",verify_release.check_local())
    builder.write(HERE/"PublicPages.json",verify_release.public_pages())
    build=read(HERE/"Build.json")
    runs=Path("E:/HOTR_BuildTemp/IntegratedCampaign361")
    run=next(p.parent for p in runs.glob("Build-*/Native.json") if read(p).get("apkSha256")==build["sha256"])
    original=read(runs/"Build-gkri45j8/Inputs.json")
    inputs=read(run/"Inputs.json")
    assert inputs.keys()==original.keys()
    changed=[p for p in inputs if original[p]!=inputs[p]]
    runtime=[p for p in changed if "Editor" not in Path(p).parts]
    assert {Path(p).name for p in runtime}=={"HomeLevelFlow.cs","RainCupService.cs","RainCupDesignLayout.cs",
        "ServerRewardData.cs","WellworksDesignLayout.cs"}, runtime
    differing=[]
    for rel,expected in inputs.items():
        with (ROOT/"Unity/Assets"/rel).open("rb") as f:
            if hashlib.file_digest(f,"sha256").hexdigest()!=expected:
                differing.append(rel)
    assert not differing, differing
    builder.write(HERE/"BuildInputHashes.json",dict(apkSHA256=build["sha256"],sourceRoot="Unity/Assets",files=inputs))
    baseline=HERE.with_name("Release371")
    for name,key,amount in (("PackagedLevels","levels",100),("PackagedArtwork","resources",453),("PackagedAudio","bindings",41)):
        rows=read(HERE/f"{name}.json")[key]
        assert len(rows)==amount and rows==read(baseline/f"{name}.json")[key]
    builder.write(HERE/"SourceComparison.json",dict(comparedTo=371,stagedInputs=len(inputs),matchedCanonical=len(inputs),
        changedRuntimeFiles=runtime,changedVerification=[p for p in changed if p not in runtime],
        unchangedBoards=100,unchangedArtResources=453,unchangedAudioBindings=41))


if __name__=="__main__":
    main()
