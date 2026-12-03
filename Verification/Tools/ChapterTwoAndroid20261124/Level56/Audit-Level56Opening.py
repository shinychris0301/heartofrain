"""Read-only10-color56source/Android verification; no ADB or image modification."""
import argparse
import colorsys
import hashlib
import json
import math
from pathlib import Path
from PIL import Image

def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def classify(image, cx, cy, radius):
    counts = dict.fromkeys("rygb", 0)
    patch = image.crop((cx-radius, cy-radius, cx+radius+1, cy+radius+1))
    pixels = patch.get_flattened_data() if hasattr(patch, "get_flattened_data") else patch.getdata()
    for pixel in pixels:
        hue, saturation, value = colorsys.rgb_to_hsv(*(v/255 for v in pixel))
        if saturation < .45 or value < .18:
            continue
        hue *= 360
        kind = "r" if hue < 25 or hue >= 330 else "y" if hue < 70 else "g" if hue < 170 else "b" if hue < 265 else None
        if kind:
            counts[kind] += 1
    assert sum(counts.values()) > 100, "Tile is obscured or outside its pixel crop"
    return max(counts, key=counts.get), counts


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("screenshot",type=Path);parser.add_argument("measured_report",type=Path);parser.add_argument("output",type=Path)
    args=parser.parse_args();root=Path(__file__).resolve().parents[4]
    evidence_path=root/"Verification/Campaign/Chapter2Reference/Level56Review/OpeningColorEvidence.json"
    definition_path=root/"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L056.json"
    evidence=json.loads(evidence_path.read_text(encoding="utf-8-sig"));definition=json.loads(definition_path.read_text(encoding="utf-8-sig"))
    assert evidence["level"]==56 and evidence["status"]=="PASS" and evidence["ordinaryCells"]==10
    expected={(c["x"],c["y"]):c["color"] for c in definition["initialTiles"]};assert len(expected)==10 and set(expected.values()) <= {1,2,4,5}
    report=json.loads(args.measured_report.read_text(encoding="utf-8-sig"));actual=Image.open(args.screenshot).convert("RGB")
    assert report["revision"]=="level56-emerald-flower-floor-v1" and report["currentLevel"]==56 and report["status"] in {"PASS_LEVEL56_ANDROID_MANUAL_READY","MANUAL_LEVEL56_READY"} and report["signatureValidationMode"]=="ANDROID_REVIEWED_EXACT" and report["manualFresh"]
    assert report["definitionSHA256"]==sha(definition_path) and actual.size==(report["width"],report["height"])==(900,1600)
    assert (report["columns"],report["rows"],report["activeCells"])==(9,11,80)
    opening={"turn":0,"moves":26,"emeralds":8,"violets":26,"floor":74,"coveredFloor":6,"worldEmeraldRoots":8,"emeraldMemberCells":44,"sleevedEmeraldRoots":8,"sleeveLayersRemaining":16,"flowerCells":26,"grassCells":0,"regulars":10,"powers":0}
    for k,v in opening.items():assert report[k]==v,(k,report[k],v)
    centers={(c["x"],c["y"]):c for c in report["cellCenters"]};mask={(c["x"],c["y"]) for c in definition["activeCells"]};assert len(centers)==len(report["cellCenters"])==80 and set(centers)==mask
    radius=max(10,round(math.hypot(report["columnDX"],report["columnDY"])*.28));symbols={1:"g",2:"r",4:"y",5:"b"};images={};cells=[]
    assert {(c["x"],c["y"]) for c in evidence["confirmedCells"]}==set(expected)
    for c in evidence["confirmedCells"]:
        x,y=c["x"],c["y"];assert expected[x,y]==c["color"];source_path=root/c["source"]["path"];assert sha(source_path)==c["source"]["sha256"]
        if source_path not in images:images[source_path]=Image.open(source_path).convert("RGB")
        reference,ref_counts=classify(images[source_path],*c["centerPixels"],6);center=centers[x,y];android,counts=classify(actual,round(center["screenX"]),round(center["screenY"]),radius)
        cells.append(dict(x=x,y=y,expected=symbols[c["color"]],reference=reference,android=android,source=c["source"],sourcePixelCenter=c["centerPixels"],sourcePixelCounts=ref_counts,androidPixelCounts=counts,passed=reference==android==symbols[c["color"]]))
    mismatches=sum(not c["passed"] for c in cells)
    result=dict(status="PASS" if not mismatches else "FAIL",checked=10,mismatches=mismatches,cells=cells,scope="Read-only actual clean pre-Orb source pixels versus measured installed Android opening; no mechanics/privateRNG/FPS claim.",sourceEvidence=str(evidence_path.relative_to(root)),sourceEvidenceSHA256=sha(evidence_path),definition=str(definition_path.relative_to(root)),definitionSHA256=sha(definition_path),measuredReport=str(args.measured_report),measuredReportSHA256=sha(args.measured_report),screenshot=str(args.screenshot),screenshotSHA256=sha(args.screenshot))
    args.output.parent.mkdir(parents=True,exist_ok=True);args.output.write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    print(json.dumps({k:result[k] for k in ["status","checked","mismatches","screenshotSHA256"]}))
    if mismatches:raise SystemExit(1)
if __name__=="__main__":main()
