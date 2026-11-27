using BlockBurst.Core;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Số đo của màn chơi, chỉnh trong Inspector. Chọn đối tượng Stage để thấy khung vẽ trong Scene view.
    /// Màn chơi nằm trên mặt phẳng XY, mặt trước hướng về -Z.
    /// </summary>
    public sealed class StageLayout : MonoBehaviour
    {
        [Header("Board")]
        [Tooltip("Cạnh một ô của board 7x8")]
        [SerializeField] float baseCell = 1.4f;
        [Tooltip("Board cỡ khác được thu vào cùng vùng của số cột, số hàng này")]
        [SerializeField] Vector2Int fullBoard = new Vector2Int(7, 8);
        [SerializeField] float boardTop = 17.95f;
        [Tooltip("Cỡ ô nền so với cạnh ô")]
        [SerializeField] float tileFill = 0.93f;
        [SerializeField] float tileZ = 0.9f;
        [SerializeField] float blockZ = 0.2f;
        [Tooltip("Mặt phẳng nhận cú chạm")]
        [SerializeField] float touchZ = -0.1f;

        [Header("Bóng rơi vào phễu (thành phễu là đối tượng FunnelWalls)")]
        [Tooltip("Độ sâu khi bóng rơi, âm là gần camera hơn, để bóng ở trước block")]
        [SerializeField] float fallZ = -0.5f;
        [Tooltip("Cỡ bóng khi tuôn ra, rơi và lăn trong phễu, so với prefab")]
        [SerializeField] float fallingBallScale = 1.7f;
        [Tooltip("Cỡ bóng trên băng chuyền, so với prefab")]
        [SerializeField] float beltBallScale = 1.9f;
        [Tooltip("Khoảng cách ngang giữa các quả khi tuôn ra khỏi block")]
        [SerializeField] float burstSpacing = 0.3f;
        [Tooltip("Cửa đáy cổ phễu, code đặt sát bóng trên băng ngay bên dưới")]
        [SerializeField] Transform funnelGate;
        [Tooltip("Quả chờ ở miệng lún vào quả dưới băng chừng này, để trông như tựa lên nhau")]
        [SerializeField] float mouthPress = 0.01f;
        [Tooltip("Lực nảy khi quả chờ ở miệng cọ vào bóng trên băng: ngang, dọc")]
        [SerializeField] Vector2 rubImpulse = new Vector2(0.8f, 1.2f);
        [Tooltip("Tốc độ các quả trên miệng tụt xuống khi miệng vừa trống")]
        [SerializeField] float neckDropSpeed = 5f;
        [Tooltip("Thời gian rơi từ miệng phễu xuống băng, tính bằng giây")]
        [SerializeField] float dropSeconds = 0.09f;
        [Tooltip("Tốc độ đi lên lớn nhất của bóng trong phễu, để bóng không bị bật lên khi chèn nhau")]
        [SerializeField] float maxRiseSpeed = 0.3f;

        [Header("Cột hộp (rãnh hộp là đối tượng riêng trong scene)")]
        [SerializeField] float columnSpacing = 2.2f;
        [Tooltip("Hộp hàng đầu, tính tại giữa màn hình")]
        [SerializeField] Vector3 frontBox = new Vector3(0f, 1.71f, -0.69f);
        [Tooltip("Mỗi hàng sau cách hàng trước một đoạn này")]
        [SerializeField] Vector3 boxStep = new Vector3(0f, -0.91f, -0.43f);
        [Tooltip("Thời gian bóng nhảy từ băng chuyền vào lỗ hộp, tính bằng giây")]
        [SerializeField] float boxFlySeconds = 0.22f;
        [Tooltip("Thời gian hộp đầy phình lên trước khi biến mất")]
        [SerializeField] float boxGrowSeconds = 0.12f;
        [Tooltip("Thời gian hộp co mất sau khi phình")]
        [SerializeField] float boxShrinkSeconds = 0.06f;
        [Tooltip("Cỡ lớn nhất khi hộp phình, so với cỡ thường")]
        [SerializeField] float boxPopScale = 1.2f;

        public float BoxFlySeconds => Mathf.Max(0.01f, boxFlySeconds);
        public float BoxGrowSeconds => Mathf.Max(0.01f, boxGrowSeconds);
        public float BoxShrinkSeconds => Mathf.Max(0.01f, boxShrinkSeconds);
        public float BoxPopScale => boxPopScale;

        public int Columns { get; private set; }
        public int Rows { get; private set; }
        public float CellSize { get; private set; }
        public float Left { get; private set; }
        public float Top { get; private set; }

        public float TileSize => CellSize * tileFill;
        public float TileZ => tileZ;
        public float TouchZ => touchZ;
        public float FallZ => fallZ;
        public float FallingBallScale => fallingBallScale;
        public float BeltBallScale => beltBallScale;
        public float BurstSpacing => burstSpacing;
        public Transform FunnelGate => funnelGate;
        public float MouthPress => mouthPress;
        public Vector2 RubImpulse => rubImpulse;
        public float NeckDropSpeed => neckDropSpeed;
        public float DropSeconds => dropSeconds;
        public float MaxRiseSpeed => maxRiseSpeed;

        /// <summary>Đặt cỡ board theo level.</summary>
        public void Configure(int columns, int rows)
        {
            Columns = columns;
            Rows = rows;
            CellSize = baseCell * Mathf.Min(1f, Mathf.Min((float)fullBoard.x / columns, (float)fullBoard.y / rows));
            Left = -columns * CellSize * 0.5f;
            Top = boardTop - (fullBoard.y * baseCell - rows * CellSize) * 0.5f;
        }

        /// <summary>Tâm của vùng w×h ô có góc trên trái tại (x, y), ở độ sâu của block. Hàng 0 ở trên cùng.</summary>
        public Vector3 CellCenter(int x, int y, int w = 1, int h = 1) => CellCenterAt(x, y, w, h, blockZ);

        public Vector3 CellCenterAt(int x, int y, int w, int h, float z) =>
            new Vector3(Left + (x + w * 0.5f) * CellSize, Top - (y + h * 0.5f) * CellSize, z);

        public bool TryGetCell(Vector3 world, out int x, out int y)
        {
            x = Mathf.FloorToInt((world.x - Left) / CellSize);
            y = Mathf.FloorToInt((Top - world.y) / CellSize);
            return x >= 0 && y >= 0 && x < Columns && y < Rows;
        }

        /// <summary>Vị trí hộp thứ <paramref name="depth"/> của một cột (0 là hộp đang hoạt động).</summary>
        public Vector3 BoxPosition(int column, int columnCount, float depth) =>
            frontBox + boxStep * depth + Vector3.right * ((column - (columnCount - 1) * 0.5f) * columnSpacing);

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            // Lưới board đầy đủ.
            Gizmos.color = Color.white;
            var width = fullBoard.x * baseCell;
            var height = fullBoard.y * baseCell;
            for (var x = 0; x <= fullBoard.x; x++)
            {
                var px = -width * 0.5f + x * baseCell;
                Gizmos.DrawLine(new Vector3(px, boardTop, blockZ), new Vector3(px, boardTop - height, blockZ));
            }
            for (var y = 0; y <= fullBoard.y; y++)
            {
                var py = boardTop - y * baseCell;
                Gizmos.DrawLine(new Vector3(-width * 0.5f, py, blockZ), new Vector3(width * 0.5f, py, blockZ));
            }

            var config = new SimConfig();
            // Ba hàng hộp đầu của mỗi cột.
            Gizmos.color = Color.green;
            for (var column = 0; column < config.ColumnCount; column++)
            for (var depth = 0; depth < 3; depth++)
                Gizmos.DrawWireCube(BoxPosition(column, config.ColumnCount, depth), new Vector3(2f, 0.8f, 0.1f));
        }
#endif
    }
}
