using System;
using System.IO;
using Ojas.Systems;
using UnityEditor;
using UnityEngine;

namespace Ojas.EditorTools.Audio
{
    /// <summary>
    /// Synthesises the "Shadow" level music set (an original, dark, hollow ambient piece; no samples):
    ///  - Shadow_Dark_Layer: deep drone with slow beating, hollow wind, an eerie hum with vibrato, rare distant
    ///    metallic pings and far-off knocks, all through long echoes and a large reverb. Mostly near-silence.
    ///  - Shadow_Light_Layer: a warm, soft pad in the same key and length; AudioManager fades it in when a Diya is lit.
    /// Both are 2:00 seamless loops (the reverb tail is folded back into the start), 44.1 kHz stereo.
    /// Deterministic (fixed seed), so running it again gives the same files. The Classic tracks are never touched.
    /// </summary>
    public static class ShadowMusicGenerator
    {
        const string Dir = "Assets/_Project/Audio/Music/Shadow/";
        const string DarkFile = "Shadow_Dark_Layer.wav";
        const string LightFile = "Shadow_Light_Layer.wav";
        const string LibraryPath = "Assets/_Project/Data/Configs/SoundLibrary.asset";
        const int Rate = 44100;
        const float LoopSeconds = 120f;
        const float TailSeconds = 10f;
        const double TwoPi = Math.PI * 2.0;

        // D Phrygian-ish palette: D, Eb, F, G, A, Bb, C.
        const double D1 = 36.708, D2 = 73.416, A2 = 110.0, D3 = 146.83, Eb3 = 155.56, F3 = 174.61, Ab3 = 207.65, A3 = 220.0;

        [MenuItem("OJAS/Audio/Generate Shadow Music")]
        public static void Generate()
        {
            if (Application.isPlaying) { Debug.LogError("[ShadowMusicGenerator] Stop Play mode first."); return; }
            try
            {
                Directory.CreateDirectory(Dir);
                EditorUtility.DisplayProgressBar("Shadow music", "Dark layer", 0.1f);
                WriteWav(Dir + DarkFile, RenderDark());
                EditorUtility.DisplayProgressBar("Shadow music", "Light layer", 0.6f);
                WriteWav(Dir + LightFile, RenderLight());
            }
            finally { EditorUtility.ClearProgressBar(); }

            AssetDatabase.ImportAsset(Dir + DarkFile, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(Dir + LightFile, ImportAssetOptions.ForceUpdate);

            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib != null)
            {
                lib.shadowDarkLayer = AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + DarkFile);
                lib.shadowLightLayer = AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + LightFile);
                EditorUtility.SetDirty(lib);
                AssetDatabase.SaveAssets();
            }
            else Debug.LogError("[ShadowMusicGenerator] SoundLibrary not found at " + LibraryPath);
            Debug.Log("[ShadowMusicGenerator] Wrote " + Dir + DarkFile + " and " + LightFile + " (Classic music untouched).");
        }

        // ------------------------------------------------------------------ dark layer
        static float[][] RenderDark()
        {
            int n = (int)((LoopSeconds + TailSeconds) * Rate);
            var dryL = new float[n]; var dryR = new float[n];      // goes to reverb lightly
            var sendL = new float[n]; var sendR = new float[n];    // echo + heavy reverb
            var rnd = new System.Random(1771);

            // 1) Drone: D2 with a sub D1 and a quiet fifth; two detuned voices per note beat slowly.
            //    Harmonics are kept so phone speakers (no real bass) still hear it.
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Rate;
                double swell = 0.55 + 0.45 * Math.Sin(TwoPi * t / 40.0 - 1.2);          // 3 swells per loop
                double breathe = 0.85 + 0.15 * Math.Sin(TwoPi * t / 7.5);
                double sub = Math.Sin(TwoPi * D1 * t) * 0.35;
                double d2a = Partials(D2, t, 0.0), d2b = Partials(D2 + 0.17, t, 1.3);
                double fifth = Math.Sin(TwoPi * A2 * t + 0.4) * 0.08 * (0.5 + 0.5 * Math.Sin(TwoPi * t / 24.0));
                double v = (sub + (d2a + d2b) * 0.32 + fifth) * swell * breathe * 0.32;
                dryL[i] += (float)(v * 0.95); dryR[i] += (float)(v * 1.0);
                sendL[i] += (float)(v * 0.12); sendR[i] += (float)(v * 0.12);
            }

            // 2) Hollow wind: decorrelated noise through a slowly sweeping resonant band-pass.
            for (int ch = 0; ch < 2; ch++)
            {
                var f = new Svf();
                double seed = ch * 3.7;
                var dst = ch == 0 ? sendL : sendR;
                var dry = ch == 0 ? dryL : dryR;
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / Rate;
                    double centre = 330 + 220 * Math.Sin(TwoPi * t / 23.0 + seed) + 90 * Math.Sin(TwoPi * t / 9.1 + seed * 2);
                    double noise = rnd.NextDouble() * 2 - 1;
                    double bp = f.BandPass(noise, centre, 7.0);
                    double gust = Math.Pow(0.5 + 0.5 * Math.Sin(TwoPi * t / 17.0 + seed), 2.5);
                    double v = bp * (0.05 + 0.16 * gust);
                    dry[i] += (float)(v * 0.5);
                    dst[i] += (float)(v * 0.6);
                }
            }

            // 3) Eerie hum: a hollow "oo" voice that drifts between D3, Eb3 (semitone rub) and Ab3 (tritone).
            double[] humNotes = { D3, Eb3, D3, Ab3, D3, F3 };
            double phase = 0;
            var fA = new Svf(); var fB = new Svf();
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Rate;
                double phrase = t / 20.0;                       // a new phrase every 20 s
                int k = (int)phrase % humNotes.Length;
                double local = phrase - Math.Floor(phrase);
                double env = Math.Pow(Math.Sin(Math.PI * Smooth(0.08, 0.92, local)), 2.0); // swell in, fade out
                double vib = 1.0 + 0.004 * Math.Sin(TwoPi * 4.7 * t) * Smooth(0.3, 0.6, local);
                double freq = humNotes[k] * vib;
                phase += TwoPi * freq / Rate;
                // Soft pulse-ish source, then two formants (~400 Hz and ~800 Hz) for a hollow vowel.
                double src = Math.Sin(phase) + 0.5 * Math.Sin(2 * phase) + 0.33 * Math.Sin(3 * phase) + 0.25 * Math.Sin(4 * phase) + 0.2 * Math.Sin(5 * phase);
                double voice = fA.BandPass(src, 400, 5) + 0.6 * fB.BandPass(src, 820, 6);
                double v = voice * env * 0.09;
                double pan = 0.5 + 0.25 * Math.Sin(TwoPi * t / 31.0);
                dryL[i] += (float)(v * (1 - pan) * 0.6); dryR[i] += (float)(v * pan * 0.6);
                sendL[i] += (float)(v * (1 - pan)); sendR[i] += (float)(v * pan);
            }

            // 4) Distant metallic pings (inharmonic bell partials), sparse, panned, mostly echo.
            double[] pingNotes = { 587.3, 698.5, 622.3, 440.0, 523.3, 587.3, 466.2 };
            double[] ratios = { 1.0, 2.76, 5.40, 8.93 };
            double[] amps = { 1.0, 0.45, 0.22, 0.1 };
            double when = 6.0;
            int p = 0;
            while (when < LoopSeconds - 2)
            {
                double f0 = pingNotes[p++ % pingNotes.Length];
                double pan = 0.15 + 0.7 * rnd.NextDouble();
                double vol = 0.05 + 0.04 * rnd.NextDouble();
                int start = (int)(when * Rate), len = (int)(7.0 * Rate);
                for (int j = 0; j < len && start + j < n; j++)
                {
                    double t = (double)j / Rate;
                    double s = 0;
                    for (int q = 0; q < ratios.Length; q++) s += amps[q] * Math.Sin(TwoPi * f0 * ratios[q] * t) * Math.Exp(-t * (0.9 + q * 1.4));
                    s *= Math.Min(1.0, t * 400) * vol; // soft strike
                    sendL[start + j] += (float)(s * (1 - pan) * 1.3); sendR[start + j] += (float)(s * pan * 1.3);
                }
                when += 9 + rnd.NextDouble() * 8;
            }

            // 5) Far-off knocks: a dull low thump (sine drop + filtered noise), very rare.
            when = 27.0;
            var kf = new Svf();
            while (when < LoopSeconds - 2)
            {
                int count = rnd.Next(1, 3); // one knock or a pair
                for (int c = 0; c < count; c++)
                {
                    int start = (int)((when + c * 0.42) * Rate), len = (int)(0.6 * Rate);
                    double pan = 0.3 + 0.4 * rnd.NextDouble();
                    for (int j = 0; j < len && start + j < n; j++)
                    {
                        double t = (double)j / Rate;
                        double f = 95 * Math.Exp(-t * 9) + 48;
                        double thump = Math.Sin(TwoPi * f * t) * Math.Exp(-t * 11);
                        double knock = kf.BandPass(rnd.NextDouble() * 2 - 1, 260, 3) * Math.Exp(-t * 35);
                        double s = (thump * 0.5 + knock * 0.6) * 0.22;
                        sendL[start + j] += (float)(s * (1 - pan)); sendR[start + j] += (float)(s * pan);
                        dryL[start + j] += (float)(s * (1 - pan) * 0.3); dryR[start + j] += (float)(s * pan * 0.3);
                    }
                }
                when += 26 + rnd.NextDouble() * 14;
            }

            // Effects: ping-pong echo on the send, then everything into a large dark reverb.
            Echo(sendL, sendR, 0.62, 0.93, 0.42, 2200);
            var wetL = new float[n]; var wetR = new float[n];
            for (int i = 0; i < n; i++) { wetL[i] = dryL[i] * 0.35f + sendL[i]; wetR[i] = dryR[i] * 0.35f + sendR[i]; }
            new Reverb(0.92f, 0.45f).Process(wetL, wetR);

            var outL = new float[n]; var outR = new float[n];
            for (int i = 0; i < n; i++)
            {
                outL[i] = dryL[i] * 0.75f + sendL[i] * 0.25f + wetL[i] * 0.9f;
                outR[i] = dryR[i] * 0.75f + sendR[i] * 0.25f + wetR[i] * 0.9f;
            }
            HighPass(outL, 28); HighPass(outR, 28);
            return Finish(outL, outR, 0.7f); // ~ -19 dB RMS, close to the Classic layer
        }

        // ------------------------------------------------------------------ light layer
        static float[][] RenderLight()
        {
            int n = (int)((LoopSeconds + TailSeconds) * Rate);
            var L = new float[n]; var R = new float[n];
            // Warm D-major colour over the dark drone: D3, A3, F#4, A4, with slow chorus and gentle tremolo.
            double[] notes = { D3, A3, 369.99, 440.0, 293.66 };
            double[] lvl = { 0.32, 0.26, 0.17, 0.12, 0.14 };
            for (int v = 0; v < notes.Length; v++)
            {
                double pan = 0.25 + 0.5 * v / (notes.Length - 1);
                for (int voice = 0; voice < 3; voice++)
                {
                    double det = (voice - 1) * 0.0035; // chorus
                    double ph = voice * 1.7 + v;
                    double ph2 = 0;
                    for (int i = 0; i < n; i++)
                    {
                        double t = (double)i / Rate;
                        double f = notes[v] * (1 + det + 0.0015 * Math.Sin(TwoPi * 0.13 * t + ph));
                        ph2 += TwoPi * f / Rate;
                        double s = Math.Sin(ph2) + 0.18 * Math.Sin(2 * ph2) + 0.05 * Math.Sin(3 * ph2);
                        double env = 0.6 + 0.4 * Math.Sin(TwoPi * t / (30.0 + v * 7) + v);
                        double trem = 0.9 + 0.1 * Math.Sin(TwoPi * 0.4 * t + ph);
                        double o = s * lvl[v] * env * trem * 0.12;
                        L[i] += (float)(o * (1 - pan)); R[i] += (float)(o * pan);
                    }
                }
            }
            // Soft shimmer: high sine glints that fade in and out.
            var rnd = new System.Random(4242);
            double when = 3;
            double[] glint = { 1174.7, 1318.5, 1480.0, 1760.0 };
            while (when < LoopSeconds - 2)
            {
                double f = glint[rnd.Next(glint.Length)];
                double pan = rnd.NextDouble();
                int start = (int)(when * Rate), len = (int)(4 * Rate);
                for (int j = 0; j < len && start + j < n; j++)
                {
                    double t = (double)j / Rate;
                    double s = Math.Sin(TwoPi * f * t) * Math.Sin(Math.PI * t / 4.0) * 0.025;
                    L[start + j] += (float)(s * (1 - pan)); R[start + j] += (float)(s * pan);
                }
                when += 4 + rnd.NextDouble() * 5;
            }
            var wetL = (float[])L.Clone(); var wetR = (float[])R.Clone();
            new Reverb(0.9f, 0.3f).Process(wetL, wetR);
            for (int i = 0; i < n; i++) { L[i] = L[i] * 0.6f + wetL[i] * 0.8f; R[i] = R[i] * 0.6f + wetR[i] * 0.8f; }
            HighPass(L, 60); HighPass(R, 60);
            return Finish(L, R, 0.5f);
        }

        // ------------------------------------------------------------------ helpers
        static double Partials(double f, double t, double ph)
        {
            double w = TwoPi * f * t + ph;
            return Math.Sin(w) + 0.5 * Math.Sin(2 * w + 0.3) + 0.28 * Math.Sin(3 * w + 0.7) + 0.12 * Math.Sin(4 * w + 1.1);
        }

        static double Smooth(double a, double b, double x)
        {
            double t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }

        /// <summary>Chamberlin state-variable filter (band-pass), stable for these frequencies.</summary>
        sealed class Svf
        {
            double low, band;
            public double BandPass(double x, double freq, double q)
            {
                double f = 2 * Math.Sin(Math.PI * Math.Min(freq, Rate / 6.0) / Rate);
                double high = x - low - band / q;
                band += f * high;
                low += f * band;
                return band;
            }
        }

        static void Echo(float[] l, float[] r, double timeL, double timeR, double feedback, double lowpassHz)
        {
            int dl = (int)(timeL * Rate), dr = (int)(timeR * Rate);
            var bl = new float[dl]; var br = new float[dr];
            int il = 0, ir = 0;
            double a = Math.Exp(-TwoPi * lowpassHz / Rate), lpL = 0, lpR = 0;
            for (int i = 0; i < l.Length; i++)
            {
                float outL = bl[il], outR = br[ir];
                lpL = outR * (1 - a) + lpL * a; // ping-pong: right feeds left
                lpR = outL * (1 - a) + lpR * a;
                bl[il] = (float)(l[i] + lpL * feedback);
                br[ir] = (float)(r[i] + lpR * feedback);
                l[i] += outL * 0.7f; r[i] += outR * 0.7f;
                if (++il >= dl) il = 0;
                if (++ir >= dr) ir = 0;
            }
        }

        static void HighPass(float[] x, double hz)
        {
            double a = Math.Exp(-TwoPi * hz / Rate), lp = 0;
            for (int i = 0; i < x.Length; i++) { lp = x[i] * (1 - a) + lp * a; x[i] = (float)(x[i] - lp); }
        }

        /// <summary>Folds the tail into the start (seamless loop), soft-limits and normalises to the given peak.</summary>
        static float[][] Finish(float[] l, float[] r, float peak)
        {
            int loop = (int)(LoopSeconds * Rate), tail = l.Length - loop;
            var oL = new float[loop]; var oR = new float[loop];
            Array.Copy(l, oL, loop); Array.Copy(r, oR, loop);
            // Seamless wrap: the first seconds crossfade (equal power) from "what plays after the loop end" to the
            // real start. So sample 0 continues exactly from the last sample, and echo/reverb tails carry over.
            for (int i = 0; i < tail; i++)
            {
                double g = (double)i / tail;
                float fadeIn = (float)Math.Sin(g * Math.PI * 0.5), fadeOut = (float)Math.Cos(g * Math.PI * 0.5);
                oL[i] = l[i] * fadeIn + l[loop + i] * fadeOut;
                oR[i] = r[i] * fadeIn + r[loop + i] * fadeOut;
            }
            float max = 1e-6f;
            for (int i = 0; i < loop; i++)
            {
                oL[i] = (float)Math.Tanh(oL[i] * 1.2) / 1.2f; oR[i] = (float)Math.Tanh(oR[i] * 1.2) / 1.2f;
                max = Math.Max(max, Math.Max(Math.Abs(oL[i]), Math.Abs(oR[i])));
            }
            float g2 = peak / max;
            for (int i = 0; i < loop; i++) { oL[i] *= g2; oR[i] *= g2; }
            return new[] { oL, oR };
        }

        static void WriteWav(string path, float[][] ch)
        {
            int n = ch[0].Length;
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = n * 2 * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' }); w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataBytes);
                for (int i = 0; i < n; i++)
                {
                    w.Write((short)Mathf.Clamp(Mathf.RoundToInt(ch[0][i] * 32767f), -32768, 32767));
                    w.Write((short)Mathf.Clamp(Mathf.RoundToInt(ch[1][i] * 32767f), -32768, 32767));
                }
            }
        }

        /// <summary>Freeverb-style reverb: 8 damped combs + 4 all-passes per channel (right channel slightly offset).</summary>
        sealed class Reverb
        {
            static readonly int[] CombTunings = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
            static readonly int[] AllTunings = { 556, 441, 341, 225 };
            const int Spread = 23;
            readonly float feedback, damp;
            public Reverb(float roomSize, float damping) { feedback = roomSize; damp = damping; }

            public void Process(float[] l, float[] r)
            {
                Channel(l, 0); Channel(r, Spread);
            }

            void Channel(float[] x, int spread)
            {
                int nc = CombTunings.Length, na = AllTunings.Length;
                var cb = new float[nc][]; var ci = new int[nc]; var cs = new float[nc];
                var ab = new float[na][]; var ai = new int[na];
                for (int k = 0; k < nc; k++) cb[k] = new float[CombTunings[k] + spread];
                for (int k = 0; k < na; k++) ab[k] = new float[AllTunings[k] + spread];
                for (int i = 0; i < x.Length; i++)
                {
                    float input = x[i] * 0.015f, o = 0f;
                    for (int k = 0; k < nc; k++)
                    {
                        float y = cb[k][ci[k]];
                        cs[k] = y * (1 - damp) + cs[k] * damp;
                        cb[k][ci[k]] = input + cs[k] * feedback;
                        if (++ci[k] >= cb[k].Length) ci[k] = 0;
                        o += y;
                    }
                    for (int k = 0; k < na; k++)
                    {
                        float b = ab[k][ai[k]];
                        ab[k][ai[k]] = o + b * 0.5f;
                        o = b - o;
                        if (++ai[k] >= ab[k].Length) ai[k] = 0;
                    }
                    x[i] = o * 3f;
                }
            }
        }

        [MenuItem("OJAS/Audio/Music Set: Shadow (Play mode)")]
        static void UseShadow() { if (AudioManager.Instance != null) AudioManager.Instance.CurrentMusicSet = MusicSet.Shadow; else Debug.LogWarning("Enter Play mode first."); }

        [MenuItem("OJAS/Audio/Music Set: Classic (Play mode)")]
        static void UseClassic() { if (AudioManager.Instance != null) AudioManager.Instance.CurrentMusicSet = MusicSet.Classic; else Debug.LogWarning("Enter Play mode first."); }
    }
}
