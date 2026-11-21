"""Clone the verified signed release wrapper for the v305 candidate."""
import json
from pathlib import Path

root = Path(__file__).resolve().parents[3]
release = root / "Release/RuStore"
for extension in ("ps1", "py"):
    source = release / f"BuildDirectLive298.{extension}"
    target = release / f"BuildDirectLive305.{extension}"
    assert not target.exists(), target
    text = source.read_text(encoding="utf-8")
    text = text.replace("298", "305").replace("0.9.132", "0.9.138")
    if extension == "ps1":
        start = "if ($settings -notmatch '(?m)^  bundleVersion: 0\\.9\\.131$' -or"
        end = "$releaseBindings = @(" 
        a = text.index(start)
        b = text.index(end, a)
        text = text[:a] + (
            "if ($settings -notmatch '(?m)^  bundleVersion: 0\\.9\\.138$' -or\n"
            "    $settings -notmatch '(?m)^  AndroidBundleVersionCode: 305$') {\n"
            "    throw 'The isolated build snapshot is not the expected v305 release source.'\n"
            "}\n"
        ) + text[b:]
    target.write_text(text, encoding="utf-8", newline="")

source = json.loads((release / "direct-live-298.json").read_text(encoding="utf-8"))
source["versionCode"] = 305
target = release / "direct-live-305.json"
assert not target.exists(), target
target.write_text(json.dumps(source, indent=2) + "\n", encoding="utf-8")
print("Prepared guarded 0.9.138 / code 305 release wrapper and config")
