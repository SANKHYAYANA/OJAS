using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Checks everything a level build needs before the builder touches the scene: editor state (not playing,
    /// not compiling, no unsaved scene, no compile errors), the layout file (every line parses, known codes,
    /// one start, one Great Diya at the end, chase before it, cage count), and every asset the builder loads.
    /// Errors stop the build; warnings are reported but don't.
    /// </summary>
    public static class BuilderPreflight
    {
        public sealed class Report
        {
            public readonly List<string> errors = new List<string>();
            public readonly List<string> warnings = new List<string>();
            public bool Ok => errors.Count == 0;

            public override string ToString()
            {
                var sb = new StringBuilder();
                sb.Append(Ok ? "Preflight passed" : "Preflight FAILED").Append($" ({errors.Count} errors, {warnings.Count} warnings)");
                foreach (string e in errors) sb.Append("\n  ERROR: ").Append(e);
                foreach (string w in warnings) sb.Append("\n  warning: ").Append(w);
                return sb.ToString();
            }
        }

        // Codes the builder knows, with their minimum number of arguments.
        static readonly Dictionary<string, int> Codes = new Dictionary<string, int>
        {
            { "E", 3 }, { "L", 3 }, { "K", 3 }, { "F", 3 }, { "O", 2 }, { "o", 2 }, { "D", 2 }, { "G", 2 },
            { "LANT", 3 }, { "CAGE", 2 }, { "EYES", 2 }, { "SWING", 3 }, { "HAND", 3 }, { "HINT", 3 },
        };

        // Codes in the shared layout format that the Level 1 builder does not build yet.
        static readonly HashSet<string> NotBuilt = new HashSet<string> { "W", "M", "V", "R", "C", "%", "*", "S", "B", "P", "X", "A", "@", "T" };

        static readonly string[] Prefabs =
        {
            "Collectibles/LightOrb", "World/Diya", "World/GreatDiya", "World/HangingLantern", "World/SpiritCage", "World/RahuEyes",
            "World/RahuHand", "World/LightShaft", "Obstacles/Spikes", "Obstacles/FallingPlatform", "Obstacles/SwingingLog", "Obstacles/SwingingLog_Safe",
        };

        static readonly string[] Sprites =
        {
            "Terrain/Terrain_EdgeTop", "Terrain/Ledge_Beam", "Terrain/Ledge_Stone", "Props/Prop_Pillar", "Props/Prop_Tree", "Props/Prop_HouseRuin",
            "Props/Prop_Post", "Props/Prop_Rubble", "Props/Prop_TempleGate", "Features/Glow_Soft", "VFX/VFX_White", "Background/BG_Sky",
            "Background/BG_Far", "Background/BG_Mid", "Background/BG_Near", "Background/BG_Fog", "Background/BG_Wisps",
        };

        [MenuItem("OJAS/Build/Preflight Check (Level 01)")]
        public static void RunMenu()
        {
            Report r = Check(Level01Builder.LayoutPath, Level01Builder.TemplateScene, 3);
            if (r.Ok) Debug.Log("[BuilderPreflight] " + r); else Debug.LogError("[BuilderPreflight] " + r);
        }

        /// <summary>What a level's builder adds on top of the shared codes and assets (Level 2 and later).</summary>
        public sealed class Rules
        {
            public readonly Dictionary<string, int> extraCodes = new Dictionary<string, int>();
            public readonly HashSet<string> nowBuilt = new HashSet<string>();     // codes from NotBuilt that this builder builds
            public readonly List<string> extraPrefabs = new List<string>();
            public readonly List<string> extraConfigs = new List<string>();
            public readonly HashSet<string> hintKeys = new HashSet<string> { "move", "strike" };
        }

        public static Report Check(string layoutPath, string templateScene, int expectedCages) => Check(layoutPath, templateScene, expectedCages, null);

        public static Report Check(string layoutPath, string templateScene, int expectedCages, Rules rules)
        {
            var r = new Report();
            var codes = new Dictionary<string, int>(Codes);
            var notBuilt = new HashSet<string>(NotBuilt);
            var hintKeys = rules != null ? rules.hintKeys : new HashSet<string> { "move", "strike" };
            if (rules != null)
            {
                foreach (var kv in rules.extraCodes) codes[kv.Key] = kv.Value;
                foreach (string c in rules.nowBuilt) notBuilt.Remove(c);
            }

            // Editor state.
            if (Application.isPlaying) r.errors.Add("Play mode is running. Stop it first.");
            if (EditorApplication.isCompiling) r.errors.Add("Scripts are compiling. Wait for it to finish.");
            if (EditorUtility.scriptCompilationFailed) r.errors.Add("There are script compile errors. Fix them first (see the Console).");
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty) r.errors.Add($"The open scene '{active.name}' has unsaved changes. Save or discard them first.");

            // Assets.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(templateScene) == null) r.errors.Add($"Template scene missing: {templateScene}");
            var prefabs = new List<string>(Prefabs);
            if (rules != null) prefabs.AddRange(rules.extraPrefabs);
            foreach (string p in prefabs)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(OjasPrefabFactory.Prefabs + p + ".prefab") == null) r.errors.Add($"Prefab missing: {p} (run OJAS/Build/Prefabs).");
            foreach (string s in Sprites)
                if (AssetDatabase.LoadAssetAtPath<Sprite>(OjasPrefabFactory.Art + s + ".png") == null) r.errors.Add($"Sprite missing: {s}");
            foreach (string m in new[] { "World_Unlit", "Sprite_Unlit", "VFX_GlowAdd" })
                if (AssetDatabase.LoadAssetAtPath<Material>(OjasPrefabFactory.Mats + m + ".mat") == null) r.errors.Add($"Material missing: {m}");
            var configs = new List<string> { "VfxConfig", "ChaseConfig", "WorldConfig" };
            if (rules != null) configs.AddRange(rules.extraConfigs);
            foreach (string c in configs)
                if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(OjasPrefabFactory.Configs + c + ".asset") == null) r.errors.Add($"Config missing: {c}");
            if (AssetDatabase.LoadAssetAtPath<Object>(OjasPrefabFactory.PostProfilePath) == null) r.errors.Add("Post-processing profile missing (run OJAS/Build/Prefabs).");

            // Layout.
            if (!File.Exists(layoutPath)) { r.errors.Add($"Layout file missing: {layoutPath}"); return r; }
            int starts = 0, greats = 0, cages = 0, hands = 0, lineNo = 0;
            float greatX = float.NaN, lastDiyaX = float.MinValue, handTrigger = 0f, handEnd = 0f, offset = 0f, maxTerrain = float.MinValue;
            foreach (string raw in File.ReadAllLines(layoutPath))
            {
                lineNo++;
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("//")) continue;
                if (line.StartsWith("SECTION"))
                {
                    if (line.Split('|').Length < 3) r.errors.Add($"Line {lineNo}: SECTION needs 'SECTION | x1 x2 ybot ytop | title'.");
                    continue;
                }
                string[] p = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p[0] == "OFFSET")
                {
                    if (p.Length < 2 || !Num(p[1], out offset)) r.errors.Add($"Line {lineNo}: OFFSET needs a number.");
                    continue;
                }
                if (notBuilt.Contains(p[0])) { r.warnings.Add($"Line {lineNo}: '{p[0]}' is not built by this builder yet; it will be skipped."); continue; }
                if (!codes.TryGetValue(p[0], out int need)) { r.errors.Add($"Line {lineNo}: unknown code '{p[0]}'."); continue; }
                if (p.Length - 1 < need) { r.errors.Add($"Line {lineNo}: '{p[0]}' needs {need} values, has {p.Length - 1}."); continue; }
                int numeric = p[0] == "HINT" ? 2 : p.Length - 1;
                var a = new float[p.Length - 1];
                bool bad = false;
                for (int i = 0; i < numeric; i++) if (!Num(p[i + 1], out a[i])) { r.errors.Add($"Line {lineNo}: '{p[i + 1]}' is not a number."); bad = true; }
                if (bad) continue;
                float x = a[0] + offset;
                switch (p[0])
                {
                    case "O": starts++; break;
                    case "G": greats++; greatX = x; break;
                    case "D": lastDiyaX = Mathf.Max(lastDiyaX, x); break;
                    case "CAGE": cages++; break;
                    case "HAND": hands++; handTrigger = x; handEnd = a[1] + offset; break;
                    case "E": maxTerrain = Mathf.Max(maxTerrain, a[1] + offset); if (a[1] <= a[0]) r.errors.Add($"Line {lineNo}: terrain x2 must be greater than x1."); break;
                    case "HINT": if (!hintKeys.Contains(p[3])) r.errors.Add($"Line {lineNo}: HINT key must be one of: {string.Join(", ", hintKeys)}."); break;
                }
            }
            if (starts != 1) r.errors.Add($"Layout needs exactly one start 'O' (found {starts}).");
            if (greats != 1) r.errors.Add($"Layout needs exactly one Great Diya 'G' (found {greats}).");
            else
            {
                if (lastDiyaX > greatX) r.errors.Add("A checkpoint Diya sits after the Great Diya.");
                if (maxTerrain < greatX + 3f) r.errors.Add("Terrain must continue at least 3 units past the Great Diya.");
            }
            if (hands > 1) r.errors.Add($"At most one chase 'HAND' per level (found {hands}).");
            if (hands == 1)
            {
                if (handEnd <= handTrigger) r.errors.Add("HAND: the end x must be after the trigger x.");
                if (greats == 1 && handEnd > greatX) r.errors.Add("HAND: the hand must stop before the Great Diya.");
                if (handTrigger < lastDiyaX) r.errors.Add("HAND: the chase must start after the last checkpoint Diya (GDD 5.14).");
            }
            if (cages != expectedCages) r.warnings.Add($"Expected {expectedCages} spirit cages, found {cages}.");
            return r;
        }

        static bool Num(string s, out float v) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
    }
}
