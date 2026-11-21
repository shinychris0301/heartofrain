"""Prepare an isolated Unity 2022 replay-worker project for the draft 50 levels.

This never edits Backend/config/levels.json, the live worker, or the Unity project.
The output is disposable build input under E:/.verification-cache; it is not an
approval and cannot be used for a server cutover without independent qualification.
"""

import hashlib
import json
from pathlib import Path
import re
import shutil


ROOT = Path(__file__).resolve().parents[3]
BUILDER = ROOT / "Unity/Assets/HeartOfTheRain/App/ServerVerification/Editor/PinnedReplayBuild.cs"
CATALOG = ROOT / "Verification/Campaign/Current269/ServerLevelCatalog.DRAFT.json"
OUTPUT = ROOT / ".verification-cache/Review272/Project"
WORKER_ROOT = "Unity/Assets/HeartOfTheRain/App/ServerVerification/"


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def require(ok, code):
    if not ok:
        raise ValueError(code)


def sources(builder):
    def names(field):
        match = re.search(r"\b" + field + r"=\{(.*?)\};", builder, re.S)
        require(match is not None, "worker_builder_source_list_missing")
        return re.findall(r'"([^"]+)"', match.group(1))

    model = names("ModelSources")
    worker = [WORKER_ROOT + name for name in names("WorkerSources")]
    require(len(model) == 11 and len(worker) == 4 and len(model + worker) == len(set(model + worker)),
            "worker_source_list_changed")
    return model + worker


def checked_inputs():
    require(ROOT.drive.upper() == "E:" and OUTPUT.drive.upper() == "E:", "e_drive_required")
    require((ROOT / "Unity/ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0]
            == "m_EditorVersion: 2022.3.62f3", "wrong_unity_project")
    data = json.loads(CATALOG.read_text(encoding="utf-8-sig"))
    require(data.get("version") == "DRAFT-current-campaign-269-NOT-ACTIVE", "draft_catalog_required")
    levels = data.get("levels")
    require(type(levels) is list and len(levels) == 50, "draft_level_count")
    pins = []
    for number, entry in enumerate(levels, 1):
        ident = f"C01_L{number:03}"
        relative = f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/{ident}.json"
        require(entry.get("level") == number and entry.get("source") == relative,
                "draft_level_order")
        path = ROOT / relative
        digest = sha(path)
        authored = json.loads(path.read_text(encoding="utf-8-sig"))
        require(entry.get("sourceSHA256") == digest and entry.get("configHash") == digest
                and authored.get("id") == ident and authored.get("globalLevel") == number
                and entry.get("moves") == authored.get("movesProposal")
                and entry.get("tileSeed") == authored.get("tileSeed")
                and authored.get("columns") == 9 and authored.get("rows") in (9, 10, 11)
                and 1 <= authored.get("movesProposal", 0) <= 1000,
                "draft_authored_level_mismatch")
        pins.append({"level": number, "moves": authored["movesProposal"],
                     "columns": authored["columns"], "rows": authored["rows"],
                     "tileSeed": authored["tileSeed"], "id": ident,
                     "path": f"Levels/{ident}.json", "sha256": digest})
    builder_text = BUILDER.read_text(encoding="utf-8-sig")
    source_paths = sources(builder_text)
    for relative in source_paths + [WORKER_ROOT + "Editor/PinnedReplayBuild.cs"]:
        require((ROOT / relative).is_file() and (ROOT / (relative + ".meta")).is_file(),
                "worker_source_or_meta_missing")
    return source_paths, pins


def prepare():
    paths, levels = checked_inputs()
    require(not OUTPUT.exists(), "candidate_project_already_exists")
    project = OUTPUT
    try:
        asset_root = project / "Assets/PinnedReplayModel"
        asset_root.mkdir(parents=True)
        source_records = []
        for relative in paths:
            origin = ROOT / relative
            dest = asset_root / origin.name
            require(not dest.exists(), "worker_source_basename_collision")
            shutil.copyfile(origin, dest)
            shutil.copyfile(ROOT / (relative + ".meta"), Path(str(dest) + ".meta"))
            require(sha(origin) == sha(dest), "worker_source_copy_mismatch")
            source_records.append({"path": relative, "sha256": sha(origin),
                                   "bytes": origin.stat().st_size})
        editor = project / "Assets/Editor"
        editor.mkdir(parents=True)
        shutil.copyfile(BUILDER, editor / BUILDER.name)
        shutil.copyfile(Path(str(BUILDER) + ".meta"), editor / (BUILDER.name + ".meta"))
        (asset_root / "PinnedReplayModel.asmdef").write_text(
            '{"name":"HeartOfTheRain.PinnedReplayWorker","excludePlatforms":["Editor"],"autoReferenced":true}',
            encoding="utf-8")
        packages = project / "Packages"
        packages.mkdir()
        (packages / "manifest.json").write_text(
            '{"dependencies":{"com.unity.modules.jsonserialize":"1.0.0"}}', encoding="utf-8")
        settings = project / "ProjectSettings"
        settings.mkdir()
        shutil.copyfile(ROOT / "Unity/ProjectSettings/ProjectVersion.txt", settings / "ProjectVersion.txt")
        pin_root = project / "ReplayPins"
        level_root = pin_root / "Levels"
        level_root.mkdir(parents=True)
        for pin in levels:
            shutil.copyfile(ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/{pin['id']}.json",
                            level_root / (pin["id"] + ".json"))
            require(sha(level_root / (pin["id"] + ".json")) == pin["sha256"],
                    "worker_level_copy_mismatch")
        manifest = {"version": 1, "unity": "2022.3.62f3",
                    "scope": "Isolated candidate for 50 authored draft levels; no hosted catalog, old worker, or player history changed.",
                    "sources": source_records, "levels": levels}
        (pin_root / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False,
            separators=(",", ":")) + "\n", encoding="utf-8")
        report = {"status": "PREPARED_ISOLATED_DRAFT_WORKER_CANDIDATE",
                  "project": str(project), "catalogSHA256": sha(CATALOG),
                  "pinsSHA256": sha(pin_root / "manifest.json"),
                  "modelAndWorkerSources": len(paths), "levels": len(levels),
                  "productionEnabled": False, "approval": False}
        (project.parent / "Preparation.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
        return report
    except BaseException:
        # Leave the partial isolated project for diagnosis; a retry must use a
        # fresh path rather than silently replacing its evidence.
        raise


if __name__ == "__main__":
    print(json.dumps(prepare()))
