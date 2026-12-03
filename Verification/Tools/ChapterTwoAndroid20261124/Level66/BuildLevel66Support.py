"""Use the approved clone and Android tool support for the Level 66 export."""
import importlib.util
import json
import sys
from pathlib import Path

support = Path(__file__).resolve().parents[1] / "Level56/BuildLevel56Support.py"
spec = importlib.util.spec_from_file_location("chapter_two_android_support", support)
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)
module.main()
if sys.argv[1] in ("revision-sync", "incremental"):
    output = Path(sys.argv[5])
    manifest = json.loads(output.read_text(encoding="utf-8"))
    manifest.update(allowedLevel=66, revision="level66-cabinet-spirit-emerald-mono-v1")
    module.write(output, manifest)
