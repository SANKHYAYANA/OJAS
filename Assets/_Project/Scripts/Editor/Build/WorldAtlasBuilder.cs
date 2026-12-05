using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Packs the world sprites into sprite atlases so neighbouring sprites share one texture and batch together
    /// (CLAUDE.md: draw calls under 100). Three atlases, each one 1024 ASTC 6x6 page on Android:
    ///  - Atlas_Enemies: shadow creatures and the spit orb.
    ///  - Atlas_World: traps, props, Diyas, features, collectibles and terrain pieces.
    ///  - Atlas_Rahu: the large Rahu chase sprites (hand, eye, storm cloud), kept apart so they don't crowd the world page.
    /// Skipped on purpose: sprites that tile or scroll by texture wrap (Repeat), backgrounds (own 2048 textures),
    /// particle textures (used by materials, not sprites), and sprites already in another atlas.
    /// Safe to run again.
    /// </summary>
    public static class WorldAtlasBuilder
    {
        const string AtlasDir = "Assets/_Project/Art/Atlases/";
        const string Gen = "Assets/_Project/Art/Sprites/Generated/";

        [MenuItem("OJAS/Build/World Atlases")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogError("[WorldAtlasBuilder] Stop Play mode first."); return; }

            HashSet<string> taken = SpritesInOtherAtlases(new[] { "Atlas_Enemies", "Atlas_World", "Atlas_Rahu" });
            var enemies = Collect(new[] { Gen + "Enemies" }, taken, null, false);
            var rahu = Collect(new[] { Gen + "Features" }, taken, "Rahu_", false);
            var world = Collect(new[]
            {
                Gen + "Traps", Gen + "Props", Gen + "World", Gen + "Features", Gen + "Terrain",
                "Assets/_Project/Art/Sprites/Collectibles", "Assets/_Project/Art/Sprites/World",
            }, taken, "Rahu_", true);

            // Sources are compressed once, in the atlas. A texture that a material also samples directly
            // (e.g. Glow_Soft in VFX_GlowAdd) ships on its own too, so it keeps its own compression.
            HashSet<string> usedByMaterials = TexturesUsedByMaterials();
            int uncompressed = 0;
            uncompressed += UncompressSources(enemies, usedByMaterials);
            uncompressed += UncompressSources(world, usedByMaterials);
            uncompressed += UncompressSources(rahu, usedByMaterials);
            if (uncompressed > 0) Debug.Log($"[WorldAtlasBuilder] {uncompressed} atlas source textures set to uncompressed (compressed once, in the atlas).");

            int a = Make("Atlas_Enemies", enemies);
            int b = Make("Atlas_World", world);
            int c = Make("Atlas_Rahu", rahu);
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            AssetDatabase.SaveAssets();
            Debug.Log($"[WorldAtlasBuilder] Atlases built: Atlas_Enemies {a} sprites, Atlas_World {b}, Atlas_Rahu {c}.");
        }

        // Sprites already packed by an atlas this builder doesn't own (Player, UI, HUD, Level 2 traps).
        static HashSet<string> SpritesInOtherAtlases(string[] own)
        {
            var set = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:SpriteAtlas"))
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AssetDatabase.GUIDToAssetPath(guid));
                if (atlas == null || System.Array.IndexOf(own, atlas.name) >= 0) continue;
                foreach (Object p in atlas.GetPackables()) set.Add(AssetDatabase.GetAssetPath(p));
            }
            return set;
        }

        // prefix: with exclude=false keep only names starting with it; with exclude=true drop them.
        static List<Object> Collect(string[] folders, HashSet<string> taken, string prefix, bool exclude)
        {
            var list = new List<Object>();
            var seen = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", folders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!seen.Add(path) || taken.Contains(path)) continue;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null || imp.textureType != TextureImporterType.Sprite) continue;
                if (imp.wrapMode == TextureWrapMode.Repeat) continue; // tiles/scrolls by UV: must keep its own texture
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (prefix != null && name.StartsWith(prefix) == exclude) continue;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) list.Add(sprite);
            }
            return list;
        }

        static HashSet<string> TexturesUsedByMaterials()
        {
            var set = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project" }))
                foreach (string dep in AssetDatabase.GetDependencies(AssetDatabase.GUIDToAssetPath(guid), false))
                    if (dep.EndsWith(".png")) set.Add(dep);
            return set;
        }

        static int UncompressSources(List<Object> sprites, HashSet<string> usedByMaterials)
        {
            int n = 0;
            foreach (Object s in sprites)
            {
                string path = AssetDatabase.GetAssetPath(s);
                if (usedByMaterials.Contains(path)) continue;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                var android = imp.GetPlatformTextureSettings("Android");
                if (imp.textureCompression == TextureImporterCompression.Uncompressed && !android.overridden) continue;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                if (android.overridden) { android.overridden = false; imp.SetPlatformTextureSettings(android); } // the atlas is ASTC on Android
                imp.SaveAndReimport();
                n++;
            }
            return n;
        }

        static int Make(string name, List<Object> sprites)
        {
            string path = AtlasDir + name + ".spriteatlas";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null) { atlas = new SpriteAtlas(); AssetDatabase.CreateAsset(atlas, path); }
            atlas.Remove(atlas.GetPackables());
            atlas.Add(sprites.ToArray());
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { generateMipMaps = false, readable = false, sRGB = true, filterMode = FilterMode.Bilinear });
            var def = atlas.GetPlatformSettings("DefaultTexturePlatform");
            def.maxTextureSize = 1024;
            atlas.SetPlatformSettings(def);
            var android = atlas.GetPlatformSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            atlas.SetPlatformSettings(android);
            atlas.SetIncludeInBuild(true);
            EditorUtility.SetDirty(atlas);
            return sprites.Count;
        }
    }
}
