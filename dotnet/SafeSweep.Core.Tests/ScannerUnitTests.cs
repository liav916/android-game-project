using SafeSweep.Core.Analysis;
using SafeSweep.Core.Scanning;
using Xunit;

namespace SafeSweep.Core.Tests
{
    public sealed class GuidScannerTests
    {
        [Fact]
        public void Finds_guid_in_a_unity_reference_block()
        {
            var found = GuidScanner.FindReferencedGuids("  m_Script: {fileID: 11500000, guid: 0123456789abcdef0123456789abcdef, type: 3}");
            Assert.Contains("0123456789abcdef0123456789abcdef", found);
        }

        [Fact]
        public void Ignores_hex_blobs_that_are_not_guid_fields()
        {
            // A 32-hex hash that is not introduced by a "guid:" key must not be picked up.
            var found = GuidScanner.FindReferencedGuids("  m_Hash: 0123456789abcdef0123456789abcdef");
            Assert.Empty(found);
        }

        [Fact]
        public void Rejects_an_over_long_hex_run()
        {
            // 40 hex characters after guid: is not a Unity GUID.
            var found = GuidScanner.FindReferencedGuids("guid: 0123456789abcdef0123456789abcdef01234567");
            Assert.Empty(found);
        }

        [Fact]
        public void Own_guid_must_be_at_column_zero()
        {
            string meta = "fileFormatVersion: 2\nguid: 0123456789abcdef0123456789abcdef\nTextureImporter:\n";
            Assert.Equal("0123456789abcdef0123456789abcdef", GuidScanner.FindOwnGuid(meta));
        }

        [Fact]
        public void Own_guid_is_not_read_from_an_indented_reference()
        {
            string meta = "fileFormatVersion: 2\n  second: {fileID: 1, guid: 0123456789abcdef0123456789abcdef, type: 2}\n";
            Assert.Null(GuidScanner.FindOwnGuid(meta));
        }

        [Fact]
        public void Guids_are_normalised_to_lower_case()
        {
            var found = GuidScanner.FindReferencedGuids("guid: ABCDEF0123456789ABCDEF0123456789");
            Assert.Contains("abcdef0123456789abcdef0123456789", found);
        }
    }

    public sealed class CodeLiteralScannerTests
    {
        private static CodeFacts Scan(string src)
        {
            var facts = new CodeFacts();
            CodeLiteralScanner.Scan(src, facts);
            return facts;
        }

        [Fact]
        public void Extracts_plain_literals()
        {
            CodeFacts f = Scan("var x = \"Enemies/Goblin\";");
            Assert.Contains("Enemies/Goblin", f.StringLiterals);
            Assert.NotNull(f.FindLiteralMentioning("Goblin"));
        }

        [Fact]
        public void Ignores_literals_inside_line_comments()
        {
            CodeFacts f = Scan("// Resources.Load(\"Ghost\")\nvar y = 1;");
            Assert.Null(f.FindLiteralMentioning("Ghost"));
        }

        [Fact]
        public void Ignores_literals_inside_block_comments()
        {
            CodeFacts f = Scan("/* \"Ghost\" */ var y = 1;");
            Assert.Null(f.FindLiteralMentioning("Ghost"));
        }

        [Fact]
        public void Handles_verbatim_strings()
        {
            CodeFacts f = Scan("var p = @\"Assets\\Art\\Hero.png\";");
            Assert.NotNull(f.FindLiteralMentioning("Hero"));
        }

        [Fact]
        public void Handles_escaped_quotes_without_losing_the_rest_of_the_file()
        {
            CodeFacts f = Scan("var a = \"say \\\"hi\\\"\"; var b = \"Goblin\";");
            Assert.NotNull(f.FindLiteralMentioning("Goblin"));
        }

        [Fact]
        public void A_quote_inside_a_char_literal_does_not_open_a_string()
        {
            CodeFacts f = Scan("char q = '\"'; var b = \"Goblin\";");
            Assert.NotNull(f.FindLiteralMentioning("Goblin"));
        }

        [Fact]
        public void Interpolated_holes_split_the_literal_but_keep_the_fragments()
        {
            CodeFacts f = Scan("var p = $\"Enemies/{tier}/Goblin\";");
            Assert.NotNull(f.FindLiteralMentioning("Enemies"));
            Assert.NotNull(f.FindLiteralMentioning("Goblin"));
        }

        [Fact]
        public void Detects_dynamic_loading_apis()
        {
            CodeFacts f = Scan("void A(){ Resources.Load(\"x\"); Shader.Find(\"y\"); }");
            Assert.True(f.UsesDynamicLoading);
            Assert.Contains("Resources.Load", f.DynamicLoadApis);
            Assert.Contains("Shader.Find", f.DynamicLoadApis);
        }

        // Precision guard: being cautious must not mean flagging everything.
        [Theory]
        [InlineData("Heroic deeds", "Hero", false)]
        [InlineData("Hero", "Hero", true)]
        [InlineData("Enemies/Hero", "Hero", true)]
        [InlineData("Hero.png", "Hero", true)]
        [InlineData("Hero_01", "Hero", false)]
        [InlineData("SuperHero", "Hero", false)]
        [InlineData("a/Hero/b", "Hero", true)]
        public void Token_matching_respects_identifier_boundaries(string literal, string token, bool expected)
        {
            Assert.Equal(expected, CodeLiteralScanner.ContainsToken(literal, token));
        }
    }

    public sealed class ShaderNameReaderTests
    {
        [Fact]
        public void Reads_declared_shader_name()
        {
            Assert.Equal("Custom/Water", ShaderNameReader.ReadDeclaredName("Shader \"Custom/Water\"\n{\n}"));
        }

        [Fact]
        public void Handles_newline_between_keyword_and_name()
        {
            Assert.Equal("A/B", ShaderNameReader.ReadDeclaredName("Shader\n  \"A/B\" { }"));
        }

        [Fact]
        public void Returns_null_when_absent()
        {
            Assert.Null(ShaderNameReader.ReadDeclaredName("// nothing here"));
        }
    }

    public sealed class GlobMatcherTests
    {
        [Theory]
        [InlineData("Assets/Vendor/SDK/a.png", "Assets/Vendor/**", true)]
        [InlineData("Assets/Vendor/a.png", "Assets/Vendor/**", true)]
        [InlineData("Assets/Other/a.png", "Assets/Vendor/**", false)]
        [InlineData("Assets/Art/a.png", "Assets/Art/*.png", true)]
        [InlineData("Assets/Art/Sub/a.png", "Assets/Art/*.png", false)]
        [InlineData("Assets/Art/Sub/a.png", "Assets/Art/**/*.png", true)]
        [InlineData("Assets/a.png", "**/*.png", true)]
        [InlineData("Assets/a.jpg", "**/*.png", false)]
        [InlineData("Assets/ab.png", "Assets/a?.png", true)]
        public void Matches_expected_patterns(string path, string pattern, bool expected)
        {
            Assert.Equal(expected, GlobMatcher.IsMatch(path, pattern));
        }
    }

    public sealed class SpecialFoldersTests
    {
        [Theory]
        [InlineData("Assets/Resources/a.png", true)]
        [InlineData("Assets/Deep/Resources/a.png", true)]
        [InlineData("Assets/MyResources/a.png", false)]      // not a whole segment
        [InlineData("Assets/ResourcesExtra/a.png", false)]
        public void Resources_segment_must_match_whole_folder_name(string path, bool isRoot)
        {
            var kind = SpecialFolders.Classify(path);
            Assert.Equal(isRoot, kind == SafeSweep.Core.Model.RootKind.ResourcesFolder);
        }

        [Theory]
        [InlineData("Assets/Resources/Enemies/Goblin.prefab", "Enemies/Goblin")]
        [InlineData("Assets/Resources/Icon.png", "Icon")]
        [InlineData("Assets/Art/Icon.png", null)]
        public void Resources_relative_path_is_computed_for_resources_load(string path, string expected)
        {
            Assert.Equal(expected, SpecialFolders.ResourcesRelativePath(path));
        }

        [Fact]
        public void File_name_without_extension_handles_dotted_names()
        {
            Assert.Equal("my.asset.v2", SpecialFolders.FileNameWithoutExtension("Assets/x/my.asset.v2.prefab"));
        }
    }

    public sealed class ProjectSettingsReaderTests
    {
        [Fact]
        public void Only_enabled_scenes_become_build_scenes()
        {
            string yaml = @"EditorBuildSettings:
  m_Scenes:
  - enabled: 1
    path: Assets/Scenes/A.unity
    guid: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa
  - enabled: 0
    path: Assets/Scenes/B.unity
    guid: bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb
  - enabled: 1
    path: Assets/Scenes/C.unity
    guid: cccccccccccccccccccccccccccccccc
";
            var facts = new ProjectSettingsFacts();
            ProjectSettingsReader.ParseBuildSettings(yaml, facts);

            Assert.Equal(new[] { "Assets/Scenes/A.unity", "Assets/Scenes/C.unity" }, facts.BuildScenePaths.ToArray());
            Assert.Contains("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", facts.BuildSceneGuids);
            Assert.DoesNotContain("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", facts.BuildSceneGuids);
            Assert.Contains("cccccccccccccccccccccccccccccccc", facts.BuildSceneGuids);
        }

        [Theory]
        [InlineData("  m_SerializationMode: 0", SerializationMode.Mixed)]
        [InlineData("  m_SerializationMode: 1", SerializationMode.ForceBinary)]
        [InlineData("  m_SerializationMode: 2", SerializationMode.ForceText)]
        [InlineData("  nothing: 1", SerializationMode.Unknown)]
        public void Parses_serialization_mode(string text, SerializationMode expected)
        {
            Assert.Equal(expected, ProjectSettingsReader.ParseSerializationMode(text));
        }
    }
}
