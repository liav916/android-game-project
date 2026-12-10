using System;
using System.Collections.Generic;

namespace SafeSweep.Core.Scanning
{
    /// <summary>
    /// Classifies files by extension so the scanner knows which ones can hold
    /// outgoing references, and which are inert leaves.
    /// </summary>
    public static class AssetFileTypes
    {
        /// <summary>
        /// Serialized asset types that are stored as text (YAML or JSON) and may
        /// therefore contain GUID references to other assets.
        /// </summary>
        private static readonly HashSet<string> ReferenceBearing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".unity", ".prefab", ".asset", ".mat", ".controller", ".overridecontroller",
            ".anim", ".physicsmaterial", ".physicsmaterial2d", ".rendertexture", ".cubemap",
            ".flare", ".fontsettings", ".guiskin", ".mixer", ".playable", ".signal",
            ".spriteatlas", ".spriteatlasv2", ".terrainlayer", ".lighting", ".giparams",
            ".shadervariants", ".preset", ".mask", ".brush", ".scenetemplate",
            ".asmdef", ".asmref", ".shadergraph", ".shadersubgraph", ".vfx", ".vfxoperator",
            ".inputactions", ".uxml", ".uss", ".json", ".index", ".lightingdata"
        };

        /// <summary>Binary payloads: no outgoing references live in the file itself.</summary>
        private static readonly HashSet<string> BinaryLeaf = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff", ".bmp", ".gif",
            ".exr", ".hdr", ".dds", ".ktx", ".astc", ".pvr",
            ".fbx", ".obj", ".blend", ".dae", ".3ds", ".max", ".ma", ".mb", ".c4d",
            ".wav", ".mp3", ".ogg", ".aiff", ".aif", ".flac", ".m4a", ".mod", ".xm",
            ".mp4", ".mov", ".webm", ".avi",
            ".ttf", ".otf", ".dfont",
            ".dll", ".so", ".a", ".dylib", ".jar", ".aar", ".bundle", ".framework",
            ".bytes", ".bin", ".zip", ".unitypackage", ".pdb", ".mdb",
            ".cginc", ".hlsl", ".glslinc"
        };

        /// <summary>Files that are not Unity assets at all and must be skipped.</summary>
        private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".meta", ".ds_store", ".gitignore", ".gitattributes", ".gitkeep", ".keep"
        };

        public static string Extension(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            int dot = path.LastIndexOf('.');
            int slash = path.LastIndexOf('/');
            if (dot < 0 || dot < slash) return string.Empty;
            return path.Substring(dot);
        }

        public static bool IsMeta(string path)
        {
            return path != null && path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsIgnored(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;
            string name = path;
            int slash = path.LastIndexOf('/');
            if (slash >= 0) name = path.Substring(slash + 1);
            if (name.StartsWith(".", StringComparison.Ordinal)) return true;
            return Ignored.Contains(Extension(path));
        }

        public static bool CanContainReferences(string path)
        {
            return ReferenceBearing.Contains(Extension(path));
        }

        public static bool IsBinaryLeaf(string path)
        {
            return BinaryLeaf.Contains(Extension(path));
        }

        /// <summary>
        /// Asset types Unity stores as its own YAML dialect. These are the files whose
        /// text we can trust; if one of them is not YAML, the project is serializing
        /// binary and reference scanning would silently return nothing.
        /// </summary>
        private static readonly HashSet<string> YamlSerialized = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".unity", ".prefab", ".asset", ".mat", ".controller", ".overridecontroller",
            ".anim", ".physicsmaterial", ".physicsmaterial2d", ".rendertexture", ".cubemap",
            ".flare", ".fontsettings", ".guiskin", ".mixer", ".playable", ".signal",
            ".spriteatlas", ".terrainlayer", ".lighting", ".giparams", ".shadervariants",
            ".preset", ".mask", ".brush", ".scenetemplate"
        };

        public static bool IsYamlSerialized(string path)
        {
            return YamlSerialized.Contains(Extension(path));
        }

        /// <summary>
        /// True when the text really is Unity YAML. Unity writes a "%YAML" header and
        /// "--- !u!" document separators; binary assets have neither.
        /// </summary>
        public static bool LooksLikeUnityYaml(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (text.IndexOf('\0') >= 0) return false;

            int probeLength = text.Length < 512 ? text.Length : 512;
            string head = text.Substring(0, probeLength);
            return head.IndexOf("%YAML", StringComparison.Ordinal) >= 0
                || head.IndexOf("--- !u!", StringComparison.Ordinal) >= 0;
        }

        public static bool IsScript(string path)
        {
            string e = Extension(path);
            return string.Equals(e, ".cs", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsShader(string path)
        {
            string e = Extension(path);
            return string.Equals(e, ".shader", StringComparison.OrdinalIgnoreCase)
                || string.Equals(e, ".compute", StringComparison.OrdinalIgnoreCase)
                || string.Equals(e, ".raytrace", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsScene(string path)
        {
            return string.Equals(Extension(path), ".unity", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// True when we have no model for the type at all. Such assets are never
        /// declared Unused, because we cannot reason about how they are consumed.
        /// </summary>
        public static bool IsUnknownType(string path)
        {
            string e = Extension(path);
            if (e.Length == 0) return true;
            return !ReferenceBearing.Contains(e)
                && !BinaryLeaf.Contains(e)
                && !IsScript(path)
                && !IsShader(path);
        }
    }
}
