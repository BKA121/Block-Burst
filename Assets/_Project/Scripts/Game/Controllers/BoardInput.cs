using BlockBurst.Core;
using BlockBurst.Game.Views;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BlockBurst.Game.Controllers
{
    /// <summary>Đổi điểm chạm trên màn hình thành block trên board.</summary>
    public static class BoardInput
    {
        /// <summary>Có cú chạm mới không nằm trên UI.</summary>
        public static bool TryGetTap(out Vector2 position)
        {
            position = default;
            if (!Input.GetMouseButtonDown(0)) return false;

            var events = EventSystem.current;
            if (events != null)
            {
                var overUi = Input.touchCount > 0
                    ? events.IsPointerOverGameObject(Input.GetTouch(0).fingerId)
                    : events.IsPointerOverGameObject();
                if (overUi) return false;
            }

            position = Input.mousePosition;
            return true;
        }

        /// <returns>Chỉ số block, hoặc <see cref="BoardState.Empty"/>.</returns>
        public static int BlockAt(Camera camera, Vector2 screen, StageLayout layout, BoardState board)
        {
            var ray = camera.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.back, new Vector3(0f, 0f, layout.TouchZ));
            if (!plane.Raycast(ray, out var distance)) return BoardState.Empty;
            return layout.TryGetCell(ray.GetPoint(distance), out var x, out var y)
                ? board.BlockAt(x, y)
                : BoardState.Empty;
        }
    }
}
