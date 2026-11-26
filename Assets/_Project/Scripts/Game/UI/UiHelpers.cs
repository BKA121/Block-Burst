using System;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    public static class UiHelpers
    {
        /// <summary>Gắn việc cho nút: phát tiếng bấm rồi làm việc của nút.</summary>
        public static void Bind(this Button button, Action click, Action action) =>
            button.onClick.AddListener(() =>
            {
                click?.Invoke();
                action?.Invoke();
            });

        /// <summary>Đổi điểm trên màn hình thành tọa độ tính từ tâm của một vùng UI.</summary>
        public static bool TryGetPoint(RectTransform area, Vector2 screen, out Vector2 point)
        {
            var canvas = area.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var found = RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, camera, out var local);
            point = local - area.rect.center;
            return found;
        }
    }
}
