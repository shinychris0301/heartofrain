using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public static class ChapterNineArtwork
    {
        const string Folder = "HOTR_ChapterNine/";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static bool Has(string key) => key == "snow" || key == "snow_figure" || key == "blueprint" || key == "blueprint_pin";
        public static Sprite Get(string key)
        {
            if (!sprites.TryGetValue(key, out var sprite) || !sprite)
                sprites[key] = sprite = Resources.Load<Sprite>(Folder + key);
            return sprite;
        }

        // Crop repeatable portions of the original paintings. The atlas owns
        // the resulting sprites, just as it owns other material fragments.
        internal const string CropBank = "winterCrop";
        internal const int Units = 128;
        internal static Rect CropRect(int crop) => Rect.MinMaxRect((crop & 255) / (float)Units,
            ((crop >> 8) & 255) / (float)Units, ((crop >> 16) & 255) / (float)Units, ((crop >> 24) & 255) / (float)Units);

        // A shaded spindle with brass ferrules. The rolled edge travels
        // independently of the flat drawing, which stays locked to its cells.
        internal const string Roller = "blueprintRoll";
        internal static Texture2D CreateRoller()
        {
            const int w = 256, h = 32;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { name = Roller, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int rim = Math.Min(x, w - x - 1);
                bool brass = rim <= 4 || rim == 7 || rim == 9;
                float v = (y + .5f) / h;
                float light = Mathf.Sin(v * Mathf.PI) * (.58f + .59f * v);
                var dark = brass ? new Color(.32f, .13f, .03f) : new Color(.33f, .21f, .18f);
                var face = brass ? new Color(1f, .72f, .18f) : new Color(1f, .925f, .75f);
                var color = Color.Lerp(dark, face, light);
                float gleam = Mathf.Exp(-130 * (v - .68f) * (v - .68f));
                color = Color.Lerp(color, brass ? new Color(1f, .98f, .70f) : Color.white, .79f * gleam);
                if (rim == 5 || rim == 6) color = new Color(.07f,.38f,.43f);
                if (rim <= 1 || rim == 5) color *= new Color(.7f, .7f, .7f, 1);
                // Round off the end of the binding and paint the fine seam
                // where the vellum turns underneath the roll.
                if (rim > 9 && y == 4) color *= new Color(.86f,.79f,.76f,1);
                float edge = 2*v-1;
                if (rim < 4*edge*edge) color.a = 0;
                pixels[y * w + x] = color;
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }

    public sealed partial class BoardPresentation
    {
        internal static readonly string[] SnowmanChips = { "winterHat", "winterMitten", "winterCarrot", "snowScarf" };
        const int CropUnits = ChapterNineArtwork.Units;
        const int ClothOrder = 25;

        sealed class Sheet
        {
            public BlueprintDefinition definition;
            public Vector2[] centers, outward;
            public bool[] attached;
            public bool covered;
            public float rollAge;
        }

        Sheet[] sheets;
        bool[] snow, figures;
        float[] growing;

        // Covered pieces must not emit anything outside their sheet. Show
        // their bodies as the paper winds up, then enable beams at the end.
        bool ConcealedByBlueprint(Piece piece, bool includeRoll)
        {
            if (sheets == null) return false;
            foreach (var sheet in sheets)
            {
                if (!sheet.covered || sheet.rollAge >= (includeRoll ? BoardPlayback.BlueprintRollTime : 0)) continue;
                if (sheet.definition.Contains(piece.x,piece.y)) return true;
            }
            return false;
        }

        public void ConfigureChapterNine(LevelData level)
        {
            chapterNineGenerators = level.UsesChapterNineObstacles;
            sheets = null;
            snow = figures = null;
            growing = null;
            if (!level.UsesChapterNineObstacles) return;
            if (level.snowCells?.Length > 0)
            {
                int area = level.columns * level.rows;
                snow = new bool[area];
                figures = new bool[area];
                growing = new float[area];
            }
            if (level.blueprints == null) return;
            sheets = new Sheet[level.blueprints.Length];
            for (int i = 0; i < sheets.Length; i++)
            {
                var definition = level.blueprints[i];
                var pins = definition.pins;
                var sheet = sheets[i] = new Sheet
                {
                    definition = definition, centers = new Vector2[pins.Length],
                    outward = new Vector2[pins.Length], attached = new bool[pins.Length]
                };
                for (int p = 0; p < pins.Length; p++)
                {
                    var pin = pins[p];
                    string edge = definition.pinEdge == "mixed" ? definition.pinEdges[p] : definition.pinEdge;
                    var normal = sheet.outward[p] = edge == "left" ? Vector2.left : edge == "right" ? Vector2.right :
                        edge == "bottom" ? Vector2.down : Vector2.up;
                    int count = 0, index = 0;
                    for (int q = 0; q < pins.Length; q++)
                        if (pins[q].x == pin.x && pins[q].y == pin.y)
                        {
                            if (q < p) index++;
                            count++;
                        }
                    // Repeated coordinates are separate fasteners. Stagger
                    // the second row inwards, keeping every head legible.
                    var along = normal.x == 0 ? Vector2.right : Vector2.up;
                    var offset = count == 1 ? normal * .28f :
                        count == 2 ? (normal + along) * (index == 0 ? .25f : -.12f) :
                        index == 1 ? along * .28f : normal * (index == 0 ? .29f : -.27f) - along * .14f;
                    if (count == 3 && normal.x != 0 && definition.pinEdge != "mixed")
                        offset = index == 1 ? normal * .28f : along * (index == 0 ? .29f : -.27f) - normal * .14f;
                    sheet.centers[p] = new Vector2(pin.x, pin.y) + offset;
                }
            }
        }

        // Use the step's contact times for still-attached pins and snow.
        // Independent, longer-lived fragments are sampled from history below.
        void DrawChapterNineSurfaces(List<DrawSprite> list, BoardSnapshot snapshot, BoardStep step, float age)
        {
            if (snow != null)
            {
                Array.Clear(snow, 0, snow.Length);
                Array.Clear(figures, 0, figures.Length);
                Array.Clear(growing, 0, growing.Length);
                if (snapshot.snowCells != null)
                    foreach (var cell in snapshot.snowCells) snow[cell.x + columns * cell.y] = true;
                if (snapshot.snowmanCells != null)
                    foreach (var cell in snapshot.snowmanCells) figures[cell.x + columns * cell.y] = true;
                if (step?.winterChanges != null)
                    foreach (var change in step.winterChanges)
                    {
                        if (change.time > age) continue;
                        int key = change.x + columns * change.y;
                        switch (change.kind)
                        {
                            case "snow": snow[key] = figures[key] = false; break;
                            case "snowman": figures[key] = false; break;
                            case "grow":
                                figures[key] = true;
                                growing[key] = Mathf.Max(.0001f, age - change.time);
                                break;
                        }
                    }
                for (int key = 0; key < snow.Length; key++)
                    if (snow[key]) DrawSnow(list, key);
            }
            if (sheets == null || sheets.Length == 0 || snapshot.blueprintPins == null) return;
            foreach (var sheet in sheets)
            {
                Array.Clear(sheet.attached, 0, sheet.attached.Length);
                sheet.covered = false;
                sheet.rollAge = -1;
            }
            foreach (var pin in snapshot.blueprintPins)
            {
                var sheet = sheets[pin.sheet];
                sheet.covered = sheet.attached[pin.index] = true;
            }
            if (step?.winterChanges != null)
                foreach (var change in step.winterChanges)
                {
                    if (change.time > age || change.sheet < 0) continue;
                    var sheet = sheets[change.sheet];
                    if (change.kind == "pin") sheet.attached[change.index] = false;
                    if (change.kind == "unroll") sheet.rollAge = age - change.time;
                }
            foreach (var sheet in sheets)
                if (sheet.covered) DrawSheet(list, sheet);
        }

        static DrawSprite Crop(List<DrawSprite> list, string key, Rect area, int order,
            int left, int bottom, int right, int top)
        {
            int id = left | bottom << 8 | right << 16 | top << 24;
            var sprite = Draw(list, ChapterNineArtwork.CropBank, key, 0, area.center.x, area.center.y, order, 1, id);
            sprite.sx = CropUnits * area.width / (right - left);
            sprite.sy = CropUnits * area.height / (top - bottom);
            sprite.masked = true;
            return sprite;
        }

        void DrawSnow(List<DrawSprite> list, int key)
        {
            int x = key % columns, y = key / columns;
            // Only exposed sides retain the painted icy rim. Removing one
            // cell uncovers the neighbouring edges on that same frame.
            const int inset = 24;
            Crop(list, "snow", new Rect(x - .506f, y - .506f, 1.012f, 1.012f), 7,
                x > 0 && snow[key - 1] ? inset : 0, y > 0 && snow[key - columns] ? inset : 0,
                CropUnits - (x + 1 < columns && snow[key + 1] ? inset : 0),
                CropUnits - (y + 1 < rows && snow[key + columns] ? inset : 0));
            if (!figures[key]) return;
            if (growing[key] > 0) DrawSnowBirth(list,new Vector2(x,y),growing[key]);
            else Draw(list,"body","snow_figure",0,x,y,8,.97f).masked = true;
        }

        // Clip the drawing in board space so the advancing roll uncovers
        // stationary scenery. UV coordinates are in 1/128 of the painting.
        static void DrawCloth(List<DrawSprite> list, Rect area, Rect visible, float opacity)
        {
            void Patch(Rect tile, int x0, int y0, int x1, int y1, int rotation = 0, int order = ClothOrder)
            {
                var clip = Rect.MinMaxRect(Mathf.Max(visible.xMin, tile.xMin), Mathf.Max(visible.yMin, tile.yMin),
                    Mathf.Min(visible.xMax, tile.xMax), Mathf.Min(visible.yMax, tile.yMax));
                if (clip.width <= 0 || clip.height <= 0) return;
                float l = (clip.xMin - tile.x) / tile.width, r = (clip.xMax - tile.x) / tile.width;
                float b = (clip.yMin - tile.y) / tile.height, t = (clip.yMax - tile.y) / tile.height;
                if (rotation == 90) (l,r,b,t) = (b,t,1-r,1-l);
                if (rotation == -90) (l,r,b,t) = (1-t,1-b,l,r);
                if (rotation == 180) (l,r,b,t) = (1-r,1-l,1-t,1-b);
                int left = Mathf.RoundToInt(Mathf.Lerp(x0,x1,l)), right = Mathf.RoundToInt(Mathf.Lerp(x0,x1,r));
                int bottom = Mathf.RoundToInt(Mathf.Lerp(y0,y1,b)), top = Mathf.RoundToInt(Mathf.Lerp(y0,y1,t));
                if (left >= right) { left = Math.Min(left,x1 - 1); right = left + 1; }
                if (bottom >= top) { bottom = Math.Min(bottom,y1 - 1); top = bottom + 1; }
                if (Math.Abs(rotation) == 90)
                {
                    var center = clip.center;
                    clip.size = new Vector2(clip.height,clip.width);
                    clip.center = center;
                }
                var draw = Crop(list,"blueprint",clip,order,left,bottom,right,top);
                draw.angle = rotation;
                draw.alpha = opacity;
            }

            bool wide = area.width > area.height;
            float span = wide ? area.width : area.height;
            float cross = wide ? area.height : area.width;
            if (span < cross * (wide ? 1.3f : 1.24f))
            {
                Patch(area,0,0,CropUnits,CropUnits);
                return;
            }

            // Preserve the gold ornaments and the central bridge at their
            // original aspect ratio. Only the plain grid repeats on long sheets.
            float unit = cross / CropUnits;
            float cap = 24 * unit;
            if (wide)
            {
                // Both long edges use the same unrotated gold rules, including
                // the corners. The bridge and the two vertical rails stay at
                // their painted scale. Repeat one grid pitch on either side.
                float wing = (span - cross) * .5f;
                int repeats = Mathf.Max(1, Mathf.RoundToInt(wing / (9 * unit)));
                float band = wing / repeats;
                float trim = 8 * unit;
                Rect Band(float x, float w) => new Rect(area.x + x, area.y + cap, w, cross - 2*cap);
                Patch(Band(wing + trim, cross - 2*trim), 8,24,120,104);
                for (int end = 0; end < 2; end++)
                {
                    bool left = end == 0;
                    Patch(Band(left ? 0 : span - trim, trim), left ? 0 : 120,24,left ? 8 : 128,104);
                    float start = left ? trim : span - trim - wing;
                    for (int i = 0; i < repeats; i++)
                        Patch(Band(start + i * band, band),22,108,103,117,90);

                    float y = end == 0 ? area.y : area.yMax - cap;
                    int bottom = end == 0 ? 0 : 104;
                    void Edge(float x, float length, int u, int v, bool extension = false)
                    {
                        // Only the center carries the bridge reflection. Extend
                        // the lower border with clear drafting paper above it.
                        if (extension && bottom == 0)
                        {
                            Patch(new Rect(area.x+x, y, length, 18*unit), u,0,v,18);
                            Patch(new Rect(area.x+x, y+18*unit, length, 6*unit), u,108,v,114);
                        }
                        else Patch(new Rect(area.x+x, y, length, cap), u,bottom,v,bottom+24);
                    }
                    int width = Math.Min(80, 9 * repeats);
                    Edge(0,cap,0,24);
                    Edge(cap,wing,24,24+width,true);
                    Edge(cap+wing,cross-2*cap,24,104);
                    Edge(span-cap-wing,wing,104-width,104,true);
                    Edge(span-cap,cap,104,128);
                }
                return;
            }

            Rect Strip(float start, float length, float inset = 0) =>
                new Rect(area.x + inset,area.y + start,cross - 2*inset,length);
            float middle = cross * 80 / CropUnits;
            float gap = (span - middle) * .5f - cap;
            Patch(Strip(cap + gap,middle),0,24,128,104);

            for (int end = 0; end < 2; end++)
            {
                int rotation = end == 0 ? 180 : 0;
                Patch(Strip(end == 0 ? 0 : span - cap,cap),0,104,128,128,rotation);
                if (gap <= 0) continue;
                float start = end == 0 ? cap : span - cap - gap;
                // This clean row carries both gold edge rules. Fill inside
                // them with unprinted paper from above the spire.
                Patch(Strip(start,gap),0,103,128,104,rotation);
                int count = Mathf.Clamp(Mathf.RoundToInt(gap / (cross * .21f)),1,6);
                for (int i = 0; i < count; i++)
                    Patch(Strip(start + i * gap / count,gap / count,cross * .06f),
                        24,104,104,120,rotation,ClothOrder + 1);
            }
        }

        // The two sheets at level 495 flank a cross-shaped opening. Keep
        // the bridge in one coordinate system and cut the paper at each
        // step. Restore the gilded rule along the newly exposed inner edges.
        static void DrawSteppedSheet(List<DrawSprite> list, BlueprintDefinition d, Rect area, Rect visible, float opacity)
        {
            void Trim(Rect edge, bool horizontal)
            {
                edge.yMin = Mathf.Max(edge.yMin,visible.yMin);
                edge.yMax = Mathf.Min(edge.yMax,visible.yMax);
                if (edge.height <= 0) return;
                var band = horizontal
                    ? Crop(list,"blueprint",edge,ClothOrder+1,36,120,92,126)
                    : Crop(list,"blueprint",edge,ClothOrder+1,2,34,8,98);
                band.alpha = opacity;
            }

            const float edgeWidth = .16f;
            for (int y=d.y; y<d.y+d.height; y++)
            {
                float bottom = Mathf.Max(y-.5f,visible.yMin), top = Mathf.Min(y+.5f,visible.yMax);
                if (bottom >= top) continue;
                for (int x=d.x; x<d.x+d.width; )
                {
                    if (!d.Contains(x,y)) { x++; continue; }
                    int first=x++;
                    while (x<d.x+d.width && d.Contains(x,y)) x++;
                    DrawCloth(list,area,Rect.MinMaxRect(first-.5f,bottom,x-.5f,top),opacity);
                    if (first>d.x) Trim(new Rect(first-.5f,y-.5f,edgeWidth,1),false);
                    if (x<d.x+d.width) Trim(new Rect(x-.5f-edgeWidth,y-.5f,edgeWidth,1),false);
                    for (int c=first; c<x; c++)
                    {
                        if (y>d.y && !d.Contains(c,y-1)) Trim(new Rect(c-.5f,y-.5f,1,edgeWidth),true);
                        if (y+1<d.y+d.height && !d.Contains(c,y+1)) Trim(new Rect(c-.5f,y+.5f-edgeWidth,1,edgeWidth),true);
                    }
                }
            }
        }

        void DrawSheet(List<DrawSprite> list, Sheet sheet)
        {
            var d = sheet.definition;
            var area = new Rect(d.x - .5f, d.y - .5f, d.width, d.height);
            float u = Ease(sheet.rollAge / RollInSeconds);
            if (u >= 1) return;
            Rect visible = area;
            if (!ChapterFourReducedMotion)
            {
                visible.height = area.height * (1-u);
                visible.center = area.center;
            }
            float opacity = ChapterFourReducedMotion ? 1-u : 1;
            if (d.cells == null || d.cells.Length == 0) DrawCloth(list,area,visible,opacity);
            else DrawSteppedSheet(list,d,area,visible,opacity);
            if (sheet.rollAge < 0)
            {
                for (int i = 0; i < sheet.attached.Length; i++)
                {
                    if (!sheet.attached[i]) continue;
                    var p = sheet.centers[i];
                    var head = Draw(list, "body", "blueprint_pin", 0, p.x - .035f, p.y - .035f, ClothOrder + 2, .43f);
                    head.glow = .25f;
                    head.masked = true;
                    head.angle = i % 2 == 0 ? -12 : 12;
                }
            }
            // Rollers and their shadows live on the history track so they
            // can leave the board while the next refill is already moving.
        }
    }
}
