#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class UpdatedArtRow
        {
            public int level, checks, grassCells, flowerCells, width, height, magentaPixels;
            public string screenshot;
            public List<string> approvedTextures = new List<string>();
        }
        [Serializable] sealed class UpdatedArtReport
        {
            public string scope = "Actual Unity GameplayScreen components, approved Chapter 1 texture bindings and 720x1600 Game View PNG readback. No Android claim.";
            public string status = "IN_PROGRESS";
            public List<UpdatedArtRow> levels = new List<UpdatedArtRow>();
        }
        static readonly UpdatedArtReport updatedArtReport = new UpdatedArtReport();
        static T ArtField<T>(GameplayScreen game, string name) => (T)typeof(GameplayScreen).GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
        static bool ArtTextureRetained(M46AtlasBank bank, Texture2D texture) =>
            ((System.Collections.Generic.HashSet<Texture2D>)typeof(M46AtlasBank).GetField("externalTextures",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bank)).Contains(texture);

        static void VerifyUpdatedChapterTwoArtwork(GameplayScreen game, LevelData level)
        {
            if (level.chapterTwoReferenceVersion != 1) return;
            var row = new UpdatedArtRow { level = level.globalLevel };
            updatedArtReport.levels.RemoveAll(previous => previous.level == row.level);
            updatedArtReport.levels.Add(row);
            void Check(bool condition, string message)
            {
                row.checks++;
                Require(condition, $"Updated Level {level.globalLevel} artwork: {message}");
            }
            var bank = ArtField<M46AtlasBank>(game, "bank");
            var presentation = ArtField<BoardPresentation>(game, "presentation");
            var hud = game.GetComponent<GameplayHUD>();
            var visible = game.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sprite).ToArray();
            void Body(string key, string path, bool rendered = true)
            {
                var expected = Resources.Load<Texture2D>(path);
                var sprite = bank.Get(new DrawSprite { bank = "body", key = key });
                Check(expected && sprite && sprite.texture == expected, $"{key} must use approved {path}.");
                if (rendered) Check(visible.Any(renderer => renderer.sprite.texture == expected),
                    $"The actual GameplayScreen must display {key} with the approved texture.");
                if (!row.approvedTextures.Contains(path)) row.approvedTextures.Add(path);
            }

            foreach (var crate in level.obstacles.Where(piece => piece.family == "crate" && piece.hp <= 3).Select(piece => piece.hp).Distinct())
            {
                string key = "crate_" + crate;
                var binding = game.uiAssets.boards.bodies.Single(body => body.key == key);
                Body(key, binding.resource);
            }
            if (level.obstacles.Any(piece => piece.family == "ghostbox"))
            {
                Body("ghostbox_1", "HOTR_Obstacles401/SpiritChest_Closed");
                Body("ghostbox_open", "HOTR_Obstacles401/SpiritChest_Open", false);
                Body("ghostSpirit325", "HOTR_Obstacles325/GhostSpirit", false);
            }
            if (level.obstacles.Any(piece => piece.family == "cabinet"))
            {
                Check(presentation.CabinetColors431, "The current color-selective Cabinet presentation must be enabled.");
                Body("cabinetClosed431", "HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_Closed");
                Body("cabinetFrame431", "HOTR_GameplayR2/Obstacles/Obstacle_Cabinet_OpenEmpty", false);
                Body("cabinetLight431", "HOTR_GameplayR2/Obstacles/Obstacle_Rainlight_Child", false);
            }
            if (level.obstacles.Any(piece => piece.family == "violet"))
            {
                var bed = ArtField<ConnectedGrassBed413>(game, "grassBed");
                Check(presentation.GrassViolets413 && bed != null,
                    "The approved connected grass/flower component must replace legacy purple tile artwork.");
                row.grassCells = bed.VisibleCells;
                row.flowerCells = bed.FlowerCells447;
                Check(row.grassCells == level.obstacles.Count(piece => piece.family == "violet"),
                    "The connected bed must cover every authored foliage cell.");
                int flowers = level.obstacles.Count(piece => piece.family == "violet" && piece.hp > 1);
                Check(flowers == 0 || presentation.FlowerGrass447 && row.flowerCells == flowers,
                    "Two-hit foliage must show the approved flowers above its grass stage.");
                var mesh = game.GetComponentsInChildren<MeshRenderer>(true).Single(renderer => renderer.name == "Connected grass bed 413");
                Check(mesh.sharedMaterials.Any(material => material.mainTexture == Resources.Load<Texture2D>("HOTR_Grass413/Bed")),
                    "The live bed mesh must bind the approved green texture.");
                if (flowers > 0) Check(mesh.sharedMaterials.Any(material => material.mainTexture == Resources.Load<Texture2D>("HOTR_Flowers447/Flowers")),
                    "The live flower mesh must bind the approved flower texture.");
                if (flowers > 0) Check(bed.FlowerTexture447 && ArtTextureRetained(bank, bed.FlowerTexture447),
                    "The live flower material must retain its texture independently of sprite-cache LRU use.");
                Check(hud.VioletGoalIcon && (hud.VioletGoalIcon.texture == Resources.Load<Texture2D>("HOTR_Grass413/Icon") ||
                    hud.VioletGoalIcon.texture == Resources.Load<Texture2D>("HOTR_Flowers447/Flowers")),
                    "The foliage HUD must use the updated grass or flower objective artwork.");
                row.approvedTextures.Add("HOTR_Grass413/Bed");
                if (flowers > 0) row.approvedTextures.Add("HOTR_Flowers447/Flowers");
            }
            if (level.obstacles.Any(piece => piece.family == "emerald"))
            {
                Check(ArtField<EmeraldColumnVisual417>(game, "emeraldVisual") != null && EmeraldColumnVisual417.EnabledFor(level),
                    "The approved continuous Emerald rod, grinder and casing component must be active.");
                Check(hud.EmeraldGoalIcon && hud.EmeraldGoalIcon.texture == Resources.Load<Texture2D>("HOTR_Emerald417/Atlas"),
                    "The Emerald HUD must use the approved crystal-chip atlas.");
                row.approvedTextures.Add("HOTR_Emerald417/Rod");
                if (level.emeraldSleeveLayers > 0) row.approvedTextures.Add("HOTR_Sleeve419/Sleeve");
            }
            if (level.obstacles.Any(piece => piece.family == "referencevault"))
            {
                var safe = ArtField<SafeVisual416>(game, "safeVisual");
                Check(safe != null && safe.Preview && safe.Preview.texture == Resources.Load<Texture2D>("HOTR_Safe416/Safe"),
                    "The Reference Vault must use the approved wooden Safe with actual folding doors.");
                Check(ArtTextureRetained(bank, safe.Preview.texture),
                    "The live Safe material must retain its shared texture independently of sprite-cache LRU use.");
                row.approvedTextures.Add("HOTR_Safe416/Safe");
            }
            Check(game.Model.Level.id == level.id && game.Model.Turn == 0,
                "Artwork checks must leave the actual authored opening unchanged.");
        }

        static void VerifyUpdatedArtworkReadback(LevelData level)
        {
            if (level.chapterTwoReferenceVersion != 1) return;
            var row = updatedArtReport.levels.Single(entry => entry.level == level.globalLevel);
            string file = Path.Combine(ScreenshotFolder, $"Level{level.globalLevel}.png");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Require(texture.LoadImage(File.ReadAllBytes(file)), "Unable to decode the actual GameplayScreen capture.");
                row.width = texture.width; row.height = texture.height; row.screenshot = file;
                row.magentaPixels = texture.GetPixels32().Count(pixel => pixel.r > 250 && pixel.g < 5 && pixel.b > 250 && pixel.a > 240);
                row.checks++;
                Require(row.width == CaptureWidth && row.height == CaptureHeight && row.magentaPixels < row.width * row.height / 2000,
                    $"Updated Level {level.globalLevel} GPU capture has incorrect dimensions or a missing-material region.");
            }
            finally { UnityEngine.Object.Destroy(texture); }
            updatedArtReport.levels.Sort((a, b) => a.level.CompareTo(b.level));
            updatedArtReport.status = updatedArtReport.levels.Count == 50 ? "PASS_UPDATED_CHAPTER_TWO_ART" : "IN_PROGRESS";
            string folder = Path.Combine(Root, "ReferenceParity");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "UpdatedArtGameplayScreen.json"), JsonUtility.ToJson(updatedArtReport, true) + "\n");
        }
    }
}
#endif
