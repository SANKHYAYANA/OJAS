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
    /// Builds Level 1 from Docs/Levels/Level01_FirstLight_Layout.txt, one section at a time.
    ///
    /// Units: layout x is world x. A terrain "top" row r has its walkable surface at world y = r + 1; a single
    /// object in row r sits on y = r (its cell is r..r+1). Terrain is Sprite Shape (ruined stone with grass and
    /// vines) with a PolygonCollider2D built from the same outline. The parallax background (sky, far mountains,
    /// mid village and temples, near trees) uses the colour-restore shader, so it turns from grey to dawn colours
    /// when Diyas are lit.
    /// </summary>
    public static class Level01Builder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Levels/Level_01.unity";
        const string TemplateScene = "Assets/_Project/Scenes/Test_Movement.unity";
        const string LayoutPath = "Docs/Levels/Level01_FirstLight_Layout.txt";
        const string ShapePath = "Assets/_Project/Art/Sprites/Generated/Terrain/Terrain_Ruins.asset";
        const float TerrainBottom = -16f;
        const float LevelLength = 620f;

        struct Element { public string code; public float[] a; public int section; }

        [MenuItem("OJAS/Build/Level 01 - Section 1")]
        public static void BuildSection1() => Build(1, 1);

        /// <summary>Creates the Level_01 scene from the test scene's systems and builds sections first..last.</summary>
        public static string Build(int first, int last)
        {
            if (Application.isPlaying) return "Stop Play mode first.";
            if (EditorSceneManager.GetActiveScene().isDirty) return "The open scene has unsaved changes. Save it first.";

            pendingEyesMoments.Clear();
            List<Element> elements = Parse(out List<Vector2> sectionRanges);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.DeleteAsset(ScenePath);
            AssetDatabase.CopyAsset(TemplateScene, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (string n in new[] { "Greybox", "LevelObjects" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
            Camera cam = Camera.main;
            for (int i = cam.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(cam.transform.GetChild(i).gameObject);

            var level = new GameObject("Level").transform;
            var groups = new Dictionary<string, Transform>();
            foreach (string g in new[] { "Terrain", "Ledges", "Props", "Collectibles", "Diyas", "Lanterns", "Spirits", "Atmosphere", "Hazards", "Enemies" })
                groups[g] = OjasPrefabFactory.Child(level, g, Vector3.zero).transform;

            Vector2 start = Vector2.zero;
            float maxX = 0f;
            var heights = new Dictionary<int, float>(); // terrain surface per 1-unit column
            foreach (Element e in elements)
            {
                if (e.section < first || e.section > last) continue;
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
                    case "L": Ledge(groups["Ledges"], e.a[0], e.a[1], e.a[2] + 1f, e.section == 1); break;
                    case "O": start = new Vector2(e.a[0], e.a[1] + 0.5f); break;
                    case "o": Place("Collectibles/LightOrb", groups["Collectibles"], new Vector3(e.a[0], e.a[1] + 0.5f, 0f)); break;
                    case "D": Diya(groups["Diyas"], "World/Diya", e.a[0], e.a[1]); break;
                    case "G": Diya(groups["Diyas"], "World/GreatDiya", e.a[0], e.a[1]); break;
                    case "LANT": LanternRow(groups["Lanterns"], e.a[0], e.a[1], e.a[2], heights); break;
                    case "CAGE": Place("World/SpiritCage", groups["Spirits"], new Vector3(e.a[0], e.a[1], 0f)); break;
                    case "EYES": EyesMoment(groups["Atmosphere"], e.a[0], e.a[1]); break;
                    case "K": SpikesAt(groups["Hazards"], e.a[0], e.a[1], e.a[2]); break;
                    default: Debug.LogWarning($"[Level01Builder] '{e.code}' is not built yet (section {e.section})."); break;
                }
            }

            // Start of the level: ground continues off screen to the left, behind a ruined wall Ojas can't pass.
            if (first == 1 && heights.TryGetValue(0, out float startTop))
            {
                for (int x = -14; x < 0; x++) heights[x] = startTop;
                var wallL = OjasPrefabFactory.Child(groups["Terrain"], "StartWall", new Vector3(-0.5f, startTop, 0f));
                wallL.layer = OjasPrefabFactory.Ground;
                var boxL = wallL.AddComponent<BoxCollider2D>(); boxL.size = new Vector2(1f, 30f); boxL.offset = new Vector2(0f, 15f);
                Prop(groups["Props"], "Props/Prop_Pillar", new Vector3(-0.5f, startTop, 0f), new Vector2(1.6f, 1.7f), OjasPrefabFactory.OrderTerrain + 1, Color.black);
            }

            // Temporary end of the build: a closed temple gate with a hint sign; the camera stops before the
            // unfinished area (removed when the next section is built).
            float cameraRight = maxX + 8f;
            if (last < 5)
            {
                float endTop = heights.TryGetValue(Mathf.RoundToInt(maxX) - 1, out float t) ? t : 4f;
                for (int x = Mathf.RoundToInt(maxX); x < maxX + 10; x++) heights[x] = endTop;
                EndGate(groups["Props"], groups["Terrain"], maxX + 3.5f, endTop, last + 1);
                cameraRight = maxX + 9f;
            }

            TerrainShapes(groups["Terrain"], heights);
            Section1Decor(groups["Props"], heights);
            SetupSystems(start, scene.path);
            CameraBounds(-3f, cameraRight);
            Background(start);
            Ambience(groups["Atmosphere"]);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings();
            return $"Built sections {first}-{last} into {ScenePath}.";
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
                for (int i = 1; i < p.Length; i++) e.a[i - 1] = F(p[i]);
                // x parameters get the offset: a[0] always; a[1] for spans (E L F K M R W C % LANT HAND).
                e.a[0] += offset;
                if (e.a.Length > 1 && "E L F K M R W C % LANT HAND".Split(' ').Contains(e.code)) e.a[1] += offset;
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
            var ff = OjasPrefabFactory.Child(go.transform, "Fireflies", new Vector3(0f, 1.8f, 0f));
            var ps = ff.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f); main.startColor = new Color(1f, 0.8f, 0.35f, 0.9f);
            main.maxParticles = 8; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 2.5f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.8f;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.4f; noise.quality = ParticleSystemNoiseQuality.Low;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = ff.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(OjasPrefabFactory.Mats + "VFX_GlowDot.mat");
            r.sortingOrder = OjasPrefabFactory.OrderFeatures;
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

        /// <summary>Ruined-village dressing for Section 1 (behind the gameplay plane, lighter than the walkable black).</summary>
        static void Section1Decor(Transform props, Dictionary<int, float> heights)
        {
            Color back = new Color(0.14f, 0.14f, 0.17f);
            Color front = new Color(0.05f, 0.05f, 0.06f);
            float H(int x) => heights.TryGetValue(x, out float h) ? h : 0f;
            int o = OjasPrefabFactory.OrderProps;
            Prop(props, "Props/Prop_Tree", new Vector3(11f, H(11), 0f), new Vector2(1.1f, 1.1f), o, back);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(-2f, H(0), 0f), new Vector2(1.1f, 1.2f), o, back);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(40f, H(40), 0f), new Vector2(1.25f, 0.85f), o, back);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(47f, H(47), 0f), new Vector2(1.0f, 1.3f), o - 1, back * 1.15f);
            Prop(props, "Props/Prop_HouseRuin", new Vector3(55.5f, H(55), 0f), new Vector2(1.6f, 1.1f), o - 2, back * 1.3f);
            Prop(props, "Props/Prop_Tree", new Vector3(66f, H(66), 0f), new Vector2(1.3f, 1.2f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(83f, H(83), 0f), new Vector2(1.1f, 1.1f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(91f, H(91), 0f), new Vector2(1.1f, 1.3f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(98f, H(98), 0f), new Vector2(1.2f, 1.6f), o, back);
            Prop(props, "Props/Prop_Pillar", new Vector3(110f, H(110), 0f), new Vector2(1.2f, 1.6f), o, back);
            // Rubble in front of the gameplay plane (low, never hides a hazard), and half-hiding spirit cage 1.
            Prop(props, "Props/Prop_Rubble", new Vector3(19f, H(19), 0f), new Vector2(1f, 1f), OjasPrefabFactory.OrderTerrain + 2, front);
            Prop(props, "Props/Prop_Rubble", new Vector3(69.3f, H(69), 0f), new Vector2(0.9f, 1.4f), OjasPrefabFactory.OrderFeatures + 3, front);
            Prop(props, "Props/Prop_Rubble", new Vector3(87f, H(87), 0f), new Vector2(0.8f, 0.8f), OjasPrefabFactory.OrderTerrain + 2, front);
        }

        /// <summary>Closed temple gate at the end of the built sections, with a glowing "coming soon" plaque.</summary>
        static void EndGate(Transform props, Transform terrain, float x, float ground, int nextSection)
        {
            var gate = new GameObject("TempEndGate").transform;
            gate.SetParent(props, false);
            gate.position = new Vector3(x + 1.5f, ground, 0f);
            var art = OjasPrefabFactory.Sprite(gate, "Gate", "Props/Prop_TempleGate", Vector3.zero, OjasPrefabFactory.OrderTerrain + 1, OjasPrefabFactory.SpriteUnlit);
            art.color = Color.white;

            // Solid: Ojas stops at the doors.
            var wall = OjasPrefabFactory.Child(terrain, "TempEndWall", new Vector3(x - 1f, ground, 0f));
            wall.layer = OjasPrefabFactory.Ground;
            var box = wall.AddComponent<BoxCollider2D>(); box.size = new Vector2(1f, 30f); box.offset = new Vector2(0f, 15f);

            // Glowing plaque on the doors.
            var glow = OjasPrefabFactory.Sprite(gate, "SignGlow", "Features/Glow_Soft", new Vector3(0f, 2.6f, 0f), OjasPrefabFactory.OrderTerrain + 2, AssetDatabase.LoadAssetAtPath<Material>(OjasPrefabFactory.Mats + "VFX_GlowAdd.mat"));
            glow.transform.localScale = new Vector3(3.2f, 1.4f, 1f);
            glow.color = new Color(1f, 0.72f, 0.3f, 0.55f);
            var plaque = OjasPrefabFactory.Sprite(gate, "Sign", "Props/Sign_Plaque", new Vector3(0f, 2.6f, 0f), OjasPrefabFactory.OrderTerrain + 3, OjasPrefabFactory.SpriteUnlit);
            plaque.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            var textGo = OjasPrefabFactory.Child(gate, "SignText", new Vector3(0f, 2.6f, 0f));
            var text = textGo.AddComponent<TextMesh>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.text = "Section " + nextSection + "\ncoming soon";
            text.fontSize = 64;
            text.characterSize = 0.045f;
            text.lineSpacing = 0.9f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, 0.82f, 0.45f);
            var mr = textGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.sortingOrder = OjasPrefabFactory.OrderTerrain + 4;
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
        static void SetupSystems(Vector2 start, string scenePath)
        {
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
            so.FindProperty("totalShards").intValue = 3;
            so.ApplyModifiedPropertiesWithoutUndo();

            var pm = new SerializedObject(systems.GetComponent<PoolManager>());
            SerializedProperty pools = pm.FindProperty("vfxPools");
            var existing = new HashSet<Object>();
            for (int i = 0; i < pools.arraySize; i++) existing.Add(pools.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue);
            foreach (var (name, prewarm, max) in OjasPrefabFactory.PooledVfxList)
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

            var kill = GameObject.Find("KillZone");
            kill.transform.position = new Vector3(LevelLength * 0.5f, -12f, 0f);
            kill.GetComponent<BoxCollider2D>().size = new Vector2(LevelLength + 60f, 4f);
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
            // Falling ash, attached to the camera so it is always on screen (max 40 particles).
            var ash = OjasPrefabFactory.Child(Camera.main.transform, "Ash", new Vector3(0f, 0f, 10f));
            var ps = ash.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.65f, 0.7f, 0.5f), new Color(1f, 0.55f, 0.25f, 0.6f));
            main.gravityModifier = 0.01f; main.maxParticles = 40; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 6f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 14f, 0.1f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.3f; noise.quality = ParticleSystemNoiseQuality.Low;
            var r = ash.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(OjasPrefabFactory.Mats + "VFX_GlowDot.mat");
            r.sortingOrder = OjasPrefabFactory.OrderVfx - 1;
        }

        static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes) if (s.path == ScenePath) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
