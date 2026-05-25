using System.Reflection;
using MaterialTool.Runtime.Core;
using MaterialTool.Runtime.Models;
using MaterialTool.Runtime.Tweens;
using UnityEditor;
using UnityEngine;
using PlayMode = MaterialTool.Runtime.Core.PlayMode;

namespace MaterialTool.Editor
{
    /// <summary>
    /// EditorTweenRunner drives the Edit-Mode preview engine of the Material Property Tweener system.
    /// It simulates the playback of TweenGroups directly within the Unity Editor without requiring Play Mode.
    /// 
    /// Key Capabilities:
    /// - Editor Hook: Subscribes to EditorApplication.update to tick animations forward based on editor-time changes.
    /// - Safe Material Isolation: Leverages EditorPropertyWriter to apply values onto temporary preview materials,
    ///   making sure project assets are never modified on disk.
    /// - Active State Check: Stops automatically if the target GameObject is deselected or destroyed.
    /// - Viewport Refresh: Automatically forces SceneView and GameView repaints on every update to keep the preview visual fluid.
    /// </summary>
    public static class EditorTweenRunner
    {
        private static bool _isRunning;
        private static double _startTime;
        private static double _totalDuration;
        
        private static Renderer _targetRenderer;
        private static EditorPropertyWriter _writer;
        private static TweenGroup _rootGroup;

        public static void Run(TweenGroup group, Renderer renderer)
        {
            if (_isRunning) Stop(); 

            _targetRenderer = renderer;
            _rootGroup = group;
            _writer = new EditorPropertyWriter(renderer);
            
            _totalDuration = group.TotalDuration;
            _startTime = EditorApplication.timeSinceStartup;
            _isRunning = true;

            EditorApplication.update += Update;
        }

        public static void Stop()
        {
            if (!_isRunning) return;
            
            EditorApplication.update -= Update;
            _isRunning = false;
            
            if (_writer != null)
            {
                _writer.Cleanup();
                _writer = null;
            }
            
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        private static void Update()
        {
            if (_targetRenderer == null || Selection.activeGameObject != _targetRenderer.gameObject)
            {
                Stop();
                return;
            }

            double elapsed = EditorApplication.timeSinceStartup - _startTime;
    
            if (elapsed >= _totalDuration)
            {
                EvaluateGroup(_rootGroup, (float)_totalDuration, 0f);
                Stop();
                return;
            }

            EvaluateGroup(_rootGroup, (float)elapsed, 0f);
    
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll(); 
        }

        private static void EvaluateGroup(TweenGroup group, float elapsed, float offset)
        {
            float cursor = offset + group.Delay;
            var children = group.Children;

            foreach (var child in children)
            {
                float childStart = cursor + child.Delay;

                if (child is TweenGroup childGroup) EvaluateGroup(childGroup, elapsed, cursor);
                else if (child is FloatTweenData fData) EvaluateFloat(fData, elapsed, childStart);
                else if (child is ColorTweenData cData) EvaluateColor(cData, elapsed, childStart);
                else if (child is VectorTweenData vData) EvaluateVector(vData, elapsed, childStart);
                else if (child is TweenEventNode evNode) EvaluateEvent(evNode, elapsed, childStart);

                if (group.PlayMode == PlayMode.Sequence) cursor += child.TotalDuration;
            }
        }

        private static float GetLoopingT(float elapsed, float startT, float duration, LoopType loopType, int loops)
        {
            if (elapsed < startT) return 0f;
            if (duration <= 0f) return 1f;

            float localTime = elapsed - startT;
            float totalChildDuration = duration;

            if (loopType != LoopType.None && loops != 0)
            {
                if (loops > 0)
                {
                    totalChildDuration = duration * (loops + 1);
                }
                else 
                {
                    totalChildDuration = float.PositiveInfinity;
                }
            }

            if (localTime >= totalChildDuration)
            {
                if (loopType == LoopType.PingPong && loops > 0 && loops % 2 != 0)
                {
                    return 0f;
                }
                return 1f;
            }

            float currentCycle = localTime / duration;
            int cycleIndex = Mathf.FloorToInt(currentCycle);
            float cycleT = currentCycle - cycleIndex;

            if (loopType == LoopType.PingPong && cycleIndex % 2 != 0)
            {
                return 1f - cycleT;
            }
            return cycleT;
        }

        private static void EvaluateFloat(FloatTweenData data, float elapsed, float startT)
        {
            if (elapsed < startT) return; 

            string propName = data.PropertyName;
            if (string.IsNullOrEmpty(propName)) return;

            float dur = data.Duration;
            float t = GetLoopingT(elapsed, startT, dur, data.LoopType, data.Loops);
    
            float easedT = data.UsePresetCurve ? EasingHelper.Evaluate(t, data.EaseType) : data.Curve.Evaluate(t);
            float val = Mathf.LerpUnclamped(data.StartValue, data.EndValue, easedT);
            _writer.SetFloat(Shader.PropertyToID(propName), val);
        }

        private static void EvaluateColor(ColorTweenData data, float elapsed, float startT)
        {
            if (elapsed < startT) return;

            string propName = data.PropertyName;
            if (string.IsNullOrEmpty(propName)) return;

            float dur = data.Duration;
            float t = GetLoopingT(elapsed, startT, dur, data.LoopType, data.Loops);

            float easedT = data.UsePresetCurve ? EasingHelper.Evaluate(t, data.EaseType) : data.Curve.Evaluate(t);
            Color val = Color.LerpUnclamped(data.StartValue, data.EndValue, easedT);
            _writer.SetColor(Shader.PropertyToID(propName), val);
        }

        private static void EvaluateVector(VectorTweenData data, float elapsed, float startT)
        {
            if (elapsed < startT) return;

            string propName = data.PropertyName;
            if (string.IsNullOrEmpty(propName)) return;

            float dur = data.Duration;
            float t = GetLoopingT(elapsed, startT, dur, data.LoopType, data.Loops);

            float easedT = data.UsePresetCurve ? EasingHelper.Evaluate(t, data.EaseType) : data.Curve.Evaluate(t);
            Vector4 val = Vector4.LerpUnclamped(data.StartValue, data.EndValue, easedT);
            _writer.SetVector(Shader.PropertyToID(propName), val);
        }

        private static void EvaluateEvent(TweenEventNode data, float elapsed, float startT)
        {
        }
    }
}