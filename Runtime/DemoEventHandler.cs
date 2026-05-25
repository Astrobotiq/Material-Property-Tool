using UnityEngine;

namespace MaterialTool.Runtime
{
    /// <summary>
    /// DemoEventHandler is a lightweight helper component used exclusively by the demo scene.
    /// It provides a simple visual action (a physical "jump" or squash-and-stretch scale pulse) 
    /// that can be triggered by UnityEvents.
    /// 
    /// Usage:
    /// - Attached to the "4. Timeline Events (Capsule)" GameObject.
    /// - Its Jump() method is bound persistently to the TweenEventNode's OnTrigger event.
    /// - During Update, it smoothly interpolates the localScale back to the original size,
    ///   giving a bouncy physical feedback synced with the material flash animation.
    /// </summary>
    [AddComponentMenu("Material Tool/Demo/Demo Event Handler")]
    public class DemoEventHandler : MonoBehaviour
    {
        private Vector3 _originalScale;

        private void Start()
        {
            _originalScale = transform.localScale;
        }

        public void Jump()
        {
            transform.localScale = _originalScale * 1.6f;
        }

        private void Update()
        {
            transform.localScale = Vector3.MoveTowards(transform.localScale, _originalScale, Time.deltaTime * 2.5f);
        }
    }
}
