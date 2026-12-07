using System.IO;
using UnityEngine;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Cuts the painted main menu (Docs/Reference/HUD/MainMenu_Source.png, the user's art) into menu sprites:
    ///  - Menu_BG: the whole painting, widened for long phones (both sides continue as a darkened mirror of the edge),
    ///    2048 x 922 so the full height (title to Exit) always shows.
    ///  - MenuBtn_*: each painted button, cut on top of itself so it can lift and glow when pressed.
    ///  - Plate_Secondary / Plate_Primary: the Continue plate with its icon and word painted out (and a warm Play-coloured
    ///    version), for the buttons on the Levels / Settings / Credits / Pause screens (live text on top).
    /// Plus a few drawn helpers in the same gold style (panel, glows, ember, slider parts, sun mark).
    /// Coordinates are measured on the 1672 x 941 source (top-left origin).
    /// </summary>
    public static class MenuArt
    {
        public const string SourcePath = "Docs/Reference/HUD/MainMenu_Source.png";
        public const int SrcW = 1672, SrcH = 941;
        public const int BgW = 2048, BgH = 922;
        public const float CentreX = 836f; // the painting's centre column

        // name, x0, y0, x1, y1 (source pixels, top-left origin). Play keeps its glow (rect cut, feathered).
        public static readonly (string name, int x0, int y0, int x1, int y1)[] Buttons =
        {
            ("MenuBtn_Play", 634, 312, 1048, 420),
            ("MenuBtn_Continue", 648, 425, 1034, 498),
            ("MenuBtn_Levels", 648, 504, 1034, 581),
            ("MenuBtn_Settings", 648, 587, 1034, 663),
            ("MenuBtn_Credits", 646, 667, 1036, 744),
            ("MenuBtn_Exit", 648, 751, 1034, 834),
        };

        /// <summary>Diya flames on the painting (source pixels), found by brightness.</summary>
        public static readonly Vector2[] Flames =
        {
            new Vector2(67, 670), new Vector2(1526, 443), new Vector2(1461, 477), new Vector2(1448, 754),
            new Vector2(1507, 773), new Vector2(1302, 801), new Vector2(1364, 804), new Vector2(1204, 420),
        };
        /// <summary>Glow size per flame (canvas units): big diyas larger, the small temple candles smaller.</summary>
        public static readonly float[] FlameSizes = { 62f, 52f, 46f, 60f, 50f, 30f, 32f, 22f };
        public static readonly Vector2 TitleSun = new Vector2(838, 78);

        // Plate rows/columns on the Continue button.
        const int PlateX0 = 648, PlateX1 = 1034, PlateY0 = 425, PlateY1 = 496; // from the rim down (rows above carry the Play glow)
        const int TextX0 = 712, TextX1 = 960, InteriorY0 = 433, InteriorY1 = 485;

        public static bool Cut(string outDir)
        {
            if (!File.Exists(SourcePath)) { Debug.LogError("[MenuArt] Source image not found: " + SourcePath); return false; }
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(File.ReadAllBytes(SourcePath)) || src.width != SrcW || src.height != SrcH)
            {
                Debug.LogError("[MenuArt] " + SourcePath + " could not be read or is not " + SrcW + " x " + SrcH + ".");
                Object.DestroyImmediate(src);
                return false;
            }
            Color32[] px = src.GetPixels32();
            Object.DestroyImmediate(src);
            Directory.CreateDirectory(outDir);

            WriteBackground(px, Path.Combine(outDir, "Menu_BG.png"));
            foreach (var b in Buttons)
                Write(CutButton(px, b.x0, b.y0, b.x1, b.y1, b.name == "MenuBtn_Play"), b.x1 - b.x0, b.y1 - b.y0, Path.Combine(outDir, b.name + ".png"));
            WritePlates(px, outDir);
            DrawHelpers(outDir);
            return true;
        }

        // ------------------------------------------------------------------ background
        static void WriteBackground(Color32[] px, string path)
        {
            float s = (float)SrcH / BgH; // source pixels per output pixel
            var outPx = new Color32[BgW * BgH];
            float halfOut = BgW * 0.5f;
            for (int oy = 0; oy < BgH; oy++)
                for (int ox = 0; ox < BgW; ox++)
                {
                    float sx = CentreX + (ox + 0.5f - halfOut) * s - 0.5f;
                    float sy = (oy + 0.5f) * s - 0.5f;
                    float dark = 1f;
                    if (sx < 0f) { dark = Fade(-sx); sx = -sx; }
                    else if (sx > SrcW - 1) { float d = sx - (SrcW - 1); dark = Fade(d); sx = (SrcW - 1) - d; }
                    Color c = Bilinear(px, sx, sy);
                    outPx[(BgH - 1 - oy) * BgW + ox] = new Color(c.r * dark, c.g * dark, c.b * dark, 1f);
                }
            var tex = new Texture2D(BgW, BgH, TextureFormat.RGB24, false);
            tex.SetPixels32(outPx);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // Mirrored edge: fades to near-black quickly (a vignette, not a visible copy).
        static float Fade(float outside) { float t = Mathf.Clamp01(outside / 150f); return Mathf.Lerp(0.8f, 0.1f, Mathf.Sqrt(t)); }

        // ------------------------------------------------------------------ buttons
        // A button on top of itself. Plates on the misty (blue-grey) sky: everything from the centre out to the first
        // run of sky pixels. Play: the whole rect (its glow is warm), feathered at the edges.
        static Color32[] CutButton(Color32[] px, int x0, int y0, int x1, int y1, bool rectFeather)
        {
            int w = x1 - x0, h = y1 - y0;
            var o = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int sy = y0 + y;
                int l = x0, r = x1 - 1;
                if (!rectFeather) RowSpan(px, sy, x0, x1, out l, out r);
                for (int x = 0; x < w; x++)
                {
                    int sx = x0 + x;
                    Color32 c = Get(px, sx, sy);
                    float a;
                    if (rectFeather)
                    {
                        float edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                        a = Mathf.Clamp01(edge / 12f);
                    }
                    else a = l < 0 ? 0f : Mathf.Clamp01(Mathf.Min(sx - l + 1, r - sx + 1) / 1.5f);
                    c.a = (byte)Mathf.RoundToInt(a * 255f);
                    o[(h - 1 - y) * w + x] = c;
                }
            }
            return o;
        }

        static bool Sky(Color32 c) => c.b >= c.r + 3 && c.r < 120;

        // From the plate's centre column out to the first run of 3 sky pixels; l = -1 when the row is all sky.
        static void RowSpan(Color32[] px, int sy, int x0, int x1, out int l, out int r)
        {
            int mid = (x0 + x1) / 2;
            if (Sky(Get(px, mid, sy)) && Sky(Get(px, mid + 1, sy))) { l = r = -1; return; }
            l = mid; r = mid;
            while (l > x0 && !(Sky(Get(px, l - 1, sy)) && Sky(Get(px, l - 2, sy)) && Sky(Get(px, l - 3, sy)))) l--;
            while (r < x1 - 1 && !(Sky(Get(px, r + 1, sy)) && Sky(Get(px, r + 2, sy)) && Sky(Get(px, r + 3, sy)))) r++;
        }

        // ------------------------------------------------------------------ plates
        static void WritePlates(Color32[] px, string outDir)
        {
            int w = PlateX1 - PlateX0, h = PlateY1 - PlateY0;
            Color32[] plate = CutButton(px, PlateX0, PlateY0, PlateX1, PlateY1, false);
            // Paint out the bookmark icon and "Continue": each row blends from the clean left to the clean right colour.
            for (int sy = InteriorY0; sy <= InteriorY1; sy++)
            {
                Color left = Avg(px, 703, sy), right = Avg(px, 966, sy);
                for (int sx = TextX0; sx <= TextX1; sx++)
                {
                    float t = (sx - TextX0) / (float)(TextX1 - TextX0);
                    Color c = Color.Lerp(left, right, t);
                    int i = (h - 1 - (sy - PlateY0)) * w + (sx - PlateX0);
                    plate[i] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), plate[i].a);
                }
            }
            Write(plate, w, h, Path.Combine(outDir, "Plate_Secondary.png"));

            // Primary: the same plate with the Play button's warm inside (rows mapped top to bottom).
            var primary = (Color32[])plate.Clone();
            const int PlayY0 = 336, PlayY1 = 401;
            for (int sy = InteriorY0 - 1; sy <= InteriorY1 + 1; sy++)
            {
                float v = Mathf.InverseLerp(InteriorY0 - 1, InteriorY1 + 1, sy);
                int py = Mathf.RoundToInt(Mathf.Lerp(PlayY0, PlayY1, v));
                Color pl = Avg(px, 706, py), pr = Avg(px, 975, py);
                // Only the dark inside (the painted-out plate), not the gold rim or the end diamonds.
                for (int sx = 688; sx <= 1002; sx++)
                {
                    int i = (h - 1 - (sy - PlateY0)) * w + (sx - PlateX0);
                    if (Lum(plate[i]) > 75f || plate[i].a < 250) continue;
                    float t = Mathf.InverseLerp(688, 1002, sx);
                    Color c = Color.Lerp(pl, pr, t);
                    primary[i] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), primary[i].a);
                }
            }
            Write(primary, w, h, Path.Combine(outDir, "Plate_Primary.png"));
        }

        /// <summary>9-slice border (pixels) for the plates: the pointed ends with their diamonds.</summary>
        public static Vector4 PlateBorder => new Vector4(46f, 0f, 46f, 0f);

        // ------------------------------------------------------------------ drawn helpers
        static void DrawHelpers(string outDir)
        {
            // Panel: dark warm glass, gold rim with a thin inner line, rounded corners. 9-sliced (border 40).
            const int P = 128; const float R = 22f;
            Draw(outDir, "Menu_Panel", P, P, (x, y) =>
            {
                float d = RoundRect(x, y, P, P, R);          // < 0 inside
                float body = Cover(-d);
                float rim = Cover(2.2f - Mathf.Abs(d + 3.5f));
                float inner = Cover(0.8f - Mathf.Abs(d + 11f)) * 0.55f;
                float shade = Mathf.Lerp(0.055f, 0.09f, y / P);
                Color c = new Color(shade, shade * 0.82f, shade * 0.7f, body);
                c = Color.Lerp(c, new Color(1f, 0.78f, 0.36f, 1f), Mathf.Max(rim, inner) * body);
                return c;
            });
            // Soft glows (white, tinted in UI).
            Draw(outDir, "Menu_GlowRound", 128, 128, (x, y) =>
            {
                float dx = (x - 64f) / 64f, dy = (y - 64f) / 64f, d2 = dx * dx + dy * dy;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-d2 * 3.2f) - 0.04f));
            });
            Draw(outDir, "Menu_GlowWide", 256, 96, (x, y) =>
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - 128f) - 80f) / 48f, dy = (y - 48f) / 48f, d2 = dx * dx + dy * dy;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-d2 * 3f) - 0.05f));
            });
            Draw(outDir, "Menu_Ember", 24, 24, (x, y) =>
            {
                float d = Mathf.Sqrt((x - 12f) * (x - 12f) + (y - 12f) * (y - 12f));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d / 11f) * Mathf.Clamp01(1f - d / 11f));
            });
            // Slider: dark track with a gold rim, gold fill, gold knob with a dark centre.
            Draw(outDir, "Slider_Track", 64, 28, (x, y) =>
            {
                float d = RoundRect(x, y, 64, 28, 13f);
                float rim = Cover(1.6f - Mathf.Abs(d + 2f));
                Color c = new Color(0.05f, 0.04f, 0.035f, 0.95f * Cover(-d));
                return Color.Lerp(c, new Color(0.86f, 0.62f, 0.27f, 1f), rim * Cover(-d));
            });
            Draw(outDir, "Slider_Fill", 64, 28, (x, y) =>
            {
                float d = RoundRect(x, y, 64, 28, 13f) + 4f;
                float g = Mathf.Lerp(0.85f, 1f, y / 28f);
                return new Color(1f * g, 0.78f * g, 0.33f * g, Cover(-d));
            });
            Draw(outDir, "Slider_Knob", 64, 64, (x, y) =>
            {
                float d = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 32f) * (y - 32f));
                float disc = Cover(28f - d), core = Cover(14f - d);
                Color c = Color.Lerp(new Color(1f, 0.82f, 0.4f, disc), new Color(0.12f, 0.08f, 0.05f, 1f), core);
                c.a = disc;
                return c;
            });
            // Finished-level mark: a small gold sun.
            Draw(outDir, "Menu_Sun", 64, 64, (x, y) =>
            {
                float dx = x - 32f, dy = y - 32f, d = Mathf.Sqrt(dx * dx + dy * dy);
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(Mathf.Atan2(dy, dx) * 4f)), 10f) * Cover(30f - d) * Mathf.Clamp01((d - 12f) / 3f);
                float ring = Cover(2.4f - Mathf.Abs(d - 13f)), dot = Cover(7f - d);
                return new Color(1f, 0.82f, 0.38f, Mathf.Max(ray, Mathf.Max(ring, dot)));
            });
        }

        public static Vector4 PanelBorder => new Vector4(40f, 40f, 40f, 40f);
        public static Vector4 SliderBorder => new Vector4(14f, 0f, 14f, 0f);

        static float RoundRect(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r - 1f), qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - r - 1f);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Cover(float signedPixels) => Mathf.Clamp01(signedPixels + 0.5f);

        static void Draw(string outDir, string name, int w, int h, System.Func<float, float, Color> pixel)
        {
            var c = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) c[y * w + x] = pixel(x + 0.5f, y + 0.5f);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(c);
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        // ------------------------------------------------------------------ pixels
        static Color32 Get(Color32[] px, int x, int yTop)
        {
            x = Mathf.Clamp(x, 0, SrcW - 1); yTop = Mathf.Clamp(yTop, 0, SrcH - 1);
            return px[(SrcH - 1 - yTop) * SrcW + x];
        }

        static Color Bilinear(Color32[] px, float x, float yTop)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(yTop);
            float fx = x - ix, fy = yTop - iy;
            Color a = Get(px, ix, iy), b = Get(px, ix + 1, iy), c = Get(px, ix, iy + 1), d = Get(px, ix + 1, iy + 1);
            return Color.Lerp(Color.Lerp(a, b, fx), Color.Lerp(c, d, fx), fy);
        }

        static Color Avg(Color32[] px, int x, int yTop)
        {
            Color s = Color.clear;
            for (int k = -1; k <= 1; k++) s += (Color)Get(px, x + k, yTop);
            return s / 3f;
        }

        static float Lum(Color32 c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        static void Write(Color32[] p, int w, int h, string path)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(p);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
