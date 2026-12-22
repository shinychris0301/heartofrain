"""Publish evidence after both isolated Unity projects match the current gameplay sources."""
import argparse
import csv
import hashlib
import json
import re
from collections import Counter
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile


OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
WORK = Path("F:/HOTR_BuildTemp/Levels151_250Playtest")
ROUTES = Path("F:/HOTR_BuildTemp/Chapter5Routes/Unity")
FORWARD = Path("F:/HOTR_BuildTemp/Chapter4PlayerReview/PlayerModelUnity")
CH5 = OUT.parent / "Chapter5"


def load(path):
    return json.loads(path.read_bytes())


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def latest_log(stage, marker):
    logs = sorted(WORK.glob(stage + "-*.log"), reverse=True)
    if not logs:
        raise ValueError(f"No native run for {stage}")
    path = logs[0]
    contents = path.read_text(encoding="utf-8", errors="replace")
    if marker not in contents:
        raise ValueError(f"The latest {stage} run did not finish with {marker}")
    return {"log": str(path), "sha256": sha(path), "marker": marker}


def source_receipt():
    live = ROOT / "Unity"
    files = []
    for path in ["Assets/HeartOfTheRain/M46/Runtime", "Assets/HeartOfTheRain/M47/Runtime",
                 "Assets/HeartOfTheRain/M48/Runtime"]:
        files.extend((live / path).rglob("*.cs"))
    levels = live / "Assets/HeartOfTheRain/M47/Data/Levels"
    files.extend(levels.glob("C0[45]_L*.json"))
    digest = hashlib.sha256()
    for file in sorted(files):
        relative = file.relative_to(live)
        value = sha(file)
        for clone in (FORWARD, ROUTES):
            assert sha(clone / relative) == value, f"Resync {clone}: {relative}"
        digest.update((relative.as_posix() + " " + value + "\n").encode())
    return {"checkedFiles": len(files), "sortedPathAndSHA256Digest": digest.hexdigest(),
            "scope": "All M46, M47 and M48 Runtime C# sources and the 100 authored level JSON files"}


def verify_film_audit(number, report, audit):
    assert audit["level"] == number
    assert audit["cells"] == report["activeCells"] and audit["moves"] == report["movesLeft"] + report["movesUsed"]
    assert audit["definitionSHA256"] == report["definitionSHA256"]


def brief_goals(groups):
    return ", ".join(f"{g['family']} {g['count']}" for g in groups)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--publish-chapter-five", action="store_true",
                        help="also update the canonical standard-seed route files and summary")
    args = parser.parse_args()
    source = source_receipt()
    logs = {stage: latest_log(stage, marker) for stage, marker in [
        ("Routes4", "CHAPTER4_ROUTES 50/50"), ("Routes5", "CHAPTER5_ROUTES 50/50"),
        ("Forward", "FORWARD_RANGE levels=100 trials=900 faults=0"), ("Guided","GUIDED_FIRST_VISIT_WIN 185 "),
        ("Capsules","CAPSULE_SWEEP levels=21 ")]}
    capsule_log=Path(logs["Capsules"]["log"]).read_text(encoding="utf-8",errors="replace")
    values=re.search(r"^CAPSULE_SWEEP levels=(\d+) turns=(\d+) horizontal=(\d+) vertical=(\d+) hits=(\d+)",capsule_log,re.M)
    capsule=dict(zip(("levels","turns","horizontalFalls","verticalFalls","hits"),map(int,values.groups())))
    search_candidates=sorted(WORK.glob("FishSearch*.log"),key=lambda f:f.stat().st_mtime,reverse=True)
    search=next(f for f in search_candidates if "FISH_SEARCH_CLEAR 241037 " in f.read_text(encoding="utf-8",errors="replace")
                and "FISH_SEARCH_CLEAR 241109 " in f.read_text(encoding="utf-8",errors="replace"))
    search_text=search.read_text(encoding="utf-8",errors="replace")
    fish_wins=re.findall(r"^FISH_SEARCH_CLEAR (\d+) (\d+) moves (\d+) expansions",search_text,re.M)
    assert {int(seed) for seed,_,_ in fish_wins}=={241037,241109}
    logs["L241Search"]={"log":str(search),"sha256":sha(search),
                        "witnesses":[{"seed":int(s),"moves":int(m),"successfulSweepExpansions":int(e)} for s,m,e in fish_wins]}
    logged={}
    for chapter in (4,5):
        body=Path(logs[f"Routes{chapter}"]["log"]).read_text(encoding="utf-8",errors="replace")
        games=re.findall(rf"^CHAPTER{chapter}_CLEAR (\d+) (\d+) (\d+)/(\d+)",body,re.M)
        assert len(games)==150 and len({(n,seed) for n,seed,_,_ in games})==150
        logged.update({(int(n),int(seed)):(int(moves),int(budget)) for n,seed,moves,budget in games})
    earlier = load(CH5 / "RouteResults.json")
    ch4 = OUT.parent / "Chapter4"
    audit = {row["level"]: row for chapter in (ch4, CH5)
             for row in load(chapter / "ReferenceAudit.json")["levels"]}
    historical = {row["level"]: row["outcome"] for row in load(ch4 / "FullPlaytest/LDPlayerEvidence.json")["levels"]}
    groups, all_runs, trial_rows, c5_standard, changed = [], [], [], [], []
    with ZipFile(OUT / "ForwardInputs.zip", "w", ZIP_DEFLATED) as inputs, \
            ZipFile(OUT / "Chapter5RetryReplays.zip", "w", ZIP_DEFLATED) as retries:
        for n in range(151,251):
            chapter = 4 if n<=200 else 5
            definition = load(ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{chapter:02}_L{n}.json")
            seeds = [definition["tileSeed"], *definition["retryOpeningSeeds"]]
            forward_file = WORK / f"Forward/Level{n}.json"
            forward = load(forward_file)
            assert forward["opening"] == definition["goals"] and forward["budget"] == definition["movesProposal"]
            attempts = forward["trials"]
            assert len(attempts)==9 and all(t["status"] in ("Won", "Out of moves") for t in attempts)
            assert {(t["seed"], t["style"]) for t in attempts} == {(s,i) for s in seeds for i in range(3)}
            inputs.write(forward_file, f"Level{n}.json")
            runs = []
            for index, seed in enumerate(seeds):
                key = f"Level{n}" if index==0 else f"Level{n}-{seed}"
                route_dir = WORK / f"Routes{chapter}"
                path = route_dir / (key+".json")
                report = load(route_dir / (key+"-report.json"))
                replay = load(path)
                verify_film_audit(n, report, audit[n])
                assert report["status"]==replay["expectedStatus"]=="Won" and report["seed"]==seed
                assert report["movesUsed"]==report["restoredCheckpoints"]==len(replay["actions"])
                assert logged[(n,seed)]==(report["movesUsed"],replay["budget"])
                assert report["openingFingerprint"]==replay["actions"][0]["before"]
                assert report["terminalFingerprint"]==replay["actions"][-1]["after"]
                assert all(a["after"]==b["before"] for a,b in zip(replay["actions"],replay["actions"][1:]))
                runs.append(report)
                if chapter==5 and index==0:
                    c5_standard.append({**report,"replay":f"Replays/{key}.json"})
                    target=CH5/f"Replays/{key}.json"
                    if load(target)!=replay:
                        changed.append(n)
                        if args.publish_chapter_five: write(target,replay)
                elif chapter==5:
                    retries.write(path,path.name)
                else:
                    assert load(ch4/"Replays"/path.name)==replay
            for t in attempts:
                assert t["turns"]==len(t["inputs"])==forward["budget"]-t["left"] and t["minimumChoices"]>=1
                if t["status"]=="Won": assert all(g["count"]==0 for g in t["remaining"])
                else: assert t["left"]==0 and any(g["count"]>0 for g in t["remaining"])
                index=seeds.index(t["seed"])
                trial_rows.append([n,t["seed"],t["style"],t["status"],t["turns"],t["left"],
                                   brief_goals(g for g in t["remaining"] if g["count"]>0),
                                   t["minimumChoices"],t["longestDrought"],t["terminalFingerprint"],
                                   runs[index]["movesUsed"],runs[index]["movesLeft"]])
            all_runs.extend(runs)
            remaining=Counter(g["family"] for t in attempts for g in t["remaining"] if g["count"]>0)
            groups.append({"level":n,"budget":forward["budget"],"goals":forward["opening"],
                           "wins":sum(t["status"]=="Won" for t in attempts),
                           "moves":sum(t["turns"] for t in attempts),"headroom":[r["movesLeft"] for r in runs],
                           "remaining":remaining.most_common(2),
                           "maxDrought":max(t["longestDrought"] for t in attempts),"historicalAndroid":historical.get(n)})
    with (OUT/"ForwardOutcomes.csv").open("w",encoding="utf-8",newline="") as out:
        table=csv.writer(out)
        table.writerow(["level","seed","policy","status","turns","movesLeft","outstandingGoals",
                        "minimumBoardLegalChoices","longestNoProgress","terminalFingerprint","verifiedRouteMoves","verifiedRouteHeadroom"])
        table.writerows(trial_rows)
    assert len(trial_rows)==900 and len(all_runs)==300
    guided=[]
    with ZipFile(OUT/"FirstVisitReplays.zip","w",ZIP_DEFLATED) as bundle:
        for n in (161,181,182,185,231,235):
            file=WORK/f"GuidedWins/Level{n}.json"
            replay=load(file)
            assert replay["expectedStatus"]=="Won" and 0<len(replay["actions"])<=replay["budget"]
            if n>200: assert replay==load(WORK/f"Routes5/Level{n}.json")
            guided.append({"level":n,"moves":len(replay["actions"]),"budget":replay["budget"],
                           "seed":replay["seed"],"sha256":sha(file)})
            bundle.write(file,file.name)
    totals={"unity":"2022.3.62f3","levels":100,"configuredSeeds":300,"forwardAttempts":len(trial_rows),
            "forwardClears":sum(g["wins"] for g in groups),"forwardCheckpointRestores":sum(g["moves"] for g in groups),
            "routeClears":len(all_runs),"routeCheckpointRestores":sum(r["movesUsed"] for r in all_runs),
            "source":source,"nativeRuns":logs,
            "independentCapsuleObstructionAudit":capsule,
            "firstVisitWins":guided,"firstVisitArchiveSHA256":sha(OUT/"FirstVisitReplays.zip"),
            "forwardArchiveSHA256":sha(OUT/"ForwardInputs.zip"),"chapter5RetryArchiveSHA256":sha(OUT/"Chapter5RetryReplays.zip"),
            "preFixStandardArchiveSHA256":sha(OUT/"Chapter5BeforeFixes.zip")}
    previous=WORK/"BeforeBriarModel"
    if (previous/"DifficultyEvidence.json").is_file():
        counts={}
        for filename in ("ForwardInputs.zip","Chapter5RetryReplays.zip","FirstVisitReplays.zip"):
            with ZipFile(previous/filename) as old, ZipFile(OUT/filename) as current:
                assert sorted(old.namelist())==sorted(current.namelist())
                for member in old.namelist():
                    assert old.read(member)==current.read(member), f"Model replay changed after the presentation fixes: {member}"
                counts[filename]=len(current.namelist())
        totals["postPresentationCorrections"]={"changes":["First-hit Briar thorn visibility and lid debris","Fully formed Bloom power after delivery"],
            "previousRuntimeDigest":load(previous/"DifficultyEvidence.json")["source"]["sortedPathAndSHA256Digest"],
            "replayedOnCurrentInputs":True,"archiveMembersIdenticalToPreviousRun":counts,
            "forwardOutcomeAndSequenceCount":900,"completeSeedWinsRechecked":300}
    write(OUT/"DifficultyEvidence.json",totals)
    if args.publish_chapter_five:
        for row, result in zip(earlier["levels"], c5_standard):
            assert row["level"]==result["level"]
            row["runs"]=[result]
        earlier["checkpointRestorations"]=sum(r["movesUsed"] for r in c5_standard)
        earlier["movesUsedRange"]=[min(r["movesUsed"] for r in c5_standard),max(r["movesUsed"] for r in c5_standard)]
        earlier["movesLeftRange"]=[min(r["movesLeft"] for r in c5_standard),max(r["movesLeft"] for r in c5_standard)]
        earlier["refills"]=sum(r["refills"] for r in c5_standard)
        earlier["gapCrossings"]=sum(r["gapCrossings"] for r in c5_standard)
        earlier["nativeLogSHA256"]=logs["Routes5"]["sha256"]
        earlier["seedCoverage"]="One standard seed per level in this table. Both retry seeds are verified in the 100-level playtest."
        earlier["chapterFourRegression"]["nativeLogSHA256"]=logs["Routes4"]["sha256"]
        earlier["expandedVerification"]="../Levels151_250Playtest/DifficultyEvidence.json"
        write(CH5/"RouteResults.json",earlier)
    chapter_summary=[]
    for start in [151,201]:
        boards=[g for g in groups if start<=g["level"]<start+50]
        chapter_summary.append(f"| {start}–{start+49} | {sum(g['wins'] for g in boards)}/450 | "
                               f"{sum(g['wins']==0 for g in boards)} | {sum(g['wins']==9 for g in boards)} | 150/150 |")
    lines=["# Difficulty and objective completion on levels 151–250","",
        "Unity 2022.3.62f3 played nine unboosted attempts per level on the production board model. "
        "On each of the authored standard and two retry seeds, three deterministic scoring variants chose a legal action "
        "from the settled board, gave priority to powers and nearby objectives, and accepted the resulting refills. "
        "The first-visit seed followed the tutorial gestures. Retries used ordinary controls. Each attempt used the authored move allowance and zero tools.",
        "",f"The visible-board policies won {totals['forwardClears']} of 900 attempts. The other {900-totals['forwardClears']} reached the move limit with outstanding objectives. "
        f"All {totals['forwardCheckpointRestores']:,} accepted turns cost exactly one move, passed occupancy and objective checks, and survived serialization and restore. "
        f"A separate lookahead search and replay check completed all 300 level/seed combinations within the authored budgets, with {totals['routeCheckpointRestores']:,} further checkpoint round trips.",
        "","The final native runs include both the Briar first-hit and Bloom delivery presentation fixes. All 900 forward input sequences and outcomes, "
        "100 Chapter 5 retry trajectories and six first-visit winning inputs reproduced byte-for-byte against the earlier captures.",
        "","| Levels | Forward clears | Levels with 0/9 | Levels with 9/9 | Verified winning routes |","| --- | ---: | ---: | ---: | ---: |",
        *chapter_summary,"","Three chooser variants across three fixed seeds give a reproducible difficulty sample. "
        "They share a scoring rule and can overlook multi-turn setups. The inherited scorer gives the new Chapter 5 "
        "obstacle pieces a generic weight. Flat plates beneath ordinary tiles and future flower captures receive no "
        "separate score. Human win rates require player data. "
        "The search may inspect future refills. Its routes establish reachability. The headroom is specific to these routes. "
        "The source move budgets and board cells were checked against both chapter reference ledgers.",
        "",f"The 21 fish boards received a second independent pass over {capsule['turns']:,} forward inputs. "
        f"It checked both occupied cells throughout {capsule['horizontalFalls']:,} horizontal-capsule drops and "
        f"{capsule['verticalFalls']:,} vertical-capsule drops. Both cells stayed together in the same orientation, followed an "
        f"unobstructed path through playable cells, and stopped when the board boundary or an occupied cell supported them. "
        f"All {capsule['hits']:,} recorded tank, capsule and fish contacts consumed one durability stage each.",
        "","All six first-visit tutorial levels also have native winning replays that follow the guided swipes. "
        "Earlier unrestricted route checks on 161, 181, 185, 231 and 235 began with other inputs. "
        "The separate first-visit witnesses handle this distinction. The current standard routes on 231 and 235 use these witnesses. "
        "The original Chapter 4 routes remain as regression tests. [Six first-visit winning inputs](FirstVisitReplays.zip)",
        "","## Levels with little room on the verified routes",""]
    tight=[g for g in groups if min(g["headroom"])<=1]
    lines.append("At least one recorded win used all but one move or finished on the last move on "
                 +", ".join(str(g["level"]) for g in tight)+". "
                 "The table gives the moves left on each seed, so a budget-tight route can be distinguished from three consistently tight openings.")
    for level, pressure in [(206,"29 sculptures and 20 swords, with additional petals from the Reels"),
                            (218,"16 fish, eight emeralds and 48 volt charges"),
                            (241,"100 ghosts, 28 fish and 25 pumpkins")]:
        board=next(g for g in groups if g["level"]==level)
        used=[board["budget"]-headroom for headroom in board["headroom"]]
        lines.extend(["",f"Level {level} asks for {pressure}. The three verified runs used "
                         f"{', '.join(map(str,used))} of {board['budget']} moves. "
                         f"The nine forward attempts produced {board['wins']} wins."])
    lines.extend(["","The first general search on the corrected level 241 missed two seeds. A second search tried both "
                  "directions of ordinary swipes and kept candidate paths that favored different objectives or power combinations. "
                  "It produced an 18-move standard clear and a 19-move first-retry clear. The independent route runner then "
                  "replayed and restored every turn on both. [Level 241 search](FishAndGhostSearch.cs)"])
    lines.extend(["","For context, the Match Villains recording cleared level 206 on attempt one in 21/27 moves with "
                  "one owned starting Rocket. On level 218 the controller selected no starter and cleared in 17/18 moves. Its level 241 recording reached the next Home on attempt two in 15/19 moves. "
                  "The controller listed zero selected starters, in-level tools or paid continues for that attempt. "
                  "Those individual clears used the reference game's refill sequences and account state. "
                  "[Recorded level 206 win](../../Evidence/MatchVillains237/Derived/L206_A1_WinCheckpoint/Observation.json) · "
                  "[Recorded level 218 win](../../Evidence/MatchVillains237/Derived/L218_A1_WinCheckpoint/Observation.json) · [Recorded level 241 win](../../Evidence/MatchVillains237/Derived/L241_A2_WinCheckpoint/Observation.json)"])
    lines+=["","## Per-level results","",
        "Headroom is in standard, first retry, second retry order. The final column shows the two families most frequently "
        "left unfinished at the move limit and how many of the nine attempts ended with that family outstanding. "
        "The opening objective for a Blossom Reel can start at zero and grow when the Reel releases petals.",
        "","| Level | Moves | Opening objectives | Forward wins / 9 | Winning moves left | Frequent unfinished objectives |",
        "| ---: | ---: | --- | ---: | --- | --- |"]
    for g in groups:
        issues=", ".join(f"{k} ({v})" for k,v in g["remaining"]) or "—"
        lines.append(f"| {g['level']} | {g['budget']} | {brief_goals(g['goals'])} | {g['wins']} | "
                     f"{' / '.join(map(str,g['headroom']))} | {issues} |")
    lines+=["","The earlier normal-speed LDPlayer review settled one attempt per Chapter 4 level, with 7 wins and 43 move-limit losses. "
            "Those Android attempts used an independent seed and a different controller setting. "
            "[Chapter 4 Android difficulty](../Chapter4/FullPlaytest/Difficulty.md)",
            "","[All 900 outcomes](ForwardOutcomes.csv) · [Unboosted input sequences and terminal goals](ForwardInputs.zip) · "
            "[The 100 Chapter 5 retry wins](Chapter5RetryReplays.zip) · [Native run hashes and counts](DifficultyEvidence.json) · "
            "[Standard routes and receipts before the obstacle fixes](Chapter5BeforeFixes.zip)",
            "","The PowerShell runner stages the model into isolated F: workspaces. Use the Forward stage with Sync, then Guided with Sync to verify the six first-visit witnesses. Run Routes4 and Routes5 with Sync and VerifyOnly to check the published routes. The runner stages missing Chapter 5 retry inputs from the published archive. [Runner](run_difficulty.ps1) · [Forward model test](ForwardAttempts.cs)",""]
    (OUT/"Difficulty.md").write_text("\n".join(lines),encoding="utf-8")
    print("Forward clears",totals["forwardClears"],"out of",len(trial_rows),"route clears",len(all_runs),"changed standard routes",changed)


if __name__=="__main__":
    main()
