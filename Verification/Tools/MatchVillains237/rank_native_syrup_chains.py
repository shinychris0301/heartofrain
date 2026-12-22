"""Bounded visible-power chain opportunities, never effect simulation.

Ranks only candidates already admitted by the native controller. The frozen board
can suggest a line touching a known power, but neither its later position nor
activation, order, target, propagation, damage or result is predicted.
"""
from __future__ import annotations

from rank_native_syrup import covered_cells, prioritize as original_prioritize


_POWER_TYPES = {"PH": "RocketH", "PV": "RocketV", "PT": "TNT",
                "PF": "Flyer", "PL": "LuckySnitch"}


def prioritize(hsv, board, geometry, moves, *, visible_covered=None):
    # The original ranker owns baseline membership and tie ordering. Keep its
    # returned sequence even if its implementation later filters or reorders it.
    if visible_covered is None:
        baseline = original_prioritize(hsv, board, geometry, moves)
    else:
        baseline = original_prioritize(hsv, board, geometry, moves, visible_covered=visible_covered)
    if not baseline:
        return baseline
    rows, cols = len(board), len(board[0])
    active = {(r, c) for r, row in enumerate(board) for c, symbol in enumerate(row)
              if symbol != "#"}
    covered = covered_cells(hsv, geometry, active) if visible_covered is None else visible_covered & active
    powers = {cell: _POWER_TYPES[board[cell[0]][cell[1]]]
              for cell in active if board[cell[0]][cell[1]] in _POWER_TYPES}

    def proxy(kind, cell):
        r, c = cell
        if kind == "RocketV":
            return {(y, c) for y in range(rows)} & active
        if kind == "RocketH":
            return {(r, x) for x in range(cols)} & active
        if kind not in ("TNT", "Flyer", "LuckySnitch"):
            return set()  # Orb has no invented local or remote footprint.
        radius = 2 if kind == "TNT" else 1
        return {(y, x) for y in range(max(0, r-radius), min(rows, r+radius+1))
                for x in range(max(0, c-radius), min(cols, c+radius+1))} & active

    for move in baseline:
        base = move["syrup_expansion_priority"]
        action = move.get("action", "ordinary_swap")
        endpoints = {tuple(move["from_cell"])}
        if "to_cell" in move:
            endpoints.add(tuple(move["to_cell"]))
        kinds = move.get("power_types", [])
        areas = set()
        if action == "known_power_gem_swap" and kinds == ["Orb"]:
            areas = {cell for cell in active
                     if board[cell[0]][cell[1]] == move.get("from_gem_color")}
        elif action in ("known_power_tap", "known_power_combo"):
            ordered = [tuple(move["from_cell"])]
            if "to_cell" in move:
                ordered.append(tuple(move["to_cell"]))
            for kind, cell in zip(kinds, ordered):
                areas |= proxy(kind, cell)

        # At most two contact links on the unchanged screenshot. Only a known
        # power visibly on syrup contributes new-floor opportunity; a hypothetical
        # future spread never creates another covered source.
        seen = set(endpoints)
        contacts, covered_contacts, new = set(), set(), set()
        for _ in range(2):
            reached = (set(powers) & areas) - seen
            if not reached:
                break
            seen |= reached
            contacts |= reached
            areas = set()
            for cell in reached:
                area = proxy(powers[cell], cell)
                areas |= area
                if cell in covered:
                    covered_contacts.add(cell)
                    new |= area - covered
        base_new = {tuple(cell) for cell in base["potential_uncovered_cells"]}
        extra = new - base_new
        # A capped ranking preference, not an expected removal/spread count.
        bonus = min(1200, 60*len(extra) + 80*len(covered_contacts))
        if extra and not base["visible_covered_involvement"]:
            bonus += 1000
        move["syrup_chain_priority"] = dict(
            score=base["score"]+bonus, original_score=base["score"], bonus=bonus,
            visible_power_contact_cells=[list(c) for c in sorted(contacts)],
            visibly_covered_power_contact_cells=[list(c) for c in sorted(covered_contacts)],
            extra_potential_uncovered_cells=[list(c) for c in sorted(extra)],
            maximum_snapshot_contact_links=2,
            qualification="Frozen screenshot, bounded line/proximity contact ranking only. No activation/order, hidden floor, future movement, actual propagation, combo footprint, remote flight, damage or outcome prediction.")
    # Stable sorting preserves the original ranker's complete order whenever
    # the augmented scores tie; there is no second candidate or endpoint path.
    return sorted(baseline, key=lambda move: -move["syrup_chain_priority"]["score"])
