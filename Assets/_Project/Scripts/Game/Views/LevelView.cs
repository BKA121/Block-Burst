using System;
using System.Collections.Generic;
using BlockBurst.Core;
using BlockBurst.Game.Pooling;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Toàn bộ phần nhìn thấy của một level. Tạo sẵn mọi đối tượng khi nạp,
    /// sau đó chỉ diễn lại event của Core.
    /// </summary>
    public sealed class LevelView
    {
        const int ImpactPool = 8;
        const int BurstPool = 16;
        const int SparkPool = 12;
        const int BoxPool = 32;
        const int MechanicPool = 4;

        struct ActiveEffect
        {
            public EffectView View;
            public ObjectPool<EffectView> Pool;
        }

        readonly ThemeConfig _theme;
        readonly SimConfig _config;
        readonly CameraRig _camera;
        readonly SimulationMode2D _previousSimulation;
        readonly ConveyorView _conveyor;
        readonly Transform _root;
        readonly PoolRegistry _pools = new PoolRegistry();
        readonly ObjectPool<BlockView> _blockPool;
        readonly ObjectPool<EffectView> _impactPool;
        readonly ObjectPool<EffectView> _glowPool;
        readonly ObjectPool<EffectView> _burstPool;
        readonly ObjectPool<EffectView> _sparkPool;
        readonly ObjectPool<EffectView> _splitPool;
        readonly ObjectPool<EffectView> _smokePool;
        readonly ObjectPool<EffectView> _icePool;
        readonly BallsView _balls;
        readonly BoxColumnsView _boxes;
        readonly List<BlockView> _blocks = new List<BlockView>(64);
        /// <summary>Điểm tiếp xúc của mỗi block đang chờ vỡ sau va chạm.</summary>
        readonly Vector3?[] _contacts;
        int _combo;
        readonly List<ActiveEffect> _effects =
            new List<ActiveEffect>(BurstPool + SparkPool + ImpactPool * 2 + MechanicPool * 3);

        public LevelView(ThemeConfig theme, SimConfig config, LevelData level, StageLayout layout,
            ConveyorView conveyor, CameraRig camera, Transform parent)
        {
            _theme = theme;
            _config = config;
            _camera = camera;
            _root = new GameObject("LevelView").transform;
            _root.SetParent(parent, false);
            Layout = layout;
            Layout.Configure(level.cols, level.rows);

            var maxBlocks = 0;
            var maxBalls = 0;
            foreach (var round in level.rounds)
            {
                // Tính cả block ẩn và mảnh của block Split.
                var specs = LevelReader.Blocks(round);
                var balls = 0;
                foreach (var spec in specs) balls += spec.BallCount(config.BallsPerCell);
                maxBlocks = Mathf.Max(maxBlocks, specs.Length);
                maxBalls = Mathf.Max(maxBalls, balls);
            }

            BuildTiles();
            _conveyor = conveyor;
            _conveyor.Initialize(config);

            var live = new GameObject("Live").transform;
            live.SetParent(_root, false);

            _blockPool = _pools.CreateComponentPool("block", theme.block, maxBlocks, live);
            var ballPool = _pools.CreateComponentPool("ball", theme.ball, maxBalls, live);
            var boxPool = _pools.CreateComponentPool("box", theme.collectBox, BoxPool, live);
            _impactPool = _pools.CreateComponentPool("impact", theme.impactEffect, ImpactPool, live);
            _glowPool = _pools.CreateComponentPool("glow", theme.glowEffect, ImpactPool, live);
            _contacts = new Vector3?[maxBlocks];
            _burstPool = _pools.CreateComponentPool("burst", theme.burstEffect, BurstPool, live);
            _sparkPool = _pools.CreateComponentPool("spark", theme.sparkEffect, SparkPool, live);
            _splitPool = _pools.CreateComponentPool("split", theme.splitEffect, MechanicPool, live);
            _smokePool = _pools.CreateComponentPool("smoke", theme.smokeEffect, MechanicPool, live);
            _icePool = _pools.CreateComponentPool("ice", theme.iceEffect, MechanicPool, live);

            _balls = new BallsView(theme, layout, ballPool, conveyor, maxBalls,
                config.BallReleaseGapMs * 0.001f);

            // Bóng rơi theo đúng thời gian của game: tạm dừng thì bóng đứng yên.
            _previousSimulation = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            _boxes = new BoxColumnsView(theme, layout, boxPool, ballPool);
            _boxes.BoxLeft += position =>
            {
                PlayEffect(_sparkPool, position + Vector3.back, Color.white);
                BoxLeft?.Invoke();
            };
            _boxes.BallLanded += () => BallLanded?.Invoke();
        }

        public event Action BallLanded;
        public event Action BoxLeft;

        public StageLayout Layout { get; }

        /// <summary>Miệng phễu thật, gắn vào Core để quả ở miệng là quả lên băng.</summary>
        public IFunnelMouth Mouth => _balls;

        /// <summary>Hiệu ứng chính đã diễn xong, có thể hiện popup kết quả.</summary>
        public bool IsIdle => _boxes.IsIdle;

        /// <summary>Dựng lại theo trạng thái đầu của lượt hiện tại.</summary>
        public void Build(GameSimulation simulation)
        {
            Clear();
            var board = simulation.Board;
            for (var i = 0; i < board.BlockCount; i++)
            {
                var view = _blockPool.Get();
                var spec = board.Spec(i);
                view.Setup(spec, Layout, _theme);
                if (spec.Kind == BlockKind.Split)
                    view.ShowPieces(board.Spec(spec.FirstPiece), board.Spec(spec.FirstPiece + 1));
                // Block trong vỏ và mảnh chưa tách: chuẩn bị sẵn, chưa hiện.
                view.gameObject.SetActive(board.StateOf(i) != BlockState.Hidden);
                _blocks.Add(view);
            }
            _boxes.Build(simulation.Boxes);
        }

        public Vector3 BlockPosition(int block) =>
            block >= 0 && block < _blocks.Count && _blocks[block] != null ? _blocks[block].Center : Vector3.zero;

        /// <summary>Chạm vào block không tap được: lắc nhẹ.</summary>
        public void Reject(int block)
        {
            if (block >= 0 && block < _blocks.Count && _blocks[block] != null) _blocks[block].Wobble();
        }

        public void Handle(SimEvent e, GameSimulation simulation)
        {
            switch (e.Type)
            {
                case SimEventType.BlockStep:
                    if (_blocks[e.Block] != null) _blocks[e.Block].MoveTo(e.X, e.Y, e.DurationMs * 0.001f);
                    break;

                case SimEventType.ChainStarted:
                    _combo = 0;
                    break;

                case SimEventType.ArrowFired:
                    Collide(e, simulation);
                    break;

                case SimEventType.BlockActivated:
                    if (_blocks[e.Block] != null) _blocks[e.Block].Activate(e.DurationMs * 0.001f);
                    break;

                case SimEventType.BlockBurst:
                    Burst(e, simulation.Board.Spec(e.Block));
                    break;

                case SimEventType.BlockSplit:
                    _combo = e.Count;
                    Split(e, simulation);
                    break;

                case SimEventType.IceCracked:
                    CrackIce(e);
                    break;

                case SimEventType.ShellBroken:
                    BreakShell(e.Block);
                    break;

                case SimEventType.BlockRevealed:
                {
                    var view = _blocks[e.Block];
                    if (view == null) break;
                    view.gameObject.SetActive(true);
                    view.Appear();
                    break;
                }

                case SimEventType.BlocksClashed:
                    Clash(e.Block, e.Target);
                    break;

                case SimEventType.BeltStepped:
                    if (simulation.Belt[_config.EntrySlot].Exists) _balls.RubAgainstBelt();
                    break;

                case SimEventType.BallEntered:
                    _balls.EnterBelt(e.BallId);
                    break;

                case SimEventType.BallCollected:
                {
                    var ball = _balls.Take(e.BallId);
                    if (ball != null) _boxes.Receive(e.Column, ball, e.Count);
                    break;
                }

                case SimEventType.BoxCompleted:
                    _boxes.Complete(e.Column);
                    break;

                case SimEventType.RoundStarted:
                    Build(simulation);
                    // Block của lượt mới nảy hiện ra.
                    for (var i = 0; i < _blocks.Count; i++)
                        if (_blocks[i].gameObject.activeSelf) _blocks[i].Appear();
                    break;
            }
        }

        public void Tick(float delta, GameSimulation simulation)
        {
            for (var i = 0; i < _blocks.Count; i++)
                if (_blocks[i] != null && _blocks[i].gameObject.activeSelf) _blocks[i].Tick(delta);

            var progress = 1f - Mathf.Clamp01(simulation.NextBeltStepInMs / (float)_config.BeltStepMs);
            _conveyor.Tick(delta, progress, simulation.Belt.Count);
            _balls.Simulate(delta);
            _balls.Tick(delta, simulation.Belt, progress);
            _boxes.Tick(delta);

            for (var i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.View.Tick(delta);
                if (!effect.View.IsDone) continue;
                effect.Pool.Release(effect.View);
                _effects.RemoveAt(i);
            }
        }

        /// <summary>Trả mọi đối tượng đang dùng về pool.</summary>
        public void Clear()
        {
            _blocks.Clear();
            System.Array.Clear(_contacts, 0, _contacts.Length);
            _combo = 0;
            _effects.Clear();
            _balls.Clear();
            _boxes.Clear();
            _pools.ReleaseAll();
        }

        /// <summary>Trả lại chế độ vật lý khi rời màn chơi.</summary>
        public void Dispose() => Physics2D.simulationMode = _previousSimulation;

        /// <summary>Combo càng dài hiệu ứng càng mạnh.</summary>
        static float Intensity(int combo) => Mathf.Min(1f + 0.12f * Mathf.Max(0, combo - 1), 1.6f);

        /// <summary>Block vỡ thành bóng.</summary>
        void Burst(SimEvent e, BlockSpec spec)
        {
            var view = _blocks[e.Block];
            if (view == null) return;
            view.FinishMove();
            var center = view.Center;
            _blockPool.Release(view);
            _blocks[e.Block] = null;
            _combo = e.Count;

            var tint = _theme.Colors((int)e.Color).tint;
            var material = _theme.Colors((int)e.Color).block;
            // Block nhân bóng nổ to hơn và nhiều mảnh vụn hơn.
            var power = spec.Factor > 1 ? 1f + 0.18f * spec.Factor : 1f;
            PlayEffect(_burstPool, center + Vector3.back * 0.8f, tint, power, material);
            for (var extra = 1; extra < spec.Factor; extra++)
                PlayEffect(_burstPool, center + Vector3.back * (0.8f + 0.1f * extra), tint, 0.75f + 0.2f * extra,
                    material);

            // Vỡ sau khi trao năng lượng: sáng dịu tại điểm tiếp xúc; vỡ ở biên: sáng tại chỗ.
            var point = _contacts[e.Block] ?? center;
            _contacts[e.Block] = null;
            PlayEffect(_glowPool, point + Vector3.back, Color.Lerp(tint, Color.white, 0.35f),
                Intensity(e.Count) * power);
            if (e.JunkCount > 0)
                PlayEffect(_smokePool, center + Vector3.back * 1.2f, _theme.Colors((int)BallColor.Junk).tint);
            _balls.Spawn(e.BallId, e.BallCount, e.Color, center, spec.Width, e.JunkCount);
            _camera.Shake(0.08f * Intensity(e.Count) * power);
        }

        /// <summary>Block Split tách: chớp dọc khe, hai mảnh bật ra.</summary>
        void Split(SimEvent e, GameSimulation simulation)
        {
            var view = _blocks[e.Block];
            if (view == null) return;
            var center = view.Center;
            _blockPool.Release(view);
            _blocks[e.Block] = null;
            _contacts[e.Block] = null;

            var spec = simulation.Board.Spec(e.Block);
            var upright = spec.Width == 1;
            for (var i = 0; i < 2; i++)
            {
                var piece = _blocks[e.Target + i];
                if (piece == null) continue;
                piece.gameObject.SetActive(true);
                piece.Appear();
                piece.Impact(upright ? Vector2.up : Vector2.right, 1.2f, false);
            }

            var tint = Color.Lerp(_theme.Colors((int)e.Color).tint, Color.white, 0.5f);
            // Chớp dài bằng khe giữa hai mảnh.
            var length = upright ? spec.Width : spec.Height;
            var flash = PlayEffect(_splitPool, center + Vector3.back * 1.2f, tint, length);
            if (flash != null) flash.transform.localRotation = Quaternion.Euler(0f, 0f, upright ? 90f : 0f);
            PlayEffect(_impactPool, center + Vector3.back * 1.1f, tint, Intensity(e.Count));
            _camera.Shake(0.12f * Intensity(e.Count));
        }

        void CrackIce(SimEvent e)
        {
            var view = _blocks[e.Block];
            if (view == null) return;
            var broken = e.Count == 0;
            view.CrackIce(e.Count);
            var position = view.Center + Vector3.back * 1f;
            PlayEffect(_icePool, position, _theme.iceTint, broken ? 1.15f : 0.6f);
            PlayEffect(_glowPool, position + Vector3.back * 0.2f, _theme.iceTint, broken ? 1.5f : 0.9f);
            if (broken) PlayEffect(_sparkPool, position + Vector3.back * 0.3f, Color.white);
            _camera.Shake(broken ? 0.16f : 0.08f);
        }

        void BreakShell(int block)
        {
            var view = _blocks[block];
            if (view == null) return;
            var center = view.Center;
            _blockPool.Release(view);
            _blocks[block] = null;

            var position = center + Vector3.back * 1f;
            PlayEffect(_burstPool, position, _theme.shellTint, 1.5f, _theme.mysteryShell);
            PlayEffect(_burstPool, position + Vector3.back * 0.1f, _theme.shellTint, 1f, _theme.mysteryShell);
            PlayEffect(_glowPool, position + Vector3.back * 0.3f, _theme.shellTint, 1.9f);
            PlayEffect(_sparkPool, position + Vector3.back * 0.4f, Color.white);
            _camera.Shake(0.18f);
        }

        /// <summary>Hai block đang trượt tông nhau: chớp sáng giữa hai block.</summary>
        void Clash(int first, int second)
        {
            var a = _blocks[first];
            var b = _blocks[second];
            if (a == null || b == null) return;
            a.FinishMove();
            b.FinishMove();
            var point = (a.Center + b.Center) * 0.5f;
            PlayEffect(_impactPool, point + Vector3.back * 1.1f, Color.white, Intensity(_combo + 2));
            _camera.Shake(0.15f);
        }

        /// <summary>Va chạm: nén hai block, chớp sáng tại điểm tiếp xúc, năng lượng truyền sang block bị đâm.</summary>
        void Collide(SimEvent e, GameSimulation simulation)
        {
            var source = _blocks[e.Block];
            var target = _blocks[e.Target];
            if (source == null || target == null) return;
            source.FinishMove();
            target.FinishMove();

            var spec = simulation.Board.Spec(e.Block);
            var heading = BlockView.Heading(spec.Direction);
            var contact = Contact(source.Center, spec, target.Center, simulation.Board.Spec(e.Target), heading);
            var intensity = Intensity(_combo + 1);
            var color = Color.Lerp(_theme.Colors((int)e.Color).tint, Color.white, 0.45f);
            var duration = e.DurationMs * 0.001f;

            source.Impact(heading, intensity, false);
            target.Impact(heading, intensity, true);
            switch (e.Hit)
            {
                case HitKind.Activate:
                    source.SendEnergy(contact, color, duration, intensity);
                    target.ReceiveEnergy(contact, color, duration, intensity);
                    break;
                case HitKind.Ice:
                case HitKind.Shell:
                    source.SendEnergy(contact, color, duration, intensity);
                    target.AbsorbEnergy(contact, color, duration, intensity);
                    break;
                // Block đã được nhánh khác kích hoạt: chỉ có cú chạm, block đâm vỡ ngay.
            }
            _contacts[e.Block] = contact;
            PlayEffect(_impactPool, contact + Vector3.back * 1.1f, color, intensity);
            _camera.Shake(0.1f * intensity);
        }

        /// <summary>Điểm giữa phần hai mặt chạm nhau.</summary>
        Vector3 Contact(Vector3 source, BlockSpec from, Vector3 target, BlockSpec to, Vector2 heading)
        {
            var cell = Layout.CellSize;
            if (Mathf.Abs(heading.x) > 0.5f)
            {
                var low = Mathf.Max(source.y - from.Height * cell * 0.5f, target.y - to.Height * cell * 0.5f);
                var high = Mathf.Min(source.y + from.Height * cell * 0.5f, target.y + to.Height * cell * 0.5f);
                return new Vector3(source.x + heading.x * from.Width * cell * 0.5f, (low + high) * 0.5f, source.z);
            }
            var left = Mathf.Max(source.x - from.Width * cell * 0.5f, target.x - to.Width * cell * 0.5f);
            var right = Mathf.Min(source.x + from.Width * cell * 0.5f, target.x + to.Width * cell * 0.5f);
            return new Vector3((left + right) * 0.5f, source.y + heading.y * from.Height * cell * 0.5f, source.z);
        }

        EffectView PlayEffect(ObjectPool<EffectView> pool, Vector3 position, Color tint, float scale = 1f,
            Material chunkMaterial = null)
        {
            // Hết hiệu ứng rảnh thì bỏ qua, không tạo thêm trong lúc chơi.
            if (pool.ActiveCount >= pool.CreatedCount) return null;
            var effect = pool.Get();
            effect.Play(position, tint, scale, chunkMaterial);
            _effects.Add(new ActiveEffect { View = effect, Pool = pool });
            return effect;
        }

        void BuildTiles()
        {
            var tiles = new GameObject("Board").transform;
            tiles.SetParent(_root, false);
            for (var y = 0; y < Layout.Rows; y++)
            for (var x = 0; x < Layout.Columns; x++)
            {
                var tile = Object.Instantiate(_theme.tile, tiles);
                tile.localScale = Vector3.one * Layout.TileSize;
                tile.localPosition = Layout.CellCenterAt(x, y, 1, 1, Layout.TileZ);
            }
        }
    }
}
