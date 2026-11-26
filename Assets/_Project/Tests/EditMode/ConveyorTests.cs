using BlockBurst.Core;
using BlockBurst.Game.Views;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlockBurst.Tests
{
    /// <summary>Kiểm tra băng chuyền đang đặt trong scene Gameplay.</summary>
    public sealed class ConveyorTests
    {
        Scene _scene;
        StageLayout _layout;
        ConveyorView _conveyor;
        Transform[] _slots;

        [SetUp]
        public void OpenScene()
        {
            _scene = SceneWiringTests.Open("Assets/_Project/Scenes/Gameplay.unity");
            foreach (var root in _scene.GetRootGameObjects())
            {
                if (_layout == null) _layout = root.GetComponentInChildren<StageLayout>();
                if (_conveyor == null) _conveyor = root.GetComponentInChildren<ConveyorView>();
            }
            var list = new SerializedObject(_conveyor).FindProperty("slots");
            _slots = new Transform[list.arraySize];
            for (var i = 0; i < _slots.Length; i++)
                _slots[i] = (Transform)list.GetArrayElementAtIndex(i).objectReferenceValue;
        }

        [TearDown]
        public void CloseScene() => SceneWiringTests.Close(_scene);

        [Test]
        public void Slots_RunThroughTheirPlacedPositions()
        {
            var homes = System.Array.ConvertAll(_slots, s => s.position);
            _conveyor.Initialize(new SimConfig());

            for (var i = 0; i < _slots.Length; i++)
                Assert.Less(Vector3.Distance(homes[i], _slots[i].position), 0.001f, "Đứng yên: chỗ " + i);

            _conveyor.Tick(0f, 0.5f, 0);
            for (var i = 0; i < _slots.Length; i++)
            {
                var middle = (homes[i] + homes[(i + 1) % homes.Length]) * 0.5f;
                Assert.Less(Vector3.Distance(middle, _slots[i].position), 0.2f, "Nửa nhịp: chỗ " + i);
            }

            _conveyor.Tick(0f, 0.999f, 0);
            for (var i = 0; i < _slots.Length; i++)
                Assert.Less(Vector3.Distance(homes[(i + 1) % homes.Length], _slots[i].position), 0.01f,
                    "Hết nhịp: chỗ " + i);
        }

        [Test]
        public void PickSlots_AreTheBottomSlotsNearestEachColumn()
        {
            var config = new SimConfig();
            var middle = 0f;
            foreach (var slot in _slots) middle += slot.position.y / _slots.Length;

            for (var column = 0; column < config.ColumnCount; column++)
            {
                var x = _layout.BoxPosition(column, config.ColumnCount, 0).x;
                var best = -1;
                var bestDistance = float.MaxValue;
                for (var i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i].position.y > middle) continue;
                    var distance = Mathf.Abs(_slots[i].position.x - x);
                    if (distance >= bestDistance) continue;
                    best = i;
                    bestDistance = distance;
                }

                Assert.AreEqual(config.PickSlots[column], best, "Cột " + column);
            }
        }
    }
}
