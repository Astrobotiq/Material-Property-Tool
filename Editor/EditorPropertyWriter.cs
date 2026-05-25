using UnityEngine;

namespace MaterialTool.Editor
{
    /// <summary>
    /// EditorPropertyWriter is a utility class responsible for modifying shader properties safely 
    /// during Edit-Mode animations (Previews).
    /// 
    /// Safety Mechanism:
    /// - Editing the projed-level Material directly (sharedMaterial) would permanently write changes to disk.
    /// - Using the runtime MaterialPropertyBlock does not update the Scene view dynamically in Edit-Mode.
    /// - To solve this, this class clones the target material into a temporary preview instance, assigns it 
    ///   to the renderer, and animates it.
    /// - The Cleanup() method reinstates the original sharedMaterial and destroys the temporary preview material,
    ///   guaranteeing no dirty changes leak onto project assets.
    /// </summary>
    public class EditorPropertyWriter
    {
        private readonly Renderer _renderer;
        private readonly Material _previewMaterial;
        private readonly Material _originalMaterial;

        public EditorPropertyWriter(Renderer renderer)
        {
            _renderer = renderer;
            _originalMaterial = renderer.sharedMaterial;

            if (_originalMaterial != null)
            {
                _renderer.SetPropertyBlock(null); 

                _previewMaterial = new Material(_originalMaterial) { hideFlags = HideFlags.HideAndDontSave };
                _renderer.sharedMaterial = _previewMaterial;
            }
        }

        public void SetFloat(int id, float value)
        {
            if (_previewMaterial != null) _previewMaterial.SetFloat(id, value);
        }

        public void SetColor(int id, Color value)
        {
            if (_previewMaterial != null) _previewMaterial.SetColor(id, value);
        }

        public void SetVector(int id, Vector4 value)
        {
            if (_previewMaterial != null) _previewMaterial.SetVector(id, value);
        }

        public void Cleanup()
        {
            if (_renderer != null && _originalMaterial != null)
            {
                _renderer.sharedMaterial = _originalMaterial; 
                _renderer.SetPropertyBlock(null);
            }
            if (_previewMaterial != null)
            {
                Object.DestroyImmediate(_previewMaterial);
            }
        }
    }
}