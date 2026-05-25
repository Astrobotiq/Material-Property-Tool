namespace MaterialTool.Runtime.Core
{
    /// <summary>
    /// PlayMode defines how a TweenGroup schedules and executes its child nodes during playback.
    /// 
    /// Supported Execution Modes:
    /// - Sequence: Child nodes are executed sequentially in the order they are listed. 
    ///             Each child must complete its animation before the next child begins.
    /// - Parallel: All child nodes are executed concurrently at the same time. The group completes
    ///             only when the longest-running child node completes.
    /// </summary>
    public enum PlayMode
    {
        Sequence,
        Parallel
    }
}
