using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Ojas.Systems;
using Ojas.World;
using Ojas.World.Traps;
using Ojas.World.Visual;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.U2D;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Builds Level 2 "First Shadows" from Docs/Levels/Level02_FirstShadows_Layout.txt into its own Level_02 scene.
    /// Level 1's builder and prefabs are not used to change anything in Level 1: this builder copies the shared
    /// approach (Sprite Shape terrain, parallax background, systems from the test scene) and adds Level 2's
    /// elements: Patrol Blades, slimes, wall and ceiling blocks, a dart shooter, a foreground fade room and gold
    /// clue glints. Runs BuilderPreflight (with Level 2's rules) first and stops if it fails.
    ///
    /// Units: layout x is world x. A terrain "top" row r has its walkable surface at world y = r + 1; a single
    /// object in row r sits on y = r. A wall block W x1 x2 y1 y2 fills rows y1..y2 (world y1 to y2 + 1).
    /// </summary>
    public static class Level02Builder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Levels/Level_02.unity";
        public const string TemplateScene = "Assets/_Project/Scenes/Test_Movement.unity";
        public const string LayoutPath = "Docs/Levels/Level02_FirstShadows_Layout.txt";
        const string ShapePath = "Assets/_Project/Art/Sprites/Generated/Terrain/Terrain_Ruins.asset";
        const string NextScene = "Level_03";
        const string PreviousScene = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const float TerrainBottom = -16f;

        struct Element { public string code; public float[] a; public int section; public string key; }

        public static BuilderPreflight.Rules Rules()
        {
            var r = new BuilderPreflight.Rules();
            r.extraCodes["BLADE"] = 3; r.extraCodes["A"] = 3; r.extraCodes["FADE"] = 4; r.extraCodes["GLINT"] = 2;
            r.extraCodes["W"] = 4; r.extraCodes["S"] = 2;
            r.nowBuilt.Add("W"); r.nowBuilt.Add("S"); r.nowBuilt.Add("A");
            r.extraPrefabs.Add(Level02Prefabs.BladePrefab); r.extraPrefabs.Add("Enemies/ShadowSlime"); r.extraPrefabs.Add("Obstacles/DartShooter");
            r.extraConfigs.Add("PatrolBladeConfig");
            r.hintKeys.Add("stomp"); r.hintKeys.Add("blade");
            return r;
        }

        [MenuItem("OJAS/Build/Level 02 - First Shadows")]
        public static void BuildMenu() => Debug.Log("[Level02Builder] " + Build());

        [MenuItem("OJAS/Build/Preflight Check (Level 02)")]
        public static void PreflightMenu()
        {
            BuilderPreflight.Report r = BuilderPreflight.Check(LayoutPath, TemplateScene, 3, Rules());
            if (r.Ok) Debug.Log("[BuilderPreflight] " + r); else Debug.LogError("[BuilderPreflight] " + r);
        }

        /// <summary>Creates the Level_02 scene from the test scene's systems and builds the whole level.</summary>
        public static string Build()
        {
            if (Application.isPlaying) return "Stop Play mode first.";
            // The Patrol Blade and its effects are Level 2 assets; make them if they are missing.
            if (AssetDatabase.LoadAssetAtPath<GameObject>(OjasPrefabFactory.Prefabs + Level02Prefabs.BladePrefab + ".prefab") == null) Level02Prefabs.Build();

            BuilderPreflight.Report pre = BuilderPreflight.Check(LayoutPath, TemplateScene, 3, Rules());
            if (!pre.Ok) return pre.ToString();
            if (pre.warnings.Count > 0) Debug.LogWarning("[Level02Builder] " + pre);

            pendingEyesMoments.Clear();
            pendingSwings.Clear();
            pendingWalls.Clear();
            pendingFades.Clear();
            List<Element> elements = Parse(out List<Vector2> sectionRanges);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            // Overwrite the scene file in place, so its GUID (and the Build Settings entry) stays the same.
            if (File.Exists(ScenePath))
            {
                File.Copy(TemplateScene, ScenePath, true);
                AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            }
            else AssetDatabase.CopyAsset(TemplateScene, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (string n in new[] { "Greybox", "LevelObjects" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
            Camera cam = Camera.main;
            for (int i = cam.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(cam.transform.GetChild(i).gameObject);

            var level = new GameObject("Level").transform;
            var groups = new Dictionary<string, Transform>();
            foreach (string g in new[] { "Terrain", "Ledges", "Props", "Collectibles", "Diyas", "Lanterns", "Spirits", "Atmosphere", "Hazards", "Enemies", "Secrets" })
                groups[g] = OjasPrefabFactory.Child(level, g, Vector3.zero).transform;

            Vector2 start = Vector2.zero;
            float maxX = 0f;
            var heights = new Dictionary<int, float>(); // terrain surface per 1-unit column
            var blades = new List<Element>();
            foreach (Element e in elements)
            {
                maxX = Mathf.Max(maxX, sectionRanges[e.section - 1].y);
                switch (e.code)
                {
                    case "E":
                        for (int x = Mathf.RoundToInt(e.a[0]); x < Mathf.RoundToInt(e.a[1]); x++)
                        {
                            float top = e.a[2] + 1f;
                            heights[x] = heights.TryGetValue(x, out float h) ? Mathf.Max(h, top) : top;
                        }
                        break;
                    case "L": Ledge(groups["Ledges"], e.a[0], e.a[1], e.a[2] + 1f, false); break;
                    case "W": pendingWalls.Add(e); break;
                    case "O": start = new Vector2(e.a[0], e.a[1] + 0.5f); break;
                    case "o": Place("Collectibles/LightOrb", groups["Collectibles"], new Vector3(e.a[0], e.a[1] + 0.5f, 0f)); break;
                    case "D": Diya(groups["Diyas"], "World/Diya", e.a[0], e.a[1]); break;
                    case "G": Diya(groups["Diyas"], "World/GreatDiya", e.a[0], e.a[1]); break;
                    case "LANT": LanternRow(groups["Lanterns"], e.a[0], e.a[1], e.a[2], heights); break;
                    case "CAGE": Place("World/SpiritCage", groups["Spirits"], new Vector3(e.a[0], e.a[1], 0f)); break;
                    case "EYES": EyesMoment(groups["Atmosphere"], e.a[0], e.a[1]); break;
                    case "K": SpikesAt(groups["Hazards"], e.a[0], e.a[1], e.a[2]); break;
                    case "F": FallingAt(groups["Hazards"], e.a[0], e.a[1], e.a[2], e.a.Length > 3 ? e.a[3] : 0f); break;
                    case "SWING": pendingSwings.Add(e); break; // after the terrain heights are known
                    case "HINT": Hint(groups["Atmosphere"], e.a[0], e.a[1], e.key); break;
                    case "S": Slime(groups["Enemies"], e.a[0], e.a[1]); break;
                    case "BLADE": blades.Add(e); break;
                    case "A": DartShooterAt(groups["Hazards"], e.a[0], e.a[1], e.a.Length > 2 && e.a[2] < 0f); break;
                    case "FADE": pendingFades.Add(e); break;
                    case "GLINT": Glint(groups["Secrets"], e.a[0], e.a[1]); break;
                    default: Debug.LogWarning($"[Level02Builder] '{e.code}' is not built yet (section {e.section})."); break;
                }
            }

            // Start of the level: ground continues off screen to the left, behind a ruined wall Ojas can't pass.
            if (heights.TryGetValue(0, out float startTop))
            {
                for (int x = -14; x < 0; x++) heights[x] = startTop;
                var wallL = OjasPrefabFactory.Child(groups["Terrain"], "StartWall", new Vector3(-0.5f, startTop, 0f));
                wallL.layer = OjasPrefabFactory.Ground;
                var boxL = wallL.AddComponent<BoxCollider2D>(); boxL.size = new Vector2(1f, 40f); boxL.offset = new Vector2(0f, 20f);
                Prop(groups["Props"], "Props/Prop_Pillar", new Vector3(-0.5f, startTop, 0f), new Vector2(1.6f, 1.7f), OjasPrefabFactory.OrderTerrain + 1, Color.black);
            }

            // End of the level: the temple behind the Great Diya, and a wall Ojas can't pass.
            float endTop = heights.TryGetValue(Mathf.RoundToInt(maxX) - 1, out float t) ? t : 4f;
            for (int x = Mathf.RoundToInt(maxX); x < maxX + 14; x++) heights[x] = endTop; // ground runs on past the camera edge
            LevelEnd(groups["Props"], groups["Terrain"], maxX, endTop);
            float cameraRight = maxX + 1f;

            // Where things stand: the terrain, raised to the top of any wall block (posts on a roof stand on the roof).
            var stand = new Dictionary<int, float>(heights);
            SpriteShape shape = TerrainShapeAsset();
            foreach (Element w in pendingWalls)
            {
                WallBlock(groups["Terrain"], shape, w.a[0], w.a[1], w.a[2], w.a[3]);
                for (int x = Mathf.RoundToInt(w.a[0]); x < Mathf.RoundToInt(w.a[1]); x++)
                    stand[x] = stand.TryGetValue(x, out float sh) ? Mathf.Max(sh, w.a[3] + 1f) : w.a[3] + 1f;
            }
            pendingWalls.Clear();

            for (int i = 0; i < pendingSwings.Count; i++) SwingAt(groups["Hazards"], groups["Props"], pendingSwings[i].a[0], pendingSwings[i].a[1], pendingSwings[i].a[2], i, pendingSwings[i].a.Length > 3 && pendingSwings[i].a[3] > 0f, stand);
            pendingSwings.Clear();
            foreach (Element b in blades) BladeAt(groups["Hazards"], b.a[0], b.a[1], b.a[2], b.a.Length > 3 ? b.a[3] : 0f, b.a.Length > 4 && b.a[4] > 0f);
            TerrainShapes(groups["Terrain"], heights);
            foreach (Element f in pendingFades) FadeRoom(groups["Secrets"], f.a[0], f.a[1], f.a[2], f.a[3]);
            pendingFades.Clear();
            LightShafts(groups["Atmosphere"], heights, maxX);
            LevelDecor(groups["Props"], heights);
            SetupSystems(start, maxX, elements);
            CameraBounds(-3f, cameraRight);
            Background(start);
            Ambience(groups["Atmosphere"]);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings();
            return $"Built Level 2 into {ScenePath}. {pre}";
        }

        // ------------------------------------------------------------------ layout parsing
        static List<Element> Parse(out List<Vector2> sections)
        {
            var list = new List<Element>();
            sections = new List<Vector2>();
            float offset = 0f;
            int section = 0;
            foreach (string raw in File.ReadAllLines(LayoutPath))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("//")) continue;
                if (line.StartsWith("SECTION"))
                {
                    section++;
                    string[] r = line.Split('|')[1].Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    sections.Add(new Vector2(F(r[0]), F(r[1])));
                    continue;
                }
                string[] p = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p[0] == "OFFSET") { offset = F(p[1]); continue; }
                var e = new Element { code = p[0], section = section, a = new float[p.Length - 1] };
                if (e.code == "HINT") { e.key = p[3]; e.a = new[] { F(p[1]), F(p[2]) }; }
                else for (int i = 1; i < p.Length; i++) e.a[i - 1] = F(p[i]);
                // x parameters get the offset: a[0] always; a[1] for spans (E L F K M R W C % LANT HAND).
                e.a[0] += offset;
                if (e.a.Length > 1 && "E L F K M R W C % LANT HAND BLADE FADE".Split(' ').Contains(e.code)) e.a[1] += offset;
                list.Add(e);
            }
            return list;
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        // ------------------------------------------------------------------ terrain
        static void TerrainShapes(Transform parent, Dictionary<int, float> heights)
        {
            SpriteShape shape = TerrainShapeAsset();
            var xs = new List<int>(heights.Keys);
            xs.Sort();
            int i = 0, blob = 0;
            while (i < xs.Count)
            {
                int j = i;
                while (j + 1 < xs.Count && xs[j + 1] == xs[j] + 1) j++;
                // Outline, clockwise: up the left side, along the top (with vertical steps), down the right side.
                var pts = new List<Vector2> { new Vector2(xs[i], TerrainBottom) };
                float prev = float.NaN;
                for (int k = i; k <= j; k++)
                {
                    float h = heights[xs[k]];
                    if (!Mathf.Approximately(h, prev))
                    {
                        if (!float.IsNaN(prev)) pts.Add(new Vector2(xs[k], prev));
                        pts.Add(new Vector2(xs[k], h));
                        prev = h;
                    }
                }
                pts.Add(new Vector2(xs[j] + 1, prev));
                pts.Add(new Vector2(xs[j] + 1, TerrainBottom));
                ShapeObject(parent, "Ground_" + blob++, shape, pts);
                i = j + 1;
            }
        }

        static void ShapeObject(Transform parent, string name, SpriteShape shape, List<Vector2> pts)
        {
            var go = OjasPrefabFactory.Child(parent, name, Vector3.zero);
            go.layer = OjasPrefabFactory.Ground;
            var poly = go.AddComponent<PolygonCollider2D>();
            poly.SetPath(0, pts.ToArray());
            var ssc = go.AddComponent<SpriteShapeController>();
            ssc.autoUpdateCollider = false;
            ssc.spriteShape = shape;
            ssc.splineDetail = 4;
            ssc.fillPixelsPerUnit = 64f;
            ssc.worldSpaceUVs = true;
            Spline spline = ssc.spline;
            spline.Clear();
            spline.isOpenEnded = false;
            for (int k = 0; k < pts.Count; k++)
            {
                spline.InsertPointAt(k, pts[k]);
                spline.SetTangentMode(k, ShapeTangentMode.Linear);
                spline.SetHeight(k, 1f);
            }
            var r = go.GetComponent<SpriteShapeRenderer>();
            Material m = OjasPrefabFactory.WorldUnlit;
            r.sharedMaterials = new[] { m, m };
            r.sortingOrder = OjasPrefabFactory.OrderTerrain;
            ssc.RefreshSpriteShape();
            ssc.BakeMesh().Complete();
        }

        static SpriteShape TerrainShapeAsset()
        {
            var shape = AssetDatabase.LoadAssetAtPath<SpriteShape>(ShapePath);
            if (shape == null) { shape = ScriptableObject.CreateInstance<SpriteShape>(); AssetDatabase.CreateAsset(shape, ShapePath); }
            shape.fillTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(OjasPrefabFactory.Art + "Terrain/Terrain_Fill.png");
            shape.angleRanges.Clear();
            shape.angleRanges.Add(new AngleRange { start = -45f, end = 45f, order = 0, sprites = new List<Sprite> { OjasPrefabFactory.LoadSprite("Terrain/Terrain_EdgeTop") } });
            EditorUtility.SetDirty(shape);
            AssetDatabase.SaveAssets();
            return shape;
        }

        static void Ledge(Transform parent, float x1, float x2, float surface, bool beam)
        {
            float w = x2 - x1;
            var go = OjasPrefabFactory.Child(parent, "Ledge_" + x1, new Vector3((x1 + x2) * 0.5f, surface, 0f));
            go.layer = OjasPrefabFactory.Ground;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, 0.4f);
            box.offset = new Vector2(0f, -0.2f);
            var sr = go.AddComponent<SpriteRenderer>();
            OjasPrefabFactory.Paint(sr, beam ? "Terrain/Ledge_Beam" : "Terrain/Ledge_Stone", OjasPrefabFactory.OrderTerrain + 1, OjasPrefabFactory.WorldUnlit);
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(w + 0.2f, sr.sprite.bounds.size.y);
        }

        static void SpikesAt(Transform parent, float x1, float x2, float row)
        {
            var go = Place("Obstacles/Spikes", parent, new Vector3((x1 + x2) * 0.5f, row, 0f));
            var s = go.GetComponent<Spikes>();
            var so = new SerializedObject(s);
            so.FindProperty("width").intValue = Mathf.RoundToInt(x2 - x1);
            so.ApplyModifiedPropertiesWithoutUndo();
            s.ApplyWidth();
        }

        static readonly List<Element> pendingSwings = new List<Element>();

        /// <summary>Falling platform spanning x1..x2 with its top on row+1. shake > 0 overrides the shake time (slow platforms).</summary>
        static void FallingAt(Transform parent, float x1, float x2, float row, float shake)
        {
            var go = Place("Obstacles/FallingPlatform", parent, new Vector3((x1 + x2) * 0.5f, row + 1f, 0f));
            go.name = "FallingPlatform_" + x1 + (shake > 0f ? "_slow" : "");
            OjasPrefabFactory.SetPlatformWidth(go, x2 - x1);
            if (shake > 0f) OjasPrefabFactory.SetF(go.GetComponent<FallingPlatform>(), "shakeTimeOverride", shake);
        }

        /// <summary>
        /// Swinging log hanging from a beam at (x, pivotY) on ropes of length len, with two support posts outside
        /// its sweep. Logs alternate phase so two on screen are never in step.
        /// </summary>
        static void SwingAt(Transform hazards, Transform props, float x, float pivotY, float len, int index, bool safe, Dictionary<int, float> heights)
        {
            // safe: no spikes underneath, so Ojas can slide under it (first meeting).
            var go = Place(safe ? "Obstacles/SwingingLog_Safe" : "Obstacles/SwingingLog", hazards, new Vector3(x, pivotY, 0f));
            go.name = (safe ? "SwingingLog_Safe_" : "SwingingLog_") + x;
            float ground = heights.TryGetValue(Mathf.FloorToInt(x), out float h) ? h : pivotY - len - 1f;
            var log = go.GetComponentInChildren<SwingingLog>();
            log.EditorSetup(len, index % 2 == 0 ? 0f : 0.5f, ground);
            EditorUtility.SetDirty(log);
            PrefabUtility.RecordPrefabInstancePropertyModifications(log);
            foreach (var r in go.GetComponentsInChildren<Transform>()) PrefabUtility.RecordPrefabInstancePropertyModifications(r);

            // Posts just outside the sweep (log half-length 1.5 + rope swing), down to the ground on each side.
            const float postX = 4.8f;
            foreach (float px in new[] { x - postX, x + postX })
            {
                float g = heights.TryGetValue(Mathf.FloorToInt(px), out float gh) ? gh : ground;
                float postH = pivotY + 0.3f - g;
                if (postH > 0.5f) Prop(props, "Props/Prop_Post", new Vector3(px, g, 0f), new Vector2(1.3f, postH / 3f), OjasPrefabFactory.OrderTraps - 2, new Color(0.05f, 0.05f, 0.06f));
            }
        }

        /// <summary>Light shafts with drifting dust over a few open spots of the built sections.</summary>
        static void LightShafts(Transform parent, Dictionary<int, float> heights, float maxX)
        {
            foreach (float x in new[] { 26f, 62f, 99f, 150f, 188f, 230f, 286f, 328f, 358f })
            {
                if (x > maxX) continue;
                float g = heights.TryGetValue(Mathf.FloorToInt(x), out float h) ? h : 0f;
                var shaft = Place("World/LightShaft", parent, new Vector3(x + 2f, g + 9.5f, 0f));
                shaft.name = "LightShaft_" + x;
            }
        }

        // ------------------------------------------------------------------ objects
        static GameObject Place(string prefab, Transform parent, Vector3 pos)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(OjasPrefabFactory.Prefabs + prefab + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.position = pos;
            return go;
        }

        static void Diya(Transform parent, string prefab, float x, float row)
        {
            var go = Place(prefab, parent, new Vector3(x, row, 0f)); // pivot on the ground
            // Fireflies around every Diya (GDD 10: ambience near Diyas).
            OjasPrefabFactory.Loop(go.transform, "Fireflies", new Vector3(0f, 1.8f, 0f), "Diya_Fireflies",
                new VfxSpec { material = "VFX_GlowDot", rate = 2.5f, lifetime = new Vector2(2.5f, 4f), speed = new Vector2(0.05f, 0.25f), size = new Vector2(0.06f, 0.12f),
                    colorA = new Color(1f, 0.8f, 0.35f, 0.9f), colorB = new Color(1f, 0.7f, 0.3f, 0.8f), radius = 1.8f, noise = 0.35f, maxParticles = 8, sortingOrder = OjasPrefabFactory.OrderFeatures });
        }

        static void LanternRow(Transform parent, float x1, float x2, float row, Dictionary<int, float> heights)
        {
            float hang = row + 1.5f;
            var row1 = OjasPrefabFactory.Child(parent, "LanternRow_" + x1, Vector3.zero).transform;
            var points = new List<Vector3>();
            for (float x = x1; x < x2 + 0.01f; x += 4f)
            {
                var l = Place("World/HangingLantern", row1, new Vector3(x, hang, 0f));
                points.Add(l.transform.position);
            }
            // Sagging string from end to end, with posts where it doesn't meet a beam.
            float left = x1 - 1f, right = x2 + 1f;
            var line = row1.gameObject.AddComponent<LineRenderer>();
            const int n = 24;
            line.positionCount = n + 1;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                line.SetPosition(i, new Vector3(Mathf.Lerp(left, right, t), hang + 0.15f - Mathf.Sin(t * Mathf.PI) * 0.35f, 0f));
            }
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = 0.05f;
            line.sharedMaterial = OjasPrefabFactory.SpriteUnlit;
            line.startColor = line.endColor = new Color(0.05f, 0.05f, 0.06f, 1f);
            line.sortingOrder = OjasPrefabFactory.OrderFeatures - 2;
            foreach (float px in new[] { left, right })
            {
                float ground = heights.TryGetValue(Mathf.FloorToInt(px), out float h) ? h : row;
                float postH = hang + 0.3f - ground;
                if (postH > 0.5f) Prop(row1, "Props/Prop_Post", new Vector3(px, ground, 0f), new Vector2(1f, postH / 3f), OjasPrefabFactory.OrderFeatures - 1, new Color(0.05f, 0.05f, 0.06f));
            }
        }

        static void EyesMoment(Transform parent, float x, float row)
        {
            var trig = OjasPrefabFactory.Child(parent, "RahuEyesMoment_" + x, new Vector3(x, row, 0f));
            var box = trig.AddComponent<BoxCollider2D>();
            box.isTrigger = true; box.size = new Vector2(2f, 40f);
            var moment = trig.AddComponent<RahuEyesMoment>();
            // One RahuEyes per level, on the sky layer (created by Background()).
            OjasPrefabFactory.Set(moment, "eyes", null);
            pendingEyesMoments.Add(moment);
        }

        static readonly List<RahuEyesMoment> pendingEyesMoments = new List<RahuEyesMoment>();

        static SpriteRenderer Prop(Transform parent, string sprite, Vector3 pos, Vector2 scale, int order, Color tint)
        {
            var sr = OjasPrefabFactory.Sprite(parent, Path.GetFileName(sprite), sprite, Vector3.zero, order, OjasPrefabFactory.WorldUnlit);
            sr.transform.position = pos;
            sr.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            sr.color = tint;
            return sr;
        }

        /// <summary>
        /// Ruined-village and temple dressing for Level 2 (behind the gameplay plane, lighter than the walkable black;
        /// low rubble in front never hides a hazard).
        /// </summary>
        static void LevelDecor(Transform props, Dictionary<int, float> heights)
        {
            Color back = new Color(0.14f, 0.14f, 0.17f);
            Color front = new Color(0.05f, 0.05f, 0.06f);
            float H(int x) => heights.TryGetValue(x, out float h) ? h : 0f;
            int o = OjasPrefabFactory.OrderProps;
            int rubble = OjasPrefabFactory.OrderTerrain + 2;
            // Part A: village edge, the slime lanes, the court of Diya 1.
            Prop(props, "Props/Prop_HouseRuin", new Vector3(-2f, H(0), 0f), new Vector2(1.1f, 1.2f), o, back);
            Prop(props, "Props/Prop_Tree", new Vector3(9f, H(9), 0f), new Vector2(1.1f, 1.15f), o, back);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(28f, H(28), 0f), new Vector2(1.3f, 0.9f), o, back);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(47f, H(47), 0f), new Vector2(1.1f, 1.25f), o - 1, back * 1.15f);
            Prop(props, "Props/Prop_Tree", new Vector3(57f, H(57), 0f), new Vector2(1.2f, 1.1f), o, back);
            Prop(props, "Props/Prop_Rubble", new Vector3(20.5f, H(20), 0f), new Vector2(0.9f, 0.8f), rubble, front);
            Prop(props, "Props/Prop_Rubble", new Vector3(65.5f, H(65), 0f), new Vector2(0.7f, 0.6f), rubble, front);
            Prop(props, "Props/Prop_Pillar", new Vector3(81f, H(81), 0f), new Vector2(1.1f, 1.3f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(91f, H(91), 0f), new Vector2(1.1f, 1.3f), o, back);
            // Blade intro: a broken wall behind the floor; posts hold the waiting ledge.
            Prop(props, "Props/Prop_HouseRuin", new Vector3(110f, H(110), 0f), new Vector2(1.4f, 0.8f), o - 1, back * 0.9f);
            foreach (float px in new[] { 101.6f, 106.4f })
                Prop(props, "Props/Prop_Post", new Vector3(px, H(Mathf.FloorToInt(px)), 0f), new Vector2(1.1f, (8f - H(Mathf.FloorToInt(px))) / 3f), o + 2, front * 1.6f);
            // The temple tower: tall dark pillars frame the zig-zag climb, a temple gate crowns the top.
            foreach (float px in new[] { 126.5f, 141.5f })
                Prop(props, "Props/Prop_Post", new Vector3(px, H(Mathf.FloorToInt(px)), 0f), new Vector2(1.8f, (29.5f - H(Mathf.FloorToInt(px))) / 3f), o + 1, back * 0.9f);
            Prop(props, "Props/Prop_TempleGate", new Vector3(134f, 29f, 0f), new Vector2(1.4f, 1.1f), o, back * 1.1f);
            // The hidden nook: a small broken shrine around the cage.
            Prop(props, "Props/Prop_Pillar", new Vector3(113.5f, 33f, 0f), new Vector2(0.8f, 0.9f), o + 2, back * 1.2f);
            Prop(props, "Props/Prop_Pillar", new Vector3(118f, 33f, 0f), new Vector2(0.8f, 0.9f), o + 2, back * 1.2f);
            // Part B/C: court of Diya 2, then the blade yards and the street.
            Prop(props, "Props/Prop_Pillar", new Vector3(153f, H(153), 0f), new Vector2(1.1f, 1.4f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(161f, H(161), 0f), new Vector2(1.1f, 1.4f), o, back);
            Prop(props, "Props/Prop_Tree", new Vector3(181f, H(181), 0f), new Vector2(1.2f, 1.2f), o, back);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(203f, H(203), 0f), new Vector2(1.2f, 1f), o - 1, back * 0.85f);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(231f, H(231), 0f), new Vector2(1.5f, 1.3f), o - 2, back * 1.25f);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(240f, H(240), 0f), new Vector2(1.1f, 1.1f), o, back);
            Prop(props, "Props/Prop_Rubble", new Vector3(216.5f, H(216), 0f), new Vector2(0.7f, 0.6f), rubble, front);
            Prop(props, "Props/Prop_Pillar", new Vector3(246f, H(246), 0f), new Vector2(1.1f, 1.4f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(256f, H(256), 0f), new Vector2(1.1f, 1.4f), o, back);
            // Dart pillar court and the gauntlet ruins.
            Prop(props, "Props/Prop_HouseRuin", new Vector3(286f, H(286), 0f), new Vector2(1.3f, 0.9f), o - 1, back);
            Prop(props, "Props/Prop_Tree", new Vector3(303f, H(303), 0f), new Vector2(1.1f, 1.1f), o, back * 0.9f);
            // Part D: court of Diya 4, the last run under Rahu's eyes, the temple at the end.
            Prop(props, "Props/Prop_Pillar", new Vector3(326f, H(326), 0f), new Vector2(1.1f, 1.5f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(334f, H(334), 0f), new Vector2(1.1f, 1.5f), o, back);
            Prop(props, "Props/Prop_Tree", new Vector3(352f, H(352), 0f), new Vector2(1.3f, 1.25f), o, back);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(363f, H(363), 0f), new Vector2(1.2f, 1f), o - 1, back * 0.9f);
            Prop(props, "Props/Prop_Rubble", new Vector3(371f, H(371), 0f), new Vector2(0.7f, 0.6f), rubble, front);
            Prop(props, "Props/Prop_Pillar", new Vector3(377f, H(377), 0f), new Vector2(1.2f, 1.7f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(387f, H(387), 0f), new Vector2(1.2f, 1.7f), o, back);
        }

        /// <summary>
        /// End of the level: the village temple stands behind the Great Diya (dark silhouette, behind the
        /// gameplay plane) and an invisible wall stops Ojas at the edge of the camera.
        /// </summary>
        static void LevelEnd(Transform props, Transform terrain, float x, float ground)
        {
            var gate = Prop(props, "Props/Prop_TempleGate", new Vector3(x - 3.5f, ground, 0f), new Vector2(1.3f, 1.3f), OjasPrefabFactory.OrderProps + 2, new Color(0.12f, 0.12f, 0.15f));
            gate.name = "Temple_End";
            var wall = OjasPrefabFactory.Child(terrain, "EndWall", new Vector3(x + 0.5f, ground, 0f));
            wall.layer = OjasPrefabFactory.Ground;
            var box = wall.AddComponent<BoxCollider2D>(); box.size = new Vector2(1f, 40f); box.offset = new Vector2(0f, 20f);
        }

        /// <summary>Tutorial hint text in the world (GDD 9.2), shown while Ojas is near.</summary>
        static void Hint(Transform parent, float x, float y, string key)
        {
            bool strike = key == "strike";
            string message = key == "stomp" ? "Land on a shadow to STOMP it\n(or J   Light Strike)"
                : key == "blade" ? "Patrol Blades can't be broken\nwatch them, then jump over"
                : strike ? "J   Light Strike\nbreak the cage, free the spirit" : "A / D   move\nSPACE   jump  (hold for higher)";
            var go = OjasPrefabFactory.Child(parent, "Hint_" + key, new Vector3(x, y, 0f));
            var trig = go.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = strike ? new Vector2(12f, 12f) : new Vector2(14f, 10f);
            trig.offset = strike ? new Vector2(0f, -3f) : new Vector2(1f, -2f);

            var glow = OjasPrefabFactory.Sprite(go.transform, "Glow", "Features/Glow_Soft", Vector3.zero, OjasPrefabFactory.OrderVfx - 3, AssetDatabase.LoadAssetAtPath<Material>(OjasPrefabFactory.Mats + "VFX_GlowAdd.mat"));
            glow.transform.localScale = new Vector3(5.5f, 2f, 1f);
            glow.color = new Color(1f, 0.62f, 0.22f, 0.22f);

            var textGo = OjasPrefabFactory.Child(go.transform, "Text", Vector3.zero);
            var text = textGo.AddComponent<TextMesh>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.text = message;
            text.fontSize = 56;
            text.characterSize = 0.05f;
            text.lineSpacing = 1.05f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, 0.85f, 0.5f, 0.95f);
            var mr = textGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = OjasPrefabFactory.OrderVfx - 2;

            var hint = go.AddComponent<Ojas.UI.TutorialHint>();
            OjasPrefabFactory.Set(hint, "text", text);
            OjasPrefabFactory.Set(hint, "glow", glow);
            var so = new SerializedObject(hint);
            so.FindProperty("dismiss").enumValueIndex = (int)(strike ? Ojas.UI.TutorialHint.Dismiss.WhenSpiritFreed : Ojas.UI.TutorialHint.Dismiss.WhenPassed);
            so.FindProperty("touchText").stringValue = Ojas.UI.TutorialHint.TouchTextFor(text.text); // phones show touch wording
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static readonly List<Element> pendingWalls = new List<Element>();
        static readonly List<Element> pendingFades = new List<Element>();

        /// <summary>Wall or ceiling block filling rows y1..y2 between x1 and x2: the same ruined stone as the terrain.</summary>
        static void WallBlock(Transform parent, SpriteShape shape, float x1, float x2, float y1, float y2)
        {
            var pts = new List<Vector2> { new Vector2(x1, y1), new Vector2(x1, y2 + 1f), new Vector2(x2, y2 + 1f), new Vector2(x2, y1) };
            ShapeObject(parent, $"Wall_{x1}_{y1}", shape, pts);
        }

        /// <summary>Shadow Slime standing on row y (its feet on the surface).</summary>
        static void Slime(Transform parent, float x, float row)
        {
            var go = Place("Enemies/ShadowSlime", parent, new Vector3(x, row, 0f));
            go.name = "ShadowSlime_" + x;
        }

        /// <summary>
        /// Patrol Blade rolling between x1 and x2 on the floor whose surface is at y. The range given is the floor
        /// span; the blade's centre stays a radius inside it. start 0..1 = where it begins; slow = first-meeting variant.
        /// </summary>
        static void BladeAt(Transform parent, float x1, float x2, float y, float start, bool slow)
        {
            var go = Place(Level02Prefabs.BladePrefab, parent, new Vector3(x1, y, 0f));
            go.name = "PatrolBlade_" + x1 + (slow ? "_slow" : "");
            var pb = go.GetComponent<PatrolBlade>();
            var cfg = OjasPrefabFactory.Config<PatrolBladeConfig>("PatrolBladeConfig");
            pb.EditorSetup(x1 + cfg.radius, x2 - cfg.radius, y, Mathf.Clamp01(start), slow);
            EditorUtility.SetDirty(pb);
            PrefabUtility.RecordPrefabInstancePropertyModifications(pb);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        /// <summary>Dart shooter set in a wall face at (x, row); it fires left when left is true.</summary>
        static void DartShooterAt(Transform parent, float x, float row, bool left)
        {
            var go = Place("Obstacles/DartShooter", parent, new Vector3(x, row + 0.5f, 0f));
            go.name = "DartShooter_" + x;
            // Turned about Y, so the muzzle's +X (the firing direction) points left; sprites draw both sides.
            if (left) go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        /// <summary>
        /// Foreground fade room (GDD 7.4): a dark ruined-house front over rows y1..y2 between x1 and x2, drawn in front
        /// of the gameplay plane with no collider. It turns see-through while Ojas is inside.
        /// </summary>
        static void FadeRoom(Transform parent, float x1, float x2, float y1, float y2)
        {
            var go = OjasPrefabFactory.Child(parent, "FadeRoom_" + x1, new Vector3((x1 + x2) * 0.5f, (y1 + y2 + 1f) * 0.5f, 0f));
            float w = x2 - x1, h = y2 + 1f - y1;
            var trig = go.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(w - 0.4f, h);
            var walls = new List<SpriteRenderer>();
            Color dark = new Color(0.035f, 0.035f, 0.045f, 1f);
            // Front wall (stone fill), a roof beam on top and a broken doorway edge, all in front of Ojas.
            var front = OjasPrefabFactory.Sprite(go.transform, "Front", "VFX/VFX_White", Vector3.zero, OjasPrefabFactory.OrderVfx - 6, OjasPrefabFactory.SpriteUnlit);
            Vector2 fs = front.sprite.bounds.size;
            front.transform.localScale = new Vector3(w / fs.x, h / fs.y, 1f);
            front.color = dark;
            walls.Add(front);
            var beam = OjasPrefabFactory.Sprite(go.transform, "RoofBeam", "Terrain/Ledge_Beam", new Vector3(0f, h * 0.5f, 0f), OjasPrefabFactory.OrderVfx - 5, OjasPrefabFactory.WorldUnlit);
            beam.drawMode = SpriteDrawMode.Sliced;
            beam.size = new Vector2(w + 0.6f, beam.sprite.bounds.size.y);
            walls.Add(beam);
            var post = Prop(go.transform, "Props/Prop_Post", new Vector3(x1 + 0.2f, y1, 0f), new Vector2(1.2f, h / 3f), OjasPrefabFactory.OrderVfx - 5, new Color(0.02f, 0.02f, 0.03f));
            walls.Add(post);
            var room = go.AddComponent<ForegroundFadeRoom>();
            OjasPrefabFactory.SetArr(room, "walls", walls.ToArray());
        }

        /// <summary>A faint gold flicker: a soft glow with a few drifting motes, a clue to a secret nearby.</summary>
        static void Glint(Transform parent, float x, float y)
        {
            var go = OjasPrefabFactory.Child(parent, "Glint_" + x, new Vector3(x, y, 0f));
            OjasPrefabFactory.Loop(go.transform, "Flicker", Vector3.zero, "Secret_Glint",
                new VfxSpec { material = "VFX_GlowAdd", rate = 1.6f, lifetime = new Vector2(0.6f, 1.1f), speed = new Vector2(0f, 0.05f), size = new Vector2(0.9f, 1.4f),
                    colorA = new Color(1f, 0.72f, 0.3f, 0.35f), colorB = new Color(1f, 0.82f, 0.45f, 0.25f), radius = 0.2f, maxParticles = 3, sortingOrder = OjasPrefabFactory.OrderFeatures });
            OjasPrefabFactory.Loop(go.transform, "Motes", Vector3.zero, "Secret_Motes",
                new VfxSpec { material = "VFX_GlowDot", rate = 2f, lifetime = new Vector2(1.5f, 2.5f), speed = new Vector2(0.05f, 0.2f), size = new Vector2(0.05f, 0.1f),
                    colorA = new Color(1f, 0.8f, 0.4f, 0.9f), colorB = new Color(1f, 0.7f, 0.3f, 0.8f), radius = 0.8f, gravity = -0.01f, noise = 0.3f, maxParticles = 6,
                    sortingOrder = OjasPrefabFactory.OrderFeatures }, offOnLow: true);
        }

        /// <summary>Confines the follow camera to the built part of the level (eases near the edges).</summary>
        static void CameraBounds(float left, float right)
        {
            var go = GameObject.Find("CameraBounds") ?? new GameObject("CameraBounds");
            go.layer = OjasPrefabFactory.CameraBounds;
            var poly = go.GetComponent<PolygonCollider2D>();
            if (poly == null) poly = go.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.SetPath(0, new[] { new Vector2(left, -16f), new Vector2(right, -16f), new Vector2(right, 60f), new Vector2(left, 60f) });
            var cm = Object.FindFirstObjectByType<CinemachineCamera>();
            var confiner = cm.GetComponent<CinemachineConfiner2D>();
            if (confiner == null) confiner = cm.gameObject.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = poly;
            confiner.Damping = 0.4f;
            confiner.SlowingDistance = 2f;
        }

        /// <summary>A drifting strip of cloud wisps on the sky layer, in front of Rahu's eyes.</summary>
        static void Wisps(Transform sky, float y, float alpha, float speed, float scale)
        {
            var sr = OjasPrefabFactory.Sprite(sky, "CloudWisps", "Background/BG_Wisps", new Vector3(0f, y, 0f), -94, OjasPrefabFactory.SpriteUnlit);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(64f, 4f);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            sr.color = new Color(0.86f, 0.87f, 0.9f, alpha);
            var drift = sr.gameObject.AddComponent<DriftingStrip>();
            var so = new SerializedObject(drift);
            so.FindProperty("speed").floatValue = speed;
            so.FindProperty("tileWidth").floatValue = 16f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ systems, camera, background
        static void SetupSystems(Vector2 start, float maxX, List<Element> elements)
        {
            int orbs = 0, cages = 0, shards = 0;
            foreach (Element e in elements)
            {
                if (e.code == "o") orbs++;
                else if (e.code == "CAGE") cages++;
                else if (e.code == "*") shards++;
            }
            var ojas = GameObject.Find("Ojas");
            ojas.transform.position = start;
            var cmCam = Object.FindFirstObjectByType<CinemachineCamera>();
            cmCam.transform.position = new Vector3(start.x, start.y, -10f);
            Camera.main.transform.position = new Vector3(start.x, start.y, -10f);
            if (cmCam.GetComponent<CinemachineImpulseListener>() == null) cmCam.gameObject.AddComponent<CinemachineImpulseListener>();

            var systems = GameObject.Find("Systems");
            if (systems.GetComponent<HitStop>() == null) systems.AddComponent<HitStop>();
            if (systems.GetComponent<CameraShake>() == null) systems.AddComponent<CameraShake>();

            var lm = systems.GetComponent<LevelManager>();
            var so = new SerializedObject(lm);
            so.FindProperty("totalShards").intValue = shards;
            so.FindProperty("totalOrbs").intValue = orbs;
            so.FindProperty("totalSpirits").intValue = cages;
            so.FindProperty("levelTitle").stringValue = "First Shadows";
            so.FindProperty("levelNumber").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            ResultsScreenBuilder.Build(lm, NextScene);
            TouchControlsBuilder.AddToOpenScene();
            OjasJuiceSetup.AddToOpenScene(true, false, false); // dash on (player's choice); feel systems off (LevelAbilities)
            HealthSetup.AddToOpenScene(); // light energy bar (energy = health)
            MenuBuilder.AddPauseToOpenScene(); // Pause button + pause menu

            var pm = new SerializedObject(systems.GetComponent<PoolManager>());
            SerializedProperty pools = pm.FindProperty("vfxPools");
            var existing = new HashSet<Object>();
            for (int i = 0; i < pools.arraySize; i++) existing.Add(pools.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue);
            foreach (var (name, prewarm, max) in OjasPrefabFactory.PooledVfxList.Concat(Level02Prefabs.ExtraPools))
            {
                PooledVfx v = OjasPrefabFactory.Vfx(name);
                if (v == null || existing.Contains(v)) continue;
                pools.arraySize++;
                SerializedProperty e = pools.GetArrayElementAtIndex(pools.arraySize - 1);
                e.FindPropertyRelative("prefab").objectReferenceValue = v;
                e.FindPropertyRelative("prewarm").intValue = prewarm;
                e.FindPropertyRelative("maxSize").intValue = max;
            }
            pm.ApplyModifiedPropertiesWithoutUndo();

            // Quality presets: post-processing volume, the manager, and the shard screen flash.
            var vfxCfg = OjasPrefabFactory.Config<VfxConfig>("VfxConfig");
            var volGo = GameObject.Find("PostFX") ?? new GameObject("PostFX");
            var vol = volGo.GetComponent<UnityEngine.Rendering.Volume>();
            if (vol == null) vol = volGo.AddComponent<UnityEngine.Rendering.Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(OjasPrefabFactory.PostProfilePath);
            var acd = Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (acd != null) acd.renderPostProcessing = true;
            var qm = systems.GetComponent<QualityManager>();
            if (qm == null) qm = systems.AddComponent<QualityManager>();
            OjasPrefabFactory.Set(qm, "vfxConfig", vfxCfg);
            OjasPrefabFactory.Set(qm, "postVolume", vol);
            OjasPrefabFactory.Set(qm, "targetCamera", Camera.main);

            var flashGo = OjasPrefabFactory.Child(Camera.main.transform, "ScreenFlash", new Vector3(0f, 0f, 1f));
            var flashSr = flashGo.AddComponent<SpriteRenderer>();
            OjasPrefabFactory.Paint(flashSr, "VFX/VFX_White", 500, OjasPrefabFactory.SpriteUnlit);
            flashGo.transform.localScale = new Vector3(60f, 30f, 1f); // covers every aspect ratio at ortho size 6
            flashSr.enabled = false;
            var flash = flashGo.AddComponent<ScreenFlash>();
            OjasPrefabFactory.Set(flash, "config", vfxCfg);

            var kill = GameObject.Find("KillZone");
            kill.transform.position = new Vector3(maxX * 0.5f, -12f, 0f);
            kill.GetComponent<BoxCollider2D>().size = new Vector2(maxX + 60f, 4f);
        }

        /// <summary>Parallax layers, placed for the camera's start position (ParallaxLayer offsets them from there).</summary>
        static void Background(Vector2 cam)
        {
            var root = new GameObject("Background").transform;
            Material world = OjasPrefabFactory.WorldUnlit, unlit = OjasPrefabFactory.SpriteUnlit;

            var sky = Layer(root, "Sky", new Vector2(1f, 1f), true, new Vector3(cam.x, cam.y, 0f));
            var skySr = OjasPrefabFactory.Sprite(sky, "Gradient", "Background/BG_Sky", Vector3.zero, -100, world);
            skySr.transform.localScale = new Vector3(30f, 1.3f, 1f);
            var eyesAsset = AssetDatabase.LoadAssetAtPath<GameObject>(OjasPrefabFactory.Prefabs + "World/RahuEyes.prefab");
            // Not on the camera-locked sky layer: RahuEyes frames itself against the camera when a moment plays.
            var eyes = (GameObject)PrefabUtility.InstantiatePrefab(eyesAsset, root);
            eyes.transform.position = new Vector3(cam.x, cam.y + 3f, 0f);
            // Cloud wisps drifting in front of the eyes (still behind every other layer).
            Wisps(sky, 3.0f, 0.38f, 0.3f, 1.2f);
            Wisps(sky, 4.4f, 0.28f, -0.18f, 1f);
            foreach (var m in pendingEyesMoments) if (m != null) OjasPrefabFactory.Set(m, "eyes", eyes.GetComponent<RahuEyes>());
            pendingEyesMoments.Clear();

            Strip(root, "Far", "Background/BG_Far", new Vector2(0.9f, 0.85f), cam, -7.4f, 150f, -90, world, new Color(0.75f, 0.78f, 0.86f, 0.45f), 5f);
            Strip(root, "Mid", "Background/BG_Mid", new Vector2(0.75f, 0.7f), cam, -8.8f, 220f, -80, world, new Color(0.7f, 0.72f, 0.8f, 0.35f), 4f);
            Strip(root, "Near", "Background/BG_Near", new Vector2(0.5f, 0.5f), cam, -9.7f, 380f, -70, world, new Color(0.6f, 0.62f, 0.7f, 0.25f), 3f, 0.8f);
        }

        static Transform Layer(Transform root, string name, Vector2 factor, bool isSky, Vector3 pos)
        {
            var go = OjasPrefabFactory.Child(root, name, pos);
            var p = go.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(p);
            so.FindProperty("factor").vector2Value = factor;
            so.FindProperty("isSky").boolValue = isSky;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go.transform;
        }

        static void Strip(Transform root, string name, string sprite, Vector2 factor, Vector2 cam, float yOffset, float width, int order, Material mat, Color fog, float fogHeight, float scale = 1f)
        {
            // Left edge 30 units left of the start so the strip covers the whole level at this layer's speed.
            var layer = Layer(root, name, factor, false, new Vector3(cam.x - 30f + width * 0.5f, cam.y + yOffset, 0f));
            var sr = OjasPrefabFactory.Sprite(layer, "Strip", sprite, Vector3.zero, order, mat);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width / scale, sr.sprite.bounds.size.y);
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            var f = OjasPrefabFactory.Sprite(layer, "Fog", "Background/BG_Fog", new Vector3(0f, -0.5f, 0f), order + 2, OjasPrefabFactory.SpriteUnlit);
            f.drawMode = SpriteDrawMode.Tiled;
            f.size = new Vector2(width, fogHeight);
            f.color = fog;
        }

        static void Ambience(Transform parent)
        {
            // Camera-attached ambience, so it is always on screen: falling ash, rising embers, drifting leaves.
            Transform cam = Camera.main.transform;
            CameraBox(OjasPrefabFactory.Loop(cam, "Ash", new Vector3(0f, 0f, 10f), "Ambient_Ash",
                new VfxSpec { material = "VFX_GlowDot", rate = 6f, lifetime = new Vector2(5f, 8f), speed = new Vector2(0.1f, 0.4f), size = new Vector2(0.04f, 0.1f),
                    colorA = new Color(0.65f, 0.65f, 0.7f, 0.5f), colorB = new Color(1f, 0.55f, 0.25f, 0.6f), gravity = 0.01f, noise = 0.25f, maxParticles = 40, sortingOrder = OjasPrefabFactory.OrderVfx - 1 }), new Vector3(26f, 14f, 0.1f), 0f);
            CameraBox(OjasPrefabFactory.Loop(cam, "Embers", new Vector3(0f, -4f, 10f), "L2_Ambient_Embers",
                new VfxSpec { material = "VFX_GlowDot", rate = 4f, lifetime = new Vector2(4f, 7f), speed = new Vector2(0.2f, 0.5f), size = new Vector2(0.05f, 0.11f),
                    colorA = new Color(1f, 0.55f, 0.2f, 0.85f), colorB = new Color(1f, 0.75f, 0.35f, 0.8f), gravity = -0.03f, noise = 0.35f, maxParticles = 24, sortingOrder = OjasPrefabFactory.OrderVfx - 1 }), new Vector3(28f, 4f, 0.1f), 0f);
            var leaves = OjasPrefabFactory.Loop(cam, "Leaves", new Vector3(14f, 2f, 10f), "Ambient_Leaves",
                new VfxSpec { material = "VFX_Leaf", rate = 0.7f, lifetime = new Vector2(6f, 9f), speed = new Vector2(0.2f, 0.5f), size = new Vector2(0.18f, 0.3f),
                    colorA = new Color(0.08f, 0.08f, 0.09f, 0.9f), colorB = new Color(0.18f, 0.15f, 0.12f, 0.9f), gravity = 0.02f, rotation = 360f, spin = 90f, noise = 0.5f, maxParticles = 8,
                    sortingOrder = OjasPrefabFactory.OrderVfx - 1 }, offOnLow: true);
            CameraBox(leaves, new Vector3(2f, 12f, 0.1f), -0.9f); // enter from the right edge, blown left
            // Level 2: fine dust motes drifting in the air (soft, slow), off on Low quality.
            CameraBox(OjasPrefabFactory.Loop(cam, "Dust", new Vector3(0f, 0f, 10f), "L2_Ambient_Dust",
                new VfxSpec { material = "VFX_GlowDot", rate = 3f, lifetime = new Vector2(5f, 8f), speed = new Vector2(0.03f, 0.12f), size = new Vector2(0.03f, 0.06f),
                    colorA = new Color(0.95f, 0.9f, 0.8f, 0.35f), colorB = new Color(1f, 0.85f, 0.6f, 0.3f), noise = 0.2f, maxParticles = 30, sortingOrder = OjasPrefabFactory.OrderVfx - 1 }, offOnLow: true), new Vector3(26f, 14f, 0.1f), 0f);
        }

        /// <summary>Box emitter covering the view, with an optional constant wind (units/s, x).</summary>
        static void CameraBox(ParticleSystem ps, Vector3 size, float windX)
        {
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = size;
            sh.rotation = Vector3.zero;
            var main = ps.main;
            main.prewarm = true;
            if (Mathf.Approximately(windX, 0f)) return;
            var vol = ps.velocityOverLifetime;
            vol.enabled = true;
            vol.space = ParticleSystemSimulationSpace.World;
            vol.x = new ParticleSystem.MinMaxCurve(windX * 1.3f, windX * 0.7f);
            vol.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.05f);
            vol.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var guid = new GUID(AssetDatabase.AssetPathToGUID(ScenePath));
            int index = scenes.FindIndex(s => s.path == ScenePath);
            if (index >= 0 && scenes[index].guid == guid) return;
            if (index >= 0)
            {
                // A stale GUID: Unity keeps the old entry if only the GUID changes, so remove it first, then re-add.
                scenes.RemoveAt(index);
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            else
            {
                // Right after Level 1, so the scenes are in play order.
                int prev = scenes.FindIndex(s => s.path == PreviousScene);
                index = prev >= 0 ? prev + 1 : scenes.Count;
            }
            scenes.Insert(index, new EditorBuildSettingsScene(guid, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
