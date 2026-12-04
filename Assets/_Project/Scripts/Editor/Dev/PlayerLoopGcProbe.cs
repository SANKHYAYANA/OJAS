using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Ojas.EditorTools.Dev
{
    /// <summary>
    /// Editor-only: measures GC allocation inside PlayerLoop (the game) per frame, separate from the Editor's
    /// own loop, by reading the Profiler's recorded frames as they arrive. Start() turns the Profiler on;
    /// Stop() returns a report with the worst frames and the markers that allocated in them.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayerLoopGcProbe
    {
        const string AutoKey = "Ojas.PlayerLoopGcProbe.Auto";

        static PlayerLoopGcProbe()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(AutoKey, false)) return;
                SessionState.SetBool(AutoKey, false);
                Start();
            };
        }

        /// <summary>Starts the probe by itself when Play mode is next entered (no tool call during the run).</summary>
        public static void ArmForNextPlay() => SessionState.SetBool(AutoKey, true);

        static bool running;
        static int nextFrame;
        static int frames, framesWithGc;
        static long totalGc, worstGc;
        static int worstFrame = -1;
        static readonly Dictionary<string, long> byMarker = new Dictionary<string, long>();
        static readonly List<int> children = new List<int>();

        public static void Start()
        {
            frames = framesWithGc = 0; totalGc = worstGc = 0; worstFrame = -1; byMarker.Clear();
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            ProfilerDriver.enabled = true;
            nextFrame = -1;
            if (!running) EditorApplication.update += Poll;
            running = true;
        }

        public static string Stop()
        {
            Poll();
            if (running) EditorApplication.update -= Poll;
            running = false;
            ProfilerDriver.enabled = false;
            var sb = new StringBuilder();
            sb.AppendFormat("PlayerLoop GC: {0} of {1} frames allocated; total {2} B; worst {3} B (frame {4})", framesWithGc, frames, totalGc, worstGc, worstFrame);
            var list = new List<KeyValuePair<string, long>>(byMarker);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < list.Count && i < 12; i++) sb.AppendFormat("\n  {0}: {1} B", list[i].Key, list[i].Value);
            return sb.ToString();
        }

        public static string Status() => $"running={running} frames={frames} withGc={framesWithGc} total={totalGc} next={nextFrame} first={ProfilerDriver.firstFrameIndex} last={ProfilerDriver.lastFrameIndex}";

        static void Poll()
        {
            int first = ProfilerDriver.firstFrameIndex, last = ProfilerDriver.lastFrameIndex;
            if (last < 0) return;
            if (nextFrame < first) nextFrame = first;
            for (; nextFrame <= last; nextFrame++)
            {
                using (var view = ProfilerDriver.GetHierarchyFrameDataView(nextFrame, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnGcMemory, false))
                {
                    if (view == null || !view.valid) continue;
                    int root = view.GetRootItemID();
                    children.Clear();
                    view.GetItemChildren(root, children);
                    int loop = -1;
                    for (int i = 0; i < children.Count; i++) if (view.GetItemName(children[i]) == "PlayerLoop") { loop = children[i]; break; }
                    if (loop < 0) continue;
                    frames++;
                    long gc = (long)view.GetItemColumnDataAsFloat(loop, HierarchyFrameDataView.columnGcMemory);
                    if (gc <= 0) continue;
                    framesWithGc++;
                    totalGc += gc;
                    if (gc > worstGc) { worstGc = gc; worstFrame = nextFrame; }
                    Collect(view, loop, "");
                }
            }
        }

        // Adds the allocation of the deepest markers that allocate (their own GC, not their children's).
        static void Collect(HierarchyFrameDataView view, int id, string path)
        {
            var kids = new List<int>();
            view.GetItemChildren(id, kids);
            long own = (long)view.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnGcMemory);
            string name = view.GetItemName(id);
            string here = path.Length == 0 ? name : (name == "GC.Alloc" ? path : path + " > " + name);
            long childSum = 0;
            foreach (int k in kids)
            {
                long g = (long)view.GetItemColumnDataAsFloat(k, HierarchyFrameDataView.columnGcMemory);
                if (g <= 0) continue;
                if (view.GetItemName(k) == "GC.Alloc") continue;
                childSum += g;
                Collect(view, k, here);
            }
            long self = own - childSum;
            if (self > 0)
            {
                // Keep the last 3 path parts so the key is readable.
                string[] parts = here.Split(new[] { " > " }, System.StringSplitOptions.None);
                string key = parts.Length <= 3 ? here : string.Join(" > ", parts, parts.Length - 3, 3);
                byMarker.TryGetValue(key, out long v);
                byMarker[key] = v + self;
            }
        }
    }
}
