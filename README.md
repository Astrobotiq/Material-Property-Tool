# Material Property Tweener for Unity

A high-performance, designer-friendly material animation tool for Unity. It allows you to animate shader variables on individual objects directly from the inspector without creating a material copy for each object.

---

## Why Use Material Property Tweener?

In Unity, dynamically animating material properties at runtime is usually problematic:
* **The `renderer.material` Way (Bad):** Modifying a property instantiates a cloned material copy unique to that GameObject. This adds memory overhead, stops those objects from sharing a GPU instancing batch, and leaks memory if material instances are not cleaned up.
* **The `renderer.sharedMaterial` Way (Limited):** Modifying properties changes the material file globally, causing all objects using that material to change simultaneously (preventing individual animations).
* **The Material Property Tweener Way (Optimal):** It writes property changes through a **`MaterialPropertyBlock`**. All GameObjects share a single material asset, so there are no clones to manage, and each object can still run its own animation.

> **Batching note:** According to the [Unity manual](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/in-urp/reduce-draw-calls-urp/srpbatcher/srpbatcher-incompatible), adding a `MaterialPropertyBlock` makes a renderer incompatible with the SRP Batcher. In URP, profile scenes that animate many objects with this tool to confirm the trade-off suits them.

---

## Technical Architecture

The package is built around structural design patterns and modern C# asynchronous workflows:

```mermaid
classDiagram
    class ITweenNode {
        <<interface>>
        +string NodeName
        +float Delay
        +float TotalDuration
        +PlayAsync(controller, token) UniTask
    }
    class TweenGroup {
        -List~ITweenNode~ _children
        -PlayMode _playMode
        +PlayAsync() UniTask
    }
    class FloatTweenData {
        -string _propertyName
        -float _startValue
        -float _endValue
        -float _duration
        +PlayAsync() UniTask
    }
    class ColorTweenData {
        -Color _startValue
        -Color _endValue
        +PlayAsync() UniTask
    }
    class VectorTweenData {
        -Vector4 _startValue
        -Vector4 _endValue
        +PlayAsync() UniTask
    }
    class TweenEventNode {
        -UnityEvent _onTrigger
        +PlayAsync() UniTask
    }

    ITweenNode <|.. TweenGroup
    ITweenNode <|.. FloatTweenData
    ITweenNode <|.. ColorTweenData
    ITweenNode <|.. VectorTweenData
    ITweenNode <|.. TweenEventNode
    TweenGroup *-- ITweenNode : Composite Pattern
```

### Key Technical Patterns
1. **Composite Design Pattern:** The entire animation tree implements `ITweenNode`. This allows nesting multiple `TweenGroup` instances (Composite) and leaf tweens (`FloatTweenData`, `ColorTweenData`, `VectorTweenData`, `TweenEventNode`) to create complex parallel or sequential animation tracks.
2. **UniTask Asynchronous Engine:** Uses the lightweight **UniTask** library to drive animations asynchronously. This avoids the garbage collection overhead of standard Unity Coroutines. All active tasks are bound to a `CancellationToken` and cancelled instantly when the GameObject is destroyed or the tween is stopped.
3. **Dirty-Queue Batching:** Leaf nodes do not call the native `SetPropertyBlock` directly. Instead, they write modifications into a shared `MaterialPropertyBlock` buffer and flag the controller as dirty. The controller applies the updates to the renderer **exactly once per frame** during `LateUpdate`, reducing native code boundary crossings.
4. **Reflection-Free Runtime:** Properties are accessed directly via fast `internal` properties using `[assembly: InternalsVisibleTo("MaterialTool.Editor")]`. There is zero reflection overhead in the runtime animation loops.

---

## Features

* **Visual Timelines in Inspector:** Adjust animation delays interactively using drag-and-drop bars inside the custom inspector. The timeline works for infinite loops too by visualizing the first cycle duration.
* **Smart Shader Property Dropdowns:** Scans the active material's shader and filters properties automatically by type (Float, Color, Vector4) so you don't have to type property strings. Includes a "Custom..." fallback for arbitrary variables.
* **Instant Edit-Mode Previews:** Preview, stop, and reset animations instantly in the Unity Editor without pressing Play.
* **Easing Presets:** Includes Penner curves (Sine, Quad, Cubic, Bounce, Elastic, etc.) executed using pure mathematics to achieve zero GC allocation per frame.
* **Timeline Event Nodes:** Trigger persistent gameplay callbacks (UnityEvents) at precise timings in your sequence (e.g. play particle burst at the peak of a flash).
* **UI Graphic Support:** Automatically falls back to safe cached `MaterialInstance` mode for Canvas UI Graphic components (which do not support `MaterialPropertyBlock`).

---

## How to Use

### Setup in the Inspector
1. Add the **`MaterialPropertyController`** component to any GameObject with a Renderer.
2. Click **`+ Add Root Group`** in the Inspector.
3. Choose a play mode (**Sequence** or **Parallel**).
4. Add child nodes (**+ Float**, **+ Color**, **+ Vector**, **+ Event**, or **+ Group**).
5. Configure property targets using the scanned dropdowns.
6. Press the **`⏱`** button to open the timeline, and adjust the start delay by dragging the bars.
7. Click **`👁 Preview "[Name]"`** to preview the animation inside the Scene View.

### Using the Automated Demo Scene
To test the features immediately, go to the Unity menu:
**`Tools` > `Material Tool` > `Create Demo Scene`**

This will automatically create a demo material, configure camera positions, lighting, and instantiate 4 primitives showcasing Float pulsing, Color morphing, Vector waves, and Timeline Event triggers in action.

### C# API Integration
Play and manage animations from your scripts:

```csharp
using UnityEngine;
using MaterialTool.Runtime;

public class EffectTrigger : MonoBehaviour
{
    private MaterialPropertyController _controller;

    private void Awake()
    {
        _controller = GetComponent<MaterialPropertyController>();
    }

    public void TriggerOnHit()
    {
        // Plays the "DamageFlash" group configured in the inspector.
        // If already playing, it will cancel the previous task and restart it.
        _controller.Play("DamageFlash");
    }

    public void TriggerHeal()
    {
        // Play with an on-complete callback
        _controller.Play("HealGlow", () => {
            Debug.Log("Heal animation completed!");
        });
    }

    public void StopAllAnimations()
    {
        _controller.StopAll();
    }
}
```

---

## Requirements
* Unity 2020.3 or newer.
* **UniTask** package installed in the project.
