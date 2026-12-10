// Stub declarations of the Unity API surface the SafeSweep editor layer uses.
//
// This container has no Unity Editor, and "a single compilation error causes
// rejection" is the most commonly reported Asset Store rejection cause. Compiling
// the real editor sources against these stubs catches typos, wrong signatures and
// missing usings before submission.
//
// Signatures are transcribed to match Unity's public API. They are never shipped:
// this project exists only to type-check, and Unity's own assemblies are used in
// the Editor.
using System;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
    }

    public class ScriptableObject : Object { }

    public struct Vector2
    {
        public float x;
        public float y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }

    public class GUIStyle { }

    public class GUIContent
    {
        public GUIContent() { }
        public GUIContent(string text) { }
    }

    public sealed class GUILayoutOption { }

    public static class Application
    {
        public static string dataPath { get { return "/project/Assets"; } }
    }

    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
        public static void LogError(object message) { }
    }

    public static class GUILayout
    {
        public static bool Button(string text, params GUILayoutOption[] options) { return false; }
        public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options) { return false; }
        public static void Label(string text, params GUILayoutOption[] options) { }
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options) { }
        public static void FlexibleSpace() { }
        public static void Space(float pixels) { }
        public static int Toolbar(int selected, string[] texts, params GUILayoutOption[] options) { return selected; }
        public static GUILayoutOption Width(float width) { return null; }
        public static GUILayoutOption Height(float height) { return null; }
        public static GUILayoutOption MinWidth(float minWidth) { return null; }
        public static GUILayoutOption MinHeight(float minHeight) { return null; }
    }
}
