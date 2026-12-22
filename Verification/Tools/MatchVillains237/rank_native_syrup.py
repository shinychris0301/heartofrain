"""Visible floor-expansion planning, never hidden floor or damage simulation."""
from play_visual_moves import visible_syrup_corners


def covered_cells(hsv, geometry, cells):
    return {cell for cell in cells if visible_syrup_corners(
        hsv, geometry["x0"] + cell[1]*geometry["dx"],
        geometry["y0"] + cell[0]*geometry["dy"], geometry) >= 2}


def prioritize(hsv, board, geometry, moves, *, visible_covered=None):
    rows,cols = len(board),len(board[0])
    active = {(r,c) for r,row in enumerate(board) for c,v in enumerate(row) if v != "#"}
    covered = covered_cells(hsv,geometry,active) if visible_covered is None else visible_covered & active
    def proximity(kind,cell):
        r,c = cell
        if kind == "RocketV":return {(y,c) for y in range(rows)} & active
        if kind == "RocketH":return {(r,x) for x in range(cols)} & active
        radius = 2 if kind == "TNT" else 1
        return {(y,x) for y in range(max(0,r-radius),min(rows,r+radius+1))
                for x in range(max(0,c-radius),min(cols,c+radius+1))} & active
    for move in moves:
        action = move.get("action","ordinary_swap")
        endpoints = [tuple(move["from_cell"])] + ([tuple(move["to_cell"])] if "to_cell" in move else [])
        matched = {tuple(cell) for cell in move.get("matched_cells",[])}
        area = set(matched)
        kinds = move.get("power_types",[])
        orb_color_swap = action == "known_power_gem_swap" and kinds == ["Orb"]
        if orb_color_swap:
            area |= {(r,c) for r,row in enumerate(board) for c,value in enumerate(row)
                     if value == move.get("from_gem_color")}
        else:
            for kind,cell in zip(kinds,endpoints):area |= proximity(kind,cell)
        involved = (set(endpoints)|matched|(area if orb_color_swap else set())) & covered
        # For a pair, look at both visible lanes/proximities. This is a ranking
        # proxy only; neither combo footprint nor activation origin is inferred.
        new = (area & active)-covered
        remote = bool(involved and any(kind in ("Flyer","LuckySnitch") for kind in kinds) and active-covered)
        setup = len(matched) + (6 if any(shape in ("H4","V4","square") for shape in move.get("shapes",[])) else 0)
        score = ((1000+60*len(new)+20*int(remote)) if involved and (new or remote) else 0) + setup
        if action == "known_power_combo" and involved and new:score += 40
        crates = {(r,c) for r,c in area if board[r][c] in ("C","A")}
        crates |= {tuple(cell) for cell in move.get("adjacent_crate_cells",[])}
        reviewed = {(r,c) for r,c in area if board[r][c] == "U"}
        reviewed |= {(r+dr,c+dc) for r,c in matched for dr,dc in ((-1,0),(1,0),(0,-1),(0,1))
                     if 0<=r+dr<rows and 0<=c+dc<cols and board[r+dr][c+dc] == "U"}
        score += 32*(len(crates)+len(reviewed))
        move["syrup_expansion_priority"] = dict(score=score,visible_covered_involvement=[list(c) for c in sorted(involved)],
            potential_uncovered_cells=[list(c) for c in sorted(new)],remote_opportunity_unmodeled=remote,
            potential_crate_contacts=[list(c) for c in sorted(crates)],
            potential_reviewed_blocker_contacts=[list(c) for c in sorted(reviewed)],
            qualification="Screenshot corner/line/proximity ranking only; hidden floor, actual propagation, combo/flight targets and damage are not predicted")
    return sorted(moves,key=lambda m:(-m["syrup_expansion_priority"]["score"],-m["confidence"],m["from_cell"]))
