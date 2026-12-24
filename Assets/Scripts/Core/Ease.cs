using System;
using System.Collections;
using UnityEngine;

namespace LostPassenger.Core
{
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t == 0f || t == 1f) return t;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        /// <summary>
        /// Runs on unscaled time by default so UI/pause animations stay alive at Time.timeScale = 0.
        /// Pass unscaled: false for gameplay tweens that should pause or freeze on hit-stop.
        /// </summary>
        public static IEnumerator Tween(
            float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
        {
            if (duration <= 0f)
            {
                apply(1f);
                yield break;
            }

            for (float elapsed = 0f; elapsed < duration;)
            {
                float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);
                apply(ease != null ? ease(t) : t);
                yield return null;
            }

            apply(1f);
        }
    }
}
