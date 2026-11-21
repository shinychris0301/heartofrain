"""Guarded promotion of the tested FTUE JSON into the active Unity bindings.

The old JSON already exists in HOTR_LegacyLevels117 for saved attempts. This
does not deploy the separate backend catalog or publish an Android build.
"""

from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path

from build_campaign import OUTPUT, ROOT


ACTIVE = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
LEGACY = ROOT / "Unity/Assets/HeartOfTheRain/Resources/HOTR_LegacyLevels117"


def prior_draft_matches(current: bytes, proposed: bytes) -> bool:
    old, new = json.loads(current), json.loads(proposed)
    if old.get("revision") != "HOTR FTUE R1 / original mechanics, reference-informed pacing":
        return False
    for key in ("globalLevel", "activeCells", "initialTiles", "obstacles", "movesProposal", "tileSeed"):
        if old[key] != new[key]:
            return False
    return {g["family"]: g["count"] for g in old["goals"]} == {g["family"]: g["count"] for g in new["goals"]}


def sha(payload: bytes) -> str:
    return hashlib.sha256(payload).hexdigest()


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--apply", action="store_true")
    args = parser.parse_args()
    manifest = json.loads((OUTPUT.parent / "Manifest.json").read_text(encoding="utf-8"))
    assert len(manifest["levels"]) == 50
    changes: list[tuple[Path, bytes]] = []
    for number in range(1, 51):
        name = f"C01_L{number:03d}.json"
        active = ACTIVE / name
        prior = active.read_bytes()
        retained = (LEGACY / name).read_bytes()
        proposed = (OUTPUT / name).read_bytes()
        assert sha(proposed) == manifest["levels"][number - 1]["levelSHA256"]
        if number <= 15:
            # A pre-existing save can only be restored if its exact old bytes
            # remain addressable by VersionedLevel117.Resolve.
            assert prior == retained or prior == proposed or prior_draft_matches(prior, proposed), f"L{number}: unknown active source"
            assert json.loads(retained)["globalLevel"] == number
            if prior != proposed:
                changes.append((active, proposed))
        else:
            assert prior == proposed, f"L{number}: unrelated board changed"
    if args.apply:
        for active, proposed in changes:
            active.write_bytes(proposed)
    print(f"{'Applied' if args.apply else 'Would apply'} {len(changes)} early levels; retained saved-attempt JSON verified.")


if __name__ == "__main__":
    main()
