using Ojas.Player;
using Ojas.Systems;
using Ojas.UI.HUD;
using Ojas.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Ojas.EditorTools.Build.OjasPrefabFactory;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// Round-2 "feel" setup: the Divine Dash (GDD 5.5) and the feel systems (orb magnet, flow, combo, bounce rhythm).
    /// Builds the dash VFX and the ghost material, adds the components to the Ojas prefab, builds the combo HUD prefab,
    /// and (per scene) adds the camera zoom punch, the HUD, the pools and a LevelAbilities switch object.
    /// Safe to run again. Called from OJAS/Build/Prefabs (prefab part) and the level builders (scene part).
    /// </summary>
    public static class OjasJuiceSetup
    {
        const string OjasPath = Prefabs + "Player/Ojas.prefab";
        const string ComboPath = Prefabs + "UI/ComboHUD.prefab";
        const string AbilitiesName = "LevelAbilities";

        static readonly Color Gold = new Color(1f, 0.76f, 0.29f), WarmWhite = new Color(1f, 0.95f, 0.8f);
        static readonly Color Ember = new Color(1f, 0.55f, 0.18f);

        [MenuItem("OJAS/Build/Dash and Feel (prefabs)")]
        public static void BuildAssets()
        {
            if (Application.isPlaying) { Debug.LogError("[OjasJuiceSetup] Stop Play mode first."); return; }
            Materials();
            VfxPrefabs();
            UpgradePlayer();
            BuildComboHud();
            EditorUtility.SetDirty(Config<VfxConfig>("VfxConfig"));
            AssetDatabase.SaveAssets();
            Debug.Log("[OjasJuiceSetup] Dash and feel prefabs built.");
        }

        [MenuItem("OJAS/Build/Dash and Feel (add to open scene)")]
        static void AddToOpenSceneMenu()
        {
            if (Application.isPlaying) { Debug.LogError("[OjasJuiceSetup] Stop Play mode first."); return; }
            AddToOpenScene(false, false, false);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("OJAS/Dev/Unlock Dash and Feel (Play mode)")]
        static void DevUnlock()
        {
            if (!Application.isPlaying) { Debug.LogError("[OjasJuiceSetup] Enter Play mode first."); return; }
            if (OjasAbilities.Instance == null) { Debug.LogError("[OjasJuiceSetup] No OjasAbilities in the scene."); return; }
            OjasAbilities.Instance.SetDashUnlocked(true);
            Debug.Log("[OjasJuiceSetup] Dash unlocked for this play session (feel systems follow the scene's LevelAbilities).");
        }

        // ------------------------------------------------------------------ assets
        static void Materials()
        {
            string path = Mats + "Sprite_Silhouette.mat";
            Shader sh = Shader.Find("OJAS/Sprite Silhouette");
            if (sh == null) { Debug.LogError("[OjasJuiceSetup] Shader 'OJAS/Sprite Silhouette' not found."); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            EditorUtility.SetDirty(m);
        }

        /// <summary>Pool sizes for the new effects (also listed in OjasPrefabFactory.PooledVfxList).</summary>
        static void VfxPrefabs()
        {
            Color warm = WarmWhite, gold = Gold;
            // Dash start: an expanding gold ring and a flash.
            Pooled("VFX_DashBurst", S("VFX_GlowDot", 16, 0, V(0.22f, 0.28f), V(6f, 7f), V(0.08f, 0.16f), gold, warm).With(radius: 0.25f, edge: true),
                ("Flash", S("VFX_GlowAdd", 1, 0, V(0.1f, 0.12f), V(0, 0), V(1.7f, 1.9f), warm, gold)));
            // Dash hit: hot sparks and a flash.
            Pooled("VFX_DashHit", S("VFX_Spark", 10, 0, V(0.15f, 0.3f), V(6f, 10f), V(0.25f, 0.4f), warm, gold).With(radius: 0.15f, stretch: true),
                ("Flash", S("VFX_GlowAdd", 1, 0, V(0.1f, 0.12f), V(0, 0), V(1.9f, 2.1f), Color.white, warm)));
            // Dash kill: golden shards, a ring and a big flash (on top of the enemy's own death smoke).
            Pooled("VFX_DashKill", S("VFX_Shard", 12, 0, V(0.35f, 0.6f), V(5f, 9f), V(0.25f, 0.42f), warm, gold).With(radius: 0.2f, gravity: 0.6f, stretch: true),
                ("Ring", S("VFX_GlowDot", 18, 0, V(0.3f, 0.4f), V(7f, 8f), V(0.1f, 0.18f), gold, warm).With(radius: 0.3f, edge: true)),
                ("Flash", S("VFX_GlowAdd", 1, 0, V(0.14f, 0.16f), V(0, 0), V(2.8f, 3f), warm, gold)));
            // Dash ready: a soft glint over the body.
            Pooled("VFX_DashReady", S("VFX_GlowAdd", 1, 0, V(0.18f, 0.2f), V(0, 0), V(1.1f, 1.2f), new Color(1f, 0.85f, 0.5f, 0.7f), gold).With(radius: 0.01f),
                ("Glints", S("VFX_GlowDot", 6, 0, V(0.25f, 0.4f), V(1f, 2f), V(0.05f, 0.1f), warm, gold).With(radius: 0.45f, edge: true)));
            // Dash into a wall: a dull bonk of grey-gold sparks and dust.
            Pooled("VFX_DashBonk", S("VFX_Spark", 7, 0, V(0.12f, 0.22f), V(3f, 6f), V(0.15f, 0.25f), Color.white, new Color(0.8f, 0.7f, 0.5f)).With(radius: 0.15f, stretch: true),
                ("Dust", S("VFX_Smoke", 4, 0, V(0.3f, 0.5f), V(0.5f, 1.2f), V(0.25f, 0.4f), new Color(0.55f, 0.53f, 0.5f, 0.5f), new Color(0.45f, 0.43f, 0.4f, 0.4f)).With(radius: 0.2f, rotation: 360f)));
            // Rhythm jump: a flat gold ring at the feet.
            Pooled("VFX_RhythmRing", S("VFX_GlowDot", 14, 0, V(0.22f, 0.3f), V(4f, 4.5f), V(0.06f, 0.12f), gold, Ember).With(radius: 0.2f, edge: true));
        }

        // ------------------------------------------------------------------ player
        static void UpgradePlayer()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(OjasPath);
            try
            {
                var controller = root.GetComponent<OjasController>();
                var input = root.GetComponent<InputReader>();
                var energy = root.GetComponent<OjasEnergy>();
                var face = root.GetComponent<OjasFace>();
                var visuals = root.GetComponent<OjasVisuals>();
                var cfg = AssetDatabase.LoadAssetAtPath<OjasConfig>(Configs + "OjasConfig.asset");
                if (controller == null || input == null || face == null || visuals == null || cfg == null)
                {
                    Debug.LogError("[OjasJuiceSetup] Ojas prefab is missing a core component (controller, input, face, visuals) or OjasConfig. Run OJAS/Build/Knight Player first.");
                    return;
                }

                var abilities = Get<OjasAbilities>(root);
                Set(abilities, "config", cfg); Set(abilities, "controller", controller); Set(abilities, "input", input);

                var attack = Get<DashAttack>(root);
                Set(attack, "config", cfg); Set(attack, "controller", controller); Set(attack, "abilities", abilities); Set(attack, "energy", energy);
                SetMask(attack, "hitLayers", (1 << Hazard) | (1 << Breakable));
                Set(attack, "hitVfx", Vfx("VFX_DashHit")); Set(attack, "killVfx", Vfx("VFX_DashKill"));

                Transform facing = root.transform.Find("Visual/Flip/Facing");
                var ghosts = Get<DashGhosts>(root);
                Set(ghosts, "controller", controller); Set(ghosts, "abilities", abilities);
                Set(ghosts, "body", facing != null ? facing.Find("Body")?.GetComponent<SpriteRenderer>() : null);
                Set(ghosts, "eyes", facing != null ? facing.Find("Eyes")?.GetComponent<SpriteRenderer>() : null);
                Set(ghosts, "ghostMaterial", Mat("Sprite_Silhouette"));

                // Speed lines: thin stretched streaks around the body, emitting only while dashing.
                Transform oldLines = root.transform.Find("SpeedLines");
                if (oldLines != null) Object.DestroyImmediate(oldLines.gameObject);
                var lines = Loop(root.transform, "SpeedLines", Vector3.zero, "Ojas_SpeedLines",
                    S("VFX_Spark", 0, 110f, V(0.1f, 0.16f), V(0f, 0.2f), V(0.07f, 0.12f), new Color(1f, 0.92f, 0.7f, 0.8f), new Color(1f, 0.7f, 0.3f, 0.6f)).With(radius: 0.55f, stretch: true, max: 20, order: 8));
                var linesMain = lines.main; linesMain.playOnAwake = false;
                var linesRenderer = lines.GetComponent<ParticleSystemRenderer>(); linesRenderer.velocityScale = 0.08f; linesRenderer.lengthScale = 2f;

                var fx = Get<DashEffects>(root);
                Set(fx, "controller", controller); Set(fx, "abilities", abilities); Set(fx, "attack", attack);
                Set(fx, "burstVfx", Vfx("VFX_DashBurst")); Set(fx, "readyVfx", Vfx("VFX_DashReady")); Set(fx, "bonkVfx", Vfx("VFX_DashBonk"));
                Set(fx, "speedLines", lines);

                // Flow: foot sparks (off on Low).
                Transform oldSparks = root.transform.Find("FlowSparks");
                if (oldSparks != null) Object.DestroyImmediate(oldSparks.gameObject);
                var sparks = Loop(root.transform, "FlowSparks", new Vector3(0f, -0.5f, 0f), "Ojas_FlowSparks",
                    S("VFX_Spark", 0, 16f, V(0.15f, 0.3f), V(1.5f, 3f), V(0.06f, 0.12f), new Color(1f, 0.9f, 0.6f, 0.9f), Gold).With(radius: 0.3f, gravity: 1.2f, cone: 35f, stretch: true, max: 8, order: 9), offOnLow: true);
                var sparksMain = sparks.main; sparksMain.playOnAwake = false;

                var flow = Get<FlowState>(root);
                Set(flow, "controller", controller); Set(flow, "face", face); Set(flow, "abilities", abilities);
                Transform trail = root.transform.Find("Trail");
                Set(flow, "trail", trail != null ? trail.GetComponent<ParticleSystem>() : null);
                Set(flow, "footSparks", sparks);

                var magnet = Get<OrbMagnet>(root);
                Set(magnet, "controller", controller); Set(magnet, "energy", energy); Set(magnet, "abilities", abilities);

                var rhythm = Get<RhythmFeedback>(root);
                Set(rhythm, "controller", controller); Set(rhythm, "ringVfx", Vfx("VFX_RhythmRing"));

                Set(visuals, "abilities", abilities);
                Set(face, "abilities", abilities);

                PrefabUtility.SaveAsPrefabAsset(root, OjasPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static T Get<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        // ------------------------------------------------------------------ combo HUD
        static void BuildComboHud()
        {
            var go = new GameObject("ComboHUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var safe = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(go.transform, false);
            safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            safe.gameObject.AddComponent<Ojas.UI.SafeAreaFitter>();

            // Top-centre, under any top HUD; the pop root scales around the label's centre.
            var pop = new GameObject("Pop", typeof(RectTransform));
            var popRt = (RectTransform)pop.transform;
            popRt.SetParent(safe, false);
            popRt.anchorMin = popRt.anchorMax = new Vector2(0.5f, 1f);
            popRt.pivot = new Vector2(0.5f, 0.5f);
            popRt.anchoredPosition = new Vector2(0f, -170f);
            popRt.sizeDelta = new Vector2(360f, 140f);

            var labelGo = new GameObject("Label", typeof(RectTransform));
            var labelRt = (RectTransform)labelGo.transform;
            labelRt.SetParent(popRt, false);
            labelRt.anchorMin = Vector2.zero; labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;
            var text = labelGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 96;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.color = new Color(1f, 0.86f, 0.5f, 0f);
            text.text = "×2";
            var shadow = labelGo.AddComponent<Outline>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(4f, -4f);

            var combo = go.AddComponent<ComboCounter>();
            Set(combo, "label", text);
            Set(combo, "popRoot", popRt);
            Save(go, ComboPath);
        }

        // ------------------------------------------------------------------ scenes
        /// <summary>
        /// Adds the dash/feel scene parts to the open scene: zoom punch on the follow camera, the combo HUD, the new
        /// effect pools, and a LevelAbilities object. Flags are written only when the object is new or
        /// <paramref name="overwriteFlags"/> is set, so a level's ticked boxes survive a rebuild.
        /// </summary>
        public static void AddToOpenScene(bool dash, bool feel, bool overwriteFlags)
        {
            var cm = Object.FindFirstObjectByType<CinemachineCamera>();
            if (cm == null) Debug.LogError("[OjasJuiceSetup] No CinemachineCamera in the scene; no zoom punch.");
            else if (cm.GetComponent<CameraZoomPunch>() == null) cm.gameObject.AddComponent<CameraZoomPunch>();

            var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ComboPath);
            if (hudPrefab == null) { BuildAssets(); hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ComboPath); }
            if (GameObject.Find("ComboHUD") == null && hudPrefab != null) PrefabUtility.InstantiatePrefab(hudPrefab);

            var abilitiesGo = GameObject.Find(AbilitiesName);
            bool isNew = abilitiesGo == null;
            if (isNew) abilitiesGo = new GameObject(AbilitiesName);
            var la = abilitiesGo.GetComponent<LevelAbilities>();
            if (la == null) { la = abilitiesGo.AddComponent<LevelAbilities>(); isNew = true; }
            if (isNew || overwriteFlags)
            {
                var so = new SerializedObject(la);
                so.FindProperty("dashUnlocked").boolValue = dash;
                so.FindProperty("feelSystems").boolValue = feel;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var pmComp = Object.FindFirstObjectByType<PoolManager>();
            if (pmComp == null) { Debug.LogError("[OjasJuiceSetup] No PoolManager in the scene; dash effects won't play."); return; }
            var pm = new SerializedObject(pmComp);
            SerializedProperty pools = pm.FindProperty("vfxPools");
            foreach (var (name, prewarm, max) in PooledVfxList)
            {
                PooledVfx v = Vfx(name);
                if (v == null) continue;
                bool found = false;
                for (int i = 0; i < pools.arraySize && !found; i++)
                    found = pools.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == v;
                if (found) continue;
                pools.arraySize++;
                SerializedProperty e = pools.GetArrayElementAtIndex(pools.arraySize - 1);
                e.FindPropertyRelative("prefab").objectReferenceValue = v;
                e.FindPropertyRelative("prewarm").intValue = prewarm;
                e.FindPropertyRelative("maxSize").intValue = max;
            }
            pm.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
