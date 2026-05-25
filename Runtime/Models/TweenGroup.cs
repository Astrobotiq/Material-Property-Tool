using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using MaterialTool.Runtime.Core;
using MaterialTool.Runtime.Tweens;
using UnityEngine;
using UnityEngine.Events;
using PlayMode = MaterialTool.Runtime.Core.PlayMode;

namespace MaterialTool.Runtime.Models
{
    /// <summary>
    /// TweenGroup acts as the "Composite" node in the ITweenNode hierarchy.
    /// It can contain a list of child nodes (which can be either individual tweens or nested TweenGroups).
    /// 
    /// Key Capabilities:
    /// - Sequences vs Parallel Playback: Depending on its PlayMode setting, it runs children one after another 
    ///   or all at the same time.
    /// - Asynchronous Execution: Drives the execution of its children using UniTask.WhenAll (Parallel) or sequential 
    ///   awaits (Sequence), handling propagation of CancellationTokens cleanly.
    /// - OnComplete Callbacks: Triggers a persistent UnityEvent callback when the entire group completes playback.
    /// </summary>
    [Serializable]
    public class TweenGroup : ITweenNode
    {
        [SerializeField] private string _groupName = "New Group";
        [SerializeField] private PlayMode _playMode = PlayMode.Sequence;
        [SerializeField] private float _delay = 0f;
        [SerializeField] private UnityEvent _onComplete;

        [SerializeReference] private List<ITweenNode> _children = new();

        public string NodeName => _groupName;
        public PlayMode PlayMode => _playMode;
        public float Delay => Mathf.Max(0f, _delay);
        public IReadOnlyList<ITweenNode> Children => _children;

        public float TotalDuration
        {
            get
            {
                if (_children == null || _children.Count == 0) return Delay;

                if (_playMode == PlayMode.Sequence)
                {
                    float total = 0f;
                    foreach (var c in _children) total += c.TotalDuration;
                    return Delay + total;
                }
                else
                {
                    float max = 0f;
                    foreach (var c in _children) max = Mathf.Max(max, c.TotalDuration);
                    return Delay + max;
                }
            }
        }

        public async UniTask PlayAsync(MaterialPropertyController controller, CancellationToken token)
        {
            if (Delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: token);

            if (_children == null || _children.Count == 0) return;

            if (_playMode == PlayMode.Sequence)
            {
                foreach (var child in _children)
                {
                    token.ThrowIfCancellationRequested();
                    await child.PlayAsync(controller, token);
                }
            }
            else
            {
                var tasks = new UniTask[_children.Count];
                for (int i = 0; i < _children.Count; i++)
                    tasks[i] = _children[i].PlayAsync(controller, token);

                await UniTask.WhenAll(tasks);
            }
            
            token.ThrowIfCancellationRequested(); 
            _onComplete?.Invoke();
        }

        public void AddFloat() => _children.Add(new FloatTweenData());
        public void AddColor() => _children.Add(new ColorTweenData());
        public void AddVector() => _children.Add(new VectorTweenData());
        public void AddEvent() => _children.Add(new TweenEventNode());
        public void AddGroup() => _children.Add(new TweenGroup());
        public void RemoveAt(int index) => _children.RemoveAt(index);
    }
}
