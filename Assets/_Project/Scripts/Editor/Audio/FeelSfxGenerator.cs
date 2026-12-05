using System;
using System.IO;
using Ojas.Systems;
using UnityEditor;
using UnityEngine;

namespace Ojas.EditorTools.Audio
{
    /// <summary>
    /// Synthesises the dash and feel sound effects (mono, 44.1 kHz, short) into Audio/SFX/Generated/Feel and adds them
    /// to the SoundLibrary. Import rules make them Decompress On Load + ADPCM + mono. Deterministic (fixed seed).
    /// </summary>
    public static class FeelSfxGenerator
    {
        const int Rate = 44100;
        const string Dir = "Assets/_Project/Audio/SFX/Generated/Feel/";
        const string LibraryPath = "Assets/_Project/Data/Configs/SoundLibrary.asset";

        [MenuItem("OJAS/Audio/Generate Dash and Feel SFX")]
        public static void Generate()
        {
            if (Application.isPlaying) { Debug.LogError("[FeelSfxGenerator] Stop Play mode first."); return; }
            Directory.CreateDirectory(Dir);
            var rng = new System.Random(4242);

            Make(GameSound.DashWhoosh, "Sfx_DashWhoosh", Whoosh(rng), 0.85f, new Vector2(0.97f, 1.03f));
            Make(GameSound.DashHit, "Sfx_DashHit", Hit(rng), 0.95f, new Vector2(0.96f, 1.04f));
            Make(GameSound.DashReady, "Sfx_DashReady", Ting(), 0.45f, new Vector2(1f, 1f));
            Make(GameSound.ComboStep, "Sfx_ComboStep", Arpeggio(), 0.6f, new Vector2(1f, 1f));
            Make(GameSound.FlowStart, "Sfx_FlowStart", Shimmer(rng), 0.55f, new Vector2(1f, 1f));
            Make(GameSound.RhythmJump, "Sfx_RhythmJump", Boing(), 0.5f, new Vector2(1f, 1f));
            Make(GameSound.DashBonk, "Sfx_DashBonk", Bonk(rng), 0.8f, new Vector2(0.95f, 1.05f));

            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib != null) { EditorUtility.SetDirty(lib); AssetDatabase.SaveAssets(); }
            Debug.Log("[FeelSfxGenerator] 7 dash/feel sounds generated and assigned.");
        }

        static void Make(GameSound id, string file, float[] samples, float volume, Vector2 pitch)
        {
            string path = Dir + file + ".wav";
            Normalize(samples, 0.89f);
            WriteWav(path, samples);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);

            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib == null) { Debug.LogError("[FeelSfxGenerator] SoundLibrary not found at " + LibraryPath); return; }
            SoundDef def = null;
            foreach (var d in lib.sounds) if (d != null && d.id == id) { def = d; break; }
            if (def == null)
            {
                def = new SoundDef { id = id };
                var list = new System.Collections.Generic.List<SoundDef>(lib.sounds) { def };
                lib.sounds = list.ToArray();
            }
            def.clips = new[] { clip };
            def.volume = volume;
            def.pitchRange = pitch;
            EditorUtility.SetDirty(lib);
        }

        // ------------------------------------------------------------------ sounds
        static float[] Buffer(float seconds) => new float[(int)(seconds * Rate)];

        // Air rushing past: band-passed noise sweeping up then down, plus a soft low thump at the start.
        static float[] Whoosh(System.Random rng)
        {
            float[] x = Buffer(0.32f);
            var bp = new Svf();
            for (int i = 0; i < x.Length; i++)
            {
                float t = i / (float)Rate, u = t / 0.32f;
                float cutoff = Mathf.Lerp(700f, 3200f, Mathf.Sin(Mathf.Min(u * 1.6f, 1f) * Mathf.PI * 0.5f)) * (1f - 0.45f * u);
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Pow(1f - u, 1.6f);
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float air = bp.BandPass(n, cutoff, 1.6f) * env * 1.6f;
                float thump = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 30f) * 0.6f;
                x[i] = air + thump;
            }
            return x;
        }

        // Dash hit: a punchy drop, a noise crack and a bright metallic ring (the "light" cutting through).
        static float[] Hit(System.Random rng)
        {
            float[] x = Buffer(0.38f);
            double ph = 0;
            for (int i = 0; i < x.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 60f + 160f * Mathf.Exp(-t * 28f);
                ph += 2.0 * Math.PI * f / Rate;
                float body = (float)Math.Sin(ph) * Mathf.Exp(-t * 14f);
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 90f) * 0.8f;
                float ring = (Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2637f * t) * 0.3f
                              + Mathf.Sin(2f * Mathf.PI * 3951f * t) * 0.15f) * Mathf.Exp(-t * 11f) * 0.55f;
                x[i] = body + crack + ring;
            }
            return x;
        }

        // Ready: a soft high bell, two partials.
        static float[] Ting()
        {
            float[] x = Buffer(0.45f);
            for (int i = 0; i < x.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * 9f);
                x[i] = (Mathf.Sin(2f * Mathf.PI * 1568f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * 3920f * t) * Mathf.Exp(-t * 10f)) * env;
            }
            return x;
        }

        // Combo milestone: a quick rising bell arpeggio (C6 E6 G6).
        static float[] Arpeggio()
        {
            float[] x = Buffer(0.55f);
            float[] notes = { 1046.5f, 1318.5f, 1568f };
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * 0.06f * Rate);
                for (int i = start; i < x.Length; i++)
                {
                    float t = (i - start) / (float)Rate;
                    float env = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t * (7f + k));
                    x[i] += (Mathf.Sin(2f * Mathf.PI * notes[k] * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * notes[k] * 2.01f * t)) * env * 0.6f;
                }
            }
            return x;
        }

        // Flow: a warm rising shimmer (three detuned voices sweeping up an octave, with a breath of air).
        static float[] Shimmer(System.Random rng)
        {
            float[] x = Buffer(0.8f);
            double p1 = 0, p2 = 0, p3 = 0;
            var hp = new Svf();
            for (int i = 0; i < x.Length; i++)
            {
                float t = i / (float)Rate, u = t / 0.8f;
                float f = 523f * Mathf.Pow(2f, Mathf.SmoothStep(0f, 1f, u));
                p1 += 2.0 * Math.PI * f / Rate; p2 += 2.0 * Math.PI * f * 1.006 / Rate; p3 += 2.0 * Math.PI * f * 1.5 / Rate;
                float env = Mathf.Sin(Mathf.Min(u * 2.2f, 1f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - u, 1.3f);
                float trem = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 11f * t);
                float tone = (float)(Math.Sin(p1) + Math.Sin(p2) + 0.4 * Math.Sin(p3)) * 0.4f;
                float air = hp.BandPass((float)(rng.NextDouble() * 2.0 - 1.0), 5000f, 0.7f) * 0.35f;
                x[i] = (tone + air) * env * trem;
            }
            return x;
        }

        // Rhythm jump: a short springy "boing" (pitch bends up with a little vibrato).
        static float[] Boing()
        {
            float[] x = Buffer(0.2f);
            double ph = 0;
            for (int i = 0; i < x.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 330f + 260f * (1f - Mathf.Exp(-t * 30f)) + 18f * Mathf.Sin(2f * Mathf.PI * 32f * t);
                ph += 2.0 * Math.PI * f / Rate;
                float env = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t * 18f);
                x[i] = (float)(Math.Sin(ph) + 0.3 * Math.Sin(ph * 2.0)) * env;
            }
            return x;
        }

        // Dash into a wall: a dull padded thud.
        static float[] Bonk(System.Random rng)
        {
            float[] x = Buffer(0.25f);
            double ph = 0;
            var lp = new Svf();
            for (int i = 0; i < x.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 70f + 70f * Mathf.Exp(-t * 35f);
                ph += 2.0 * Math.PI * f / Rate;
                float thud = (float)Math.Sin(ph) * Mathf.Exp(-t * 22f);
                float knock = lp.LowPass((float)(rng.NextDouble() * 2.0 - 1.0), 900f, 0.8f) * Mathf.Exp(-t * 45f) * 1.4f;
                x[i] = thud + knock;
            }
            return x;
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Chamberlin state-variable filter.</summary>
        sealed class Svf
        {
            float low, band;
            void Step(float input, float cutoff, float q)
            {
                float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(cutoff, Rate * 0.2f) / Rate);
                low += f * band;
                float high = input - low - band / q;
                band += f * high;
            }
            public float BandPass(float input, float cutoff, float q) { Step(input, cutoff, q); return band; }
            public float LowPass(float input, float cutoff, float q) { Step(input, cutoff, q); return low; }
        }

        static void Normalize(float[] x, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < x.Length; i++) max = Mathf.Max(max, Mathf.Abs(x[i]));
            float g = peak / max;
            int fade = Mathf.Min(x.Length / 4, Rate / 200); // 5 ms fade-out: no click at the end
            for (int i = 0; i < x.Length; i++)
            {
                x[i] *= g;
                int fromEnd = x.Length - 1 - i;
                if (fromEnd < fade) x[i] *= fromEnd / (float)fade;
            }
        }

        static void WriteWav(string path, float[] x)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = x.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataBytes);
                for (int i = 0; i < x.Length; i++) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(x[i] * 32767f), -32768, 32767));
            }
        }
    }
}
