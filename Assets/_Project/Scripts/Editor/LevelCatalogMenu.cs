using System.Linq;
using BlockBurst.Game.App;
using UnityEditor;
using UnityEngine;

namespace BlockBurst.EditorTools
{
    /// <summary>Lập lại danh sách level từ các file JSON. Chạy sau khi thêm hoặc xóa file level.</summary>
    public static class LevelCatalogMenu
    {
        const string CatalogPath = "Assets/_Project/Settings/LevelCatalog.asset";
        const string LevelsFolder = "Assets/_Project/Levels";

        [MenuItem("BlockBurst/Refresh Level Catalog", priority = 10)]
        public static void Refresh()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                Debug.LogError("[BlockBurst] Không thấy " + CatalogPath);
                return;
            }
            catalog.files = AssetDatabase.FindAssets("t:TextAsset", new[] { LevelsFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".json"))
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[BlockBurst] Danh sách có " + catalog.files.Length + " level.");
        }
    }
}
