using System.Collections.Generic;
using BlockBurst.Game.Views;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlockBurst.Tests
{
    /// <summary>Scene và prefab đặt sẵn không được thiếu tham chiếu nào.</summary>
    public sealed class SceneWiringTests
    {
        public static Scene Open(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            return scene.isLoaded ? scene : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        public static void Close(Scene scene)
        {
            if (SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
        }

        [TestCase("Assets/_Project/Scenes/Home.unity")]
        [TestCase("Assets/_Project/Scenes/Gameplay.unity")]
        public void Scene_HasEveryReference(string path)
        {
            var scene = Open(path);
            try
            {
                var missing = new List<string>();
                var checkedCount = 0;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    Assert.IsNotNull(component, "Có script bị mất trong " + root.name);
                    if (!IsOurs(component)) continue;
                    checkedCount++;
                    Check(component, missing);
                }

                Assert.Greater(checkedCount, 0, path);
                CollectionAssert.IsEmpty(missing);
            }
            finally
            {
                Close(scene);
            }
        }

        [Test]
        public void Theme_AndItsPrefabs_HaveEveryReference()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeConfig>("Assets/_Project/Settings/ThemeConfig.asset");
            Assert.IsNotNull(theme);

            var missing = new List<string>();
            Check(theme, missing);
            foreach (var prefab in new MonoBehaviour[]
                     {
                         theme.block, theme.ball, theme.collectBox, theme.burstEffect, theme.sparkEffect, theme.impactEffect,
                         theme.glowEffect
                     })
            {
                if (prefab != null) Check(prefab, missing);
            }

            CollectionAssert.IsEmpty(missing);
        }

        static bool IsOurs(Object target) => target.GetType().Namespace?.StartsWith("BlockBurst") == true;

        static void Check(Object target, List<string> missing)
        {
            var property = new SerializedObject(target).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (property.objectReferenceValue == null)
                    missing.Add(target.name + " (" + target.GetType().Name + ")." + property.propertyPath);
            }
        }
    }
}
