using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Ojas.EditorTools.Build
{
    /// <summary>
    /// One click: the Android player settings OJAS needs (CLAUDE.md "Quality settings", GDD 12).
    /// Landscape only (both ways round, never portrait), full screen edge to edge with the UI kept in the safe area,
    /// not resizable (split-screen would squash the view), IL2CPP + ARM64, Medium code stripping, Vulkan with GLES3 fallback.
    /// The scene list is left alone except that the Prototype scene is added first if missing (untick it for a release).
    /// </summary>
    public static class AndroidBuildSettings
    {
        const string Prototype = "Assets/_Project/Scenes/Prototype/Prototype.unity";

        [MenuItem("OJAS/Build/Apply Android Settings")]
        public static void Apply()
        {
            if (Application.isPlaying) { Debug.LogError("[AndroidBuildSettings] Stop Play mode first."); return; }
            var android = NamedBuildTarget.Android;

            // Orientation: landscape only. Auto-rotation between the two landscape sides (phone held either way).
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.useAnimatedAutorotation = true;

            // Screen: full screen, any phone shape up to 2.4:1 (21.6:9), drawn under the notch (UI uses SafeAreaFitter).
            PlayerSettings.Android.fullscreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.resizeableActivity = false;
            PlayerSettings.Android.maxAspectRatio = 2.4f;
            PlayerSettings.Android.optimizedFramePacing = true;

            // Code: IL2CPP + ARM64, Medium stripping (CLAUDE.md).
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);

            // Graphics: Vulkan first, OpenGL ES 3 for older phones.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

            // Min Android 8.0 would be needed for short haptic taps; 7.1 still works (falls back to plain vibrate).
            if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel25)
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;

            // Scenes: the Prototype goes first if it isn't listed, so a test build opens straight into the dash playground.
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool hasProto = false;
            foreach (var s in scenes) if (s.path == Prototype) hasProto = true;
            if (!hasProto && System.IO.File.Exists(Prototype))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(Prototype, true)); // test builds open the Prototype first
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[AndroidBuildSettings] Android settings applied: landscape only, full screen, IL2CPP ARM64, Medium stripping.");
        }
    }
}
