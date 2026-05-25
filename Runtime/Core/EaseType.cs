namespace MaterialTool.Runtime.Core
{
    /// <summary>
    /// EaseType represents the set of supported mathematical smoothing equations (often known as Robert Penner's easing functions).
    /// These functions alter the interpolation speed over time, allowing animations to start slow, speed up, bounce, or bounce back
    /// instead of moving at a flat, constant linear rate.
    /// 
    /// Supported Easing Categories:
    /// - Linear: Constant speed.
    /// - Quad, Cubic, Quart, Quint: Polynomial transitions (In, Out, InOut) for soft accelerations.
    /// - Sine: Soft wave-like smooth transitions.
    /// - Expo: Extremely steep exponential curves.
    /// - Circ: Circular curves matching sphere curvatures.
    /// - Bounce: Simulated physics bounce at the start, end, or both.
    /// - Elastic: Spring-like overshoot oscillations.
    /// - Back: Slight overshoot backing before accelerating forward.
    /// </summary>
    public enum EaseType
    {
        Linear,
        QuadIn, QuadOut, QuadInOut,
        CubicIn, CubicOut, CubicInOut,
        QuartIn, QuartOut, QuartInOut,
        QuintIn, QuintOut, QuintInOut,
        SineIn, SineOut, SineInOut,
        ExpoIn, ExpoOut, ExpoInOut,
        CircIn, CircOut, CircInOut,
        BounceIn, BounceOut, BounceInOut,
        ElasticIn, ElasticOut, ElasticInOut,
        BackIn, BackOut, BackInOut
    }
}
