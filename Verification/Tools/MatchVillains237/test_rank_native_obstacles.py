"""Offline action-ranking examples; no device or gameplay validation."""
import copy
import unittest

from rank_native_obstacles import prioritize


class ObstacleRankingTests(unittest.TestCase):
    def test_adjacent_violet_match_beats_remote_three(self):
        board = [["B", "G", "R", "V"], ["B", "B", "B", "V"]]
        remote = dict(action="ordinary_swap", from_cell=[0, 0], matched_cells=[[0, 0]],
                      adjacent_crate_cells=[], heuristic_score=3, confidence=.99)
        contact = {**copy.deepcopy(remote), "from_cell": [1, 0], "matched_cells": [[1, 2]]}
        ranked = prioritize(board, [remote, contact])
        self.assertEqual(ranked[0], contact)
        self.assertEqual(contact["native_obstacle_priority"]["potential_contacts"],
                         [dict(cell=[1, 3], appearance="V")])

    def test_remote_rocket_does_not_outrank_direct_contact_rocket(self):
        board = [["PV", "PV", "B"], ["B", "V", "V"]]
        rockets = [dict(action="known_power_tap", from_cell=[0, c], power_types=["RocketV"],
                        heuristic_score=0, confidence=.99) for c in (0, 1)]
        self.assertEqual(prioritize(board, rockets)[0]["from_cell"], [0, 1])

    def test_mixed_crates_and_violets_keep_their_appearance_labels(self):
        board = [["C", "A", "V"], ["B", "B", "B"]]
        move = dict(action="ordinary_swap", from_cell=[1, 0], matched_cells=[[1, 0], [1, 1], [1, 2]],
                    adjacent_crate_cells=[[0, 0], [0, 1]], heuristic_score=19, confidence=.99)
        prioritize(board, [move])
        self.assertEqual([v["appearance"] for v in move["native_obstacle_priority"]["potential_contacts"]],
                         ["C", "A", "V"])


if __name__ == "__main__":
    unittest.main()
