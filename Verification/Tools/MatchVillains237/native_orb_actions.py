"""Offline candidates for explicitly opted-in strict Orb swaps only.

No input, capture, device calls or authorization. The caller must opt in and
recheck endpoints before transport. Visible colors rank adjacent gem choices;
targets, cascades, damage and outcomes are not simulated.
"""
from __future__ import annotations

import math

from analyze_board import GEMS
from play_visual_moves import POWER_SYMBOLS, board_actions


NON_ORB_POWER_TYPES = frozenset(("RocketV", "RocketH", "TNT", "Flyer", "LuckySnitch"))


def orb_actions(board, confidence, geometry, power_cells):
    """Return only adjacent gem-to-Orb swaps or exactly-one-Orb power combos.

    ``power_cells`` maps zero-based (row, column) to strict accepted appearance
    records. Recognition provenance and native opt-in remain the caller's gates.
    Inputs are left unchanged. Malformed grid/geometry raises ValueError;
    unrecognized, low-confidence or inconsistent endpoints yield no candidates.
    """
    if (not board or not board[0] or any(len(row) != len(board[0]) for row in board)
            or len(confidence) != len(board)
            or any(len(row) != len(board[0]) for row in confidence)):
        raise ValueError("Rectangular board/confidence grids must agree")
    rows, cols = len(board), len(board[0])
    for name in ("x0", "y0", "dx", "dy"):
        value = geometry.get(name)
        if not isinstance(value, (float, int)) or not math.isfinite(value):
            raise ValueError("Finite grid geometry required")
    if geometry["dx"] <= 0 or geometry["dy"] <= 0:
        raise ValueError("Positive cell pitch required")
    minimum = geometry.get("min_confidence", .90)
    if not isinstance(minimum, (float, int)) or not math.isfinite(minimum) or not 0 <= minimum <= 1:
        raise ValueError("Valid minimum confidence required")

    def certain(value):
        return (isinstance(value, (float, int)) and math.isfinite(value)
                and minimum <= value <= 1)

    excluded = {tuple(cell) for cell in geometry.get("excluded_cells", [])}
    avoided = {tuple(cell) for cell in geometry.get("avoided_cells", [])}

    def allowed(cell):
        return (isinstance(cell, tuple) and len(cell) == 2
                and all(type(n) is int for n in cell)
                and 0 <= cell[0] < rows and 0 <= cell[1] < cols
                and cell not in excluded | avoided)

    strict = {}
    for cell, power in power_cells.items():
        if not allowed(cell) or not isinstance(power, dict):
            continue
        kind = power.get("type")
        r, c = cell
        if (isinstance(kind, str) and kind in NON_ORB_POWER_TYPES | {"Orb"}
                and power.get("accepted") is True and power.get("accepted_tier") == "strict"
                and board[r][c] == POWER_SYMBOLS[kind]
                and certain(power.get("confidence")) and certain(confidence[r][c])):
            strict[cell] = power
    if not any(power["type"] == "Orb" for power in strict.values()):
        return []

    g = dict(geometry, min_confidence=minimum, power_activation_policy="gem_to_power")
    safe_confidence = [[value if certain(value) else 0. for value in row] for row in confidence]
    result = []
    for move in board_actions(board, safe_confidence, g, strict):
        origin, destination = tuple(move.get("from_cell", ())), tuple(move.get("to_cell", ()))
        if (not allowed(origin) or not allowed(destination)
                or sum(abs(a-b) for a, b in zip(origin, destination)) != 1):
            continue
        if move.get("action") == "known_power_gem_swap":
            r, c = origin
            power = strict.get(destination, {})
            if (power.get("type") != "Orb" or move.get("power_types") != ["Orb"]
                    or board[r][c] not in GEMS or not certain(confidence[r][c])
                    or move.get("from_gem_color") != board[r][c]):
                continue
        elif move.get("action") == "known_power_combo":
            kinds = [strict.get(cell, {}).get("type") for cell in (origin, destination)]
            if (kinds.count("Orb") != 1 or move.get("power_types") != kinds
                    or next(kind for kind in kinds if kind != "Orb") not in NON_ORB_POWER_TYPES):
                continue
        else:
            continue
        result.append(move)
    return result
