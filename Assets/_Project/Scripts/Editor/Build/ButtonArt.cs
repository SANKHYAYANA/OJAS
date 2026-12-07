using System.IO;
using UnityEngine;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Cuts the painted touch buttons (Docs/Reference/HUD/Buttons_Source.png, the user's art sheet) into square sprites
    /// without their name labels. Each button is found automatically: its column range on the sheet, then its row
    /// profile (the label plate starts where the outline suddenly widens again below the circle). The label hides the
    /// bottom spike of the ring, so rows from the label down are rebuilt by mirroring the top spike (same shape).
    /// Output: Btn_*.png, 224 x 224, the circle centred; RingFraction = ring outer radius / half the sprite.
    /// </summary>
    public static class ButtonArt
    {
        public const string SourcePath = "Docs/Reference/HUD/Buttons_Source.png";
        public const int Size = 224; // shown at up to ~240 px on a 1080p screen; 224 keeps the touch atlas on one 1024 page

        // Sheet layout: two rows of buttons; the split row and each button's name, left to right.
        const int RowSplit = 430;
        static readonly string[] TopRow = { "Btn_Left", "Btn_Right", "Btn_Jump", "Btn_Strike" };
        static readonly string[] BottomRow = { "Btn_Dash", "Btn_Burst", "Btn_Pause" };

        public static readonly string[] Names = { "Btn_Left", "Btn_Right", "Btn_Jump", "Btn_Strike", "Btn_Dash", "Btn_Burst", "Btn_Pause" };

        /// <summary>Average ring outer radius / sprite half size, measured while cutting (about 0.87).</summary>
        public static float RingFraction = 0.87f;

        public static bool Cut(string outDir)
        {
            if (!File.Exists(SourcePath)) { Debug.LogError("[ButtonArt] Source image not found: " + SourcePath); return false; }
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(File.ReadAllBytes(SourcePath))) { Debug.LogError("[ButtonArt] Could not read " + SourcePath); Object.DestroyImmediate(src); return false; }
            int w = src.width, h = src.height;
            Color32[] px = src.GetPixels32();
            Object.DestroyImmediate(src);
            Directory.CreateDirectory(outDir);

            int made = 0; float ringSum = 0f;
            made += CutRow(px, w, h, 0, RowSplit, TopRow, outDir, ref ringSum);
            made += CutRow(px, w, h, RowSplit, h, BottomRow, outDir, ref ringSum);
            if (made != Names.Length) { Debug.LogError("[ButtonArt] Expected " + Names.Length + " buttons on the sheet, found " + made + "."); return false; }
            RingFraction = ringSum / made;
            return true;
        }

        static int CutRow(Color32[] px, int w, int h, int y0, int y1, string[] names, string outDir, ref float ringSum)
        {
            // Column runs that hold any visible pixel = one button each.
            int found = 0, start = -1;
            for (int x = 0; x <= w; x++)
            {
                bool any = false;
                if (x < w) for (int y = y0; y < y1 && !any; y++) any = A(px, w, h, x, y) > 40;
                if (any && start < 0) start = x;
                if (!any && start >= 0)
                {
                    if (found < names.Length && CutOne(px, w, h, start, x - 1, y0, y1, Path.Combine(outDir, names[found] + ".png"), ref ringSum)) found++;
                    start = -1;
                }
            }
            return found;
        }

        static bool CutOne(Color32[] px, int w, int h, int x0, int x1, int y0, int y1, string path, ref float ringSum)
        {
            // Row widths (solid pixels) within the column range.
            int n = y1 - y0;
            var left = new int[n]; var right = new int[n];
            int top = -1;
            for (int i = 0; i < n; i++)
            {
                left[i] = right[i] = -1;
                for (int x = x0; x <= x1; x++)
                    if (A(px, w, h, x, y0 + i) > 128) { if (left[i] < 0) left[i] = x; right[i] = x; }
                if (top < 0 && left[i] >= 0) top = i;
            }
            if (top < 0) return false;
            // Widest row = the side spikes = the circle's centre row. The label starts where, past the centre,
            // the width jumps up again.
            int centre = top, best = -1, label = n;
            for (int i = top; i < n; i++)
            {
                int wd = left[i] < 0 ? 0 : right[i] - left[i];
                if (wd > best) { best = wd; centre = i; }
                if (i > centre + 20 && i > 0)
                {
                    int prev = left[i - 1] < 0 ? 0 : right[i - 1] - left[i - 1];
                    if (wd > prev + 30) { label = i; break; }
                }
            }
            int cy = y0 + centre;
            float cx = (left[centre] + right[centre]) * 0.5f;
            int half = Mathf.Max(centre - top, best / 2) + 4;
            // Ring outer radius from the outline width halfway up (clear of the spikes): r^2 = (width/2)^2 + dy^2.
            int dy = Mathf.RoundToInt(half * 0.5f), k = centre - dy;
            float hw = (right[k] - left[k]) * 0.5f;
            ringSum += Mathf.Sqrt(hw * hw + dy * dy) / half;

            int cutRow = y0 + label - 2; // a little above the plate (its soft edge)
            int side = half * 2;
            var outPx = new Color32[Size * Size];
            for (int oy = 0; oy < Size; oy++)
                for (int ox = 0; ox < Size; ox++)
                {
                    // Output pixel centre -> source position (top-left origin), bilinear with premultiplied alpha.
                    float sx = cx - half + (ox + 0.5f) * side / Size - 0.5f;
                    float sy = cy - half + (oy + 0.5f) * side / Size - 0.5f;
                    outPx[(Size - 1 - oy) * Size + ox] = Sample(px, w, h, sx, sy, cy, cutRow, x0, x1);
                }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(outPx);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return true;
        }

        static Color32 Sample(Color32[] px, int w, int h, float sx, float sy, int cy, int cutRow, int x0, int x1)
        {
            int ix = Mathf.FloorToInt(sx), iy = Mathf.FloorToInt(sy);
            float fx = sx - ix, fy = sy - iy;
            float r = 0, g = 0, b = 0, a = 0;
            for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                {
                    float wgt = (dx == 0 ? 1f - fx : fx) * (dy == 0 ? 1f - fy : fy);
                    Color32 c = Get(px, w, h, ix + dx, iy + dy, cy, cutRow, x0, x1);
                    float ca = c.a / 255f * wgt;
                    r += c.r * ca; g += c.g * ca; b += c.b * ca; a += ca;
                }
            if (a < 0.0001f) return new Color32(0, 0, 0, 0);
            return new Color32((byte)Mathf.Clamp(r / a, 0, 255), (byte)Mathf.Clamp(g / a, 0, 255), (byte)Mathf.Clamp(b / a, 0, 255), (byte)Mathf.Clamp(a * 255f, 0, 255));
        }

        // Source pixel (top-left origin), restricted to this button's columns; rows from the label down are mirrored
        // from the top half (rebuilds the bottom spike the label covers).
        static Color32 Get(Color32[] px, int w, int h, int x, int yTop, int cy, int cutRow, int x0, int x1)
        {
            if (x < x0 || x > x1) return new Color32(0, 0, 0, 0);
            if (yTop >= cutRow) yTop = 2 * cy - yTop;
            if (yTop < 0 || yTop >= h || x < 0 || x >= w) return new Color32(0, 0, 0, 0);
            return px[(h - 1 - yTop) * w + x];
        }

        static byte A(Color32[] px, int w, int h, int x, int yTop) => px[(h - 1 - yTop) * w + x].a;
    }
}
