"""Review 291 step 3: teach UIClarityGuard an optional per-entry Android baseline (androidMax, androidFormat).
Entries without these fields keep the lossless RGBA32 rule on every platform; entries with them must import on
Android at exactly that power-of-two size and format, with mipmaps, uncrunched, no alpha split.
Usage: patch_clarity_guard.py <Unity project root>   (idempotent)
"""
import sys
from pathlib import Path

p = Path(sys.argv[1]) / 'Assets/HeartOfTheRain/App/UIClarity/Editor/UIClarityGuard.cs'
raw = p.read_bytes(); bom = raw.startswith(b'\xef\xbb\xbf'); t = raw.decode('utf-8-sig'); crlf = '\r\n' in t; t = t.replace('\r\n', '\n')
if 'androidMax' in t:
    print('guard already patched'); raise SystemExit(0)
edits = [
    ("""        public bool mipmaps;
        public bool optional;
    }""",
     """        public bool mipmaps;
        public bool optional;
        // Optional Android baseline (review 291): a power-of-two size and an ASTC format for large
        // mipmapped artwork whose RGBA32 import cost megabytes of APK. Empty means lossless RGBA32.
        public int androidMax;
        public string androidFormat;
    }"""),
    ("""                foreach (string platform in Platforms)
                {
                    var ps = platform == "DefaultTexturePlatform" ? ti.GetDefaultPlatformTextureSettings() : ti.GetPlatformTextureSettings(platform);
                    if ((platform != "DefaultTexturePlatform" && !ps.overridden) || ps.maxTextureSize < Math.Max(w, h) ||""",
     """                foreach (string platform in Platforms)
                {
                    var ps = platform == "DefaultTexturePlatform" ? ti.GetDefaultPlatformTextureSettings() : ti.GetPlatformTextureSettings(platform);
                    if (platform == "Android" && e.androidMax > 0)
                    {
                        if (!AndroidBaseline(e, w, h, out var wanted) || !ps.overridden || ps.maxTextureSize != e.androidMax || ps.format != wanted ||
                            ps.crunchedCompression || ps.allowsAlphaSplitting)
                            problems.Add(p + ": Android does not match the registered compressed baseline (" + e.androidMax + " " + e.androidFormat + ")");
                        continue;
                    }
                    if ((platform != "DefaultTexturePlatform" && !ps.overridden) || ps.maxTextureSize < Math.Max(w, h) ||"""),
    ("""                    ps.maxTextureSize = ti.maxTextureSize; ps.format = TextureImporterFormat.RGBA32;
                    ps.textureCompression = TextureImporterCompression.Uncompressed; ps.crunchedCompression = false; ps.allowsAlphaSplitting = false;""",
     """                    ps.maxTextureSize = ti.maxTextureSize; ps.format = TextureImporterFormat.RGBA32;
                    ps.textureCompression = TextureImporterCompression.Uncompressed; ps.crunchedCompression = false; ps.allowsAlphaSplitting = false;
                    if (platform == "Android" && e.androidMax > 0)
                    {
                        if (!AndroidBaseline(e, w, h, out var wanted)) throw new InvalidOperationException("Invalid Android baseline in the clarity registry: " + p);
                        ps.maxTextureSize = e.androidMax; ps.format = wanted; ps.textureCompression = TextureImporterCompression.Compressed; ps.compressionQuality = 50;
                    }"""),
    ("""        [MenuItem(Menu + "1 Audit registered imports")]""",
     """        // A registered Android baseline must be a power of two no larger than the source, an ASTC format, on mipmapped art.
        static bool AndroidBaseline(ClarityEntry e, int w, int h, out TextureImporterFormat format)
        {
            format = TextureImporterFormat.RGBA32;
            if (e.androidMax <= 0 || (e.androidMax & (e.androidMax - 1)) != 0 || e.androidMax > Math.Max(w, h) || !e.mipmaps) return false;
            if (string.IsNullOrEmpty(e.androidFormat) || !e.androidFormat.StartsWith("ASTC_", StringComparison.Ordinal)) return false;
            try { format = (TextureImporterFormat)Enum.Parse(typeof(TextureImporterFormat), e.androidFormat); } catch (ArgumentException) { return false; }
            return true;
        }

        [MenuItem(Menu + "1 Audit registered imports")]"""),
]
for old, new in edits:
    assert t.count(old) == 1, old[:80]
    t = t.replace(old, new)
if crlf:
    t = t.replace('\n', '\r\n')
p.write_bytes((b'\xef\xbb\xbf' if bom else b'') + t.encode('utf-8'))
print('guard patched', p)
