using System.IO;
using BlockBurst.Game.Views;
using UnityEditor;
using UnityEngine;

namespace BlockBurst.EditorTools
{
    /// <summary>
    /// Chuyển qua lại giữa bộ màu hiện tại của dự án và bộ màu theo game gốc.
    /// Trước khi chuyển, trạng thái đang dùng được lưu lại vào bộ của nó, nên chỉnh sửa không bị mất.
    /// Bộ đang chọn cũng là bộ được build vào APK.
    /// </summary>
    public static class ColorPaletteMenu
    {
        const string ThemePath = "Assets/_Project/Settings/ThemeConfig.asset";
        const string CurrentPath = "Assets/_Project/Settings/Palettes/Palette_Current.asset";
        const string OriginalPath = "Assets/_Project/Settings/Palettes/Palette_Original.asset";
        const string CurrentItem = "BlockBurst/Colors/Current";
        const string OriginalItem = "BlockBurst/Colors/Original Game";

        [MenuItem(CurrentItem, priority = 30)]
        public static void UseCurrent() => Switch(CurrentPath, OriginalPath);

        [MenuItem(OriginalItem, priority = 31)]
        public static void UseOriginal() => Switch(OriginalPath, CurrentPath);

        // Đánh dấu bộ đang dùng trên menu.
        [MenuItem(CurrentItem, true)]
        static bool CheckCurrent() => Check(CurrentItem, CurrentPath);

        [MenuItem(OriginalItem, true)]
        static bool CheckOriginal() => Check(OriginalItem, OriginalPath);

        static bool Check(string item, string path)
        {
            var palette = AssetDatabase.LoadAssetAtPath<ColorPalette>(path);
            Menu.SetChecked(item, palette != null && palette.active);
            return palette != null && !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        static void Switch(string targetPath, string otherPath)
        {
            var target = AssetDatabase.LoadAssetAtPath<ColorPalette>(targetPath);
            var other = AssetDatabase.LoadAssetAtPath<ColorPalette>(otherPath);
            var theme = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemePath);
            if (target == null || other == null || theme == null)
            {
                Debug.LogError("[BlockBurst] Thiếu bộ màu hoặc ThemeConfig.");
                return;
            }
            if (target.active)
            {
                Debug.Log("[BlockBurst] Đang dùng bộ màu " + target.name + " rồi.");
                return;
            }

            // Ghi chỉnh sửa chưa lưu của riêng các asset thuộc bộ màu, rồi cất trạng thái đang dùng vào bộ của nó.
            // Không lưu cả project: Editor có thể đang giữ bản cũ của material khác và ghi đè lên file.
            Save(theme);
            foreach (var material in other.materials) Save(material);
            if (other.active)
            {
                other.colors = (ColorSet[])theme.colors.Clone();
                Directory.CreateDirectory(other.folder);
                foreach (var material in other.materials)
                {
                    var path = AssetDatabase.GetAssetPath(material);
                    File.Copy(path, Snapshot(other, path), true);
                }
            }

            foreach (var material in target.materials)
            {
                var path = AssetDatabase.GetAssetPath(material);
                var saved = Snapshot(target, path);
                if (!File.Exists(saved)) continue;
                File.Copy(saved, path, true);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            theme.colors = (ColorSet[])target.colors.Clone();

            target.active = true;
            other.active = false;
            EditorUtility.SetDirty(theme);
            EditorUtility.SetDirty(target);
            EditorUtility.SetDirty(other);
            Save(theme);
            Save(target);
            Save(other);
            Debug.Log("[BlockBurst] Đã chuyển sang bộ màu " + target.name + ".");
        }

        static void Save(Object asset) => AssetDatabase.SaveAssetIfDirty(asset);

        static string Snapshot(ColorPalette palette, string materialPath) =>
            palette.folder + "/" + AssetDatabase.AssetPathToGUID(materialPath) + ".txt";
    }
}
