using UnityEngine;

namespace MaterialTool.Editor
{
    /// <summary>
    /// CurvePresets provides pre-configured, commonly used AnimationCurve templates 
    /// for quick assignment in the custom inspector.
    /// 
    /// Supported Curves:
    /// - Linear: Constant interpolation rate.
    /// - EaseIn: Starts slowly, accelerating towards the end.
    /// - EaseOut: Starts quickly, decelerating towards the end.
    /// - EaseInOut: Starts slowly, accelerates in the middle, and decelerates at the end.
    /// - Bounce: Visual bouncing effect overshooting and settling on the end value.
    /// - Spring: Spring-like elastic overshoot and settle effect.
    /// - Flash: Starts instantly at full value and fades out linearly to zero.
    /// </summary>
    public static class CurvePresets
    {
        public static AnimationCurve Linear() => AnimationCurve.Linear(0f, 0f, 1f, 1f);

        public static AnimationCurve EaseIn() => new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0f), 
            new Keyframe(1f, 1f, 2f, 0f)
        );

        public static AnimationCurve EaseOut() => new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 2f), 
            new Keyframe(1f, 1f, 0f, 0f)
        );

        public static AnimationCurve EaseInOut() => AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public static AnimationCurve Bounce() => new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 4f),
            new Keyframe(0.3f, 1.2f, 0f, 0f),
            new Keyframe(0.6f, 0.9f, 0f, 0f),
            new Keyframe(0.85f, 1.05f, 0f, 0f),
            new Keyframe(1f, 1f, 0f, 0f)
        );

        public static AnimationCurve Spring() => new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 5f),
            new Keyframe(0.4f, 1.15f, 0f, 0f),
            new Keyframe(0.75f, 0.95f, 0f, 0f),
            new Keyframe(1f, 1f, 0f, 0f)
        );

        public static AnimationCurve Flash() => new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -3f),
            new Keyframe(1f, 0f, 0f, 0f)
        );
    }
}