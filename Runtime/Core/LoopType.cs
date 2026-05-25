namespace MaterialTool.Runtime.Core
{
    /// <summary>
    /// LoopType defines the looping behavior of a tween node when its repeat count is greater than zero or set to infinite.
    /// 
    /// Supported Loop Modes:
    /// - None: The tween plays once and stops when it reaches its final value.
    /// - Restart: Once the tween reaches the end, it immediately snaps back to the start value and starts playing forward again.
    /// - PingPong: Once the tween reaches the end, it reverses direction, animating backward from the end value to the start value,
    ///             and repeats this back-and-forth pattern.
    /// </summary>
    public enum LoopType
    {
        None,
        Restart,
        PingPong
    }
}
