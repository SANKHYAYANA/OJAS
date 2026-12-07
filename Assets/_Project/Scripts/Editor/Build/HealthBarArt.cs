using System.IO;
using UnityEngine;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Cuts the painted health bar (Docs/Reference/HUD/HealthBar_Source.png, the user's art) into two HUD sprites:
    ///  - HealthBar_Frame: the knight medallion, sun banner and gold frame, with the bar's inside emptied to the dark
    ///    "no health" colour of the same art (the drawn "100 / 100" goes with it; the HUD draws the live number).
    ///  - HealthBar_Fill: only the bar's inside, the number painted over with the bar's own texture, turned to grey
    ///    so the HUD can tint it (gold by default, red when low; any colour from EnergyBar settings).
    /// Both are halved (2048 -> 1024 wide) with premultiplied averaging so edges stay clean. Coordinates below are
    /// measured on the 2164 x 727 source.
    /// </summary>
    public static class HealthBarArt
    {
        public const string SourcePath = "Docs/Reference/HUD/HealthBar_Source.png";

        // Crop of the big bar (medallion + frame + banner), source pixels; top-left origin.
        public const int CropX = 40, CropY = 0, CropW = 2048, CropH = 590;
        // The bar's inside spans these rows; it starts right of the medallion ring.
        const int BandTop = 218, BandBottom = 338, InsideLeft = 540, InsideRight = 2060;
        // The painted "100 / 100".
        const int TextX0 = 1630, TextX1 = 1935, TextY0 = 240, TextY1 = 326;
        // Below this row only the banner (left of BannerRight) belongs to the big bar.
        const int ExamplesTop = 430, BannerRight = 465;
        static readonly Color32 Trough = new Color32(41, 35, 42, 255);

        public struct Result
        {
            public bool ok;
            public Rect fillRect; // in halved crop pixels, top-left origin
        }

        public static Result Cut(string outDir)
        {
            var result = new Result();
            if (!File.Exists(SourcePath)) { Debug.LogError("[HealthBarArt] Source image not found: " + SourcePath); return result; }
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(File.ReadAllBytes(SourcePath))) { Debug.LogError("[HealthBarArt] Could not read " + SourcePath); Object.DestroyImmediate(src); return result; }
            int sw = src.width, sh = src.height;
            Color32[] px = src.GetPixels32(); // bottom-left origin
            Object.DestroyImmediate(src);

            // ---- inside mask: per row, everything between the first and last red pixel of the bar's inside
            var mask = new bool[sw * sh];
            int mx0 = int.MaxValue, mx1 = -1, my0 = int.MaxValue, my1 = -1;
            for (int y = BandTop; y <= BandBottom; y++)
            {
                int first = -1, last = -1;
                for (int x = InsideLeft; x < InsideRight && x < sw; x++)
                    if (Red(Get(px, sw, sh, x, y))) { if (first < 0) first = x; last = x; }
                if (first < 0) continue;
                for (int x = first; x <= last; x++)
                {
                    mask[Index(sw, sh, x, y)] = true;
                    if (x < mx0) mx0 = x; if (x > mx1) mx1 = x;
                    if (y < my0) my0 = y; if (y > my1) my1 = y;
                }
            }
            if (mx1 < 0) { Debug.LogError("[HealthBarArt] Could not find the bar's red inside in the source image."); return result; }

            // ---- fill pixels: inside only, with the painted number replaced by the bar texture further left
            var fill = new Color32[sw * sh];
            double lumSum = 0; int lumN = 0;
            for (int y = my0; y <= my1; y++)
                for (int x = mx0; x <= mx1; x++)
                {
                    int i = Index(sw, sh, x, y);
                    if (!mask[i]) continue;
                    Color32 c = px[i];
                    // Every pixel of the number's box (its dark red outline passes the red test too).
                    if (x >= TextX0 && x <= TextX1 && y >= TextY0 && y <= TextY1)
                    {
                        for (int back = 300; back <= 900; back += 150)
                        {
                            Color32 s = Get(px, sw, sh, x - back, y);
                            if (Red(s)) { c = s; break; }
                        }
                    }
                    fill[i] = c;
                    lumSum += Lum(c); lumN++;
                }
            float lumMean = (float)(lumSum / System.Math.Max(1, lumN));
            for (int i = 0; i < fill.Length; i++)
            {
                if (!mask[i]) { fill[i] = new Color32(0, 0, 0, 0); continue; }
                float v = Mathf.Clamp(0.86f + 0.6f * (Lum(fill[i]) - lumMean) / Mathf.Max(1f, lumMean), 0.45f, 1f);
                byte g = (byte)Mathf.RoundToInt(v * 255f);
                fill[i] = new Color32(g, g, g, 255);
            }

            // ---- frame: everything, with the inside emptied to the trough colour
            var frame = (Color32[])px.Clone();
            for (int i = 0; i < frame.Length; i++) if (mask[i]) frame[i] = Trough;
            // The sheet's small example bars sit under the big bar, right of the banner: keep only the banner there.
            for (int y = ExamplesTop; y < sh; y++)
                for (int x = BannerRight; x < sw; x++) frame[Index(sw, sh, x, y)] = new Color32(0, 0, 0, 0);

            // ---- write: frame = fixed crop; fill = its own bounds (even-aligned), both halved
            Directory.CreateDirectory(outDir);
            WriteHalved(frame, sw, sh, CropX, CropY, CropW, CropH, Path.Combine(outDir, "HealthBar_Frame.png"));
            int fx = (mx0 - CropX) & ~1, fy = my0 & ~1;
            int fw = ((mx1 - CropX - fx + 2) + 1) & ~1, fh = ((my1 - fy + 2) + 1) & ~1;
            WriteHalved(fill, sw, sh, CropX + fx, CropY + fy, fw, fh, Path.Combine(outDir, "HealthBar_Fill.png"));
            result.fillRect = new Rect(fx / 2, fy / 2, fw / 2, fh / 2);
            result.ok = true;
            return result;
        }

        static bool Red(Color32 c) => c.a > 200 && c.r > 120 && c.r > 1.5f * c.g && c.r > 1.5f * c.b;
        static float Lum(Color32 c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
        static int Index(int w, int h, int x, int yTop) => (h - 1 - yTop) * w + x;
        static Color32 Get(Color32[] p, int w, int h, int x, int yTop)
        {
            if (x < 0 || x >= w || yTop < 0 || yTop >= h) return new Color32(0, 0, 0, 0);
            return p[Index(w, h, x, yTop)];
        }

        // Halves a crop (top-left origin, even size) with premultiplied 2x2 averaging and writes a PNG.
        static void WriteHalved(Color32[] p, int w, int h, int x0, int y0, int cw, int ch, string path)
        {
            int ow = cw / 2, oh = ch / 2;
            var outPx = new Color32[ow * oh];
            for (int oy = 0; oy < oh; oy++)
                for (int ox = 0; ox < ow; ox++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++)
                        {
                            Color32 c = Get(p, w, h, x0 + ox * 2 + dx, y0 + oy * 2 + dy);
                            float ca = c.a / 255f;
                            r += c.r * ca; g += c.g * ca; b += c.b * ca; a += ca;
                        }
                    Color32 o = a > 0.0001f
                        ? new Color32((byte)Mathf.Clamp(r / a, 0, 255), (byte)Mathf.Clamp(g / a, 0, 255), (byte)Mathf.Clamp(b / a, 0, 255), (byte)Mathf.Clamp(a / 4f * 255f, 0, 255))
                        : new Color32(0, 0, 0, 0);
                    outPx[(oh - 1 - oy) * ow + ox] = o; // back to bottom-left origin
                }
            var tex = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
            tex.SetPixels32(outPx);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
