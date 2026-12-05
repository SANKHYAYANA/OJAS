using Ojas.Player;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Gives the Ojas prefab the knight-cube look (Docs/Reference/Ojas_Knight_Reference.png): one body sprite, a swappable
    /// eye overlay (5 expressions), an additive glow on the sun emblem, and a Facing root for the turn-around.
    /// Old golden-cube sprites stay in the project (Art/Sprites/Player) but are no longer used.
    /// Safe to run again. Also called from OJAS/Build/Prefabs.
    /// </summary>
    public static class OjasKnightSetup
    {
        public const string KnightDir = "Assets/_Project/Art/Sprites/Player/Knight/";
        const string AtlasPath = "Assets/_Project/Art/Atlases/Atlas_Player.spriteatlas";
        const string PrefabPath = OjasPrefabFactory.Prefabs + "Player/Ojas.prefab";
        const int PixelsPerUnit = 128; // the 192 px canvas = 1.5 units; the cube body is 128 px = 1 unit
        static readonly string[] Expressions = { "Idle", "Happy", "Angry", "Sad", "Alert" };
        static readonly Vector3 EmblemCentre = new Vector3(-0.244f, -0.145f, 0f); // measured from the reference

        [MenuItem("OJAS/Build/Knight Player")]
        public static void Run()
        {
            if (Application.isPlaying) { Debug.LogError("[OjasKnightSetup] Stop Play mode first."); return; }
            ImportSprites();
            MakeAtlas();
            OjasPrefabFactory.UpgradeOjas(); // components, ember trail, then UpgradePrefab()
            AssetDatabase.SaveAssets();
            Debug.Log("[OjasKnightSetup] Ojas now uses the knight-cube sprites.");
        }

        static Sprite Load(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(KnightDir + file + ".png");

        static void ImportSprites()
        {
            foreach (string f in AllFiles())
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(KnightDir + f + ".png");
                if (imp == null) { Debug.LogError("[OjasKnightSetup] Missing " + f); continue; }
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.textureType = TextureImporterType.Sprite;
                s.spriteMode = (int)SpriteImportMode.Single;
                s.spritePixelsPerUnit = PixelsPerUnit;
                s.spriteAlignment = (int)SpriteAlignment.Center;
                s.spriteMeshType = SpriteMeshType.Tight;
                s.mipmapEnabled = false;
                s.readable = false;
                s.alphaIsTransparency = true;
                s.filterMode = FilterMode.Bilinear;
                imp.SetTextureSettings(s);
                imp.maxTextureSize = 256;
                // Compressed once, in the atlas (ASTC on Android); sources stay uncompressed.
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                foreach (string platform in new[] { "Android", "iPhone" })
                {
                    var ps = imp.GetPlatformTextureSettings(platform);
                    if (!ps.overridden) continue;
                    ps.overridden = false;
                    imp.SetPlatformTextureSettings(ps);
                }
                imp.SaveAndReimport();
            }
        }

        static System.Collections.Generic.IEnumerable<string> AllFiles()
        {
            yield return "Ojas_Knight_Body";
            foreach (string e in Expressions) yield return "Ojas_Knight_Eyes_" + e;
        }

        static void MakeAtlas()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, AtlasPath);
            }
            atlas.Remove(atlas.GetPackables());
            var list = new System.Collections.Generic.List<Object>();
            foreach (string f in AllFiles()) { var sp = Load(f); if (sp != null) list.Add(sp); }
            atlas.Add(list.ToArray());
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = true, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { generateMipMaps = false, readable = false, sRGB = true, filterMode = FilterMode.Bilinear });
            var android = atlas.GetPlatformSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            atlas.SetPlatformSettings(android);
            atlas.SetIncludeInBuild(true);
            EditorUtility.SetDirty(atlas);
        }

        public static void UpgradePrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Transform visual = root.transform.Find("Visual");
                Transform flip = visual != null ? visual.Find("Flip") : null;
                if (flip == null) { Debug.LogError("[OjasKnightSetup] Ojas prefab has no Visual/Flip."); return; }

                Transform facing = flip.Find("Facing");
                if (facing == null) facing = OjasPrefabFactory.Child(flip, "Facing", Vector3.zero).transform;

                // Body: knight sprite. Old symbol: removed (the sun is part of the knight body).
                Transform bodyT = flip.Find("Body") ?? facing.Find("Body");
                if (bodyT == null) bodyT = OjasPrefabFactory.Child(facing, "Body", Vector3.zero).transform;
                bodyT.SetParent(facing, false);
                bodyT.localPosition = Vector3.zero;
                var body = bodyT.GetComponent<SpriteRenderer>(); if (body == null) body = bodyT.gameObject.AddComponent<SpriteRenderer>();
                body.sprite = Load("Ojas_Knight_Body");
                body.sortingOrder = 10;
                body.color = Color.white;

                Transform symbol = flip.Find("Symbol") ?? facing.Find("Symbol");
                if (symbol != null) Object.DestroyImmediate(symbol.gameObject);

                Transform glowT = facing.Find("EmblemGlow");
                if (glowT == null) glowT = OjasPrefabFactory.Child(facing, "EmblemGlow", EmblemCentre).transform;
                glowT.localPosition = EmblemCentre;
                var glow = glowT.GetComponent<SpriteRenderer>(); if (glow == null) glow = glowT.gameObject.AddComponent<SpriteRenderer>();
                OjasPrefabFactory.Paint(glow, "Features/Glow_Soft", 11, AssetDatabase.LoadAssetAtPath<Material>(OjasPrefabFactory.Mats + "VFX_GlowAdd.mat"));
                if (glow.sprite != null)
                {
                    float size = Mathf.Max(glow.sprite.bounds.size.x, 0.01f);
                    float s = 0.55f / size; // about the emblem's width
                    glowT.localScale = new Vector3(s, s, 1f);
                }
                glow.color = new Color(1f, 0.76f, 0.29f, 0.35f);

                Transform eyesT = facing.Find("Eyes");
                if (eyesT == null) eyesT = OjasPrefabFactory.Child(facing, "Eyes", Vector3.zero).transform;
                var eyes = eyesT.GetComponent<SpriteRenderer>(); if (eyes == null) eyes = eyesT.gameObject.AddComponent<SpriteRenderer>();
                eyes.sprite = Load("Ojas_Knight_Eyes_Idle");
                eyes.sortingOrder = 12;
                eyes.sharedMaterial = body.sharedMaterial;

                var visuals = root.GetComponent<OjasVisuals>();
                OjasPrefabFactory.Set(visuals, "facingRoot", facing);

                var face = root.GetComponent<OjasFace>(); if (face == null) face = root.AddComponent<OjasFace>();
                OjasPrefabFactory.Set(face, "controller", root.GetComponent<OjasController>());
                OjasPrefabFactory.Set(face, "damage", root.GetComponent<OjasDamage>());
                OjasPrefabFactory.Set(face, "energy", root.GetComponent<OjasEnergy>());
                OjasPrefabFactory.Set(face, "strike", root.GetComponent<LightStrike>());
                OjasPrefabFactory.Set(face, "eyes", eyes);
                OjasPrefabFactory.Set(face, "emblemGlow", glow);
                OjasPrefabFactory.Set(face, "idleEyes", Load("Ojas_Knight_Eyes_Idle"));
                OjasPrefabFactory.Set(face, "happyEyes", Load("Ojas_Knight_Eyes_Happy"));
                OjasPrefabFactory.Set(face, "angryEyes", Load("Ojas_Knight_Eyes_Angry"));
                OjasPrefabFactory.Set(face, "sadEyes", Load("Ojas_Knight_Eyes_Sad"));
                OjasPrefabFactory.Set(face, "alertEyes", Load("Ojas_Knight_Eyes_Alert"));

                // Body, eyes and emblem all blink together during invulnerability.
                var dmg = root.GetComponent<OjasDamage>();
                if (dmg != null)
                {
                    var blink = new System.Collections.Generic.List<Object>();
                    foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true)) blink.Add(sr);
                    OjasPrefabFactory.SetArr(dmg, "blinkRenderers", blink.ToArray());
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
