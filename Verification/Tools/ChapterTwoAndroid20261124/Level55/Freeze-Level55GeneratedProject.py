"""Capture/check generated Gradle inputs without modifying the project."""
import hashlib
import json
import os
import sys
from pathlib import Path

project = Path(sys.argv[2]).resolve()
assert project == Path("E:/HOTR_BuildTemp/ChapterTwo20261123/Game/Library/Bee/Android/Prj/IL2CPP/Gradle").resolve()
output = Path(sys.argv[3]).resolve()
assert str(output).lower().startswith("e:")
sha = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
if sys.argv[1] == "capture":
    assert not output.exists(), "Generated-input freeze cannot be overwritten"
    rows = []
    for folder, dirs, files in os.walk(project, followlinks=False):
        dirs[:] = [name for name in dirs if name not in ("build", ".gradle", ".cxx")]
        assert not any(Path(folder, name).is_symlink() for name in dirs)
        for name in files:
            path = Path(folder, name)
            assert not path.is_symlink()
            rows.append(dict(path=path.relative_to(project).as_posix(), sha256=sha(path), bytes=path.stat().st_size))
    output.write_text(json.dumps(dict(status="FROZEN_GENERATED_LEVEL55_GRADLE_INPUTS", scope="Exact generated project input hashes before standalone Gradle; build/.gradle/.cxx outputs excluded. No APK or device acceptance claim.", project=str(project), files=rows), indent=2)+"\n", encoding="utf-8")
else:
    assert sys.argv[1] == "verify"
    rows = json.loads(output.read_text(encoding="utf-8"))["files"]
    assert all(sha(project / row["path"]) == row["sha256"] for row in rows)
print(json.dumps(dict(status="PASS_GENERATED_LEVEL55_INPUT_HASHES", operation=sys.argv[1], files=len(rows), bytes=sum(row["bytes"] for row in rows))))
