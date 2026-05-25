using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("MaterialTool.Editor")]

namespace MaterialTool.Runtime.Core
{
    /// <summary>
    /// ITweenNode is the core interface for the Material Property Tweener system, implementing the Composite Design Pattern.
    /// It represents a unified node in an animation tree. Both individual animations (leaves like FloatTweenData, ColorTweenData)
    /// and animation groups (composites like TweenGroup) implement this interface, allowing them to be nested and treated uniformly.
    /// 
    /// Key Properties:
    /// - NodeName: The identifier of the node, used for visualization and runtime playback queries.
    /// - Delay: The initial waiting time in seconds before this specific node begins its animation logic.
    /// - TotalDuration: The total time (including Delay and loop iterations) required for this node to complete. 
    ///                  Used by the visual editor to calculate the timeline layout.
    /// - PlayAsync: An asynchronous method driven by UniTask that executes the animation logic, receiving a target controller
    ///              reference and a CancellationToken for safe interruption and cleanup.
    /// </summary>
    public interface ITweenNode
    {
        string NodeName { get; }
        float Delay { get; }
        float TotalDuration { get; }
        UniTask PlayAsync(MaterialPropertyController controller, CancellationToken token);
    }
}
