using System;
using System.Collections.Generic;
using System.Reflection;
using MaterialTool.Runtime;
using MaterialTool.Runtime.Core;
using MaterialTool.Runtime.Models;
using MaterialTool.Runtime.Tweens;
using UnityEditor;
using UnityEngine;
using PlayMode = MaterialTool.Runtime.Core.PlayMode;

namespace MaterialTool.Editor
{
    /// <summary>
    /// MaterialPropertyControllerEditor is the custom inspector interface for the MaterialPropertyController component.
    /// It provides a visual authoring environment for artists and developers to design material animation timelines.
    /// 
    /// Key Capabilities:
    /// - Interactive Visual Timeline: Displays a multi-track timeline visualization of the animation nodes. 
    ///   Includes an interactive drag-and-drop mechanism (backed by hotControl) to modify delays in real-time.
    ///   Handles infinite loop animations by visualizing a single cycle per node.
    /// - Property Reflection Scanner: Scans the target GameObject's shader and generates filtered dropdown lists 
    ///   of matching property types (Float, Color, Vector4), preventing manual entry errors.
    /// - Hierarchy Management: Supports adding, removing, and dynamically reordering (▲/▼) nested groups and leaf nodes.
    /// - Live In-Editor Preview: Runs the EditorTweenRunner to test animations directly in the SceneView without starting playmode.
    /// - UI Fallback Warnings: Warns users if they attempt to use MaterialPropertyBlock with UI Graphic components.
    /// </summary>
    [CustomEditor(typeof(MaterialPropertyController))]
    public class MaterialPropertyControllerEditor : UnityEditor.Editor
    {
        private readonly Dictionary<int, bool> _timelineToggle = new();

        private static readonly Color ColorDelayBar   = new Color(0.45f, 0.45f, 0.45f, 0.5f);
        private static readonly Color ColorFloatBar   = new Color(0.27f, 0.60f, 0.95f, 0.85f);
        private static readonly Color ColorColorBar   = new Color(0.95f, 0.55f, 0.27f, 0.85f);
        private static readonly Color ColorVectorBar  = new Color(0.75f, 0.45f, 0.95f, 0.85f);
        private static readonly Color ColorEventBar   = new Color(0.85f, 0.85f, 0.20f, 0.85f);
        private static readonly Color ColorGroupBar   = new Color(0.45f, 0.85f, 0.60f, 0.85f);
        private static readonly Color ColorBackground = new Color(0.15f, 0.15f, 0.15f, 0.4f);
        private static readonly Color ColorRuler      = new Color(0.6f,  0.6f,  0.6f,  0.5f);

        private const float TimelineHeight  = 18f;
        private const float TimelinePadding = 4f;
        private const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;

        private int _activeDragIndex = -1;
        private float _dragStartMouseX;
        private float _dragStartDelay;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var controller = (MaterialPropertyController)target;
            var groups = controller.EditorGroups;
            var groupsProp = serializedObject.FindProperty("_groups");

            var renderer = controller.GetComponent<Renderer>();
            var graphic = controller.GetComponent<UnityEngine.UI.Graphic>();
            if (graphic != null && renderer == null && controller.TargetModeSetting == TargetMode.MaterialPropertyBlock)
            {
                EditorGUILayout.HelpBox("UI Graphic components do not support MaterialPropertyBlock. Please change Target Mode to 'Material Instance' or 'Shared Material'.", MessageType.Error);
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_targetMode"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_speedScale"));
            EditorGUILayout.Space(6);

            EditorGUILayout.LabelField("Tween Groups", EditorStyles.boldLabel);
            EditorGUILayout.Space(2);

            for (int i = 0; i < groups.Count; i++)
            {
                int ci = i;
                var groupProp = groupsProp.GetArrayElementAtIndex(ci);
                DrawRootGroup(groups[i], groupProp, ci, () => { groups.RemoveAt(ci); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); }); 
                EditorGUILayout.Space(6);
            }

            if (GUILayout.Button("+ Add Root Group", GUILayout.Height(28)))
            {
                groups.Add(new TweenGroup());
                controller.MarkCacheDirty();
                EditorUtility.SetDirty(target);
            }

            if (Application.isPlaying && groups.Count > 0)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Test (Play Mode)", EditorStyles.boldLabel);
                foreach (var g in groups)
                    if (GUILayout.Button($"▶  Play \"{g.NodeName}\""))
                        controller.Play(g.NodeName);
            }
            else if (!Application.isPlaying && groups.Count > 0)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Preview (Edit Mode)", EditorStyles.boldLabel);
    
                var rnd = controller.GetComponent<Renderer>();
    
                foreach (var g in groups)
                {
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button($"👁  Preview \"{g.NodeName}\""))
                    {
                        EditorTweenRunner.Run(g, rnd);
                    }
                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.Space(2);
                if (GUILayout.Button("⏹ Stop Preview / Reset", GUILayout.Height(24)))
                {
                    EditorTweenRunner.Stop();
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawRootGroup(TweenGroup group, SerializedProperty groupProp, int index, Action onRemove)
        {
            int id = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(group);
            if (!_timelineToggle.ContainsKey(id)) _timelineToggle[id] = false;

            var box = new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(8, 8, 6, 6) };
            EditorGUILayout.BeginVertical(box);

            EditorGUILayout.BeginHorizontal();

            var groupIcon = EditorGUIUtility.IconContent("d_Folder Icon");
            if (groupIcon != null && groupIcon.image != null)
            {
                GUILayout.Label(groupIcon.image, GUILayout.Width(16), GUILayout.Height(16));
            }

            SetField(group, "_groupName",
                EditorGUILayout.TextField(group.NodeName, EditorStyles.boldLabel, GUILayout.MinWidth(120)));
            SetField(group, "_playMode",
                EditorGUILayout.EnumPopup(group.PlayMode, GUILayout.Width(90)));
            EditorGUILayout.LabelField("Delay", GUILayout.Width(38));
            SetField(group, "_delay",
                Mathf.Max(0f, EditorGUILayout.FloatField(group.Delay, GUILayout.Width(44))));

            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField($"{group.TotalDuration:F2}s", EditorStyles.miniLabel, GUILayout.Width(36));

            bool show = _timelineToggle[id];
            bool newShow = GUILayout.Toggle(show, "⏱", EditorStyles.miniButton, GUILayout.Width(26));
            if (newShow != show) _timelineToggle[id] = newShow;

            if (GUILayout.Button("✕", GUILayout.Width(22)))
            {
                onRemove?.Invoke();
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                return;
            }
            EditorGUILayout.EndHorizontal();

            if (_timelineToggle[id])
            {
                EditorGUILayout.Space(4);
                DrawGroupTimeline(group);
                EditorGUILayout.Space(4);
            }

            var onCompleteProp = groupProp.FindPropertyRelative("_onComplete");
            if (onCompleteProp != null)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.PropertyField(onCompleteProp);
            }

            var childrenProp = groupProp.FindPropertyRelative("_children");
            EditorGUILayout.Space(4);
            DrawChildren(group, childrenProp, 0); 
            DrawAddButtons(group, 0); 
            EditorGUILayout.EndVertical();
        }

        private void DrawChildren(TweenGroup group, SerializedProperty childrenProp, int depth)
        {
            var controller = (MaterialPropertyController)target;
            var children = group.Children;
            for (int i = 0; i < children.Count; i++)
            {
                int ci = i;
                if (ci >= childrenProp.arraySize) break;
                var childProp = childrenProp.GetArrayElementAtIndex(ci);

                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.BeginVertical();
                if (children[i] is TweenGroup g)    
                    DrawNestedGroup(g, childProp, depth + 1, () => { group.RemoveAt(ci); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); });
                else if (children[i] is FloatTweenData f) 
                    DrawLeaf("Float", f, childProp, depth + 1, () => { group.RemoveAt(ci); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); });
                else if (children[i] is ColorTweenData c) 
                    DrawLeaf("Color", c, childProp, depth + 1, () => { group.RemoveAt(ci); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); });
                else if (children[i] is VectorTweenData v) 
                    DrawLeaf("Vector", v, childProp, depth + 1, () => { group.RemoveAt(ci); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); });
                else if (children[i] is TweenEventNode ev) 
                    DrawLeaf("Event", ev, childProp, depth + 1, () => { group.RemoveAt(ci); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); });
                EditorGUILayout.EndVertical();

                EditorGUILayout.BeginVertical(GUILayout.Width(22));
                GUILayout.Space(8);
                
                EditorGUI.BeginDisabledGroup(ci == 0);
                if (GUILayout.Button("▲", GUILayout.Width(20), GUILayout.Height(18)))
                {
                    SwapChildren(group, ci, ci - 1);
                }
                EditorGUI.EndDisabledGroup();

                GUILayout.Space(2);

                EditorGUI.BeginDisabledGroup(ci == children.Count - 1);
                if (GUILayout.Button("▼", GUILayout.Width(20), GUILayout.Height(18)))
                {
                    SwapChildren(group, ci, ci + 1);
                }
                EditorGUI.EndDisabledGroup();

                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space(2);
            }
        }

        private void SwapChildren(TweenGroup group, int indexA, int indexB)
        {
            var controller = (MaterialPropertyController)target;
            var f = typeof(TweenGroup).GetField("_children", BF);
            if (f == null) return;

            var list = (List<ITweenNode>)f.GetValue(group);
            if (list == null || indexA < 0 || indexA >= list.Count || indexB < 0 || indexB >= list.Count) return;

            var temp = list[indexA];
            list[indexA] = list[indexB];
            list[indexB] = temp;

            controller.MarkCacheDirty();
            EditorUtility.SetDirty(target);
        }

        private void DrawNestedGroup(TweenGroup group, SerializedProperty groupProp, int depth, Action onRemove)
        {
            float indent = depth * 12f;
            var style = new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(6, 6, 4, 4) };
            EditorGUILayout.BeginVertical(style);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(indent);

            var groupIcon = EditorGUIUtility.IconContent("d_Folder Icon");
            if (groupIcon != null && groupIcon.image != null)
            {
                GUILayout.Label(groupIcon.image, GUILayout.Width(16), GUILayout.Height(16));
            }

            EditorGUILayout.LabelField("[Group]", GUILayout.Width(52));
            SetField(group, "_groupName", EditorGUILayout.TextField(group.NodeName, GUILayout.MinWidth(80)));
            SetField(group, "_playMode",  EditorGUILayout.EnumPopup(group.PlayMode, GUILayout.Width(90)));
            EditorGUILayout.LabelField("Delay", GUILayout.Width(38));
            SetField(group, "_delay", Mathf.Max(0f, EditorGUILayout.FloatField(group.Delay, GUILayout.Width(44))));
            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField($"{group.TotalDuration:F2}s", EditorStyles.miniLabel, GUILayout.Width(40));
            if (GUILayout.Button("✕", GUILayout.Width(22))) { onRemove?.Invoke(); EditorGUILayout.EndHorizontal(); EditorGUILayout.EndVertical(); return; }
            EditorGUILayout.EndHorizontal();

            var childrenProp = groupProp.FindPropertyRelative("_children");
            EditorGUILayout.Space(2);
            DrawChildren(group, childrenProp, depth);
            DrawAddButtons(group, depth);
            EditorGUILayout.EndVertical();
        }

        private void DrawLeaf(string typeLabel, object node, SerializedProperty nodeProp, int depth, Action onRemove)
        {
            float indent = depth * 12f;
            var type = node.GetType();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(indent);
            Color badgeColor;
            GUIContent iconContent = null;
            if (typeLabel == "Float")
            {
                badgeColor = new Color(0.4f, 0.75f, 1f);
                iconContent = EditorGUIUtility.IconContent("d_Settings");
            }
            else if (typeLabel == "Color")
            {
                badgeColor = new Color(1f, 0.65f, 0.3f);
                iconContent = EditorGUIUtility.IconContent("d_Material Icon");
            }
            else if (typeLabel == "Vector")
            {
                badgeColor = ColorVectorBar;
                iconContent = EditorGUIUtility.IconContent("d_Transform Icon");
            }
            else
            {
                badgeColor = ColorEventBar;
                iconContent = EditorGUIUtility.IconContent("d_EventTrigger Icon");
            }

            if (iconContent != null && iconContent.image != null)
            {
                GUILayout.Label(iconContent.image, GUILayout.Width(16), GUILayout.Height(16));
            }

            var badge = new GUIStyle(EditorStyles.miniLabel) { fontStyle = FontStyle.Bold, normal = { textColor = badgeColor } };
            EditorGUILayout.LabelField($"[{typeLabel}]", badge, GUILayout.Width(52));
            
            string nodeName = (node is ITweenNode tNode) ? tNode.NodeName : "";
            SetField(node, "_nodeName", EditorGUILayout.TextField(nodeName, GUILayout.MinWidth(80)));
            GUILayout.FlexibleSpace();
            
            float d = 0f;
            float dur = 0f;
            if (node is FloatTweenData fData)
            {
                d = fData.Delay;
                dur = fData.Duration;
            }
            else if (node is ColorTweenData cData)
            {
                d = cData.Delay;
                dur = cData.Duration;
            }
            else if (node is VectorTweenData vData)
            {
                d = vData.Delay;
                dur = vData.Duration;
            }
            else if (node is TweenEventNode evNode)
            {
                d = evNode.Delay;
                dur = 0f;
            }
            
            EditorGUILayout.LabelField($"d:{d:F2}  t:{dur:F2}s", EditorStyles.miniLabel, GUILayout.Width(100));
            if (GUILayout.Button("✕", GUILayout.Width(22))) { onRemove?.Invoke(); EditorGUILayout.EndHorizontal(); EditorGUILayout.EndVertical(); return; }
            EditorGUILayout.EndHorizontal();

            if (node is TweenEventNode)
            {
                DrawFloatField(node, "_delay", "Delay", type);
                var triggerProp = nodeProp.FindPropertyRelative("_onTrigger");
                if (triggerProp != null)
                {
                    EditorGUILayout.PropertyField(triggerProp);
                }
            }
            else
            {
                DrawShaderPropertyDropdown(node, "Property", typeLabel, type);
                DrawFloatField (node, "_delay",         "Delay",    type);
                
                if (typeLabel == "Float")
                {
                    DrawFloatField(node, "_startValue", "Start", type);
                    DrawFloatField(node, "_endValue", "End", type);
                }
                else if (typeLabel == "Color")
                {
                    DrawColorField(node, "_startValue", "Start", type);
                    DrawColorField(node, "_endValue", "End", type);
                }
                else if (typeLabel == "Vector")
                {
                    DrawVector4Field(node, "_startValue", "Start", type);
                    DrawVector4Field(node, "_endValue", "End", type);
                }

                DrawFloatField(node, "_duration", "Duration", type);

                DrawBoolField(node, "_useUnscaledTime", "Use Unscaled Time", type);
                DrawBoolField(node, "_usePresetCurve", "Use Preset Curve", type);
                if (GetField<bool>(node, "_usePresetCurve"))
                {
                    DrawEnumField(node, "_easeType", "Ease Type", type);
                }
                else
                {
                    DrawCurveField(node, "_curve", "Curve", type);
                }

                DrawEnumField(node, "_loopType", "Loop Type", type);
                if (GetField<LoopType>(node, "_loopType") != LoopType.None)
                {
                    DrawIntField(node, "_loops", "Loops (-1 infinite)", type);
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawAddButtons(TweenGroup group, int depth)
        {
            var controller = (MaterialPropertyController)target;
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space((depth + 1) * 12f);
            if (GUILayout.Button("+ Float", GUILayout.Height(20))) { group.AddFloat(); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("+ Color", GUILayout.Height(20))) { group.AddColor(); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("+ Vector", GUILayout.Height(20))) { group.AddVector(); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("+ Event", GUILayout.Height(20))) { group.AddEvent(); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("+ Group", GUILayout.Height(20))) { group.AddGroup(); controller.MarkCacheDirty(); EditorUtility.SetDirty(target); }
            EditorGUILayout.EndHorizontal();
        }

        private struct TimelineRow
        {
            public string Label;
            public float  DelayStart;
            public float  ActiveStart;
            public float  Duration;
            public Color  BarColor;
            public int    Indent;
            public ITweenNode Child;
        }

        private float GetSingleCycleDuration(ITweenNode child)
        {
            if (child is FloatTweenData f) return f.Duration;
            if (child is ColorTweenData c) return c.Duration;
            if (child is VectorTweenData v) return v.Duration;
            if (child is TweenGroup g)
            {
                float sum = 0f;
                float max = 0f;
                foreach (var childNode in g.Children)
                {
                    float d = childNode.Delay + GetSingleCycleDuration(childNode);
                    sum += d;
                    max = Mathf.Max(max, d);
                }
                return g.PlayMode == PlayMode.Sequence ? sum : max;
            }
            return 0f;
        }

        private void DrawGroupTimeline(TweenGroup group)
        {
            float total = group.TotalDuration;
            bool isInfinite = float.IsInfinity(total);
            float visualTotal = total;
            if (isInfinite)
            {
                visualTotal = group.Delay + GetSingleCycleDuration(group);
                if (float.IsInfinity(visualTotal) || visualTotal <= 0f)
                {
                    visualTotal = 10f; 
                }
            }

            if (visualTotal <= 0f) { EditorGUILayout.HelpBox("Duration is 0.", MessageType.None); return; }

            if (isInfinite)
            {
                EditorGUILayout.HelpBox("Timeline shows the first cycle iteration for infinite loop animations.", MessageType.Info);
            }

            var rows = new List<TimelineRow>();
            CollectRows(group, 0f, rows);

            float totalH = TimelinePadding * 2 + 16f + rows.Count * (TimelineHeight + 2f);
            Rect rect = EditorGUILayout.GetControlRect(false, totalH);

            EditorGUI.DrawRect(rect, ColorBackground);

            float labelW  = 110f;
            float barX    = rect.x + labelW;
            float barW    = rect.width - labelW - 4f;

            float rulerY = rect.y + TimelinePadding;
            EditorGUI.DrawRect(new Rect(barX, rulerY + 13f, barW, 1f), ColorRuler);
            for (int i = 0; i <= 5; i++)
            {
                float t = i / 5f;
                float rx = barX + t * barW;
                EditorGUI.DrawRect(new Rect(rx, rulerY + 9f, 1f, 5f), ColorRuler);
                var ts = new GUIStyle(EditorStyles.miniLabel) { fontSize = 9, alignment = TextAnchor.UpperCenter, normal = { textColor = Color.gray } };
                GUI.Label(new Rect(rx - 16f, rulerY, 32f, 12f), $"{t * visualTotal:F2}s", ts);
            }

            float rowY = rulerY + 16f + TimelinePadding;
            var labelStyle = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = Color.white } };

            int timelineDragId = GUIUtility.GetControlID(FocusType.Passive);
            Event evt = Event.current;

            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r];

                GUI.Label(new Rect(rect.x + row.Indent * 8f, rowY, labelW - row.Indent * 8f, TimelineHeight), row.Label, labelStyle);

                float dx = barX + (row.DelayStart / visualTotal) * barW;
                float dw = ((row.ActiveStart - row.DelayStart) / visualTotal) * barW;

                float ax = barX + (row.ActiveStart / visualTotal) * barW;
                float aw = (row.Duration / visualTotal) * barW;

                Rect delayBarRect = new Rect(dx, rowY + 2f, Mathf.Max(dw, 1f), TimelineHeight - 4f);
                Rect activeBarRect = new Rect(ax, rowY + 2f, Mathf.Max(aw, 2f), TimelineHeight - 4f);
                Rect totalBarRect = new Rect(barX, rowY, barW, TimelineHeight);

                if (row.ActiveStart > row.DelayStart)
                {
                    EditorGUI.DrawRect(delayBarRect, ColorDelayBar);
                }

                EditorGUI.DrawRect(activeBarRect, row.BarColor);

                if (totalBarRect.Contains(evt.mousePosition))
                {
                    EditorGUI.DrawRect(totalBarRect, new Color(1f, 1f, 1f, 0.05f));
                    if (evt.type == EventType.MouseDown && evt.button == 0)
                    {
                        GUIUtility.hotControl = timelineDragId;
                        _activeDragIndex = r;
                        _dragStartMouseX = evt.mousePosition.x;
                        _dragStartDelay = row.Child.Delay;
                        evt.Use();
                    }
                }

                rowY += TimelineHeight + 2f;
            }

            if (GUIUtility.hotControl == timelineDragId && _activeDragIndex >= 0 && _activeDragIndex < rows.Count)
            {
                var row = rows[_activeDragIndex];

                if (evt.type == EventType.MouseDrag)
                {
                    float deltaX = evt.mousePosition.x - _dragStartMouseX;
                    float deltaSeconds = (deltaX / barW) * visualTotal;
                    float newDelay = Mathf.Max(0f, _dragStartDelay + deltaSeconds);

                    var delayField = row.Child.GetType().GetField("_delay", BF);
                    if (delayField != null)
                    {
                        delayField.SetValue(row.Child, newDelay);
                        ((MaterialPropertyController)target).MarkCacheDirty();
                        EditorUtility.SetDirty(target);
                    }
                    evt.Use();
                    Repaint();
                }
                else if (evt.type == EventType.MouseUp)
                {
                    GUIUtility.hotControl = 0;
                    _activeDragIndex = -1;
                    evt.Use();
                    Repaint();
                }
            }
        }

        private void CollectRows(TweenGroup group, float offset, List<TimelineRow> rows)
        {
            var playMode = group.PlayMode;
            float cursor = offset + group.Delay;

            foreach (var child in group.Children)
            {
                float childDelay = child.Delay;
                float childTotal = child.TotalDuration;
                if (float.IsInfinity(childTotal))
                {
                    childTotal = childDelay + GetSingleCycleDuration(child);
                }
                
                float activeDur  = childTotal - childDelay;

                Color barColor = child is FloatTweenData ? ColorFloatBar
                               : child is ColorTweenData ? ColorColorBar
                               : child is VectorTweenData ? ColorVectorBar
                               : child is TweenEventNode ? ColorEventBar
                               : ColorGroupBar;

                string label = child.NodeName;

                rows.Add(new TimelineRow
                {
                    Label       = Truncate(label),
                    DelayStart  = cursor,
                    ActiveStart = cursor + childDelay,
                    Duration    = activeDur,
                    BarColor    = barColor,
                    Indent      = 1,
                    Child       = child
                });

                if (child is TweenGroup childGroup)
                    CollectRows(childGroup, cursor + childDelay, rows);

                if (playMode == PlayMode.Sequence)
                    cursor += childTotal;
            }
        }

        private static string Truncate(string s) =>
            s != null && s.Length > 13 ? s[..13] + "…" : s ?? "—";

        private string[] GetShaderProperties(ShaderPropertyType filterType)
        {
            var controller = (MaterialPropertyController)target;
            Shader shader = null;

            var renderer = controller.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                shader = renderer.sharedMaterial.shader;
            }
            else
            {
                var graphic = controller.GetComponent<UnityEngine.UI.Graphic>();
                if (graphic != null && graphic.material != null)
                {
                    shader = graphic.material.shader;
                }
            }

            if (shader == null) return Array.Empty<string>();

            var list = new List<string> { "Custom..." };
            int count = ShaderUtil.GetPropertyCount(shader);
            for (int i = 0; i < count; i++)
            {
                var propName = ShaderUtil.GetPropertyName(shader, i);
                var propType = ShaderUtil.GetPropertyType(shader, i);

                bool match = false;
                if (filterType == ShaderPropertyType.Float)
                {
                    match = (propType == ShaderUtil.ShaderPropertyType.Float || propType == ShaderUtil.ShaderPropertyType.Range);
                }
                else if (filterType == ShaderPropertyType.Color)
                {
                    match = (propType == ShaderUtil.ShaderPropertyType.Color);
                }
                else if (filterType == ShaderPropertyType.Vector)
                {
                    match = (propType == ShaderUtil.ShaderPropertyType.Vector || propType == ShaderUtil.ShaderPropertyType.TexEnv);
                }

                if (match) list.Add(propName);
            }

            return list.ToArray();
        }

        private void DrawShaderPropertyDropdown(object node, string label, string typeLabel, Type type)
        {
            var f = type.GetField("_propertyName", BF);
            if (f == null) return;

            string currentVal = (string)f.GetValue(node);

            ShaderPropertyType filter = ShaderPropertyType.Float;
            if (typeLabel == "Color") filter = ShaderPropertyType.Color;
            else if (typeLabel == "Vector") filter = ShaderPropertyType.Vector;

            var properties = GetShaderProperties(filter);

            int selectedIndex = 0; 
            if (properties.Length > 0 && !string.IsNullOrEmpty(currentVal))
            {
                for (int i = 1; i < properties.Length; i++)
                {
                    if (properties[i] == currentVal)
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }

            EditorGUILayout.BeginHorizontal();
            
            int nextIndex = EditorGUILayout.Popup(label, selectedIndex, properties);
            if (nextIndex > 0)
            {
                string nextVal = properties[nextIndex];
                if (nextVal != currentVal)
                {
                    f.SetValue(node, nextVal);
                    ((MaterialPropertyController)target).MarkCacheDirty();
                    EditorUtility.SetDirty(target);
                }
            }
            else
            {
                string nextVal = EditorGUILayout.TextField(currentVal);
                if (nextVal != currentVal)
                {
                    f.SetValue(node, nextVal);
                    ((MaterialPropertyController)target).MarkCacheDirty();
                    EditorUtility.SetDirty(target);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private enum ShaderPropertyType
        {
            Float,
            Color,
            Vector
        }

        private T GetField<T>(object obj, string name)
        {
            var f = obj.GetType().GetField(name, BF);
            return f != null ? (T)f.GetValue(obj) : default;
        }

        private void SetField<T>(object obj, string name, T value)
        {
            var f = obj.GetType().GetField(name, BF);
            if (f == null) return;
            if (!EqualityComparer<T>.Default.Equals((T)f.GetValue(obj), value))
            { 
                f.SetValue(obj, value); 
                ((MaterialPropertyController)target).MarkCacheDirty();
                EditorUtility.SetDirty(target); 
            }
        }

        private void DrawStringField(object o, string fn, string lbl, Type t) {
            var f = t.GetField(fn, BF); if (f == null) return;
            string v = (string)f.GetValue(o), n = EditorGUILayout.TextField(lbl, v);
            if (n != v) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
        }
        private void DrawFloatField(object o, string fn, string lbl, Type t) {
            var f = t.GetField(fn, BF); if (f == null) return;
            float v = (float)f.GetValue(o), n = EditorGUILayout.FloatField(lbl, v);
            if (n != v) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
        }
        private void DrawBoolField(object o, string fn, string lbl, Type t) {
            var f = t.GetField(fn, BF); if (f == null) return;
            bool v = (bool)f.GetValue(o), n = EditorGUILayout.Toggle(lbl, v);
            if (n != v) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
        }
        private void DrawIntField(object o, string fn, string lbl, Type t) {
            var f = t.GetField(fn, BF); if (f == null) return;
            int v = (int)f.GetValue(o), n = EditorGUILayout.IntField(lbl, v);
            if (n != v) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
        }
        private void DrawEnumField(object o, string fn, string lbl, Type t) {
            var f = t.GetField(fn, BF); if (f == null) return;
            Enum v = (Enum)f.GetValue(o), n = EditorGUILayout.EnumPopup(lbl, v);
            if (!Equals(n, v)) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
        }
        private void DrawColorField(object o, string fn, string lbl, Type t) {
            var f = t.GetField(fn, BF); if (f == null) return;
            Color v = (Color)f.GetValue(o), n = EditorGUILayout.ColorField(lbl, v);
            if (n != v) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
        }
        private void DrawVector4Field(object o, string fn, string lbl, Type t) {
            var f = t.GetField(fn, BF); if (f == null) return;
            Vector4 v = (Vector4)f.GetValue(o), n = EditorGUILayout.Vector4Field(lbl, v);
            if (n != v) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
        }
        private void DrawCurveField(object o, string fn, string lbl, Type t) 
        {
            var f = t.GetField(fn, BF); if (f == null) return;
            var v = (AnimationCurve)f.GetValue(o);
    
            var n = EditorGUILayout.CurveField(lbl, v);
            if (n != v) { f.SetValue(o, n); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(EditorGUIUtility.labelWidth + 2f); 
    
            if (GUILayout.Button("Lin", EditorStyles.miniButtonLeft)) { f.SetValue(o, CurvePresets.Linear()); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("In", EditorStyles.miniButtonMid)) { f.SetValue(o, CurvePresets.EaseIn()); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("Out", EditorStyles.miniButtonMid)) { f.SetValue(o, CurvePresets.EaseOut()); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("InOut", EditorStyles.miniButtonMid)) { f.SetValue(o, CurvePresets.EaseInOut()); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("Bounce", EditorStyles.miniButtonMid)) { f.SetValue(o, CurvePresets.Bounce()); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("Spring", EditorStyles.miniButtonMid)) { f.SetValue(o, CurvePresets.Spring()); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
            if (GUILayout.Button("Flash", EditorStyles.miniButtonRight)) { f.SetValue(o, CurvePresets.Flash()); ((MaterialPropertyController)target).MarkCacheDirty(); EditorUtility.SetDirty(target); }
    
            EditorGUILayout.EndHorizontal();
        }
    }
}
