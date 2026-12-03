"""Retarget the accepted Android 58 harness to existing Level 59 rules and assets."""
import hashlib
import json
from pathlib import Path
import re

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
REVIEW = "Verification/Campaign/Chapter2Draft"
PRIOR_PATH = REVIEW + "/Level058DeviceReview/Layout97Review/Android/Build058A"
PRIOR = ROOT / PRIOR_PATH
PRIOR_INDEX_SHA = "17b40267b50669a97261e0550ab684edb375cde106a91e88b081943e823e4579"
TOOLS = ("BuildLevel58.ps1", "BuildLevel58Support.py", "ChapterTwoAndroid58ABuild.cs", "ChapterTwoAndroid58AProbe.cs",
         "Freeze-Level58DeviceEvidence.py", "Freeze-Level58GeneratedProject.py", "Invoke-Level58Qa.py",
         "Package-Level58GeneratedGradle.ps1", "Verify-Level58Apk.ps1")


def sha(data):
    return hashlib.sha256(data).hexdigest()


def replace(text, old, new):
    if text.count(old) != 1:
        raise ValueError(f"Expected one source anchor: {old[:70]}")
    return text.replace(old, new)


def replace_range(text, start, end, body):
    left = text.index(start)
    right = text.index(end, left + len(start))
    return text[:left] + body + "\n\n" + text[right:]


def retarget(text):
    changes = (
        ("PASS_ORIGINAL_LEVEL58_LAYOUT97_NATIVE_MODEL", "PASS_EXISTING_LEVEL59_NATIVE_MODEL"),
        ("FROZEN_LEVEL58_LAYOUT97_BUILD_AND_DEVICE_EVIDENCE", "FROZEN_EXISTING_LEVEL59_BUILD_AND_DEVICE_EVIDENCE"),
        ("Level058DeviceReview/Layout97Review", "Level059DeviceReview"),
        (r"Level058DeviceReview\Layout97Review", "Level059DeviceReview"),
        ("Level58Layout97", "Level59"),
        ("level58-layout97-v1", "level59-turtle-art-v1"),
        ("Build058", "Build059"),
        ("C02_L058", "C02_L059"),
        ("Level058", "Level059"),
        ("Level58", "Level59"),
        ("Level 58", "Level 59"),
        ("LEVEL58", "LEVEL59"),
        ("ChapterTwoAndroid58A", "ChapterTwoAndroid59A"),
        ("versionCode=22", "versionCode=23"),
        ("versionCode -ne 22", "versionCode -ne 23"),
        (r"versionCode\s+22", r"versionCode\s+23"),
        ("versionCode='22'", "versionCode='23'"),
        ('"versionCode"] == 22', '"versionCode"] == 23'),
        ('"versionCode": 22', '"versionCode": 23'),
        ("bundleVersionCode==22", "bundleVersionCode==23"),
        ("bundleVersionCode=22", "bundleVersionCode=23"),
        ("code22", "code23"),
        ("0.9.175-level58a-qa", "0.9.175-level59a-qa"),
        ("Golden Heart Level59 Layout QA", "Golden Heart Level59 Waterkeepers QA"),
        ("[57]", "[58]"),
        ("level58_qa_retry", "level59_qa_retry"),
    )
    for old, new in changes:
        text = text.replace(old, new)
    text = re.sub(r"(?i)(?<![0-9]|\[)58(?![0-9]|\])", "59", text)
    return text.replace("Load(57,", "Load(58,")


def edit_wrapper(text):
    old_baseline = r"Verification\Campaign\Chapter2Draft\ReferenceParity\Android\Build057D\CanonicalSourceManifest.json"
    baseline = (PRIOR_PATH + "/CanonicalSourceManifest.json").replace("/", "\\")
    text = replace(text, old_baseline, baseline)
    return replace(text, "$_.Name -notlike '*CompilerCaches*'", "$_.Name -notlike '*CompilerCaches*' -and $_.Name -notlike '*Storage*'")


def edit_probe(text):
    text = text.replace("crates, emeralds, floor, coveredFloor, sleeveHits, rodHits", "ghosts, violets, millcarts, cartRolls, cartFalls")
    text = text.replace("crates, emeralds, floor, coveredFloor, emeraldMembers, sleeves", "ghosts, violets, millcarts, ghostBoxes")
    text = text.replace("sleeveHits, rodHits, clearedEmeralds, clearedCrates, newFloor", "cartRolls, cartFalls, releasedGhosts, clearedViolets, deliveredCarts")
    text = replace(text, "public string commandId = \"\", status", "public string turtleWorldTexture, turtleGoalTexture;\n            public string commandId = \"\", status")
    text = text.replace("          public int x, y, px, py, id, hp, color, ownerId, coverHP;", "          public int x, y, px, py, id, hp, color;")
    text = text.replace("            public bool covered, horizontal, reverse;\n", "")
    text = replace_range(text, "        readonly Dictionary<int, HashSet<int>> pendingCrateStages", "        LevelData level;", r'''        readonly HashSet<int> pendingBoxes = new HashSet<int>();
        readonly List<Motion> pendingCartRolls = new List<Motion>();
        readonly List<Motion> pendingCartFalls = new List<Motion>();
        readonly Dictionary<int, List<Motion>> pendingGemFalls = new Dictionary<int, List<Motion>>();
        Sprite turtleArt;
        int startingViolets;''')
    for indent in ("            ", "                "):
        text = replace(text, f"\n{indent}pendingCrateStages.Clear();\n{indent}pendingRodDamage.Clear();\n{indent}pendingSleeveDamage.Clear();",
                       f"\n{indent}pendingBoxes.Clear();\n{indent}pendingCartRolls.Clear();\n{indent}pendingCartFalls.Clear();")
    text = replace(text, "report.sleeveHits = report.rodHits = report.clearedEmeralds = report.clearedCrates = report.newFloor = report.gemFalls = 0;",
                   "report.cartRolls = report.cartFalls = report.releasedGhosts = report.clearedViolets = report.deliveredCarts = report.gemFalls = 0;")
    text = replace_range(text, "                checkpointSHA256 = CheckpointHash(game.Model), crates", "                gemFalls = report.gemFalls",
                         r'''                checkpointSHA256 = CheckpointHash(game.Model), ghosts = game.Model.Goals["ghost"],
                violets = game.Model.Goals["violet"], millcarts = game.Model.Goals["millcart"],
                cartRolls = report.cartRolls, cartFalls = report.cartFalls,''')
    text = replace_range(text, "                Need(report.clearedCrates", "                report.replayPassed = true;", r'''                Need(report.releasedGhosts == Goal(level, "ghost") && report.clearedViolets == Goal(level, "violet") &&
                     report.deliveredCarts == Goal(level, "millcart"), "Goal removals or releases did not account for the full route.");
                foreach (string key in new[] { "spiritBoxRelease", "grassRemovalMesh" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live renderer: " + key);
                if (report.cartRolls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "rollingCart"), "No raw legacy roll had a tracked live rolling body.");
                if (report.cartFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingCart"), "No raw cart drop had a tracked live falling body.");
                if (report.gemFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingGem"), "No raw tile drop had a tracked live regular sprite.");''')
    text = replace_range(text, "            Need(board.CoveredFloor.SetEquals", "        // The HUD credits", r'''            foreach (var piece in board.Pieces.Values.Where(p => p.family == "millcart" || p.family == "ghostbox")) {
                string key = BoardPresentation.BodyKey(piece);
                var draws = Draws().Where(d => d.pieceId == piece.id && d.key == key && d.alpha > .1f).ToArray();
                Need(draws.Length == 1, "Missing unique opening obstacle pose: " + key);
                var renderer = FindRenderer(draws[0]);
                Need(renderer, "Missing actual opening obstacle renderer: " + key);
                if (piece.family != "millcart") continue;
                Need(UsesTurtleArt(renderer.sprite), "An opening Turtle does not display the approved sprite.");
                report.turtleWorldTexture = renderer.sprite.texture.name;
            }
        }

        bool UsesTurtleArt(Sprite sprite) => sprite && sprite.texture == turtleArt.texture && sprite.rect == turtleArt.rect;''')
    text = replace(text, '            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);',
                   '            report.routesSHA256 = ProfileJson.Hash(checkedRoutes.text);\n'
                   '            turtleArt = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Idle");\n'
                   '            Need(turtleArt && level.turtleRollVersion == 0, "Expected the approved Turtle asset and restored Level 59 rules.");')
    text = replace_range(text, "            var roots = board.Pieces.Values", "            var moves = Field<Text>", r'''            int violets = board.Pieces.Values.Count(p => p.family == "violet");
            int carts = board.Pieces.Values.Count(p => p.family == "millcart");
            int boxes = board.Pieces.Values.Count(p => p.family == "ghostbox");
            Need(board.Goals["violet"] == violets && board.Goals["millcart"] == carts &&
                 boxes == (board.Goals["ghost"] == 0 ? 0 : level.obstacles.Count(o => o.family == "ghostbox")),
                 "The live obstacles and Spirit Box lifetime disagree with the settled goals.");
            var renderer = Field<Transform>(game, "root").Find("Connected grass bed 413").GetComponent<MeshRenderer>();
            Need(Grass.VisibleCells == violets && Grass.Mesh.vertexCount == violets * 4 &&
                 Grass.Mesh.GetIndexCount(0) == violets * 6 && renderer && renderer.enabled &&
                 renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.isSupported,
                 "The joined grass mesh does not match the live settled grass.");''')
    text = replace(text, '            for (int i = 0; i < counters.Count; i++) {',
                   r'''            var goalIndex = Array.IndexOf(families, "millcart");
            Need(goalIndex >= 0 && UsesTurtleArt(Hud.MillCartGoalIcon), "The Turtle goal sprite binding differs.");
            var goalIcon = counters[goalIndex].transform.parent.GetComponentsInChildren<Image>(false)
                .FirstOrDefault(image => image.enabled && UsesTurtleArt(image.sprite));
            Need(goalIcon, "The actual Turtle HUD image is missing the approved sprite.");
            report.turtleGoalTexture = goalIcon.sprite.texture.name;
            Need(!Field<BoardPresentation>(game, "presentation").TurtleRoll51, "Level 59 changed its movement rules.");
            for (int i = 0; i < counters.Count; i++) {''')
    text = replace(text, "                foreach (var step in turn.steps) CheckRaw(step);",
                   "                startingViolets = Goal(turn.steps[0].before, \"violet\");\n"
                   "                foreach (var step in turn.steps) CheckRaw(step);")
    text = replace_range(text, "        void CheckRaw(BoardStep step)", "        List<DrawSprite> Draws()", r'''        void CheckRaw(BoardStep step) {
            if (step.kind == "power") {
                report.powerActivations++;
                report.powerObstacleHits += step.damage.Count(d => d.family == "ghostbox" || d.family == "violet");
            }
            int ghosts = Goal(step.before, "ghost") - Goal(step.after, "ghost");
            int violets = Goal(step.before, "violet") - Goal(step.after, "violet");
            int carts = Goal(step.before, "millcart") - Goal(step.after, "millcart");
            var boxesBefore = step.before.pieces.Where(p => p.family == "ghostbox").ToArray();
            var boxesAfter = step.after.pieces.Where(p => p.family == "ghostbox").ToArray();
            var delivered = step.removed.Where(r => r.piece.family == "millcart").ToArray();
            Need(ghosts == step.collections.Where(c => c.family == "ghost").Sum(c => c.amount) &&
                 violets == step.removed.Count(r => r.piece.family == "violet") && carts == delivered.Length &&
                 delivered.All(r => step.kind == "cartExit" && r.piece.y == 0),
                 "Goal releases or removals do not conserve their raw credits, or a cart exited above the bottom.");
            foreach (var credit in step.collections.Where(c => c.family == "ghost")) {
                var source = boxesBefore.Single(p => p.x == credit.x && p.y == credit.y);
                pendingBoxes.Add(source.id);
            }
            if (Goal(step.after, "ghost") > 0)
                Need(boxesBefore.Select(p => p.id).OrderBy(id => id).SequenceEqual(boxesAfter.Select(p => p.id).OrderBy(id => id)),
                     "A reusable Spirit Box vanished before the final release.");
            report.releasedGhosts += ghosts;
            report.clearedViolets += violets;
            report.deliveredCarts += carts;
            foreach (var motion in step.motion.Where(m => !m.spawned)) {
                var prior = step.before.pieces.FirstOrDefault(p => p.id == motion.id);
                if (prior == null) continue;
                if (prior.family == "millcart" && step.kind == "cartTravel") {
                    Need(motion.fromY == motion.toY && motion.fromX != motion.toX, "A legacy cart roll left its row.");
                    pendingCartRolls.Add(motion);
                    report.cartRolls++;
                } else if (prior.family == "millcart" && motion.toY < motion.fromY) {
                    pendingCartFalls.Add(motion);
                    report.cartFalls++;
                } else if (prior.family == "gem" && motion.toY < motion.fromY) {
                    if (!pendingGemFalls.TryGetValue(motion.id, out var legs)) {
                        legs = new List<Motion>();
                        pendingGemFalls.Add(motion.id, legs);
                    }
                    legs.Add(motion);
                    report.gemFalls++;
                }
            }
        }

        ConnectedGrassBed413 Grass => Field<ConnectedGrassBed413>(game, "grassBed");''')
    text = replace_range(text, "                    string key = d.key;", "                report.auditedFrames++;", r'''                    if (d.key == "ghostbox_open" && pendingBoxes.Contains(d.pieceId))
                        WitnessSprite("spiritBoxRelease", d);
                    if (d.key == "millcart_1" && pendingCartRolls.Any(m => Between(d, m, true)))
                        WitnessSprite("rollingCart", d);
                    if (d.key == "millcart_1" && pendingCartFalls.Any(m => Between(d, m, false)))
                        WitnessSprite("fallingCart", d);
                    if (pendingGemFalls.TryGetValue(d.pieceId, out var legs) && legs.Any(m => Between(d, m, false)))
                        WitnessSprite("fallingGem", d);
                }
                if (Grass.VisibleCells < startingViolets && Grass.Mesh.vertexCount == Grass.VisibleCells * 4 &&
                    !report.renderWitnesses.Any(w => w.key == "grassRemovalMesh"))
                    report.renderWitnesses.Add(new RenderWitness { key = "grassRemovalMesh", texture = Grass.Mesh.name,
                        frame = Time.frameCount, turn = game.Model.Turn, x = startingViolets, y = Grass.VisibleCells });''')
    text = replace_range(text, "        void WitnessEmerald", "        Vector2 ScreenPoint", r'''        static bool Between(DrawSprite draw, Motion motion, bool horizontal) {
            if (draw.pieceId != motion.id) return false;
            if (horizontal)
                return Mathf.Abs(draw.y - motion.fromY) < .02f && draw.x > Math.Min(motion.fromX, motion.toX) + .03f &&
                    draw.x < Math.Max(motion.fromX, motion.toX) - .03f;
            return draw.x >= Math.Min(motion.fromX, motion.toX) - .02f && draw.x <= Math.Max(motion.fromX, motion.toX) + .02f &&
                draw.y < motion.fromY - .03f && draw.y > motion.toY + .03f;
        }

        void WitnessSprite(string key, DrawSprite draw) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            var renderer = FindRenderer(draw);
            if (renderer && (key == "rollingCart" || key == "fallingCart"))
                Need(UsesTurtleArt(renderer.sprite), "A moving Turtle switched away from the approved sprite.");
            if (renderer) report.renderWitnesses.Add(new RenderWitness {
                key = key, texture = renderer.sprite.texture.name, id = draw.pieceId, frame = Time.frameCount,
                turn = game.Model.Turn, x = draw.x, y = draw.y
            });
        }''')
    text = replace_range(text, '                report.crates = b.Goals["crate"];', '                report.gemCount', r'''                report.ghosts = b.Goals["ghost"];
                report.violets = b.Goals["violet"];
                report.millcarts = b.Goals["millcart"];
                report.ghostBoxes = b.Pieces.Values.Count(p => p.family == "ghostbox");''')
    text = replace_range(text, "                        id = p?.id ?? 0, hp = p?.hp ?? 0, color =", "                }).ToArray();",
                         r'''                        id = p?.id ?? 0, hp = p?.hp ?? 0, color = p?.color ?? -1, family = p?.family ?? "" };''')
    return text


def edit_host(text):
    text = replace_range(text, '    expected = {"crate":', "def no_match_swap", r'''    expected = {"ghost": report["ghosts"], "violet": report["violets"], "millcart": report["millcarts"]}
    assert {g["family"]: g["count"] for g in definition["goals"]} == expected
    obstacles = {(p["x"], p["y"]): (p["family"], p["hp"]) for p in definition["obstacles"]}
    actual = {xy: (p["family"], p["hp"]) for xy, p in cells.items() if p["family"] != "gem"}
    assert actual == obstacles and len(occupied) == len(mask)
    assert report["gemCount"] == len(authored_gems)
    assert report["ghostBoxes"] == sum(family == "ghostbox" for family, hp in obstacles.values())
    assert report["turtleWorldTexture"] == report["turtleGoalTexture"] == "Turtle_Idle"
    return cells''')
    text = replace_range(text, "def reject_controls(", "def install(", r'''def reject_controls(out, state, cells):
    baseline = (state["turn"], state["moves"], state["fingerprint"], state["checkpointSHA256"])
    start, end = no_match_swap(cells)
    foreground()
    adb("shell", "input", "swipe", *point(state, *start), *point(state, *end), 230)
    after_swap = command(out, "status59", state)
    assert (after_swap["turn"], after_swap["moves"], after_swap["fingerprint"], after_swap["checkpointSHA256"]) == baseline
    assert after_swap["rejectedAnimations"] == state["rejectedAnimations"] + 1
    write(out / "AfterRejectedSwap.json", after_swap)
    return after_swap, {"rejectedGemSwap": [start, end], "checkpointSHA256": baseline[-1]}''')
    text = text.replace('("crates", "emeralds", "floor", "coveredFloor")', '("ghosts", "violets", "millcarts")')
    text = text.replace('state["crates"] == state["floor"] == state["emeralds"]', 'state["ghosts"] == state["violets"] == state["millcarts"]')
    text = replace(text, '"sleeveHits": state["sleeveHits"], "rodHits": state["rodHits"], "newFloor": state["newFloor"],',
                   '"cartRolls": state["cartRolls"], "cartFalls": state["cartFalls"], "deliveredCarts": state["deliveredCarts"],\n'
                   '                   "releasedGhosts": state["releasedGhosts"], "clearedViolets": state["clearedViolets"],')
    return text


def edit_freeze(text):
    text = text.replace("Clover Gallery", "Waterkeepers' Steps")
    text = text.replace('"crates", "emeralds", "floor", "coveredFloor"', '"ghosts", "violets", "millcarts"')
    text = replace(text, 'assert clear["newFloor"] == 93 and clear["sleeveHits"] == 12 and clear["rodHits"] == 33',
                   'assert clear["releasedGhosts"] == 45 and clear["clearedViolets"] == 57 and clear["deliveredCarts"] == 4')
    return replace(text, 'final["moves"] == 20', 'final["moves"] == 22')


def main():
    raw = (PRIOR / "DeviceEvidenceManifest.json").read_bytes()
    if sha(raw) != PRIOR_INDEX_SHA:
        raise ValueError("Expected accepted Level 58 build harness manifest")
    hashes = {Path(row["path"]).name: row["sha256"] for row in json.loads(raw)["files"] if "/FrozenHarness/" in row["path"]}
    if sha((HERE.parent / "Level56/BuildLevel56Support.py").read_bytes()) != hashes["SharedBuildSupport.py"]:
        raise ValueError("Shared clone/Android tool source changed")
    transforms = {"BuildLevel58.ps1": edit_wrapper, "ChapterTwoAndroid58AProbe.cs": edit_probe,
                  "Invoke-Level58Qa.py": edit_host, "Freeze-Level58DeviceEvidence.py": edit_freeze}
    rows = []
    for name in TOOLS:
        source = (PRIOR / "FrozenHarness" / name).read_bytes()
        if sha(source) != hashes[name]:
            raise ValueError(f"Accepted frozen harness changed: {name}")
        out_name = name.replace("ChapterTwoAndroid58A", "ChapterTwoAndroid59A").replace("Level58", "Level59")
        content = retarget(source.decode("utf-8"))
        edited = transforms[name](content) if name in transforms else content
        raw_output = edited.encode("utf-8")
        (HERE / out_name).write_bytes(raw_output)
        rows.append({"path": out_name, "prior": name, "priorSHA256": hashes[name], "sha256": sha(raw_output)})
    receipt = {"previousEvidenceSHA256": PRIOR_INDEX_SHA, "build": "Build059A", "versionCode": 23, "files": rows}
    (HERE / "ToolDelta.json").write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
