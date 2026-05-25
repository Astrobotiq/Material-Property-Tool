using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MaterialTool.Runtime.Core;
using UnityEngine;
using UnityEngine.Events;

namespace MaterialTool.Runtime.Tweens
{
    /// <summary>
    /// TweenEventNode is a leaf node in the ITweenNode hierarchy that triggers a UnityEvent callback 
    /// after a specified Delay has elapsed.
    /// 
    /// Key Capabilities:
    /// - Timing Control: Allows embedding gameplay triggers directly inside parallel or sequential animation groups.
    /// - Editor Debug Logging: Writes a console message when triggered in the Edit-Mode preview, making it easy
    ///   to verify timing without running the game.
    /// - UnityEvent Binding: Can call any public function or script method persistently defined in the inspector.
    /// </summary>
    [Serializable]
    public class TweenEventNode : ITweenNode
    {
        [SerializeField] private string _nodeName = "Event Trigger";
        [SerializeField] private float _delay = 0f;
        [SerializeField] private UnityEvent _onTrigger = new();

#if UNITY_EDITOR
        internal UnityEvent OnTriggerEvent => _onTrigger;
#endif

        public string NodeName => _nodeName;
        public float Delay => Mathf.Max(0f, _delay);
        public float TotalDuration => Delay;

        public async UniTask PlayAsync(MaterialPropertyController controller, CancellationToken token)
        {
            if (Delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: token);

            token.ThrowIfCancellationRequested();
            
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Debug.Log($"[MaterialTool Editor] Event triggered: '{_nodeName}'");
            }
#endif
            _onTrigger?.Invoke();
        }
    }
}
