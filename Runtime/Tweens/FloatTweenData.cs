using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MaterialTool.Runtime.Core;
using UnityEngine;

namespace MaterialTool.Runtime.Tweens
{
    /// <summary>
    /// FloatTweenData is a leaf node in the ITweenNode hierarchy that animates a single float-type property 
    /// on a material (e.g. _GlowIntensity, _DissolveAmount, _Cutoff).
    /// 
    /// Capabilities:
    /// - Range Interpolation: Smoothly interpolates from a start float value to an end float value.
    /// - Timing & Easing: Supports custom AnimationCurve keys or pure math-based EaseType presets.
    /// - Time Scaling: Toggleable between scaled and unscaled delta times (ideal for UI/pausable situations).
    /// - Looping Controls: LoopType.Restart and LoopType.PingPong support with finite repeat counts or infinite looping.
    /// </summary>
    [Serializable]
    public class FloatTweenData : ITweenNode
    {
        [SerializeField] private string _nodeName = "Float Tween";
        [SerializeField] private string _propertyName;
        [SerializeField] private float _startValue;
        [SerializeField] private float _endValue;
        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private float _delay = 0f;
        [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [SerializeField] private bool _useUnscaledTime = false;
        [SerializeField] private bool _usePresetCurve = false;
        [SerializeField] private EaseType _easeType = EaseType.Linear;
        [SerializeField] private LoopType _loopType = LoopType.None;
        [SerializeField] private int _loops = 0;

#if UNITY_EDITOR
        internal string PropertyName => _propertyName;
        internal float StartValue => _startValue;
        internal float EndValue => _endValue;
        internal float Duration => _duration;
        internal AnimationCurve Curve => _curve;
        internal bool UseUnscaledTime => _useUnscaledTime;
        internal bool UsePresetCurve => _usePresetCurve;
        internal EaseType EaseType => _easeType;
        internal LoopType LoopType => _loopType;
        internal int Loops => _loops;
#endif

        public string NodeName => _nodeName;
        public float Delay => Mathf.Max(0f, _delay);
        public float TotalDuration
        {
            get
            {
                float baseDur = Delay + Mathf.Max(0f, _duration);
                if (_loopType == LoopType.None || _loops == 0) return baseDur;
                if (_loops < 0) return float.PositiveInfinity;
                return Delay + (Mathf.Max(0f, _duration) * (_loops + 1));
            }
        }

        public async UniTask PlayAsync(MaterialPropertyController controller, CancellationToken token)
        {
            if (string.IsNullOrEmpty(_propertyName)) return;

            int id = Shader.PropertyToID(_propertyName);
            int remainingLoops = _loops;
            bool isForward = true;

            do
            {
                if (Delay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(Delay), cancellationToken: token);

                float elapsed = 0f;
                float from = isForward ? _startValue : _endValue;
                float to = isForward ? _endValue : _startValue;

                while (elapsed < _duration)
                {
                    token.ThrowIfCancellationRequested();

                    elapsed += (_useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * controller.SpeedScale;
                    float pct = Mathf.Clamp01(elapsed / _duration);
                    float easedT = _usePresetCurve ? EasingHelper.Evaluate(pct, _easeType) : _curve.Evaluate(pct);
                    float value = Mathf.LerpUnclamped(from, to, easedT);

                    controller.SetFloat(id, value);

                    await UniTask.Yield(PlayerLoopTiming.Update, token);
                }

                controller.SetFloat(id, to);

                if (_loopType == LoopType.None)
                {
                    break;
                }
                else if (_loopType == LoopType.Restart)
                {
                }
                else if (_loopType == LoopType.PingPong)
                {
                    isForward = !isForward;
                }

                if (remainingLoops > 0)
                {
                    remainingLoops--;
                }
                else if (remainingLoops == 0)
                {
                    break;
                }
            } while (true);
        }
    }
}
