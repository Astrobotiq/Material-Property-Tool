using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using MaterialTool.Runtime;
using MaterialTool.Runtime.Core;
using MaterialTool.Runtime.Models;
using MaterialTool.Runtime.Tweens;
using PlayMode = MaterialTool.Runtime.Core.PlayMode;

namespace MaterialTool.Editor
{
    /// <summary>
    /// MaterialToolDemoSetup is a utility class exposed in the Unity Editor menu.
    /// It provides automatic scene setup to demonstrate the capabilities of the Material Property Tweener system.
    /// 
    /// Key Capabilities:
    /// - One-Click Scene Construction: Accessible via "Tools/Material Tool/Create Demo Scene".
    /// - Automated Asset Handling: Creates or loads the demo material and verifies the custom test shader.
    /// - Component Generation: Creates 4 primitives, attaches MaterialPropertyController scripts,
    ///   and uses reflection to programmatically build Float, Color, Vector, and Event animation structures.
    /// - Event Binding: Binds persistent UnityEvents from the custom EventTrigger node to the DemoEventHandler component.
    /// - Context Focus: Adjusts camera angles, sets up lighting, and frames the scene layout in the Scene view automatically.
    /// </summary>
    public static class MaterialToolDemoSetup
    {
        private const string MaterialPath = "Assets/MaterialPropertyDemoMaterial.mat";

        [MenuItem("Tools/Material Tool/Create Demo Scene")]
        public static void CreateDemoScene()
        {
            var oldRoot = GameObject.Find("[Material Tool Demo]");
            if (oldRoot != null)
            {
                Undo.DestroyObjectImmediate(oldRoot);
            }

            var root = new GameObject("[Material Tool Demo]");
            Undo.RegisterCreatedObjectUndo(root, "Create Demo Scene");

            var shader = Shader.Find("Custom/MaterialPropertyTestShader");
            if (shader == null)
            {
                EditorUtility.DisplayDialog("Error", "Custom/MaterialPropertyTestShader shader could not be found! Please make sure it is compiled and present in your project.", "OK");
                return;
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                mat.SetColor("_Color", Color.white);
                mat.SetColor("_GlowColor", new Color(0f, 1f, 0f, 1f)); 
                mat.SetFloat("_GlowIntensity", 1f);
                mat.SetFloat("_WaveFrequency", 1.5f);
                AssetDatabase.CreateAsset(mat, MaterialPath);
                AssetDatabase.SaveAssets();
            }

            var existingLight = GameObject.FindObjectOfType<Light>();
            if (existingLight == null)
            {
                var lightGo = new GameObject("Demo Directional Light");
                lightGo.transform.parent = root.transform;
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            var cam = Camera.main;
            if (cam != null)
            {
                Undo.RecordObject(cam.transform, "Position Camera");
                cam.transform.position = new Vector3(0f, 1.5f, -8f);
                cam.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
            }

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "1. Glow Pulse (Sphere)";
            sphere.transform.parent = root.transform;
            sphere.transform.position = new Vector3(-4.5f, 0f, 0f);
            sphere.GetComponent<Renderer>().sharedMaterial = mat;

            var ctrlPulse = sphere.AddComponent<MaterialPropertyController>();
            SetupPulseController(ctrlPulse);

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "2. Color Morph (Cube)";
            cube.transform.parent = root.transform;
            cube.transform.position = new Vector3(-1.5f, 0f, 0f);
            cube.GetComponent<Renderer>().sharedMaterial = mat;

            var ctrlColor = cube.AddComponent<MaterialPropertyController>();
            SetupColorController(ctrlColor);

            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = "3. Vector Wave (Cylinder)";
            cylinder.transform.parent = root.transform;
            cylinder.transform.position = new Vector3(1.5f, 0f, 0f);
            cylinder.GetComponent<Renderer>().sharedMaterial = mat;

            var ctrlVector = cylinder.AddComponent<MaterialPropertyController>();
            SetupVectorController(ctrlVector);

            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "4. Timeline Events (Capsule)";
            capsule.transform.parent = root.transform;
            capsule.transform.position = new Vector3(4.5f, 0f, 0f);
            capsule.GetComponent<Renderer>().sharedMaterial = mat;

            var ctrlEvent = capsule.AddComponent<MaterialPropertyController>();
            var eventHandler = capsule.AddComponent<DemoEventHandler>();
            SetupEventController(ctrlEvent, eventHandler);

            Selection.activeGameObject = root;
            SceneView.FrameLastActiveSceneView();

            EditorUtility.DisplayDialog("Success", "Material Property Tweener Demo Scene has been setup successfully!\n\nCheck the objects in the Hierarchy and play the Scene to see it in action.", "Awesome");
        }

        private static void SetupPulseController(MaterialPropertyController ctrl)
        {
            var groups = ctrl.EditorGroups;
            groups.Clear();

            var pulseGroup = new TweenGroup();
            SetField(pulseGroup, "_groupName", "Pulse Glow");
            SetField(pulseGroup, "_playMode", PlayMode.Parallel);

            var floatTween = new FloatTweenData();
            SetField(floatTween, "_nodeName", "Pulse Float Tween");
            SetField(floatTween, "_propertyName", "_GlowIntensity");
            SetField(floatTween, "_startValue", 0.2f);
            SetField(floatTween, "_endValue", 4.0f);
            SetField(floatTween, "_duration", 1.5f);
            SetField(floatTween, "_loopType", LoopType.PingPong);
            SetField(floatTween, "_loops", -1);
            SetField(floatTween, "_usePresetCurve", true);
            SetField(floatTween, "_easeType", EaseType.QuadInOut);

            pulseGroup.AddNodeDirectly(floatTween);
            groups.Add(pulseGroup);
            ctrl.MarkCacheDirty();
            EditorUtility.SetDirty(ctrl);
        }

        private static void SetupColorController(MaterialPropertyController ctrl)
        {
            var groups = ctrl.EditorGroups;
            groups.Clear();

            var colorGroup = new TweenGroup();
            SetField(colorGroup, "_groupName", "Color Morph");
            SetField(colorGroup, "_playMode", PlayMode.Parallel); 

            var baseColorTween = new ColorTweenData();
            SetField(baseColorTween, "_nodeName", "Morph Base Color");
            SetField(baseColorTween, "_propertyName", "_Color");
            SetField(baseColorTween, "_startValue", Color.white);
            SetField(baseColorTween, "_endValue", new Color(0.2f, 0.5f, 1f, 1f));
            SetField(baseColorTween, "_duration", 2.0f);
            SetField(baseColorTween, "_delay", 0.0f);
            SetField(baseColorTween, "_usePresetCurve", true);
            SetField(baseColorTween, "_easeType", EaseType.SineInOut);
            SetField(baseColorTween, "_loopType", LoopType.PingPong);
            SetField(baseColorTween, "_loops", -1);

            var glowColorTween = new ColorTweenData();
            SetField(glowColorTween, "_nodeName", "Morph Glow Color");
            SetField(glowColorTween, "_propertyName", "_GlowColor");
            SetField(glowColorTween, "_startValue", Color.green);
            SetField(glowColorTween, "_endValue", Color.red);
            SetField(glowColorTween, "_duration", 2.0f);
            SetField(glowColorTween, "_delay", 2.0f); 
            SetField(glowColorTween, "_usePresetCurve", true);
            SetField(glowColorTween, "_easeType", EaseType.CubicInOut);
            SetField(glowColorTween, "_loopType", LoopType.PingPong);
            SetField(glowColorTween, "_loops", -1);

            colorGroup.AddNodeDirectly(baseColorTween);
            colorGroup.AddNodeDirectly(glowColorTween);

            groups.Add(colorGroup);
            ctrl.MarkCacheDirty();
            EditorUtility.SetDirty(ctrl);
        }

        private static void SetupVectorController(MaterialPropertyController ctrl)
        {
            var groups = ctrl.EditorGroups;
            groups.Clear();

            var vectorGroup = new TweenGroup();
            SetField(vectorGroup, "_groupName", "Vector Wave");
            SetField(vectorGroup, "_playMode", PlayMode.Parallel);

            var vecTween = new VectorTweenData();
            SetField(vecTween, "_nodeName", "Animate Wave Offset");
            SetField(vecTween, "_propertyName", "_WaveOffset");
            SetField(vecTween, "_startValue", Vector4.zero);
            SetField(vecTween, "_endValue", new Vector4(6.283f, 0f, 0f, 0f)); 
            SetField(vecTween, "_duration", 2.0f);
            SetField(vecTween, "_loopType", LoopType.Restart);
            SetField(vecTween, "_loops", -1);
            SetField(vecTween, "_usePresetCurve", true);
            SetField(vecTween, "_easeType", EaseType.Linear);

            var freqTween = new FloatTweenData();
            SetField(freqTween, "_nodeName", "Animate Frequency");
            SetField(freqTween, "_propertyName", "_WaveFrequency");
            SetField(freqTween, "_startValue", 1.0f);
            SetField(freqTween, "_endValue", 4.0f);
            SetField(freqTween, "_duration", 2.0f);
            SetField(freqTween, "_loopType", LoopType.PingPong);
            SetField(freqTween, "_loops", -1);
            SetField(freqTween, "_usePresetCurve", true);
            SetField(freqTween, "_easeType", EaseType.QuadInOut);

            vectorGroup.AddNodeDirectly(vecTween);
            vectorGroup.AddNodeDirectly(freqTween);
            groups.Add(vectorGroup);
            ctrl.MarkCacheDirty();
            EditorUtility.SetDirty(ctrl);
        }

        private static void SetupEventController(MaterialPropertyController ctrl, DemoEventHandler handler)
        {
            var groups = ctrl.EditorGroups;
            groups.Clear();

            var seqGroup = new TweenGroup();
            SetField(seqGroup, "_groupName", "Sequence & Events");
            SetField(seqGroup, "_playMode", PlayMode.Sequence);

            var flashTween = new FloatTweenData();
            SetField(flashTween, "_nodeName", "Glow Flash");
            SetField(flashTween, "_propertyName", "_GlowIntensity");
            SetField(flashTween, "_startValue", 1.0f);
            SetField(flashTween, "_endValue", 5.0f);
            SetField(flashTween, "_duration", 0.5f);
            SetField(flashTween, "_usePresetCurve", true);
            SetField(flashTween, "_easeType", EaseType.ExpoOut);

            var evNode = new TweenEventNode();
            SetField(evNode, "_nodeName", "Trigger Jump Event");
            SetField(evNode, "_delay", 0.0f);

            var eventField = typeof(TweenEventNode).GetField("_onTrigger", BindingFlags.NonPublic | BindingFlags.Instance);
            if (eventField != null)
            {
                var unityEvent = (UnityEngine.Events.UnityEvent)eventField.GetValue(evNode);
                if (unityEvent == null)
                {
                    unityEvent = new UnityEngine.Events.UnityEvent();
                    eventField.SetValue(evNode, unityEvent);
                }
                UnityEventTools.AddPersistentListener(unityEvent, handler.Jump);
            }

            var fadeTween = new FloatTweenData();
            SetField(fadeTween, "_nodeName", "Glow Fade");
            SetField(fadeTween, "_propertyName", "_GlowIntensity");
            SetField(fadeTween, "_startValue", 5.0f);
            SetField(fadeTween, "_endValue", 1.0f);
            SetField(fadeTween, "_duration", 1.2f);
            SetField(fadeTween, "_delay", 0.1f);
            SetField(fadeTween, "_usePresetCurve", true);
            SetField(fadeTween, "_easeType", EaseType.SineInOut);

            seqGroup.AddNodeDirectly(flashTween);
            seqGroup.AddNodeDirectly(evNode);
            seqGroup.AddNodeDirectly(fadeTween);

            groups.Add(seqGroup);
            ctrl.MarkCacheDirty();
            EditorUtility.SetDirty(ctrl);
        }

        private static void SetField(object obj, string name, object value)
        {
            var f = obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null)
            {
                f.SetValue(obj, value);
            }
        }

        private static void AddNodeDirectly(this TweenGroup group, ITweenNode node)
        {
            var listField = typeof(TweenGroup).GetField("_children", BindingFlags.NonPublic | BindingFlags.Instance);
            if (listField != null)
            {
                var list = (List<ITweenNode>)listField.GetValue(group);
                if (list != null)
                {
                    list.Add(node);
                }
            }
        }
    }
}
