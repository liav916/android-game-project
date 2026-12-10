#!/usr/bin/env python3
"""
Generates a realistic Unity project on disk for end-to-end verification.

Deliberately includes every trap that has been reported to break competing
cleanup tools: a URP pipeline asset wired only through ProjectSettings, a
disabled build scene, assets loaded by string from code, a shader used via
Shader.Find, baked-lighting style references, a broken reference and an
orphaned .meta file.
"""
import hashlib
import os
import sys


def guid(name):
    return hashlib.md5(name.encode()).hexdigest()


class Project:
    def __init__(self, root):
        self.root = root
        self.build_scenes = []
        self.settings_refs = []
        self.serialization_mode = 2

    def write(self, rel, content):
        path = os.path.join(self.root, rel)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        mode = 'wb' if isinstance(content, bytes) else 'w'
        with open(path, mode) as fh:
            fh.write(content)

    def meta(self, rel, g, importer='TextureImporter', bundle=''):
        self.write(rel + '.meta',
                   "fileFormatVersion: 2\nguid: %s\n%s:\n"
                   "  externalObjects: {}\n  serializedVersion: 2\n"
                   "  assetBundleName: %s\n  assetBundleVariant: \n" % (g, importer, bundle))

    def binary(self, rel, g=None, bundle='', size=2048):
        g = g or guid(rel)
        self.write(rel, b'\x89PNG\r\n\x1a\n' + bytes((i * 7) % 251 for i in range(size)))
        self.meta(rel, g, 'TextureImporter', bundle)
        return g

    def yaml(self, rel, g=None, refs=(), importer='NativeFormatImporter'):
        g = g or guid(rel)
        body = ["%YAML 1.1", "%TAG !u! tag:unity3d.com,2011:", "--- !u!1 &100000",
                "GameObject:", "  m_ObjectHideFlags: 0", "--- !u!114 &100001",
                "MonoBehaviour:", "  m_ObjectHideFlags: 0"]
        for r in refs:
            body.append("  m_Ref: {fileID: 2800000, guid: %s, type: 3}" % r)
        self.write(rel, "\n".join(body) + "\n")
        self.meta(rel, g, importer)
        return g

    def script(self, rel, src, g=None):
        g = g or guid(rel)
        self.write(rel, src)
        self.meta(rel, g, 'MonoImporter')
        return g

    def shader(self, rel, declared, g=None):
        g = g or guid(rel)
        self.write(rel, 'Shader "%s"\n{\n  SubShader { Pass { } }\n}\n' % declared)
        self.meta(rel, g, 'ShaderImporter')
        return g

    def folder(self, rel):
        os.makedirs(os.path.join(self.root, rel), exist_ok=True)
        self.meta(rel, guid(rel), 'DefaultImporter')

    def finish(self):
        lines = ["%YAML 1.1", "%TAG !u! tag:unity3d.com,2011:", "--- !u!1045 &1",
                 "EditorBuildSettings:", "  serializedVersion: 2", "  m_Scenes:"]
        for path, g, enabled in self.build_scenes:
            lines += ["  - enabled: %d" % (1 if enabled else 0),
                      "    path: %s" % path,
                      "    guid: %s" % g]
        self.write('ProjectSettings/EditorBuildSettings.asset', "\n".join(lines) + "\n")

        self.write('ProjectSettings/EditorSettings.asset',
                   "%%YAML 1.1\n--- !u!159 &1\nEditorSettings:\n  m_SerializationMode: %d\n"
                   % self.serialization_mode)

        gs = ["%YAML 1.1", "--- !u!30 &1", "GraphicsSettings:", "  serializedVersion: 13"]
        for g in self.settings_refs:
            gs.append("  m_CustomRenderPipeline: {fileID: 11400000, guid: %s, type: 2}" % g)
        self.write('ProjectSettings/GraphicsSettings.asset', "\n".join(gs) + "\n")
        self.write('ProjectSettings/ProjectVersion.txt', "m_EditorVersion: 2022.3.40f1\n")
        self.write('Packages/manifest.json', '{\n  "dependencies": {}\n}\n')


def build(root, serialization_mode=2):
    p = Project(root)
    p.serialization_mode = serialization_mode

    # --- a real content chain: scene -> prefab -> material -> texture
    tex = p.binary('Assets/Art/Hero_Albedo.png', size=4096)
    mat = p.yaml('Assets/Art/Hero.mat', refs=[tex])
    prefab = p.yaml('Assets/Prefabs/Hero.prefab', refs=[mat])
    main = p.yaml('Assets/Scenes/Main.unity', refs=[prefab])
    p.build_scenes.append(('Assets/Scenes/Main.unity', main, True))

    # --- URP: pipeline asset reachable ONLY through ProjectSettings
    renderer = p.yaml('Assets/Settings/ForwardRenderer.asset')
    pipeline = p.yaml('Assets/Settings/UniversalRP-HighQuality.asset', refs=[renderer])
    p.settings_refs.append(pipeline)

    # --- a scene present but disabled in the build: genuinely dead
    p.yaml('Assets/Scenes/OldPrototype.unity', guid('oldproto'))
    p.build_scenes.append(('Assets/Scenes/OldPrototype.unity', guid('oldproto'), False))

    # --- a scene loaded by name from code: must NOT be called unused
    p.yaml('Assets/Scenes/Level2.unity')

    # --- Resources and StreamingAssets always ship
    p.yaml('Assets/Resources/Enemies/Goblin.prefab')
    p.write('Assets/StreamingAssets/config.json', '{\n  "difficulty": "normal"\n}\n')
    p.meta('Assets/StreamingAssets/config.json', guid('Assets/StreamingAssets/config.json'), 'TextScriptImporter')

    # --- a texture referenced only by a string literal in code
    p.binary('Assets/Art/Characters/Troll.png')

    # --- a shader only ever found via Shader.Find
    p.shader('Assets/Shaders/Water_v3.shader', 'Custom/Ocean/Water')

    # --- an AssetBundle-labelled asset
    p.binary('Assets/Bundles/Banner.png', bundle='promo')

    # --- plug-ins and build configuration
    p.binary('Assets/Plugins/Android/analytics.aar')
    p.write('Assets/Scripts/Game.asmdef', '{\n  "name": "Game"\n}\n')
    p.meta('Assets/Scripts/Game.asmdef', guid('asmdef'), 'AssemblyDefinitionImporter')

    # --- genuine garbage: nothing references these at all
    p.binary('Assets/Art/Unused/LeftoverConcept.png', size=8192)
    p.binary('Assets/Art/Unused/OldLogo.png', size=6144)
    dead_tex = p.binary('Assets/Art/Unused/DeadChain_Texture.png', size=3072)
    p.yaml('Assets/Art/Unused/DeadChain_Material.mat', refs=[dead_tex])

    # --- a broken reference to an asset that no longer exists
    p.yaml('Assets/Prefabs/BrokenRef.prefab', refs=[guid('deleted-long-ago')])
    p.build_scenes.append(('Assets/Prefabs/BrokenRef.prefab', guid('Assets/Prefabs/BrokenRef.prefab'), True))

    # --- code that loads assets dynamically
    p.folder('Assets/Scripts')
    p.script('Assets/Scripts/Spawner.cs', '''using UnityEngine;

public class Spawner : MonoBehaviour
{
    // Loaded by name: no serialized reference exists anywhere.
    void SpawnGoblin() { Resources.Load<GameObject>("Enemies/Goblin"); }

    void SpawnTroll() { var t = Resources.Load<Texture2D>("Troll"); }

    void Water() { GetComponent<Renderer>().material.shader = Shader.Find("Custom/Ocean/Water"); }

    void Next() { UnityEngine.SceneManagement.SceneManager.LoadScene("Level2"); }

    // A commented-out load must NOT create a false positive.
    // Resources.Load("OldLogo");
}
''')

    # --- an orphaned .meta whose asset was deleted outside Unity
    p.meta('Assets/Art/DeletedByHand.png', guid('deleted-by-hand'))

    p.finish()
    return p


if __name__ == '__main__':
    root = sys.argv[1]
    mode = int(sys.argv[2]) if len(sys.argv) > 2 else 2
    build(root, mode)
    print("generated Unity fixture project at " + root)
