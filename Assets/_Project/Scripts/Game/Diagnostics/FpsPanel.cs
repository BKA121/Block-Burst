using System.Text;
using BlockBurst.Game.Pooling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BlockBurst.Game.Diagnostics
{
    /// <summary>
    /// Bảng FPS dùng khi đo hiệu năng, mặc định tắt. Muốn hiện ở mọi scene thì thêm BB_SHOW_FPS vào
    /// Project Settings > Player > Scripting Define Symbols.
    /// </summary>
    public sealed class FpsPanel : MonoBehaviour
    {
        const float RefreshSeconds = 0.5f;
        const float WarmUpSeconds = 2f;
        const float ResumeSkipSeconds = 1f;
        const float MaxSkipStep = 0.1f;

        readonly FrameStats _stats = new FrameStats();
        readonly StringBuilder _builder = new StringBuilder(256);
        Text _text;
        Text _short;
        RectTransform _details;
        float _skip = WarmUpSeconds;
        float _sinceRefresh;
        int _recentFrames;
        float _recentSeconds;

#if BB_SHOW_FPS
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void CreateOnStart() => Create();
#endif

        public static FpsPanel Create()
        {
            var go = new GameObject("FpsPanel");
            DontDestroyOnLoad(go);
            var panel = go.AddComponent<FpsPanel>();
            panel.Build();
            return panel;
        }

        // Thu gọn thành một ô nhỏ cạnh banner để không che nút của game; chạm vào để mở chi tiết.
        void Build()
        {
            var safe = DebugUi.CreateCanvas(gameObject, 1000);
            DebugUi.EnsureEventSystem();

            var toggle = DebugUi.CreateButton(safe, "FPS", new Vector2(0f, 1f), new Vector2(40f, -215f),
                new Vector2(150f, 70f), Toggle);
            toggle.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
            _short = toggle.GetComponentInChildren<Text>();
            _short.fontSize = 32;

            _details = DebugUi.CreateRect("Details", safe);
            DebugUi.Place(_details, new Vector2(0f, 1f), new Vector2(40f, -295f), new Vector2(500f, 250f));
            var background = _details.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.7f);
            background.raycastTarget = false;

            _text = DebugUi.CreateText(_details, 32, TextAnchor.UpperLeft);
            DebugUi.Place(_text.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(470f, 230f));
            _text.text = "Measuring...";

            DebugUi.CreateButton(_details, "Reset", new Vector2(1f, 0f), new Vector2(-12f, 12f),
                new Vector2(150f, 70f), ResetStats);
            _details.gameObject.SetActive(false);
        }

        void Toggle() => _details.gameObject.SetActive(!_details.gameObject.activeSelf);

        void ResetStats()
        {
            _stats.Reset();
            PoolStats.Reset();
            _sinceRefresh = 0f;
            _recentFrames = 0;
            _recentSeconds = 0f;
            _skip = ResumeSkipSeconds;
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        // Khung hình khựng lúc nạp scene không phản ánh hiệu năng khi chơi.
        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResetStats();
            _skip = WarmUpSeconds;
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) _skip = ResumeSkipSeconds;
        }

        void Update()
        {
            var delta = Time.unscaledDeltaTime;
            if (_skip > 0f)
            {
                // Một frame rất dài không được ăn hết thời gian khởi động.
                _skip -= Mathf.Min(delta, MaxSkipStep);
                return;
            }

            _stats.Add(delta);
            _recentFrames++;
            _recentSeconds += delta;
            _sinceRefresh += delta;
            if (_sinceRefresh < RefreshSeconds) return;

            _builder.Clear();
            _builder.Append("FPS now ").Append((_recentFrames / _recentSeconds).ToString("0.0"))
                .Append("   avg ").Append(_stats.AverageFps.ToString("0.0"))
                .Append("\nFrames > 20 ms: ").Append(_stats.SlowPercent.ToString("0.00")).Append('%')
                .Append("\nWorst: ").Append(_stats.WorstMs.ToString("0.0")).Append(" ms")
                .Append("\nTime: ").Append(_stats.TotalSeconds.ToString("0")).Append(" s")
                .Append("   Pool grew: ").Append(PoolStats.TotalExpansions)
                .Append('\n').Append(_stats.MeetsTarget ? "TARGET MET" : "BELOW TARGET");
            _short.text = _stats.AverageFps.ToString("0.0");
            _text.text = _builder.ToString();
            _text.color = _stats.MeetsTarget ? new Color(0.6f, 1f, 0.65f) : new Color(1f, 0.75f, 0.4f);

            _sinceRefresh = 0f;
            _recentFrames = 0;
            _recentSeconds = 0f;
        }
    }
}
