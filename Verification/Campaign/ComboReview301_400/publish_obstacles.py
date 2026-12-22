"""Publish the per-family and per-pair coverage from the live Unity model."""
import csv
import hashlib
import json
import zipfile
from collections import Counter
from pathlib import Path


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
RUN = ROOT / ".verification-cache/ComboReview301_400/Obstacles"
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
REFERENCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign301_400/PowerRecipes/CombinationOutcomes301_400.csv"
POWERS = {4: "Rocket", 5: "Rocket", 7: "Orb", 11: "Rain Seeker", 16: "Golden Seeker", 21: "Bomb"}
REFERENCE_POWERS = {"TNT": "Bomb", "Flyer": "Rain Seeker", "LuckySnitch": "Golden Seeker", "Orb": "Orb", "Rocket": "Rocket"}

# Goal labels are transcribed from the reference HUD. Its earlier recordings
# sometimes use a different label for the same counter (e.g. Balloons on 303).
# Each row identifies the emitted actor, layer or counter that follows the parent.
FAMILIES = {
    "bloom": ("Snap Bloom", "bloomsoil BloomPower", "HungryFlowers", "Matching removes leaves. A bloom holds a neighboring power and returns its kind when cleared. Empty sockets release after the bed's last flower."),
    "blossomreel": ("Blossom Reel", "petal", "Confetti", "The head retracts until the reel sweeps its lane and plants petals on eligible cells."),
    "cabinet": ("Rainlight Cabinet", "rainlight", "Bulbs Balloons", "Matching an exposed color or striking with a power releases a light. The four contents share one cabinet."),
    "camera": ("Camera", "cameraBinding", "Cameras", "The camera targets a board power, binds it and releases its restraint when the camera is destroyed."),
    "coil": ("Rain Coil", "Volt volt", "Volts", "Repeated contacts charge the coil. It replaces regular tiles with collectible Volts while demand remains."),
    "crate": ("Crate", "", "Crates", "A hit removes one layer. The authored crates stay anchored until the final layer breaks."),
    "crownlion": ("Crowned Guardian", "", "Lions LionKing", "A direct power hit removes the crown. An adjacent match can collect the exposed body; concealed and finite refill Guardians contribute to the quota."),
    "diamondcase": ("Rose Jewel Case", "diamondkey", "PinkDiamonds PinkDiamond", "Only fully exposed Rain Keys reduce the case dial. The last delivery opens its entire nine-cell footprint."),
    "egg": ("Egg", "", "Eggs", "Eggs fall through cleared spaces and lose their remaining hit layers on impact."),
    "emerald": ("Emerald bar", "", "Emeralds", "Cover absorbs the first impacts where present. Subsequent hits retract the orientation-specific bar until the last segment clears."),
    "frosttrellis": ("Frost Trellis", "", "Ice", "Individual panes crack, heal when neglected, and shatter their connected wall on the final stage."),
    "ghostbox": ("Spirit Box", "ghost", "Ghosts", "Boxes release Spirits against a shared quota. The last collection opens the remaining boxes and reveals any concealed pieces."),
    "ironseal": ("Knight", "", "Knights", "Its armored state and exposed state have distinct hit eligibility. Authored entry lanes deliver reserve Knights when applicable."),
    "laser": ("Laser Seal", "", "Lasers", "While active, its beam intercepts a crossing power. Destroying the seal removes that obstruction."),
    "launcher": ("Seed Launcher", "Pod", "Launchers Launcher", "Its four cells share the hit count. The final hit releases pods at eligible targets and frees the footprint."),
    "locker": ("Jewel Locker", "lockergem Seeker", "PinkGems", "Power hits release a jewel; a lit locker also launches a Golden Seeker. The shared jewel quota governs the bank."),
    "millcart": ("Mill Cart", "", "Armadillos", "Eligible contact rolls the cart through its lane, interacts with tiles and queued powers, and credits a delivered cart."),
    "mummy": ("Linen Sprout", "", "Mummies", "Successive contacts peel the wrapping. Hidden and finite refill sprouts are conserved through gravity, release and Continue."),
    "pumpkin": ("Pumpkin", "", "Pumpkins", "Two hit stages split and remove a pumpkin. Concealed or finite refill pumpkins contribute to the goal where authored."),
    "referencevault": ("Color Vault", "coin", "Coins", "Only the requested color pays its current quota. Opening a door reveals that chamber's authored pieces and coins."),
    "sculpture": ("Kingfisher Sculpture", "", "Sculptures", "Three direct hits carve and collect the sculpture; ordinary adjacency cannot advance it."),
    "springreservoir": ("Spring Reservoir", "fishcapsule riverfish ReservoirCapsule ReservoirFish", "PufferFish", "Four contacts break the tank. The capsules open and release fish. A fish's final hit credits one collection."),
    "stormbell": ("Storm Bell", "StormBellStrike", "Mjolnir", "The four cabinet cells share five distinct power hits. On release the Bell hits its row and column, can trigger another power, and credits once."),
    "swordrack": ("Sword Rack", "sword", "Swords", "The shared stand releases swords from occupied sockets and decreases the sword counter as they are collected."),
    "syrupbottle": ("Syrup Jar", "", "SyrupJars Bottles", "Breaking the jar covers its footprint. The spill and subsequent power transport must agree with the floor counter."),
    "violet": ("Violet foliage", "", "PurpleFlowers", "Clearing foliage frees its cell and reveals any authored occupant underneath."),
    "watchlantern": ("Watch Lantern", "", "Police", "A lit lantern suppresses adjacent powers in its facing directions. Contact, relighting, falling and exit delivery use its current state."),
    "spiketrap": ("Briar Plate", "", "Spikes SpikeTraps", "One qualifying direct hit raises the flat plate. A later direct hit clears it. An adjacent match leaves raised thorns in place."),
    "soil": ("Soil and buried keys", "", "Soil", "Clearing an exposed soil cell reduces the remaining count once. Obstacle covers protect the lower layer and key strip."),
    "syrup": ("Spreading Syrup", "", "Syrup", "Eligible paths acquire existing Syrup and spread it forward. Several rays crossing a cell may credit its floor goal only once."),
}


def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def pair_name(raw, source):
    if source == "reference":
        names = [REFERENCE_POWERS[k] for k in raw.split(" + ")]
    else:
        names = [POWERS[int(k)] for k in raw.split("+")]
    return " + ".join(sorted(names))


def save_table(name, rows):
    with (HERE/name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0], lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def main():
    lines = (RUN/"Unity.log").read_text(encoding="utf-8", errors="replace").splitlines()
    markers = [line for line in lines if line.startswith(("COMBO_OBSTACLE_", "CHAPTER4_", "CHAPTER5_", "CHAPTER6_", "CHAPTER7_", "CHAPTER8_", "SPRING_RESERVOIR_"))]
    assert any(line.startswith("COMBO_OBSTACLE_NATIVE_OK ") for line in markers), markers[-8:]
    if not any(line.startswith("COMBO_OBSTACLE_REFERENCE_GOALS_OK") for line in markers):
        supplemental = (RUN/"ReferenceTargets.log").read_text(encoding="utf-8-sig",errors="replace").splitlines()
        markers.extend(line for line in supplemental if line.startswith("COMBO_OBSTACLE_REFERENCE_GOALS_OK"))
    assert any(line.startswith("COMBO_OBSTACLE_REFERENCE_GOALS_OK") for line in markers)
    assert not (RUN/"Failures.txt").read_text().strip()
    events = read_csv(RUN/"ObstacleEvents.csv")
    cases = read_csv(RUN/"PairCases.csv")
    targets = read_csv(RUN/"ReferencePairGoals.csv")
    assert len(targets)==3 and all(int(t["beforeCount"])==int(t["afterCount"])+1 for t in targets)
    per_window = Counter((int(r["level"]), int(r["window"])) for r in cases)
    assert per_window == Counter({(n, window): 21 for n in range(301,401) for window in range(3)})
    assert len({(r["level"],r["window"],r["kindA"],r["kindB"]) for r in cases}) == 6300
    reference = read_csv(REFERENCE)
    stats = Counter(int(r["level"]) for r in reference)
    assert len(reference)==871 and sorted(stats)==list(range(301,401))
    frames={}
    for row in reference:
        row["goals"] = set(json.loads(row["reductions"])) | set(json.loads(row["new_checks"]))
        for side in ("before","after"):
            path=row[side]
            expected=row[f"{side}_sha256"]
            if path not in frames:
                with (ROOT/path).open("rb") as stream:
                    frames[path]=hashlib.file_digest(stream,"sha256").hexdigest()
            assert frames[path]==expected,path
    authored = {}
    audits = [HERE.parent/"Chapter7/Review/ReferenceAudit.json",HERE.parent/"Chapter8/ReferenceAudit.json"]
    expected_levels = {r["level"]: r["definitionSHA256"] for p in audits for r in json.loads(p.read_bytes())["levels"]}
    motion=HERE.parent/"Chapter8/Motion/Capture.json"
    clips=json.loads(motion.read_bytes())["clips"]
    for clip in clips:
        assert hashlib.sha256((motion.parent/clip["file"]).read_bytes()).hexdigest()==clip["videoSha256"],clip["file"]
    for n in range(301,401):
        payload=(LEVELS/f"C{(n-1)//50+1:02d}_L{n}.json").read_bytes()
        assert hashlib.sha256(payload).hexdigest()==expected_levels[n],n
        data=json.loads(payload)
        families = {p["family"] for p in data["obstacles"]}
        assert families <= FAMILIES.keys()
        if data.get("spikeTrapCells"):
            families.add("spiketrap")
        if "coveredFloorCells" in data:
            families.add("soil" if data.get("soilMode") else "syrup")
        authored[n] = families
    coverage=[]
    outcomes=[]
    all_pairs=set()
    for family,(name,related,labels,rule) in FAMILIES.items():
        keys={family,*related.split()}
        relevant=[r for r in events if r["family"] in keys]
        assert relevant, family
        route=[r for r in relevant if r["source"]=="Winning route"]
        effect=[r for r in route if r["phase"]=="merged power"]
        staged=[r for r in relevant if r["source"]=="Placed pair" and r["phase"]=="merged power"]
        refs=[r for r in reference if r["goals"] & set(labels.split())]
        assert refs, family
        pairs={pair_name(r["pair"],"app") for r in effect}
        all_pairs.update(pairs)
        # A reference action covers the entire turn, including cascades and refill.
        # Unity's intermediate goal events therefore also count across the full turn.
        goal_events = [r for r in events if r["pair"]!="none" and r["event"]=="goal decreased" and
                       (r["family"] in keys or (r["family"]=="floor" and family in {"soil","syrup"} and
                                                family in authored[int(r["level"])]))]
        for pair in sorted({pair_name(r["power_pair"],"reference") for r in refs}):
            originals = [r for r in refs if pair_name(r["power_pair"],"reference")==pair]
            matched = [r for r in goal_events if pair_name(r["pair"],"app")==pair]
            natural = [r for r in matched if r["source"]=="Winning route"]
            placed = [r for r in matched if r["source"]=="Placed pair"]
            target = next((t for t in targets if t["goal"] in keys and pair_name(t["kindA"]+"+"+t["kindB"],"app")==pair),None)
            example=next(iter(natural or placed),None)
            assert example or target, (family,pair)
            outcomes.append(dict(family=family,pair=pair,originalTurns=len(originals),
                                 originalLevel=originals[0]["level"],originalAction=originals[0]["action_id"],
                                 originalBefore=originals[0]["before"],originalAfter=originals[0]["after"],
                                 naturalGoalSteps=sum(int(r["events"]) for r in natural),
                                 placedGoalSteps=sum(int(r["events"]) for r in placed),
                                 referenceTargetGoalTurns=sum(1 for t in targets if t["goal"] in keys and pair_name(t["kindA"]+"+"+t["kindB"],"app")==pair),
                                 witnessSource=example["source"] if example else "Reference target",
                                 witnessLevel=example["level"] if example else target["level"],witnessSeed=example["firstSeed"] if example else target["seed"],
                                 witnessTurn=example["firstTurn"] if example else target["turn"]))
        coverage.append(dict(family=family,obstacle=name,openingLevels=" ".join(str(n) for n,v in authored.items() if family in v),
            naturalWitnessLevels=" ".join(map(str,sorted({int(r["level"]) for r in route}))),
            mergedPowerEvents=sum(int(r["events"]) for r in effect),mergedPowerPairs=" | ".join(sorted(pairs)),
            otherComboTurnEvents=sum(int(r["events"]) for r in route if r["phase"]=="other step in combo turn"),
            placedPairMergedEvents=sum(int(r["events"]) for r in staged),observedEvents=" | ".join(sorted({r["family"]+" "+r["event"] for r in relevant})),
            referenceComboTurnsWithGoalReduction=len(refs),
            referencePairs=" | ".join(sorted({pair_name(r["power_pair"],"reference") for r in refs})),rule=rule))
    assert len(all_pairs)==15
    save_table("ObstacleFamilies.csv",coverage)
    save_table("PairGoalOutcomes.csv",outcomes)
    with zipfile.ZipFile(HERE/"ObstacleInteractions.zip","w",compression=zipfile.ZIP_DEFLATED,compresslevel=9) as archive:
        archive.write(RUN/"ObstacleEvents.csv","ObstacleEvents.csv")
        archive.write(RUN/"PairCases.csv","PairCases.csv")
        archive.write(RUN/"ReferencePairGoals.csv","ReferencePairGoals.csv")
        archive.writestr("UnityResults.txt","\n".join(markers)+"\n")
        sources = [ROOT/"Unity/Assets/HeartOfTheRain/Verification/Editor/ComboObstacleAudit301To400.cs",
            ROOT/"Unity/Library/ScriptAssemblies/Assembly-CSharp.dll", REFERENCE, RUN/"Unity.log",motion,*audits,
            *[HERE.parent/f"Chapter{c}/WinningReplays.zip" for c in (7,8)]]
        if (RUN/"ReferenceTargets.log").exists():
            sources.append(RUN/"ReferenceTargets.log")
        manifest={str(p.relative_to(ROOT)):hashlib.sha256(p.read_bytes()).hexdigest() for p in sources}
        archive.writestr("SourceSHA256.json",json.dumps(manifest,indent=2)+"\n")
        archive.writestr("ReferenceFrames.json",json.dumps(frames,indent=2)+"\n")
    print(markers[-1],len(coverage),"family and layer rows;",len(frames),"original frames verified")


if __name__=="__main__":
    main()
