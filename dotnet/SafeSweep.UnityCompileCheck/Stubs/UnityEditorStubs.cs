using System;
using UnityEngine;

namespace UnityEditor
{
    public class EditorWindow : ScriptableObject
    {
        public Vector2 minSize { get; set; }
        public GUIContent titleContent { get; set; }
        public void Show() { }
        public void Repaint() { }
        public static T GetWindow<T>(bool utility, string title, bool focus) where T : EditorWindow
        {
            return default(T);
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItem : Attribute
    {
        public MenuItem(string itemName) { }
        public MenuItem(string itemName, bool isValidateFunction) { }
        public MenuItem(string itemName, bool isValidateFunction, int priority) { }
    }

    public enum MessageType { None, Info, Warning, Error }

    public static class EditorStyles
    {
        public static GUIStyle label { get { return null; } }
        public static GUIStyle boldLabel { get { return null; } }
        public static GUIStyle miniLabel { get { return null; } }
        public static GUIStyle miniBoldLabel { get { return null; } }
        public static GUIStyle wordWrappedMiniLabel { get { return null; } }
        public static GUIStyle helpBox { get { return null; } }
        public static GUIStyle toolbar { get { return null; } }
        public static GUIStyle toolbarButton { get { return null; } }
        public static GUIStyle miniButton { get { return null; } }
        public static GUIStyle miniButtonLeft { get { return null; } }
        public static GUIStyle miniButtonRight { get { return null; } }
    }

    public static class EditorGUILayout
    {
        public static void BeginHorizontal(params GUILayoutOption[] options) { }
        public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options) { }
        public static void EndHorizontal() { }
        public static void BeginVertical(params GUILayoutOption[] options) { }
        public static void BeginVertical(GUIStyle style, params GUILayoutOption[] options) { }
        public static void EndVertical() { }
        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options) { return scrollPosition; }
        public static void EndScrollView() { }
        public static void Space() { }
        public static void HelpBox(string message, MessageType type) { }
        public static void LabelField(string label, params GUILayoutOption[] options) { }
        public static void LabelField(string label, GUIStyle style, params GUILayoutOption[] options) { }
        public static bool Toggle(bool value, params GUILayoutOption[] options) { return value; }
        public static string TextArea(string text, params GUILayoutOption[] options) { return text; }
        public static string TextField(string text, params GUILayoutOption[] options) { return text; }
    }

    public static class EditorGUI
    {
        public struct DisabledScope : IDisposable
        {
            public DisabledScope(bool disabled) { }
            public void Dispose() { }
        }
    }

    public static class EditorGUIUtility
    {
        public static void PingObject(UnityEngine.Object obj) { }
    }

    public static class EditorUtility
    {
        public static void DisplayProgressBar(string title, string info, float progress) { }
        public static void ClearProgressBar() { }
        public static bool DisplayDialog(string title, string message, string ok) { return false; }
        public static bool DisplayDialog(string title, string message, string ok, string cancel) { return false; }
        public static void RevealInFinder(string path) { }
        public static string SaveFilePanel(string title, string directory, string defaultName, string extension) { return null; }
    }

    public static class AssetDatabase
    {
        public static string[] GetDependencies(string pathName, bool recursive) { return new string[0]; }
        public static string AssetPathToGUID(string path) { return null; }
        public static T LoadAssetAtPath<T>(string assetPath) where T : UnityEngine.Object { return null; }
        public static void Refresh() { }
    }

    public static class EditorPrefs
    {
        public static string GetString(string key, string defaultValue) { return defaultValue; }
        public static void SetString(string key, string value) { }
    }

    public static class PlayerSettings
    {
        public static string productName { get { return "Project"; } set { } }
    }

    public static class EditorApplication
    {
        public static void Exit(int returnValue) { }
    }
}
