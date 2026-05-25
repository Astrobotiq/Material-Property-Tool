using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using MaterialTool.Runtime.Models;
using UnityEngine;
using MaterialTool.Runtime.Core;

namespace MaterialTool.Runtime
{
    /// <summary>
    /// MaterialPropertyController is the central orchestrator component attached to GameObjects.
    /// It manages the lifetime of all assigned TweenGroups, processes property modifications, 
    /// and flushes changes to the GPU in a highly optimized batch.
    /// 
    /// Core Responsibilities:
    /// - High-Performance Update Batching: Avoids duplicate native updates by accumulating changes in a 
    ///   local MaterialPropertyBlock and applying them exactly once per frame during LateUpdate (Dirty-Queue pattern).
    /// - Memory Safety: Controls UI fallback caching to prevent material resource leaks when targeting UI Graphics.
    /// - Asynchronous Playback Management: Maintains active task tracking using linked CancellationTokenSources. 
    ///   Re-triggering the same group cancels previous tasks automatically (restarts cleanly).
    /// - Fast Runtime Cache: Stores a flat lookup dictionary mapping group names to TweenGroup objects,
    ///   reducing recursive search cost from O(N) to O(1).
    /// </summary>
    public class MaterialPropertyController : MonoBehaviour
    {
        [SerializeField] private List<TweenGroup> _groups = new();
        [SerializeField] private TargetMode _targetMode = TargetMode.MaterialPropertyBlock;
        [SerializeField, Range(0f, 5f)] private float _speedScale = 1f;

        private Renderer _renderer;
        private UnityEngine.UI.Graphic _graphic;
        private MaterialPropertyBlock _block;
        private Material _materialInstance;

        private Dictionary<string, CancellationTokenSource> _activeTasks = new();
        private Dictionary<string, TweenGroup> _groupCache = new();
        private bool _isCacheDirty = true;
        private bool _isDirty;

        public TargetMode TargetModeSetting => _targetMode;
        public float SpeedScale => Mathf.Max(0f, _speedScale);

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _graphic = GetComponent<UnityEngine.UI.Graphic>();
            _block = new MaterialPropertyBlock();

            if (_targetMode == TargetMode.MaterialInstance)
            {
                if (_renderer != null) _materialInstance = _renderer.material;
                else if (_graphic != null) _materialInstance = _graphic.material;
            }

            RebuildCache();
        }

        public void MarkCacheDirty()
        {
            _isCacheDirty = true;
        }

        public void RebuildCache()
        {
            _groupCache.Clear();
            foreach (var group in _groups)
            {
                CacheGroupRecursive(group);
            }
            _isCacheDirty = false;
        }

        private void CacheGroupRecursive(TweenGroup group)
        {
            if (group == null || string.IsNullOrEmpty(group.NodeName)) return;

            if (!_groupCache.ContainsKey(group.NodeName))
            {
                _groupCache[group.NodeName] = group;
            }
            else
            {
                Debug.LogWarning($"[MaterialTool] Duplicate group name found: '{group.NodeName}'. Only the first will be cached.", this);
            }

            foreach (var child in group.Children)
            {
                if (child is TweenGroup childGroup)
                {
                    CacheGroupRecursive(childGroup);
                }
            }
        }

        public void SetFloat(int id, float value)
        {
            if (_targetMode == TargetMode.MaterialPropertyBlock && _renderer != null)
            {
                _block.SetFloat(id, value);
                _isDirty = true;
            }
            else if (_targetMode == TargetMode.MaterialInstance)
            {
                if (_materialInstance != null) _materialInstance.SetFloat(id, value);
            }
            else if (_targetMode == TargetMode.SharedMaterial)
            {
                if (_renderer != null && _renderer.sharedMaterial != null) _renderer.sharedMaterial.SetFloat(id, value);
                else if (_graphic != null && _graphic.material != null) _graphic.material.SetFloat(id, value);
            }
        }

        public void SetColor(int id, Color value)
        {
            if (_targetMode == TargetMode.MaterialPropertyBlock && _renderer != null)
            {
                _block.SetColor(id, value);
                _isDirty = true;
            }
            else if (_targetMode == TargetMode.MaterialInstance)
            {
                if (_materialInstance != null) _materialInstance.SetColor(id, value);
            }
            else if (_targetMode == TargetMode.SharedMaterial)
            {
                if (_renderer != null && _renderer.sharedMaterial != null) _renderer.sharedMaterial.SetColor(id, value);
                else if (_graphic != null && _graphic.material != null) _graphic.material.SetColor(id, value);
            }
        }

        public void SetVector(int id, Vector4 value)
        {
            if (_targetMode == TargetMode.MaterialPropertyBlock && _renderer != null)
            {
                _block.SetVector(id, value);
                _isDirty = true;
            }
            else if (_targetMode == TargetMode.MaterialInstance)
            {
                if (_materialInstance != null) _materialInstance.SetVector(id, value);
            }
            else if (_targetMode == TargetMode.SharedMaterial)
            {
                if (_renderer != null && _renderer.sharedMaterial != null) _renderer.sharedMaterial.SetVector(id, value);
                else if (_graphic != null && _graphic.material != null) _graphic.material.SetVector(id, value);
            }
        }

        private void LateUpdate()
        {
            if (_isDirty && _targetMode == TargetMode.MaterialPropertyBlock && _renderer != null)
            {
                _renderer.SetPropertyBlock(_block);
                _isDirty = false;
            }
        }

        public void Play(string groupName, Action onComplete = null)
        {
            if (_isCacheDirty) RebuildCache();
            var group = FindGroup(groupName);
            if (group == null)
            {
                Debug.LogWarning($"[MaterialTool] A tween group named '{groupName}' could not be found.", this);
                return;
            }

            if (_activeTasks.TryGetValue(groupName, out var existing))
            {
                existing.Cancel();
                existing.Dispose();
            }

            var cts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            _activeTasks[groupName] = cts;

            RunGroupAsync(group, cts.Token, onComplete).Forget(); 
        }

        public void Stop(string groupName)
        {
            if (_activeTasks.TryGetValue(groupName, out var cts))
            {
                cts.Cancel();
                cts.Dispose();
                _activeTasks.Remove(groupName);
            }
        }

        public void StopAll()
        {
            foreach (var cts in _activeTasks.Values)
            {
                cts.Cancel();
                cts.Dispose();
            }
            _activeTasks.Clear();
        }

        private async UniTaskVoid RunGroupAsync(TweenGroup group, CancellationToken token, Action onComplete)
        {
            try
            {
                await group.PlayAsync(this, token);
                onComplete?.Invoke(); 
            }
            catch (System.OperationCanceledException)
            {
            }
            finally
            {
                if (_activeTasks.TryGetValue(group.NodeName, out var cts))
                {
                    cts.Dispose();
                    _activeTasks.Remove(group.NodeName);
                }
            }
        }

        private TweenGroup FindGroup(string name)
        {
            if (_isCacheDirty) RebuildCache();
            return _groupCache.TryGetValue(name, out var found) ? found : null;
        }

        private void OnDestroy()
        {
            StopAll();
        }

#if UNITY_EDITOR
        public List<TweenGroup> EditorGroups => _groups;
#endif
    }
}
