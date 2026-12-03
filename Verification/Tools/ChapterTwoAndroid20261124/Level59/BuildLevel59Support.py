"""Use the approved clone and Android tool support for the Level 59 export."""
import importlib.util
import json
import sys
from pathlib import Path

support = Path(__file__).resolve().parents[1] / "Level56/BuildLevel56Support.py"
spec = importlib.util.spec_from_file_location("chapter_two_android_support", support)
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)
module.main()
if sys.argv[1] == "revision-sync":
    output = Path(sys.argv[5])
    manifest = json.loads(output.read_text(encoding="utf-8"))
    manifest.update(allowedLevel=59, revision="level59-turtle-art-v1")
    module.write(output, manifest)
