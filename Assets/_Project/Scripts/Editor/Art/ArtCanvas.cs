using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ojas.EditorTools.Art
{
    /// <summary>
    /// Tiny software rasteriser for generating placeholder sprites (editor only). Pixel coordinates,
    /// y up (row 0 is the bottom). Shapes are anti-aliased by 2x2 supersampling or analytic coverage.
    /// </summary>
    public sealed class ArtCanvas
    {
        public readonly int Width;
        public readonly int Height;
        private readonly Color[] pixels;
        /// <summary>When true, shapes drawn near the left/right edges also wrap around (tileable strips).</summary>
        public bool WrapX;

        public ArtCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0f, 0f, 0f, 0f);
        }

        public Color Get(int x, int y) => pixels[y * Width + x];

        public void Blend(int x, int y, Color c, float coverage = 1f)
        {
            if (WrapX) x = ((x % Width) + Width) % Width;
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            float a = Mathf.Clamp01(c.a * coverage);
            if (a <= 0f) return;
            int i = y * Width + x;
            Color d = pixels[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 0f) return;
            pixels[i] = new Color(
                (c.r * a + d.r * d.a * (1f - a)) / outA,
                (c.g * a + d.g * d.a * (1f - a)) / outA,
                (c.b * a + d.b * d.a * (1f - a)) / outA,
                outA);
        }

        /// <summary>Overwrites the pixel colour but keeps its alpha (recolouring an existing shape).</summary>
        public void Tint(int x, int y, Color c, float amount)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            int i = y * Width + x;
            Color d = pixels[i];
            if (d.a <= 0f) return;
            Color m = Color.Lerp(d, c, Mathf.Clamp01(amount));
            m.a = d.a;
            pixels[i] = m;
        }

        public void FillRect(float x0, float y0, float x1, float y1, Color c)
        {
            for (int y = Mathf.FloorToInt(y0); y < Mathf.CeilToInt(y1); y++)
                for (int x = Mathf.FloorToInt(x0); x < Mathf.CeilToInt(x1); x++)
                    Blend(x, y, c);
        }

        public void Circle(float cx, float cy, float r, Color c)
        {
            for (int y = Mathf.FloorToInt(cy - r - 1); y <= Mathf.CeilToInt(cy + r + 1); y++)
                for (int x = Mathf.FloorToInt(cx - r - 1); x <= Mathf.CeilToInt(cx + r + 1); x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    Blend(x, y, c, Mathf.Clamp01(r - d + 0.5f));
                }
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color c)
        {
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
                for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = (1f - d) * Mathf.Min(rx, ry);
                    Blend(x, y, c, Mathf.Clamp01(edge + 0.5f));
                }
        }

        /// <summary>Soft radial glow: alpha falls from the centre to 0 at r.</summary>
        public void Glow(float cx, float cy, float r, Color c, float power = 2f)
        {
            for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy)) / r;
                    if (d >= 1f) continue;
                    Blend(x, y, c, Mathf.Pow(1f - d, power));
                }
        }

        public void Line(float x0, float y0, float x1, float y1, float width, Color c)
        {
            float half = width * 0.5f;
            int minX = Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 1), maxX = Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 1);
            int minY = Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 1), maxY = Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 1);
            Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1), ab = b - a;
            float len2 = Mathf.Max(ab.sqrMagnitude, 0.0001f);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    float d = Vector2.Distance(p, a + ab * t);
                    Blend(x, y, c, Mathf.Clamp01(half - d + 0.5f));
                }
        }

        /// <summary>Filled polygon (any winding), 2x2 supersampled.</summary>
        public void Polygon(Vector2[] pts, Color c)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector2 p in pts) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
                for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                            if (Contains(pts, x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f)) inside++;
                    if (inside > 0) Blend(x, y, c, inside * 0.25f);
                }
        }

        private static bool Contains(Vector2[] pts, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                if ((pts[i].y > y) != (pts[j].y > y) &&
                    x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>Vertical gradient fill over the whole canvas (bottom colour to top colour).</summary>
        public void VerticalGradient(Color bottom, Color top)
        {
            for (int y = 0; y < Height; y++)
            {
                Color c = Color.Lerp(bottom, top, (y + 0.5f) / Height);
                for (int x = 0; x < Width; x++) pixels[y * Width + x] = c;
            }
        }

        /// <summary>Darkens/lightens existing pixels with value noise, for stone and wood texture.</summary>
        public void Grain(System.Random rnd, float amount)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                Color d = pixels[i];
                if (d.a <= 0f) continue;
                float n = ((float)rnd.NextDouble() - 0.5f) * amount;
                pixels[i] = new Color(Mathf.Clamp01(d.r + n), Mathf.Clamp01(d.g + n), Mathf.Clamp01(d.b + n), d.a);
            }
        }

        public void Save(string assetPath, SpriteSettings settings)
        {
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = settings.PixelsPerUnit;
            imp.mipmapEnabled = false;
            imp.isReadable = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = settings.Repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (settings.Repeat && settings.ClampV) imp.wrapModeV = TextureWrapMode.Clamp; // horizontal strips: no top/bottom bleed
            imp.maxTextureSize = settings.MaxSize;
            imp.textureCompression = settings.Uncompressed ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;

            TextureImporterSettings ts = new TextureImporterSettings();
            imp.ReadTextureSettings(ts);
            ts.spriteMeshType = settings.FullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ts.spriteAlignment = (int)SpriteAlignment.Custom;
            ts.spritePivot = settings.Pivot;
            ts.spriteBorder = settings.Border;
            ts.spriteGenerateFallbackPhysicsShape = false;
            imp.SetTextureSettings(ts);

            // CLAUDE.md: ASTC on Android.
            TextureImporterPlatformSettings android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = settings.MaxSize;
            android.format = settings.Uncompressed ? TextureImporterFormat.RGBA32 : TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(android);

            imp.SaveAndReimport();
        }
    }

    /// <summary>Import settings for a generated sprite.</summary>
    public struct SpriteSettings
    {
        public float PixelsPerUnit;
        public Vector2 Pivot;
        public Vector4 Border;
        public bool FullRect;
        public bool Repeat;
        /// <summary>Repeat horizontally only (strips that tile sideways).</summary>
        public bool ClampV;
        public bool Uncompressed;
        public int MaxSize;

        public static SpriteSettings Make(float ppu, Vector2 pivot, bool fullRect = false, Vector4 border = default, bool repeat = false, int maxSize = 1024, bool uncompressed = false)
        {
            return new SpriteSettings { PixelsPerUnit = ppu, Pivot = pivot, FullRect = fullRect, Border = border, Repeat = repeat, MaxSize = maxSize, Uncompressed = uncompressed };
        }
    }
}
