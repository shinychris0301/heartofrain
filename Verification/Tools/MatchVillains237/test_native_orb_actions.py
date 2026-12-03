"""Pure candidate regressions; no device, window or input calls."""
import copy
import unittest

from native_orb_actions import orb_actions


def power(kind="Orb", **changes):
    return dict(type=kind, accepted=True, accepted_tier="strict", confidence=.99, **changes)


class OrbActionTests(unittest.TestCase):
    def candidates(self, board, powers, confidence=None, **geometry):
        confidence = confidence if confidence is not None else [[.99] * len(row) for row in board]
        return orb_actions(board, confidence, dict(x0=90, y0=508, dx=90, dy=90, **geometry), powers)

    def test_adjacent_ordinary_gem_swaps_into_orb(self):
        moves = self.candidates([["PO", "G"]], {(0, 0): power()})
        self.assertEqual(len(moves), 1)
        self.assertEqual(moves[0]["action"], "known_power_gem_swap")
        self.assertEqual(moves[0]["from_cell"], [0, 1])
        self.assertEqual(moves[0]["to_cell"], [0, 0])
        self.assertEqual(moves[0]["from_pixel"], [180, 508])
        self.assertEqual(moves[0]["power_types"], ["Orb"])
        self.assertEqual(moves[0]["activation_policy"], "gem_to_power")

    def test_all_known_non_orb_adjacent_power_types(self):
        for kind, symbol in (("RocketV", "PV"), ("RocketH", "PH"), ("TNT", "PT"),
                             ("Flyer", "PF"), ("LuckySnitch", "PL")):
            for board, powers in [([["PO", symbol]], {(0, 0): power(), (0, 1): power(kind)}),
                                  ([[symbol], ["PO"]], {(0, 0): power(kind), (1, 0): power()})]:
                moves = self.candidates(board, powers)
                self.assertEqual(len(moves), 1)
                self.assertEqual(moves[0]["action"], "known_power_combo")
                self.assertEqual(moves[0]["power_types"].count("Orb"), 1)

    def test_no_diagonal_or_distant_combo(self):
        for board, powers in [([["PO", "X", "PT"]], {(0, 0): power(), (0, 2): power("TNT")}),
                              ([["PO", "X"], ["X", "PT"]], {(0, 0): power(), (1, 1): power("TNT")})]:
            self.assertEqual(self.candidates(board, powers), [])

    def test_no_orb_orb_or_orb_tap(self):
        self.assertEqual(self.candidates([["PO", "PO"]], {(0, 0): power(), (0, 1): power()}), [])
        self.assertEqual(self.candidates([["PO"]], {(0, 0): power()}), [])

    def test_unknown_or_wrong_endpoint_cannot_activate(self):
        for board in ([["?", "G"]], [["PT", "G"]], [["PO", "?"]], [["PO", "C"]]):
            self.assertEqual(self.candidates(board, {(0, 0): power()}), [])
        self.assertEqual(self.candidates([["PO", "PT"]], {(0, 0): power()}), [])
        self.assertEqual(self.candidates([["PO", "PT"]], {(0, 0): power(), (0, 1): power("Flyer")}), [])

    def test_unaccepted_fallback_and_low_confidence_power_reject(self):
        for changes in ({"accepted": False}, {"accepted_tier": "fallback_high_margin"},
                        {"confidence": .89}, {"confidence": float("nan")}):
            p = power(); p.update(changes)
            self.assertEqual(self.candidates([["PO", "G"]], {(0, 0): p}), [])
        p = power("TNT"); p["accepted_tier"] = "fallback"
        self.assertEqual(self.candidates([["PO", "PT"]], {(0, 0): power(), (0, 1): p}), [])

    def test_low_unknown_or_nonfinite_gem_confidence_reject(self):
        for value in (.89, float("nan"), float("inf"), None):
            self.assertEqual(self.candidates([["PO", "G"]], {(0, 0): power()}, [[.99, value]]), [])

    def test_no_unrelated_ordinary_or_power_actions(self):
        board = [["PO", "G", "X", "PT", "PV"], ["X", "X", "X", "B", "R"]]
        moves = self.candidates(board, {(0, 0): power(), (0, 3): power("TNT"), (0, 4): power("RocketV")})
        self.assertEqual(len(moves), 1)
        self.assertEqual(moves[0]["power_types"], ["Orb"])
        self.assertEqual(self.candidates([["PT", "PV"]], {(0, 0): power("TNT"), (0, 1): power("RocketV")}), [])

    def test_excluded_and_avoided_endpoints_reject(self):
        for key in ("excluded_cells", "avoided_cells"):
            for cell in ([0, 0], [0, 1]):
                self.assertEqual(self.candidates([["PO", "G"]], {(0, 0): power()}, **{key: [cell]}), [])

    def test_inputs_and_existing_activation_policy_unchanged(self):
        args = ([["PO", "G"]], [[.99, .99]], dict(x0=90, y0=508, dx=90, dy=90,
                power_activation_policy="held_tap"), {(0, 0): power()})
        before = copy.deepcopy(args)
        self.assertEqual(len(orb_actions(*args)), 1)
        self.assertEqual(args, before)

    def test_malformed_geometry_or_grids_raise(self):
        for args in (([], [], {}, {}), ([["PO"]], [], {}, {}),
                     ([["PO"]], [[.99]], dict(x0=90, y0=508, dx=0, dy=90), {})):
            with self.assertRaises(ValueError): orb_actions(*args)


if __name__ == "__main__":
    unittest.main()
