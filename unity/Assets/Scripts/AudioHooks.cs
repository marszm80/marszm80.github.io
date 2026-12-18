using UnityEngine;

namespace Marszm80.StarSugarRush
{
    /// <summary>极其轻量的程序化音效（不依赖任何外部音频资源）。</summary>
    public static class AudioHooks
    {
        private static AudioSource source;

        public static void Beep(float freq, float dur)
        {
            try
            {
                if (source == null)
                {
                    var go = new GameObject("SFX_Source");
                    source = go.AddComponent<AudioSource>();
                    source.playOnAwake = false;
                    source.volume = 0.22f;
                }
                int sr = 22050;
                int n = Mathf.Max(1, (int)(sr * dur));
                var data = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-5f * i / n);
                    data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * freq * t)) * env * 0.5f;
                }
                var clip = AudioClip.Create("beep", n, 1, sr, false);
                clip.SetData(data, 0);
                source.PlayOneShot(clip);
            }
            catch { /* 音频不可用时静默 */ }
        }
    }
}
