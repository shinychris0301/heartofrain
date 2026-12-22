using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    // Board and goal art share the same 2D silhouettes and state colours.
    internal static class ChapterFourArtwork
    {
        const int DefaultSize = 112;
        const int FrostSize = 224;
        internal const int FrostSouthWest = 16, FrostSouthEast = 32, FrostNorthWest = 64, FrostNorthEast = 128;
        const string PaintedPath = "HOTR_ChapterFourPaint/";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Color[] frostPanePaint;
        static int frostPaneSize;
        static bool frostPaneLoaded;
        static Color Ink(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        static readonly Color umber = Ink(0x39211f), copper = Ink(0x8c4a31), gold = Ink(0xeeb452), goldLight = Ink(0xffe6a3);
        static readonly Color deepTeal = Ink(0x183f47), iceBlue = Ink(0x48b4be), iceLight = Ink(0xd0ffff);
        static readonly Color rosewood = Ink(0x784034), apricot = Ink(0xde8f4e), leaf = Ink(0x6da78a);

        internal static bool Has(string key)
        {
            if (key != null && (key.StartsWith("frostPanel_", StringComparison.Ordinal) ||
                key.StartsWith("frostCrack_", StringComparison.Ordinal) ||
                key.StartsWith("frostPanePiece_", StringComparison.Ordinal) ||
                key.StartsWith("frostShard_", StringComparison.Ordinal))) return true;
            switch (key)
            {
                case "frosttrellis_1": case "frosttrellis_2": case "frosttrellis_3": case "frosttrellis_4":
                case "blossomreel": case "blossomreelMiddle": case "blossomreelTip":
                case "reelBloom": case "reelPollen":
                case "watchlantern_1": case "watchlantern_2": case "watchlanternHolding":
                case "lanternTether": case "lanternCaptureBeam": case "lanternHeldLight": case "lanternThreshold": case "lanternBronze":
                case "petal": case "petalBed": case "petalBedGlint": case "frostGoal": case "brassChip":
                case "woodSplinter": case "blossomPetal": case "blossomLeaf":
                case "frostPowder": case "frostFractureFlash": case "frostRailShard":
                case "lanternGlass": case "obstacleMist":
                    return true;
                default:
                    return false;
            }
        }

        internal static Sprite Get(string key)
        {
            if (sprites.TryGetValue(key, out var cached) && cached) return cached;
            if (PaintedSprite(key, out var imported))
            {
                sprites[key] = imported;
                return imported;
            }
            bool panel = key.StartsWith("frostPanel_", StringComparison.Ordinal);
            bool crack = key.StartsWith("frostCrack_", StringComparison.Ordinal);
            bool panePiece = key.StartsWith("frostPanePiece_", StringComparison.Ordinal);
            int size = panel || crack || panePiece ? FrostSize : DefaultSize;
            var pivot = Point(.5f, .5f);
            var paint = new Painter(size);
            if (panel) paint.FrostPanel(int.Parse(key.Substring(11)));
            else if (crack) DrawFrostCracks(paint, key[key.Length - 1] - '0');
            else if (panePiece)
            {
                int half = key[key.Length - 1] - '0';
                paint.FrostPanePiece(half);
                pivot = FrostPanePiecePivot(half);
            }
            else if (key.StartsWith("frostShard_", StringComparison.Ordinal)) DrawFrostShard(paint, key[key.Length - 1] - '0');
            else switch (key)
            {
                case "frosttrellis_1": case "frosttrellis_2": case "frosttrellis_3": case "frosttrellis_4":
                    DrawTrellis(paint, key[key.Length - 1] - '0');
                    break;
                case "blossomreel": case "blossomreelMiddle": case "blossomreelTip":
                    DrawReel(paint, key);
                    break;
                case "reelBloom":
                    DrawReelBloom(paint);
                    break;
                case "reelPollen":
                    paint.Ellipse(.49f, .43f, .31f, .26f, Ink(0xb06330), Ink(0xffbf57), .24f);
                    paint.Ellipse(.48f, .51f, .19f, .17f, Ink(0xef963b), Ink(0xfff2af), .24f);
                    paint.Ellipse(.40f, .57f, .071f, .048f, Ink(0xffdc76), Ink(0xffffd6), .25f);
                    break;
                case "watchlantern_1": case "watchlantern_2":
                    DrawLantern(paint, key == "watchlantern_2");
                    break;
                case "watchlanternHolding":
                    DrawLanternWindows(paint, true);
                    break;
                case "lanternTether":
                    paint.LanternTether();
                    break;
                case "lanternCaptureBeam":
                    paint.LanternCaptureBeam();
                    break;
                case "lanternHeldLight":
                    paint.LanternHeldLight();
                    break;
                case "lanternThreshold":
                    paint.Poly(Ink(0x356762), Ink(0xb1e5c4), Point(.047f,.39f), Point(.15f,.50f),
                        Point(.047f,.61f), Point(.085f,.61f), Point(.192f,.50f), Point(.085f,.39f));
                    paint.Ellipse(.067f,.50f,.022f,.028f,Ink(0x4a9c8b),Ink(0xf1ffcb));
                    break;
                case "lanternBronze":
                    paint.Poly(Ink(0x4b2b1d),Ink(0xa3673d),Point(.08f,.23f),Point(.19f,.60f),
                        Point(.53f,.78f),Point(.91f,.75f),Point(.78f,.48f),Point(.45f,.46f));
                    paint.Poly(Ink(0xae6a3d),Ink(0xffdf9a),Point(.19f,.60f),Point(.53f,.82f),
                        Point(.91f,.75f),Point(.62f,.70f),Point(.36f,.56f));
                    break;
                case "petalBedGlint":
                    DrawPetalBedGlint(paint);
                    break;
                case "blossomLeaf":
                    paint.Poly(DeepLeaf, leaf, Point(.08f,.18f), Point(.12f,.62f), Point(.47f,.88f), Point(.91f,.86f), Point(.80f,.42f), Point(.44f,.20f));
                    paint.Poly(leaf, goldLight, Point(.16f,.25f), Point(.40f,.48f), Point(.81f,.79f), Point(.53f,.47f));
                    break;
                case "frostGoal":
                    paint.FrostPanel(0);
                    break;
                case "frostPowder":
                    paint.FrostPowder();
                    break;
                case "frostFractureFlash":
                    DrawFrostFractureFlash(paint);
                    break;
                case "frostRailShard":
                    DrawFrostRailFragment(paint);
                    break;
                case "lanternGlass":
                    paint.Poly(Ink(0x2a5457), Ink(0xbde8b0), Point(.13f,.62f), Point(.32f,.91f), Point(.71f,.64f),
                        Point(.83f,.22f), Point(.43f,.12f));
                    paint.Poly(Ink(0x6bb2a0), goldLight, Point(.13f,.62f), Point(.32f,.91f), Point(.56f,.58f), Point(.43f,.12f));
                    break;
                case "obstacleMist":
                    paint.Mist();
                    break;
                case "brassChip":
                    paint.Poly(umber, gold, Point(.10f,.68f), Point(.34f,.88f), Point(.92f,.63f), Point(.70f,.23f), Point(.37f,.18f));
                    paint.Poly(copper, goldLight, Point(.10f,.68f), Point(.34f,.88f), Point(.92f,.63f), Point(.47f,.49f));
                    break;
                case "woodSplinter":
                    paint.Poly(umber, apricot, Point(.07f,.45f), Point(.78f,.76f), Point(.94f,.57f), Point(.69f,.36f), Point(.24f,.27f));
                    paint.Poly(copper, gold, Point(.07f,.45f), Point(.78f,.76f), Point(.94f,.57f), Point(.28f,.47f));
                    break;
                case "blossomPetal":
                    DrawReelPetal(paint);
                    break;
                default:
                    return null;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Chapter Four " + key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(paint.Pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), pivot, size, 0, SpriteMeshType.FullRect);
            sprite.name = key;
            sprites[key] = sprite;
            return sprite;
        }

        static bool PaintedSprite(string key, out Sprite sprite)
        {
            switch (key)
            {
                case "frostGoal":
                    sprite = Resources.Load<Sprite>(PaintedPath + "frostPane");
                    return sprite;
                case "blossomreel": case "blossomreelMiddle": case "blossomreelTip":
                case "watchlantern_1": case "watchlantern_2": case "watchlanternHolding":
                case "petal": case "petalBed":
                    sprite = Resources.Load<Sprite>(PaintedPath + key);
                    return sprite;
                default:
                    sprite = null;
                    return false;
            }
        }

        static void LoadFrostPane()
        {
            if (frostPaneLoaded) return;
            frostPaneLoaded = true;
            if (!PaintedSprite("frostGoal", out var pane)) return;
            var sample = pane.texture;
            if (!sample.isReadable || sample.width != sample.height) return;
            frostPaneSize = sample.width;
            frostPanePaint = sample.GetPixels();
        }

        internal static void Warm(ICollection<string> families)
        {
            if (families.Contains("frosttrellis"))
            {
                for (int hp = 1; hp <= 4; hp++) Get("frosttrellis_" + hp);
                for (int neighbors = 0; neighbors < 16; neighbors++) Get("frostPanel_" + neighbors);
                for (int hp = 1; hp < 4; hp++) Get("frostCrack_" + hp);
                for (int piece = 0; piece < frostShardOutlines.Length; piece++) Get("frostShard_" + piece);
                Get("frostPanePiece_0");
                Get("frostPanePiece_1");
                Get("frostGoal");
                Get("frostPowder");
                Get("frostFractureFlash");
                Get("frostRailShard");
                Get("brassChip");
                Get("obstacleMist");
            }
            if (families.Contains("blossomreel") || families.Contains("petal"))
                foreach (var key in new[] {"blossomreel", "blossomreelMiddle", "blossomreelTip", "reelBloom", "reelPollen",
                    "petal", "petalBed", "petalBedGlint", "woodSplinter", "blossomPetal", "blossomLeaf", "brassChip", "obstacleMist"}) Get(key);
            if (families.Contains("watchlantern"))
                foreach (var key in new[] {"watchlantern_1", "watchlantern_2", "watchlanternHolding", "lanternTether",
                    "lanternCaptureBeam", "lanternHeldLight", "lanternThreshold", "lanternBronze", "brassChip", "lanternGlass", "obstacleMist"}) Get(key);
        }

        static Vector2 Point(float x, float y) => new Vector2(x, y);

        static readonly Vector2[] frostSplit =
        {
            Point(.065f, .66f), Point(.30f, .57f), Point(.43f, .45f), Point(.63f, .53f),
            Point(.76f, .39f), Point(.935f, .43f)
        };

        internal static Vector2 FrostPanePiecePivot(int half) => half == 0 ? Point(.50f, .72f) : Point(.50f, .27f);

        static void DrawFrostCracks(Painter paint, int hp)
        {
            var center = Point(.47f, .54f);
            float size = hp == 3 ? .53f : hp == 2 ? .78f : 1;
            Vector2 At(float x, float y) => center + (Point(x,y) - center) * size;
            paint.CrackPath(.031f, At(.23f,.23f), At(.33f,.42f), center, At(.27f,.62f), At(.18f,.61f));
            paint.CrackPath(.035f, At(.30f,.84f), At(.40f,.72f), center, At(.71f,.49f), At(.85f,.62f));
            paint.CrackPath(.035f, At(.55f,.87f), At(.59f,.73f), center, At(.58f,.34f), At(.54f,.16f));
            if (hp <= 2)
            {
                paint.CrackPath(.018f, At(.40f,.72f), At(.69f,.70f), At(.78f,.82f));
                paint.CrackPath(.021f, At(.33f,.42f), At(.46f,.35f), At(.70f,.33f), At(.78f,.21f));
            }
            if (hp == 1)
            {
                paint.CrackPath(.014f, At(.27f,.62f), At(.32f,.76f), At(.44f,.88f));
                paint.CrackPath(.019f, At(.71f,.49f), At(.78f,.36f), At(.91f,.37f));
            }
            paint.Poly(Ink(0x5da7a9), Ink(0xe3fcf4), At(.25f,.44f), At(.31f,.67f), At(.52f,.74f),
                At(.70f,.65f), At(.73f,.45f), At(.53f,.29f), At(.36f,.35f));
            paint.Poly(Ink(0x102e3e), Ink(0x386f78), At(.29f,.46f), At(.36f,.63f), At(.52f,.70f),
                At(.65f,.61f), At(.67f,.47f), At(.51f,.36f), At(.38f,.39f));
            if (hp <= 2)
                paint.Poly(Ink(0x4e8d95), Ink(0xe0fbeb), At(.29f,.46f), At(.36f,.63f), At(.52f,.70f), At(.45f,.48f));
            if (hp == 1)
                paint.Poly(Ink(0x43838c), Ink(0xc7f3e8), At(.54f,.33f), At(.64f,.49f), At(.79f,.50f), At(.68f,.34f));
        }

        static readonly Vector2[][] frostShardOutlines = {
            new[] {Point(.08f,.29f),Point(.22f,.80f),Point(.55f,.94f),Point(.93f,.73f),Point(.39f,.18f)},
            new[] {Point(.05f,.52f),Point(.42f,.89f),Point(.78f,.77f),Point(.93f,.40f),Point(.56f,.09f),Point(.27f,.26f)},
            new[] {Point(.13f,.14f),Point(.27f,.71f),Point(.69f,.89f),Point(.91f,.56f),Point(.68f,.35f)},
            new[] {Point(.14f,.09f),Point(.40f,.86f),Point(.86f,.76f),Point(.63f,.50f)},
            new[] {Point(.10f,.49f),Point(.28f,.72f),Point(.80f,.82f),Point(.91f,.51f),Point(.61f,.28f),Point(.21f,.31f)},
            new[] {Point(.20f,.22f),Point(.08f,.62f),Point(.48f,.87f),Point(.86f,.57f),Point(.70f,.23f),Point(.35f,.12f)}
        };

        static void DrawFrostShard(Painter paint, int index)
        {
            var outline = frostShardOutlines[index];
            var back = new Vector2[outline.Length];
            var inner = new Vector2[outline.Length];
            var center = Point(.51f,.54f);
            for (int i = 0; i < outline.Length; i++)
            {
                back[i] = outline[i] + Point(.015f,-.068f);
                inner[i] = Vector2.Lerp(outline[i], center, .13f);
            }
            paint.Poly(Ink(0x1e4b54), Ink(0x6399a3), back);
            paint.Poly(Ink(0x48a6bb), Ink(0xf2ffff), outline);
            paint.Poly(Ink(0x226681), Ink(0x7ccddc), inner);
            paint.Poly(Ink(0x57b8d0), Ink(0xdff9f4), inner[0], inner[1], inner[2], center);
            paint.Poly(Ink(0x387c96), Ink(0xa6e5ec), center, inner[2], inner[3]);
        }

        static void DrawFrostFractureFlash(Painter p)
        {
            p.Ellipse(.49f, .53f, .31f, .27f, Color.clear, new Color(.61f, .89f, 1, .20f));
            for (int i = 1; i < frostSplit.Length; i++)
                p.FrostHairline(frostSplit[i - 1], frostSplit[i], .014f);
            p.FrostHairline(frostSplit[2], Point(.34f, .27f), .010f);
            p.FrostHairline(frostSplit[3], Point(.70f, .73f), .010f);
        }

        static void DrawFrostRailFragment(Painter p)
        {
            p.Poly(Ink(0x392724), Ink(0xb27951), Point(.14f,.48f), Point(.24f,.60f), Point(.71f,.64f),
                Point(.84f,.55f), Point(.77f,.41f), Point(.31f,.40f));
            p.Poly(Ink(0x916345), Ink(0xf7cf8e), Point(.24f,.60f), Point(.71f,.64f), Point(.84f,.55f),
                Point(.36f,.51f));
            p.Poly(Ink(0x376d7f), Ink(0xb7e8eb), Point(.31f,.40f), Point(.47f,.48f),
                Point(.67f,.45f), Point(.57f,.34f));
        }

        static void DrawTrellis(Painter p, int hp)
        {
            p.Ellipse(.5f, .13f, .43f, .093f, new Color(.10f,.07f,.06f,.55f), Color.clear);
            p.Box(.5f, .49f, .87f, .78f, .14f, umber, copper);
            p.Box(.50f, .53f, .82f, .75f, .12f, copper, goldLight);
            p.Box(.50f, .53f, .70f, .63f, .09f, deepTeal, Ink(0x709a9c));
            p.Box(.50f, .54f, .63f, .54f, .07f, Ink(0x1f595d), Ink(0x2d777e));
            p.Poly(Ink(0x317b84), Ink(0xa2e3db), Point(.22f,.37f), Point(.50f,.33f), Point(.78f,.49f), Point(.78f,.53f), Point(.50f,.38f), Point(.22f,.42f));
            for (int i = 0; i < 4; i++)
            {
                float x = .29f + i * .14f;
                bool intact = i < hp;
                float top = intact ? .72f + .043f * (i % 2) : .59f - .04f * (i % 2);
                p.Poly(intact ? deepTeal : Ink(0x21484d), intact ? iceBlue : Ink(0x578484),
                    Point(x-.048f,.38f), Point(x+.027f,.36f), Point(x+.052f,top-.09f), Point(x+.010f,top), Point(x-.047f,top-.06f));
                p.Poly(intact ? iceBlue : Ink(0x588d92), intact ? iceLight : Ink(0x7c9a99),
                    Point(x-.040f,.40f), Point(x+.005f,.44f), Point(x+.010f,top), Point(x-.047f,top-.06f));
                p.Ellipse(x, .22f, .047f, .038f, umber, copper);
                p.Ellipse(x, .228f, .032f, .025f, intact ? iceBlue : deepTeal, intact ? iceLight : Ink(0x5c7775));
            }
            p.Box(.5f, .76f, .46f, .039f, .02f, copper, goldLight);
            p.Ellipse(.16f, .77f, .047f, .043f, copper, goldLight);
            p.Ellipse(.84f, .77f, .047f, .043f, copper, goldLight);
        }

        static void DrawReel(Painter p, string key)
        {
            switch (key)
            {
                case "blossomreel": DrawReelBase(p); break;
                case "blossomreelMiddle": DrawReelSpring(p); break;
                case "blossomreelTip": DrawReelDispenser(p); break;
            }
            p.AddReelBrushTexture();
        }

        static void DrawReelBase(Painter p)
        {
            p.Box(.78f, .50f, .45f, .237f, .051f, umber, rosewood);
            p.Box(.80f, .54f, .41f, .079f, .034f, Ink(0xb4673d), goldLight);
            p.Ellipse(.79f, .50f, .094f, .19f, umber, copper, -.16f);
            p.Ellipse(.83f, .51f, .060f, .161f, copper, goldLight, -.16f);

            p.Poly(Ink(0x34201d), Ink(0x925439), Point(.045f,.24f), Point(.11f,.745f), Point(.71f,.78f),
                Point(.83f,.65f), Point(.80f,.29f), Point(.70f,.14f), Point(.13f,.13f));
            p.Poly(Ink(0x4f2425), copper, Point(.67f,.25f), Point(.72f,.71f), Point(.82f,.62f),
                Point(.78f,.29f), Point(.65f,.14f));
            p.Poly(Ink(0x753621), Ink(0xd48b57), Point(.055f,.23f), Point(.13f,.15f), Point(.66f,.15f), Point(.73f,.24f));
            p.Box(.401f, .517f, .70f, .67f, .141f, Ink(0x593224), Ink(0xbe8351));
            p.Box(.398f, .507f, .645f, .63f, .137f, umber, copper);
            p.Box(.398f, .531f, .613f, .585f, .125f, Ink(0x96532f), Ink(0xffdd90));
            p.Box(.398f, .539f, .549f, .519f, .111f, Ink(0x573421), Ink(0xd19563));
            p.Box(.398f, .539f, .477f, .448f, .093f, Ink(0x15382e), Ink(0x559481));
            p.Box(.398f, .527f, .414f, .393f, .086f, Ink(0x235345), Ink(0x376f60));
            p.Ellipse(.40f, .533f, .183f, .178f, Ink(0x53402d), Ink(0xd49d64));
            p.Ellipse(.40f, .532f, .145f, .141f, Ink(0x33231f), Ink(0x4b4840));
            for (int i = 0; i < 4; i++)
            {
                float x = .181f + (i % 2) * .431f, y = .333f + (i / 2) * .405f;
                p.Ellipse(x, y, .045f, .043f, umber, Ink(0xb47341));
                p.Ellipse(x, y + .008f, .028f, .028f, copper, goldLight);
                p.Ellipse(x, y + .008f, .013f, .005f, umber, copper, -.50f);
            }
            p.Ellipse(.177f, .565f, .018f, .042f, Ink(0x709183), Ink(0xc0ad68), -.57f);
            p.Ellipse(.621f, .565f, .018f, .042f, Ink(0x709183), Ink(0xc0ad68), .57f);
            p.Ellipse(.376f, .204f, .205f, .011f, umber, Ink(0xbd7650), .024f);
            p.Ellipse(.467f, .173f, .088f, .010f, Ink(0x5d332a), Ink(0xbd7650), -.08f);
            p.Ellipse(.734f, .354f, .018f, .078f, umber, copper, -.12f);
        }

        static void DrawReelSpring(Painter p)
        {
            p.Box(.50f, .48f, 1.06f, .255f, .031f, umber, Ink(0x91482d));
            p.Box(.50f, .496f, 1.06f, .175f, .025f, Ink(0x19362d), Ink(0x6b997e));
            p.Box(.50f, .553f, 1.06f, .036f, .012f, Ink(0x748e73), Ink(0xd1bb83));
            p.Box(.50f, .408f, 1.06f, .032f, .012f, Ink(0x421f20), Ink(0xb46940));
            for (int i = -1; i < 4; i++)
            {
                float x = .061f + i / 3f;
                p.Ellipse(x, .468f, .087f, .265f, Ink(0x462623), Ink(0x88533c), -.42f);
                p.Ellipse(x - .023f, .492f, .063f, .241f, Ink(0x9b5938), Ink(0xf7b772), -.42f);
                p.Ellipse(x + .022f, .587f, .034f, .125f, Ink(0xda8752), Ink(0xffedb2), -.42f);
                p.Ellipse(x - .079f, .331f, .036f, .055f, Ink(0x724033), Ink(0xd2935b), -.42f);
            }
        }

        static void DrawReelDispenser(Painter p)
        {
            p.Box(.135f, .486f, .37f, .219f, .048f, umber, Ink(0x99563d));
            p.Box(.141f, .544f, .35f, .047f, .014f, copper, Ink(0xd68d55));
            p.Ellipse(.239f, .490f, .095f, .169f, Ink(0x56352b), Ink(0xd79257), -.07f);
            p.Ellipse(.274f, .500f, .070f, .178f, Ink(0xa96339), goldLight, -.08f);
            p.Poly(Ink(0x263933), Ink(0x87a985), Point(.255f,.37f), Point(.267f,.57f), Point(.493f,.70f),
                Point(.655f,.60f), Point(.67f,.40f), Point(.48f,.28f));
            p.Ellipse(.435f, .621f, .219f, .097f, Ink(0x275547), Ink(0x95b98c), .57f);
            p.Ellipse(.41f, .634f, .124f, .025f, DeepLeaf, Ink(0xc5c486), .55f);
            p.Ellipse(.424f, .349f, .193f, .091f, Ink(0x183a33), Ink(0x638d76), -.52f);
            p.Ellipse(.565f, .495f, .276f, .276f, Ink(0x4a2a32), Ink(0xe0926d), .14f);
            p.Ellipse(.624f, .507f, .276f, .305f, Ink(0x712e4a), Ink(0xf1978e), .21f);
            p.Ellipse(.562f, .711f, .189f, .142f, Ink(0x7d3451), Ink(0xffaa98), -.59f);
            p.Ellipse(.689f, .754f, .184f, .111f, Ink(0xb54969), Ink(0xffdac0), .41f);
            p.Ellipse(.684f, .568f, .211f, .202f, Ink(0x4a2336), Ink(0xb45b72), -.21f);
            p.Ellipse(.763f, .570f, .164f, .174f, Ink(0x371f30), Ink(0x925063), -.23f);
            p.Ellipse(.754f, .557f, .091f, .111f, Ink(0x81402e), Ink(0xe3ab68), -.19f);
            p.Ellipse(.591f, .367f, .203f, .110f, Ink(0x722e49), Ink(0xe17487), -.21f);
            p.Ellipse(.744f, .398f, .187f, .104f, Ink(0x973b60), Ink(0xffa38f), .33f);
            p.Ellipse(.848f, .505f, .138f, .111f, Ink(0xac4666), Ink(0xffc9a3), .66f);
            p.Ellipse(.837f, .637f, .128f, .105f, Ink(0xc0526c), Ink(0xffdfb8), 1.02f);
            p.Ellipse(.807f, .694f, .081f, .021f, Ink(0xea8b84), Ink(0xffe6c6), .74f);
            p.Ellipse(.849f, .562f, .080f, .022f, Ink(0xe6817a), Ink(0xffe0b0), .60f);
            p.Ellipse(.725f, .591f, .040f, .027f, Ink(0xb56a37), goldLight, .52f);
            p.Ellipse(.749f, .534f, .026f, .021f, Ink(0xd48743), Ink(0xffefb5), .32f);
        }

        static void DrawReelBloom(Painter p)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = .18f + i * Mathf.PI / 3;
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                p.Ellipse(.50f + x * .26f, .50f + y * .21f, .231f, .104f,
                    Ink(0x96405d), Ink(0xffae9b), angle);
                p.Ellipse(.50f + x * .289f, .50f + y * .234f, .138f, .039f,
                    Ink(0xd27881), Ink(0xffd9b7), angle);
            }
            p.Ellipse(.5f, .50f, .153f, .129f, Ink(0xae5d37), Ink(0xffd36b));
            p.Ellipse(.47f, .54f, .090f, .054f, Ink(0xf5bd5c), Ink(0xffeed2));
        }

        static void DrawReelPetal(Painter p)
        {
            p.Ellipse(.48f, .48f, .335f, .177f, Ink(0x8e3c59), Ink(0xdf798b), .61f);
            p.Ellipse(.55f, .58f, .275f, .158f, Ink(0xb65269), Ink(0xffb8a9), .72f);
            p.Ellipse(.56f, .60f, .187f, .066f, Ink(0xe99694), Ink(0xffe0bc), .69f);
            p.Ellipse(.37f, .43f, .153f, .035f, Ink(0xad5166), Ink(0xefaa91), .44f);
        }

        static void DrawPetalBedGlint(Painter p)
        {
            var coral = new Color(1f, .59f, .47f, .12f);
            var pearl = new Color(1f, .87f, .68f, .64f);
            p.Ellipse(.16f, .87f, .112f, .019f, coral, pearl, .48f);
            p.Ellipse(.82f, .21f, .094f, .018f, coral, pearl, -.60f);
        }
        static readonly Color DeepLeaf = Ink(0x315e56);

        static void DrawLantern(Painter p, bool active)
        {
            var oldBrass = Ink(0x754126);
            var bronze = Ink(0xbb814a);
            var brassEdge = Ink(0xffd48c);
            p.Ellipse(.52f,.105f,.408f,.065f,new Color(.13f,.10f,.075f,.62f),Color.clear);
            p.Ellipse(.48f,.859f,.140f,.115f,umber,bronze,.14f);
            p.Ellipse(.47f,.868f,.123f,.103f,oldBrass,brassEdge,.14f);
            p.Ellipse(.477f,.870f,.082f,.067f,Color.clear,Color.clear,erase:true);
            p.Ellipse(.423f,.925f,.015f,.046f,bronze,goldLight,-.67f);
            p.Box(.48f,.783f,.262f,.085f,.028f,oldBrass,brassEdge);
            p.Poly(umber,oldBrass,Point(.169f,.238f),Point(.231f,.680f),Point(.625f,.696f),Point(.790f,.631f),Point(.841f,.326f),Point(.725f,.204f));
            p.Poly(Ink(0x192f36),Ink(0x396566),Point(.629f,.639f),Point(.769f,.620f),Point(.829f,.312f),Point(.690f,.228f));
            p.Poly(Ink(0x1e494a),Ink(0x74a08b),Point(.671f,.600f),Point(.740f,.594f),Point(.786f,.338f),Point(.699f,.266f));
            p.Poly(oldBrass,brassEdge,Point(.184f,.247f),Point(.242f,.655f),Point(.617f,.686f),Point(.710f,.240f),Point(.656f,.210f),Point(.245f,.212f));
            p.Poly(Ink(0x142d35),Ink(0x4d786c),Point(.222f,.283f),Point(.276f,.628f),Point(.594f,.644f),Point(.672f,.279f),Point(.628f,.248f),Point(.265f,.243f));
            if (active) DrawLanternWindows(p, false);
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    float y = .293f + i * .104f;
                    p.Poly(Ink(0x18272a),Ink(0x54716a),Point(.248f+i*.012f,y),Point(.636f-i*.012f,y+.022f),
                        Point(.625f-i*.013f,y+.091f),Point(.259f+i*.012f,y+.078f));
                }
            }
            p.Poly(oldBrass,bronze,Point(.649f,.256f),Point(.595f,.632f),Point(.651f,.654f),Point(.715f,.270f));
            p.Poly(Ink(0x6f4829),brassEdge,Point(.159f,.649f),Point(.258f,.692f),Point(.365f,.801f),Point(.604f,.808f),
                Point(.735f,.727f),Point(.880f,.665f),Point(.821f,.615f),Point(.318f,.594f));
            p.Poly(Ink(0x153941),Ink(0x639f88),Point(.182f,.662f),Point(.299f,.713f),Point(.374f,.787f),Point(.597f,.796f),
                Point(.725f,.726f),Point(.854f,.666f),Point(.777f,.639f),Point(.322f,.620f));
            p.Poly(Ink(0x295a58),Ink(0xb3c38f),Point(.221f,.671f),Point(.385f,.784f),Point(.476f,.793f),
                Point(.446f,.664f),Point(.337f,.638f));
            p.Poly(Ink(0x17353a),Ink(0x406d64),Point(.486f,.790f),Point(.601f,.788f),Point(.775f,.652f),Point(.637f,.638f));
            p.Box(.493f,.188f,.709f,.126f,.045f,umber,oldBrass);
            p.Box(.493f,.226f,.733f,.075f,.029f,oldBrass,brassEdge);
            p.Box(.506f,.158f,.654f,.040f,.016f,oldBrass,bronze);
            p.Ellipse(.46f,.214f,.088f,.061f,umber,brassEdge);
            p.Poly(deepTeal,active ? Ink(0xc5e7ae) : Ink(0x76867b),Point(.422f,.216f),Point(.458f,.247f),
                Point(.498f,.216f),Point(.458f,.185f));
            for (int i = 0; i < 4; i++)
                p.Ellipse(.248f + i * .147f,.230f,.015f,.016f,oldBrass,goldLight);
        }

        static void DrawLanternWindows(Painter p, bool holding)
        {
            Color shade = Ink(holding ? 0x673820u : 0x17454bu);
            Color light = Ink(holding ? 0xffbb5au : 0x79c6a9u);
            var shine = Ink(holding ? 0xffedb5u : 0xe9fbd0u);
            p.Poly(shade,light,Point(.258f,.286f),Point(.290f,.534f),Point(.342f,.594f),Point(.483f,.612f),
                Point(.554f,.564f),Point(.621f,.289f),Point(.583f,.260f),Point(.304f,.258f));
            p.Poly(shade, light, Point(.678f,.583f), Point(.720f,.574f), Point(.765f,.344f), Point(.709f,.307f));
            p.Poly(light,shine,Point(.308f,.342f),Point(.323f,.525f),Point(.362f,.571f),Point(.383f,.579f),
                Point(.352f,.514f),Point(.336f,.370f));
            p.Ellipse(.477f,.410f,.084f,.137f,light,shine,-.22f);
            p.Ellipse(.481f,.437f,.031f,.076f,shine,Ink(0xfffaf0),-.20f);
            p.Ellipse(.469f,.300f,.113f,.018f,shade,light);
            p.Poly(Ink(0x754126),Ink(0xe4b777),Point(.422f,.251f),Point(.416f,.599f),Point(.440f,.605f),
                Point(.449f,.263f));
            p.Ellipse(.436f,.393f,.029f,.034f,Ink(0x673b25),Ink(0xffce88));
        }

        sealed class Painter
        {
            internal readonly Color[] Pixels;
            readonly int Size;

            internal Painter(int size)
            {
                Size = size;
                Pixels = new Color[size * size];
            }

            internal void AddReelBrushTexture()
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        int index = y * Size + x;
                        var color = Pixels[index];
                        if (color.a < .5f) continue;
                        float line = y * .44f + 2.6f * Mathf.Sin(x * .067f);
                        float grain = 1 + .051f * Mathf.Cos(line) * Mathf.Sin(x * .141f + y * .039f)
                            + .023f * Mathf.Sin(x * 2.34f + y * 1.37f);
                        Pixels[index] = new Color(color.r * grain, color.g * grain, color.b * grain, color.a);
                    }
            }

            internal void FrostPanel(int neighbors)
            {
                LoadFrostPane();
                bool west = (neighbors & 1) != 0, east = (neighbors & 2) != 0;
                bool south = (neighbors & 4) != 0, north = (neighbors & 8) != 0;
                if (frostPanePaint != null)
                {
                    PaintFrostGlass(neighbors, west, east, south, north);
                    return;
                }
                var facet = Ink(0xd1f3eb);
                var glass = Ink(0x246e7f);
                var recess = Ink(0x183e47);
                var walnut = Ink(0x3e2d24);
                var bronze = Ink(0x96623e);
                var foil = Ink(0xf8d092);
                const float inset = .019f, corner = .114f, band = .068f;
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) / Size, v = (y + .5f) / Size;
                        float horizontal = Mathf.Min(west ? 1 : u - inset, east ? 1 : 1 - inset - u);
                        float vertical = Mathf.Min(south ? 1 : v - inset, north ? 1 : 1 - inset - v);
                        float distance = Mathf.Min(horizontal, vertical);
                        if (horizontal < corner && vertical < corner)
                        {
                            float h = corner - horizontal, k = corner - vertical;
                            distance = corner - Mathf.Sqrt(h*h + k*k);
                        }
                        if (HasFrostInnerCorner(neighbors, u, v, out var offset))
                            distance = Mathf.Min(distance, offset.magnitude - inset);
                        float coverage = Mathf.Clamp01(.5f + distance * Size);
                        if (coverage == 0) continue;
                        float bevel = 1 - Mathf.SmoothStep(0,1, (distance - band) / .155f);
                        // Balance the reflection back to the same glass on all joined edges.
                        float face = Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v);
                        float light = Mathf.Clamp01(1 - Mathf.Abs(v + .41f*u - .87f) * 2.85f);
                        float reflection = Mathf.Clamp01(1 - Mathf.Abs(v + .41f*u - .91f) * 16);
                        float grain = Mathf.Cos(43*u + 17*v) * Mathf.Sin(34*v - 15*u);
                        float cloud = Mathf.Sin(7*u + 18*v) * Mathf.Cos(22*u - 5*v);
                        float sheen = .13f + face * (.12f + .19f*light + .10f*reflection + .034f*grain + .052f*cloud);
                        bool undercut = !south && distance >= band && v - inset < .19f && vertical < horizontal;
                        var color = Color.Lerp(glass, facet, sheen + bevel * (undercut ? .12f : .52f));
                        if (undercut) color = Color.Lerp(color, recess, .66f * Mathf.Clamp01(1 - (v - band) / .14f));
                        if (distance < band)
                        {
                            float plateGrain = .10f * Mathf.Cos(83 * (horizontal < vertical ? v : u));
                            float highlight = Mathf.Clamp01(1 - Mathf.Abs(distance - .039f) / .025f + plateGrain);
                            var metal = Color.Lerp(bronze, foil, highlight);
                            color = Color.Lerp(walnut, metal, Mathf.Clamp01((distance - .009f) / .017f));
                        }
                        else if (distance < .090f)
                            color = Color.Lerp(recess, color, (distance - band) / .022f);
                        color.a = coverage;
                        Pixels[y * Size + x] = color;
                    }
                if (!south && !west) FrostRivet(.08f, .08f);
                if (!south && !east) FrostRivet(.92f, .08f);
                if (!north && !west) FrostRivet(.08f, .92f);
                if (!north && !east) FrostRivet(.92f, .92f);
            }

            void PaintFrostGlass(int neighbors, bool west, bool east, bool south, bool north)
            {
                const float jointWidth = .036f;
                var facetLight = Ink(0xc9f7f5);
                var facetShade = Ink(0x196479);
                var joint = Ink(0x225d6e);
                for (int y = 0; y < Size; y++)
                {
                    float v = (y + .5f) / Size;
                    float sampleV = FrostGlassCoordinate(v, south, north);
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) / Size;
                        float sampleU = FrostGlassCoordinate(u, west, east);
                        var color = FrostPaint(u: sampleU, v: sampleV);
                        float horizontal = Mathf.Min(west ? 1 : u, east ? 1 : 1 - u);
                        float vertical = Mathf.Min(south ? 1 : v, north ? 1 : 1 - v);
                        float outer = Mathf.Min(horizontal, vertical);
                        if (outer < .16f)
                        {
                            // At a straight join, both panes meet the same strip of the painted rail.
                            bool side = horizontal < vertical;
                            float along = side ? Mathf.Min(south ? v : 1, north ? 1 - v : 1) :
                                Mathf.Min(west ? u : 1, east ? 1 - u : 1);
                            float blend = (1 - Mathf.SmoothStep(0, 1, along / .22f)) * FrostRailWeight(outer);
                            if (blend > 0)
                                color = Color.Lerp(color, FrostRail(side, side ? u < .5f : v < .5f, outer), blend);
                        }
                        if (HasFrostInnerCorner(neighbors, u, v, out var offset))
                        {
                            // Turn the two adjoining rails around the missing diagonal.
                            float radius = offset.magnitude;
                            float across = offset.x / (offset.x + offset.y);
                            var bend = Color.Lerp(FrostRail(false, v < .5f, radius),
                                FrostRail(true, u < .5f, radius), across);
                            color = Color.Lerp(color, bend, FrostRailWeight(radius));
                            outer = Mathf.Min(outer, radius);
                        }
                        float face = Mathf.Clamp01((outer - .105f) / .04f);
                        float light = Mathf.Clamp01((.46f - u - 1.15f * (1 - v)) / .017f);
                        float shade = Mathf.Clamp01((u - .61f - .95f * v) / .017f);
                        var lit = Color.Lerp(color, facetLight, .45f * light * face);
                        lit = Color.Lerp(lit, facetShade, .53f * shade * face);

                        // Keep the bronze on outer edges. Adjoining panes meet along a narrow glass bevel.
                        float highEdge = Mathf.Min(west ? u : 1, north ? 1 - v : 1);
                        float lowEdge = Mathf.Min(east ? 1 - u : 1, south ? v : 1);
                        float close = Mathf.Min(highEdge, lowEdge);
                        float accent = Mathf.Clamp01(1 - Mathf.Abs(highEdge - jointWidth) / .025f);
                        lit = Color.Lerp(lit, facetLight, .36f * accent * face);
                        lit = Color.Lerp(lit, joint, .46f * face * Mathf.Clamp01(1 - close / jointWidth));
                        lit.a = color.a;
                        Pixels[y * Size + x] = lit;
                    }
                }
            }

            static float FrostGlassCoordinate(float value, bool lowJoined, bool highJoined)
            {
                const float railInset = .17f;
                if (lowJoined && highJoined) return Mathf.Lerp(railInset, 1 - railInset, value);
                // Reserve the entire painted frame on the exposed side.
                if (lowJoined) return value + railInset * Mathf.Clamp01(1 - value / (1 - railInset));
                if (highJoined) return value - railInset * Mathf.Clamp01((value - railInset) / (1 - railInset));
                return value;
            }

            static bool HasFrostInnerCorner(int neighbors, float u, float v, out Vector2 offset)
            {
                offset = default;
                if (neighbors < 16) return false;
                bool west = u < .5f, south = v < .5f;
                int corner = west ? (south ? FrostSouthWest : FrostNorthWest) :
                    (south ? FrostSouthEast : FrostNorthEast);
                if ((neighbors & corner) == 0) return false;
                offset = new Vector2(west ? u : 1 - u, south ? v : 1 - v);
                return offset.x < .16f && offset.y < .16f && offset.sqrMagnitude < .16f * .16f;
            }

            static float FrostRailWeight(float distance) => 1 - Mathf.Clamp01((distance - .09f) / .07f);

            static Color FrostRail(bool vertical, bool low, float distance)
            {
                float across = low ? distance : 1 - distance;
                return vertical ? FrostPaint(across, .5f) : FrostPaint(.5f, across);
            }

            static Color FrostPaint(float u, float v)
            {
                int column = Mathf.Min(frostPaneSize - 1, (int)(u * frostPaneSize));
                int row = Mathf.Min(frostPaneSize - 1, (int)(v * frostPaneSize));
                return frostPanePaint[row * frostPaneSize + column];
            }

            void FrostRivet(float x, float y)
            {
                Ellipse(x, y, .031f, .028f, Ink(0x4a3228), Ink(0x714b32));
                Ellipse(x - .003f, y + .004f, .018f, .016f, Ink(0x976441), Ink(0xf5c985));
            }

            internal void LanternTether()
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) / Size;
                        float v = (y + .5f) / Size;
                        float span = Mathf.Sin(Mathf.PI * u);
                        float distance = Mathf.Abs(v - .5f - .046f * Mathf.Sin(Mathf.PI * 2 * u));
                        float light = Mathf.Exp(-1200 * distance * distance);
                        float filament = Mathf.Clamp01(1 - distance * 102);
                        var color = Color.Lerp(Ink(0xe78439),Ink(0xfff4b9),.43f * light + .57f * filament);
                        color.a = span * (.72f * light + .28f * filament);
                        Pixels[y * Size + x] = color;
                    }
            }

            internal void LanternCaptureBeam()
            {
                var honey = Ink(0xffb450);
                var cream = Ink(0xffedb5);
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) / Size;
                        float v = (y + .5f) * 2 / Size - 1;
                        float width = .25f + .45f * u;
                        float edge = Mathf.Abs(v) / width;
                        float spill = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, 1, edge));
                        float core = Mathf.Exp(-5.4f * edge * edge);
                        float span = Mathf.SmoothStep(0, 1, u / .055f) *
                            (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.76f, 1, u)));
                        var color = Color.Lerp(honey, cream, .33f + .49f * core);
                        color.a = span * (.56f * spill + .37f * core);
                        Pixels[y * Size + x] = color;
                    }
            }

            internal void LanternHeldLight()
            {
                var amber = Ink(0xe9aa53);
                var cream = Ink(0xffedb5);
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) * 2 / Size - 1;
                        float v = (y + .5f) * 2 / Size - 1;
                        float radius = Mathf.Sqrt(u * u + v * v);
                        float spill = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, 1, radius));
                        var color = Color.Lerp(amber, cream, Mathf.Clamp01(.52f + .40f * v));
                        color.a = .77f * spill;
                        Pixels[y * Size + x] = color;
                    }
            }

            internal void CrackPath(float width, params Vector2[] points)
            {
                for (int i = 1; i < points.Length; i++)
                    Crack(points[i - 1], points[i], width * (1 - .27f * i / points.Length));
            }

            internal void FrostHairline(Vector2 from, Vector2 to, float width)
            {
                var direction = to - from;
                var normal = new Vector2(-direction.y, direction.x).normalized * width;
                Poly(Ink(0x9bd5e2), Ink(0xefffff), from - normal, to - normal, to + normal, from + normal);
            }

            internal void FrostPanePiece(int half)
            {
                LoadFrostPane();
                var glass = Ink(0x489cba);
                var bevel = half == 0 ? Ink(0x39778e) : Ink(0xbdebf0);
                float sign = half == 0 ? 1 : -1;
                int segment = 1;
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + .5f) / Size;
                    while (segment < frostSplit.Length - 1 && u > frostSplit[segment].x) segment++;
                    var left = frostSplit[segment - 1];
                    var right = frostSplit[segment];
                    float seam = Mathf.Lerp(left.y, right.y, Mathf.InverseLerp(left.x, right.x, u));
                    float dx = Mathf.Abs(u - .5f);
                    for (int y = 0; y < Size; y++)
                    {
                        float v = (y + .5f) / Size;
                        float dy = Mathf.Abs(v - .5f);
                        float outer = Mathf.Min(.435f - Mathf.Max(dx, dy), (.813f - dx - dy) * .7071f);
                        float fromSeam = sign * (v - seam);
                        float coverage = Mathf.Clamp01(.5f + Size * Mathf.Min(outer, fromSeam));
                        if (coverage == 0) continue;
                        var face = frostPanePaint == null ? Color.Lerp(glass, iceLight, .45f * v) :
                            FrostPaint(.13f + u * .74f, .13f + v * .74f);
                        var color = Color.Lerp(face, bevel, .73f * Mathf.Clamp01(1 - fromSeam / .034f));
                        color = Color.Lerp(color, iceLight, .36f * Mathf.Clamp01(1 - outer / .024f));
                        color.a = coverage;
                        Pixels[y * Size + x] = color;
                    }
                }
            }

            void Crack(Vector2 from, Vector2 to, float width)
            {
                Vector2 line = to - from;
                var edge = new Vector2(-line.y, line.x).normalized * width;
                Poly(Ink(0x153648), Ink(0x315569), from - edge * .72f, to - edge * .56f, to,
                    to + edge * .72f, from + edge * .64f);
                Poly(Ink(0xa6cbd0), iceLight, from + edge * .34f, to + edge * .20f,
                    to + edge, from + edge * .79f);
            }

            internal void Mist()
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) / Size * 2 - 1;
                        float v = (y + .5f) / Size * 2 - 1;
                        float edge = 1 - u * u - v * v;
                        float grain = .82f + .18f * Mathf.Cos(12 * u + 8 * v) * Mathf.Sin(11 * v - 5 * u);
                        Pixels[y * Size + x] = new Color(1, 1, 1, Mathf.SmoothStep(0, .74f, edge) * grain);
                    }
            }

            internal void FrostPowder()
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) * 2 / Size - 1, v = (y + .5f) * 2 / Size - 1;
                        float curl = .13f * Mathf.Sin(7*u) - .08f*u;
                        float spread = 1 - u*u - (v - curl)*(v - curl);
                        float folds = .70f + .21f*Mathf.Cos(9*u - 8*v) + .09f*Mathf.Sin(22*u + 31*v);
                        float alpha = Mathf.SmoothStep(0,.63f,spread) * folds;
                        Pixels[y * Size + x] = new Color(.86f, .98f, 1, alpha);
                    }
            }

            internal void Box(float x, float y, float w, float h, float radius, Color low, Color high) =>
                Layer(x-w/2, y-h/2, x+w/2, y+h/2, low, high, (u,v) =>
                {
                    float a = Mathf.Abs(u-x) - w/2 + radius, b = Mathf.Abs(v-y) - h/2 + radius;
                    float outside = Mathf.Max(0,a) * Mathf.Max(0,a) + Mathf.Max(0,b) * Mathf.Max(0,b);
                    return radius - Mathf.Sqrt(outside) - Mathf.Min(Mathf.Max(a,b),0);
                });

            internal void Ellipse(float x, float y, float w, float h, Color low, Color high, float angle=0, bool erase=false)
            {
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle), extent = Mathf.Max(w,h);
                Layer(x-extent,y-extent,x+extent,y+extent,low,high,(u,v)=>
                {
                    float a=((u-x)*c+(v-y)*s)/w, b=((y-v)*c+(u-x)*s)/h;
                    return (1-Mathf.Sqrt(a*a+b*b))*Mathf.Min(w,h);
                }, erase);
            }

            internal void Poly(Color low, Color high, params Vector2[] points)
            {
                float x0=1,y0=1,x1=0,y1=0,signedArea=0;
                for(int i=0;i<points.Length;i++)
                {
                    var a=points[i]; var b=points[(i+1)%points.Length];
                    signedArea+=a.x*b.y-a.y*b.x;
                    x0=Mathf.Min(x0,a.x);x1=Mathf.Max(x1,a.x);y0=Mathf.Min(y0,a.y);y1=Mathf.Max(y1,a.y);
                }
                var normals=new Vector2[points.Length];
                for(int i=0;i<points.Length;i++)
                {
                    var edge = points[(i+1)%points.Length]-points[i];
                    normals[i]=new Vector2(-edge.y,edge.x).normalized*Mathf.Sign(signedArea);
                }
                Layer(x0,y0,x1,y1,low,high,(x,y)=>
                {
                    float inside=float.PositiveInfinity;
                    for(int i=0;i<points.Length;i++)
                        inside=Mathf.Min(inside,(x-points[i].x)*normals[i].x+(y-points[i].y)*normals[i].y);
                    return inside;
                });
            }

            void Layer(float left,float bottom,float right,float top,Color low,Color high,
                Func<float,float,float> distance,bool erase=false)
            {
                int x0=Mathf.Max(0,Mathf.FloorToInt(left*Size)-1), x1=Mathf.Min(Size,Mathf.CeilToInt(right*Size)+1);
                int y0=Mathf.Max(0,Mathf.FloorToInt(bottom*Size)-1), y1=Mathf.Min(Size,Mathf.CeilToInt(top*Size)+1);
                for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++)
                {
                    float u=(x+.5f)/Size,v=(y+.5f)/Size;
                    float coverage=Mathf.Clamp01(.5f+Size*distance(u,v));
                    if(coverage<=0)continue;
                    int index=y*Size+x;
                    var old=Pixels[index];
                    if(erase){old.a*=1-coverage;Pixels[index]=old;continue;}
                    var shade=Color.Lerp(low,high,Mathf.Clamp01(.07f+.89f*(v-bottom)/(top-bottom)+.14f*(.5f-u)));
                    float weight=coverage*shade.a, remaining=(1-weight)*old.a, alpha=weight+remaining;
                    if(alpha<=0)continue;
                    var combined=(weight*shade+remaining*old)/alpha;
                    combined.a=alpha;
                    Pixels[index]=combined;
                }
            }
        }
    }
}
