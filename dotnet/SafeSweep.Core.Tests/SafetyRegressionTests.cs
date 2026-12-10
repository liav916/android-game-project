using System.Linq;
using SafeSweep.Core.Analysis;
using SafeSweep.Core.Model;
using Xunit;

namespace SafeSweep.Core.Tests
{
    /// <summary>
    /// Each test here corresponds to a real, documented failure in a competing Unity
    /// cleanup tool, quoted from its Asset Store reviews. These are the bugs that make
    /// developers distrust the whole category, so they are the product's core contract.
    /// </summary>
    public sealed class SafetyRegressionTests
    {
        private static AuditResult Audit(FakeProject p, AuditOptions options = null)
            => ProjectAuditor.Audit(p.Fs, options ?? new AuditOptions());

        private static AssetRecord Find(AuditResult r, string path)
            => r.Assets.Single(a => a.Path == path);

        // "it also deleted all the scene files itself which were in build"
        [Fact]
        public void Scene_enabled_in_build_settings_is_never_unused()
        {
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity")
                .WithBuildScene("Assets/Scenes/Main.unity")
                .Build();

            AssetRecord scene = Find(Audit(p), "Assets/Scenes/Main.unity");

            Assert.Equal(Verdict.Used, scene.Verdict);
            Assert.Equal(RootKind.BuildSettingsScene, scene.RootKind);
        }

        // A scene present but disabled is genuinely not in the build. Precision matters
        // too: being safe must not mean calling everything "used".
        [Fact]
        public void Scene_disabled_in_build_settings_is_not_a_build_root()
        {
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Unused.unity")
                .WithBuildScene("Assets/Scenes/Unused.unity", enabled: false)
                .Build();

            AssetRecord scene = Find(Audit(p), "Assets/Scenes/Unused.unity");

            Assert.NotEqual(RootKind.BuildSettingsScene, scene.RootKind);
            Assert.Equal(Verdict.Unused, scene.Verdict);
        }

        // "It deleted most of the objects in use in my project that was being developed
        //  with URP ... it seems there is a bug only with projects created with URP."
        // A URP pipeline asset is referenced from ProjectSettings and from nowhere in Assets.
        [Fact]
        public void Render_pipeline_asset_referenced_only_from_project_settings_is_used()
        {
            string pipelineGuid = FakeProject.Guid("urp-pipeline");
            var p = new FakeProject()
                .AddYamlAsset("Assets/Settings/UniversalRP.asset", pipelineGuid)
                .WithProjectSettingsReference(pipelineGuid)
                .Build();

            AssetRecord pipeline = Find(Audit(p), "Assets/Settings/UniversalRP.asset");

            Assert.Equal(Verdict.Used, pipeline.Verdict);
            Assert.Equal(RootKind.ProjectSettings, pipeline.RootKind);
        }

        // Transitive keep-alive: the renderer asset the pipeline points at must survive too.
        [Fact]
        public void Assets_reachable_through_project_settings_chain_are_used()
        {
            string pipelineGuid = FakeProject.Guid("urp-pipeline");
            string rendererGuid = FakeProject.Guid("urp-renderer");
            string shaderGuid = FakeProject.Guid("urp-shader");

            var p = new FakeProject()
                .AddYamlAsset("Assets/Settings/UniversalRP.asset", pipelineGuid, rendererGuid)
                .AddYamlAsset("Assets/Settings/Renderer.asset", rendererGuid, shaderGuid)
                .AddBinaryAsset("Assets/Settings/Lut.png", shaderGuid)
                .WithProjectSettingsReference(pipelineGuid)
                .Build();

            AuditResult r = Audit(p);

            Assert.Equal(Verdict.Used, Find(r, "Assets/Settings/Renderer.asset").Verdict);
            Assert.Equal(Verdict.Used, Find(r, "Assets/Settings/Lut.png").Verdict);
        }

        // "it also deleted ... prefabs and lightmaps used in scenes"
        [Fact]
        public void Deep_chain_from_build_scene_is_used_with_a_proof_chain()
        {
            string texGuid = FakeProject.Guid("tex");
            string matGuid = FakeProject.Guid("mat");
            string prefabGuid = FakeProject.Guid("prefab");
            string sceneGuid = FakeProject.Guid("scene");

            var p = new FakeProject()
                .AddBinaryAsset("Assets/Art/Hero.png", texGuid)
                .AddYamlAsset("Assets/Art/Hero.mat", matGuid, texGuid)
                .AddYamlAsset("Assets/Prefabs/Hero.prefab", prefabGuid, matGuid)
                .AddScene("Assets/Scenes/Main.unity", sceneGuid, prefabGuid)
                .WithBuildScene("Assets/Scenes/Main.unity", sceneGuid)
                .Build();

            AuditResult r = Audit(p);
            AssetRecord texture = Find(r, "Assets/Art/Hero.png");

            Assert.Equal(Verdict.Used, texture.Verdict);
            Assert.Equal(
                new[]
                {
                    "Assets/Scenes/Main.unity",
                    "Assets/Prefabs/Hero.prefab",
                    "Assets/Art/Hero.mat",
                    "Assets/Art/Hero.png"
                },
                texture.ProofChain.ToArray());
        }

        // Resources.Load("...") leaves no serialized reference. This is the single most
        // common way a dependency-graph tool destroys a working project.
        [Fact]
        public void Asset_named_in_a_code_string_literal_is_uncertain_never_unused()
        {
            var p = new FakeProject()
                .AddBinaryAsset("Assets/Art/Goblin.png")
                .AddScript("Assets/Scripts/Spawner.cs",
                    "public class Spawner { void Go() { var g = Resources.Load(\"Enemies/Goblin\"); } }")
                .Build();

            AssetRecord goblin = Find(Audit(p), "Assets/Art/Goblin.png");

            Assert.Equal(Verdict.Uncertain, goblin.Verdict);
            Assert.Contains(DoubtKind.NameAppearsInCode, goblin.Doubts);
        }

        // Shader.Find() takes the shader's *declared* name, not its filename.
        [Fact]
        public void Shader_found_by_declared_name_in_code_is_uncertain()
        {
            var p = new FakeProject()
                .AddShader("Assets/Shaders/Water_v2.shader", "Custom/Water")
                .AddScript("Assets/Scripts/Ocean.cs",
                    "public class Ocean { void A() { Shader.Find(\"Custom/Water\"); } }")
                .Build();

            AssetRecord shader = Find(Audit(p), "Assets/Shaders/Water_v2.shader");

            Assert.Equal(Verdict.Uncertain, shader.Verdict);
            Assert.Contains(DoubtKind.ShaderNameInCode, shader.Doubts);
        }

        [Fact]
        public void Scene_loaded_by_name_in_code_is_uncertain()
        {
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Level2.unity")
                .AddScript("Assets/Scripts/Flow.cs",
                    "public class Flow { void N() { SceneManager.LoadScene(\"Level2\"); } }")
                .Build();

            AssetRecord scene = Find(Audit(p), "Assets/Scenes/Level2.unity");

            Assert.Equal(Verdict.Uncertain, scene.Verdict);
            Assert.Contains(DoubtKind.SceneNameInCode, scene.Doubts);
        }

        // "after creating a build, it listed practically all of my assets as unused"
        // Binary serialization makes text scanning blind; the honest answer is to refuse.
        [Fact]
        public void Binary_serialization_mode_degrades_confidence_and_blocks_quarantine()
        {
            var p = new FakeProject()
                .AddBinaryAsset("Assets/Art/A.png")
                .AddBinaryAsset("Assets/Art/B.png")
                .WithSerializationMode(1) // Force Binary
                .Build();

            AuditResult r = Audit(p);

            Assert.Equal(AuditConfidence.Degraded, r.Confidence);
            Assert.False(r.CanQuarantine);
            Assert.Empty(r.Unused);
            Assert.All(r.Uncertain, a => Assert.Contains(DoubtKind.BinarySerialization, a.Doubts));
            Assert.Contains(r.Warnings, w => w.Contains("Force Binary"));
        }

        [Fact]
        public void Prefab_whose_bytes_are_binary_degrades_confidence()
        {
            var p = new FakeProject()
                .AddBinarySerializedPrefab("Assets/Prefabs/Legacy.prefab")
                .AddBinaryAsset("Assets/Art/Maybe.png")
                .Build();

            AuditResult r = Audit(p);

            Assert.Equal(AuditConfidence.Degraded, r.Confidence);
            Assert.False(r.CanQuarantine);
        }

        // A script can be referenced purely from other code, which no GUID graph sees.
        [Fact]
        public void Scripts_are_never_reported_unused()
        {
            var p = new FakeProject()
                .AddScript("Assets/Scripts/Helper.cs", "public static class Helper { }")
                .Build();

            AssetRecord script = Find(Audit(p), "Assets/Scripts/Helper.cs");

            Assert.Equal(Verdict.Used, script.Verdict);
            Assert.Equal(RootKind.SourceCode, script.RootKind);
        }

        [Fact]
        public void Resources_and_streaming_assets_are_always_used()
        {
            var p = new FakeProject()
                .AddBinaryAsset("Assets/Resources/Icon.png")
                .AddBinaryAsset("Assets/StreamingAssets/data.bin")
                .AddBinaryAsset("Assets/Deep/Nested/Resources/Sub/Thing.png")
                .Build();

            AuditResult r = Audit(p);

            Assert.Equal(RootKind.ResourcesFolder, Find(r, "Assets/Resources/Icon.png").RootKind);
            Assert.Equal(RootKind.StreamingAssets, Find(r, "Assets/StreamingAssets/data.bin").RootKind);
            Assert.Equal(RootKind.ResourcesFolder, Find(r, "Assets/Deep/Nested/Resources/Sub/Thing.png").RootKind);
            Assert.All(r.Assets, a => Assert.Equal(Verdict.Used, a.Verdict));
        }

        [Fact]
        public void Asset_bundle_labelled_asset_is_used()
        {
            var p = new FakeProject()
                .AddBinaryAsset("Assets/Art/Bundled.png", assetBundleName: "characters")
                .Build();

            AssetRecord bundled = Find(Audit(p), "Assets/Art/Bundled.png");

            Assert.Equal(Verdict.Used, bundled.Verdict);
            Assert.Equal(RootKind.AssetBundleLabelled, bundled.RootKind);
        }

        [Fact]
        public void Plugins_and_build_configuration_are_used()
        {
            var p = new FakeProject()
                .AddBinaryAsset("Assets/Plugins/Android/lib.aar")
                .AddPackageAsset("Assets/Scripts/Game.asmdef")
                .AddBinaryAsset("Assets/link.xml")
                .Build();

            AuditResult r = Audit(p);

            Assert.Equal(RootKind.NativePlugin, Find(r, "Assets/Plugins/Android/lib.aar").RootKind);
            Assert.Equal(RootKind.BuildConfiguration, Find(r, "Assets/Scripts/Game.asmdef").RootKind);
            Assert.Equal(RootKind.BuildConfiguration, Find(r, "Assets/link.xml").RootKind);
        }

        [Fact]
        public void Addressables_configuration_is_used()
        {
            string entryGuid = FakeProject.Guid("addressable-entry");
            var p = new FakeProject()
                .AddYamlAsset("Assets/AddressableAssetsData/AssetGroups/Default.asset", null, entryGuid)
                .AddBinaryAsset("Assets/Art/Addressable.png", entryGuid)
                .Build();

            AuditResult r = Audit(p);

            Assert.Equal(RootKind.Addressables, Find(r, "Assets/AddressableAssetsData/AssetGroups/Default.asset").RootKind);
            Assert.Equal(Verdict.Used, Find(r, "Assets/Art/Addressable.png").Verdict);
        }

        // The tool must still be useful: real garbage has to be found.
        [Fact]
        public void Genuinely_orphaned_asset_is_reported_unused()
        {
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity")
                .WithBuildScene("Assets/Scenes/Main.unity")
                .AddBinaryAsset("Assets/Art/LeftoverPrototype.png")
                .Build();

            AuditResult r = Audit(p);
            AssetRecord leftover = Find(r, "Assets/Art/LeftoverPrototype.png");

            Assert.Equal(Verdict.Unused, leftover.Verdict);
            Assert.Empty(leftover.Doubts);
            Assert.Equal(AuditConfidence.High, r.Confidence);
            Assert.True(r.CanQuarantine);
        }

        // Garbage referenced only by other garbage is still garbage.
        [Fact]
        public void Asset_referenced_only_by_an_unused_asset_is_also_unused()
        {
            string texGuid = FakeProject.Guid("dead-tex");
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity")
                .WithBuildScene("Assets/Scenes/Main.unity")
                .AddYamlAsset("Assets/Old/DeadPrefab.prefab", null, texGuid)
                .AddBinaryAsset("Assets/Old/DeadTexture.png", texGuid)
                .Build();

            AuditResult r = Audit(p);

            Assert.Equal(Verdict.Unused, Find(r, "Assets/Old/DeadPrefab.prefab").Verdict);
            Assert.Equal(Verdict.Unused, Find(r, "Assets/Old/DeadTexture.png").Verdict);
        }

        [Fact]
        public void User_protected_globs_are_honoured()
        {
            var options = new AuditOptions();
            options.ProtectedGlobs.Add("Assets/Vendor/**");

            var p = new FakeProject()
                .AddBinaryAsset("Assets/Vendor/SDK/thing.png")
                .AddBinaryAsset("Assets/Other/thing.png")
                .Build();

            AuditResult r = Audit(p, options);

            Assert.Equal(RootKind.UserProtected, Find(r, "Assets/Vendor/SDK/thing.png").RootKind);
            Assert.Equal(Verdict.Unused, Find(r, "Assets/Other/thing.png").Verdict);
        }

        [Fact]
        public void Unknown_asset_type_is_uncertain_not_unused()
        {
            var p = new FakeProject().Build();
            p.Fs.AddFile("Assets/Weird/thing.customext", "payload");
            p.Fs.AddFile("Assets/Weird/thing.customext.meta", "fileFormatVersion: 2\nguid: " + FakeProject.Guid("weird") + "\n");

            AssetRecord weird = Find(Audit(p), "Assets/Weird/thing.customext");

            Assert.Equal(Verdict.Uncertain, weird.Verdict);
            Assert.Contains(DoubtKind.UnsupportedAssetType, weird.Doubts);
        }

        [Fact]
        public void Missing_references_are_detected_and_builtins_ignored()
        {
            string ghost = FakeProject.Guid("deleted-asset");
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity", null, ghost, "0000000000000000f000000000000000")
                .WithBuildScene("Assets/Scenes/Main.unity")
                .Build();

            AuditResult r = Audit(p);

            Assert.Single(r.MissingReferences);
            Assert.Equal("Assets/Scenes/Main.unity", r.MissingReferences[0].FromPath);
            Assert.Equal(ghost, r.MissingReferences[0].MissingGuid);
        }

        [Fact]
        public void Orphan_meta_detected_but_folder_meta_is_not_an_orphan()
        {
            var p = new FakeProject()
                .AddFolder("Assets/Art")
                .AddOrphanMeta("Assets/Art/Deleted.png")
                .Build();

            AuditResult r = Audit(p);

            Assert.Contains("Assets/Art/Deleted.png.meta", r.OrphanMetaFiles);
            Assert.DoesNotContain("Assets/Art.meta", r.OrphanMetaFiles);
        }

        [Fact]
        public void Asset_without_meta_file_is_uncertain()
        {
            var p = new FakeProject().Build();
            p.Fs.AddFile("Assets/Art/NoMeta.png", "data");

            AssetRecord record = Find(Audit(p), "Assets/Art/NoMeta.png");

            Assert.Equal(Verdict.Uncertain, record.Verdict);
            Assert.Contains(DoubtKind.MissingMetaFile, record.Doubts);
        }

        [Fact]
        public void Reference_into_a_package_is_not_reported_missing()
        {
            string pkgGuid = FakeProject.Guid("pkg-asset");
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity", null, pkgGuid)
                .WithBuildScene("Assets/Scenes/Main.unity")
                .AddPackageAsset("Packages/com.vendor.tool/Runtime/thing.asset", pkgGuid)
                .Build();

            AuditResult r = Audit(p);

            Assert.Empty(r.MissingReferences);
        }

        [Fact]
        public void Importer_level_references_in_meta_files_keep_assets_alive()
        {
            // A model importer remaps materials by GUID inside the .meta, not the asset.
            string matGuid = FakeProject.Guid("remapped-material");
            var p = new FakeProject()
                .AddScene("Assets/Scenes/Main.unity", FakeProject.Guid("scene"), FakeProject.Guid("model"))
                .WithBuildScene("Assets/Scenes/Main.unity", FakeProject.Guid("scene"))
                .AddYamlAsset("Assets/Art/Remapped.mat", matGuid)
                .Build();

            p.Fs.AddFile("Assets/Art/Model.fbx", new byte[] { 1, 2, 3 });
            p.Fs.AddFile("Assets/Art/Model.fbx.meta",
                "fileFormatVersion: 2\nguid: " + FakeProject.Guid("model") +
                "\nModelImporter:\n  materials:\n    materialName: 0\n  externalObjects:\n  - first: {type: material}\n    second: {fileID: 2100000, guid: " + matGuid + ", type: 2}\n");

            AuditResult r = Audit(p);

            Assert.Equal(Verdict.Used, Find(r, "Assets/Art/Remapped.mat").Verdict);
        }
    }
}
