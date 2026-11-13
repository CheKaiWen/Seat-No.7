using System;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// Every sound in the game, synthesised at startup from sine waves and noise, so the jam build
    /// needs no audio files. Swap any clip for a recorded one later without touching callers.
    /// </summary>
    public static class Sfx
    {
        const int Rate = 22050;
        const int Voices = 10;

        static AudioSource[] voices;
        static AudioSource rumble;
        static int nextVoice;
        static readonly System.Random Noise = new System.Random(7);

        public static bool Muted
        {
            get => AudioListener.volume < 0.01f;
            set { AudioListener.volume = value ? 0f : 1f; PlayerPrefs.SetInt("s7.muted", value ? 1 : 0); }
        }

        static AudioClip tick, click, pick, drop, whistle, thud, bonk, catchClip, lucky, sneeze, shiver, scared, whoosh, screech, wind, win, fail, heart, chug, star;

        public static AudioClip Tick => tick ?? (tick = Make("tick", 0.035f, (t, d) => Sine(2400f, t) * Env(t, d, 0.002f) * 0.3f));
        public static AudioClip Click => click ?? (click = Make("click", 0.07f, (t, d) => Sine(Lerp(900f, 500f, t / d), t) * Env(t, d, 0.003f) * 0.5f));
        public static AudioClip Pick => pick ?? (pick = Make("pick", 0.14f, (t, d) => Sine(Lerp(420f, 880f, t / d), t) * Env(t, d, 0.005f) * 0.45f));
        public static AudioClip Drop => drop ?? (drop = Make("drop", 0.16f, (t, d) => (Sine(Lerp(300f, 140f, t / d), t) * 0.6f + Rand() * 0.15f) * Env(t, d, 0.003f) * 0.6f));

        public static AudioClip Whistle => whistle ?? (whistle = Make("whistle", 1.1f, (t, d) =>
        {
            float vib = 1f + 0.012f * Mathf.Sin(t * 38f);
            float tone = Sine(740f * vib, t) * 0.5f + Sine(932f * vib, t) * 0.35f + Sine(1110f * vib, t) * 0.2f;
            return (tone + Rand() * 0.06f) * Env(t, d, 0.06f) * 0.45f;
        }));

        public static AudioClip Thud => thud ?? (thud = Make("thud", 0.3f, (t, d) => (Sine(Lerp(140f, 60f, t / d), t) + Rand() * 0.3f) * Env(t, d, 0.002f) * 0.7f));

        public static AudioClip Bonk => bonk ?? (bonk = Make("bonk", 0.45f, (t, d) =>
            (Sine(Lerp(620f, 180f, Mathf.Sqrt(t / d)), t) * 0.8f + Rand() * 0.2f * Mathf.Exp(-t * 40f)) * Env(t, d, 0.002f) * 0.7f));

        public static AudioClip Catch => catchClip ?? (catchClip = Make("catch", 0.25f, (t, d) =>
            (Sine(t < 0.08f ? 520f : 780f, t) * 0.6f + Rand() * 0.25f * Mathf.Exp(-t * 60f)) * Env(t, d, 0.003f) * 0.6f));

        public static AudioClip Lucky => lucky ?? (lucky = Make("lucky", 1.3f, (t, d) =>
        {
            float[] notes = { 1046.5f, 1318.5f, 1568f, 2093f };
            float sum = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * 0.09f;
                if (t < start) continue;
                float local = t - start;
                sum += (Sine(notes[i], local) + 0.3f * Sine(notes[i] * 2.01f, local)) * Mathf.Exp(-local * 3.2f);
            }
            sum += Sine(3136f, t) * 0.15f * Mathf.Exp(-t * 2f) * (0.5f + 0.5f * Mathf.Sin(t * 60f));
            return sum * 0.22f;
        }));

        public static AudioClip Sneeze => sneeze ?? (sneeze = Make("sneeze", 0.75f, (t, d) =>
        {
            if (t < 0.35f) return Sine(Lerp(300f, 520f, t / 0.35f), t) * 0.25f * (t / 0.35f);
            float local = t - 0.35f;
            return Rand() * Mathf.Exp(-local * 9f) * 0.6f;
        }));

        public static AudioClip Shiver => shiver ?? (shiver = Make("shiver", 0.7f, (t, d) =>
            Sine(180f, t) * (0.5f + 0.5f * Mathf.Sin(t * 90f)) * Env(t, d, 0.03f) * 0.4f));

        public static AudioClip Scared => scared ?? (scared = Make("scared", 0.8f, (t, d) =>
            Sine(Lerp(700f, 300f, t / d) * (1f + 0.04f * Mathf.Sin(t * 50f)), t) * Env(t, d, 0.02f) * 0.35f));

        public static AudioClip Whoosh => whoosh ?? (whoosh = Make("whoosh", 0.5f, (t, d) => Smooth(Rand(), 0.15f + 0.6f * Anim.Hump(t / d)) * Anim.Hump(t / d) * 0.6f));

        public static AudioClip Screech => screech ?? (screech = Make("screech", 0.9f, (t, d) =>
            (Sine(2600f + 80f * Mathf.Sin(t * 30f), t) * 0.3f + Sine(3900f, t) * 0.1f + Rand() * 0.15f) * Env(t, d, 0.02f) * 0.35f));

        public static AudioClip Wind => wind ?? (wind = Make("wind", 1.6f, (t, d) => Smooth(Rand(), 0.06f) * Anim.Hump(t / d) * 1.4f));

        public static AudioClip Win => win ?? (win = Make("win", 1.4f, (t, d) =>
        {
            float[] notes = { 523.3f, 659.3f, 784f, 1046.5f };
            float sum = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * 0.13f;
                if (t < start) continue;
                float local = t - start;
                float hold = i == notes.Length - 1 ? 1.6f : 4f;
                sum += (Sine(notes[i], local) * 0.7f + Square(notes[i], local) * 0.08f) * Mathf.Exp(-local * hold);
            }
            return sum * 0.28f;
        }));

        public static AudioClip Fail => fail ?? (fail = Make("fail", 1.2f, (t, d) =>
        {
            int step = Mathf.Min(2, (int)(t / 0.3f));
            float[] notes = { 392f, 370f, 349.2f };
            float local = t - step * 0.3f;
            float f = notes[step] * (step == 2 ? 1f + 0.02f * Mathf.Sin(local * 30f) : 1f);
            float fade = step == 2 ? Mathf.Exp(-local * 2.5f) : Mathf.Exp(-local * 6f);
            return (Sine(f, t) * 0.6f + Square(f, t) * 0.08f) * fade * 0.4f;
        }));

        public static AudioClip Heart => heart ?? (heart = Make("heart", 0.35f, (t, d) =>
            Sine(t < 0.12f ? 660f : 880f, t) * Env(t, d, 0.005f) * 0.35f));

        public static AudioClip Star => star ?? (star = Make("star", 0.4f, (t, d) =>
            (Sine(1568f, t) + 0.4f * Sine(2349f, t)) * Mathf.Exp(-t * 7f) * 0.35f));

        /// <summary>The clack of the wheels over rail joints, looped while the train runs.</summary>
        static AudioClip Chug => chug ?? (chug = Make("chug", 1.2f, (t, d) =>
        {
            float sum = 0f;
            foreach (float hit in new[] { 0f, 0.14f, 0.6f, 0.74f })
            {
                if (t < hit) continue;
                float local = t - hit;
                sum += (Rand() * 0.5f + Sine(90f, local)) * Mathf.Exp(-local * 28f);
            }
            return sum * 0.35f + Smooth(Rand(), 0.03f) * 0.25f;
        }, false));

        public static void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            Setup();
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }

        /// <summary>Wheel noise. 0 is silent, 1 is full speed.</summary>
        public static void SetRumble(float amount)
        {
            Setup();
            if (amount <= 0.01f)
            {
                if (rumble.isPlaying) rumble.Stop();
                return;
            }
            if (!rumble.isPlaying) rumble.Play();
            rumble.volume = Mathf.Clamp01(amount) * 0.35f;
            rumble.pitch = 0.75f + 0.35f * Mathf.Clamp01(amount);
        }

        static void Setup()
        {
            if (voices != null && voices[0] != null) return;
            var host = new GameObject("Sfx");
            UnityEngine.Object.DontDestroyOnLoad(host);
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = host.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }
            rumble = host.AddComponent<AudioSource>();
            rumble.clip = Chug;
            rumble.loop = true;
            rumble.playOnAwake = false;
            if (PlayerPrefs.GetInt("s7.muted", 0) == 1) AudioListener.volume = 0f;
        }

        // ---------------------------------------------------------------- Synthesis

        static AudioClip Make(string name, float seconds, Func<float, float, float> wave, bool fadeEdges = true)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            smoothState = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float sample = wave(t, seconds);
                if (fadeEdges)
                {
                    float edge = Mathf.Min(1f, (count - i) / (Rate * 0.01f));
                    sample *= edge;
                }
                data[i] = Mathf.Clamp(sample, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float smoothState;

        /// <summary>A one-pole low-pass filter: lower amounts give a darker sound.</summary>
        static float Smooth(float input, float amount)
        {
            smoothState += (input - smoothState) * amount;
            return smoothState;
        }

        static float Sine(float frequency, float t) => Mathf.Sin(2f * Mathf.PI * frequency * t);
        static float Square(float frequency, float t) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * frequency * t));
        static float Rand() => (float)Noise.NextDouble() * 2f - 1f;
        static float Lerp(float a, float b, float t) => a + (b - a) * Mathf.Clamp01(t);

        /// <summary>Quick attack, then a fall to silence by the end.</summary>
        static float Env(float t, float duration, float attack)
        {
            if (t < attack) return t / attack;
            float k = (t - attack) / Mathf.Max(0.0001f, duration - attack);
            return Mathf.Pow(1f - Mathf.Clamp01(k), 2f);
        }
    }
}
