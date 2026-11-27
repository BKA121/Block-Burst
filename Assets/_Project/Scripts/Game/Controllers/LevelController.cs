using BlockBurst.Core;
using BlockBurst.Game.App;
using BlockBurst.Game.Audio;
using BlockBurst.Game.UI;
using BlockBurst.Game.Views;
using UnityEngine;

namespace BlockBurst.Game.Controllers
{
    /// <summary>
    /// Điều khiển level đang chơi: gửi lệnh tap vào Core, cho Core chạy theo thời gian,
    /// chuyển event ra phần hiển thị, Restart.
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        const int MaxStepMs = 50;
        const float ResultDelay = 0.7f;
        const float ResultTimeout = 2.5f;

        [SerializeField] ThemeConfig theme;
        [SerializeField] LevelCatalog catalog;

        [Header("Nhịp combo: phát nhanh dần, luật chơi không đổi")]
        [Tooltip("Mỗi bậc combo phát nhanh thêm chừng này. 0 là giữ nguyên tốc độ")]
        [SerializeField] float comboSpeedStep = 0.07f;
        [SerializeField] float maxComboSpeed = 1.35f;

        [Header("Kết thúc ván")]
        [Tooltip("Thua vì không còn block nào đi được: sau khi bóng vào hộp xong, chờ chừng này giây rồi mới hiện bảng")]
        [SerializeField] float stuckResultDelay = 2f;

        [Header("Màn chơi trong scene")]
        [SerializeField] StageLayout layout;
        [SerializeField] ConveyorView conveyor;
        [SerializeField] CameraRig cameraRig;
        [SerializeField] AudioPlayer audioPlayer;

        [Header("UI trong scene")]
        [SerializeField] Hud hud;
        [SerializeField] FloatingTexts texts;
        [SerializeField] HandPointer hand;
        [SerializeField] SettingsPopup settings;
        [SerializeField] LevelSelectPopup levels;
        [SerializeField] ResultPopup result;
        [SerializeField] TutorialPopup intro;
        [SerializeField] DangerAlert danger;

        readonly SimConfig _config = new SimConfig();
        LevelData _level;
        GameSimulation _simulation;
        TutorialController _tutorial;
        LevelView _view;
        LevelFeedback _feedback;
        float _milliseconds;
        float _endTime;
        /// <summary>Thời gian đã trôi kể từ khi hộp nhận bóng xong, dùng khi thua kẹt.</summary>
        float _settledTime;
        bool _resultShown;
        int _combo;

        public int LevelId { get; private set; }
        public GameSimulation Simulation => _simulation;
        public bool IsPaused => settings.IsOpen || levels.IsOpen || intro.IsOpen || result.IsOpen;
        public bool IsResultShown => _resultShown;
        public bool IsHandVisible => hand.IsVisible;
        public string TutorialTarget => _tutorial.Target;

        void Start()
        {
            if (theme == null || catalog == null || catalog.Ids.Count == 0)
            {
                Debug.LogError("LevelController thiếu ThemeConfig hoặc danh sách level.", this);
                enabled = false;
                return;
            }

            LevelId = catalog.Has(GameFlow.SelectedLevel)
                ? GameFlow.SelectedLevel
                : ProgressStore.Current.CurrentLevel(catalog.Ids);
            _level = catalog.Load(LevelId);

            cameraRig.Apply();
            _view = new LevelView(theme, _config, _level, layout, conveyor, cameraRig, transform);

            _feedback = new LevelFeedback(theme, audioPlayer);
            _view.BallLanded += _feedback.BallLanded;
            _view.BoxLeft += _feedback.BoxLeft;
            InitializeUi();

            _tutorial = new TutorialController(_level.tutorial, ProgressStore.Current.IsCompleted(LevelId));
            NewGame();
            // Cảnh báo chỉ phát khi vào level, chơi lại thì không nháy nữa.
            danger.Show(_level.difficulty);
            if (_tutorial.HasPopup)
                intro.Show(_level.tutorial.title, _level.tutorial.text, _level.tutorial.sample);
        }

        void OnDestroy() => _view?.Dispose();

        void InitializeUi()
        {
            void Click() => audioPlayer.Play(theme.buttonSound);
            hud.Initialize(Click, LevelId, OpenSettings, Restart);
            levels.Initialize(Click, catalog, GameFlow.PlayLevel);
            settings.Initialize(Click, () => levels.Show(), GameFlow.GoHome);
            result.Initialize(Click,
                () => GameFlow.PlayLevel(LevelProgress.NextAfter(LevelId, catalog.Ids)),
                Restart, GameFlow.GoHome);
            intro.Initialize();
        }

        public void OpenSettings()
        {
            if (!result.IsOpen) settings.Show();
        }

        public void CloseIntro() => intro.Hide();

        /// <summary>Chơi lại level từ đầu mà không nạp lại scene.</summary>
        public void Restart()
        {
            _tutorial.Restart();
            settings.Hide();
            result.Hide();
            NewGame();
        }

        void NewGame()
        {
            _simulation = new GameSimulation(_level, _config);
            _milliseconds = 0f;
            _endTime = 0f;
            _settledTime = 0f;
            _resultShown = false;
            _combo = 0;
            texts.Clear();
            hand.Hide();
            _view.Build(_simulation);
            _simulation.Mouth = _view.Mouth;
            hud.SetRound(0, _simulation.RoundCount);
        }

        void Update()
        {
            var delta = Time.deltaTime;
            var unscaled = Time.unscaledDeltaTime;
            settings.Tick(unscaled);
            levels.Tick(unscaled);
            intro.Tick(unscaled);
            result.Tick(unscaled);

            if (settings.IsOpen || levels.IsOpen || intro.IsOpen)
            {
                hand.Hide();
                return;
            }

            // Đổi thời gian sang ms nguyên, giữ phần dư; khung hình khựng không làm game nhảy xa.
            // Trong chuỗi combo, thời gian của game trôi nhanh dần: Core, hình ảnh và vật lý cùng một nhịp.
            var speed = _simulation.IsChainActive ? Mathf.Min(1f + comboSpeedStep * _combo, maxComboSpeed) : 1f;
            _milliseconds += Mathf.Min(delta * speed * 1000f, MaxStepMs);
            var whole = (int)_milliseconds;
            _milliseconds -= whole;
            _simulation.Advance(whole);
            Dispatch();

            if (!result.IsOpen && BoardInput.TryGetTap(out var point))
                TapBlock(BoardInput.BlockAt(cameraRig.Camera, point, _view.Layout, _simulation.Board));

            // Hình ảnh và vật lý đi cùng bước thời gian với Core.
            var gameDelta = Mathf.Min(delta * speed, MaxStepMs * 0.001f);
            _view.Tick(gameDelta, _simulation);
            texts.Tick(delta);
            danger.Tick(unscaled);
            UpdateHand(unscaled);
            UpdateResult(delta);
        }

        /// <summary>Tap một block theo id; dùng cho điều khiển tự động khi kiểm tra.</summary>
        public bool TapBlock(string id) => TapBlock(_simulation.Board.IndexOf(id));

        bool TapBlock(int block)
        {
            if (block < 0 || !_simulation.CanTap) return false;
            if (!_simulation.Board.IsTappable(block))
            {
                // Còn băng hoặc là vỏ bí ẩn.
                _view.Reject(block);
                _feedback.Denied();
                return false;
            }
            var id = _simulation.Board.Spec(block).Id;
            if (!_tutorial.Allows(id))
            {
                _feedback.Denied();
                return false;
            }
            if (!_simulation.TryTap(block)) return false;

            _tutorial.Tapped(id);
            _feedback.Tapped();
            hand.Hide();
            Dispatch();
            return true;
        }

        void Dispatch()
        {
            var events = _simulation.Events;
            for (var i = 0; i < events.Count; i++)
            {
                var e = events[i];
                var burstPoint = e.Type == SimEventType.BlockBurst ? ScreenPoint(_view.BlockPosition(e.Block)) : default;
                _view.Handle(e, _simulation);
                _feedback.Handle(e);

                switch (e.Type)
                {
                    case SimEventType.ChainStarted:
                        _combo = 0;
                        break;
                    case SimEventType.BlockBurst:
                        _combo = e.Count;
                        ShowBurstTexts(e, burstPoint);
                        ShowCombo(e.Count);
                        break;
                    case SimEventType.BlockSplit:
                        _combo = e.Count;
                        ShowCombo(e.Count);
                        break;
                    case SimEventType.RoundStarted:
                        hud.SetRound(e.Round, _simulation.RoundCount);
                        texts.ShowRound(ScreenPoint(new Vector3(0f, _view.Layout.Top - 5f, -1f)), e.Round + 1);
                        break;
                    case SimEventType.GameWon:
                        ProgressStore.Complete(LevelId);
                        break;
                }
            }
            _simulation.ClearEvents();
        }

        void ShowBurstTexts(SimEvent e, Vector2 point)
        {
            var tint = theme.Colors((int)e.Color).tint;
            var factor = _simulation.Board.Spec(e.Block).Factor;
            if (factor > 1) texts.ShowFactor(point, factor, tint);
            if (_level.tutorial == null || !_level.tutorial.showBallCount) return;

            if (e.JunkCount == 0)
            {
                texts.ShowCount(point, e.BallCount, tint);
                return;
            }
            // Tách riêng bóng màu và bóng rác.
            texts.ShowCount(point, e.BallCount - e.JunkCount, tint, new Vector2(-75f, 0f));
            texts.ShowCount(point, e.JunkCount, theme.Colors((int)BallColor.Junk).tint, new Vector2(75f, 0f));
        }

        void ShowCombo(int count)
        {
            if (count >= 2) texts.ShowCombo(ScreenPoint(new Vector3(0f, _view.Layout.Top - 1f, 0f)), count);
        }

        Vector2 ScreenPoint(Vector3 world) => cameraRig.Camera.WorldToScreenPoint(world);

        void UpdateHand(float delta)
        {
            if (!_tutorial.IsGuiding || !_simulation.CanTap)
            {
                hand.Hide();
                return;
            }

            var board = _simulation.Board;
            _tutorial.SkipUnavailable(id =>
            {
                var index = board.IndexOf(id);
                return index >= 0 && board.IsTappable(index);
            });
            if (!_tutorial.IsGuiding) return;

            var position = _view.BlockPosition(board.IndexOf(_tutorial.Target));
            hand.Show(ScreenPoint(position + Vector3.back * 0.8f), delta);
        }

        void UpdateResult(float delta)
        {
            if (_resultShown || (_simulation.State != SimState.Won && _simulation.State != SimState.Lost)) return;

            var stuck = _simulation.State == SimState.Lost && _simulation.LoseReason == LoseReason.Stuck;
            _endTime += delta;
            if (stuck)
            {
                // Core đã ổn định; chờ thêm hình bóng bay vào hộp rồi mới bắt đầu tính giờ.
                if (_view.IsIdle) _settledTime += delta;
                if (_settledTime < stuckResultDelay && _endTime < stuckResultDelay + ResultTimeout) return;
            }
            else if (_endTime < ResultDelay || (!_view.IsIdle && _endTime < ResultTimeout)) return;

            _resultShown = true;
            hand.Hide();
            settings.Hide();
            if (_simulation.State == SimState.Won)
                result.ShowWin(LevelProgress.NextAfter(LevelId, catalog.Ids) > 0);
            else
                result.ShowLose(stuck ? "No block can move!" : "The conveyor is full!");
        }
    }
}
