using BlockBurst.Game.Views;
using NUnit.Framework;
using UnityEngine;

namespace BlockBurst.Tests
{
    public sealed class CameraRigTests
    {
        const float DesignAspect = 1080f / 2400f;
        GameObject _host;
        Camera _camera;
        CameraRig _rig;

        [SetUp]
        public void Create()
        {
            _host = new GameObject("camera");
            _camera = _host.AddComponent<Camera>();
            _camera.nearClipPlane = 1f;
            _camera.farClipPlane = 200f;
            _camera.fieldOfView = 19.6f;
            _host.transform.SetPositionAndRotation(new Vector3(0f, -7.4f, -73f), Quaternion.Euler(-15f, 0f, 0f));
            _rig = _host.AddComponent<CameraRig>();
        }

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(_host);

        Ray View(float aspect, float x, float y)
        {
            _camera.aspect = aspect;
            _rig.Apply();
            return _camera.ViewportPointToRay(new Vector3(x, y, 0f));
        }

        static void Same(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Angle(expected, actual), 0.05f);

        [Test]
        public void NeverChangesWhatWasSetByHand()
        {
            var position = _host.transform.position;
            var rotation = _host.transform.rotation;

            View(0.5625f, 0.5f, 0.5f);
            View(0.4f, 0.5f, 0.5f);

            Assert.AreEqual(position, _host.transform.position);
            Assert.AreEqual(rotation, _host.transform.rotation);
            Assert.AreEqual(19.6f, _camera.fieldOfView, 0.0001f);
        }

        [Test]
        public void TallerScreen_KeepsWidthAndBottomEdge()
        {
            var left = View(DesignAspect, 0f, 0f).direction;
            var right = View(DesignAspect, 1f, 0f).direction;

            Same(left, View(0.4f, 0f, 0f).direction);
            Same(right, View(0.4f, 1f, 0f).direction);
        }

        [Test]
        public void WiderScreen_KeepsBottomEdgeAndMostOfTheHeight()
        {
            var bottom = View(DesignAspect, 0.5f, 0f).direction;
            var kept = View(DesignAspect, 0.5f, 0.833f).direction;

            Same(bottom, View(0.5625f, 0.5f, 0f).direction);
            Same(kept, View(0.5625f, 0.5f, 1f).direction);
        }

        [Test]
        public void TapRay_MatchesWhatIsDrawn()
        {
            _camera.aspect = 0.5625f;
            _rig.Apply();
            var point = new Vector3(2.5f, 12f, 0f);

            var ray = _camera.ScreenPointToRay(_camera.WorldToScreenPoint(point));

            Assert.Less(Vector3.Cross(ray.direction, point - ray.origin).magnitude, 0.01f);
        }
    }
}
