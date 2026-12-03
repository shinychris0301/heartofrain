#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.PreLevel;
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
        [Serializable] sealed class VisibleBinding
        {
            public string family, artwork;
            public int actors, visibleRenderers;
        }

        [Serializable] sealed class ObjectiveBinding
        {
            public string family, hud, prelevel;
            public int count;
        }

        [Serializable] sealed class AssetAuditRow
        {
            public int level;
            public string openingFingerprint, openingImageSHA256, opening, prelevel, introduction;
            public List<VisibleBinding> board = new List<VisibleBinding>();
            public List<ObjectiveBinding> goals = new List<ObjectiveBinding>();
            public int portraitGoalSlots, landscapeGoalSlots;
        }

        [Serializable] sealed class AssetAuditReport
        {
            public string unity = Application.unityVersion;
            public List<AssetAuditRow> levels = new List<AssetAuditRow>();
        }

        static readonly AssetAuditReport CampaignArt = new AssetAuditReport();

        static partial void CreateAssetAudit(GameplayScreen game, PreLevelAssets assets, LevelData level, ref IEnumerator audit)
        {
            audit = CaptureAssetReview(game, assets, level);
        }

        static string ArtPath(Texture texture)
        {
            string path = AssetDatabase.GetAssetPath(texture);
            return string.IsNullOrEmpty(path) ? texture.name : path;
        }

        static void AuditWorld(GameplayScreen game, LevelData level, AssetAuditRow row)
        {
            var sprites = game.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite).ToArray();
            var meshes = game.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh && m.sharedMesh.vertexCount > 0 &&
                m.GetComponent<MeshRenderer>() && m.GetComponent<MeshRenderer>().enabled).ToArray();
            var bank = ArtField<M46AtlasBank>(game, "bank");
            void Body(string label, int count, Texture texture)
            {
                Require(texture, $"Level {row.level} has no board texture for {label}.");
                int visible = sprites.Count(r => r.sprite.texture == texture);
                Require(visible >= count, $"Level {row.level} {label}: {visible} visible bodies for {count} authored actors ({texture.name}).");
                row.board.Add(new VisibleBinding { family = label, actors = count, visibleRenderers = visible, artwork = ArtPath(texture) });
            }
            void Mesh(string label, int count, Texture texture)
            {
                Require(texture, $"Level {row.level} has no mesh texture for {label}.");
                int visible = meshes.Count(m => m.GetComponent<MeshRenderer>().sharedMaterials.Any(mat => mat && mat.mainTexture == texture));
                Require(visible > 0, $"Level {row.level} has no active mesh for {label} ({texture.name}).");
                row.board.Add(new VisibleBinding { family = label, actors = count, visibleRenderers = visible, artwork = ArtPath(texture) });
            }
            var tiles = new Dictionary<int,string> { {1,"Leaf"}, {2,"Heart"}, {4,"Sun"}, {5,"WaterDrop"} };
            foreach (var group in level.initialTiles.GroupBy(tile => tile.color))
                Body(tiles[group.Key], group.Count(), Resources.Load<Texture2D>("HOTR_GameplayR2/Tiles/Tile_" + tiles[group.Key]));
            foreach (var group in level.obstacles.GroupBy(o => o.family))
            {
                int count = group.Count();
                switch (group.Key)
                {
                    case "crate":
                        foreach (var hp in group.GroupBy(o => o.hp))
                            Body("crate HP" + hp.Key, hp.Count(), bank.Get(new DrawSprite {bank="body",key="crate_" + hp.Key}).texture);
                        break;
                    case "emerald":
                        Mesh(group.Key, count, Resources.Load<Texture2D>("HOTR_Emerald417/Atlas"));
                        break;
                    case "referencevault":
                        Mesh(group.Key, count, Resources.Load<Texture2D>("HOTR_Safe416/Safe"));
                        break;
                    case "violet":
                        Mesh(group.Key, count, Resources.Load<Texture2D>("HOTR_Grass413/Bed"));
                        break;
                    default:
                        string path;
                        switch (group.Key)
                        {
                            case "pumpkin": path = "HOTR_ChapterTwoObstacles/Pumpkin_Intact"; break;
                            case "ghostbox": path = "HOTR_Obstacles401/SpiritChest_Closed"; break;
                            case "cabinet": path = "HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_Closed"; break;
                            case "egg": path = "HOTR_Level41/Egg_Intact"; break;
                            case "millcart": path = "HOTR_Turtle51/Turtle_Idle"; break;
                            case "ironseal": path = "HOTR_ChapterTwoObstacles/Knight"; break;
                            case "camera": path = "HOTR_ChapterTwoObstacles/Camera"; break;
                            case "syrupbottle": path = "HOTR_ChapterTwoObstacles/SyrupBottle"; break;
                            case "swordrack": path = "HOTR_ChapterTwoObstacles/SwordRack_Closed"; break;
                            case "laser": path = "HOTR_Guardian442/Guardian_HP3"; break;
                            default: throw new InvalidOperationException("Unreviewed obstacle " + group.Key);
                        }
                        Body(group.Key, count, Resources.Load<Texture2D>(path));
                        break;
                }
            }
            if (level.initialPowerUps.Length > 0)
            {
                var presentation = ArtField<BoardPresentation>(game, "presentation");
                var draws = presentation.Sample(null, game.Model.Snapshot(), Time.time, 0);
                foreach (var piece in game.Model.Pieces.Values.Where(p => p.family == "power"))
                {
                    var draw = draws.Single(d => d.pieceId == piece.id && d.bank == "originalPower" && d.order == 10);
                    Require(draw.atlas == BoardPresentation.PowerAtlas(piece.power), "Unexpected power atlas.");
                    var sprite = bank.Get(draw);
                    Require(sprite && sprite.texture, "Missing power animation frame.");
                    int visible = sprites.Count(r => r.sprite.texture == sprite.texture) + meshes.Count(m =>
                        m.GetComponent<MeshRenderer>().sharedMaterials.Any(mat => mat && mat.mainTexture == sprite.texture));
                    Require(visible > 0, "Opening power texture is absent from the GameplayScreen.");
                    row.board.Add(new VisibleBinding { family = "power " + piece.power, actors = 1, visibleRenderers = visible, artwork = ArtPath(sprite.texture) });
                }
            }
            if (level.goals.Any(g => g.family == "floor"))
            {
                string name = level.soilMode ? "Connected soil region" : "Connected floor region";
                var mesh = game.GetComponentsInChildren<MeshFilter>(true).Single(m => m.name == name);
                int cells = level.soilMode ? game.Model.Active.Count - game.Model.CoveredFloor.Count : game.Model.CoveredFloor.Count;
                Require(mesh.sharedMesh && mesh.sharedMesh.vertexCount == cells * 4, $"Level {row.level} {name} geometry differs from the model.");
                var material = mesh.GetComponent<MeshRenderer>().sharedMaterial;
                Require(material && material.shader && material.shader.isSupported, name + " shader unavailable.");
                row.board.Add(new VisibleBinding { family = name, actors = cells, visibleRenderers = cells > 0 ? 1 : 0, artwork = AssetDatabase.GetAssetPath(material.shader) });
            }
        }

        static string GoalAsset(Sprite icon)
        {
            Require(icon && icon.texture, "Missing goal sprite.");
            return ArtPath(icon.texture);
        }

        static int CheckGoalLayout(PreLevelViewData state, float width, float height)
        {
            var frame = PreLevelLayout.Build(width, height, state);
            var slots = frame.elements.Where(item => item.id.StartsWith("target-slot-", StringComparison.Ordinal)).ToArray();
            Require(slots.Length == state.goals.Length, $"Level {state.level} omits a prelevel target at {width} × {height}.");
            var panel = frame.elements.Single(e => e.id == "panel");
            float previousRight = 0;
            foreach (var slot in slots)
            {
                Require(slot.width >= 40 && slot.x >= previousRight - .01f && slot.x + slot.width <= panel.width,
                    $"Level {state.level} prelevel targets overlap or exceed the panel at {width} × {height}.");
                previousRight = slot.x + slot.width;
            }
            return slots.Length;
        }

        static IEnumerator CaptureAssetReview(GameplayScreen game, PreLevelAssets assets, LevelData level)
        {
            var row = new AssetAuditRow { level = level.globalLevel, openingFingerprint = CampaignReplayRules.Fingerprint(game.Model),
                opening = $"Level{level.globalLevel}.png" };
            row.openingImageSHA256 = CatalogDigest(File.ReadAllBytes(Path.Combine(ScreenshotFolder, row.opening)));
            AuditWorld(game, level, row);
            var hud = game.GetComponent<GameplayHUD>();
            var session = new PreLevelSession(assets.initialStock);
            session.Open(level.globalLevel, 5, level.goals.Select(g => new PreLevelGoal { family = g.family, count = g.count }).ToArray(),
                assets.rewardCoins, assets.rewardStars);
            typeof(PreLevelViewData).GetField("definition", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(session.View, level);
            row.portraitGoalSlots = CheckGoalLayout(session.View, 320, 700);
            row.landscapeGoalSlots = CheckGoalLayout(session.View, 800, 420);

            var host = new GameObject("Prelevel artwork verification");
            var home = host.AddComponent<HomePage>();
            home.enabled = false;
            var modal = host.AddComponent<PreLevelModal>();
            modal.assets = assets;
            modal.home = home;
            try
            {
                modal.Show(session.View);
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < level.goals.Length; i++)
                {
                    var target = level.goals[i];
                    var panel = hud.GetComponentsInChildren<Transform>().Single(t => t.name == "Goal " + target.family);
                    var icon = panel.GetComponentsInChildren<Image>().Single();
                    var popup = modal.GetComponentsInChildren<Image>().Single(image => image.name == "target-" + i);
                    string counter = target.count.ToString();
                    Require(panel.GetComponentInChildren<Text>().text == counter &&
                        modal.GetComponentsInChildren<Text>().Single(t => t.name == "target-count-" + i).text == counter,
                        $"Level {row.level} {target.family} HUD/prelevel objective count differs.");
                    string hudAsset = GoalAsset(icon.sprite), preAsset = GoalAsset(popup.sprite);
                    Require(hudAsset == preAsset && icon.sprite.rect == popup.sprite.rect, $"Level {row.level} {target.family} HUD/prelevel artwork differs: {hudAsset}, {preAsset}.");
                    string key = target.family == "ironseal" ? "knight_1" : target.family == "sword" ? "sword_1" : target.family == "millcart" ? "turtle_1" : null;
                    if (key != null) Require(icon.sprite.texture == game.uiAssets.Get(key).texture, $"Level {row.level} incorrect {key}.");
                    row.goals.Add(new ObjectiveBinding { family = target.family, count = target.count, hud = hudAsset, prelevel = preAsset });
                }
                if (row.level == 75 || row.level == 81 || row.level == 91)
                {
                    row.prelevel = $"PreLevel{row.level}.png";
                    float ready = Time.realtimeSinceStartup + .26f;
                    while (Time.realtimeSinceStartup < ready) yield return null;
                    var plate = CapturePlate(row.prelevel);
                    while (plate.MoveNext()) yield return null;
                }
            }
            finally
            {
                modal.Hide();
                UnityEngine.Object.Destroy(host);
            }
            if (row.level == 81 || row.level == 91)
            {
                var card = ObstacleIntroductionRules.Plan(level, row.level - 1, false, false).Single();
                string key = row.level == 81 ? "knight_1" : "swordrack_closed";
                Require(card.ArtKey == key && game.ObstacleIntroductionSprite(key).texture == game.uiAssets.Get(key).texture,
                    $"Level {row.level} introduction artwork differs from its board.");
                row.introduction = $"Introduction{row.level}.png";
                var intro = CaptureObstacleLesson(game, card, row.introduction);
                while (intro.MoveNext()) yield return null;
            }
            Require(row.openingFingerprint == CampaignReplayRules.Fingerprint(game.Model) && game.Model.Turn == 0,
                $"Level {row.level} changed while inspecting the UI.");
            CampaignArt.levels.Add(row);
            File.WriteAllText(Path.Combine(ScreenshotFolder, "VisualAudit.json"), JsonUtility.ToJson(CampaignArt, true));
        }
    }
}
#endif
