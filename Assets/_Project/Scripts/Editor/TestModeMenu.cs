using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BlockBurst.EditorTools
{
    /// <summary>Bật tắt chế độ test (mở sẵn mọi level). Bản phát hành phải tắt.</summary>
    public static class TestModeMenu
    {
        const string Define = "BB_TEST_MODE";

        [MenuItem("BlockBurst/Toggle Test Mode", priority = 20)]
        public static void Toggle()
        {
            var enable = !IsOn(NamedBuildTarget.Android);
            Set(NamedBuildTarget.Android, enable);
            Set(NamedBuildTarget.Standalone, enable);
            AssetDatabase.SaveAssets();
            Debug.Log("[BlockBurst] Test mode " + (enable ? "ON" : "OFF"));
        }

        static bool IsOn(NamedBuildTarget target)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out var defines);
            return System.Array.IndexOf(defines, Define) >= 0;
        }

        static void Set(NamedBuildTarget target, bool enabled)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out var current);
            var defines = new List<string>(current);
            defines.Remove(Define);
            if (enabled) defines.Add(Define);
            PlayerSettings.SetScriptingDefineSymbols(target, defines.ToArray());
        }
    }
}
