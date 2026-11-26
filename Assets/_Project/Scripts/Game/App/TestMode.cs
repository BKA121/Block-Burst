namespace BlockBurst.Game.App
{
    public static class TestMode
    {
        /// <summary>Bật bằng scripting define BB_TEST_MODE: mở mọi level đã làm.</summary>
        public static bool Enabled
        {
            get
            {
#if BB_TEST_MODE
                return true;
#else
                return false;
#endif
            }
        }
    }
}
