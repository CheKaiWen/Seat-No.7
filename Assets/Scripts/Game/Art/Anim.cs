using System;
using System.Collections;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>Small coroutine tweens and easing curves.</summary>
    public static class Anim
    {
        static Runner runner;

        sealed class Runner : MonoBehaviour { }

        /// <summary>Starts a coroutine on an object that lives for the whole game.</summary>
        public static Coroutine Go(IEnumerator routine)
        {
            if (runner == null)
            {
                var host = new GameObject("Anim Runner");
                UnityEngine.Object.DontDestroyOnLoad(host);
                runner = host.AddComponent<Runner>();
            }
            return runner.StartCoroutine(routine);
        }

        public static void Stop(Coroutine routine)
        {
            if (routine != null && runner != null) runner.StopCoroutine(routine);
        }

        public static IEnumerator Over(float seconds, Action<float> step)
        {
            float time = 0f;
            while (time < seconds)
            {
                step(Mathf.Clamp01(time / seconds));
                yield return null;
                time += Time.deltaTime;
            }
            step(1f);
        }

        public static IEnumerator Wait(float seconds)
        {
            float time = 0f;
            while (time < seconds)
            {
                yield return null;
                time += Time.deltaTime;
            }
        }

        public static float Out(float t) => 1f - (1f - t) * (1f - t);
        public static float In(float t) => t * t;
        public static float InOut(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;

        /// <summary>Overshoots a little, then settles.</summary>
        public static float Back(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        /// <summary>0 at both ends, 1 in the middle.</summary>
        public static float Hump(float t) => Mathf.Sin(t * Mathf.PI);

        public static float Bounce(float t)
        {
            const float n1 = 7.5625f, d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) return n1 * (t -= 1.5f / d1) * t + 0.75f;
            if (t < 2.5f / d1) return n1 * (t -= 2.25f / d1) * t + 0.9375f;
            return n1 * (t -= 2.625f / d1) * t + 0.984375f;
        }

        /// <summary>A point on the arc from a to b that rises by height in the middle.</summary>
        public static Vector3 Arc(Vector3 a, Vector3 b, float height, float t) =>
            Vector3.Lerp(a, b, t) + Vector3.up * (height * Hump(t));
    }
}
