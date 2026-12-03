using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ojas.EditorTools.Art
{
    /// <summary>
    /// Generates the World 1 placeholder art as PNG sprites (GDD 10): silhouette terrain, parallax layers,
    /// props, enemies, traps, Light Spirits, lanterns, Rahu's eyes and hand, and VFX textures.
    /// Black silhouettes, gold for good things, red for danger. Background colours are the "restored"
    /// colours; the world shader shows them grey until a Diya is lit.
    /// Re-run from OJAS > Art > Generate World 1 Art. Deterministic (fixed seeds).
    /// </summary>
    public static class OjasArtGenerator
    {
        public const string Root = "Assets/_Project/Art/Sprites/Generated/";

        // Palette (GDD 10.2)
        static readonly Color Black = Hex(0x0D0D10);
        static readonly Color Stone = Hex(0x15151B);
        static readonly Color StoneLine = Hex(0x1F1F27);
        static readonly Color Red = Hex(0xE5332A);
        static readonly Color Gold = Hex(0xFFC24A);
        static readonly Color Warm = Hex(0xFFF1C9);
        static readonly Color White = Color.white;
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Vector2 Top = new Vector2(0.5f, 1f);

        [MenuItem("OJAS/Art/Generate World 1 Art")]
        public static void GenerateAll()
        {
            if (Application.isPlaying) { Debug.LogError("[OjasArtGenerator] Stop Play mode first."); return; }
            // No StartAssetEditing: ArtCanvas.Save imports each file at once to set its importer.
            Terrain(); Backgrounds(); Props(); Features(); Enemies(); Traps(); Vfx();
            AssetDatabase.Refresh();
            Debug.Log("[OjasArtGenerator] World 1 art generated in " + Root);
        }

        // ------------------------------------------------------------------ terrain
        static void Terrain()
        {
            var rnd = new System.Random(11);
            // Fill: dark stone blocks, tileable both ways (4 x 4 units).
            var fill = new ArtCanvas(256, 256) { WrapX = true };
            fill.FillRect(0, 0, 256, 256, Stone);
            for (int row = 0; row < 4; row++)
            {
                float y = row * 64;
                fill.FillRect(0, y, 256, y + 3, StoneLine);
                int shift = (row % 2) * 64;
                for (int b = 0; b < 2; b++) fill.FillRect(shift + b * 128, y, shift + b * 128 + 3, y + 64, StoneLine);
            }
            for (int i = 0; i < 18; i++) // chips and cracks
            {
                float x = rnd.Next(256), y = rnd.Next(256);
                fill.Line(x, y, x + rnd.Next(-20, 20), y + rnd.Next(-14, 14), 2f, StoneLine);
            }
            fill.Grain(rnd, 0.025f);
            Save(fill, "Terrain/Terrain_Fill", SpriteSettings.Make(64, Center, true, default, true));

            // Top edge (Sprite Shape): the spline runs through the middle. Above: grass tufts. Below: a broken
            // stone lip and hanging vines. 4 units wide, tileable.
            var edge = new ArtCanvas(256, 96) { WrapX = true };
            float mid = 48;
            edge.FillRect(0, mid - 22, 256, mid + 1, Black);
            for (int x = 0; x < 256; x += 2) // ragged lower edge of the lip
            {
                float d = 4f + 6f * Mathf.PerlinNoise(x * 0.06f, 3.1f) + (x % 37 < 4 ? 6f : 0f);
                edge.FillRect(x, mid - 22 - d, x + 2, mid - 22, Black);
            }
            for (int i = 0; i < 9; i++) // vines
            {
                float x = 10 + i * 28 + rnd.Next(-8, 8);
                float len = 14 + rnd.Next(0, 26);
                edge.Line(x, mid - 24, x + rnd.Next(-5, 5), mid - 24 - len, 2f, Black);
                edge.Circle(x + rnd.Next(-3, 3), mid - 24 - len * 0.6f, 2.5f, Black);
            }
            for (int i = 0; i < 30; i++) // grass tufts
            {
                float x = rnd.Next(0, 256);
                int blades = rnd.Next(2, 5);
                for (int b = 0; b < blades; b++)
                    edge.Line(x + b * 2, mid, x + b * 2 + rnd.Next(-6, 6), mid + 5 + rnd.Next(0, 12), 1.6f, Black);
            }
            for (int i = 0; i < 5; i++) // fallen stones on the surface
                edge.Ellipse(rnd.Next(0, 256), mid + 2, 5 + rnd.Next(0, 5), 3.5f, Black);
            Save(edge, "Terrain/Terrain_EdgeTop", SpriteSettings.Make(64, Center, true));

            // Stone ledge (sliced): a broken slab with grass on top; pivot at the top surface.
            var ledge = new ArtCanvas(192, 48);
            ledge.Polygon(new[] { V(4, 40), V(188, 40), V(186, 22), V(176, 12), V(150, 16), V(120, 6), V(80, 10), V(46, 4), V(18, 14), V(6, 24) }, Black);
            ledge.FillRect(0, 38, 192, 41, StoneLine);
            for (int i = 0; i < 16; i++) { float x = 6 + rnd.Next(0, 180); ledge.Line(x, 40, x + rnd.Next(-4, 4), 44 + rnd.Next(0, 4), 1.4f, Black); }
            Save(ledge, "Terrain/Ledge_Stone", SpriteSettings.Make(64, new Vector2(0.5f, 40f / 48f), true, new Vector4(32, 0, 32, 0)));

            // Wooden beam (rooftop high route).
            var beam = new ArtCanvas(192, 40);
            beam.FillRect(0, 18, 192, 34, Black);
            for (int x = 8; x < 192; x += 46) { beam.FillRect(x, 2, x + 8, 18, Black); beam.Line(x + 4, 18, x - 10, 2, 4f, Black); }
            beam.FillRect(0, 32, 192, 34, StoneLine);
            Save(beam, "Terrain/Ledge_Beam", SpriteSettings.Make(64, new Vector2(0.5f, 34f / 40f), true, new Vector4(24, 0, 24, 0)));
        }

        // ------------------------------------------------------------------ backgrounds
        static void Backgrounds()
        {
            var rnd = new System.Random(23);
            // Sky (restored colour: dawn blue over a warm horizon). Lightest layer.
            var sky = new ArtCanvas(32, 256);
            for (int y = 0; y < 256; y++)
            {
                float t = y / 255f;
                Color c = t < 0.35f ? Color.Lerp(Hex(0xE8B98A), Hex(0x9FC6E8), t / 0.35f) : Color.Lerp(Hex(0x9FC6E8), Hex(0x4F7FB0), (t - 0.35f) / 0.65f);
                for (int x = 0; x < 32; x++) sky.Blend(x, y, c);
            }
            Save(sky, "Background/BG_Sky", SpriteSettings.Make(16, Center, true, default, false, 256, true));

            const int W = 2048, H = 512;
            // Far: mountains and cloud banks (light). Periodic ridges so the strip tiles.
            var far = new ArtCanvas(W, H) { WrapX = true };
            for (int i = 0; i < 7; i++)
            {
                float y = 330 + rnd.Next(0, 120), x = rnd.Next(0, W);
                far.Ellipse(x, y, 160 + rnd.Next(0, 140), 22 + rnd.Next(0, 16), new Color(0.93f, 0.92f, 0.95f, 0.55f));
            }
            far.Polygon(Ridge(W, 0, 230, 70, 2, 5, 9, 0.0f), Hex(0x8EA3C4));
            far.Polygon(Ridge(W, 0, 170, 55, 3, 7, 13, 1.7f), Hex(0x7389AD));
            Save(far, "Background/BG_Far", SpriteSettings.Make(32, Bottom, true, default, true, 2048));

            // Mid: ruined village roofs and temple towers, with marigold flags.
            var midL = new ArtCanvas(W, H) { WrapX = true };
            Color midC = Hex(0x4A4B58);
            midL.FillRect(0, 0, W, 90, midC);
            float cursor = 0;
            while (cursor < W - 40)
            {
                int kind = rnd.Next(0, 6);
                if (kind == 0) { Temple(midL, cursor + 90, 90, 120 + rnd.Next(0, 60), midC); cursor += 220; }
                else
                {
                    float w = 90 + rnd.Next(0, 80), h = 70 + rnd.Next(0, 90);
                    House(midL, rnd, cursor, 90, w, h, midC, Hex(0xC7782A));
                    cursor += w + rnd.Next(4, 40);
                }
            }
            Save(midL, "Background/BG_Mid", SpriteSettings.Make(32, Bottom, true, default, true, 2048));

            // Near: trees and broken pillars (darker, green when restored).
            var near = new ArtCanvas(W, H) { WrapX = true };
            Color trunk = Hex(0x23232A), leaf = Hex(0x223B1E);
            near.FillRect(0, 0, W, 50, trunk);
            for (float x = 40; x < W; x += 150 + rnd.Next(0, 120))
            {
                if (rnd.Next(0, 3) == 0) { Pillar(near, rnd, x, 50, 30 + rnd.Next(0, 16), 120 + rnd.Next(0, 140), trunk); continue; }
                float h = 150 + rnd.Next(0, 140);
                near.Line(x, 40, x + rnd.Next(-10, 10), 40 + h, 14, trunk);
                for (int b = 0; b < 3; b++) near.Line(x, 40 + h * (0.5f + b * 0.15f), x + rnd.Next(-70, 70), 40 + h * (0.7f + b * 0.12f), 6, trunk);
                for (int c = 0; c < 9; c++) near.Circle(x + rnd.Next(-80, 80), 40 + h + rnd.Next(-30, 50), 30 + rnd.Next(0, 26), leaf);
            }
            Save(near, "Background/BG_Near", SpriteSettings.Make(32, Bottom, true, default, true, 2048));

            // Fog band: white, soft top edge. Tinted and faded per layer.
            var fog = new ArtCanvas(64, 128);
            for (int y = 0; y < 128; y++)
            {
                float a = Mathf.Pow(1f - y / 127f, 1.6f);
                for (int x = 0; x < 64; x++) fog.Blend(x, y, new Color(1, 1, 1, a));
            }
            Save(fog, "Background/BG_Fog", SpriteSettings.Make(16, Bottom, true, default, true, 256, true));
        }

        static void House(ArtCanvas c, System.Random rnd, float x, float ground, float w, float h, Color col, Color flag)
        {
            c.FillRect(x, ground, x + w, ground + h, col);
            bool broken = rnd.Next(0, 3) == 0;
            if (broken)
                c.Polygon(new[] { V(x - 6, ground + h), V(x + w * 0.4f, ground + h + 40), V(x + w * 0.55f, ground + h + 14), V(x + w * 0.7f, ground + h + 26), V(x + w + 6, ground + h) }, col);
            else
                c.Polygon(new[] { V(x - 8, ground + h), V(x + w * 0.5f, ground + h + w * 0.45f), V(x + w + 8, ground + h) }, col);
            if (rnd.Next(0, 3) == 0)
            {
                float px = x + w * 0.7f, top = ground + h + 60;
                c.Line(px, ground + h, px, top, 3, col);
                c.Polygon(new[] { V(px, top), V(px + 30, top - 8), V(px, top - 18) }, flag);
            }
        }

        static void Temple(ArtCanvas c, float cx, float ground, float h, Color col)
        {
            c.FillRect(cx - 80, ground, cx + 80, ground + 50, col);
            c.FillRect(cx - 60, ground + 50, cx + 60, ground + 70, col);
            // Shikhara: curved tower.
            var pts = new Vector2[22];
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f, half = 46 * (1f - t * t * 0.85f);
                pts[i] = V(cx - half, ground + 70 + t * h);
                pts[21 - i] = V(cx + half, ground + 70 + t * h);
            }
            c.Polygon(pts, col);
            c.Ellipse(cx, ground + 70 + h + 4, 14, 6, col);
            c.Line(cx, ground + 70 + h, cx, ground + 70 + h + 26, 3, col);
            c.Polygon(new[] { V(cx, ground + 70 + h + 26), V(cx + 26, ground + 70 + h + 18), V(cx, ground + 70 + h + 10) }, Hex(0xC7782A));
        }

        static void Pillar(ArtCanvas c, System.Random rnd, float x, float ground, float w, float h, Color col)
        {
            c.FillRect(x - w * 0.7f, ground, x + w * 0.7f, ground + 14, col);
            c.Polygon(new[] { V(x - w / 2, ground), V(x + w / 2, ground), V(x + w / 2, ground + h - rnd.Next(0, 20)), V(x + rnd.Next(-6, 6), ground + h - 30), V(x - w / 2, ground + h) }, col);
        }

        /// <summary>A tileable ridge polygon: sum of sines with integer periods over the strip width.</summary>
        static Vector2[] Ridge(int w, float bottom, float baseY, float amp, int k1, int k2, int k3, float phase)
        {
            int n = 128;
            var pts = new Vector2[n + 3];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n * Mathf.PI * 2f;
                float y = baseY + amp * (0.55f * Mathf.Sin(k1 * t + phase) + 0.3f * Mathf.Sin(k2 * t + phase * 2f) + 0.15f * Mathf.Sin(k3 * t + 0.4f));
                pts[i] = V(i / (float)n * w, y);
            }
            pts[n + 1] = V(w, bottom);
            pts[n + 2] = V(0, bottom);
            return pts;
        }

        // ------------------------------------------------------------------ props
        static void Props()
        {
            var rnd = new System.Random(37);
            // Ruined house (decor, tinted darker than the background layers in the scene).
            var house = new ArtCanvas(320, 256);
            house.FillRect(20, 0, 300, 150, White);
            house.Polygon(new[] { V(4, 150), V(120, 236), V(150, 200), V(176, 222), V(200, 170), V(240, 190), V(316, 150) }, White);
            house.FillRect(64, 50, 96, 96, new Color(0.55f, 0.55f, 0.55f, 1));
            house.FillRect(200, 0, 250, 110, new Color(0.55f, 0.55f, 0.55f, 1));
            for (int i = 0; i < 6; i++) house.Ellipse(rnd.Next(10, 310), 4, 12 + rnd.Next(0, 14), 8, White);
            Save(house, "Props/Prop_HouseRuin", SpriteSettings.Make(64, Bottom));

            var pillar = new ArtCanvas(72, 256);
            pillar.FillRect(4, 0, 68, 16, White);
            pillar.Polygon(new[] { V(14, 16), V(58, 16), V(58, 210), V(44, 196), V(30, 232), V(14, 220) }, White);
            for (int y = 40; y < 200; y += 36) pillar.FillRect(14, y, 58, y + 3, new Color(0.6f, 0.6f, 0.6f, 1));
            Save(pillar, "Props/Prop_Pillar", SpriteSettings.Make(64, Bottom));

            var rubble = new ArtCanvas(160, 56);
            for (int i = 0; i < 9; i++) rubble.Polygon(Rock(rnd, 14 + i * 15 + rnd.Next(-6, 6), 8 + rnd.Next(0, 16), 10 + rnd.Next(0, 14)), White);
            Save(rubble, "Props/Prop_Rubble", SpriteSettings.Make(64, Bottom));

            var tree = new ArtCanvas(256, 320);
            tree.Line(128, 0, 120, 190, 22, White);
            tree.Line(122, 120, 60, 200, 9, White);
            tree.Line(124, 150, 200, 230, 9, White);
            for (int i = 0; i < 12; i++) tree.Circle(128 + rnd.Next(-90, 90), 230 + rnd.Next(-40, 60), 30 + rnd.Next(0, 20), White);
            Save(tree, "Props/Prop_Tree", SpriteSettings.Make(64, Bottom));

            var post = new ArtCanvas(24, 192);
            post.FillRect(7, 0, 17, 184, White);
            post.FillRect(2, 176, 22, 184, White);
            Save(post, "Props/Prop_Post", SpriteSettings.Make(64, Bottom));
        }

        static Vector2[] Rock(System.Random rnd, float cx, float cy, float r)
        {
            int n = 7;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f, rr = r * (0.7f + (float)rnd.NextDouble() * 0.4f);
                pts[i] = V(cx + Mathf.Cos(a) * rr, Mathf.Max(0, cy + Mathf.Sin(a) * rr * 0.75f));
            }
            return pts;
        }

        // ------------------------------------------------------------------ features (spirits, lanterns, Rahu)
        static void Features()
        {
            // Soft round glow, white (tinted per use).
            var glow = new ArtCanvas(128, 128);
            glow.Glow(64, 64, 63, White, 2.2f);
            Save(glow, "Features/Glow_Soft", SpriteSettings.Make(64, Center, false, default, false, 128, true));

            // Hanging lantern: rope from the pivot (top), white body for tinting, dark caps.
            var lantern = new ArtCanvas(48, 104);
            lantern.Line(24, 104, 24, 64, 2, Black);
            lantern.FillRect(14, 58, 34, 66, Black);
            lantern.Ellipse(24, 38, 16, 22, White);
            for (int i = -1; i <= 1; i++) lantern.Line(24 + i * 8, 18, 24 + i * 8, 58, 1.5f, new Color(0.35f, 0.35f, 0.35f, 1));
            lantern.FillRect(14, 12, 34, 19, Black);
            lantern.Line(24, 12, 24, 2, 2, Black);
            Save(lantern, "Features/Lantern", SpriteSettings.Make(64, Top));

            // Spirit cage: black frame, red-glowing bars, a ring on top.
            var cage = new ArtCanvas(96, 128);
            cage.FillRect(8, 0, 88, 10, Black);
            cage.Polygon(new[] { V(14, 96), V(48, 116), V(82, 96), V(82, 90), V(14, 90) }, Black);
            cage.Circle(48, 120, 7, Black);
            for (int i = 0; i < 6; i++)
            {
                float x = 18 + i * 12;
                cage.Line(x, 10, x, 92, 7, Hex(0x8E1E19));
                cage.Line(x, 10, x, 92, 3.5f, Black);
            }
            cage.FillRect(14, 48, 82, 54, Black);
            Save(cage, "Features/SpiritCage", SpriteSettings.Make(64, Bottom));

            // Light Spirit: a gold wisp with tiny wings.
            var spirit = new ArtCanvas(48, 48);
            spirit.Glow(24, 24, 23, Gold, 2f);
            spirit.Ellipse(15, 28, 7, 4, Warm);
            spirit.Ellipse(33, 28, 7, 4, Warm);
            spirit.Circle(24, 24, 8, Warm);
            spirit.Circle(21, 26, 1.5f, Hex(0x5A3A10));
            spirit.Circle(27, 26, 1.5f, Hex(0x5A3A10));
            Save(spirit, "Features/LightSpirit", SpriteSettings.Make(64, Center, false, default, false, 64, true));

            var star = new ArtCanvas(32, 32);
            star.Glow(16, 16, 15, Warm, 3f);
            star.Polygon(new[] { V(16, 31), V(18.5f, 18.5f), V(31, 16), V(18.5f, 13.5f), V(16, 1), V(13.5f, 13.5f), V(1, 16), V(13.5f, 18.5f) }, White);
            Save(star, "Features/Star", SpriteSettings.Make(64, Center, false, default, false, 32, true));

            // Rahu's eye (the LEFT eye; the right one is flipped): a sharp almond, its inner corner (right end)
            // lower for a menacing slant, with a bright ember rim, an ember-orange iris and blood-red white.
            // Only a 2 px anti-aliased edge. Low PPU: huge and distant in the sky.
            var eye = new ArtCanvas(256, 128);
            Color hotCore = new Color(1f, 0.72f, 0.22f), ember = new Color(0.95f, 0.32f, 0.04f), blood = new Color(0.4f, 0.02f, 0.02f);
            Color rimCol = new Color(1f, 0.55f, 0.1f), veinCol = new Color(0.2f, 0.01f, 0.01f);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 256; x++)
                {
                    float u = (x + 0.5f - 128f) / 120f;                       // -1 outer corner .. 1 inner corner
                    if (Mathf.Abs(u) >= 1f) continue;
                    float yc = 64f - 9f * u;                                  // slant: inner corner lower
                    float half = 40f * (1f - u * u) * (1f - 0.12f * u);
                    if (half < 0.5f) continue;
                    float m = Mathf.Abs(y + 0.5f - yc) / half;                // 0 middle .. 1 lid
                    float a = 1f - Smooth(0.93f, 1.0f, m);                    // crisp, anti-aliased lid
                    if (a <= 0f) continue;
                    float ir = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(128f, yc)) / 36f;
                    Color c = Color.Lerp(hotCore, ember, Smooth(0.2f, 0.75f, ir));
                    c = Color.Lerp(c, blood, Smooth(0.8f, 1.05f, ir));
                    float vein = Mathf.PerlinNoise(x * 0.06f, y * 0.15f);
                    c = Color.Lerp(c, veinCol, Mathf.Clamp01((vein - 0.55f) * 2.5f) * Smooth(0.6f, 1.2f, ir) * 0.8f);
                    float rim = Smooth(0.7f, 0.9f, m);                        // bright burning rim at the lids
                    c = Color.Lerp(c, rimCol, rim * 0.9f);
                    eye.Blend(x, y, new Color(c.r, c.g, c.b, a));
                }
            Save(eye, "Features/Rahu_Eye", SpriteSettings.Make(32, Center, false, default, false, 256, true));

            // Pupil: a narrow black slit, crisp with a 2 px soft edge.
            var pupil = new ArtCanvas(40, 112);
            for (int y = 0; y < 112; y++)
                for (int x = 0; x < 40; x++)
                {
                    float nx = (x + 0.5f - 20f) / 7f, ny = (y + 0.5f - 56f) / 48f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = 1f - Smooth(0.82f, 1.0f, d);
                    if (a > 0f) pupil.Blend(x, y, new Color(0.03f, 0f, 0f, a));
                }
            Save(pupil, "Features/Rahu_Pupil", SpriteSettings.Make(32, Center, false, default, false, 128, true));

            // Tight outer glow around each eye (additive): falls off fast.
            var eyeGlow = new ArtCanvas(256, 160);
            for (int y = 0; y < 160; y++)
                for (int x = 0; x < 256; x++)
                {
                    float nx = (x + 0.5f - 128f) / 128f, ny = (y + 0.5f - 80f) / 80f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d < 1f) eyeGlow.Blend(x, y, new Color(1f, 1f, 1f, Mathf.Pow(1f - d, 2.8f)));
                }
            Save(eyeGlow, "Features/Rahu_EyeGlow", SpriteSettings.Make(32, Center, false, default, false, 256, true));

            // Storm-cloud mass behind the eyes: dark billows with soft edges, faint ember underglow at the centre.
            var storm = new ArtCanvas(512, 256);
            var srnd = new System.Random(71);
            var blobs = new Vector3[34];
            for (int i = 0; i < blobs.Length; i++)
            {
                float bx = 256f + (float)(srnd.NextDouble() * 2 - 1) * 190f;
                float by = 128f + (float)(srnd.NextDouble() * 2 - 1) * 55f * (1f - Mathf.Abs(bx - 256f) / 300f);
                blobs[i] = new Vector3(bx, by, 34f + (float)srnd.NextDouble() * 34f);
            }
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 512; x++)
                {
                    float dens = 0f, lit = 0f;
                    for (int i = 0; i < blobs.Length; i++)
                    {
                        float dx = x - blobs[i].x, dy = y - blobs[i].y, r = blobs[i].z;
                        float g = Mathf.Exp(-(dx * dx + dy * dy) / (r * r));
                        dens += g;
                        lit += g * Mathf.Clamp01(dy / r);                     // upper sides catch faint light
                    }
                    float edgeFade = 1f - Smooth(0.75f, 1f, Mathf.Max(Mathf.Abs(x - 256f) / 256f, Mathf.Abs(y - 128f) / 128f));
                    float a = Smooth(0.25f, 0.9f, dens) * edgeFade;
                    if (a <= 0.003f) continue;
                    Color c = Color.Lerp(new Color(0.07f, 0.06f, 0.08f), new Color(0.2f, 0.19f, 0.23f), Mathf.Clamp01(lit / Mathf.Max(0.001f, dens)) * 0.8f);
                    float core = 1f - Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(256f, 128f)) / 170f);
                    c = Color.Lerp(c, new Color(0.24f, 0.05f, 0.03f), core * core * 0.6f);
                    storm.Blend(x, y, new Color(c.r, c.g, c.b, a));
                }
            Save(storm, "Features/Rahu_StormCloud", SpriteSettings.Make(32, Center, false, default, false, 512, true));

            // Cloud wisps drifting in front of the eyes: soft streaks, tileable sideways (16 x 4 units).
            var wisps = new ArtCanvas(1024, 256) { WrapX = true };
            float[] bandY = { 70, 120, 170, 205 }, bandT = { 22, 16, 26, 14 };
            int[] k1 = { 2, 3, 1, 4 }, k2 = { 5, 7, 4, 9 };
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 1024; x++)
                {
                    float t = x / 1024f * Mathf.PI * 2f, a = 0f;
                    for (int b = 0; b < bandY.Length; b++)
                    {
                        float wave = bandY[b] + 10f * Mathf.Sin(k1[b] * t + b);
                        float dy = (y - wave) / bandT[b];
                        float along = Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(k1[b] * t + b * 2f) + 0.3f * Mathf.Sin(k2[b] * t));
                        a += Mathf.Exp(-dy * dy) * along;
                    }
                    if (a > 0.01f) wisps.Blend(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a) * 0.8f));
                }
            Save(wisps, "Background/BG_Wisps", SpriteSettings.Make(64, Center, true, default, true, 1024, true));

            // Closed temple gate (end of the built part of a level) and a small plaque for hint text.
            var gate = new ArtCanvas(384, 448);
            Color goldLine = new Color(Gold.r, Gold.g, Gold.b, 0.9f);
            gate.FillRect(0, 0, 384, 24, Black);                       // steps
            gate.FillRect(16, 24, 368, 40, Black);
            gate.FillRect(28, 40, 92, 330, Black);                     // pillars
            gate.FillRect(292, 40, 356, 330, Black);
            gate.FillRect(10, 330, 374, 362, Black);                   // lintel
            var top = new Vector2[22];                                  // small shikhara over the gate
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f, half = 120f * (1f - t * t * 0.9f);
                top[i] = V(192 - half, 362 + t * 78);
                top[21 - i] = V(192 + half, 362 + t * 78);
            }
            gate.Polygon(top, Black);
            gate.Circle(192, 444, 6, Black);
            gate.FillRect(92, 40, 292, 300, StoneLine);                // closed doors
            gate.Polygon(new[] { V(92, 300), V(192, 330), V(292, 300) }, StoneLine);
            gate.Line(192, 40, 192, 326, 3, Black);
            for (int y = 70; y < 290; y += 44)
                for (int x = 112; x < 290; x += 40) gate.Circle(x + (x > 192 ? 4 : 0), y, 3.5f, goldLine);   // studs
            gate.Line(28, 330, 356, 330, 2, goldLine);
            gate.Line(28, 362, 356, 362, 2, goldLine);
            gate.Line(60, 60, 60, 310, 2, new Color(Gold.r, Gold.g, Gold.b, 0.5f));
            gate.Line(324, 60, 324, 310, 2, new Color(Gold.r, Gold.g, Gold.b, 0.5f));
            Save(gate, "Props/Prop_TempleGate", SpriteSettings.Make(64, Bottom));

            var plaque = new ArtCanvas(288, 80);
            plaque.FillRect(4, 4, 284, 76, Hex(0x1A1410));
            plaque.FillRect(4, 4, 284, 8, goldLine); plaque.FillRect(4, 72, 284, 76, goldLine);
            plaque.FillRect(4, 4, 8, 76, goldLine); plaque.FillRect(280, 4, 284, 76, goldLine);
            Save(plaque, "Props/Sign_Plaque", SpriteSettings.Make(64, Center, false, default, false, 512, true));

            // Diya: a clay lamp (light clay, tinted by the Diya from grey to warm orange) on a small stone stand.
            var lamp = new ArtCanvas(128, 80);
            var bowl = new List<Vector2>();
            for (int i = 0; i <= 16; i++)                                  // underside arc, left rim to spout base
            {
                float a = Mathf.PI + i / 16f * Mathf.PI * 0.85f;
                bowl.Add(V(60 + Mathf.Cos(a) * 50, 50 + Mathf.Sin(a) * 32));
            }
            bowl.Add(V(124, 58));                                          // spout tip
            bowl.Add(V(100, 54));
            bowl.Add(V(60, 52));
            bowl.Add(V(10, 54));
            lamp.Polygon(bowl.ToArray(), new Color(0.93f, 0.9f, 0.86f));
            lamp.FillRect(46, 10, 76, 20, new Color(0.8f, 0.77f, 0.73f));  // foot
            lamp.Ellipse(58, 50, 44, 7, new Color(0.32f, 0.27f, 0.22f));   // oil
            lamp.Ellipse(58, 51, 44, 3, new Color(0.45f, 0.38f, 0.3f));
            for (int i = 0; i < 7; i++) lamp.Circle(26 + i * 11, 34 - Mathf.Abs(i - 3) * 2.2f, 2.2f, new Color(0.6f, 0.56f, 0.52f)); // painted dots
            lamp.Line(14, 40, 104, 40, 1.6f, new Color(0.7f, 0.66f, 0.62f));
            lamp.Line(110, 56, 124, 58, 3f, new Color(0.25f, 0.2f, 0.16f)); // wick
            Save(lamp, "World/Diya_Clay", SpriteSettings.Make(64, Center));

            var stand = new ArtCanvas(112, 80);
            Color st = Hex(0x1B1B22);
            stand.FillRect(0, 0, 112, 10, st);
            stand.FillRect(12, 10, 100, 20, st);
            stand.FillRect(30, 20, 82, 66, st);
            stand.FillRect(8, 66, 104, 78, st);
            stand.FillRect(30, 40, 82, 43, StoneLine);
            stand.FillRect(8, 66, 104, 68, StoneLine);
            for (int i = 0; i < 3; i++) stand.Circle(42 + i * 14, 54, 3f, StoneLine);
            Save(stand, "World/Diya_Stand", SpriteSettings.Make(64, Bottom));

            // Rahu's hand: rises from the void, reaching right. Red glow in the creases.
            var hand = new ArtCanvas(512, 512);
            hand.Line(150, 0, 210, 210, 120, Black);               // wrist / arm
            hand.Ellipse(240, 250, 110, 95, Black);                 // palm
            Finger(hand, 300, 320, new[] { V(370, 410), V(440, 440), V(490, 410) });
            Finger(hand, 320, 280, new[] { V(400, 340), V(470, 350), V(505, 315) });
            Finger(hand, 320, 230, new[] { V(400, 260), V(465, 250), V(495, 210) });
            Finger(hand, 300, 180, new[] { V(370, 170), V(425, 150), V(450, 112) });
            Finger(hand, 180, 300, new[] { V(150, 380), V(170, 440), V(215, 470) });     // thumb
            Color crease = new Color(0.9f, 0.2f, 0.16f, 0.85f);
            hand.Line(190, 220, 300, 270, 4, crease);
            hand.Line(200, 180, 290, 210, 3, crease);
            hand.Line(230, 300, 260, 200, 3, crease);
            Save(hand, "Features/Rahu_Hand", SpriteSettings.Make(48, Center));

            // Darkness behind the hand: opaque on the left, clear on the right.
            var dark = new ArtCanvas(128, 16);
            for (int x = 0; x < 128; x++)
            {
                float a = Mathf.Clamp01(1.15f - x / 127f * 1.15f);
                for (int y = 0; y < 16; y++) dark.Blend(x, y, new Color(0, 0, 0, a * a * (3 - 2 * a)));
            }
            Save(dark, "Features/Rahu_Darkness", SpriteSettings.Make(16, new Vector2(1f, 0.5f), true, default, false, 128, true));
        }

        static void Finger(ArtCanvas c, float x, float y, Vector2[] joints)
        {
            float w = 46;
            Vector2 prev = V(x, y);
            for (int i = 0; i < joints.Length; i++)
            {
                c.Line(prev.x, prev.y, joints[i].x, joints[i].y, w, Black);
                c.Circle(joints[i].x, joints[i].y, w * 0.5f, Black);
                prev = joints[i];
                w *= 0.72f;
            }
            Vector2 dir = (joints[joints.Length - 1] - joints[joints.Length - 2]).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x);
            Vector2 tip = prev + dir * 26f;
            c.Polygon(new[] { prev + n * w * 0.6f, tip, prev - n * w * 0.6f }, Black); // claw
        }

        // ------------------------------------------------------------------ enemies
        static void Enemies()
        {
            var slime = new ArtCanvas(80, 64);
            slime.Polygon(new[] { V(4, 0), V(76, 0), V(74, 18), V(64, 40), V(48, 54), V(32, 54), V(16, 40), V(6, 18) }, Black);
            slime.Ellipse(40, 30, 30, 24, Black);
            for (int i = 0; i < 5; i++) slime.Circle(12 + i * 14, 2, 5, Black);
            Save(slime, "Enemies/Slime", SpriteSettings.Make(64, Bottom));

            var bat = new ArtCanvas(128, 64);
            bat.Ellipse(64, 32, 16, 20, Black);
            bat.Polygon(new[] { V(52, 40), V(30, 56), V(4, 50), V(16, 36), V(8, 24), V(28, 26), V(52, 22) }, Black);
            bat.Polygon(new[] { V(76, 40), V(98, 56), V(124, 50), V(112, 36), V(120, 24), V(100, 26), V(76, 22) }, Black);
            bat.Polygon(new[] { V(54, 46), V(58, 60), V(62, 48) }, Black);
            bat.Polygon(new[] { V(74, 46), V(70, 60), V(66, 48) }, Black);
            Save(bat, "Enemies/Bat", SpriteSettings.Make(64, Center));

            var spitter = new ArtCanvas(80, 120);
            spitter.Line(40, 0, 40, 60, 14, Black);
            spitter.Polygon(new[] { V(10, 0), V(70, 0), V(56, 10), V(24, 10) }, Black);
            spitter.Ellipse(40, 80, 30, 32, Black);
            spitter.Polygon(new[] { V(58, 92), V(80, 86), V(80, 70), V(60, 72) }, Black); // mouth snout
            spitter.Ellipse(70, 78, 5, 6, Hex(0x4A0D0A));
            for (int i = 0; i < 5; i++) spitter.Polygon(new[] { V(18 + i * 10, 104), V(22 + i * 10, 120), V(26 + i * 10, 104) }, Black);
            Save(spitter, "Enemies/Spitter", SpriteSettings.Make(64, Bottom));

            var brute = new ArtCanvas(160, 160);
            brute.Ellipse(78, 74, 62, 58, Black);
            brute.Ellipse(104, 108, 36, 30, Black);                  // head, facing right
            brute.Polygon(new[] { V(92, 128), V(78, 158), V(104, 134) }, Black);   // horns
            brute.Polygon(new[] { V(118, 132), V(132, 158), V(126, 128) }, Black);
            brute.FillRect(36, 0, 60, 30, Black);
            brute.FillRect(96, 0, 120, 30, Black);
            brute.Line(126, 70, 154, 40, 20, Black);                 // fist
            brute.Circle(154, 36, 14, Black);
            for (int i = 0; i < 4; i++) brute.Polygon(new[] { V(30 + i * 16, 120 - i * 3), V(26 + i * 16, 146 - i * 4), V(42 + i * 16, 122 - i * 3) }, Black); // back spikes
            Save(brute, "Enemies/Brute", SpriteSettings.Make(64, Bottom));

            var eyeDot = new ArtCanvas(24, 24);
            eyeDot.Glow(12, 12, 11.5f, new Color(1f, 0.25f, 0.2f, 0.8f), 1.6f);
            eyeDot.Circle(12, 12, 4, Hex(0xFF5A4A));
            Save(eyeDot, "Enemies/Eye_Red", SpriteSettings.Make(64, Center, false, default, false, 32, true));

            var orb = new ArtCanvas(48, 48);
            orb.Glow(24, 24, 23, new Color(0.9f, 0.2f, 0.16f, 0.8f), 1.5f);
            orb.Circle(24, 24, 13, Black);
            orb.Circle(20, 28, 3, Hex(0x5A1410));
            Save(orb, "Enemies/SpitOrb", SpriteSettings.Make(64, Center, false, default, false, 64, true));
        }

        // ------------------------------------------------------------------ traps
        static void Traps()
        {
            var spike = new ArtCanvas(64, 38) { WrapX = true };
            for (int i = 0; i < 2; i++)
            {
                float x = 16 + i * 32;
                spike.Polygon(new[] { V(x - 15, 0), V(x, 38), V(x + 15, 0) }, Black);
                spike.Polygon(new[] { V(x - 5, 25), V(x, 38), V(x + 5, 25) }, Red);
            }
            spike.FillRect(0, 0, 64, 4, Black);
            Save(spike, "Traps/Spikes", SpriteSettings.Make(64, Bottom, true, default, true, 64));

            var saw = new ArtCanvas(128, 128);
            var teeth = new Vector2[48];
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f, r = (i % 2 == 0) ? 63 : 52;
                teeth[i] = V(64 + Mathf.Cos(a) * r, 64 + Mathf.Sin(a) * r);
            }
            saw.Polygon(teeth, Red);
            saw.Circle(64, 64, 54, Black);
            saw.Circle(64, 64, 10, Hex(0x3A0E0C));
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; saw.Line(64 + Mathf.Cos(a) * 18, 64 + Mathf.Sin(a) * 18, 64 + Mathf.Cos(a) * 42, 64 + Mathf.Sin(a) * 42, 5, Hex(0x2A0A08)); }
            Save(saw, "Traps/Saw", SpriteSettings.Make(64, Center));

            var rail = new ArtCanvas(64, 16) { WrapX = true };
            rail.FillRect(0, 6, 64, 10, Black);
            rail.Circle(32, 8, 4, Hex(0x5A1410));
            Save(rail, "Traps/Rail", SpriteSettings.Make(64, Center, true, default, true, 64));

            var crusher = new ArtCanvas(128, 128);
            crusher.FillRect(4, 10, 124, 128, Black);
            crusher.FillRect(4, 64, 124, 67, StoneLine);
            crusher.FillRect(62, 67, 65, 128, StoneLine);
            for (int x = 6; x < 124; x += 12) crusher.Polygon(new[] { V(x, 10), V(x + 6, 0), V(x + 12, 10) }, Black);
            Save(crusher, "Traps/Crusher", SpriteSettings.Make(64, Center));

            var crushGlow = new ArtCanvas(128, 32);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 128; x++)
                {
                    float edge = Mathf.Min(1f, Mathf.Min(x, 127 - x) / 16f);
                    crushGlow.Blend(x, y, new Color(Red.r, Red.g, Red.b, Mathf.Pow(y / 31f, 1.5f) * edge));
                }
            Save(crushGlow, "Traps/Crusher_Glow", SpriteSettings.Make(64, Top, false, default, false, 128, true));

            var statue = new ArtCanvas(64, 96);
            statue.FillRect(4, 0, 60, 84, Black);
            statue.Polygon(new[] { V(0, 84), V(32, 96), V(64, 84) }, Black);
            statue.FillRect(40, 36, 64, 50, Hex(0x2A0A08)); // muzzle slot, facing right
            statue.FillRect(10, 60, 30, 64, StoneLine);
            Save(statue, "Traps/DartShooter", SpriteSettings.Make(64, Center));

            var dart = new ArtCanvas(40, 10);
            dart.Polygon(new[] { V(0, 2), V(30, 3), V(40, 5), V(30, 7), V(0, 8) }, Black);
            dart.Polygon(new[] { V(30, 3), V(40, 5), V(30, 7) }, Red);
            Save(dart, "Traps/Dart", SpriteSettings.Make(64, Center));

            var slab = new ArtCanvas(128, 32);
            slab.Polygon(new[] { V(2, 32), V(126, 32), V(124, 8), V(104, 2), V(70, 6), V(30, 0), V(6, 6) }, Black);
            slab.FillRect(0, 29, 128, 32, StoneLine);
            Save(slab, "Traps/Platform_Slab", SpriteSettings.Make(64, Top, true, new Vector4(20, 0, 20, 0)));

            var plank = new ArtCanvas(64, 24);
            plank.FillRect(2, 4, 62, 24, Black);
            plank.FillRect(2, 21, 62, 24, Hex(0x2A1C12));
            plank.Line(2, 4, 10, 0, 3, Black);
            plank.Line(62, 4, 54, 0, 3, Black);
            Save(plank, "Traps/Bridge_Plank", SpriteSettings.Make(64, Top));

            var rnd = new System.Random(5);
            var wall = new ArtCanvas(64, 192);
            wall.FillRect(0, 0, 64, 192, Black);
            for (int y = 0; y < 192; y += 32) wall.FillRect(0, y, 64, y + 2, StoneLine);
            Vector2 p = V(30, 4);
            for (int i = 0; i < 10; i++)
            {
                Vector2 q = V(Mathf.Clamp(p.x + rnd.Next(-14, 14), 6, 58), p.y + 18);
                wall.Line(p.x, p.y, q.x, q.y, 5, new Color(Gold.r, Gold.g, Gold.b, 0.35f));
                wall.Line(p.x, p.y, q.x, q.y, 2, Gold);
                if (i % 3 == 1) wall.Line(q.x, q.y, q.x + rnd.Next(-16, 16), q.y + rnd.Next(4, 12), 1.5f, Gold);
                p = q;
            }
            Save(wall, "Traps/CrackedWall", SpriteSettings.Make(64, Bottom));

            // Swinging log: 3 x 0.75 units, dark bark with rope wraps and pale cut ends with rings.
            var log = new ArtCanvas(192, 48);
            var lrnd = new System.Random(17);
            log.FillRect(10, 6, 182, 42, Hex(0x15110E));
            log.Ellipse(10, 24, 9, 18, Hex(0x15110E));
            log.Ellipse(182, 24, 9, 18, Hex(0x4A3A2A));
            log.Ellipse(182, 24, 6, 13, Hex(0x5E4A35));
            log.Ellipse(182, 24, 3, 7, Hex(0x4A3A2A));
            for (int i = 0; i < 26; i++)
            {
                float y = 9 + (float)lrnd.NextDouble() * 30f, x = 14 + (float)lrnd.NextDouble() * 150f;
                log.Line(x, y, x + 10 + (float)lrnd.NextDouble() * 18f, y + (float)(lrnd.NextDouble() - 0.5) * 2f, 1.4f, Hex(0x241C15));
            }
            log.FillRect(10, 38, 182, 42, Hex(0x241C15)); // top edge catches a little light
            // Two iron bands where the chains hold the log (x 38 and 154 = +-0.9 units), riveted.
            Color iron = Hex(0x2B2D33), ironLit = Hex(0x5A5E68), ironDark = Hex(0x111216);
            foreach (float rx in new[] { 38f, 154f })
            {
                log.FillRect(rx - 6, 3, rx + 6, 45, iron);
                log.FillRect(rx - 6, 3, rx - 4, 45, ironDark);
                log.FillRect(rx + 4, 3, rx + 6, 45, ironDark);
                log.FillRect(rx - 3, 8, rx - 1, 42, ironLit); // a vertical highlight sells the metal
                foreach (float ry in new[] { 10f, 24f, 38f }) { log.Circle(rx + 1.5f, ry, 1.6f, ironLit); log.Circle(rx + 1.5f, ry - 0.6f, 0.9f, ironDark); }
            }
            Save(log, "Traps/Log", SpriteSettings.Make(64, Center));

            var beam = new ArtCanvas(448, 40);
            beam.FillRect(0, 8, 448, 32, Black);
            beam.FillRect(0, 28, 448, 32, StoneLine);
            for (int x = 30; x < 448; x += 70) beam.Line(x, 10, x + 18, 30, 2, Hex(0x1A1A21));
            Save(beam, "Traps/Log_Beam", SpriteSettings.Make(64, Center));

            // Iron spike, pointing up, pivot at the middle of its base. The body is 14 px wide x 28 px long
            // (0.22 x 0.44 units: the level builder's hitbox uses the same numbers). The tip glows red (#E5332A).
            var logSpike = new ArtCanvas(24, 32);
            Color hot = Hex(0xE5332A);
            logSpike.Polygon(new[] { V(5f, 0f), V(19f, 0f), V(12f, 28f) }, iron);
            logSpike.Polygon(new[] { V(12f, 0f), V(19f, 0f), V(12f, 28f) }, ironDark);   // shaded side
            logSpike.Line(10f, 1f, 12f, 26f, 1.2f, ironLit);                             // lit edge
            Save(logSpike, "Traps/Log_Spike", SpriteSettings.Make(64, new Vector2(0.5f, 0f)));

            // The red-hot tip, drawn over the spike with the always-in-colour material (danger stays red even
            // before the colour returns). Same canvas and pivot as Log_Spike.
            var spikeTip = new ArtCanvas(24, 32);
            for (int i = 0; i < 3; i++) spikeTip.Circle(12f, 24f, 7.5f - i * 2f, new Color(hot.r, hot.g, hot.b, 0.1f + i * 0.08f)); // soft glow
            spikeTip.Polygon(new[] { V(8.6f, 16f), V(15.4f, 16f), V(12f, 28f) }, hot);
            spikeTip.Polygon(new[] { V(10.6f, 22f), V(13.4f, 22f), V(12f, 28f) }, Hex(0xFF8A5C)); // hottest at the point
            for (int x = 0; x < 24; x++) for (int y = 16; y < 19; y++) { Color c = spikeTip.Get(x, y); if (c.a > 0f) spikeTip.Tint(x, y, Hex(0x5A1712), (19 - y) / 3f * 0.7f); } // fades into the iron
            Save(spikeTip, "Traps/Log_SpikeTip", SpriteSettings.Make(64, new Vector2(0.5f, 0f)));

            // Heavy iron chain, one tile = a face-on link and an edge-on link (16 x 32 px = 0.25 x 0.5 units).
            // Tiled vertically by the prefab (pivot at the top), so the links never stretch.
            var chain = new ArtCanvas(16, 32);
            chain.FillRect(6, 0, 10, 19, ironDark);          // edge-on link
            chain.FillRect(7, 1, 9, 18, ironLit);
            for (int a = 0; a < 48; a++)                      // face-on link: an oval ring
            {
                float t0 = a / 48f * Mathf.PI * 2f, t1 = (a + 1) / 48f * Mathf.PI * 2f;
                chain.Line(8f + Mathf.Cos(t0) * 5.2f, 24f + Mathf.Sin(t0) * 7.2f, 8f + Mathf.Cos(t1) * 5.2f, 24f + Mathf.Sin(t1) * 7.2f, 2.6f, iron);
            }
            for (int a = 4; a < 20; a++)                      // highlight on the upper-left of the ring
            {
                float t0 = a / 48f * Mathf.PI * 2f + 1.2f, t1 = (a + 1) / 48f * Mathf.PI * 2f + 1.2f;
                chain.Line(8f + Mathf.Cos(t0) * 5.2f, 24f + Mathf.Sin(t0) * 7.2f, 8f + Mathf.Cos(t1) * 5.2f, 24f + Mathf.Sin(t1) * 7.2f, 1f, ironLit);
            }
            Save(chain, "Traps/Chain", SpriteSettings.Make(64, Top, true));

            var shadowTex = new ArtCanvas(128, 24);
            for (int y = 0; y < 24; y++) for (int x = 0; x < 128; x++)
                {
                    float nx = (x + 0.5f - 64f) / 64f, ny = (y + 0.5f - 12f) / 12f;
                    float d = nx * nx + ny * ny;
                    if (d < 1f) shadowTex.Blend(x, y, new Color(0f, 0f, 0f, Mathf.Pow(1f - d, 1.5f)));
                }
            Save(shadowTex, "Traps/Log_Shadow", SpriteSettings.Make(64, Center, false, default, false, 128, true));

            // Cracks that spread over a falling platform while it shakes (same size and 9-slice as the slab).
            var cracks = new ArtCanvas(128, 32);
            var crnd = new System.Random(23);
            for (int k = 0; k < 6; k++)
            {
                Vector2 c0 = V(10 + k * 21 + crnd.Next(-4, 4), 30);
                for (int s = 0; s < 4; s++)
                {
                    Vector2 c1 = V(c0.x + crnd.Next(-7, 7), c0.y - 5 - crnd.Next(0, 4));
                    cracks.Line(c0.x, c0.y, c1.x, c1.y, 1.6f, new Color(0.85f, 0.8f, 0.72f, 0.85f));
                    c0 = c1;
                }
            }
            Save(cracks, "Traps/Platform_Cracks", SpriteSettings.Make(64, Top, true, new Vector4(20, 0, 20, 0)));
        }

        // ------------------------------------------------------------------ VFX textures
        static void Vfx()
        {
            var smoke = new ArtCanvas(64, 64);
            var rnd = new System.Random(9);
            for (int i = 0; i < 6; i++) smoke.Glow(22 + rnd.Next(0, 20), 22 + rnd.Next(0, 20), 18 + rnd.Next(0, 10), new Color(1, 1, 1, 0.55f), 1.4f);
            Save(smoke, "VFX/VFX_Smoke", SpriteSettings.Make(64, Center, false, default, false, 64, true));

            var slash = new ArtCanvas(128, 64);
            for (int i = 0; i < 60; i++)
            {
                float t = i / 59f, a = Mathf.Lerp(-1.1f, 1.1f, t), r = 52;
                float w = Mathf.Sin(t * Mathf.PI) * 10f + 1f;
                slash.Circle(40 + Mathf.Cos(a) * r, 32 + Mathf.Sin(a) * r * 0.55f, w * 0.5f, new Color(1, 0.95f, 0.8f, 0.6f));
            }
            Save(slash, "VFX/VFX_Slash", SpriteSettings.Make(64, Center, false, default, false, 128, true));

            var spark = new ArtCanvas(32, 8);
            spark.Line(2, 4, 30, 4, 4, White);
            Save(spark, "VFX/VFX_Spark", SpriteSettings.Make(64, Center, false, default, false, 32, true));

            // Leaf silhouette (tinted per particle).
            var leaf = new ArtCanvas(32, 16);
            leaf.Polygon(new[] { V(1, 8), V(8, 13), V(18, 15), V(28, 11), V(31, 8), V(28, 5), V(18, 1), V(8, 3) }, White);
            leaf.Line(2, 8, 29, 8, 1, new Color(0.7f, 0.7f, 0.7f, 1f));
            Save(leaf, "VFX/VFX_Leaf", SpriteSettings.Make(64, Center, false, default, false, 32, true));

            // Stone / bark chip (debris).
            var chip = new ArtCanvas(16, 16);
            chip.Polygon(new[] { V(2, 4), V(7, 1), V(14, 5), V(13, 12), V(6, 15), V(1, 10) }, White);
            Save(chip, "VFX/VFX_Chip", SpriteSettings.Make(64, Center, false, default, false, 16, true));

            // Plain white square (screen flash).
            var white = new ArtCanvas(4, 4);
            white.FillRect(0, 0, 4, 4, White);
            Save(white, "VFX/VFX_White", SpriteSettings.Make(4, Center, true, default, false, 4, true));

            // Light shard (death burst): a thin bright diamond.
            var shard = new ArtCanvas(16, 32);
            shard.Polygon(new[] { V(8, 31), V(14, 16), V(8, 1), V(2, 16) }, White);
            Save(shard, "VFX/VFX_Shard", SpriteSettings.Make(64, Center, false, default, false, 32, true));

            // Light shaft: a soft vertical beam, brightest at the top, fading at the sides and bottom.
            var shaft = new ArtCanvas(64, 256);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 64; x++)
                {
                    float side = 1f - Mathf.Abs((x + 0.5f - 32f) / 32f);
                    float a = Smooth(0f, 0.8f, side) * Mathf.Pow(y / 255f, 0.8f);
                    shaft.Blend(x, y, new Color(1f, 1f, 1f, a));
                }
            Save(shaft, "Features/LightShaft", SpriteSettings.Make(64, Top, false, default, false, 256, true));
        }

        // ------------------------------------------------------------------ helpers
        static void Save(ArtCanvas c, string name, SpriteSettings s)
        {
            if (s.Repeat && !name.StartsWith("Terrain/")) s.ClampV = true; // only the terrain fill tiles vertically
            c.Save(Root + name + ".png", s);
        }
        static Vector2 V(float x, float y) => new Vector2(x, y);
        /// <summary>Shader-style smoothstep: 0 below e0, 1 above e1 (Mathf.SmoothStep is an interpolation, not this).</summary>
        static float Smooth(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
