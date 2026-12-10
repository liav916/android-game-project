namespace SafeSweep.Core.Model
{
    /// <summary>Why SafeSweep refuses to call an unreachable asset "unused".</summary>
    public enum DoubtKind
    {
        None = 0,
        /// <summary>The asset's name or Resources-relative path appears in a C# string literal.</summary>
        NameAppearsInCode,
        /// <summary>A shader whose declared name appears in a C# string literal (Shader.Find).</summary>
        ShaderNameInCode,
        /// <summary>A scene not in build settings whose name appears in a C# string literal.</summary>
        SceneNameInCode,
        /// <summary>The project uses dynamic asset-loading APIs we cannot resolve statically.</summary>
        DynamicLoadingDetected,
        /// <summary>The file could not be read or parsed.</summary>
        UnreadableFile,
        /// <summary>SafeSweep does not reason about this asset type.</summary>
        UnsupportedAssetType,
        /// <summary>Asset serialization is binary, so text reference scanning is unreliable.</summary>
        BinarySerialization,
        /// <summary>The asset has no .meta file, so it has no stable identity.</summary>
        MissingMetaFile
    }
}
