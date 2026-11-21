"""Rebuild the isolated worker with the complete current model source closure.

Review 293's failed build and its catalog pin are retained as evidence. This
creates a fresh E: project; it does not touch the hosted service or database.
"""

import importlib.util
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
CATALOG = ROOT / "Verification/Campaign/Current293/ServerLevelCatalog.DRAFT.json"
OUTPUT = ROOT / ".verification-cache/Review294/Project"


def module(path: Path, name: str):
    spec = importlib.util.spec_from_file_location(name, path)
    loaded = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(loaded)
    return loaded


def prepare():
    old = module(ROOT / "Verification/Tools/Review272/prepare_candidate.py",
                 "review272_prepare_for_294")
    original_sources = old.sources

    def current_sources(builder: str):
        # The current BoardModel references CollectSafeColor in SafeCoinRules280.
        # Review 272 expected 11 model files before this mechanic existed.
        source = builder.replace('"Unity/Assets/HeartOfTheRain/M48/Runtime/SafeCoinRules280.cs",', '')
        old_list = original_sources(source)
        safe = "Unity/Assets/HeartOfTheRain/M48/Runtime/SafeCoinRules280.cs"
        if builder.count('"' + safe + '"') != 1 or safe in old_list:
            raise ValueError("safe rule source list invalid")
        return old_list + [safe]

    old.CATALOG = CATALOG
    old.OUTPUT = OUTPUT
    old.sources = current_sources
    result = old.prepare()
    if result["modelAndWorkerSources"] != 16:
        raise ValueError("current replay worker source closure incomplete")
    return result


if __name__ == "__main__":
    print(json.dumps(prepare()))
