using UnityEngine;

namespace MaterialTool.Runtime.Core
{
    /// <summary>
    /// EasingHelper is a high-performance utility class containing pure mathematical implementations 
    /// of Robert Penner's standard easing formulas.
    /// 
    /// Optimization Design:
    /// - Instead of relying on Unity's UnityEngine.AnimationCurve.Evaluate, which requires native heap allocation/evaluation,
    ///   this class uses pure CPU arithmetic.
    /// - It is 100% garbage collection (GC) free, meaning it creates zero memory allocations on every update frame.
    /// - It provides smooth interpolation modifiers for 30 distinct easing equations (In, Out, and InOut variations 
    ///   for Quadratic, Cubic, Quartic, Quintic, Sine, Exponential, Circular, Bounce, Elastic, and Back styles).
    /// </summary>
    public static class EasingHelper
    {
        public static float Evaluate(float t, EaseType type)
        {
            switch (type)
            {
                case EaseType.Linear: return t;
                case EaseType.QuadIn: return t * t;
                case EaseType.QuadOut: return t * (2f - t);
                case EaseType.QuadInOut: return t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;

                case EaseType.CubicIn: return t * t * t;
                case EaseType.CubicOut: return --t * t * t + 1f;
                case EaseType.CubicInOut: return t < 0.5f ? 4f * t * t * t : (t - 1f) * (2f * t - 2f) * (2f * t - 2f) + 1f;

                case EaseType.QuartIn: return t * t * t * t;
                case EaseType.QuartOut: return 1f - --t * t * t * t;
                case EaseType.QuartInOut: return t < 0.5f ? 8f * t * t * t * t : 1f - 8f * --t * t * t * t;

                case EaseType.QuintIn: return t * t * t * t * t;
                case EaseType.QuintOut: return 1f + --t * t * t * t * t;
                case EaseType.QuintInOut: return t < 0.5f ? 16f * t * t * t * t * t : 1f + 16f * --t * t * t * t * t;

                case EaseType.SineIn: return 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                case EaseType.SineOut: return Mathf.Sin(t * Mathf.PI * 0.5f);
                case EaseType.SineInOut: return 0.5f * (1f - Mathf.Cos(t * Mathf.PI));

                case EaseType.ExpoIn: return t == 0f ? 0f : Mathf.Pow(2f, 10f * (t - 1f));
                case EaseType.ExpoOut: return t == 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
                case EaseType.ExpoInOut:
                    if (t == 0f) return 0f;
                    if (t == 1f) return 1f;
                    if ((t *= 2f) < 1f) return 0.5f * Mathf.Pow(2f, 10f * (t - 1f));
                    return 0.5f * (2f - Mathf.Pow(2f, -10f * (t - 1f)));

                case EaseType.CircIn: return 1f - Mathf.Sqrt(1f - t * t);
                case EaseType.CircOut: return Mathf.Sqrt(1f - --t * t);
                case EaseType.CircInOut: return (t *= 2f) < 1f ? -0.5f * (Mathf.Sqrt(1f - t * t) - 1f) : 0.5f * (Mathf.Sqrt(1f - (t - 2f) * (t - 2f)) + 1f);

                case EaseType.BounceIn: return 1f - BounceOut(1f - t);
                case EaseType.BounceOut: return BounceOut(t);
                case EaseType.BounceInOut: return t < 0.5f ? (1f - BounceOut(1f - 2f * t)) * 0.5f : BounceOut(2f * t - 1f) * 0.5f + 0.5f;

                case EaseType.ElasticIn: return t == 0f ? 0f : t == 1f ? 1f : -Mathf.Pow(2f, 10f * (t -= 1f)) * Mathf.Sin((t - 0.1f) * (2f * Mathf.PI) / 0.4f);
                case EaseType.ElasticOut: return t == 0f ? 0f : t == 1f ? 1f : Mathf.Pow(2f, -10f * t) * Mathf.Sin((t - 0.1f) * (2f * Mathf.PI) / 0.4f) + 1f;
                case EaseType.ElasticInOut:
                    if (t == 0f) return 0f;
                    if (t == 1f) return 1f;
                    t *= 2f;
                    if (t < 1f) return -0.5f * Mathf.Pow(2f, 10f * (t -= 1f)) * Mathf.Sin((t - 0.1f) * (2f * Mathf.PI) / 0.4f);
                    return 0.5f * Mathf.Pow(2f, -10f * (t -= 1f)) * Mathf.Sin((t - 0.1f) * (2f * Mathf.PI) / 0.4f) + 1f;

                case EaseType.BackIn:
                    return t * t * ((1.70158f + 1f) * t - 1.70158f);
                case EaseType.BackOut:
                    return --t * t * ((1.70158f + 1f) * t + 1.70158f) + 1f;
                case EaseType.BackInOut:
                    float s = 1.70158f * 1.525f;
                    if ((t *= 2f) < 1f) return 0.5f * (t * t * ((s + 1f) * t - s));
                    return 0.5f * ((t -= 2f) * t * ((s + 1f) * t + s) + 2f);
            }
            return t;
        }

        private static float BounceOut(float t)
        {
            if (t < 1f / 2.75f) return 7.5625f * t * t;
            if (t < 2f / 2.75f) return 7.5625f * (t -= 1.5f / 2.75f) * t + 0.75f;
            if (t < 2.5f / 2.75f) return 7.5625f * (t -= 2.25f / 2.75f) * t + 0.9375f;
            return 7.5625f * (t -= 2.625f / 2.75f) * t + 0.984375f;
        }
    }
}
