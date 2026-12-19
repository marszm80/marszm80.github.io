using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>全程序化音频：5 首场景 BGM、引擎 / 漂移 / 风声循环、以及漂移、氮气、金币、冲线等音效。</summary>
    public static class AudioHooks
    {
        private const int SR = 32000;
        private static Transform root;
        private static AudioSource bgm, sfx, engine, drift, wind;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static string currentSong = "";
        private static bool ready, loopsReady;
        private static float engineSmooth;
        // 静态增益层：音乐 / 音效音量滑杆（暂停面板）+ 暂停闪避（-6dB）
        public static float MusicGain = 0.85f;
        public static float SfxGain = 0.9f;
        private static float duck = 1f, duckTarget = 1f;

        public static void Init(GameObject host)
        {
            if (ready) return;
            var go = new GameObject("AudioDirector");
            go.transform.SetParent(host.transform, false);
            root = go.transform;
            bgm = MakeSource("BGM", 0.5f, true);
            sfx = MakeSource("SFX", 0.72f, false);
            engine = MakeSource("Engine", 0f, true);
            drift = MakeSource("Drift", 0f, true);
            wind = MakeSource("Wind", 0f, true);
            ready = true;
        }

        private static AudioSource MakeSource(string name, float vol, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.volume = vol;
            s.spatialBlend = 0f;
            s.priority = loop ? 64 : 128;
            return s;
        }

        public static void SetMusicGain(float v)
        {
            MusicGain = Mathf.Clamp01(v);
            ApplyVolumes();
        }

        public static void SetSfxGain(float v)
        {
            SfxGain = Mathf.Clamp01(v);
        }

        /// <summary>暂停 / 结算时音乐与环境音闪避到约 -6dB。</summary>
        public static void SetDucked(bool on)
        {
            duckTarget = on ? 0.5f : 1f;
        }

        public static void UpdateDuck(float dt)
        {
            if (!ready) return;
            duck = Mathf.MoveTowards(duck, duckTarget, dt * 4.5f);
            ApplyVolumes();
        }

        private static void ApplyVolumes()
        {
            if (!ready) return;
            bgm.volume = 0.5f * MusicGain * duck;
        }

        private static void EnsureLoops()
        {
            if (loopsReady || !ready) return;
            loopsReady = true;
            engine.clip = MakeEngineLoop();
            drift.clip = MakeDriftLoop();
            wind.clip = MakeWindLoop();
            engine.Play(); drift.Play(); wind.Play();
        }

        /// <summary>浏览器自动播放策略要求用户手势后才能出声：每次点击 / 按键都尝试唤醒。</summary>
        public static void Nudge()
        {
            if (!ready) return;
            EnsureLoops();
            if (bgm.clip != null && !bgm.isPlaying) bgm.Play();
            if (engine.clip != null && !engine.isPlaying) engine.Play();
            if (drift.clip != null && !drift.isPlaying) drift.Play();
            if (wind.clip != null && !wind.isPlaying) wind.Play();
        }

        public static void PlaySong(string id)
        {
            if (!ready) return;
            EnsureLoops();
            if (currentSong == id && bgm.clip != null)
            {
                if (!bgm.isPlaying) bgm.Play();
                return;
            }
            currentSong = id;
            if (!clips.TryGetValue("song:" + id, out var clip))
            {
                clip = MakeSong(id);
                if (clip != null) clips["song:" + id] = clip;
            }
            if (clip == null) return;
            bgm.clip = clip;
            bgm.volume = 0.5f * MusicGain * duck;
            bgm.loop = true;
            bgm.Play();
        }

        public static void Sfx(string name)
        {
            if (!ready) return;
            if (!clips.TryGetValue("sfx:" + name, out var clip))
            {
                clip = MakeSfx(name);
                if (clip == null) return;
                clips["sfx:" + name] = clip;
            }
            sfx.pitch = 0.97f + Random.value * 0.06f;
            sfx.PlayOneShot(clip, Mathf.Clamp01(SfxGain * duck));
        }

        public static void Beep(float freq, float dur) { Sfx("ui"); }

        /// <summary>每帧更新引擎 / 漂移 / 风噪循环。</summary>
        public static void Tick(float dt, float speedPct, bool boosting, bool drifting, float driftTier, bool silent)
        {
            if (!ready) return;
            EnsureLoops();
            speedPct = Mathf.Clamp01(speedPct);
            engineSmooth = Mathf.Lerp(engineSmooth, speedPct, 1f - Mathf.Exp(-dt * 6f));
            float sg = SfxGain * duck;
            if (silent)
            {
                engine.volume = Mathf.Lerp(engine.volume, 0f, 1f - Mathf.Exp(-dt * 6f));
                drift.volume = Mathf.Lerp(drift.volume, 0f, 1f - Mathf.Exp(-dt * 10f));
                wind.volume = Mathf.Lerp(wind.volume, 0f, 1f - Mathf.Exp(-dt * 10f));
                return;
            }
            float eVol = (engineSmooth < 0.02f ? 0.05f : 0.10f + engineSmooth * 0.12f + (boosting ? 0.05f : 0f)) * sg;
            engine.volume = Mathf.Lerp(engine.volume, eVol, 1f - Mathf.Exp(-dt * 8f));
            engine.pitch = 0.62f + engineSmooth * 1.5f + (boosting ? 0.22f : 0f);
            drift.volume = Mathf.Lerp(drift.volume, (drifting ? 0.26f + driftTier * 0.07f : 0f) * sg, 1f - Mathf.Exp(-dt * 14f));
            drift.pitch = 0.9f + driftTier * 0.24f + engineSmooth * 0.2f;
            float wVol = (Mathf.Clamp01((engineSmooth - 0.4f) * 0.36f) + (boosting ? 0.15f : 0f)) * sg;
            wind.volume = Mathf.Lerp(wind.volume, wVol, 1f - Mathf.Exp(-dt * 5f));
            wind.pitch = 0.7f + engineSmooth * 0.6f;
        }

        // ==================== 合成基础 ====================
        private static float Tanh(float x)
        {
            if (x > 6f) return 1f;
            if (x < -6f) return -1f;
            float e = Mathf.Exp(2f * x);
            return (e - 1f) / (e + 1f);
        }

        private static float Rand(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return ((s & 0xFFFFFF) / 8388607.5f) - 1f;
        }

        private static float MidiF(float midi) => 440f * Mathf.Pow(2f, (midi - 69f) / 12f);

        // wave: 0 sine, 1 triangle, 2 soft square, 3 soft saw, 4 pluck, 5 bell(FM)
        private static float Osc(float phase, float freq, int wave)
        {
            float x = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case 0: return Mathf.Sin(2f * Mathf.PI * x);
                case 1: return 4f * Mathf.Abs(x - 0.5f) - 1f;
                case 2: return Tanh(Mathf.Sin(2f * Mathf.PI * x) * 2.8f) * 0.9f;
                case 3:
                    {
                        float s = 0f, h = 1f;
                        for (int k = 1; k <= 5; k++)
                        {
                            if (k * freq > SR * 0.42f) break;
                            s += Mathf.Sin(2f * Mathf.PI * x * k) / k * h;
                            h *= 0.7f;
                        }
                        return s * 1.5f;
                    }
                case 4: return Mathf.Sin(2f * Mathf.PI * x) + 0.42f * Mathf.Sin(4f * Mathf.PI * x) + 0.18f * Mathf.Sin(6f * Mathf.PI * x);
                case 5: return Mathf.Sin(2f * Mathf.PI * x + 1.5f * Mathf.Sin(4f * Mathf.PI * x));
                default: return Mathf.Sin(2f * Mathf.PI * x);
            }
        }

        private static void AddNote(float[] buf, float startSec, float durSec, float freq, float amp, int wave, float attack = 0.006f, float decay = 2.4f, float release = 0.025f)
        {
            int start = (int)(startSec * SR);
            int n = (int)(durSec * SR);
            if (n <= 0 || start >= buf.Length) return;
            if (start < 0) start = 0;
            int end = Mathf.Min(buf.Length, start + n);
            for (int i = start; i < end; i++)
            {
                float t = (i - start) / (float)SR;
                float rel = (end - i) / (float)SR;
                float env = Mathf.Min(1f, t / Mathf.Max(0.0005f, attack)) * Mathf.Exp(-decay * t);
                if (rel < release) env *= rel / release;
                buf[i] += Osc(freq * t, freq, wave) * env * amp;
            }
        }

        private static void AddKick(float[] buf, float startSec, float amp)
        {
            int start = (int)(startSec * SR);
            int n = (int)(0.28f * SR);
            float phase = 0f;
            for (int i = 0; i < n && start + i < buf.Length; i++)
            {
                if (start + i < 0) continue;
                float t = i / (float)SR;
                float f = 44f + 115f * Mathf.Exp(-t * 26f);
                phase += f / SR;
                float env = Mathf.Exp(-t * 11f) * Mathf.Min(1f, t / 0.002f);
                buf[start + i] += Mathf.Sin(2f * Mathf.PI * phase) * env * amp;
            }
        }

        private static void AddNoise(float[] buf, float startSec, float durSec, float amp, float decay, int seed, float toneHz = 0f, float toneMix = 0f)
        {
            uint s = (uint)(seed * 2654435761u + 12345u);
            if (s == 0u) s = 1u;
            int start = (int)(startSec * SR);
            int n = (int)(durSec * SR);
            float prev = 0f;
            for (int i = 0; i < n && start + i < buf.Length; i++)
            {
                float r = Rand(ref s);
                float hp = r - prev * 0.55f;
                prev = r;
                if (start + i < 0) continue;
                float t = i / (float)SR;
                float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / 0.0015f);
                float v = hp * 0.75f;
                if (toneHz > 0f) v = v * (1f - toneMix) + Mathf.Sin(2f * Mathf.PI * toneHz * t) * toneMix;
                buf[start + i] += v * env * amp;
            }
        }

        private static void AddSweep(float[] buf, float startSec, float durSec, float f0, float f1, float amp, int wave, float curve = 1f)
        {
            int start = (int)(startSec * SR);
            int n = (int)(durSec * SR);
            float phase = 0f;
            for (int i = 0; i < n && start + i < buf.Length; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, Mathf.Pow(t, curve));
                phase += f / SR;
                float env = Mathf.Min(1f, t * 40f) * Mathf.Pow(1f - t, 0.6f);
                buf[start + i] += Osc(phase, f, wave) * env * amp;
            }
        }

        private static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSfx(string name, float dur, System.Action<float[]> fill)
        {
            int n = Mathf.Max(1, (int)(dur * SR));
            var buf = new float[n];
            fill(buf);
            float peak = 0f;
            for (int i = 0; i < n; i++) { float a = Mathf.Abs(buf[i]); if (a > peak) peak = a; }
            float g = peak > 0.001f ? Mathf.Min(2.6f, 0.88f / peak) : 1f;
            for (int i = 0; i < n; i++) buf[i] = Tanh(buf[i] * g);
            return MakeClip("sfx_" + name, buf);
        }

        // ==================== 音效定义 ====================
        private static AudioClip MakeSfx(string name)
        {
            switch (name)
            {
                case "ui":
                    return BuildSfx(name, 0.14f, b => { AddNote(b, 0f, 0.07f, 880f, 0.45f, 1, 0.002f, 38f); AddNote(b, 0.02f, 0.09f, 1320f, 0.28f, 0, 0.002f, 30f); });
                case "count":
                    return BuildSfx(name, 0.22f, b => { AddNote(b, 0f, 0.2f, 520f, 0.6f, 1, 0.003f, 12f); AddNote(b, 0f, 0.16f, 1040f, 0.2f, 0, 0.003f, 18f); });
                case "go":
                    return BuildSfx(name, 0.5f, b => { AddNote(b, 0f, 0.45f, 784f, 0.55f, 2, 0.004f, 5.5f); AddNote(b, 0f, 0.45f, 1046f, 0.4f, 1, 0.004f, 5f); AddNote(b, 0.02f, 0.4f, 1568f, 0.3f, 0, 0.004f, 7f); });
                case "perfect":
                    {
                        float[] notes = { 72, 76, 79, 84, 88 };
                        return BuildSfx(name, 0.75f, b =>
                        {
                            for (int i = 0; i < notes.Length; i++) AddNote(b, i * 0.065f, 0.45f, MidiF(notes[i]), 0.36f, 5, 0.004f, 6f);
                            AddNoise(b, 0.05f, 0.4f, 0.12f, 7f, 31);
                            AddSweep(b, 0f, 0.3f, 400f, 1600f, 0.12f, 0, 0.7f);
                        });
                    }
                case "lap":
                    {
                        int[] notes = { 76, 79, 84 };
                        return BuildSfx(name, 0.6f, b => { for (int i = 0; i < notes.Length; i++) AddNote(b, i * 0.085f, 0.5f, MidiF(notes[i]), 0.4f, 5, 0.004f, 5f); });
                    }
                case "final":
                    {
                        int[] notes = { 72, 76, 79, 84, 88, 91 };
                        return BuildSfx(name, 0.9f, b =>
                        {
                            for (int i = 0; i < notes.Length; i++) AddNote(b, i * 0.075f, 0.5f, MidiF(notes[i]), 0.36f, 5, 0.004f, 5f);
                            AddNote(b, 0.45f, 0.5f, MidiF(84), 0.3f, 2, 0.004f, 4f);
                        });
                    }
                case "finish":
                    {
                        int[] notes = { 72, 76, 79, 84, 88, 91, 96 };
                        return BuildSfx(name, 1.8f, b =>
                        {
                            for (int i = 0; i < notes.Length; i++) AddNote(b, i * 0.085f, 0.6f, MidiF(notes[i]), 0.34f, 5, 0.004f, 4.2f);
                            float tEnd = notes.Length * 0.085f + 0.05f;
                            AddNote(b, tEnd, 1.1f, MidiF(72), 0.24f, 2, 0.01f, 1.6f);
                            AddNote(b, tEnd, 1.1f, MidiF(79), 0.22f, 2, 0.01f, 1.6f);
                            AddNote(b, tEnd, 1.1f, MidiF(84), 0.22f, 2, 0.01f, 1.6f);
                            AddNote(b, tEnd, 1.1f, MidiF(88), 0.18f, 5, 0.01f, 2.0f);
                            AddNoise(b, tEnd, 0.8f, 0.1f, 4f, 77);
                        });
                    }
                case "boost":
                    return BuildSfx(name, 0.55f, b =>
                    {
                        AddSweep(b, 0f, 0.5f, 170f, 560f, 0.5f, 3, 0.6f);
                        AddNoise(b, 0f, 0.5f, 0.34f, 4.5f, 11);
                        AddKick(b, 0f, 0.4f);
                    });
                case "nitro":
                    return BuildSfx(name, 0.85f, b =>
                    {
                        AddSweep(b, 0f, 0.8f, 120f, 760f, 0.55f, 3, 0.55f);
                        AddSweep(b, 0.05f, 0.65f, 900f, 2400f, 0.2f, 2, 0.7f);
                        AddNoise(b, 0f, 0.8f, 0.4f, 3.4f, 23);
                        AddKick(b, 0f, 0.55f);
                    });
                case "pad":
                    return BuildSfx(name, 0.4f, b =>
                    {
                        AddSweep(b, 0f, 0.34f, 480f, 1300f, 0.42f, 0, 0.7f);
                        AddNoise(b, 0f, 0.3f, 0.3f, 9f, 41);
                        AddNote(b, 0.16f, 0.22f, 1568f, 0.3f, 5, 0.003f, 12f);
                    });
                case "coin":
                    return BuildSfx(name, 0.36f, b =>
                    {
                        AddNote(b, 0f, 0.12f, 1318.5f, 0.4f, 5, 0.002f, 16f);
                        AddNote(b, 0.075f, 0.28f, 1760f, 0.42f, 5, 0.002f, 13f);
                    });
                case "drift":
                    return BuildSfx(name, 0.3f, b =>
                    {
                        AddNoise(b, 0f, 0.26f, 0.4f, 10f, 53, 1300f, 0.35f);
                        AddSweep(b, 0f, 0.18f, 700f, 1100f, 0.2f, 0, 0.8f);
                    });
                case "tier1":
                    return BuildSfx(name, 0.3f, b => { AddSweep(b, 0f, 0.24f, 660f, 990f, 0.42f, 1, 0.8f); AddNote(b, 0.1f, 0.2f, 1318f, 0.22f, 5, 0.003f, 12f); });
                case "tier2":
                    return BuildSfx(name, 0.42f, b => { AddSweep(b, 0f, 0.32f, 780f, 1560f, 0.45f, 2, 0.8f); AddNote(b, 0.14f, 0.28f, 1760f, 0.28f, 5, 0.003f, 10f); AddNoise(b, 0.05f, 0.3f, 0.2f, 10f, 61); });
                case "nitrofull":
                    {
                        int[] notes = { 79, 84, 88, 93 };
                        return BuildSfx(name, 0.72f, b =>
                        {
                            for (int i = 0; i < notes.Length; i++) AddNote(b, i * 0.07f, 0.5f, MidiF(notes[i]), 0.4f, 5, 0.003f, 5.2f);
                            AddSweep(b, 0f, 0.26f, 880f, 2600f, 0.16f, 0, 0.6f);
                            AddNoise(b, 0.04f, 0.34f, 0.1f, 8f, 91);
                        });
                    }
                case "hit":
                    return BuildSfx(name, 0.35f, b =>
                    {
                        AddSweep(b, 0f, 0.28f, 190f, 55f, 0.7f, 1, 0.6f);
                        AddNoise(b, 0f, 0.24f, 0.5f, 16f, 71);
                    });
                default:
                    return BuildSfx(name, 0.12f, b => { AddNote(b, 0f, 0.1f, 700f, 0.4f, 1, 0.002f, 26f); });
            }
        }

        // ==================== 循环音 ====================
        private static AudioClip MakeEngineLoop()
        {
            int n = SR / 2;
            var buf = new float[n];
            const float f0 = 54f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float v = 0f, h = 1f;
                for (int k = 1; k <= 8; k++)
                {
                    v += Mathf.Sin(2f * Mathf.PI * f0 * k * t + k * 0.4f) * h / k;
                    h *= 0.78f;
                }
                float pulse = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 22f * t);
                buf[i] = v * 0.34f * pulse;
            }
            return MakeClip("loop_engine", buf);
        }

        private static AudioClip MakeDriftLoop()
        {
            int n = SR * 2 / 5;
            var buf = new float[n];
            uint s = 20250101u;
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float r = Rand(ref s);
                float hp = r - prev;
                prev = r;
                float sq = Mathf.Sin(2f * Mathf.PI * (1100f * t + 0.4f * Mathf.Sin(2f * Mathf.PI * 30f * t)));
                buf[i] = hp * 0.34f + sq * 0.16f;
            }
            return MakeClip("loop_drift", buf);
        }

        private static AudioClip MakeWindLoop()
        {
            int n = SR * 4 / 5;
            var buf = new float[n];
            uint s = 778899u;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float r = Rand(ref s);
                lp = lp * 0.965f + r * 0.035f;
                buf[i] = lp * 2.6f * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 5f * t));
            }
            int fade = SR / 50;
            for (int i = 0; i < fade; i++)
            {
                float f = i / (float)fade;
                buf[i] *= f;
                buf[n - 1 - i] *= f;
            }
            return MakeClip("loop_wind", buf);
        }

        // ==================== BGM ====================
        private class SongCfg
        {
            public float bpm; public int bars; public int root; public int[] scale; public int[] prog;
            public int[] melody; public int leadOct; public float leadAmp; public float leadDecay; public int leadWave; public float leadDur;
            public int[] bassSteps; public int bassOct; public int bassWave; public float bassAmp; public float bassDecay = 2.2f; public float bassDur = 1.85f;
            public int[] arpSteps; public int arpOct; public int arpWave; public float arpAmp; public float arpDecay = 4.2f;
            public float padAmp; public int padOct;
            public int[] kicks; public int[] snares; public int[] hats; public int[] claps;
            public float drumAmp; public float hatAmp;
        }

        private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] MinorScale = { 0, 2, 3, 5, 7, 8, 10 };
        private static readonly int[] PentaScale = { 0, 2, 4, 7, 9 };
        private static readonly int[] NoSteps = new int[0];

        private static SongCfg SongCfgFor(string id)
        {
            switch (id)
            {
                case "menu":
                    return new SongCfg
                    {
                        bpm = 100f, bars = 12, root = 48, scale = MajorScale, prog = new[] { 0, 5, 3, 4 },
                        melody = new[] { 7, -1, 9, 11, 12, -1, 11, 9, 9, -1, 7, 9, 11, -1, 9, -1, 5, -1, 7, 9, 7, -1, 5, 4, 5, -1, 4, 5, 7, -1, -1, -1 },
                        leadOct = 1, leadAmp = 0.2f, leadDecay = 2.2f, leadWave = 4, leadDur = 2.2f,
                        bassSteps = new[] { 0, 8 }, bassOct = 0, bassWave = 0, bassAmp = 0.3f, bassDecay = 0.5f, bassDur = 4f,
                        arpSteps = new[] { 2, 6, 10, 14 }, arpOct = 2, arpWave = 5, arpAmp = 0.085f, arpDecay = 4.5f,
                        padAmp = 0.055f, padOct = 1,
                        kicks = new[] { 0, 8 }, snares = NoSteps, hats = new[] { 4, 12 }, claps = NoSteps, drumAmp = 0.5f, hatAmp = 0.06f
                    };
                case "neon":
                    return new SongCfg
                    {
                        bpm = 124f, bars = 16, root = 45, scale = MinorScale, prog = new[] { 0, 5, 3, 4 },
                        melody = new[] { 7, -1, 9, 10, 9, 7, 5, -1, 7, 9, 12, 10, 9, -1, 7, -1, 7, -1, 9, 10, 12, 10, 9, 7, 9, 7, 5, 7, 4, -1, -1, -1 },
                        leadOct = 1, leadAmp = 0.19f, leadDecay = 2.6f, leadWave = 2, leadDur = 1.7f,
                        bassSteps = new[] { 0, 2, 4, 6, 8, 10, 12, 14 }, bassOct = 0, bassWave = 3, bassAmp = 0.3f, bassDecay = 2.4f,
                        arpSteps = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }, arpOct = 2, arpWave = 2, arpAmp = 0.068f, arpDecay = 4.4f,
                        padAmp = 0.03f, padOct = 1,
                        kicks = new[] { 0, 4, 8, 12 }, snares = new[] { 4, 12 }, hats = new[] { 2, 6, 10, 14 }, claps = NoSteps, drumAmp = 0.62f, hatAmp = 0.075f
                    };
                case "candy":
                    return new SongCfg
                    {
                        bpm = 132f, bars = 16, root = 53, scale = MajorScale, prog = new[] { 0, 4, 5, 3 },
                        melody = new[] { 7, -1, 7, 9, 7, -1, 4, 7, 9, -1, 9, 11, 9, -1, 7, -1, 4, 7, 9, 11, 12, -1, 11, 9, 7, -1, 9, 7, 4, 4, 7, -1 },
                        leadOct = 1, leadAmp = 0.2f, leadDecay = 3.2f, leadWave = 5, leadDur = 1.4f,
                        bassSteps = new[] { 0, 3, 6, 8, 11, 14 }, bassOct = 0, bassWave = 4, bassAmp = 0.32f, bassDecay = 4.4f, bassDur = 1.4f,
                        arpSteps = new[] { 2, 6, 10, 14 }, arpOct = 2, arpWave = 4, arpAmp = 0.1f, arpDecay = 6f,
                        padAmp = 0.035f, padOct = 1,
                        kicks = new[] { 0, 4, 8, 12 }, snares = new[] { 4, 12 }, hats = new[] { 0, 2, 4, 6, 8, 10, 12, 14 }, claps = NoSteps, drumAmp = 0.58f, hatAmp = 0.06f
                    };
                case "lantern":
                    return new SongCfg
                    {
                        bpm = 112f, bars = 16, root = 50, scale = PentaScale, prog = new[] { 0, 3, 1, 4 },
                        melody = new[] { 5, -1, 7, 8, 7, -1, 5, 3, 2, -1, 3, 5, 3, -1, 2, -1, 5, 7, 8, -1, 10, 8, 7, 5, 3, 5, 7, -1, 2, -1, 0, -1 },
                        leadOct = 1, leadAmp = 0.24f, leadDecay = 3.0f, leadWave = 4, leadDur = 1.8f,
                        bassSteps = new[] { 0, 8 }, bassOct = 0, bassWave = 1, bassAmp = 0.32f, bassDecay = 0.4f, bassDur = 4f,
                        arpSteps = new[] { 0, 2, 4, 6, 8, 10, 12, 14 }, arpOct = 2, arpWave = 5, arpAmp = 0.065f, arpDecay = 4.5f,
                        padAmp = 0.04f, padOct = 1,
                        kicks = new[] { 0, 6, 8, 14 }, snares = NoSteps, hats = new[] { 2, 5, 10, 13 }, claps = new[] { 4, 12 }, drumAmp = 0.5f, hatAmp = 0.05f
                    };
                case "aurora":
                    return new SongCfg
                    {
                        bpm = 104f, bars = 16, root = 52, scale = MinorScale, prog = new[] { 0, 5, 3, 4 },
                        melody = new[] { 7, -1, 9, -1, 12, 9, 7, -1, 5, -1, 7, -1, 9, 7, 5, -1, 4, -1, 7, -1, 9, 12, 14, -1, 12, -1, 9, 7, 7, -1, -1, -1 },
                        leadOct = 1, leadAmp = 0.17f, leadDecay = 2.4f, leadWave = 5, leadDur = 2.0f,
                        bassSteps = new[] { 0, 8 }, bassOct = 0, bassWave = 0, bassAmp = 0.3f, bassDecay = 0.3f, bassDur = 5f,
                        arpSteps = new[] { 1, 3, 5, 7, 9, 11, 13, 15 }, arpOct = 2, arpWave = 5, arpAmp = 0.085f, arpDecay = 3.6f,
                        padAmp = 0.07f, padOct = 1,
                        kicks = new[] { 0, 8 }, snares = NoSteps, hats = new[] { 4, 12 }, claps = NoSteps, drumAmp = 0.5f, hatAmp = 0.04f
                    };
                default:
                    return null;
            }
        }

        private static int ScaleMidi(SongCfg c, int deg, int oct)
        {
            int len = c.scale.Length;
            int o = deg >= 0 ? deg / len : -((-deg + len - 1) / len);
            int k = deg - o * len;
            return c.root + c.scale[k] + 12 * (oct + o);
        }

        private static bool Has(int[] arr, int v)
        {
            if (arr == null) return false;
            for (int i = 0; i < arr.Length; i++) if (arr[i] == v) return true;
            return false;
        }

        private static AudioClip MakeSong(string id)
        {
            var c = SongCfgFor(id);
            if (c == null) return null;
            float step = 60f / c.bpm / 4f;
            float bar = step * 16f;
            int n = Mathf.CeilToInt(bar * c.bars * SR);
            var buf = new float[n + SR / 4];
            int arpCount = 0;
            for (int b = 0; b < c.bars; b++)
            {
                float t0 = b * bar;
                int chord = c.prog[b % c.prog.Length];
                if (c.padAmp > 0f)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int midi = ScaleMidi(c, chord + k * 2, c.padOct);
                        AddNote(buf, t0, bar * 0.98f, MidiF(midi), c.padAmp, 1, 0.25f, 0.12f, 0.25f);
                        AddNote(buf, t0, bar * 0.98f, MidiF(midi + 0.08f), c.padAmp * 0.55f, 0, 0.3f, 0.1f, 0.25f);
                    }
                }
                for (int st = 0; st < 16; st++)
                {
                    float ts = t0 + st * step;
                    if (Has(c.bassSteps, st))
                    {
                        int midi = ScaleMidi(c, chord, c.bassOct);
                        AddNote(buf, ts, step * c.bassDur, MidiF(midi), c.bassAmp, c.bassWave, 0.004f, c.bassDecay, 0.02f);
                    }
                    if (Has(c.arpSteps, st))
                    {
                        int rem = arpCount % 3;
                        int deg = chord + (rem == 0 ? 0 : rem == 1 ? 2 : 4);
                        AddNote(buf, ts, step * 1.6f, MidiF(ScaleMidi(c, deg, c.arpOct)), c.arpAmp, c.arpWave, 0.004f, c.arpDecay, 0.02f);
                        arpCount++;
                    }
                    if ((st & 1) == 0)
                    {
                        int mi = (b * 8 + st / 2) % c.melody.Length;
                        int mdeg = c.melody[mi];
                        if (mdeg >= 0)
                            AddNote(buf, ts, step * c.leadDur, MidiF(ScaleMidi(c, mdeg, c.leadOct)), c.leadAmp, c.leadWave, 0.008f, c.leadDecay, 0.03f);
                    }
                    if (Has(c.kicks, st)) AddKick(buf, ts, c.drumAmp);
                    if (Has(c.snares, st)) AddNoise(buf, ts, 0.16f, c.drumAmp * 0.6f, 22f, b * 31 + st + 3, 190f, 0.22f);
                    if (Has(c.hats, st)) AddNoise(buf, ts, 0.045f, c.hatAmp, 72f, b * 17 + st + 5);
                    if (Has(c.claps, st)) AddNoise(buf, ts, 0.12f, c.drumAmp * 0.45f, 26f, b * 13 + st + 9, 900f, 0.3f);
                }
            }
            float peak = 0f;
            for (int i = 0; i < n; i++) { float a = Mathf.Abs(buf[i]); if (a > peak) peak = a; }
            float g = peak > 0.001f ? 0.86f / peak : 1f;
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Tanh(buf[i] * g * 1.08f) * 0.95f;
            int fade = Mathf.Min(n / 4, SR / 50);
            for (int i = 0; i < fade; i++)
            {
                float f = i / (float)fade;
                data[i] *= f;
                data[n - 1 - i] *= f;
            }
            return MakeClip("song_" + id, data);
        }
    }
}
