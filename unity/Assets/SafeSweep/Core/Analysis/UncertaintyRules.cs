using System;
using System.Collections.Generic;
using SafeSweep.Core.Model;
using SafeSweep.Core.Scanning;

namespace SafeSweep.Core.Analysis
{
    /// <summary>
    /// Decides whether an unreachable asset is genuinely unused, or merely
    /// unprovable. SafeSweep's entire promise rests on this file erring toward doubt.
    /// </summary>
    public static class UncertaintyRules
    {
        /// <summary>
        /// Shortest asset name we will match against code. Very short names ("A", "UI")
        /// collide with ordinary words and would flood the report with false doubt.
        /// </summary>
        public const int MinimumTokenLength = 3;

        /// <summary>
        /// Adds every doubt that applies to <paramref name="record"/>.
        /// Returns true when at least one doubt was raised.
        /// </summary>
        public static bool Evaluate(
            AssetRecord record,
            CodeFacts code,
            string declaredShaderName,
            bool projectUsesBinarySerialization)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            int before = record.Doubts.Count;

            if (projectUsesBinarySerialization)
            {
                Add(record, DoubtKind.BinarySerialization,
                    "Project serializes assets as binary, so text reference scanning cannot prove this asset is unreferenced.");
            }

            if (record.Guid == null)
            {
                Add(record, DoubtKind.MissingMetaFile,
                    "No .meta file, so this asset has no stable GUID and cannot be tracked.");
            }

            if (AssetFileTypes.IsUnknownType(record.Path))
            {
                Add(record, DoubtKind.UnsupportedAssetType,
                    "SafeSweep has no model for '" + AssetFileTypes.Extension(record.Path) + "' files and will not guess.");
            }

            if (code != null)
            {
                string name = SpecialFolders.FileNameWithoutExtension(record.Path);
                if (!string.IsNullOrEmpty(name) && name.Length >= MinimumTokenLength)
                {
                    string example = code.FindLiteralMentioning(name);
                    if (example != null)
                    {
                        DoubtKind kind = AssetFileTypes.IsScene(record.Path)
                            ? DoubtKind.SceneNameInCode
                            : DoubtKind.NameAppearsInCode;
                        Add(record, kind,
                            "Name '" + name + "' appears in the C# string literal \"" + Shorten(example) + "\".");
                    }
                }

                // A Resources-style path may be referenced in full, e.g. Resources.Load("Enemies/Goblin").
                string resourcePath = SpecialFolders.ResourcesRelativePath(record.Path);
                if (!string.IsNullOrEmpty(resourcePath) && resourcePath.Length >= MinimumTokenLength)
                {
                    string example = code.FindLiteralMentioning(resourcePath);
                    if (example != null)
                    {
                        Add(record, DoubtKind.NameAppearsInCode,
                            "Resources path '" + resourcePath + "' appears in a C# string literal.");
                    }
                }

                if (!string.IsNullOrEmpty(declaredShaderName))
                {
                    string example = code.FindLiteralMentioning(declaredShaderName);
                    if (example != null)
                    {
                        Add(record, DoubtKind.ShaderNameInCode,
                            "Shader declares the name '" + declaredShaderName + "', which appears in a C# string literal (Shader.Find).");
                    }
                }
            }

            return record.Doubts.Count > before;
        }

        private static void Add(AssetRecord record, DoubtKind kind, string detail)
        {
            record.Doubts.Add(kind);
            record.DoubtDetails.Add(detail);
        }

        private static string Shorten(string value)
        {
            if (value == null) return string.Empty;
            value = value.Replace("\n", " ").Replace("\r", " ");
            return value.Length <= 60 ? value : value.Substring(0, 57) + "...";
        }
    }
}
