#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string VaultCaptureOption = "HOTR_VAULT_FOOTPRINTS";

        [Serializable] sealed class VaultOpeningEvidence
        {
            public int level;
            public string definition, definitionSha256;
            public List<VaultBodyEvidence> bodies = new List<VaultBodyEvidence>();
        }

        [Serializable] sealed class VaultBodyEvidence
        {
            public int x, y, columns, rows, quota, phaseColor, rendererCount;
            public string family, rendering, counterStyle;
            public Rect footprintPixels, drawnPixels, counterPixels;
            public int protectedArtworkSamples;
            public float centerErrorPixels, maximumHardwareAspectError;
        }

        [InitializeOnLoadMethod]
        static void ResumeVaultCapture()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(VaultCaptureOption) == "1")
                capture = VaultOpeningScreens();
        }

        public static void CaptureVaultFootprints()
        {
            Environment.SetEnvironmentVariable(VaultCaptureOption, "1");
            capture = VaultOpeningScreens();
            CaptureOpenings();
        }

        static Rect PixelRect(Vector2 lower, Vector2 upper) =>
            Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);

        static Rect ProjectBounds(Camera camera, Bounds bounds) =>
            PixelRect(camera.WorldToScreenPoint(bounds.min), camera.WorldToScreenPoint(bounds.max));

        static Rect ProjectFootprint(LevelData level, Piece piece, int width, int height, Camera camera, Transform board)
        {
            Vector3 min = new Vector3(piece.x - level.columns * .5f, piece.y - level.rows * .5f);
            return PixelRect(camera.WorldToScreenPoint(board.TransformPoint(min)),
                camera.WorldToScreenPoint(board.TransformPoint(min + new Vector3(width, height))));
        }

        static float MaxEdgeError(Rect actual, Rect target) => Mathf.Max(
            Mathf.Abs(actual.xMin - target.xMin), Mathf.Abs(actual.xMax - target.xMax),
            Mathf.Abs(actual.yMin - target.yMin), Mathf.Abs(actual.yMax - target.yMax));

        static Rect Union(IEnumerable<Rect> rectangles)
        {
            var items = rectangles.ToArray();
            return Rect.MinMaxRect(items.Min(r => r.xMin), items.Min(r => r.yMin),
                items.Max(r => r.xMax), items.Max(r => r.yMax));
        }

        static IEnumerable<Vector2> VaultHardwareSamples()
        {
            // Centers of the hardware on the approved Safe416 painting, in bottom-up Unity UVs.
            foreach (float x in new[] {.075f,.925f})
                foreach (float y in new[] {.095f,.925f}) yield return new Vector2(x,y);
            foreach (float x in new[] {.216f,.5f,.783f})
                foreach (float y in new[] {.09f,.922f}) yield return new Vector2(x,y);
            foreach (float x in new[] {.067f,.933f})
                foreach (float y in new[] {.297f,.518f,.747f}) yield return new Vector2(x,y);
            foreach (float x in new[] {.115f,.885f})
                foreach (float y in new[] {.256f,.301f,.345f,.712f,.756f,.795f}) yield return new Vector2(x,y);
            yield return new Vector2(.43f,.50f);
            yield return new Vector2(.57f,.50f);
        }

        static void RecordHardwareScale(Vector2 witness, float horizontal, float vertical, VaultBodyEvidence body)
        {
            float aspectError = Mathf.Abs(horizontal / vertical - 1);
            body.maximumHardwareAspectError = Mathf.Max(body.maximumHardwareAspectError, aspectError);
            Require(aspectError < .01f, $"Safe hardware at {witness} is stretched by {horizontal/vertical:F3}");
        }

        static void CheckSpriteHardware(SpriteRenderer[] strips, Camera camera, VaultBodyEvidence body)
        {
            var texture = strips[0].sprite.texture;
            foreach (var witness in VaultHardwareSamples())
            {
                var location = new Vector2(witness.x * texture.width, witness.y * texture.height);
                var matches = strips.Where(r => r.sprite.rect.Contains(location)).ToArray();
                Require(matches.Length == 1, $"Expected one painted hardware sample at {witness}, found {matches.Length}");
                var sprite = matches[0].sprite;
                var onScreen = ProjectBounds(camera, matches[0].bounds);
                RecordHardwareScale(witness, onScreen.width / sprite.rect.width, onScreen.height / sprite.rect.height, body);
                body.protectedArtworkSamples++;
            }
        }

        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;

        static void CheckHingedHardware(Renderer[] parts, Camera camera, Texture2D texture, VaultBodyEvidence body)
        {
            foreach (var witness in VaultHardwareSamples())
            {
                bool found=false;
                foreach (var part in parts)
                {
                    var mesh=part.GetComponent<MeshFilter>().sharedMesh;
                    var screen=mesh.vertices.Select(v=>(Vector2)camera.WorldToScreenPoint(part.transform.TransformPoint(v))).ToArray();
                    var uv=mesh.uv;
                    var indices=mesh.triangles;
                    for (int i=0; i<indices.Length; i+=3)
                    {
                        int a=indices[i], b=indices[i+1], c=indices[i+2];
                        Vector2 ub=uv[b]-uv[a], uc=uv[c]-uv[a], sample=witness-uv[a];
                        float det=Cross(ub,uc);
                        if (Mathf.Abs(det)<.000001f) continue;
                        float alongB=Cross(sample,uc)/det, alongC=Cross(ub,sample)/det;
                        if (alongB<-.00001f || alongC<-.00001f || alongB+alongC>1.00001f) continue;
                        Vector2 pb=screen[b]-screen[a], pc=screen[c]-screen[a];
                        Vector2 du=(uc.y*pb-ub.y*pc)/det, dv=(ub.x*pc-uc.x*pb)/det;
                        Require(Mathf.Abs(Vector2.Dot(du.normalized,dv.normalized))<.001f, "Closed door hardware is sheared");
                        RecordHardwareScale(witness,du.magnitude/texture.width,dv.magnitude/texture.height,body);
                        found=true;
                    }
                }
                Require(found, $"Closed door mesh lost painted hardware at {witness}");
                body.protectedArtworkSamples++;
            }
        }

        static void CheckVaultCounter(GameplayHUD hud, VaultBodyEvidence body)
        {
            var badge = hud.GetComponentsInChildren<RectTransform>().Single(node =>
                node.name == "Safe centered active color lock" && Vector2.Distance(node.position,body.footprintPixels.center)<1);
            var label = badge.Find("Remaining tiles").GetComponent<Text>();
            var icon = badge.Find("Required tile").GetComponent<Image>();
            string key = body.phaseColor==BoardModel.VoltColor ? GameplayHUD.GoalSprite("volt") : "tile"+body.phaseColor;
            Require(label.text==body.quota.ToString() && label.canvasRenderer.GetMesh().vertexCount>0,
                $"Incorrect rendered quota at {body.x},{body.y}");
            Require(icon.sprite==hud.assets.Get(key) && icon.preserveAspect && icon.canvasRenderer.GetMesh().vertexCount>0,
                $"Missing required tile {key} at {body.x},{body.y}");
            var corners = new Vector3[4];
            badge.GetWorldCorners(corners);
            body.counterPixels = PixelRect(corners[0], corners[2]);
            body.centerErrorPixels = Vector2.Distance(body.counterPixels.center,body.footprintPixels.center);
            body.counterStyle = "Required tile and remaining quantity";
            Require(body.centerErrorPixels < 1 && Mathf.Abs(body.counterPixels.width/body.counterPixels.height-112f/68f)<.01f,
                "Vault quota chip is off center or distorted");
        }

        static VaultOpeningEvidence InspectVaultOpening(GameplayScreen game, Texture2D texture)
        {
            var level = game.Model.Level;
            var camera = ArtField<Camera>(game, "view");
            var board = ArtField<Transform>(game, "root");
            var renderers = board.GetComponentsInChildren<Renderer>().Where(r => r.enabled &&
                (r is SpriteRenderer sprite ? sprite.sprite && sprite.sprite.texture == texture :
                r is MeshRenderer && r.sharedMaterial && r.sharedMaterial.mainTexture == texture)).ToArray();
            var levelAsset = game.uiAssets.boards.levels[level.globalLevel-1];
            var result = new VaultOpeningEvidence {level=level.globalLevel, definition=AssetDatabase.GetAssetPath(levelAsset)};
            using (var hash = System.Security.Cryptography.SHA256.Create())
                result.definitionSha256 = BitConverter.ToString(hash.ComputeHash(levelAsset.bytes)).Replace("-", "").ToLowerInvariant();
            var assigned = new HashSet<Renderer>();
            foreach (var anchor in game.Model.Pieces.Values.Where(p => p.IsAnchor && (p.family == "referencevault" || p.family == "safe")))
            {
                var members = game.Model.Pieces.Values.Where(p => p.family==anchor.family &&
                    (p.id == anchor.id || p.ownerId == anchor.id)).ToArray();
                int width = members.Max(p=>p.x) - anchor.x + 1, height = members.Max(p=>p.y) - anchor.y + 1;
                Require(members.Length == width * height, "Irregular safe occupancy");
                var footprint = ProjectFootprint(level, anchor, width, height, camera, board);
                var parts = renderers.Where(r => footprint.Contains(camera.WorldToScreenPoint(r.bounds.center))).ToArray();
                Require(parts.Length > 0 && parts.All(assigned.Add), "Expected dedicated visible safe body renderers");
                var body = new VaultBodyEvidence {family=anchor.family, x=anchor.x, y=anchor.y, columns=width, rows=height,
                    quota=anchor.hp, phaseColor=anchor.color, footprintPixels=footprint, drawnPixels=Union(parts.Select(r=>ProjectBounds(camera,r.bounds))),
                    rendererCount=parts.Length};
                Require(MaxEdgeError(body.drawnPixels, footprint) < 1.1f, $"Vault misses its model rectangle on level {level.globalLevel}");
                if (SafePresentation416.EnabledFor(level))
                {
                    body.rendering="Hinged doors";
                    Require(parts.Length == 3 && parts.All(p=>p is MeshRenderer), "Expected fixed frame and two hinged door meshes");
                    CheckHingedHardware(parts,camera,texture,body);
                }
                else
                {
                    body.rendering = width == height ? "Square sprite" : "Proportional strips";
                    var strips = parts.OfType<SpriteRenderer>().ToArray();
                    Require(strips.Length == parts.Length && (width == height ? strips.Length == 1 : strips.Length >= 3) &&
                        strips.All(s=>s.sortingOrder==10 && s.maskInteraction==SpriteMaskInteraction.VisibleInsideMask),
                        $"Vault footprint {width}x{height} has incorrect rendered parts or mask");
                    float area=parts.Sum(p=>{var b=ProjectBounds(camera,p.bounds);return b.width*b.height;});
                    Require(Mathf.Abs(area / (footprint.width * footprint.height) - 1) < .002f, "Vault strips overlap or leave gaps");
                    CheckSpriteHardware(strips, camera, body);
                }
                CheckVaultCounter(game.GetComponent<GameplayHUD>(), body);
                result.bodies.Add(body);
            }
            Require(assigned.Count==renderers.Length && result.bodies.Count>0, "Unassigned vault artwork on the live board");
            return result;
        }

        static IEnumerator VaultOpeningScreens()
        {
            Require(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null, "Graphics device required");
            GameLocale.Select(0);
            var assets = ChapterThreeAssets();
            var game = new GameObject("Vault footprint evidence").AddComponent<GameplayScreen>();
            game.uiAssets=assets.gameplay; game.initialLevel=10; game.showLevelIntro=false;
            game.HintsEnabled=false; game.ReviewInputBlocked=true;
            var texture = Resources.Load<Texture2D>("HOTR_Safe416/Safe");
            Require(texture, "Approved vault painting missing");
            while (Screen.width!=CaptureWidth || Screen.height!=CaptureHeight || !game.Ready) yield return null;
            var levels = game.uiAssets.boards.levels.Select(t=>JsonUtility.FromJson<LevelData>(t.text))
                .Where(level=>level.globalLevel<=300 && level.obstacles.Any(o=>o.family=="safe" || o.family=="referencevault"));
            int levelsChecked=0, bodiesChecked=0;
            var inputHashes = new List<string>();
            foreach (var level in levels)
            {
                captureDeadline=EditorApplication.timeSinceStartup + 115;
                if (game.CurrentLevel!=level.globalLevel) game.Load(level.globalLevel - 1, (uint)level.tileSeed);
                do {yield return null;} while (!game.InitializationComplete || game.Busy);
                var hud = game.GetComponent<GameplayHUD>();
                Require(game.CurrentLevel==level.globalLevel && game.Model.Turn==0 && !hud.IsBlocking, "Opening is obscured");
                var plate = CapturePlate($"Level{level.globalLevel:000}.png");
                while (plate.MoveNext()) yield return plate.Current;
                Canvas.ForceUpdateCanvases();
                var result = InspectVaultOpening(game,texture);
                File.WriteAllText(Path.Combine(ScreenshotFolder,$"Level{level.globalLevel:000}.json"),JsonUtility.ToJson(result,true));
                inputHashes.Add($"  \"{Path.GetFileName(result.definition)}\": \"{result.definitionSha256}\"");
                levelsChecked++; bodiesChecked+=result.bodies.Count;
                Debug.Log($"CHAPTER{(level.globalLevel-1)/50+1}_CAPTURE_OK {level.globalLevel}");
                Debug.Log($"VAULT_FOOTPRINT_OK {level.globalLevel} bodies={result.bodies.Count}");
                if (level.additionalReferenceVaults?.Length>0)
                {
                    var dual=VerifyDualVaultQuotaPlayback(game);
                    while(dual.MoveNext()) yield return dual.Current;
                }
                if (level.globalLevel==260)
                {
                    var replay=CaptureVaultQuotaAndReveal(game, texture);
                    while (replay.MoveNext()) yield return replay.Current;
                }
            }
            Require(levelsChecked==19 && bodiesChecked==23, $"Unexpected vault inventory: {levelsChecked} levels, {bodiesChecked} bodies");
            File.WriteAllText(Path.Combine(ScreenshotFolder,"LevelInputs.json"), "{\n" + string.Join(",\n",inputHashes) + "\n}\n");
            Debug.Log($"VAULT_FOOTPRINT_COMPLETE {levelsChecked} levels {bodiesChecked} bodies");
        }

        static IEnumerator CaptureVaultQuotaAndReveal(GameplayScreen game, Texture2D texture)
        {
            var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(ScreenshotFolder,"Route260.json")));
            Require(route.level==260 && route.seed==game.CurrentSeed, "Level 260 opening seed differs from the checked route");
            game.DeferTerminalPresentation=true;
            game.playbackSpeed=36;
            bool changed=false, lastTile=false;
            try
            {
                foreach (var move in route.actions)
                {
                    captureDeadline=EditorApplication.timeSinceStartup + 115;
                    Require(game.ReviewReplayMove(move,out string reason),reason);
                    do {yield return null;} while (game.Busy);
                    var anchor=game.Model.Pieces.Values.FirstOrDefault(p=>p.family=="referencevault" && p.IsAnchor);
                    if (anchor==null)
                    {
                        var reveal=CapturePlate("Level260-Reveal.png");
                        while (reveal.MoveNext()) yield return reveal.Current;
                        var root=ArtField<Transform>(game,"root");
                        Require(!root.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled && r.sprite && r.sprite.texture==texture),
                            "Closed vault painting remains after reveal");
                        Debug.Log($"VAULT_REVEAL_OK 260 turn={game.Model.Turn} oneRemaining={lastTile}");
                        Require(changed, "Expected a visible quota change before release");
                        yield break;
                    }
                    if ((!changed && anchor.hp!=8) || (!lastTile && anchor.hp==1))
                    {
                        string name=anchor.hp==1 ? "Level260-LastTile" : "Level260-ChangedQuota";
                        var quota=CapturePlate(name+".png");
                        while (quota.MoveNext()) yield return quota.Current;
                        var observed=InspectVaultOpening(game,texture);
                        File.WriteAllText(Path.Combine(ScreenshotFolder,name+".json"),JsonUtility.ToJson(observed,true));
                        changed=true;
                        lastTile|=anchor.hp==1;
                        Debug.Log($"VAULT_QUOTA_OK 260 turn={game.Model.Turn} remaining={anchor.hp}");
                    }
                }
                throw new InvalidOperationException("The level 260 route never opened the vault");
            }
            finally {game.playbackSpeed=1; game.DeferTerminalPresentation=false;}
        }
    }
}
#endif
