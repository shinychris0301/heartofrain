"""Retarget the frozen Level 59 Android tools to the current Level 60 review."""
import hashlib
import json
from pathlib import Path


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
REVIEW = "Verification/Campaign/Chapter2Draft/Level059DeviceReview"
PARENT = ROOT / REVIEW / "RenderFixReview/Android/Build059C"
TURTLE = ROOT / REVIEW / "TurtleReview/Android/Build059B"
PARENT_SHA = "fff8257828c4b38ddf81f4054e64b72a84ed0f66f1f5a273e4433f83ec695c9f"
TURTLE_SHA = "461f7962ead4842ad4476af2fbf2124eecbbebb88eff71e7d5baaa19c0f97334"
GOALS_CS = '"eggs", "lasers", "emeralds", "millcarts", "floor"'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def source_finder(folder, index_sha):
    index = (folder / "DeviceEvidenceManifest.json").read_bytes()
    if sha(index) != index_sha:
        raise ValueError(f"Historical evidence index changed: {folder}")
    rows = {row["path"]: row["sha256"] for row in json.loads(index)["files"]}

    def source(name):
        path = folder / "FrozenHarness" / name
        data = path.read_bytes()
        if sha(data) != rows[path.relative_to(ROOT).as_posix()]:
            raise ValueError(f"Historical harness changed: {name}")
        return data.decode("utf-8"), sha(data)

    return source


def edit(text, old, new):
    if text.count(old) != 1:
        raise ValueError(f"Expected exact inherited input: {old[:100]}")
    return text.replace(old, new, 1)


def section(text, first, last, body):
    start = text.index(first)
    end = text.index(last, start)
    return text[:start] + body + text[end:]


def retarget(text):
    for variant in ("59C", "59B"):
        text = text.replace(variant, "60A")
    pairs = (
        ("TurtleReview/Android/Build060A/CanonicalSourceManifest.json", "RenderFixReview/Android/Build059C/CanonicalSourceManifest.json"),
        ("Level059DeviceReview/RenderFixReview/", "Level060DeviceReview/"),
        ("Level059DeviceReview\\RenderFixReview\\", "Level060DeviceReview\\"),
        ("Level059DeviceReview/TurtleReview/", "Level060DeviceReview/"),
        ("level59-render-fix-v1", "level60-turtle-v1"),
        ("level59-turtle-v1", "level60-turtle-v1"),
        ("level59c-qa", "level60a-qa"),
        ("ChapterTwoAndroid20261124/Level59RenderFix", "ChapterTwoAndroid20261124/Level60"),
        (r"ChapterTwoAndroid20261124\Level59RenderFix", r"ChapterTwoAndroid20261124\Level60"),
        ("ChapterTwoAndroid59*.cs", "ChapterTwoAndroid60*.cs"),
        ("PASS_LEVEL59_RENDER_FIX_NATIVE_MODEL", "PASS_LEVEL60_TURTLE_NATIVE_MODEL"),
        ("PASS_LEVEL59_TURTLE_NATIVE_MODEL", "PASS_LEVEL60_TURTLE_NATIVE_MODEL"),
        ("FROZEN_LEVEL59_TURTLE_BUILD_AND_DEVICE_EVIDENCE", "FROZEN_LEVEL60_TURTLE_BUILD_AND_DEVICE_EVIDENCE"),
        ("Waterkeepers", "Apple Storehouse"),
        ("levels[58]", "levels[59]"),
        ("game.Load(58,", "game.Load(59,"),
        ("levels.Length < 59", "levels.Length < 60"),
        ("Take(59)", "Take(60)"),
        ("level != 59", "level != 60"),
        ("globalLevel != 59", "globalLevel != 60"),
        ("globalLevel == 59", "globalLevel == 60"),
        ("CurrentLevel == 59", "CurrentLevel == 60"),
        ("number != 59", "number != 60"),
        ("initialLevel = 59", "initialLevel = 60"),
        ('"level"] == 59', '"level"] == 60'),
        ('"level": 59', '"level": 60'),
        ("allowedLevel=59", "allowedLevel=60"),
        ("allowedLevel -ne 59", "allowedLevel -ne 60"),
        ("versionCode=24", "versionCode=25"),
        ("versionCode -ne 24", "versionCode -ne 25"),
        (r"versionCode\s+24", r"versionCode\s+25"),
        (r"versionCode=23\b", r"versionCode=25\b"),
        ("versionCode='24'", "versionCode='25'"),
        ('"versionCode"] == 23', '"versionCode"] == 25'),
        ('"versionCode": 23', '"versionCode": 25'),
        ("bundleVersionCode==24", "bundleVersionCode==25"),
        ("bundleVersionCode=24", "bundleVersionCode=25"),
        ("code23", "code25"),
        ("code24", "code25"),
        ("Level 59", "Level 60"),
        ("Level59", "Level60"),
        ("LEVEL59", "LEVEL60"),
        ("Level059", "Level060"),
        ("C02_L059", "C02_L060"),
        ("Build059", "Build060"),
        ("exact59", "exact60"),
        ("Exact59", "Exact60"),
        ("isolated59", "isolated60"),
        ("generated59", "generated60"),
        ("Generated59", "Generated60"),
        ("exported59", "exported60"),
        ("qualified59", "qualified60"),
        ("Unexpected59", "Unexpected60"),
        ("fresh59", "fresh60"),
        ("current59", "current60"),
        ("Standalone59", "Standalone60"),
        ("status59", "status60"),
        ("begin59", "begin60"),
        ("retry59", "retry60"),
        ("restart59", "restart60"),
        ("level59_qa_retry", "level60_qa_retry"),
    )
    for before, after in pairs:
        text = text.replace(before, after)
    return text


def build_wrapper(text):
    first = "$baseline=$root+"
    return section(text, first, "Copy-Item -LiteralPath $routes -Destination ($output+'\\FrozenNativeInputs\\CurrentReplays.json')",
                   f"$baseline=$root+'\\{PARENT.relative_to(ROOT).as_posix().replace('/', chr(92))}\\CanonicalSourceManifest.json'\n")


def probe(text):
    text = text.replace("ghosts, violets, millcarts,", "eggs, lasers, emeralds, millcarts, floor,")
    text = text.replace("floor, ghostBoxes,", "floor,")
    text = text.replace("px, py, id, hp, color;", "px, py, id, hp, color, ownerId;\n            public bool covered;")
    text = text.replace("releasedGhosts, clearedViolets", "clearedEggs, clearedLasers, clearedEmeralds, clearedSoil, guardianHits, emeraldHits, eggFalls")
    text = text.replace('readonly HashSet<int> pendingBoxes = new HashSet<int>();',
                        'readonly List<Motion> pendingEggFalls = new List<Motion>();\n'
                        '        readonly HashSet<int> damagedGuardians = new HashSet<int>();\n'
                        '        readonly Dictionary<int, float> emergingRodLengths = new Dictionary<int, float>();')
    text = text.replace("Sprite turtleArt, turtleRetract, turtleShell;\n        int startingViolets;",
                        "Sprite turtleArt, turtleRetract, turtleShell, eggArt, guardianArt;\n        int startingSoil;")
    text = text.replace("pendingBoxes.Clear();", "pendingEggFalls.Clear(); damagedGuardians.Clear(); emergingRodLengths.Clear();")
    text = edit(text, '            turtleArt = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Idle");',
                '            eggArt = Resources.Load<Sprite>("HOTR_Level41/Egg_Intact");\n'
                '            guardianArt = Resources.Load<Sprite>("HOTR_Guardian442/Guardian_HP3");\n'
                '            Need(eggArt && guardianArt, "The approved Egg and Guardian Seal resources are required.");\n'
                '            turtleArt = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Idle");')
    text = edit(text, 'report.releasedGhosts = report.clearedViolets =',
                'report.clearedEggs = report.clearedLasers = report.clearedEmeralds = report.clearedSoil =')
    text = edit(text, '            report.powerActivations = report.powerObstacleHits = report.turtlePowerContacts = report.rollsBelowTop = 0;',
                '            report.powerActivations = report.powerObstacleHits = report.turtlePowerContacts = report.rollsBelowTop = 0;\n'
                '            report.guardianHits = report.emeraldHits = report.eggFalls = 0;')
    text = edit(text, 'checkpointSHA256 = CheckpointHash(game.Model), ghosts = game.Model.Goals["ghost"],\n'
                      '                violets = game.Model.Goals["violet"], millcarts = game.Model.Goals["millcart"],',
                'checkpointSHA256 = CheckpointHash(game.Model), eggs = game.Model.Goals["egg"],\n'
                '                lasers = game.Model.Goals["laser"], emeralds = game.Model.Goals["emerald"],\n'
                '                millcarts = game.Model.Goals["millcart"], floor = game.Model.Goals["floor"],')
    text = section(text, '                Need(report.releasedGhosts', '                if (report.cartRolls > 0)', r'''                Need(report.clearedEggs == Goal(level, "egg") && report.clearedLasers == Goal(level, "laser") &&
                     report.clearedEmeralds == Goal(level, "emerald") && report.clearedSoil == Goal(level, "floor") &&
                     report.deliveredCarts == Goal(level, "millcart"), "Raw goal transitions did not account for the whole route.");
                foreach (string key in new[] { "guardianReduced", "emeraldReduced", "soilReduced" })
                    Need(report.renderWitnesses.Any(w => w.key == key), "Missing live render transition: " + key);
                if (report.eggFalls > 0)
                    Need(report.renderWitnesses.Any(w => w.key == "fallingEgg"), "A raw egg drop never became a visible sprite.");
'''.replace(r'\"', '"'))
    text = section(text, '            foreach (var piece in board.Pieces.Values.Where(p => p.family == "millcart" || p.family == "ghostbox")) {',
                   '        static bool UsesArt', '''            foreach (var piece in board.Pieces.Values.Where(p => p.family == "millcart" || p.family == "egg" || p.family == "laser" && p.IsAnchor)) {
                bool guardian = piece.family == "laser";
                string key = piece.family == "millcart" ? "turtle_1" : guardian ? "guardian_3" : "egg_1";
                var draws = Draws().Where(d => d.key == key && d.alpha > .1f &&
                    (guardian ? d.x == piece.x && d.y == piece.y + .5f : d.pieceId == piece.id)).ToArray();
                Need(draws.Length == 1, "Missing unique opening obstacle pose: " + key);
                var renderer = FindRenderer(draws[0]);
                var approved = piece.family == "millcart" ? turtleArt : guardian ? guardianArt : eggArt;
                Need(renderer && UsesArt(renderer.sprite, approved), "An opening obstacle lost its approved sprite: " + key);
                if (piece.family == "millcart") report.turtleWorldTexture = renderer.sprite.texture.name;
            }
        }

''')
    text = section(text, '            int violets = board.Pieces.Values.Count', '            var moves = Field<Text>', '''            Need(board.Goals["floor"] == board.Active.Count - board.CoveredFloor.Count,
                 "Settled soil cells do not agree with the floor target.");
            foreach (string family in new[] { "egg", "laser", "emerald", "millcart" })
                Need(board.Goals[family] == board.Pieces.Values.Count(p => p.family == family && p.IsAnchor),
                     "Settled obstacle anchor count differs from goal " + family);
            var soilNode = Field<Transform>(game, "root").Find("Connected soil region");
            var renderer = soilNode ? soilNode.GetComponent<MeshRenderer>() : null;
            Need(Soil != null && Soil.ActiveCellCount == board.Goals["floor"] &&
                 Soil.Mesh.vertexCount == Soil.ActiveCellCount * 4 && renderer && renderer.enabled &&
                 renderer.sharedMaterial && renderer.sharedMaterial.shader && renderer.sharedMaterial.shader.isSupported,
                 "The connected soil mesh differs from the settled floor.");
            Need(Emerald != null && Emerald.VisibleBases == board.Goals["emerald"] &&
                 Emerald.VisibleQuads == 2 * board.Goals["emerald"],
                 "Approved continuous emerald rod/base count differs from the settled board.");

''')
    text = edit(text, '            report.turtleGoalTexture = goalIcon.sprite.texture.name;', '''            report.turtleGoalTexture = goalIcon.sprite.texture.name;
            var guardianCounter = counters[Array.IndexOf(families, "laser")];
            Need(guardianCounter.transform.parent.GetComponentsInChildren<Image>(false)
                 .Any(image => image.enabled && UsesArt(image.sprite, guardianArt)), "The Guardian Seal HUD artwork differs.");''')
    text = edit(text, '                startingViolets = Goal(turn.steps[0].before, "violet");',
                '                var opening = turn.steps[0].before;\n'
                '                startingSoil = Goal(opening, "floor");\n'
                '                foreach (var rod in opening.pieces.Where(p => p.family == "emerald" && p.IsAnchor))\n'
                '                    emergingRodLengths.Add(rod.id, rod.hp - .37f);')
    text = section(text, '            if (step.kind == "power") {', '            if (step.turtleRoll != null) {', '''            if (step.kind == "power") {
                report.powerActivations++;
                report.powerObstacleHits += step.damage.Count(d => d.family == "egg" || d.family == "laser" || d.family == "emerald");
            }
            int eggs = Goal(step.before, "egg") - Goal(step.after, "egg");
            int lasers = Goal(step.before, "laser") - Goal(step.after, "laser");
            int emeralds = Goal(step.before, "emerald") - Goal(step.after, "emerald");
            int carts = Goal(step.before, "millcart") - Goal(step.after, "millcart");
            int floor = Goal(step.before, "floor") - Goal(step.after, "floor");
            var delivered = step.removed.Where(r => r.piece.family == "millcart").ToArray();
            Need(eggs == step.removed.Count(r => r.piece.family == "egg" && r.piece.IsAnchor) &&
                 lasers == step.removed.Count(r => r.piece.family == "laser" && r.piece.IsAnchor) &&
                 emeralds == step.removed.Count(r => r.piece.family == "emerald" && r.piece.IsAnchor) &&
                 floor == step.floorChanges.Count && carts == delivered.Length &&
                 delivered.All(r => step.kind == "cartExit" && r.piece.y == 0),
                 "Raw goals do not conserve source-owned removals, soil reductions, or bottom Turtle deliveries.");
            report.clearedEggs += eggs;
            report.clearedLasers += lasers;
            report.clearedEmeralds += emeralds;
            report.clearedSoil += floor;
            report.deliveredCarts += carts;
            foreach (var hit in step.damage) {
                if (hit.family == "laser") { report.guardianHits++; damagedGuardians.Add(100 * hit.y + hit.x); }
                if (hit.family == "emerald") report.emeraldHits++;
            }
''')
    text = section(text, '                foreach (var hit in step.damage.Where(d => d.family == "ghostbox"',
                   '                foreach (var contact in step.turtlePowerContacts)', '''                Need(!step.damage.Any(d => d.family == "laser"),
                     "A Turtle shell struck a power-only Guardian Seal.");
''')
    text = edit(text, '                } else if (prior.family == "gem" && motion.toY < motion.fromY) {',
                '                } else if (prior.family == "egg" && motion.toY < motion.fromY) {\n'
                '                    pendingEggFalls.Add(motion);\n'
                '                    report.eggFalls++;\n'
                '                } else if (prior.family == "gem" && motion.toY < motion.fromY) {')
    text = edit(text, '        ConnectedGrassBed413 Grass => Field<ConnectedGrassBed413>(game, "grassBed");',
                '        ConnectedSoil443 Soil => Field<ConnectedSoil443>(game, "soil443");\n'
                '        EmeraldColumnVisual417 Emerald => Field<EmeraldColumnVisual417>(game, "emeraldVisual");')
    text = edit(text, '                    if (d.key == "ghostbox_open" && pendingBoxes.Contains(d.pieceId))\n'
                      '                        WitnessSprite("spiritBoxRelease", d);',
                '                    if (d.key == "egg_1" && pendingEggFalls.Any(m => Between(d, m, false)))\n'
                '                        WitnessSprite("fallingEgg", d);\n'
                '                    if ((d.key == "guardian_2" || d.key == "guardian_1") &&\n'
                '                        damagedGuardians.Contains(100 * Mathf.RoundToInt(d.y - .5f) + Mathf.RoundToInt(d.x)))\n'
                '                        WitnessSprite("guardianReduced", d);\n'
                '                    if (d.key == "emeraldRod417" && Emerald.VisibleBases > 0 &&\n'
                '                        emergingRodLengths.TryGetValue(d.pieceId, out float fullLength) && d.sy < fullLength - .04f)\n'
                '                        WitnessMesh("emeraldReduced", "Continuous emerald rod", d.pieceId, d.x, d.y);')
    text = section(text, '                if (Grass.VisibleCells < startingViolets', '                report.auditedFrames++;', '''                if (Soil.ActiveCellCount < startingSoil && Soil.Mesh.vertexCount == Soil.ActiveCellCount * 4)
                    WitnessMesh("soilReduced", Soil.Mesh.name, 0, startingSoil, Soil.ActiveCellCount);

''')
    text = edit(text, '        void WitnessSprite(string key, DrawSprite draw) {', '''        void WitnessMesh(string key, string texture, int id, float x, float y) {
            if (report.renderWitnesses.Any(w => w.key == key)) return;
            report.renderWitnesses.Add(new RenderWitness {
                key = key, texture = texture, id = id, frame = Time.frameCount, turn = game.Model.Turn, x = x, y = y
            });
        }

        void WitnessSprite(string key, DrawSprite draw) {''')
    text = section(text, '                report.ghosts =', '                report.gemCount =', '''                report.eggs = b.Goals["egg"];
                report.lasers = b.Goals["laser"];
                report.emeralds = b.Goals["emerald"];
                report.millcarts = b.Goals["millcart"];
                report.floor = b.Goals["floor"];

''')
    return edit(text, 'id = p?.id ?? 0, hp = p?.hp ?? 0, color = p?.color ?? -1, family = p?.family ?? "" };',
                'id = p?.id ?? 0, hp = p?.hp ?? 0, color = p?.color ?? -1, family = p?.family ?? "",\n'
                '                        ownerId = p?.ownerId ?? 0, covered = b.CoveredFloor.Contains(b.Key(cell.x, cell.y)) };')


def host(text):
    text = section(text, '    expected = {"ghost":', '    assert report["turtleWorldTexture"]', '''    goal_fields = {"egg": "eggs", "laser": "lasers", "emerald": "emeralds", "millcart": "millcarts", "floor": "floor"}
    assert {g["family"]: g["count"] for g in definition["goals"]} == {family: report[name] for family, name in goal_fields.items()}
    assert len(occupied) == len(mask) and report["gemCount"] == len(authored_gems)
    authored_soil = {(cell["x"], cell["y"]) for cell in definition["coveredFloorCells"]}
    assert authored_soil == {xy for xy, piece in cells.items() if piece["covered"]}
    for obstacle in definition["obstacles"]:
        x, y, family, hp = (obstacle[k] for k in ("x", "y", "family", "hp"))
        anchor = cells[x, y]
        assert (anchor["family"], anchor["hp"]) == (family, hp)
        if family == "emerald":
            direction = -1 if obstacle.get("reverse") else 1
            for offset in range(hp):
                cell = cells[x + direction * offset, y]
                assert cell["family"] == family and cell["ownerId"] == anchor["id"]
        elif family == "laser":
            part = cells[x, y + 1]
            assert part["family"] == family and part["ownerId"] == anchor["id"]
''')
    text = edit(text, '    start, end = no_match_swap(cells)', '''    hole = (0, 9)
    assert hole not in cells
    foreground()
    adb("shell", "input", "tap", *point(state, *hole))
    after_hole = command(out, "status60", state)
    assert (after_hole["turn"], after_hole["moves"], after_hole["fingerprint"], after_hole["checkpointSHA256"]) == baseline
    assert after_hole["rejectedAnimations"] == state["rejectedAnimations"]
    write(out / "AfterHoleTap.json", after_hole)
    start, end = no_match_swap(cells)''')
    text = text.replace('{"rejectedGemSwap": [start, end],', '{"inactiveCellTap": hole, "rejectedGemSwap": [start, end],')
    text = text.replace('"ghosts", "violets", "millcarts"', GOALS_CS)
    text = edit(text, '"CLEARED_LEVEL60"), timeout=35)', '"CLEARED_LEVEL60"), timeout=65)')
    text = edit(text, '    assert state["modelStatus"] == "Won" and state["ghosts"] == state["violets"] == state["millcarts"] == 0',
                f'    assert state["modelStatus"] == "Won" and all(state[name] == 0 for name in ({GOALS_CS}))')
    return edit(text, '"releasedGhosts": state["releasedGhosts"], "clearedViolets": state["clearedViolets"],',
                '"clearedEggs": state["clearedEggs"], "clearedLasers": state["clearedLasers"],\n'
                '                   "clearedEmeralds": state["clearedEmeralds"], "clearedSoil": state["clearedSoil"],\n'
                '                   "guardianHits": state["guardianHits"], "emeraldHits": state["emeraldHits"], "eggFalls": state["eggFalls"],')


def freeze(text):
    text = text.replace('"turn", "moves", "ghosts", "violets", "millcarts"', '"turn", "moves", ' + GOALS_CS)
    text = edit(text, '        assert clear["releasedGhosts"] == 45 and clear["clearedViolets"] == 57 and clear["deliveredCarts"] == 4',
                '        assert (clear["clearedEggs"], clear["clearedLasers"], clear["clearedEmeralds"],\n'
                '                clear["clearedSoil"], clear["deliveredCarts"]) == (32, 2, 4, 36, 2)')
    return edit(text, 'final["moves"] == 22', 'final["moves"] == 23')


def main():
    saved_c = source_finder(PARENT, PARENT_SHA)
    saved_b = source_finder(TURTLE, TURTLE_SHA)
    tools = (
        (saved_c, "BuildLevel59.ps1", build_wrapper),
        (saved_c, "BuildLevel59Support.py", None),
        (saved_c, "ChapterTwoAndroid59CBuild.cs", None),
        (saved_c, "Freeze-Level59GeneratedProject.py", None),
        (saved_c, "Package-Level59GeneratedGradle.ps1", None),
        (saved_c, "Verify-Level59Apk.ps1", None),
        (saved_b, "ChapterTwoAndroid59BProbe.cs", probe),
        (saved_b, "Invoke-Level59Qa.py", host),
        (saved_b, "Freeze-Level59DeviceEvidence.py", freeze),
    )
    rows = []
    for finder, name, adapt in tools:
        raw, prior = finder(name)
        text = retarget(raw)
        if adapt:
            text = adapt(text)
        data = text.encode("utf-8")
        output = HERE / retarget(name)
        output.write_bytes(data)
        rows.append({"path": output.name, "priorSHA256": prior, "sha256": sha(data)})
    data = {"build": "Build060A", "versionCode": 25, "priorDeviceEvidenceSHA256": PARENT_SHA, "files": rows}
    (HERE / "ToolDelta.json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
