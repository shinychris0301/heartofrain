"""Offline menu-controller restrictions, without device or window calls."""
import unittest

import play_native_moves as core
from advance_native import MenuRunner


class Adapter:
    def __init__(self, pages):
        self.pages = iter(pages)
        self.requests = []
    def rotate_before_action(self, _):
        return None
    def capture(self, _):
        try:
            return next(self.pages)
        except StopIteration:
            raise core.StopNative("No more offline frames") from None
    def call(self, args):
        self.requests.append(args)
        return {"file": "retained_after.png"}


class Inspector:
    def home(self, page):
        if page != "home":
            raise ValueError("Not the reviewed Home")
        return {"page": page}
    def prelevel(self, page):
        if page != "prelevel":
            raise ValueError("Wrong level, modal or Play page")
        return {"page": page}


class MenuRunnerTests(unittest.TestCase):
    def test_open_only_never_presses_play_and_returns_for_starter_review(self):
        adapter=Adapter(["home","home"])
        result=MenuRunner(adapter,Inspector(),lambda _:None,sleep=lambda _:None).run("offline",open_only=True)
        self.assertEqual(len(adapter.requests),1)
        self.assertEqual(result["status"],"home_transport_completed_review_prelevel_after")
    def run_pages(self, pages):
        adapter = Adapter(pages)
        result = MenuRunner(adapter, Inspector(), lambda _: None, sleep=lambda _: None).run("offline")
        return result, adapter.requests

    def test_verified_pages_issue_only_the_two_fixed_navigation_taps(self):
        result, requests = self.run_pages(["home", "home", "prelevel", "prelevel"])
        self.assertEqual([r[:3] for r in requests], [["tap", 450, 1280], ["tap", 450, 1050]])
        self.assertEqual([r[4] for r in requests],[2,6])
        self.assertEqual(result["observer_completed_requests"], 2)
        self.assertIn("review_gameplay_after", result["status"])

    def test_unknown_home_or_overlay_prevents_all_menu_input(self):
        result, requests = self.run_pages(["modal"]*7)
        self.assertEqual(requests, [])
        self.assertEqual(result["status"], "stopped_for_review")

    def test_wrong_prelevel_cannot_press_play(self):
        result, requests = self.run_pages(["home", "home"]+["wrong_level"]*7)
        self.assertEqual(len(requests), 1)
        self.assertEqual(result["stage"], "prelevel")

    def test_one_matching_sample_after_modal_does_not_suffice(self):
        _, requests = self.run_pages(["home", "modal", "home", "modal", "home", "modal", "home"])
        self.assertEqual(requests, [])


if __name__ == "__main__":
    unittest.main()
