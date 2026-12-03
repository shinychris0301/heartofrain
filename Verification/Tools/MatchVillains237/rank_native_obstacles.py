"""Visible C/A/V planning contacts; no damage, durability or removal simulation."""
from __future__ import annotations


def prioritize(board, moves):
    rows, cols = len(board), len(board[0])
    targets = {(r, c) for r, row in enumerate(board) for c, value in enumerate(row)
               if value in ("C", "A", "V", "U")}
    for move in moves:
        action = move.get("action", "ordinary_swap")
        contacts = set()
        if action == "ordinary_swap":
            contacts = {(r+dr, c+dc) for r, c in move.get("matched_cells", [])
                        for dr, dc in ((-1, 0), (1, 0), (0, -1), (0, 1))
                        if (r+dr, c+dc) in targets}
            setup = move["heuristic_score"]-8*len(move.get("adjacent_crate_cells", []))
            score = setup+24*len(contacts)
            method = "cardinal_contacts_plus_existing_shape_setup"
        elif action == "known_power_gem_swap" and move.get("power_types") == ["Orb"]:
            color = move.get("from_gem_color")
            color_cells = {(r,c) for r,row in enumerate(board) for c,value in enumerate(row) if value == color}
            contacts = {(r+dr,c+dc) for r,c in color_cells for dr,dc in ((-1,0),(1,0),(0,-1),(0,1))
                        if (r+dr,c+dc) in targets}
            score = 24+min(20,len(color_cells))+24*len(contacts)
            method = "selected_ordinary_color_adjacency_proxy"
        elif action == "known_power_tap":
            r, c = move["from_cell"]
            kind = move["power_types"][0]
            if kind == "RocketV":
                footprint = {(y, c) for y in range(rows)}
            elif kind == "RocketH":
                footprint = {(r, x) for x in range(cols)}
            elif kind == "TNT":
                footprint = {(y, x) for y in range(max(0, r-2), min(rows, r+3))
                             for x in range(max(0, c-2), min(cols, c+3))}
            else:
                footprint = {(r+dr, c+dc) for dr, dc in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1))}
            contacts = footprint & targets
            score = (20 if kind in ("Flyer", "LuckySnitch") else 6)+32*len(contacts)
            method = "drawn_lane_area_or_local_cross_proxy"
        else:
            score = move.get("native_planning_score", move["heuristic_score"])
            method = "existing_combo_priority_effect_unmodeled"
        move["native_obstacle_priority"] = dict(
            score=score, method=method,
            potential_contacts=[dict(cell=[r, c], appearance=board[r][c]) for r, c in sorted(contacts)],
            qualification="Appearance-only planning. V/C/A/U stay unswappable; U patches are not actor counts. No damage, HP, footprint, remote flight, cascade or removal prediction.")
    return sorted(moves, key=lambda m: (-m["native_obstacle_priority"]["score"],
                                         -m["confidence"], m["from_cell"]))
