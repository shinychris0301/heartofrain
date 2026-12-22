"""Build a local gallery from original journal-verified event captures."""
from pathlib import Path
import hashlib
import html
import json
import os

ROOT=Path(__file__).resolve().parents[3]
BASE=ROOT/'Verification/Evidence/MatchVillains237'
OUT=BASE/'Derived/Campaign501_600'
items=[
 ('IcyBlocks_542Lives_after','Icy Blocks','51 earned cubes; Stage 1 costs 25. First advertised lives reward requires 975 points.'),
 ('IcyBlocks_Stage1_Board','Icy Blocks','Seven-by-seven grid and moving conveyor; timer began at 90 seconds, stage target 650 points.'),
 ('IcyStage1_Result','Icy Blocks','The run returned at score zero, cube balance 26 and 0/975. No reward granted.'),
 ('Lives542_AdOutcome','Lives','One ad request left the zero-lives dialog unchanged. No ad grant verified.'),
 ('VillainPass_Free23Revealed','Villain Pass','Claimed free stage-23 pack: Hover Style, Record Spin and Tree Haul.'),
 ('TaskStation_Day7PaintClaim_after','Task Station','Completed Paint 7 Times task changed to claimed; advertised 20 scrolls and 150 paint tokens.'),
 ('PaintTrail_542Balance','Paint Trail','506 earned tokens; final painting costs 400. Stages 8 and 9 already checked.'),
 ('PaintTrail_CompletedReturn_after','Paint Trail','Final earned reward shows Rocket x5, TNT x5, Orb x5, six-card pack and 2000 coins.'),
 ('PaintTrail_GrandPackContents','Collection','Six revealed cards; Three Pairs, We are Inside and Crystal Globe marked new.'),
 ('Lives542_EarnedRefillOptions_after','Paint Trail','Reset painting cycle at stage 1/10 with 106 tokens; next painting costs 100.'),
 ('Lives542_RefillDialog_after','Lives','Wallet 2875 after the 2000-coin grant. Native refill costs 900 earned coins.'),
 ('L542_A4_PrelevelAfterRefill_after','Starters','Home behind prelevel shows five full lives and 1975 coins. Five of each earned starter are available.'),
 ('L542_A4_SelectOrb_after','Starters','All three selected checks before attempt 4 Play; one each Rocket, TNT and Orb.'),
 ('Home542_FreshSession','Lives','After attempts 4 and 5, fresh Home 542 shows three lives and 1975 coins.'),
 ('L542_A6_TerminalReview','Continue','Attempt 6 base budget exhausted with one Egg and five Confetti. Offer: 15 moves for 900 coins.'),
 ('L542_A6_EarnedContinue900_15Moves_after','Continue','Same attempt after accepting the earned 900-coin Continue: 15 added moves; total available budget 33.'),
 ('L543_A2_OutcomeCheck','Continue','Level 543 retry 2 exhausted 16 moves with two Sculptures and six Soil. The offer is five moves for 900 earned coins.'),
 ('L543_A2_EarnedContinue900_5Moves_after','Continue','Same attempt after the earned Continue: five added moves, total available budget 21.'),
 ('ChallengersCup_Home544Inspect_after','Challengers Cup','Free Join button shows an unlimited-heart symbol; advertised grand prize remains unclaimed.'),
 ('ChallengersCup_Home544Rules_after','Challengers Cup','Native rules: activate powers and clear levels on a first try. No scoring formula independently measured.'),
 ('ChallengersCup_Home544Settled','Challengers Cup','Joined eight-entry bracket with a ten-minute quarter final. Displayed participant identities and backend are unverified.'),
 ('ChallengersCup_Home544Return_after','Challengers Cup','Returned Home 544 shows 29:07 unlimited lives and unchanged 209 coins, confirming the approximate 30-minute free entry grant.'),
 ('L548_CurrentOutcomeReview','Lives','Attempt 3 lost with 27 Ghosts remaining. Zero lives, disabled stored-life option and 06:15 regeneration timer; 301 coins below the 900 refill cost.'),
 ('L548_PaintTrailBalanceReview','Paint Trail','New cycle stage 1: 116 earned tokens, 100 paint cost, advertised Rocket x3.'),
 ('L548_PaintRewardReview','Paint Trail','Stage 1 checked, 16 tokens remain and stage 2 costs 250. Reward presentation follows leaving this screen.'),
 ('L548_PaintRocketGrantReview','Paint Trail','Native claim screen explicitly shows Rocket x3.'),
 ('L548_ClaimEarnedThreeRockets_after','Lives','Claim returned Home 548 with one regenerated life and a new 29:38 timer; wallet unchanged at 301. Regeneration is distinct from the Rocket grant.'),
 ('L548_TeamDuelReview','Team Duel','Round 3 score 555 versus 345, 38 gloves, 0/40 Rocket milestone and a chain-breaking tutorial. No participant interaction performed.'),
 ('Continuous_L548_SelectOwned_Rocket_after','Starters','A source-pinned positive Rocket stock badge was selected before attempt 4; TNT and Orb remain unavailable.'),
 ('Home548_BigCatchResourceReview_after','Big Catch','Win milestones advertise earned rewards behind 0.99 EUR activation. No activation selected.'),
 ('Home548_BingoResourceReview_after','Bingo Hack','Prize grid advertises row or column coin doubling behind 0.99 EUR activation. No activation selected.'),
 ('Home548_SeasonalSettledReview','Shrink Inc','134 earned event tokens and four empty partner slots. No invitation sent.'),
 ('Home548_SeasonalRules_after','Shrink Inc','Tutorial describes inviting friends and earning event tokens through level wins. Recorded UI terms; backend not verified.'),
 ('Home548_CollectionSettledOpen_after','Collection','73/135 cards; two checked completed sets and 205 duplicate Card Sparks.'),
 ('Home548_DuplicateExchangeReview_after','Collection','Spark Chest costs are 100, 250 and 500. Current 205 supports the first tier.'),
 ('Home548_SparkExchangeOutcomeReview','Collection','Native automatic duplicate selection totals 100/100 before confirmation.'),
 ('Home548_ClaimEarnedSparkChest_after','Collection','First-tier chest reveals one Rocket, one TNT and a three-card pack; no lives shown.'),
 ('Home548_SparkPackRevealed','Collection','Pack reveals Dinner Spread, Tree Haul and Tangled, without new-card markers.'),
 ('Home548_ShopBottomResourceReview_after','Shop','Catalogue ends in paid coin packs. No free claim observed in this reviewed catalogue.'),
 ('Home548_Icy25TokenSettledReview','Icy Blocks','36 earned cubes, Stage 1 entry costs 25; first advertised life reward requires 975 points.'),
 ('Home548_IcyLiveScoreReview','Icy Blocks','Timed run scored 443/650 at time-up. 300-coin thirty-second extension declined.'),
 ('Home548_IcyFinalResultReview','Icy Blocks','Return shows 11 cubes, best score zero and 0/975. Failed-stage score 443 did not persist into this visible reward track.'),
 ('Home548_SecondSparkBalanceReview_after','Collection','109 remaining duplicate Sparks before a second 100-Spark chest.'),
 ('Home548_OpenSecondEarnedSparkChest_after','Collection','Second first-tier chest again reveals one Rocket, one TNT and three-card pack. Two samples do not establish a fixed reward distribution.'),
 ('Home548_SecondSparkPackRevealed','Collection','Crystal Globe, Snow Tracks and Bauble Choice, without new-card markers.'),
 ('Continuous_L548_OpenPrelevel_after','Starters','Before attempt 6 the fresh source visibly shows Rocket stock 3 and TNT stock 1. Their glyphs missed the existing pins, so neither was selected. Added reviewed poses later passed offline controls.'),
 ('L548_A6_ChangedAd15ContinueRequest_after','Continue','Attempt 6 ended with 16 Ghosts. New +15 ad offer returned unchanged without granting moves; 301 coins below 900 Continue cost.'),
 ('Home548_ResourceBlockedFinalCheckpoint','Lives','Saved Home 548: zero lives, 301 coins and next life in 15:19 at 13:59:23 UTC. Attempt 7 next; level 600 remains outstanding.'),
]
captures={}
for boot in ('0b537788-bb53-488d-a495-66d4bdfcfd5b','42b5edaf-242b-4023-a06e-4a99edba5d8e','5d24189a-5a61-4194-a4ad-0c382164501c','bfa2e8d3-0770-4172-bbeb-716683366df9'):
    epoch=BASE/'ADBBlueStacks'/f'Boot_{boot}'
    for line in (epoch/'Actions.jsonl').read_text(encoding='utf-8').splitlines():
        row=json.loads(line)
        if row.get('phase')=='capture':
            captures[row['label']]=(epoch,row)
records=[]
for label,group,caption in items:
    epoch,row=captures[label]
    path=epoch/row['file']
    digest=hashlib.sha256(path.read_bytes()).hexdigest()
    assert digest==row['sha256'],label
    records.append(dict(label=label,group=group,caption=caption,utc=row['utc'],
                        file=path.relative_to(ROOT).as_posix(),sha256=digest))
(OUT/'Events542.json').write_text(json.dumps(dict(scope='Original native Android UI evidence. Advertisements and grants are distinguished; no real-money transaction.',screens=records),indent=2)+'\n',encoding='utf-8')
cards=[]
for record in records:
    link=html.escape(os.path.relpath(ROOT/record['file'],OUT).replace('\\','/'),quote=True)
    cards.append(f'<article data-search="{html.escape((record["group"]+" "+record["caption"]).lower(),quote=True)}"><h2>{html.escape(record["group"])}</h2><a href="{link}"><img loading="lazy" src="{link}" alt="Original {html.escape(record["label"],quote=True)}"></a><p>{html.escape(record["caption"])}</p><small>{html.escape(record["utc"])}<br>SHA-256 {record["sha256"]}</small></article>')
page='''<!doctype html><meta charset="utf-8"><title>Match Villains: earned events at levels 542–548</title>
<style>body{font:16px system-ui;margin:24px;background:#f5f5f8;color:#202030}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:18px}article{background:white;padding:16px;border:1px solid #ddd;border-radius:10px}img{width:100%;max-height:620px;object-fit:contain}h2{font-size:18px}small{overflow-wrap:anywhere;color:#555}input{padding:10px;width:min(90%,560px);margin-bottom:20px}</style>
<h1>Earned resources and events at levels 542–548</h1><p>13 December 2026 UTC. Original Android screenshots, verified against the input journal. The 600-level objective is still in progress.</p><p><a href="README.md">Research notes</a> · <a href="Events542.json">Sources and hashes</a> · <a href="StudyIndex.html">Campaign index</a></p><input id="filter" aria-label="Filter event evidence" placeholder="Filter by event or observation"><main>'''+''.join(cards)+'''</main><script>document.getElementById('filter').addEventListener('input',e=>{let q=e.target.value.toLowerCase();document.querySelectorAll('article').forEach(a=>a.hidden=!a.dataset.search.includes(q))})</script>'''
(OUT/'Events542.html').write_text(page,encoding='utf-8')
print(json.dumps(dict(screens=len(records),source_hashes_verified=True,gallery=(OUT/'Events542.html').relative_to(ROOT).as_posix())))
