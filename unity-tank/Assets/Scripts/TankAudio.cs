using System.Collections.Generic;
using UnityEngine;

namespace Marszm80.SteelVanguard
{
    /// <summary>全程序化音频：3 首原创战场 BGM（标题进行曲 / 战斗 A / 战斗 B）+ 16 个像素街机音效，静态音量增益层与暂停闪避。</summary>
    public static class TankAudio
    {
        private const int SR = 32000;
        private static Transform root;
        private static AudioSource bgm, sfx;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static string currentSong = "";
        private static bool ready;
        public static float MusicGain = 0.82f;
        public static float SfxGain = 0.88f;
        private static float duck = 1f, duckTarget = 1f;

        public static void Init(GameObject host)
        {
            if (ready) return;
            var go = new GameObject("TankAudio");
            go.transform.SetParent(host.transform, false);
            root = go.transform;
            bgm = MakeSource("BGM", 0.5f, true, 64);
            sfx = MakeSource("SFX", 0.9f, false, 128);
            ready = true;
        }

        static AudioSource MakeSource(string name, float vol, bool loop, int priority)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.volume = vol; s.spatialBlend = 0f; s.priority = priority;
            return s;
        }

        public static void Nudge()
        {
            if (!ready) return;
            if (bgm.clip != null && !bgm.isPlaying) bgm.Play();
        }

        public static void SetMusicGain(float v) { MusicGain = Mathf.Clamp01(v); ApplyVolumes(); }
        public static void SetSfxGain(float v) { SfxGain = Mathf.Clamp01(v); }
        public static void SetDucked(bool on) { duckTarget = on ? 0.45f : 1f; }
        public static void UpdateDuck(float dt)
        {
            if (!ready) return;
            duck = Mathf.MoveTowards(duck, duckTarget, dt * 4.5f);
            ApplyVolumes();
        }
        static void ApplyVolumes() { if (ready) bgm.volume = 0.5f * MusicGain * duck; }

        public static void PlaySong(string id)
        {
            if (!ready) return;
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
            bgm.loop = true;
            bgm.volume = 0.5f * MusicGain * duck;
            bgm.Play();
        }

        public static void StopMusic()
        {
            if (!ready) return;
            bgm.Stop();
            currentSong = "";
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

        // ==================== 合成基础 ====================
        static float Tanh(float x)
        {
            if (x > 6f) return 1f;
            if (x < -6f) return -1f;
            float e = Mathf.Exp(2f * x);
            return (e - 1f) / (e + 1f);
        }
        static float Rand(ref uint s)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return ((s & 0xFFFFFF) / 8388607.5f) - 1f;
        }
        static float MidiF(float midi) => 440f * Mathf.Pow(2f, (midi - 69f) / 12f);

        // wave: 0 sine, 1 triangle, 2 pulse/square, 3 saw, 4 pluck, 5 bell(FM)
        static float Osc(float phase, float freq, int wave)
        {
            float x = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case 0: return Mathf.Sin(2f * Mathf.PI * x);
                case 1: return 4f * Mathf.Abs(x - 0.5f) - 1f;
                case 2: return Tanh(Mathf.Sin(2f * Mathf.PI * x) * 3.2f) * 0.92f;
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

        static void AddNote(float[] buf, float startSec, float durSec, float freq, float amp, int wave, float attack = 0.005f, float decay = 2.4f, float release = 0.025f)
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

        static void AddKick(float[] buf, float startSec, float amp)
        {
            int start = (int)(startSec * SR);
            int n = (int)(0.26f * SR);
            float phase = 0f;
            for (int i = 0; i < n && start + i < buf.Length; i++)
            {
                if (start + i < 0) continue;
                float t = i / (float)SR;
                float f = 46f + 118f * Mathf.Exp(-t * 27f);
                phase += f / SR;
                float env = Mathf.Exp(-t * 11f) * Mathf.Min(1f, t / 0.002f);
                buf[start + i] += Mathf.Sin(2f * Mathf.PI * phase) * env * amp;
            }
        }

        static void AddNoise(float[] buf, float startSec, float durSec, float amp, float decay, int seed, float toneHz = 0f, float toneMix = 0f)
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
                float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / 0.0012f);
                float v = hp * 0.75f;
                if (toneHz > 0f) v = v * (1f - toneMix) + Mathf.Sin(2f * Mathf.PI * toneHz * t) * toneMix;
                buf[start + i] += v * env * amp;
            }
        }

        static void AddSweep(float[] buf, float startSec, float durSec, float f0, float f1, float amp, int wave, float curve = 1f)
        {
            int start = (int)(startSec * SR);
            int n = (int)(durSec * SR);
            float phase = 0f;
            for (int i = 0; i < n && start + i < buf.Length; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, Mathf.Pow(t, curve));
                phase += f / SR;
                float env = Mathf.Min(1f, t * 42f) * Mathf.Pow(1f - t, 0.6f);
                if (start + i < 0) continue;
                buf[start + i] += Osc(phase, f, wave) * env * amp;
            }
        }

        static AudioClip MakeClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildSfx(string name, float dur, System.Action<float[]> fill)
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
        static AudioClip MakeSfx(string name)
        {
            switch (name)
            {
                case "ui":
                    return BuildSfx(name, 0.09f, b => { AddNote(b, 0f, 0.07f, 660f, 0.5f, 2, 0.002f, 44f); });
                case "select":
                    return BuildSfx(name, 0.24f, b => { AddNote(b, 0f, 0.09f, 740f, 0.5f, 2, 0.002f, 36f); AddNote(b, 0.07f, 0.16f, 1110f, 0.5f, 2, 0.002f, 26f); });
                case "shoot":
                    return BuildSfx(name, 0.16f, b =>
                    {
                        AddSweep(b, 0f, 0.13f, 980f, 320f, 0.6f, 2, 0.55f);
                        AddNoise(b, 0f, 0.08f, 0.3f, 30f, 11);
                        AddKick(b, 0f, 0.25f);
                    });
                case "eshoot":
                    return BuildSfx(name, 0.2f, b =>
                    {
                        AddSweep(b, 0f, 0.16f, 480f, 170f, 0.55f, 3, 0.6f);
                        AddNoise(b, 0f, 0.07f, 0.22f, 32f, 13);
                    });
                case "brick":
                    return BuildSfx(name, 0.26f, b =>
                    {
                        AddNoise(b, 0f, 0.2f, 0.55f, 16f, 21, 240f, 0.35f);
                        AddSweep(b, 0f, 0.14f, 220f, 90f, 0.35f, 1, 0.7f);
                    });
                case "steel":
                    return BuildSfx(name, 0.3f, b =>
                    {
                        AddNote(b, 0f, 0.24f, 2350f, 0.32f, 5, 0.001f, 22f);
                        AddNote(b, 0.005f, 0.2f, 3130f, 0.22f, 5, 0.001f, 26f);
                        AddNoise(b, 0f, 0.09f, 0.32f, 30f, 27, 1500f, 0.3f);
                    });
                case "explodeS":
                    return BuildSfx(name, 0.42f, b =>
                    {
                        AddNoise(b, 0f, 0.34f, 0.6f, 11f, 31, 130f, 0.25f);
                        AddKick(b, 0f, 0.5f);
                        AddSweep(b, 0f, 0.3f, 220f, 60f, 0.4f, 1, 0.6f);
                    });
                case "explodeL":
                    return BuildSfx(name, 0.95f, b =>
                    {
                        AddKick(b, 0f, 0.75f);
                        AddNoise(b, 0f, 0.8f, 0.65f, 4.4f, 37, 90f, 0.22f);
                        AddSweep(b, 0f, 0.7f, 170f, 38f, 0.55f, 3, 0.55f);
                        AddKick(b, 0.12f, 0.45f);
                        AddNoise(b, 0.12f, 0.5f, 0.35f, 6f, 41);
                    });
                case "spawn":
                    return BuildSfx(name, 0.42f, b =>
                    {
                        float[] n = { 84, 88, 91, 96 };
                        for (int i = 0; i < n.Length; i++) AddNote(b, i * 0.055f, 0.24f, MidiF(n[i]), 0.3f, 5, 0.002f, 10f);
                    });
                case "pickup":
                    return BuildSfx(name, 0.62f, b =>
                    {
                        float[] n = { 72, 76, 79, 84, 88, 91 };
                        for (int i = 0; i < n.Length; i++) AddNote(b, i * 0.055f, 0.36f, MidiF(n[i]), 0.34f, 2, 0.003f, 7f);
                        AddNoise(b, 0.05f, 0.3f, 0.1f, 9f, 43);
                    });
                case "shield":
                    return BuildSfx(name, 0.55f, b =>
                    {
                        AddSweep(b, 0f, 0.42f, 520f, 1900f, 0.35f, 0, 0.7f);
                        AddNote(b, 0.08f, 0.4f, MidiF(84), 0.3f, 5, 0.004f, 6f);
                        AddNote(b, 0.16f, 0.35f, MidiF(91), 0.24f, 5, 0.004f, 7f);
                    });
                case "freeze":
                    return BuildSfx(name, 0.7f, b =>
                    {
                        float[] n = { 96, 93, 89, 86, 84 };
                        for (int i = 0; i < n.Length; i++) AddNote(b, i * 0.065f, 0.42f, MidiF(n[i]), 0.28f, 5, 0.002f, 7f);
                        AddNoise(b, 0f, 0.5f, 0.08f, 8f, 47, 3200f, 0.6f);
                    });
                case "life":
                    return BuildSfx(name, 0.62f, b =>
                    {
                        float[] n = { 76, 79, 84, 88, 91 };
                        for (int i = 0; i < n.Length; i++) AddNote(b, i * 0.07f, 0.4f, MidiF(n[i]), 0.34f, 2, 0.003f, 7f);
                    });
                case "baseHit":
                    return BuildSfx(name, 0.55f, b =>
                    {
                        AddNote(b, 0f, 0.16f, 880f, 0.5f, 2, 0.002f, 14f);
                        AddNote(b, 0.16f, 0.3f, 660f, 0.5f, 2, 0.002f, 9f);
                        AddNoise(b, 0f, 0.2f, 0.3f, 16f, 51);
                    });
                case "grenade":
                    return BuildSfx(name, 1.0f, b =>
                    {
                        AddSweep(b, 0f, 0.34f, 1500f, 180f, 0.45f, 3, 0.5f);
                        AddNoise(b, 0.2f, 0.7f, 0.6f, 4.5f, 57, 80f, 0.3f);
                        AddKick(b, 0.22f, 0.7f); AddKick(b, 0.42f, 0.45f);
                    });
                case "stageClear":
                    return BuildSfx(name, 1.75f, b =>
                    {
                        float[] n = { 72, 76, 79, 84, 79, 84, 88, 91, 96 };
                        float[] at = { 0f, 0.11f, 0.22f, 0.33f, 0.5f, 0.58f, 0.66f, 0.74f, 0.88f };
                        for (int i = 0; i < n.Length; i++) AddNote(b, at[i], 0.55f, MidiF(n[i]), 0.36f, 2, 0.004f, 4.2f);
                        AddNote(b, 0.9f, 0.8f, MidiF(72), 0.22f, 1, 0.01f, 2f);
                        AddNote(b, 0.9f, 0.8f, MidiF(79), 0.2f, 1, 0.01f, 2f);
                        AddNote(b, 0.9f, 0.8f, MidiF(84), 0.2f, 4, 0.01f, 2f);
                        AddNoise(b, 0.9f, 0.5f, 0.12f, 5f, 61);
                    });
                case "gameOver":
                    return BuildSfx(name, 1.8f, b =>
                    {
                        float[] n = { 67, 63, 60, 55, 51, 48 };
                        for (int i = 0; i < n.Length; i++) AddNote(b, i * 0.16f, 0.55f, MidiF(n[i]), 0.4f, 3, 0.005f, 3.4f);
                        AddNote(b, 0.95f, 0.85f, MidiF(36), 0.35f, 1, 0.01f, 1.8f);
                        AddNote(b, 0.95f, 0.85f, MidiF(43), 0.25f, 1, 0.01f, 1.8f);
                        AddNoise(b, 0.9f, 0.6f, 0.14f, 4f, 67);
                    });
                default:
                    return BuildSfx(name, 0.1f, b => { AddNote(b, 0f, 0.08f, 700f, 0.4f, 2, 0.002f, 30f); });
            }
        }

        // ==================== BGM ====================
        private class SongCfg
        {
            public float bpm; public int bars; public int root; public int[] scale; public int[] prog;
            public int[] melody; public int leadOct; public float leadAmp; public float leadDecay; public int leadWave; public float leadDur;
            public int[] bassSteps; public int bassOct; public int bassWave; public float bassAmp; public float bassDecay = 2.4f; public float bassDur = 1.5f;
            public int[] arpSteps; public int arpOct; public int arpWave; public float arpAmp; public float arpDecay = 4.6f;
            public int[] kicks; public int[] snares; public int[] hats; public float drumAmp; public float hatAmp;
        }

        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
        static readonly int[] NoSteps = new int[0];

        static SongCfg CfgFor(string id)
        {
            switch (id)
            {
                case "title":
                    return new SongCfg
                    {
                        bpm = 104f, bars = 12, root = 48, scale = Major, prog = new[] { 0, 5, 3, 4 },
                        melody = new[] { 7, -1, 7, 9, 11, -1, 9, 7, 5, -1, 7, 9, 12, -1, 11, 9, 7, -1, 9, 11, 12, 14, 12, -1, 11, 9, 7, 9, 7, -1, 4, -1 },
                        leadOct = 1, leadAmp = 0.2f, leadDecay = 2.2f, leadWave = 2, leadDur = 1.7f,
                        bassSteps = new[] { 0, 4, 8, 12 }, bassOct = 0, bassWave = 1, bassAmp = 0.34f, bassDecay = 2.2f, bassDur = 2.2f,
                        arpSteps = new[] { 2, 6, 10, 14 }, arpOct = 2, arpWave = 5, arpAmp = 0.07f, arpDecay = 4.5f,
                        kicks = new[] { 0, 8 }, snares = new[] { 4, 12 }, hats = new[] { 2, 6, 10, 14 }, drumAmp = 0.46f, hatAmp = 0.05f
                    };
                case "battle_a":
                    return new SongCfg
                    {
                        bpm = 148f, bars = 16, root = 45, scale = Minor, prog = new[] { 0, 5, 3, 4 },
                        melody = new[] { 7, -1, 9, 10, 12, -1, 10, 9, 7, -1, 9, 7, 5, -1, 4, 5, 7, -1, 9, 10, 12, 14, 12, -1, 10, 9, 10, 12, 9, -1, 7, -1 },
                        leadOct = 1, leadAmp = 0.2f, leadDecay = 2.9f, leadWave = 2, leadDur = 1.2f,
                        bassSteps = new[] { 0, 2, 4, 6, 8, 10, 12, 14 }, bassOct = 0, bassWave = 3, bassAmp = 0.32f, bassDecay = 3.2f, bassDur = 1.6f,
                        arpSteps = new[] { 1, 3, 5, 7, 9, 11, 13, 15 }, arpOct = 2, arpWave = 2, arpAmp = 0.06f, arpDecay = 5f,
                        kicks = new[] { 0, 4, 8, 12 }, snares = new[] { 4, 12 }, hats = new[] { 0, 2, 4, 6, 8, 10, 12, 14 }, drumAmp = 0.62f, hatAmp = 0.065f
                    };
                default: // battle_b
                    return new SongCfg
                    {
                        bpm = 132f, bars = 16, root = 43, scale = Minor, prog = new[] { 0, 3, 5, 4 },
                        melody = new[] { 7, -1, 9, 7, 5, 7, 9, -1, 10, 12, 10, 9, 7, -1, 5, -1, 7, -1, 9, 10, 12, -1, 14, 12, 10, 9, 7, 9, 5, -1, 4, -1 },
                        leadOct = 1, leadAmp = 0.19f, leadDecay = 2.4f, leadWave = 5, leadDur = 1.5f,
                        bassSteps = new[] { 0, 3, 6, 8, 11, 14 }, bassOct = 0, bassWave = 4, bassAmp = 0.32f, bassDecay = 4.2f, bassDur = 1.4f,
                        arpSteps = new[] { 0, 2, 4, 6, 8, 10, 12, 14 }, arpOct = 2, arpWave = 3, arpAmp = 0.055f, arpDecay = 5.2f,
                        kicks = new[] { 0, 6, 8, 14 }, snares = new[] { 4, 12 }, hats = new[] { 2, 5, 10, 13 }, drumAmp = 0.55f, hatAmp = 0.055f
                    };
            }
        }

        static int ScaleMidi(SongCfg c, int deg, int oct)
        {
            int len = c.scale.Length;
            int o = deg >= 0 ? deg / len : -((-deg + len - 1) / len);
            int k = deg - o * len;
            return c.root + c.scale[k] + 12 * (oct + o);
        }
        static bool Has(int[] arr, int v)
        {
            if (arr == null) return false;
            for (int i = 0; i < arr.Length; i++) if (arr[i] == v) return true;
            return false;
        }

        static AudioClip MakeSong(string id)
        {
            var c = CfgFor(id);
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
                for (int k = 0; k < 3; k++)
                {
                    int midi = ScaleMidi(c, chord + k * 2, 1);
                    AddNote(buf, t0, bar * 0.98f, MidiF(midi), 0.05f, 1, 0.25f, 0.12f, 0.25f);
                    AddNote(buf, t0, bar * 0.98f, MidiF(midi + 0.08f), 0.028f, 0, 0.3f, 0.1f, 0.25f);
                }
                for (int st = 0; st < 16; st++)
                {
                    float ts = t0 + st * step;
                    if (Has(c.bassSteps, st))
                    {
                        int midi = ScaleMidi(c, chord, c.bassOct);
                        AddNote(buf, ts, step * c.bassDur, MidiF(midi), c.bassAmp, c.bassWave, 0.004f, c.bassDecay, 0.02f);
                        if (c.bassWave == 3) AddNote(buf, ts, step * c.bassDur, MidiF(midi + 12), c.bassAmp * 0.35f, 1, 0.004f, c.bassDecay, 0.02f);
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
                            AddNote(buf, ts, step * c.leadDur, MidiF(ScaleMidi(c, mdeg, c.leadOct)), c.leadAmp, c.leadWave, 0.007f, c.leadDecay, 0.03f);
                    }
                    if (Has(c.kicks, st)) AddKick(buf, ts, c.drumAmp);
                    if (Has(c.snares, st)) AddNoise(buf, ts, 0.15f, c.drumAmp * 0.55f, 23f, b * 31 + st + 3, 200f, 0.22f);
                    if (Has(c.hats, st)) AddNoise(buf, ts, 0.042f, c.hatAmp, 74f, b * 17 + st + 5);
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
