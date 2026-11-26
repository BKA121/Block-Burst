using BlockBurst.Core;
using BlockBurst.Game.Feedback;
using BlockBurst.Game.Views;
using UnityEngine;

namespace BlockBurst.Game.Audio
{
    /// <summary>Âm thanh và rung theo diễn biến của level.</summary>
    public sealed class LevelFeedback
    {
        const float BeltGap = 0.11f;
        const float CollectGap = 0.07f;

        readonly ThemeConfig _theme;
        readonly AudioPlayer _audio;
        float _nextBelt;
        float _nextCollect;
        float _nextReveal;
        int _combo;

        public LevelFeedback(ThemeConfig theme, AudioPlayer audio)
        {
            _theme = theme;
            _audio = audio;
        }

        public void Handle(SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.ChainStarted:
                    _combo = 0;
                    break;

                case SimEventType.BlockBurst:
                    _combo = e.Count;
                    // Combo càng dài tiếng nổ càng cao.
                    var pitch = 1f + 0.06f * Mathf.Min(e.Count - 1, 8);
                    if (_theme.burstSounds != null && _theme.burstSounds.Length > 0)
                        _audio.Play(_theme.burstSounds[(e.Count - 1) % _theme.burstSounds.Length], 0.9f, pitch);
                    Haptics.Pulse();
                    break;

                case SimEventType.BlockSplit:
                    _combo = e.Count;
                    _audio.Play(_theme.splitSound, 0.9f, Pitch(e.Count - 1));
                    Haptics.Pulse();
                    break;

                case SimEventType.IceCracked:
                    _audio.Play(e.Count > 0 ? _theme.iceCrackSound : _theme.iceBreakSound, 0.95f);
                    Haptics.Pulse();
                    break;

                case SimEventType.ShellBroken:
                    _audio.Play(_theme.shellSound, 0.95f);
                    Haptics.Pulse();
                    break;

                case SimEventType.BlockRevealed:
                    // Nhiều block lộ cùng lúc chỉ cần một tiếng.
                    if (Time.unscaledTime < _nextReveal) break;
                    _nextReveal = Time.unscaledTime + 0.2f;
                    _audio.Play(_theme.revealSound, 0.8f);
                    break;

                case SimEventType.ArrowFired:
                    // Va chạm: tiếng cao dần theo combo.
                    _audio.Play(_theme.arrowSound, 0.85f, Pitch(_combo));
                    break;

                case SimEventType.BlockActivated:
                    _audio.Play(_theme.tapSound, 0.45f, 1.2f * Pitch(_combo));
                    break;

                case SimEventType.BallEntered:
                    if (Time.unscaledTime < _nextBelt) break;
                    _nextBelt = Time.unscaledTime + BeltGap;
                    _audio.PlayOne(_theme.beltSounds, 0.3f);
                    break;

                case SimEventType.GameWon:
                    _audio.Play(_theme.winSound);
                    break;

                case SimEventType.GameLost:
                    _audio.Play(_theme.deniedSound);
                    break;
            }
        }

        static float Pitch(int step) => 1f + 0.07f * Mathf.Min(step, 8);

        public void BallLanded()
        {
            if (Time.unscaledTime < _nextCollect) return;
            _nextCollect = Time.unscaledTime + CollectGap;
            _audio.Play(_theme.collectSound, 0.5f);
        }

        public void BoxLeft() => _audio.Play(_theme.boxSound, 0.8f);

        public void Tapped() => _audio.Play(_theme.tapSound);

        public void Denied() => _audio.Play(_theme.deniedSound, 0.5f);
    }
}
