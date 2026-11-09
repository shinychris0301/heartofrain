"""Offline planning checks only: no Windows API, recorder or input calls."""
from copy import deepcopy
import datetime as dt
import hashlib
import json
from pathlib import Path

import play_visual_moves as play


def run():
    checks=[]
    def check(name,condition):
        if not condition:
            raise AssertionError(name)
        checks.append(name)
    def ordinary(shapes,score,matched=((2,2),(2,3),(2,4))):
        return dict(action="ordinary_swap",from_cell=[2,2],to_cell=[3,2],confidence=.95,
                    shapes=shapes,matched_cells=list(map(list,matched)),heuristic_score=score)
    def power(kind,origin=(2,2),destination=None):
        result=dict(action="known_power_gem_swap" if destination else "known_power_tap",
                    from_cell=list(origin),confidence=.95,power_types=[kind],heuristic_score=300)
        if destination:
            result["to_cell"]=list(destination)
        return result
    board=[list("GGGGG") for _ in range(5)]
    moves=[power("RocketH"),power("TNT"),ordinary(["H5"],25),ordinary(["square"],12)]
    play.prioritize_objective_contacts(board,{},moves)
    check("zero_contact_rocket_and_tnt_below_h5_and_square",
          [m.get("shapes") for m in moves[:2]]==[["H5"],["square"]])
    for cell,kind in zip(((0,0),(0,4),(4,0),(4,4)),("U","X","C","A")):
        board[cell[0]][cell[1]]=kind
    lane=power("RocketV",(2,0),(2,1));tnt=power("TNT");snitch=power("Flyer",(1,0))
    play.prioritize_objective_contacts(board,{},[lane,tnt,snitch])
    contacts=lambda move:{tuple(p["cell"]) for p in move["objective_contact_priority"]["potential_contacts"]}
    check("rocket_union_of_both_endpoint_lanes",contacts(lane)=={(0,0),(4,0)})
    check("tnt_radius2_contacts_all_four_blocked_appearances",contacts(tnt)=={(0,0),(0,4),(4,0),(4,4)})
    check("snitch_cardinal_local_only_no_remote_target_guess",contacts(snitch)=={(0,0)})
    match=ordinary(["H3"],3,((1,4),(1,3),(1,2)))
    play.prioritize_objective_contacts(board,{},[match])
    check("ordinary_match_counts_reviewed_x_contact",contacts(match)=={(0,4)})
    combo=dict(action="known_power_combo",from_cell=[2,2],to_cell=[2,3],confidence=.95,
               power_types=["RocketH","TNT"],heuristic_score=1000)
    play.prioritize_objective_contacts(board,{},[combo])
    check("existing_combo_priority_unchanged",combo["heuristic_score"]==1000)
    orb=power("Orb");orb["from_gem_color"]="G"
    play.prioritize_objective_contacts(board,{},[orb])
    check("orb_uses_only_visible_selected_color_adjacency",contacts(orb)=={(0,0),(0,4),(4,0),(4,4)})

    root=Path(__file__).resolve().parents[3]
    source=root/"Verification/Evidence/MatchVillains237/Windows/Screens/20261108T212621_660489600_L024_B02_AfterReview.png"
    source_hash=hashlib.sha256(source.read_bytes()).hexdigest()
    check("retained_l24_fixture_hash",source_hash=="b5fe60228b59b58e0bc8b8fb5eb8f4d09a35f7ff1f63b7cc1824a4dc09cca6d0")
    geometry=dict(rows=10,cols=8,x0=133,y0=277,dx=52.5,dy=52.1,radius=21,
                  power_activation_policy="gem_to_power",min_confidence=.85,
                  excluded_cells=[[r,c] for r,c in ((4,0),(4,1),(5,0),(5,1),(8,4),(8,5),(9,4),(9,5))],
                  avoided_cells=[[r,c] for r in (8,9) for c in (6,7)],
                  avoidance_reference=dict(file=str(source),sha256=source_hash))
    powers=play.KnownPowers(allow_fallback=True)
    hud=play.ReviewedHUD(source,(567,934))
    blocked=play.ReviewedUnknownCells(source,geometry,(567,934),.85,powers,"reviewed_obstacles",None,hud)
    original=play.inspect(source,geometry,set(),.85,powers,"reviewed_obstacles",None,blocked,hud)
    ranked_geometry={**geometry,"prefer_objective_contacts":True}
    ranked=play.inspect(source,ranked_geometry,set(),.85,powers,"reviewed_obstacles",None,blocked,hud)
    identity=lambda move:json.dumps({key:move.get(key) for key in
        ("action","from_cell","to_cell","from_pixel","to_pixel","power_types","activation_policy")},sort_keys=True)
    check("retained_fixture_candidate_identity_multiset_unchanged",
          sorted(map(identity,original["candidates"]))==sorted(map(identity,ranked["candidates"])))
    check("retained_fixture_board_matrix_unchanged",original["matrix"]==ranked["matrix"])
    check("default_rankings_have_no_new_annotations",all("objective_contact_priority" not in m for m in original["candidates"]))
    for move in ranked["candidates"]:
        play.validate_endpoints(move,ranked)
    check("every_ranked_fixture_endpoint_passes_existing_validator",True)
    # The Syrup preference remains a separate second pass over these same actions.
    both=deepcopy(ranked["candidates"])
    from PIL import Image
    import numpy as np
    play.prioritize_visible_syrup(np.asarray(Image.open(source).convert("HSV"),dtype=np.float32),geometry,both)
    check("syrup_second_pass_preserves_candidate_identity_multiset",
          sorted(map(identity,ranked["candidates"]))==sorted(map(identity,both)))
    import contextlib
    import io
    from unittest.mock import patch
    cases=(
        ["--prefer-objective-contacts"],
        ["--prefer-objective-contacts","--objective","villain_escape","--hud-reference",str(source),
         "--rows","4","--cols","9","--x0","106","--y0","665"],
    )
    for index,extra in enumerate(cases):
        with patch("sys.argv",["play_visual_moves.py","--hwnd","1","--pid","1","--title","offline",*extra]), \
             patch.object(play.observe,"ensure_input_method_allowed",return_value=None), \
             patch.object(play.observe,"WindowsAPI",side_effect=AssertionError("Unexpected live API")), \
             contextlib.redirect_stderr(io.StringIO()):
            try:
                play.main()
                raise AssertionError("Invalid opt-in CLI accepted")
            except SystemExit as error:
                check("opt_in_cli_rejects_before_windows_api_"+str(index),error.code==2)
    receipt=dict(status="passed",access_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
                 scope="Offline player planning; not Unity/device/native gameplay verification",
                 checks=checks,fixture=dict(file=str(source.relative_to(root)),sha256=source_hash,
                 candidates=len(original["candidates"]),first_default=original["candidates"][0],first_ranked=ranked["candidates"][0]),
                 limitations="Small synthetic cases plus one retained board; no calibrated play success, damage, health, remote target or RNG claim; live smoke pending")
    out=root/"Verification/Evidence/MatchVillains237/Setup/ObjectiveContactRankingValidation.json"
    out.write_text(json.dumps(receipt,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(dict(status="passed",checks=len(checks),fixture_candidates=len(original["candidates"]),receipt=str(out))))


if __name__=="__main__":
    run()
