namespace MaterialTool.Runtime.Core
{
    /// <summary>
    /// TargetMode defines how the MaterialPropertyController applies animated values to the renderer's shader.
    /// 
    /// Supported Targeting Methods:
    /// - MaterialPropertyBlock: The highest performance mode. It overrides shader values at the GPU instancing buffer level.
    ///                           This preserves draw call batching and prevents material cloning/leaks. 
    ///                           Note: Not supported by standard UI Graphic components.
    /// - MaterialInstance: Accesses the renderer's local instantiated material (cloning it if necessary). Use this for 
    ///                      animating UI Graphic materials (e.g. Canvas Image, RawImage) where MaterialPropertyBlocks are not supported.
    ///                      The controller caches this instance to prevent multiple leaks.
    /// - SharedMaterial: Animates the shared material template directly. This affects all GameObjects in the project that use
    ///                   this material, making the change persistent even when exiting playmode or changing scenes.
    /// </summary>
    public enum TargetMode
    {
        MaterialPropertyBlock,
        MaterialInstance,
        SharedMaterial
    }
}
