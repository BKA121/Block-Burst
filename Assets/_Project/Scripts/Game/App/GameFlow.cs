using UnityEngine.SceneManagement;

namespace BlockBurst.Game.App
{
    /// <summary>Chuyển giữa hai scene và nhớ level được chọn.</summary>
    public static class GameFlow
    {
        public const string HomeScene = "Home";
        public const string GameplayScene = "Gameplay";

        /// <summary>0 nghĩa là chưa chọn: dùng level đang tới.</summary>
        public static int SelectedLevel { get; private set; }

        public static void PlayLevel(int id)
        {
            SelectedLevel = id;
            SceneManager.LoadScene(GameplayScene);
        }

        public static void GoHome()
        {
            SelectedLevel = 0;
            SceneManager.LoadScene(HomeScene);
        }
    }
}
