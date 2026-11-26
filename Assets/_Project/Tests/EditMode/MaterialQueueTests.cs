using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlockBurst.Tests
{
    public sealed class MaterialQueueTests
    {
        /// <summary>
        /// Material không ghi độ sâu mà vẽ cùng hàng với vật đặc sẽ bị vật vẽ sau đè mất.
        /// Thứ tự vẽ trên điện thoại khác trong Editor nên lỗi chỉ lộ ra trên máy.
        /// </summary>
        [Test]
        public void MaterialsWithoutDepthWrite_AreDrawnAfterSolidObjects()
        {
            var wrong = new List<string>();
            var checkedCount = 0;
            var paths = AssetDatabase.GetDependencies(new[]
            {
                "Assets/_Project/Scenes/Home.unity", "Assets/_Project/Scenes/Gameplay.unity",
                "Assets/_Project/Settings/ThemeConfig.asset"
            }, true);

            foreach (var path in paths)
            {
                if (!path.EndsWith(".mat")) continue;
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || !material.HasProperty("_ZWrite")) continue;
                checkedCount++;
                if (material.GetFloat("_ZWrite") < 0.5f && material.renderQueue <= (int)RenderQueue.GeometryLast)
                    wrong.Add(path + " (queue " + material.renderQueue + ")");
            }

            Assert.Greater(checkedCount, 0);
            CollectionAssert.IsEmpty(wrong);
        }
    }
}
