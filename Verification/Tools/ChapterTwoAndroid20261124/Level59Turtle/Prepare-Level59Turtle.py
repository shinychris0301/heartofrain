"""Prepare the full-Turtle QA checks without changing the preserved art-only packet."""
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
ART = ROOT / "Verification/Campaign/Chapter2Draft/Level059DeviceReview/Android/Build059A/FrozenHarness"
ART_TOOL_DELTA_SHA = "96f1bfb1931b8d893ce5344c99644c6686c4919aadac50509cd317f0a6d6bdc9"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def edit(text, old, new):
    if text.count(old) != 1:
        raise ValueError(f"Expected one exact tool anchor: {old[:70]}")
    return text.replace(old, new)


def retarget(text):
    return (text.replace("Build059A", "Build059B")
                .replace("ChapterTwoAndroid59A", "ChapterTwoAndroid59B")
                .replace("Level59ADevice.json", "Level59BDevice.json")
                .replace("Level59ACommand.json", "Level59BCommand.json")
                .replace("Level059DeviceReview/Native", "Level059DeviceReview/TurtleReview/Native")
                .replace(r"Level059DeviceReview\Native", r"Level059DeviceReview\TurtleReview\Native")
                .replace("Level059DeviceReview/Android", "Level059DeviceReview/TurtleReview/Android")
                .replace(r"Level059DeviceReview\Android", r"Level059DeviceReview\TurtleReview\Android")
                .replace("Level059DeviceReview/SourceManifest.json", "Level059DeviceReview/TurtleReview/SourceManifest.json")
                .replace(r"Level059DeviceReview\SourceManifest.json", r"Level059DeviceReview\TurtleReview\SourceManifest.json")
                .replace("ChapterTwoAndroid20261124/Level59", "ChapterTwoAndroid20261124/Level59Turtle")
                .replace(r"ChapterTwoAndroid20261124\Level59", r"ChapterTwoAndroid20261124\Level59Turtle")
                .replace("level59-turtle-art-v1", "level59-turtle-v1")
                .replace("PASS_EXISTING_LEVEL59_NATIVE_MODEL", "PASS_LEVEL59_TURTLE_NATIVE_MODEL")
                .replace("FROZEN_EXISTING_LEVEL59_BUILD_AND_DEVICE_EVIDENCE", "FROZEN_LEVEL59_TURTLE_BUILD_AND_DEVICE_EVIDENCE")
                .replace("0.9.175-level59a-qa", "0.9.175-level59b-qa"))


def wrapper(text):
    text = edit(text, "$env:TEMP=$work+'\\Temp';$env:TMP=$env:TEMP",
                "$env:TEMP=$work+'\\'+$RunLabel+'\\Scratch\\Unity';New-Item -ItemType Directory -Force -Path $env:TEMP|Out-Null;$env:TMP=$env:TEMP")
    return edit(text, "$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=E:\\HOTR_BuildTemp\\ChapterTwo20261123\\Temp -Duser.home=E:\\HOTR_BuildTemp\\ChapterTwo20261123\\AndroidUser'",
                "$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir='+$env:TEMP+' -Duser.home='+$env:ANDROID_USER_HOME")


def package(text):
    text = edit(text, "$env:TEMP=$work+'/Temp';$env:TMP=$env:TEMP",
                "$env:TEMP=$work+'/'+$RunLabel+'/Scratch/Gradle';New-Item -ItemType Directory -Force -Path $env:TEMP|Out-Null;$env:TMP=$env:TEMP")
    return edit(text, "$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=E:\\HOTR_BuildTemp\\ChapterTwo20261123\\Temp -Duser.home=E:\\HOTR_BuildTemp\\ChapterTwo20261123\\AndroidUser'",
                "$env:JAVA_TOOL_OPTIONS='-Djava.io.tmpdir='+$env:TEMP+' -Duser.home='+$env:ANDROID_USER_HOME")


def probe(text):
    text = edit(text, "public int cartRolls, cartFalls, releasedGhosts", "public int turtlePowerContacts, rollsBelowTop, cartRolls, cartFalls, releasedGhosts")
    text = edit(text, "        Sprite turtleArt;",
                "        readonly HashSet<int> pendingTurtleRollActors = new HashSet<int>();\n"
                "        Sprite turtleArt, turtleRetract, turtleShell;")
    text = text.replace("pendingCartRolls.Clear();", "pendingCartRolls.Clear(); pendingTurtleRollActors.Clear();")
    text = edit(text, '            Need(turtleArt && level.turtleRollVersion == 0, "Expected the approved Turtle asset and restored Level 59 rules.");',
                '            turtleRetract = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Retracting");\n'
                '            turtleShell = Resources.Load<Sprite>("HOTR_Turtle51/Turtle_Shell");\n'
                '            Need(turtleArt && turtleRetract && turtleShell && level.turtleRollVersion == 1,\n'
                '                 "Expected all approved Turtle artwork and enabled Level 59 Turtle rules.");')
    text = edit(text, "            report.powerActivations = report.powerObstacleHits = 0;",
                "            report.powerActivations = report.powerObstacleHits = report.turtlePowerContacts = report.rollsBelowTop = 0;")
    text = edit(text, '                if (report.cartRolls > 0)\n                    Need(report.renderWitnesses.Any(w => w.key == "rollingCart"), "No raw legacy roll had a tracked live rolling body.");',
                '                if (report.cartRolls > 0) {\n'
                '                    Need(report.renderWitnesses.Any(w => w.key == "retractingTurtle"), "No source-owned Turtle retract was observed.");\n'
                '                    Need(report.renderWitnesses.Any(w => w.key == "rollingCart"), "No source-owned Turtle shell travel was observed.");\n'
                '                }\n'
                '                if (report.rollsBelowTop > 0)\n'
                '                    Need(report.renderWitnesses.Any(w => w.key == "rollingCartBelowTop"), "No live Turtle shell travel below the top row was observed.");')
    text = edit(text, "                string key = BoardPresentation.BodyKey(piece);",
                '                string key = piece.family == "millcart" ? "turtle_1" : BoardPresentation.BodyKey(piece);')
    text = edit(text, "        bool UsesTurtleArt(Sprite sprite) => sprite && sprite.texture == turtleArt.texture && sprite.rect == turtleArt.rect;",
                "        static bool UsesArt(Sprite sprite, Sprite approved) => sprite && sprite.texture == approved.texture && sprite.rect == approved.rect;\n"
                "        bool UsesTurtleArt(Sprite sprite) => UsesArt(sprite, turtleArt);")
    text = edit(text, '            Need(!Field<BoardPresentation>(game, "presentation").TurtleRoll51, "Level 59 changed its movement rules.");',
                 '            Need(Field<BoardPresentation>(game, "presentation").TurtleRoll51, "The approved Level 59 Turtle rules are inactive.");')
    text = edit(text, '                foreach (var step in turn.steps) CheckRaw(step);',
                r'''                foreach (var step in turn.steps) CheckRaw(step);
                foreach (var contact in turn.steps.SelectMany(step => step.turtlePowerContacts)) {
                    var activations = turn.steps.Where(step => step.turtlePowerTrigger != null &&
                                                               step.turtlePowerTrigger.itemId == contact.itemId).ToArray();
                    Need(activations.Length == 1 && activations[0].turtlePowerTrigger.actorId == contact.actorId &&
                         activations[0].powerActivationId == contact.powerActivationId,
                         "A consumed power did not have exactly one activation from the same Turtle contact.");
                    report.turtlePowerContacts++;
                }''')
    text = edit(text, '            foreach (var motion in step.motion.Where(m => !m.spawned)) {',
                r'''            if (step.turtleRoll != null) {
                var roll = step.turtleRoll;
                Need(step.kind == "cartTravel" && (roll.direction == -1 || roll.direction == 1) &&
                     roll.rollStart > 0 && roll.unrollStart >= roll.rollStart && !string.IsNullOrEmpty(roll.sourceId) &&
                     step.before.pieces.Any(p => p.id == roll.actorId && p.family == "millcart" && p.y == roll.row && p.x == roll.fromX),
                     "A raw Turtle roll has no valid owning actor, row or trigger.");
                pendingTurtleRollActors.Add(roll.actorId);
                foreach (var hit in step.damage.Where(d => d.family == "ghostbox" &&
                         step.after.pieces.Any(p => p.id == d.id && p.family == "ghostbox")))
                    Need(hit.y == roll.row && hit.x == roll.toX + roll.direction &&
                         step.damage.Count(d => d.id == hit.id) == 1,
                         "A surviving Spirit Box was bypassed or struck twice by the same roll.");
                foreach (var contact in step.turtlePowerContacts)
                    Need(contact.actorId == roll.actorId && contact.y == roll.row &&
                         contact.rollSourceId == roll.sourceId &&
                         step.removed.Count(r => r.piece.id == contact.itemId && r.piece.family == "power" &&
                                                r.cause == "turtle_power") == 1,
                         "A Turtle pass did not consume the exact power item once.");
            }
            foreach (var motion in step.motion.Where(m => !m.spawned)) {''')
    text = edit(text, '                    Need(motion.fromY == motion.toY && motion.fromX != motion.toX, "A legacy cart roll left its row.");\n                    pendingCartRolls.Add(motion);\n                    report.cartRolls++;',
                '                    Need(step.turtleRoll != null && step.turtleRoll.actorId == motion.id && motion.fromY == motion.toY,\n'
                '                         "A Turtle roll left its row or lost its ownership.");\n'
                '                    if (motion.fromX != motion.toX) {\n'
                '                        pendingCartRolls.Add(motion);\n'
                '                        if (motion.fromY < level.rows - 1) report.rollsBelowTop++;\n'
                '                        report.cartRolls++;\n'
                '                    }')
    text = edit(text, '                    if (d.key == "millcart_1" && pendingCartRolls.Any(m => Between(d, m, true)))',
                '                    if (d.key == "turtle_retract" && pendingTurtleRollActors.Contains(d.pieceId))\n'
                '                        WitnessSprite("retractingTurtle", d);\n'
                '                    if (d.key == "turtle_shell" && pendingCartRolls.Any(m => m.fromY < level.rows - 1 && Between(d, m, true)))\n'
                '                        WitnessSprite("rollingCartBelowTop", d);\n'
                '                    if (d.key == "turtle_shell" && pendingCartRolls.Any(m => Between(d, m, true)))')
    text = edit(text, '                    if (d.key == "millcart_1" && pendingCartFalls.Any(m => Between(d, m, false)))',
                '                    if (d.key == "turtle_1" && pendingCartFalls.Any(m => Between(d, m, false)))')
    return edit(text, '            if (renderer && (key == "rollingCart" || key == "fallingCart"))\n                Need(UsesTurtleArt(renderer.sprite), "A moving Turtle switched away from the approved sprite.");',
                '            if (renderer && (key == "rollingCart" || key == "rollingCartBelowTop"))\n'
                '                Need(UsesArt(renderer.sprite, turtleShell), "Shell travel used the wrong approved artwork.");\n'
                '            if (renderer && key == "retractingTurtle")\n'
                '                Need(UsesArt(renderer.sprite, turtleRetract), "Retraction used the wrong approved artwork.");\n'
                '            if (renderer && key == "fallingCart")\n'
                '                Need(UsesTurtleArt(renderer.sprite), "The falling Turtle used the wrong approved artwork.");')


def host(text):
    return edit(text, '"cartRolls": state["cartRolls"], "cartFalls": state["cartFalls"], "deliveredCarts": state["deliveredCarts"],',
                '"cartRolls": state["cartRolls"], "cartFalls": state["cartFalls"], "deliveredCarts": state["deliveredCarts"],\n'
                '                   "turtlePowerContacts": state["turtlePowerContacts"], "rollsBelowTop": state["rollsBelowTop"],')


def freeze(text):
    return edit(text, 'REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level059DeviceReview"',
                'REVIEW = ROOT / "Verification/Campaign/Chapter2Draft/Level059DeviceReview/TurtleReview"')


def main():
    delta = (ART/"ToolDelta.json").read_bytes()
    if sha(delta) != ART_TOOL_DELTA_SHA:
        raise ValueError("Exact art-only as-run tool manifest differs")
    edits = {"BuildLevel59.ps1": wrapper, "Package-Level59GeneratedGradle.ps1": package,
             "ChapterTwoAndroid59AProbe.cs": probe, "Invoke-Level59Qa.py": host, "Freeze-Level59DeviceEvidence.py": freeze}
    results = []
    for row in json.loads(delta)["files"]:
        name = row["path"]
        raw = (ART/name).read_bytes()
        if sha(raw) != row["sha256"]:
            raise ValueError(f"Preserved art-only as-run input changed: {name}")
        text = retarget(raw.decode("utf-8"))
        if name in edits:
            text = edits[name](text)
        dest = name.replace("ChapterTwoAndroid59A", "ChapterTwoAndroid59B")
        final = text.encode("utf-8")
        (HERE / dest).write_bytes(final)
        results.append({"path": dest, "oldSHA256": row["sha256"], "sha256": sha(final)})
    (HERE/"ToolDelta.json").write_text(json.dumps({"build":"Build059B","versionCode":23,
      "artOnlyAsRunToolDeltaSHA256":ART_TOOL_DELTA_SHA,"files":results}, indent=2)+"\n", encoding="utf-8")


if __name__ == "__main__":
    main()
