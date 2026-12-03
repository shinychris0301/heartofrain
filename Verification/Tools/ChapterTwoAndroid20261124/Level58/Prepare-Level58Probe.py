"""Prepare the Clover Gallery real-OS driver and QA probe from the approved driver."""
import importlib.util
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("baseline", HERE / "Prepare-Level58Build.py")
baseline = importlib.util.module_from_spec(spec)
spec.loader.exec_module(baseline)


def replace(text, original, updated):
    if text.count(original) != 1:
        raise ValueError(f"Expected one source anchor: {original[:75]}")
    return text.replace(original, updated)


def section(text, start, end, body):
    a = text.index(start)
    b = text.index(end, a + len(start))
    return text[:a] + body + "\n\n" + text[b:]


def probe(text):
    text = replace(text, "readonly HashSet<string> commandIds = new HashSet<string>();",
                 "readonly HashSet<string> commandIds = new HashSet<string>();\n"
                 "        readonly HashSet<int> pendingFlowerHits = new HashSet<int>();")
    for indent in ("            ", "                "):
        text = replace(text, f"\n{indent}pendingEggFalls.Clear();\n",
                     f"\n{indent}pendingEggFalls.Clear();\n{indent}pendingFlowerHits.Clear();\n")
    text = replace(text, "public string family;\n", "public string family;\n            public bool covered;\n")
    text = replace(text, "public int turn, moves, cabinetOpens, lights, ghosts, eggs, eggFalls, powerActivations, powerObstacleHits;",
                 "public int turn, moves, eggs, violets, floor, coveredFloor, flowerHits, eggFalls, powerActivations, powerObstacleHits;")
    text = replace(text, "public int lights, ghosts, eggs, cabinetRoots, ghostBoxes, gemCount, powerCount;",
                 "public int eggs, violets, floor, coveredFloor, flowerBeds, gemCount, powerCount;")
    text = replace(text, "public int cabinetOpens, collectedLights, releasedGhosts, clearedEggs, eggFalls, powerActivations, powerObstacleHits;",
                 "public int flowerHits, clearedViolets, clearedEggs, newFloor, eggFalls, powerActivations, powerObstacleHits;")
    text = replace(text, "report.cabinetOpens = report.collectedLights = report.releasedGhosts = report.clearedEggs = report.eggFalls = 0;",
                 "report.flowerHits = report.clearedViolets = report.clearedEggs = report.newFloor = report.eggFalls = 0;")
    text = replace(text, "checkpointSHA256 = CheckpointHash(game.Model), cabinetOpens = report.cabinetOpens,\n"
                 "                lights = report.collectedLights, ghosts = report.releasedGhosts, eggs = report.clearedEggs,",
                 "checkpointSHA256 = CheckpointHash(game.Model), eggs = game.Model.Goals[\"egg\"],\n"
                 "                violets = game.Model.Goals[\"violet\"], floor = game.Model.Goals[\"floor\"],\n"
                 "                coveredFloor = game.Model.CoveredFloor.Count, flowerHits = report.flowerHits,")
    text = section(text, "                Need(report.cabinetOpens", "                report.replayPassed = true;", r'''                Need(report.clearedViolets == Goal(level, "violet") && report.clearedEggs == Goal(level, "egg") &&
                     report.newFloor == Goal(level, "floor"), "The real route did not account for each goal reduction.");
                foreach (string key in new[] { "flowerToGrassMesh", "rainwaterRevealMesh", "eggCracked" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live transition renderer: " + key);
                if (report.eggFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingEgg"), "Missing moving egg renderer on a raw gravity leg.");''')
    text = section(text, "            foreach (var piece in board.Pieces.Values.Where(p => p.IsAnchor", "        // The HUD credits", r'''            Need(board.CoveredFloor.SetEquals(level.coveredFloorCells.Select(c => board.Key(c.x, c.y))),
                "The live opening covered the wrong starting Rainwater cells.");
            foreach (var piece in board.Pieces.Values.Where(p => p.family == "egg")) {
                string key = BoardPresentation.BodyKey(piece);
                var draws = Draws().Where(d => d.pieceId == piece.id && d.key == key && d.alpha > .1f).ToArray();
                Need(draws.Length == 1 && FindRenderer(draws[0]), "An opening egg is missing its current sprite.");
            }
        }''')
    text = section(text, '            Need(board.Goals["rainlight"]', '            var moves = Field<Text>(Hud', r'''            int eggs = board.Pieces.Values.Count(p => p.family == "egg");
            int violets = board.Pieces.Values.Count(p => p.family == "violet");
            int flowers = board.Pieces.Values.Count(p => p.family == "violet" && p.hp > 1);
            Need(board.Goals["egg"] == eggs && board.Goals["violet"] == violets &&
                 board.Goals["floor"] + board.CoveredFloor.Count == board.Active.Count,
                 "The live obstacles and covered floor disagree with the model goals.");
            var grassMesh = Grass.Mesh;
            Need(Grass.VisibleCells == violets && Grass.FlowerCells447 == flowers && Grass.FlowerTexture447 &&
                 grassMesh.vertexCount == violets * 4 && grassMesh.GetIndexCount(0) == (violets - flowers) * 6 &&
                 grassMesh.GetIndexCount(1) == flowers * 6,
                 "The rendered grass and flower stages do not match the settled board.");
            Need(Field<HashSet<int>>(Floor, "covered").SetEquals(board.CoveredFloor) &&
                 Floor.ActiveCellCount == board.CoveredFloor.Count && Floor.Mesh.vertexCount == board.CoveredFloor.Count * 4 &&
                 Floor.Mesh.GetIndexCount(0) == board.CoveredFloor.Count * 6,
                 "The live Rainwater surface has the wrong covered cells.");
            foreach (string name in new[] { "Connected floor region", "Connected grass bed 413" }) {
                var node = Field<Transform>(game, "root").Find(name);
                var renderer = node ? node.GetComponent<MeshRenderer>() : null;
                Need(renderer && renderer.enabled && renderer.sharedMaterials.All(m => m && m.shader && m.shader.isSupported),
                     "A joined board renderer lacks its supported material: " + name);
            }''')
    text = section(text, "        void CheckRaw(BoardStep step)", "        List<DrawSprite> Draws()", r'''        void CheckRaw(BoardStep step) {
            if (step.kind == "power") {
                report.powerActivations++;
                report.powerObstacleHits += step.damage.Count(d => d.family == "violet" || d.family == "egg");
            }
            foreach (var damage in step.damage.Where(d => d.family == "violet")) {
                Need(damage.beforeHP >= 1 && damage.beforeHP <= 2 && damage.afterHP == damage.beforeHP - 1,
                     "A flower/grass layer did not take exactly one eligible hit.");
                if (damage.beforeHP == 2) {
                    pendingFlowerHits.Add(damage.id);
                    report.flowerHits++;
                }
            }
            int violets = Goal(step.before, "violet") - Goal(step.after, "violet");
            int eggs = Goal(step.before, "egg") - Goal(step.after, "egg");
            int floor = Goal(step.before, "floor") - Goal(step.after, "floor");
            Need(violets == step.removed.Count(r => r.piece.family == "violet") &&
                 eggs == step.removed.Count(r => r.piece.family == "egg") && floor >= 0,
                 "A raw step did not conserve its removed targets and Rainwater goal.");
            var covered = new HashSet<int>(step.before.coveredFloorCells.Select(c => game.Model.Key(c.x, c.y)));
            foreach (var change in step.floorChanges)
                Need(game.Model.Inside(change.x, change.y) && covered.Add(game.Model.Key(change.x, change.y)),
                     "Rainwater changed a void cell or covered the same cell twice in a step.");
            if (step.floorChanges.Count > 0)
                Need(floor == step.floorChanges.Count &&
                     covered.SetEquals(step.after.coveredFloorCells.Select(c => game.Model.Key(c.x, c.y))),
                     "Raw Rainwater placements and goal credits differ.");
            report.clearedViolets += violets;
            report.clearedEggs += eggs;
            report.newFloor += floor;
            foreach (var motion in step.motion.Where(m => !m.spawned && m.toY < m.fromY)) {
                var prior = step.before.pieces.FirstOrDefault(p => p.id == motion.id && p.family == "egg");
                if (prior == null) continue;
                Need(step.after.pieces.Any(p => p.id == prior.id && p.family == "egg" && p.x == motion.toX && p.y == motion.toY),
                     "A falling egg lost its identity or destination.");
                if (!pendingEggFalls.TryGetValue(motion.id, out var legs)) {
                    legs = new List<Motion>();
                    pendingEggFalls.Add(motion.id, legs);
                }
                legs.Add(motion);
                report.eggFalls++;
            }
        }

        ConnectedGrassBed413 Grass => Field<ConnectedGrassBed413>(game, "grassBed");
        ConnectedFloorSurface407 Floor => Field<ConnectedFloorSurface407>(game, "connectedFloor");''')
    text = replace(text, "                    string key = d.key;", r'''                    string key = d.key;
                    if (key == "violet_1" && d.order == 10 && pendingFlowerHits.Contains(d.pieceId) &&
                        Grass.Mesh.GetIndexCount(0) > 0 &&
                        Field<HashSet<int>>(Grass, "cells").Contains(game.Model.Key(Mathf.RoundToInt(d.x), Mathf.RoundToInt(d.y))))
                        WitnessMesh("flowerToGrassMesh", Grass.Mesh, d.x, d.y, d.pieceId);''')
    text = replace(text, '                    if (key != "cabinetFrame431" && key != "cabinetLight431" && key != "ghostbox_open" &&\n'
                 '                        key != "eggCracked" && key != "fallingEgg") continue;',
                 '                    if (key != "eggCracked" && key != "fallingEgg") continue;')
    text = replace(text, "                report.auditedFrames++;", r'''                if (report.newFloor > 0 && Floor.RevealingCellCount > 0 && Floor.Mesh.GetIndexCount(0) > 0)
                    WitnessMesh("rainwaterRevealMesh", Floor.Mesh, Floor.RevealingCellCount, Floor.ActiveCellCount);
                report.auditedFrames++;''')
    text = replace(text, "        Vector2 ScreenPoint(int x, int y)", r'''        void WitnessMesh(string key, Mesh mesh, float x, float y, int actor = 0) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            report.renderWitnesses.Add(new RenderWitness { key = key, texture = mesh.name,
                id = actor, frame = Time.frameCount, turn = game.Model.Turn, x = x, y = y });
        }

        Vector2 ScreenPoint(int x, int y)''')
    text = section(text, '                report.lights = b.Goals["rainlight"]', '                report.gemCount', r'''                report.eggs = b.Goals["egg"];
                report.violets = b.Goals["violet"];
                report.floor = b.Goals["floor"];
                report.coveredFloor = b.CoveredFloor.Count;
                report.flowerBeds = Grass.FlowerCells447;''')
    text = replace(text, "ownerId = p?.ownerId ?? 0, family = p?.family ?? \"\"",
                 "ownerId = p?.ownerId ?? 0, family = p?.family ?? \"\", covered = b.CoveredFloor.Contains(b.Key(cell.x, cell.y))")
    return text


def host(text):
    text = replace(text, 'expected = {"rainlight": report["lights"], "ghost": report["ghosts"], "egg": report["eggs"]}',
                 'expected = {"violet": report["violets"], "floor": report["floor"], "egg": report["eggs"]}\n'
                 '    wet = {(p["x"], p["y"]) for p in definition["coveredFloorCells"]}\n'
                 '    assert {xy for xy, p in cells.items() if p["covered"]} == wet\n'
                 '    assert report["coveredFloor"] == len(wet)\n'
                 '    assert report["gemCount"] == len(authored_gems)\n'
                 '    assert report["flowerBeds"] == sum(p["family"] == "violet" and p["hp"] > 1 for p in definition["obstacles"])')
    text = section(text, '        if p["family"] == "cabinet":', "    return cells", "")
    text = replace(text, '(state["lights"], state["ghosts"], state["eggs"]) == (expected["rainlights"], expected["ghosts"], expected["eggs"])',
                 'tuple(state[key] for key in ("eggs", "violets", "floor", "coveredFloor")) == '
                 'tuple(expected[key] for key in ("eggs", "violets", "floor", "coveredFloor"))')
    text = replace(text, 'state["lights"] == state["ghosts"] == state["eggs"] == 0',
                 'state["violets"] == state["floor"] == state["eggs"] == 0')
    text = replace(text, '"powerActivations": state["powerActivations"], "powerObstacleHits": state["powerObstacleHits"],',
                 '"flowerHits": state["flowerHits"], "newFloor": state["newFloor"],\n'
                 '                   "powerActivations": state["powerActivations"], "powerObstacleHits": state["powerObstacleHits"],')
    text = replace(text, '        write(out / "Assessment.json", report)', r'''        pid = adb("shell", "pidof", PACKAGE).decode().strip()
        assert pid.isdecimal(), "The verified GameplayScreen process exited."
        log = adb("logcat", "-d", "--pid=" + pid, "-v", "threadtime", timeout=30)
        (out / "ApplicationLogcat.txt").write_bytes(log)
        assert not re.search(rb"FATAL EXCEPTION|Fatal signal", log, re.I), "Android reported a fatal application fault."
        report["applicationLogcatSHA256"] = sha(out / "ApplicationLogcat.txt")
        write(out / "Assessment.json", report)''')
    return text


def main():
    transforms = {"ChapterTwoAndroid57DProbe.cs": probe, "Invoke-Level57Qa.py": host}
    files = []
    for name, source, prior_sha in baseline.source_files():
        if name not in transforms:
            continue
        data = transforms[name](baseline.retarget(source)).encode("utf-8")
        path = HERE / baseline.output_name(name)
        baseline.write_staged(path, data)
        files.append({"name": path.name, "baseline": name, "baselineSHA256": prior_sha, "sha256": baseline.sha(data)})
    baseline.write_staged(HERE / "ProbeToolDelta.json", (json.dumps({"files": files}, indent=2) + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
