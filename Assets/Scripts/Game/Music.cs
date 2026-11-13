using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    public enum Mood { Title, Plan, Trip, Result }

    /// <summary>
    /// The soundtrack, composed and synthesised at startup: a cosy 16-bar loop in D major for a
    /// slow train ride. Two layers play in sync: "calm" (electric piano, bass, an ocarina melody)
    /// and "drive" (brushed drums and a music-box arpeggio) that fades in while the train runs.
    /// Rendering is spread over frames so loading never stalls.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        const int Rate = 22050;
        const float Bpm = 92f;
        const int Bars = 16;
        const float MasterVolume = 0.5f;
        const float FrameBudgetMs = 5f;
        const string PrefKey = "s7.music";

        static MusicPlayer instance;

        AudioSource calm, drive;
        float calmTarget = 1f, driveTarget = 0.6f;
        bool ready;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void Begin()
        {
            if (instance != null) return;
            var host = new GameObject("Music");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<MusicPlayer>();
        }

        public static void SetMood(Mood mood)
        {
            if (instance == null) return;
            switch (mood)
            {
                case Mood.Title: instance.calmTarget = 1f; instance.driveTarget = 0.65f; break;
                case Mood.Plan: instance.calmTarget = 1f; instance.driveTarget = 0f; break;
                case Mood.Trip: instance.calmTarget = 0.75f; instance.driveTarget = 1f; break;
                case Mood.Result: instance.calmTarget = 1f; instance.driveTarget = 0.3f; break;
            }
        }

        void Awake()
        {
            calm = gameObject.AddComponent<AudioSource>();
            drive = gameObject.AddComponent<AudioSource>();
            foreach (var source in new[] { calm, drive })
            {
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = 0f;
            }
            StartCoroutine(Compose());
        }

        void Update()
        {
            if (!ready) return;
            float k = 1f - Mathf.Exp(-1.5f * Time.unscaledDeltaTime);
            float master = Enabled ? MasterVolume : 0f;
            calm.volume = Mathf.Lerp(calm.volume, calmTarget * master, k);
            drive.volume = Mathf.Lerp(drive.volume, driveTarget * master * 0.85f, k);
        }

        // ---------------------------------------------------------------- Score

        struct Note
        {
            public float Beat, Length;
            public int Pitch;
            public float Volume;
            public int Voice;
        }

        const int Piano = 0, Bass = 1, Ocarina = 2, MusicBox = 3, Kick = 4, Brush = 5, Shaker = 6;

        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        static readonly int[][] Chords =
        {
            new[] { 50, 57, 61, 66 }, new[] { 47, 57, 62, 66 }, new[] { 55, 59, 62, 66 }, new[] { 57, 62, 64, 67, 57, 61, 64, 67 },
            new[] { 54, 57, 61, 64 }, new[] { 57, 59, 62, 66 }, new[] { 52, 55, 59, 62 }, new[] { 57, 61, 64, 67 },
            new[] { 50, 57, 61, 66 }, new[] { 57, 59, 63, 66 }, new[] { 52, 55, 59, 62 }, new[] { 55, 58, 62, 64 },
            new[] { 54, 57, 62, 66 }, new[] { 57, 59, 62, 66 }, new[] { 52, 55, 59, 62, 57, 61, 64, 67 }, new[] { 50, 57, 59, 64 },
        };

        static readonly int[] Roots = { 38, 35, 43, 45, 42, 35, 40, 45, 38, 35, 40, 43, 42, 35, 40, 38 };

        // Melody: bar, beat, length in beats, pitch.
        static readonly float[,] Tune =
        {
            { 0, 0, 1, 69 }, { 0, 1, 0.5f, 74 }, { 0, 1.5f, 0.5f, 76 }, { 0, 2, 2, 78 },
            { 1, 0, 0.5f, 76 }, { 1, 0.5f, 0.5f, 74 }, { 1, 1, 1, 71 }, { 1, 2, 2, 69 },
            { 2, 0, 1, 71 }, { 2, 1, 0.5f, 74 }, { 2, 1.5f, 0.5f, 78 }, { 2, 2, 1.5f, 76 }, { 2, 3.5f, 0.5f, 74 },
            { 3, 0, 3, 76 },
            { 4, 0, 1, 73 }, { 4, 1, 0.5f, 76 }, { 4, 1.5f, 0.5f, 78 }, { 4, 2, 1.5f, 81 }, { 4, 3.5f, 0.5f, 78 },
            { 5, 0, 1, 76 }, { 5, 1, 1, 74 }, { 5, 2, 2, 71 },
            { 6, 0, 0.5f, 67 }, { 6, 0.5f, 0.5f, 71 }, { 6, 1, 1, 74 }, { 6, 2, 1, 76 }, { 6, 3, 1, 79 },
            { 7, 0, 1, 78 }, { 7, 1, 1, 76 }, { 7, 2, 2, 73 },
            { 8, 0, 1, 69 }, { 8, 1, 0.5f, 74 }, { 8, 1.5f, 0.5f, 76 }, { 8, 2, 1.5f, 78 }, { 8, 3.5f, 0.5f, 81 },
            { 9, 0, 1, 78 }, { 9, 1, 1, 75 }, { 9, 2, 2, 71 },
            { 10, 0, 1, 76 }, { 10, 1, 0.5f, 79 }, { 10, 1.5f, 0.5f, 78 }, { 10, 2, 1, 76 }, { 10, 3, 1, 74 },
            { 11, 0, 1.5f, 70 }, { 11, 1.5f, 0.5f, 74 }, { 11, 2, 2, 76 },
            { 12, 0, 1, 78 }, { 12, 1, 0.5f, 76 }, { 12, 1.5f, 0.5f, 74 }, { 12, 2, 2, 69 },
            { 13, 0, 1, 71 }, { 13, 1, 0.5f, 73 }, { 13, 1.5f, 0.5f, 74 }, { 13, 2, 2, 78 },
            { 14, 0, 1, 76 }, { 14, 1, 0.5f, 74 }, { 14, 1.5f, 0.5f, 76 }, { 14, 2, 2, 73 },
            { 15, 0, 3, 74 },
        };

        static void Score(List<Note> calm, List<Note> drive)
        {
            for (int bar = 0; bar < Bars; bar++)
            {
                float b0 = bar * 4f;
                var chord = Chords[bar];
                bool split = chord.Length > 4;
                for (int k = 0; k < 4; k++)
                {
                    if (split)
                    {
                        calm.Add(new Note { Beat = b0, Length = 1.9f, Pitch = chord[k], Volume = 0.11f, Voice = Piano });
                        calm.Add(new Note { Beat = b0 + 2f, Length = 1.9f, Pitch = chord[k + 4], Volume = 0.1f, Voice = Piano });
                    }
                    else
                    {
                        calm.Add(new Note { Beat = b0, Length = 1.8f, Pitch = chord[k], Volume = 0.11f, Voice = Piano });
                        calm.Add(new Note { Beat = b0 + 2.5f, Length = 1.3f, Pitch = chord[k], Volume = 0.08f, Voice = Piano });
                    }
                }

                int root = Roots[bar];
                int next = Roots[(bar + 1) % Bars];
                calm.Add(new Note { Beat = b0, Length = 1.4f, Pitch = root, Volume = 0.3f, Voice = Bass });
                calm.Add(new Note { Beat = b0 + 2f, Length = 0.9f, Pitch = root + 7, Volume = 0.24f, Voice = Bass });
                calm.Add(new Note { Beat = b0 + 3.5f, Length = 0.4f, Pitch = next + (next > root ? -1 : 1), Volume = 0.2f, Voice = Bass });

                // Drive layer: kick, brushes, a swung shaker and a music-box arpeggio.
                drive.Add(new Note { Beat = b0, Length = 0.3f, Volume = 0.42f, Voice = Kick });
                drive.Add(new Note { Beat = b0 + 2f, Length = 0.3f, Volume = 0.36f, Voice = Kick });
                if (bar % 2 == 1) drive.Add(new Note { Beat = b0 + 2.5f, Length = 0.3f, Volume = 0.24f, Voice = Kick });
                drive.Add(new Note { Beat = b0 + 1f, Length = 0.25f, Volume = 0.15f, Voice = Brush });
                drive.Add(new Note { Beat = b0 + 3f, Length = 0.25f, Volume = 0.15f, Voice = Brush });
                for (int e = 0; e < 8; e++)
                {
                    float swing = e % 2 == 1 ? 0.16f : 0f;
                    drive.Add(new Note { Beat = b0 + e * 0.5f + swing, Length = 0.06f, Volume = e % 2 == 0 ? 0.05f : 0.035f, Voice = Shaker });
                    int[] pattern = { 0, 1, 2, 3, 2, 1, 2, 3 };
                    int tone = chord[(split && e >= 4 ? 4 : 0) + pattern[e]] + 12;
                    drive.Add(new Note { Beat = b0 + e * 0.5f, Length = 0.45f, Pitch = tone, Volume = 0.045f, Voice = MusicBox });
                }
            }

            for (int i = 0; i < Tune.GetLength(0); i++)
                calm.Add(new Note
                {
                    Beat = Tune[i, 0] * 4f + Tune[i, 1], Length = Tune[i, 2], Pitch = (int)Tune[i, 3], Volume = 0.1f, Voice = Ocarina,
                });
        }

        // ---------------------------------------------------------------- Rendering

        IEnumerator Compose()
        {
            yield return null;
            float secondsPerBeat = 60f / Bpm;
            int length = Mathf.RoundToInt(Bars * 4 * secondsPerBeat * Rate);
            var calmNotes = new List<Note>();
            var driveNotes = new List<Note>();
            Score(calmNotes, driveNotes);

            var calmBuffer = new float[length];
            var driveBuffer = new float[length];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var noise = new System.Random(7);

            foreach (var (notes, buffer) in new[] { (calmNotes, calmBuffer), (driveNotes, driveBuffer) })
                foreach (var note in notes)
                {
                    Render(note, buffer, secondsPerBeat, noise);
                    if (clock.Elapsed.TotalMilliseconds > FrameBudgetMs)
                    {
                        yield return null;
                        clock.Restart();
                    }
                }

            var reverb = new Reverb();
            yield return reverb.Apply(calmBuffer, 0.24f);
            yield return reverb.Apply(driveBuffer, 0.14f);
            Normalise(calmBuffer, 0.8f);
            Normalise(driveBuffer, 0.8f);

            calm.clip = Clip("Calm", calmBuffer);
            drive.clip = Clip("Drive", driveBuffer);
            calm.Play();
            drive.Play();
            ready = true;
        }

        static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create("Seat No.7 " + name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void Normalise(float[] data, float peak)
        {
            float max = 0f;
            foreach (float v in data) max = Mathf.Max(max, Mathf.Abs(v));
            if (max < 1e-4f) return;
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;
        }

        /// <summary>Adds one note into the loop; anything ringing past the end wraps to the start.</summary>
        static void Render(Note note, float[] buffer, float secondsPerBeat, System.Random noise)
        {
            int start = Mathf.RoundToInt(note.Beat * secondsPerBeat * Rate);
            float held = note.Length * secondsPerBeat;
            float tail = note.Voice == Piano ? 1.2f : note.Voice == Bass ? 0.25f : note.Voice == Ocarina ? 0.15f : note.Voice == MusicBox ? 0.6f : 0f;
            int count = Mathf.RoundToInt((held + tail) * Rate);
            float f = note.Pitch > 0 ? Hz(note.Pitch) : 0f;
            float lowpass = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / Rate;
                float release = t < held ? 1f : Mathf.Clamp01(1f - (t - held) / Mathf.Max(0.001f, tail));
                float sample = 0f;
                switch (note.Voice)
                {
                    case Piano:
                    {
                        float env = Mathf.Min(1f, t / 0.006f) * Mathf.Exp(-t * 1.1f) * release;
                        float tine = Mathf.Sin(2f * Mathf.PI * f * 7f * t) * Mathf.Exp(-t * 14f) * 0.12f;
                        sample = (Sine(f, t) + 0.25f * Sine(2f * f, t) * Mathf.Exp(-t * 3f) + 0.06f * Sine(3f * f, t) + tine)
                                 * env * (1f + 0.07f * Mathf.Sin(2f * Mathf.PI * 4.5f * t));
                        break;
                    }
                    case Bass:
                    {
                        float env = Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t * 1.6f) * release;
                        sample = (Sine(f, t) + 0.3f * Sine(2f * f, t)) * env;
                        break;
                    }
                    case Ocarina:
                    {
                        float env = Mathf.Min(1f, t / 0.05f) * release * (0.85f + 0.15f * Mathf.Exp(-t * 4f));
                        float vibrato = 1f + (t > 0.18f ? 0.006f * Mathf.Sin(2f * Mathf.PI * 5f * t) : 0f);
                        float breath = ((float)noise.NextDouble() * 2f - 1f);
                        lowpass += (breath - lowpass) * 0.08f;
                        sample = (Sine(f * vibrato, t) + 0.12f * Sine(2f * f * vibrato, t) + 0.05f * Sine(3f * f, t) + lowpass * 0.05f) * env;
                        break;
                    }
                    case MusicBox:
                    {
                        float env = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t * 4f) * release;
                        sample = (Sine(f, t) + 0.35f * Sine(f * 4.01f, t) * Mathf.Exp(-t * 9f)) * env;
                        break;
                    }
                    case Kick:
                    {
                        float sweep = Mathf.Lerp(120f, 45f, Mathf.Clamp01(t / 0.12f));
                        sample = Mathf.Sin(2f * Mathf.PI * sweep * t) * Mathf.Exp(-t * 14f);
                        break;
                    }
                    case Brush:
                    {
                        float n = (float)noise.NextDouble() * 2f - 1f;
                        lowpass += (n - lowpass) * 0.35f;
                        sample = lowpass * Mathf.Min(1f, t / 0.012f) * Mathf.Exp(-t * 16f);
                        break;
                    }
                    case Shaker:
                    {
                        float n = (float)noise.NextDouble() * 2f - 1f;
                        sample = (n - lowpass) * Mathf.Exp(-t * 60f);
                        lowpass += (n - lowpass) * 0.5f;
                        break;
                    }
                }
                int at = (start + i) % buffer.Length;
                buffer[at] += sample * note.Volume;
            }
        }

        static float Sine(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);

        /// <summary>A small Schroeder reverb, run over the loop twice so its tail wraps seamlessly.</summary>
        sealed class Reverb
        {
            static readonly int[] CombDelays = { 558, 594, 638, 678 };
            static readonly int[] AllpassDelays = { 112, 278 };
            const float Feedback = 0.8f;
            const float Damp = 0.25f;

            public IEnumerator Apply(float[] buffer, float wet)
            {
                int n = buffer.Length;
                var combs = new float[CombDelays.Length][];
                var combIndex = new int[CombDelays.Length];
                var combStore = new float[CombDelays.Length];
                for (int c = 0; c < combs.Length; c++) combs[c] = new float[CombDelays[c]];
                var passes = new float[AllpassDelays.Length][];
                var passIndex = new int[AllpassDelays.Length];
                for (int a = 0; a < passes.Length; a++) passes[a] = new float[AllpassDelays[a]];
                var output = new float[n];
                var clock = System.Diagnostics.Stopwatch.StartNew();

                for (int i = 0; i < n * 2; i++)
                {
                    float input = buffer[i % n] * 0.25f;
                    float sum = 0f;
                    for (int c = 0; c < combs.Length; c++)
                    {
                        float delayed = combs[c][combIndex[c]];
                        combStore[c] = delayed * (1f - Damp) + combStore[c] * Damp;
                        combs[c][combIndex[c]] = input + combStore[c] * Feedback;
                        combIndex[c] = (combIndex[c] + 1) % combs[c].Length;
                        sum += delayed;
                    }
                    for (int a = 0; a < passes.Length; a++)
                    {
                        float delayed = passes[a][passIndex[a]];
                        float next = sum + delayed * 0.5f;
                        passes[a][passIndex[a]] = next;
                        passIndex[a] = (passIndex[a] + 1) % passes[a].Length;
                        sum = delayed - next * 0.5f;
                    }
                    if (i >= n) output[i - n] = sum;
                    if ((i & 4095) == 0 && clock.Elapsed.TotalMilliseconds > FrameBudgetMs)
                    {
                        yield return null;
                        clock.Restart();
                    }
                }
                for (int i = 0; i < n; i++) buffer[i] += output[i] * wet;
            }
        }
    }
}
