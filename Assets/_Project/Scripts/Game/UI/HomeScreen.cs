using BlockBurst.Game.App;
using BlockBurst.Game.Audio;
using BlockBurst.Game.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBurst.Game.UI
{
    /// <summary>Màn Home: level đang tới, nút Play và Settings.</summary>
    public sealed class HomeScreen : MonoBehaviour
    {
        [SerializeField] ThemeConfig theme;
        [SerializeField] LevelCatalog catalog;

        [Header("Đối tượng trong scene")]
        [SerializeField] AudioPlayer audioPlayer;
        [SerializeField] Button settingsButton;
        [SerializeField] Button playButton;
        [SerializeField] TextMeshProUGUI levelText;
        [SerializeField] TextMeshProUGUI completedText;
        [SerializeField] SettingsPopup settings;
        [SerializeField] LevelSelectPopup levels;

        float _time;

        void Start()
        {
            if (theme == null || catalog == null || catalog.Ids.Count == 0)
            {
                Debug.LogError("HomeScreen thiếu ThemeConfig hoặc danh sách level.", this);
                enabled = false;
                return;
            }

            var progress = ProgressStore.Current;
            var level = progress.CurrentLevel(catalog.Ids);
            var done = 0;
            foreach (var id in catalog.Ids)
                if (progress.IsCompleted(id)) done++;
            levelText.text = "Level " + level;
            completedText.text = "Completed " + done + " / " + LevelCatalog.TotalLevels;

            void Click() => audioPlayer.Play(theme.buttonSound);
            settingsButton.Bind(Click, () => settings.Show());
            playButton.Bind(Click, () => GameFlow.PlayLevel(level));
            levels.Initialize(Click, catalog, GameFlow.PlayLevel);
            settings.Initialize(Click, () => levels.Show(), null);
        }

        void Update()
        {
            var delta = Time.unscaledDeltaTime;
            settings.Tick(delta);
            levels.Tick(delta);
            _time += delta;
            playButton.transform.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(_time * 4f));
        }
    }
}
