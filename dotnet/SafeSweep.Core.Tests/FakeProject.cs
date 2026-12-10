using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace SafeSweep.Core.Tests
{
    /// <summary>
    /// Builds a realistic in-memory Unity project. Emits the same YAML shapes Unity
    /// writes, so the engine is tested against the real serialization format rather
    /// than a convenient simplification.
    /// </summary>
    public sealed class FakeProject
    {
        public InMemoryFileSystem Fs { get; } = new();

        private readonly List<(string path, string guid, bool enabled)> _buildScenes = new();
        private int _serializationMode = 2; // Force Text
        private readonly List<string> _extraProjectSettingsGuids = new();

        /// <summary>Deterministic, realistic 32-hex GUID derived from a name.</summary>
        public static string Guid(string name)
        {
            using var md5 = MD5.Create();
            byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(name));
            var sb = new StringBuilder(32);
            foreach (byte b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        private static string Meta(string guid, string importer = "TextureImporter", string assetBundleName = "")
        {
            return $@"fileFormatVersion: 2
guid: {guid}
{importer}:
  externalObjects: {{}}
  serializedVersion: 11
  assetBundleName: {assetBundleName}
  assetBundleVariant: 
";
        }

        /// <summary>A binary leaf asset such as a texture or audio clip.</summary>
        public FakeProject AddBinaryAsset(string path, string guid = null, string assetBundleName = "")
        {
            guid ??= Guid(path);
            Fs.AddFile(path, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x00, 0x01 });
            Fs.AddFile(path + ".meta", Meta(guid, "TextureImporter", assetBundleName));
            return this;
        }

        /// <summary>A YAML-serialized asset (prefab, material, scriptable object...) referencing others.</summary>
        public FakeProject AddYamlAsset(string path, string guid = null, params string[] referencedGuids)
        {
            guid ??= Guid(path);
            var sb = new StringBuilder();
            sb.AppendLine("%YAML 1.1");
            sb.AppendLine("%TAG !u! tag:unity3d.com,2011:");
            sb.AppendLine("--- !u!1 &100000");
            sb.AppendLine("GameObject:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("--- !u!114 &100001");
            sb.AppendLine("MonoBehaviour:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            foreach (string r in referencedGuids)
            {
                sb.AppendLine($"  m_Ref: {{fileID: 2800000, guid: {r}, type: 3}}");
            }
            Fs.AddFile(path, sb.ToString());
            Fs.AddFile(path + ".meta", Meta(guid, "NativeFormatImporter"));
            return this;
        }

        public FakeProject AddScene(string path, string guid = null, params string[] referencedGuids)
            => AddYamlAsset(path, guid, referencedGuids);

        public FakeProject AddScript(string path, string source, string guid = null)
        {
            guid ??= Guid(path);
            Fs.AddFile(path, source);
            Fs.AddFile(path + ".meta", Meta(guid, "MonoImporter"));
            return this;
        }

        public FakeProject AddShader(string path, string declaredName, string guid = null)
        {
            guid ??= Guid(path);
            Fs.AddFile(path, "Shader \"" + declaredName + "\"\n{\n  SubShader { }\n}\n");
            Fs.AddFile(path + ".meta", Meta(guid, "ShaderImporter"));
            return this;
        }

        /// <summary>An asset whose extension promises YAML but whose bytes are binary.</summary>
        public FakeProject AddBinarySerializedPrefab(string path, string guid = null)
        {
            guid ??= Guid(path);
            Fs.AddFile(path, new byte[] { 0x00, 0x01, 0x02, 0x03, 0xFF, 0xFE });
            Fs.AddFile(path + ".meta", Meta(guid, "NativeFormatImporter"));
            return this;
        }

        /// <summary>A .meta file with no corresponding asset.</summary>
        public FakeProject AddOrphanMeta(string assetPath, string guid = null)
        {
            Fs.AddFile(assetPath + ".meta", Meta(guid ?? Guid(assetPath)));
            return this;
        }

        /// <summary>A folder plus its folder .meta, which must not count as an orphan.</summary>
        public FakeProject AddFolder(string folderPath, string guid = null)
        {
            Fs.AddDirectory(folderPath);
            Fs.AddFile(folderPath + ".meta", Meta(guid ?? Guid(folderPath), "DefaultImporter"));
            return this;
        }

        public FakeProject AddPackageAsset(string path, string guid = null)
        {
            guid ??= Guid(path);
            Fs.AddFile(path, "binary");
            Fs.AddFile(path + ".meta", Meta(guid));
            return this;
        }

        public FakeProject WithBuildScene(string path, string guid = null, bool enabled = true)
        {
            _buildScenes.Add((path, guid ?? Guid(path), enabled));
            return this;
        }

        public FakeProject WithSerializationMode(int mode)
        {
            _serializationMode = mode;
            return this;
        }

        /// <summary>Simulates a render-pipeline asset wired up only in ProjectSettings.</summary>
        public FakeProject WithProjectSettingsReference(string guid)
        {
            _extraProjectSettingsGuids.Add(guid);
            return this;
        }

        /// <summary>Writes ProjectSettings. Call last.</summary>
        public FakeProject Build()
        {
            var sb = new StringBuilder();
            sb.AppendLine("%YAML 1.1");
            sb.AppendLine("%TAG !u! tag:unity3d.com,2011:");
            sb.AppendLine("--- !u!1045 &1");
            sb.AppendLine("EditorBuildSettings:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  serializedVersion: 2");
            sb.AppendLine("  m_Scenes:");
            foreach ((string path, string guid, bool enabled) in _buildScenes)
            {
                sb.AppendLine($"  - enabled: {(enabled ? 1 : 0)}");
                sb.AppendLine($"    path: {path}");
                sb.AppendLine($"    guid: {guid}");
            }
            Fs.AddFile("ProjectSettings/EditorBuildSettings.asset", sb.ToString());

            Fs.AddFile("ProjectSettings/EditorSettings.asset",
                "%YAML 1.1\n--- !u!159 &1\nEditorSettings:\n  m_SerializationMode: " + _serializationMode + "\n");

            var gs = new StringBuilder();
            gs.AppendLine("%YAML 1.1");
            gs.AppendLine("--- !u!30 &1");
            gs.AppendLine("GraphicsSettings:");
            gs.AppendLine("  m_Defaults: {}");
            foreach (string g in _extraProjectSettingsGuids)
            {
                gs.AppendLine($"  m_CustomRenderPipeline: {{fileID: 11400000, guid: {g}, type: 2}}");
            }
            Fs.AddFile("ProjectSettings/GraphicsSettings.asset", gs.ToString());

            return this;
        }
    }
}
