"""Derive Build059C from the preserved B harness and verify the reported rendering defect."""
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
PATH = "Verification/Campaign/Chapter2Draft/Level059DeviceReview"
PREVIOUS = ROOT / (PATH + "/TurtleReview/Android/Build059B")
INDEX_SHA = "461f7962ead4842ad4476af2fbf2124eecbbebb88eff71e7d5baaa19c0f97334"
EXPECTED = ("BuildLevel59.ps1","BuildLevel59Support.py","ChapterTwoAndroid59BBuild.cs","ChapterTwoAndroid59BProbe.cs",
            "Freeze-Level59DeviceEvidence.py","Freeze-Level59GeneratedProject.py","Invoke-Level59Qa.py",
            "Package-Level59GeneratedGradle.ps1","Verify-Level59Apk.ps1")


def sha(data):
    return hashlib.sha256(data).hexdigest()


def edit(source, old, new):
    if source.count(old) != 1:
        raise ValueError(f"Expected unique prior harness input: {old[:65]}")
    return source.replace(old, new)


def retarget(source):
    changes = (
        ("Build059B", "Build059C"),
        ("ChapterTwoAndroid59B", "ChapterTwoAndroid59C"),
        ("Level59BDevice.json", "Level59CDevice.json"),
        ("Level59BCommand.json", "Level59CCommand.json"),
        ("ChapterTwoAndroid20261124/Level59Turtle", "ChapterTwoAndroid20261124/Level59RenderFix"),
        (r"ChapterTwoAndroid20261124\Level59Turtle", r"ChapterTwoAndroid20261124\Level59RenderFix"),
        ("TurtleReview", "RenderFixReview"),
        ("level59-turtle-v1", "level59-render-fix-v1"),
        ("PASS_LEVEL59_TURTLE_NATIVE_MODEL", "PASS_LEVEL59_RENDER_FIX_NATIVE_MODEL"),
        ("FROZEN_LEVEL59_TURTLE_BUILD_AND_DEVICE_EVIDENCE", "FROZEN_LEVEL59_RENDER_FIX_BUILD_AND_DEVICE_EVIDENCE"),
        ("0.9.175-level59b-qa", "0.9.175-level59c-qa"),
        ("versionCode=23", "versionCode=24"),
        ("versionCode -ne 23", "versionCode -ne 24"),
        (r"versionCode\s+23", r"versionCode\s+24"),
        ("versionCode='23'", "versionCode='24'"),
        ('"versionCode"] == 23', '"versionCode"] == 24'),
        ('"versionCode": 23', '"versionCode": 24'),
        ("bundleVersionCode==23", "bundleVersionCode==24"),
        ("bundleVersionCode=23", "bundleVersionCode=24"),
        ("code23", "code24"),
    )
    for old,new in changes:
        source=source.replace(old,new)
    return source


def build_script(source):
    old=r"Verification\Campaign\Chapter2Draft\Level058DeviceReview\Layout97Review\Android\Build058A\CanonicalSourceManifest.json"
    new=(PATH+"/TurtleReview/Android/Build059B/CanonicalSourceManifest.json").replace("/", "\\")
    return edit(source, old, new)


def player(source):
    source = edit(source, "        [Serializable] sealed class Result {", r'''        [Serializable] sealed class EmergenceProof {
            public int seed, turn, actorId, row, fromX, toX, frame, pixelX, pixelY, radius, width, height;
            public float clock, phaseAge;
            public string sourceId, texture;
        }
        [Serializable] sealed class Result {''')
    source = edit(source, "            public AuthorMove nextGesture;", "            public AuthorMove nextGesture;\n            public EmergenceProof emergence;")
    source = edit(source, "        int startingViolets;", r'''        int startingViolets;
        bool observedFocusedShell, emergenceRequested;
        const int FocusSeed = 67723, FocusTurn = 4, FocusActor = 63, FocusRow = 6, FocusFrom = 5, FocusTo = 8;
        const string FocusSource = "turn_4_match_4";''')
    source = edit(source, "            report.actionAudits.Add(new TurnAudit {",
                r'''            if (game.CurrentSeed == FocusSeed && game.Model.Turn == FocusTurn)
                Need(report.emergence != null, "Missing the exact frame of the Turtle emerging beside grass.");
            report.actionAudits.Add(new TurnAudit {''')
    source = edit(source, '                    if (d.key == "ghostbox_open" && pendingBoxes.Contains(d.pieceId))',
                '                    ObserveEmergence(d);\n'
                '                    if (d.key == "ghostbox_open" && pendingBoxes.Contains(d.pieceId))')
    return edit(source, "        static bool Between(DrawSprite draw, Motion motion, bool horizontal) {", r'''        static bool ContainsFocusedRoll(BoardStep step) {
            if (step == null) return false;
            var roll = step.turtleRoll;
            if (roll != null && roll.actorId == FocusActor && roll.sourceId == FocusSource &&
                roll.row == FocusRow && roll.fromX == FocusFrom && roll.toX == FocusTo)
                return true;
            return step.playbackTracks != null && step.playbackTracks.Any(track => ContainsFocusedRoll(track.step));
        }

        void ObserveEmergence(DrawSprite draw) {
            if (emergenceRequested || game.CurrentSeed != FocusSeed || game.Model.Turn != FocusTurn ||
                draw.pieceId != FocusActor || Mathf.Abs(draw.y - FocusRow) > .015f)
                return;
            if (draw.key == "turtle_shell" && draw.x > FocusFrom + .2f && draw.x < FocusTo - .2f &&
                ContainsFocusedRoll(Field<BoardStep>(game, "current"))) {
                observedFocusedShell = true;
                return;
            }
            if (!observedFocusedShell || draw.key != "turtle_retract" || Mathf.Abs(draw.x - FocusTo) > .015f ||
                !ContainsFocusedRoll(Field<BoardStep>(game, "current")))
                return;
            var renderer = FindRenderer(draw);
            Need(renderer && UsesArt(renderer.sprite, turtleRetract), "Exact Turtle emergence renderer or approved artwork is missing.");
            var point = ScreenPoint(FocusTo, FocusRow);
            var previous = ScreenPoint(FocusTo - 1, FocusRow);
            var result = new EmergenceProof {
                seed = FocusSeed, turn = FocusTurn, actorId = FocusActor, sourceId = FocusSource,
                row = FocusRow, fromX = FocusFrom, toX = FocusTo, texture = renderer.sprite.texture.name,
                clock = game.VerificationPlaybackClock, phaseAge = game.VerificationPlaybackAge,
                frame = Time.frameCount, pixelX = Mathf.RoundToInt(point.x), pixelY = Mathf.RoundToInt(point.y),
                radius = Mathf.RoundToInt((point - previous).magnitude * .4f), width = Screen.width, height = Screen.height
            };
            emergenceRequested = true;
            StartCoroutine(CaptureEmergence(result));
        }

        IEnumerator CaptureEmergence(EmergenceProof result) {
            yield return new WaitForEndOfFrame();
            Need(Time.frameCount == result.frame, "Emergence readback shifted to a different frame.");
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(At("TurtleEmergenceUnity.png"), screenshot.EncodeToPNG()); }
            finally { Destroy(screenshot); }
            report.emergence = result;
        }

        static bool Between(DrawSprite draw, Motion motion, bool horizontal) {''')


def host(source):
    new = r'''def emergence_palette(image, point_x, point_y, radius):
    assert 0 <= point_x-radius < point_x+radius < image.width
    assert 0 <= point_y-radius < point_y+radius < image.height
    roi = image.convert("RGB").crop((point_x-radius, point_y-radius, point_x+radius+1, point_y+radius+1))
    colors = list(roi.getdata())
    amber = sum(r >= 95 and r > g * 1.16 and g > b * 1.25 for r, g, b in colors)
    teal = sum(g >= 42 and b >= 38 and g <= 167 and b <= 178 and g > r * 1.25 and b > r * 1.22 and b >= g * .70
               for r, g, b in colors)
    return {"area": len(colors), "amberPixels": amber, "tealPixels": teal}


def check_emergence(out, state):
    witness = state["emergence"]
    assert (witness["seed"], witness["turn"], witness["actorId"], witness["sourceId"]) == (
        67723, 4, 63, "turn_4_match_4")
    assert (witness["row"], witness["fromX"], witness["toX"], witness["texture"]) == (
        6, 5, 8, "Turtle_Retracting")
    assert witness["frame"] > 0
    file = out / "TurtleEmergenceUnity.png"
    adb("pull", EXTERNAL + "/" + file.name, file)
    with Image.open(file) as pixels:
        assert pixels.size == (witness["width"], witness["height"]) == (state["width"], state["height"])
        counts = emergence_palette(pixels, witness["pixelX"], witness["pixelY"], witness["radius"])
    result = {**witness, **counts, "path": file.name, "sha256": sha(file)}
    write(out / "TurtleEmergencePixelAudit.json", result)
    threshold = max(25, counts["area"] // 120)
    assert counts["amberPixels"] >= threshold and counts["tealPixels"] >= threshold, (
        "Live emerge frame lacks visible Turtle art in the exact cell; grass may obscure it", counts, threshold)
    return result


def play(out, state, route, checkpoint_rows, capture_first=False):'''
    source = edit(source, "def play(out, state, route, checkpoint_rows, capture_first=False):", new)
    source = edit(source, "    first_capture = None", "    first_capture = None\n    emergence = None")
    source = edit(source, '        if index == 0 and capture_first:',
                '        if route["seed"] == 67723 and index == 3:\n            emergence = check_emergence(out, state)\n'
                '        if index == 0 and capture_first:')
    return edit(source, '"firstActionCapture": first_capture, "clearCapture": images}',
                '"firstActionCapture": first_capture, "clearCapture": images, "emergencePixelAudit": emergence}')


def freeze(source):
    source = edit(source, '    for clear in assessment["clears"]:', r'''    emergence = read(device / "TurtleEmergencePixelAudit.json")
    assert emergence["sourceId"] == "turn_4_match_4" and emergence["actorId"] == 63
    assert sha(device / emergence["path"]) == emergence["sha256"]
    for clear in assessment["clears"]:''')
    return edit(source, '    final = read(device / "FinalManualReport.json")',
                '    assert assessment["clears"][0]["emergencePixelAudit"] == emergence\n'
                '    final = read(device / "FinalManualReport.json")')


def main():
    raw = (PREVIOUS/"DeviceEvidenceManifest.json").read_bytes()
    if sha(raw) != INDEX_SHA:
        raise ValueError("Preserved exact Build059B evidence identity differs")
    indexes = {Path(row["path"]).name:row["sha256"] for row in json.loads(raw)["files"] if "/FrozenHarness/" in row["path"]}
    functions = {"BuildLevel59.ps1": build_script, "ChapterTwoAndroid59BProbe.cs": player,
                 "Invoke-Level59Qa.py": host,"Freeze-Level59DeviceEvidence.py":freeze}
    rows = []
    for file in EXPECTED:
        prior = (PREVIOUS/"FrozenHarness"/file).read_bytes()
        if sha(prior) != indexes[file]:
            raise ValueError(f"Exact frozen B harness file changed: {file}")
        content = retarget(prior.decode("utf-8"))
        if file in functions:
            content = functions[file](content)
        new_name = file.replace("ChapterTwoAndroid59B", "ChapterTwoAndroid59C")
        data=content.encode("utf-8")
        (HERE/new_name).write_bytes(data)
        rows.append({"path":new_name,"priorSHA256":sha(prior),"sha256":sha(data)})
    (HERE/"ToolDelta.json").write_text(json.dumps({"build":"Build059C","versionCode":24,
        "priorDeviceEvidenceSHA256":INDEX_SHA,"files":rows},indent=2)+"\n",encoding="utf-8")


if __name__=="__main__":
    main()
