using UnityEngine;

namespace FP
{
    /// <summary>
    /// Efek suara prosedural (dibuat dari rumus gelombang, tanpa file audio eksternal):
    /// power-up, power-down, percikan listrik, dan klik tombol.
    /// </summary>
    public static class FPAudio
    {
        const int SampleRate = 44100;
        static AudioClip powerUp, powerDown, zap, click;

        public static AudioClip PowerUp => powerUp != null ? powerUp : (powerUp = Chirp("FP_PowerUp", 1.25f, 140f, 820f, 0.35f));
        public static AudioClip PowerDown => powerDown != null ? powerDown : (powerDown = Chirp("FP_PowerDown", 0.9f, 700f, 110f, 0.3f));
        public static AudioClip Zap => zap != null ? zap : (zap = Crackle("FP_Zap", 0.45f));
        public static AudioClip Click => click != null ? click : (click = ClickClip("FP_Click"));

        /// <summary>Sapuan frekuensi linear (chirp) + harmonik, dengan envelope attack/release.</summary>
        static AudioClip Chirp(string name, float duration, float f0, float f1, float volume)
        {
            int n = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                // fase chirp linear: 2*pi*(f0*t + (f1-f0)*t^2/(2*d))
                float phase = 2f * Mathf.PI * (f0 * t + (f1 - f0) * t * t / (2f * duration));
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((duration - t) / 0.25f);
                float s = Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.2f + Mathf.Sin(phase * 3.01f) * 0.1f;
                data[i] = s * env * volume;
            }
            return Make(name, data);
        }

        /// <summary>Derau impuls acak yang meluruh: bunyi percikan listrik.</summary>
        static AudioClip Crackle(string name, float duration)
        {
            int n = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[n];
            var rng = new System.Random(7);
            float hold = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                if (rng.NextDouble() < 0.08) hold = (float)(rng.NextDouble() * 2.0 - 1.0);
                float env = Mathf.Exp(-t * 7f);
                data[i] = (hold * 0.6f + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.4f) * env * 0.5f;
            }
            return Make(name, data);
        }

        static AudioClip ClickClip(string name)
        {
            int n = Mathf.CeilToInt(0.06f * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 90f) * 0.5f;
            }
            return Make(name, data);
        }

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
