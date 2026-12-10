namespace SafeSweep.Core.Model
{
    /// <summary>Why an asset is treated as a graph root (i.e. used by definition).</summary>
    public enum RootKind
    {
        None = 0,
        /// <summary>Listed and enabled in EditorBuildSettings.</summary>
        BuildSettingsScene,
        /// <summary>Inside a Resources folder: ships and is loadable by name at runtime.</summary>
        ResourcesFolder,
        /// <summary>Inside StreamingAssets: copied verbatim into the build.</summary>
        StreamingAssets,
        /// <summary>Inside Editor Default Resources.</summary>
        EditorDefaultResources,
        /// <summary>Has a non-empty assetBundleName in its .meta.</summary>
        AssetBundleLabelled,
        /// <summary>Referenced from a file in ProjectSettings (render pipeline, quality, input, icons...).</summary>
        ProjectSettings,
        /// <summary>Part of the Addressables configuration.</summary>
        Addressables,
        /// <summary>C# source. Reachability cannot prove a script is dead, so scripts are never removable.</summary>
        SourceCode,
        /// <summary>Assembly definition / reference, compiler response file, or link.xml.</summary>
        BuildConfiguration,
        /// <summary>Native plug-in or platform file loaded implicitly by the player.</summary>
        NativePlugin,
        /// <summary>Could not be parsed, so its outgoing references are unknown; treated as used.</summary>
        Unparseable,
        /// <summary>Explicitly protected by the user's ignore rules.</summary>
        UserProtected
    }
}
