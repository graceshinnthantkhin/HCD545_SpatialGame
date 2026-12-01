using UnityEngine;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Generates lightweight procedural AudioClips as fallbacks so every interactable
    /// has immediate tactile audio feedback on Quest 3 even before custom clips are dropped in.
    /// </summary>
    public static class ProceduralSfx
    {
        private const int SampleRate = 22050;

        private static AudioClip s_FuseHum;
        private static AudioClip s_ShakeClick;
        private static AudioClip s_SnapClunk;
        private static AudioClip s_BreakerClunk;
        private static AudioClip s_DrawerTick;
        private static AudioClip s_KeyBeep;
        private static AudioClip s_ErrorBuzz;
        private static AudioClip s_UnlockChime;

        public static AudioClip FuseHum => s_FuseHum ? s_FuseHum : (s_FuseHum = CreateHum(1.5f, 110f));
        public static AudioClip ShakeClick => s_ShakeClick ? s_ShakeClick : (s_ShakeClick = CreateRattle(0.085f));
        public static AudioClip SnapClunk => s_SnapClunk ? s_SnapClunk : (s_SnapClunk = CreateToneSweep(0.11f, 320f, 140f, 0.55f));
        public static AudioClip BreakerClunk => s_BreakerClunk ? s_BreakerClunk : (s_BreakerClunk = CreateToneSweep(0.24f, 180f, 65f, 0.85f));
        public static AudioClip DrawerTick => s_DrawerTick ? s_DrawerTick : (s_DrawerTick = CreateNoiseBurst(0.04f, 0.25f));
        public static AudioClip KeyBeep => s_KeyBeep ? s_KeyBeep : (s_KeyBeep = CreateTone(0.065f, 920f, 0.35f));
        public static AudioClip ErrorBuzz => s_ErrorBuzz ? s_ErrorBuzz : (s_ErrorBuzz = CreateTone(0.28f, 155f, 0.5f, square: true));
        public static AudioClip UnlockChime => s_UnlockChime ? s_UnlockChime : (s_UnlockChime = CreateChord(0.45f, 523.25f, 659.25f, 783.99f));

        private static AudioClip CreateHum(float seconds, float baseFreq)
        {
            int samples = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float s = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.55f
                        + Mathf.Sin(2f * Mathf.PI * baseFreq * 2f * t) * 0.25f
                        + Mathf.Sin(2f * Mathf.PI * baseFreq * 3f * t) * 0.1f;
                data[i] = s * 0.22f;
            }
            var clip = AudioClip.Create("SFX_FuseHum", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateRattle(float seconds)
        {
            int samples = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[samples];
            System.Random rng = new System.Random(42);
            for (int i = 0; i < samples; i++)
            {
                float u = (float)i / samples;
                float env = Mathf.Sin(u * Mathf.PI) * (1f - u * 0.5f);
                float t = (float)i / SampleRate;
                float click = Mathf.Sin(2f * Mathf.PI * (480f + u * 260f) * t) * 0.5f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.35f;
                data[i] = (click + noise) * env * 0.45f;
            }
            var clip = AudioClip.Create("SFX_ShakeRattle", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTone(float seconds, float freq, float gain, bool square = false)
        {
            int samples = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float u = (float)i / samples;
                float env = Mathf.Clamp01(u * 25f) * Mathf.Clamp01((1f - u) * 8f);
                float t = (float)i / SampleRate;
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
                if (square) wave = Mathf.Sign(wave) * 0.6f + wave * 0.4f;
                data[i] = wave * env * gain;
            }
            var clip = AudioClip.Create($"SFX_Tone_{freq:0}", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneSweep(float seconds, float startFreq, float endFreq, float gain)
        {
            int samples = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[samples];
            float phase = 0f;
            System.Random rng = new System.Random(17);
            for (int i = 0; i < samples; i++)
            {
                float u = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, u);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Pow(1f - u, 1.8f);
                float thud = Mathf.Sin(phase) * 0.75f + ((float)rng.NextDouble() * 2f - 1f) * 0.25f * Mathf.Pow(1f - u, 4f);
                data[i] = thud * env * gain;
            }
            var clip = AudioClip.Create("SFX_Clunk", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseBurst(float seconds, float gain)
        {
            int samples = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[samples];
            System.Random rng = new System.Random(99);
            for (int i = 0; i < samples; i++)
            {
                float u = (float)i / samples;
                float env = Mathf.Sin(u * Mathf.PI);
                data[i] = ((float)rng.NextDouble() * 2f - 1f) * env * gain;
            }
            var clip = AudioClip.Create("SFX_Tick", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChord(float seconds, float f1, float f2, float f3)
        {
            int samples = Mathf.CeilToInt(SampleRate * seconds);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float u = (float)i / samples;
                float env = Mathf.Clamp01(u * 20f) * Mathf.Pow(1f - u, 1.4f);
                float t = (float)i / SampleRate;
                float w = (Mathf.Sin(2f * Mathf.PI * f1 * t)
                         + Mathf.Sin(2f * Mathf.PI * f2 * t)
                         + Mathf.Sin(2f * Mathf.PI * f3 * t)) / 3f;
                data[i] = w * env * 0.55f;
            }
            var clip = AudioClip.Create("SFX_UnlockChime", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
