"""Adapt the previous Level 58 harness to the selected 97-cell archive."""
import importlib.util
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
CL = HERE.parent / "Level58"
spec = importlib.util.spec_from_file_location("clover_adapter", CL / "Prepare-Level58Probe.py")
clover = importlib.util.module_from_spec(spec)
spec.loader.exec_module(clover)
replace = clover.replace
section = clover.section
sha = clover.baseline.sha


def retarget(text):
    edits = (
        ("CloverGalleryReview", "Layout97Review"),
        ("PASS_ORIGINAL_LEVEL58_CLOVER_NATIVE_MODEL", "PASS_ORIGINAL_LEVEL58_LAYOUT97_NATIVE_MODEL"),
        ("FROZEN_CLOVER_GALLERY_LEVEL58_BUILD_AND_DEVICE_EVIDENCE", "FROZEN_LEVEL58_LAYOUT97_BUILD_AND_DEVICE_EVIDENCE"),
        ("level58-clover-v1", "level58-layout97-v1"),
        ("Level58Clover", "Level58Layout97"),
        ("Golden Heart Level58 Clover Gallery QA", "Golden Heart Level58 Layout QA"),
    )
    for a, b in edits:
        text = text.replace(a, b)
    return text


def edit_probe(text):
    text = text.replace("pendingEggFalls", "pendingGemFalls").replace("eggFalls", "gemFalls")
    text = replace(text, "readonly HashSet<int> pendingFlowerHits = new HashSet<int>();",
                   "readonly Dictionary<int, HashSet<int>> pendingCrateStages = new Dictionary<int, HashSet<int>>();\n"
                   "        readonly Dictionary<int, int> pendingRodDamage = new Dictionary<int, int>();\n"
                   "        readonly Dictionary<int, int> pendingSleeveDamage = new Dictionary<int, int>();")
    for indent in ("            ", "                "):
        text = replace(text, f"\n{indent}pendingFlowerHits.Clear();\n",
                       f"\n{indent}pendingCrateStages.Clear();\n{indent}pendingRodDamage.Clear();\n{indent}pendingSleeveDamage.Clear();\n")
    text = text.replace("eggs, violets, floor, coveredFloor, flowerHits", "crates, emeralds, floor, coveredFloor, sleeveHits, rodHits")
    text = text.replace("eggs, violets, floor, coveredFloor, flowerBeds", "crates, emeralds, floor, coveredFloor, emeraldMembers, sleeves")
    text = text.replace("flowerHits, clearedViolets, clearedEggs", "sleeveHits, rodHits, clearedEmeralds, clearedCrates")
    text = replace(text, "ownerId;\n            public string family;\n            public bool covered;",
                   "ownerId, coverHP;\n            public string family;\n            public bool covered, horizontal, reverse;")
    text = replace(text, "report.flowerHits = report.clearedViolets = report.clearedEggs = report.newFloor = report.gemFalls = 0;",
                   "report.sleeveHits = report.rodHits = report.clearedEmeralds = report.clearedCrates = report.newFloor = report.gemFalls = 0;")
    text = replace(text, 'eggs = game.Model.Goals["egg"],\n                violets = game.Model.Goals["violet"],',
                   'crates = game.Model.Goals["crate"],\n                emeralds = game.Model.Goals["emerald"],')
    text = replace(text, 'coveredFloor = game.Model.CoveredFloor.Count, flowerHits = report.flowerHits,',
                   'coveredFloor = game.Model.CoveredFloor.Count, sleeveHits = report.sleeveHits, rodHits = report.rodHits,')
    text = section(text, "                Need(report.clearedViolets", "                report.replayPassed = true;", r'''                Need(report.clearedCrates == Goal(level, "crate") && report.clearedEmeralds == Goal(level, "emerald") &&
                     report.newFloor == Goal(level, "floor"), "The real route did not account for each goal reduction.");
                foreach (string key in new[] { "crateLayerSprite", "sleeveLayerMesh", "shorteningRodMesh", "rainwaterRevealMesh" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live transition renderer: " + key);
                if (report.gemFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingGem"), "Missing normal tile motion on a raw gravity leg.");''')
    text = replace(text, 'Where(p => p.family == "egg")) {\n                string key',
                   'Where(p => p.family == "crate")) {\n                string key')
    text = text.replace("An opening egg is missing its current sprite.", "An opening crate is missing its current layer sprite.")
    text = section(text, '            int eggs = board.Pieces', '            var moves = Field<Text>', r'''            var roots = board.Pieces.Values.Where(p => p.family == "emerald" && p.IsAnchor).ToArray();
            int sleeves = roots.Count(p => p.coverHP > 0);
            Need(board.Goals["crate"] == board.Pieces.Values.Count(p => p.family == "crate") &&
                 board.Goals["emerald"] == roots.Length && board.Goals["floor"] + board.CoveredFloor.Count == board.Active.Count,
                 "The world obstacles and covered floor disagree with the goals.");
            Need(Emerald.VisibleBases == roots.Length && Emerald.VisibleSleeves == sleeves &&
                 Emerald.VisibleQuads == 2 * roots.Length + sleeves, "Live emerald component counts differ from the settled board.");
            var meshes = EmeraldMeshes().ToDictionary(m => m.name);
            foreach (var root in roots) {
                int direction = root.reverse ? -1 : 1;
                for (int index = 0; index < root.hp; index++) {
                    var member = board.At(root.x + (root.horizontal ? index * direction : 0),
                                          root.y + (root.horizontal ? 0 : index * direction));
                    Need(member != null && member.family == "emerald" && member.ownerId == root.id &&
                         member.hp == root.hp && member.coverHP == root.coverHP && member.color == root.color,
                         "An emerald member differs from its shared root stage.");
                }
                var rod = meshes[$"ID{root.id}/emeraldRod417"].sharedMesh;
                float length = root.horizontal ? rod.bounds.size.x : rod.bounds.size.y;
                Need(Mathf.Abs(length - (root.hp - .37f)) < .025f, "A settled rod has wrong rendered length.");
            }
            Need(meshes.Count == Emerald.VisibleQuads && meshes.Values.All(HasMesh), "An emerald component lacks valid live geometry or material.");
            Need(Field<HashSet<int>>(Floor, "covered").SetEquals(board.CoveredFloor) &&
                 Floor.ActiveCellCount == board.CoveredFloor.Count && Floor.Mesh.vertexCount == board.CoveredFloor.Count * 4 &&
                 Floor.Mesh.GetIndexCount(0) == board.CoveredFloor.Count * 6,
                 "The live Rainwater surface has the wrong covered cells.");
            var floor = Field<Transform>(game, "root").Find("Connected floor region").GetComponent<MeshFilter>();
            Need(HasMesh(floor), "The Rainwater surface lacks valid live geometry or material.");''')
    text = section(text, "        void CheckRaw(BoardStep step)", "        List<DrawSprite> Draws()", r'''        void CheckRaw(BoardStep step) {
            if (step.kind == "power") {
                report.powerActivations++;
                report.powerObstacleHits += step.damage.Count(d => d.family == "crate" || d.family == "emerald");
            }
            foreach (var hit in step.damage) {
                if (hit.family == "crate" && hit.afterHP > 0 && hit.afterHP < hit.beforeHP) {
                    if (!pendingCrateStages.TryGetValue(hit.id, out var stages)) {
                        stages = new HashSet<int>();
                        pendingCrateStages.Add(hit.id, stages);
                    }
                    stages.Add(hit.afterHP);
                }
                if (hit.family != "emerald") continue;
                if (hit.beforeCoverHP > 0) {
                    Need(hit.afterCoverHP == hit.beforeCoverHP - 1 && hit.afterHP == hit.beforeHP,
                         "A sleeve hit moved the emerald core stage.");
                    if (hit.afterCoverHP > 0 && !pendingSleeveDamage.ContainsKey(hit.id))
                        pendingSleeveDamage.Add(hit.id, hit.beforeCoverHP);
                    report.sleeveHits++;
                } else {
                    Need(hit.afterCoverHP == 0 && hit.afterHP == hit.beforeHP - 1,
                         "An exposed core hit did not reduce the length by one.");
                    if (!pendingRodDamage.ContainsKey(hit.id)) pendingRodDamage.Add(hit.id, hit.beforeHP);
                    report.rodHits++;
                }
            }
            int crates = Goal(step.before, "crate") - Goal(step.after, "crate");
            int emeralds = Goal(step.before, "emerald") - Goal(step.after, "emerald");
            int floor = Goal(step.before, "floor") - Goal(step.after, "floor");
            Need(crates == step.removed.Count(r => r.piece.family == "crate") &&
                 emeralds == step.damage.Count(d => d.family == "emerald" && d.afterHP == 0) && floor >= 0,
                 "A raw step did not conserve removed obstacles and Rainwater coverage.");
            var covered = new HashSet<int>((step.before.coveredFloorCells ?? Array.Empty<Cell>()).Select(c => game.Model.Key(c.x, c.y)));
            foreach (var change in step.floorChanges)
                Need(game.Model.Inside(change.x, change.y) && covered.Add(game.Model.Key(change.x, change.y)),
                     "Rainwater covered a void cell or covered the same cell twice in a step.");
            if (step.floorChanges.Count > 0)
                Need(floor == step.floorChanges.Count &&
                     covered.SetEquals(step.after.coveredFloorCells.Select(c => game.Model.Key(c.x, c.y))),
                     "Raw Rainwater placements and goal credits differ.");
            report.clearedCrates += crates;
            report.clearedEmeralds += emeralds;
            report.newFloor += floor;
            foreach (var motion in step.motion.Where(m => !m.spawned)) {
                var prior = step.before.pieces.FirstOrDefault(p => p.id == motion.id);
                if (prior == null) continue;
                Need(prior.family != "crate" && prior.family != "emerald", "An anchored target moved during resolution.");
                if (prior.family != "gem" || motion.toY >= motion.fromY) continue;
                if (!pendingGemFalls.TryGetValue(motion.id, out var legs)) {
                    legs = new List<Motion>();
                    pendingGemFalls.Add(motion.id, legs);
                }
                legs.Add(motion);
                report.gemFalls++;
            }
        }

        EmeraldColumnVisual417 Emerald => Field<EmeraldColumnVisual417>(game, "emeraldVisual");
        ConnectedFloorSurface407 Floor => Field<ConnectedFloorSurface407>(game, "connectedFloor");
        MeshFilter[] EmeraldMeshes() => Field<GameObject>(Emerald, "root").GetComponentsInChildren<MeshFilter>(false);
        static bool HasMesh(MeshFilter filter) {
            if (!filter || !filter.sharedMesh || filter.sharedMesh.vertexCount < 4 || filter.sharedMesh.GetIndexCount(0) < 6)
                return false;
            var renderer = filter.GetComponent<MeshRenderer>();
            return renderer && renderer.enabled && renderer.sharedMaterial && renderer.sharedMaterial.shader &&
                   renderer.sharedMaterial.shader.isSupported;
        }''')
    text = section(text, '                    string key = d.key;', '                if (report.newFloor > 0', r'''                    string key = d.key;
                    if (key == "emeraldRod417" && pendingRodDamage.TryGetValue(d.pieceId, out int hp) && d.sy + .42f < hp)
                        WitnessEmerald("shorteningRodMesh", d);
                    if (key == "emeraldSleeve419" && pendingSleeveDamage.TryGetValue(d.pieceId, out int cover) && d.atlas < cover)
                        WitnessEmerald("sleeveLayerMesh", d);
                    bool crateStage = pendingCrateStages.TryGetValue(d.pieceId, out var stages) &&
                        stages.Any(stage => key == "crate_" + stage);
                    bool gemFall = pendingGemFalls.TryGetValue(d.pieceId, out var legs) &&
                        legs.Any(m => d.x >= Math.Min(m.fromX, m.toX) - .02f && d.x <= Math.Max(m.fromX, m.toX) + .02f &&
                                      d.y < m.fromY - .03f && d.y > m.toY + .03f);
                    if (!crateStage && !gemFall) continue;
                    key = crateStage ? "crateLayerSprite" : "fallingGem";
                    if (report.renderWitnesses.Any(w => w.key == key)) continue;
                    var renderer = FindRenderer(d);
                    if (renderer) report.renderWitnesses.Add(new RenderWitness {
                        key = key, texture = renderer.sprite.texture.name, id = d.pieceId,
                        frame = Time.frameCount, turn = game.Model.Turn, x = d.x, y = d.y
                    });
                }''')
    text = replace(text, "        void WitnessMesh(string key", r'''        void WitnessEmerald(string key, DrawSprite draw) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            var mesh = EmeraldMeshes().FirstOrDefault(m => m.name == $"ID{draw.pieceId}/{draw.key}");
            if (HasMesh(mesh)) WitnessMesh(key, mesh.sharedMesh, draw.x, draw.y, draw.pieceId);
        }

        void WitnessMesh(string key''')
    text = section(text, '                report.eggs = b.Goals["egg"]', '                report.gemCount', r'''                report.crates = b.Goals["crate"];
                report.emeralds = b.Goals["emerald"];
                report.floor = b.Goals["floor"];
                report.coveredFloor = b.CoveredFloor.Count;
                report.emeraldMembers = b.Pieces.Values.Count(p => p.family == "emerald");
                report.sleeves = Emerald.VisibleSleeves;''')
    text = replace(text, 'family = p?.family ?? "", covered = b.CoveredFloor.Contains(b.Key(cell.x, cell.y))',
                   'family = p?.family ?? "", covered = b.CoveredFloor.Contains(b.Key(cell.x, cell.y)),\n'
                   '                        coverHP = p?.coverHP ?? 0, horizontal = p?.horizontal ?? false, reverse = p?.reverse ?? false')
    return text


def edit_host(text):
    text = replace(text, "import uuid\n", "import uuid\nfrom contextlib import contextmanager\n")
    text = replace(text, 'assert cells.keys() == mask and all(p["id"] > 0 for p in cells.values())\n'
                 '    assert len({p["id"] for p in cells.values()}) == len(mask)',
                 'assert cells.keys() == mask\n'
                 '    occupied = [p for p in cells.values() if p["id"] > 0]\n'
                 '    assert len({p["id"] for p in occupied}) == len(occupied)')
    text = replace(text, '    if seed == definition["tileSeed"]:\n'
                   '        assert {xy: p["color"] for xy, p in cells.items() if p["family"] == "gem"} == authored_gems',
                   '    actual_gems = {xy: p["color"] for xy, p in cells.items() if p["family"] == "gem"}\n'
                   '    assert actual_gems == authored_gems\n'
                   '    assert set(actual_gems.values()) <= {1, 2, 4, 5}')
    text = text.replace('("eggs", "violets", "floor", "coveredFloor")', '("crates", "emeralds", "floor", "coveredFloor")')
    text = text.replace('state["violets"] == state["floor"] == state["eggs"]', 'state["crates"] == state["floor"] == state["emeralds"]')
    text = text.replace('"eggFalls": state["eggFalls"]', '"gemFalls": state["gemFalls"]')
    text = replace(text, '"flowerHits": state["flowerHits"], "newFloor": state["newFloor"],',
                   '"sleeveHits": state["sleeveHits"], "rodHits": state["rodHits"], "newFloor": state["newFloor"],')
    text = section(text, '    expected = {"violet":', '\ndef no_match_swap', r'''    expected = {"crate": report["crates"], "emerald": report["emeralds"], "floor": report["floor"]}
    wet = {(p["x"], p["y"]) for p in definition["coveredFloorCells"]}
    assert {xy for xy, p in cells.items() if p["covered"]} == wet
    assert report["coveredFloor"] == len(wet)
    assert {g["family"]: g["count"] for g in definition["goals"]} == expected
    assert report["gemCount"] == len(actual_gems)
    obstacle_cells = set()
    for obstacle in definition["obstacles"]:
        x, y = obstacle["x"], obstacle["y"]
        actor = cells[x, y]
        assert (actor["family"], actor["hp"]) == (obstacle["family"], obstacle["hp"])
        if actor["family"] == "crate":
            obstacle_cells.add((x, y))
            continue
        assert actor["id"] == actor["ownerId"] and actor["color"] == obstacle["color"]
        assert actor["horizontal"] == obstacle["horizontal"] and actor["reverse"] == obstacle.get("reverse", False)
        assert actor["coverHP"] == definition["emeraldSleeveLayers"]
        sign = -1 if actor["reverse"] else 1
        for offset in range(actor["hp"]):
            xy = (x + (sign * offset if actor["horizontal"] else 0), y + (0 if actor["horizontal"] else sign * offset))
            member = cells[xy]
            assert (member["family"], member["ownerId"], member["hp"], member["coverHP"]) == (
                "emerald", actor["id"], actor["hp"], actor["coverHP"])
            obstacle_cells.add(xy)
    assert {xy for xy, p in cells.items() if p["id"] > 0} == obstacle_cells | actual_gems.keys() == mask - wet
    assert all(cells[xy]["family"] == "" and cells[xy]["id"] == 0 for xy in wet)
    assert report["emeraldMembers"] == len(obstacle_cells) - report["crates"]
    assert report["sleeves"] == report["emeralds"]
    return cells''')
    text = replace(text, "def main():", r'''@contextmanager
def record_route(out, run_id, seed):
    assert not adb("shell", "pidof", "screenrecord", check=False).strip()
    remote = f"/sdcard/Level58Route_{run_id}_{seed}.mp4"
    started = time.monotonic()
    with (out / f"RecordLog_{seed}.txt").open("wb") as log:
        recorder = subprocess.Popen([str(ADB), "-s", SERIAL, "shell", "screenrecord", "--time-limit", "180",
                                     "--bit-rate", "4000000", "--size", "720x1280", remote],
                                    stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW)
    receipt = {"seed": seed}
    pid = ""
    try:
        time.sleep(.8)
        pid = adb("shell", "pidof", "screenrecord").decode().strip()
        assert pid.isdecimal(), "Screen recorder did not start."
        yield receipt
    finally:
        if recorder.poll() is None:
            current = adb("shell", "pidof", "screenrecord", check=False).decode().strip()
            if current.isdecimal() and current == pid:
                adb("shell", "kill", "-2", current, check=False)
            recorder.wait(timeout=25)
        video = out / f"Route_{seed}.mp4"
        adb("pull", remote, video, check=False, timeout=45)
        if video.exists():
            receipt.update(path=video.name, bytes=video.stat().st_size, sha256=sha(video),
                           wallSeconds=round(time.monotonic() - started, 3))


def main():''')
    text = section(text, '        assert not adb("shell", "pidof", "screenrecord", check=False).strip(),',
                   '        final = command', r'''        outcomes, retry_captures, videos = [], [], []
        for index, route in enumerate(cohort):
            seed = route["seed"]
            if index:
                state = command(out, "retry58", state)
                assert state["retryPassed"] and state["status"] == "RETRY_LEVEL58_READY"
                check_opening(definition, state, seed, route["actions"][0]["before"])
                write(out / f"RetryReport_{seed}.json", state)
                retry_captures.append(capture(out, f"RetryOpening_{seed}", state, "RetryOpeningUnity.png"))
            with record_route(out, run_id, seed) as video:
                state, outcome = play(out, state, route, checkpoints[seed], capture_first=index == 0)
            outcomes.append(outcome)
            videos.append(video)''')
    text = replace(text, '"video": video_receipt', '"videos": videos')
    # Check the installed app process and Android fatal errors using the existing final log capture.
    return text


def edit_freeze(text):
    text = text.replace('"eggs", "violets", "floor", "coveredFloor"', '"crates", "emeralds", "floor", "coveredFloor"')
    text = text.replace('assert clear["newFloor"] == 18 and clear["flowerHits"] == 4 and clear["powerObstacleHits"] > 0',
                        'assert clear["newFloor"] == 93 and clear["sleeveHits"] == 12 and clear["rodHits"] == 33')
    return text.replace('final["moves"] == 19', 'final["moves"] == 20')


def main():
    prior = {}
    for key in ("BuildToolDelta.json", "ProbeToolDelta.json"):
        for row in json.loads((CL / key).read_bytes())["files"]:
            prior[row["name"]] = row["sha256"]
    archive = "Freeze-Level58DeviceEvidence.py"
    prior[archive] = sha((CL / archive).read_bytes())
    bindings = []
    edits = {"ChapterTwoAndroid58AProbe.cs": edit_probe, "Invoke-Level58Qa.py": edit_host, archive: edit_freeze}
    for name, previous in prior.items():
        source = (CL / name).read_bytes()
        if sha(source) != previous:
            raise ValueError(f"Prior staged harness differs: {name}")
        converted = edits.get(name, lambda text: text)(retarget(source.decode("utf-8"))).encode("utf-8")
        clover.baseline.write_staged(HERE / name, converted)
        bindings.append({"name": name, "cloverSHA256": previous, "sha256": sha(converted)})
    clover.baseline.write_staged(HERE / "ToolDelta.json", (json.dumps({"files": bindings}, indent=2) + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
