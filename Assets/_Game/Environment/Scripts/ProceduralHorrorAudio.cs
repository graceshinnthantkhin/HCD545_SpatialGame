using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Horror sounds generated in code, so the room is never silent even before real
    /// recordings are added (drop a clip into any AudioSource / SpatialAudioEmitter and it wins).
    /// Original work, no licence needed. Clips are made once and cached.
    /// </summary>
    public static class ProceduralHorrorAudio
    {
        public enum Kind { Drone, RadioStatic, Whisper, Creak, ChairCreak, Knock, Footsteps, Stinger, Heartbeat, Buzz, MusicBox, Clatter }

        const int Rate = 22050;
        static readonly AudioClip[] s_Cache = new AudioClip[16];

        public static AudioClip Get(Kind kind)
        {
            int i = (int)kind;
            if (s_Cache[i]) return s_Cache[i];
            var rng = new System.Random(1000 + i);
            float[] d = kind switch
            {
                Kind.Drone => Drone(rng),
                Kind.RadioStatic => Static(rng),
                Kind.Whisper => Whisper(rng),
                Kind.Creak => Creak(rng, 1.6f, 22f, 7f),
                Kind.ChairCreak => Creak(rng, 0.55f, 30f, 16f),
                Kind.Knock => Knock(rng),
                Kind.Footsteps => Footsteps(rng),
                Kind.Stinger => Stinger(rng),
                Kind.Heartbeat => Heartbeat(),
                Kind.MusicBox => MusicBox(),
                Kind.Clatter => Clatter(rng),
                _ => Buzz(rng),
            };
            var clip = AudioClip.Create("Horror_" + kind, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return s_Cache[i] = clip;
        }

        // ------------------------------------------------------------ generators

        /// <summary>8 s seamless low drone: two beating low tones, a sub hum and dark rumble.</summary>
        static float[] Drone(System.Random r)
        {
            int n = Rate * 8;
            var d = new float[n];
            float brown = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float lfo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                brown = Mathf.Clamp(brown + ((float)r.NextDouble() * 2f - 1f) * 0.02f, -1f, 1f) * 0.995f;
                d[i] = 0.32f * Mathf.Sin(2f * Mathf.PI * 55f * t)
                     + 0.26f * Mathf.Sin(2f * Mathf.PI * 58.25f * t) * lfo
                     + 0.12f * Mathf.Sin(2f * Mathf.PI * 110.5f * t)
                     + 0.35f * brown;
            }
            d = Crossfade(d, Rate / 2);
            return Normalize(d, 0.8f);
        }

        /// <summary>4 s seamless radio static with crackles and a faint wavering tone.</summary>
        static float[] Static(System.Random r)
        {
            int n = Rate * 4;
            var d = new float[n];
            float lp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float w = (float)r.NextDouble() * 2f - 1f;
                lp += 0.35f * (w - lp);            // low-pass
                float hp = lp - prev; prev = lp;   // high-pass: band-limited hiss
                float crackle = r.NextDouble() < 0.0015 ? ((float)r.NextDouble() * 2f - 1f) * 3f : 0f;
                float tone = 0.08f * Mathf.Sin(2f * Mathf.PI * (440f + 30f * Mathf.Sin(t * 1.7f)) * t);
                d[i] = hp * 2.2f * (0.7f + 0.3f * Mathf.Sin(t * 5f)) + crackle + tone;
            }
            d = Crossfade(d, Rate / 4);
            return Normalize(d, 0.6f);
        }

        /// <summary>2.5 s breathy whisper: syllable-shaped bursts of filtered noise.</summary>
        static float[] Whisper(System.Random r)
        {
            int n = (int)(Rate * 2.5f);
            var d = new float[n];
            float lp = 0f, prev = 0f;
            float[] starts = { 0.1f, 0.38f, 0.62f, 1.05f, 1.3f, 1.75f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = 0f;
                foreach (float s in starts)
                {
                    float x = (t - s) / 0.22f;
                    if (x > 0f && x < 1f) env = Mathf.Max(env, Mathf.Sin(Mathf.PI * x));
                }
                float w = (float)r.NextDouble() * 2f - 1f;
                lp += 0.5f * (w - lp);
                float hp = lp - prev; prev = lp;
                float formant = Mathf.Sin(2f * Mathf.PI * (1800f + 700f * Mathf.Sin(t * 9f)) * t);
                d[i] = env * (hp * 1.6f + 0.15f * formant * hp);
            }
            return Normalize(d, 0.7f);
        }

        /// <summary>Wood creak: a train of resonant ticks whose rate slides down.</summary>
        static float[] Creak(System.Random r, float seconds, float startRate, float endRate)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            float phase = 0f, ring = 0f, ringV = 0f;
            const float res = 2f * Mathf.PI * 420f / Rate;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float rate = Mathf.Lerp(startRate, endRate, u) * (1f + 0.15f * ((float)r.NextDouble() - 0.5f));
                phase += rate / Rate;
                float impulse = 0f;
                if (phase >= 1f) { phase -= 1f; impulse = 0.6f + 0.4f * (float)r.NextDouble(); }
                // simple damped resonator
                ringV += (impulse - ring * res * res) - ringV * 0.02f;
                ring += ringV * res;
                float env = Mathf.Sin(Mathf.PI * u);
                d[i] = (ring * 0.5f + impulse * 0.3f) * env;
            }
            return Normalize(d, 0.8f);
        }

        /// <summary>Three heavy knocks on wood.</summary>
        static float[] Knock(System.Random r)
        {
            int n = (int)(Rate * 1.6f);
            var d = new float[n];
            float[] hits = { 0f, 0.32f, 0.64f };
            foreach (float h in hits) Thump(d, r, h, 95f, 0.18f, 0.9f);
            return Normalize(d, 0.9f);
        }

        /// <summary>Slow heavy footsteps on the floor above.</summary>
        static float[] Footsteps(System.Random r)
        {
            int n = (int)(Rate * 3.2f);
            var d = new float[n];
            for (int k = 0; k < 5; k++) Thump(d, r, 0.1f + k * 0.62f, 65f, 0.25f, 0.8f - k * 0.05f);
            return Normalize(d, 0.85f);
        }

        /// <summary>Dissonant rising screech that cuts off: the "scare" sound.</summary>
        static float[] Stinger(System.Random r)
        {
            int n = (int)(Rate * 1.6f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float u = (float)i / n;
                float env = u < 0.08f ? u / 0.08f : Mathf.Pow(1f - u, 1.5f);
                float vib = 1f + 0.012f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                float rise = 1f + 0.25f * u;
                float s = Mathf.Sin(2f * Mathf.PI * 880f * vib * rise * t)
                        + Mathf.Sin(2f * Mathf.PI * 932f * vib * rise * t)
                        + 0.7f * Mathf.Sin(2f * Mathf.PI * 1245f * vib * rise * t)
                        + 0.6f * Mathf.Sin(2f * Mathf.PI * 110f * t);
                float noise = ((float)r.NextDouble() * 2f - 1f) * 0.35f * env;
                d[i] = (s * 0.3f + noise) * env;
            }
            return Normalize(d, 0.95f);
        }

        /// <summary>1 s seamless heartbeat (lub-dub).</summary>
        static float[] Heartbeat()
        {
            int n = Rate;
            var d = new float[n];
            var r = new System.Random(5);
            Thump(d, r, 0.0f, 50f, 0.16f, 1f);
            Thump(d, r, 0.22f, 45f, 0.18f, 0.7f);
            return Normalize(d, 0.9f);
        }

        /// <summary>Electrical buzz for the failing light.</summary>
        static float[] Buzz(System.Random r)
        {
            int n = (int)(Rate * 0.6f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 120f * t)) * 0.4f + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.3f;
                float noise = ((float)r.NextDouble() * 2f - 1f) * 0.25f;
                float chop = r.NextDouble() < 0.02 ? 0f : 1f;
                d[i] = (sq + noise) * chop * Mathf.Sin(Mathf.PI * i / n);
            }
            return Normalize(d, 0.6f);
        }

        /// <summary>A slow, slightly out-of-tune music-box lullaby in a minor key that winds down.</summary>
        static float[] MusicBox()
        {
            // A minor lullaby: note frequencies (Hz) and lengths (beats)
            float[] notes = { 659.3f, 587.3f, 523.3f, 587.3f, 659.3f, 659.3f, 659.3f, 587.3f, 587.3f, 587.3f,
                              659.3f, 784f, 784f, 659.3f, 587.3f, 523.3f, 587.3f, 659.3f, 659.3f, 659.3f,
                              659.3f, 587.3f, 587.3f, 659.3f, 587.3f, 523.3f, 440f };
            float[] beats = { 1, 1, 1, 1, 1, 1, 2, 1, 1, 2, 1, 1, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 3 };
            float total = 0f;
            foreach (float b in beats) total += b;
            int n = (int)(Rate * (total * 0.42f * 1.35f + 1.5f));
            var d = new float[n];
            float t0 = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float slow = 1f + 0.35f * k / notes.Length;            // winds down
                float beat = 0.42f * slow;
                float detune = 1f - 0.012f * k / notes.Length;         // sags out of tune
                int start = (int)(t0 * Rate), len = (int)(1.4f * Rate);
                for (int j = 0; j < len && start + j < n; j++)
                {
                    float t = (float)j / Rate;
                    float env = Mathf.Exp(-t * 3.2f);
                    float f = notes[k] * detune;
                    d[start + j] += env * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * 6f));
                }
                t0 += beats[k] * beat;
            }
            return Normalize(d, 0.75f);
        }

        /// <summary>A tin can falling and rolling: bright pings, then a rattling roll.</summary>
        static float[] Clatter(System.Random r)
        {
            int n = (int)(Rate * 1.8f);
            var d = new float[n];
            float[] hits = { 0f, 0.14f, 0.24f, 0.31f };
            foreach (float h in hits)
            {
                int s = (int)(h * Rate);
                float f = 900f + (float)r.NextDouble() * 900f;
                for (int j = 0; j < Rate / 5 && s + j < n; j++)
                {
                    float t = (float)j / Rate;
                    d[s + j] += Mathf.Exp(-t * 30f) * (Mathf.Sin(2f * Mathf.PI * f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * f * 1.53f * t)
                                + ((float)r.NextDouble() * 2f - 1f) * 0.5f);
                }
            }
            for (int i = (int)(0.4f * Rate); i < n; i++)
            {
                float t = (float)i / Rate;
                float roll = (float)((r.NextDouble() * 2 - 1) * 0.25) * (Mathf.Sin(2f * Mathf.PI * 9f * t) > 0.6f ? 1f : 0.3f);
                d[i] += roll * Mathf.Clamp01((1.8f - t) / 1.2f);
            }
            return Normalize(d, 0.8f);
        }

        // ------------------------------------------------------------ helpers

        static void Thump(float[] d, System.Random r, float at, float freq, float length, float gain)
        {
            int start = (int)(at * Rate), len = (int)(length * Rate);
            for (int j = 0; j < len && start + j < d.Length; j++)
            {
                float t = (float)j / Rate;
                float env = Mathf.Exp(-t * 18f);
                float click = j < 120 ? ((float)r.NextDouble() * 2f - 1f) * (1f - j / 120f) : 0f;
                d[start + j] += gain * (Mathf.Sin(2f * Mathf.PI * freq * t) * env + click * 0.5f);
            }
        }

        /// <summary>Blends the tail into the start and drops the tail, so the clip loops without a click.</summary>
        static float[] Crossfade(float[] d, int fade)
        {
            int n = d.Length;
            for (int i = 0; i < fade; i++)
            {
                float a = (float)i / fade;
                d[i] = d[i] * a + d[n - fade + i] * (1f - a);
            }
            var o = new float[n - fade];
            System.Array.Copy(d, o, n - fade);
            return o;
        }

        static float[] Normalize(float[] d, float peak)
        {
            float max = 0.0001f;
            foreach (float s in d) max = Mathf.Max(max, Mathf.Abs(s));
            float k = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
            return d;
        }
    }
}
