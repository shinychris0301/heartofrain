"""Known-action shape/color-count guidance when the HUD goal is not modeled.

Ranking only: no goal, actor, collection, damage or completion inference.
"""


def prioritize(moves):
    for move in moves:
        action = move.get("action", "ordinary_swap")
        if action == "known_power_combo":
            score = 1000+move["heuristic_score"]
        elif action == "known_power_gem_swap":
            color = move.get("from_gem_color")
            score = 600+move.get("visible_color_counts", {}).get(color, 0)
        elif action == "known_power_tap":
            score = 250+move["heuristic_score"]
        else:
            score = move["heuristic_score"]
        move["shape_planning_priority"] = dict(score=score,
            qualification="Existing known-action/shape and visible color-count guidance only; HUD goals, collection, effects and outcome are not modeled")
    return sorted(moves, key=lambda m: (-m["shape_planning_priority"]["score"], -m["confidence"], m["from_cell"]))
