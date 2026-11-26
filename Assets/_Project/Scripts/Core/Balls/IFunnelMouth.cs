namespace BlockBurst.Core
{
    /// <summary>
    /// Miệng phễu thật: cho biết quả nào đang ở đó, sẵn sàng rơi xuống băng.
    /// Game gắn vào để vật lý quyết định thứ tự bóng; không gắn thì phễu tự tính theo thời gian rơi.
    /// </summary>
    public interface IFunnelMouth
    {
        /// <summary>Id quả đang chờ ở miệng phễu, nếu có.</summary>
        bool TryGetBall(out int ballId);
    }
}
