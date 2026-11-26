using BlockBurst.Core;
using BlockBurst.Game.Pooling;
using TMPro;
using UnityEngine;

namespace BlockBurst.Game.Views
{
    /// <summary>
    /// Hình ảnh một block: khối bóng, mũi tên nổi, dấu hiệu của từng loại (nhãn nhân bóng, lớp băng,
    /// vỏ bí ẩn, khe tách, chấm bóng rác) và các hoạt cảnh trượt, va chạm, truyền năng lượng, kích hoạt.
    /// Vị trí gốc luôn theo đúng Core; mọi nén, giãn, giật lùi chỉ áp lên phần nhìn thấy. Dùng lại qua pool.
    /// </summary>
    public sealed class BlockView : MonoBehaviour, IPoolable
    {
        /// <summary>Giai đoạn năng lượng của block.</summary>
        enum Power : byte
        {
            None,
            /// <summary>Block đâm: trao năng lượng đi rồi phồng lên trước khi vỡ.</summary>
            Send,
            /// <summary>Block bị đâm: năng lượng lan khắp block rồi dồn vào mũi tên.</summary>
            Receive,
            /// <summary>Băng hoặc vỏ: năng lượng lan trên lớp ngoài rồi tắt, không vào mũi tên.</summary>
            Absorb,
            /// <summary>Mũi tên sáng mạnh, block căng ra sau để lao đi.</summary>
            Activate,
            /// <summary>Đã lao đi: ánh sáng tắt dần.</summary>
            Fade
        }

        /// <summary>Phần đầu của thời gian nhận năng lượng dành cho việc lan khắp block.</summary>
        const float SpreadPart = 0.65f;
        const float LagPeakSeconds = 0.09f;
        const float SquashSeconds = 0.4f;
        const float AppearSeconds = 0.28f;
        const float WobbleSeconds = 0.35f;
        const float CrackSpeed = 7f;

        static readonly int EnergyColor = Shader.PropertyToID("_EnergyColor");
        static readonly int EnergyOrigin = Shader.PropertyToID("_EnergyOrigin");
        static readonly int EnergyRadius = Shader.PropertyToID("_EnergyRadius");
        static readonly int EnergyAmount = Shader.PropertyToID("_EnergyAmount");
        static readonly int Glow = Shader.PropertyToID("_Glow");
        static readonly int FlashAmount = Shader.PropertyToID("_Flash");
        static readonly int CrackAmount = Shader.PropertyToID("_Crack");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Transform _visual;
        [SerializeField] Transform _body;
        [SerializeField] MeshFilter _filter;
        [SerializeField] MeshRenderer _renderer;
        [SerializeField] Transform _arrow;
        [SerializeField] MeshRenderer _arrowRenderer;
        [Tooltip("Quầng sáng sau mũi tên")]
        [SerializeField] MeshRenderer _arrowGlow;
        [Tooltip("Vệt năng lượng khi trượt")]
        [SerializeField] TrailRenderer _trail;

        [Header("Cơ chế đặc biệt")]
        [Tooltip("Mũi tên thứ hai của block Split")]
        [SerializeField] Transform _arrow2;
        [SerializeField] MeshRenderer _arrow2Renderer;
        [Tooltip("Lớp bọc ngoài: băng, hoặc vết nứt trên vỏ bí ẩn")]
        [SerializeField] MeshFilter _coverFilter;
        [SerializeField] MeshRenderer _cover;
        [Tooltip("Chữ x2, x3 hoặc số bóng rác")]
        [SerializeField] TextMeshPro _badge;
        [Tooltip("Chấm bóng xám của block rác")]
        [SerializeField] Transform _junkDot;
        [Tooltip("Dấu hỏi trên vỏ bí ẩn")]
        [SerializeField] Transform _question;
        [Tooltip("Khe giữa hai mảnh của block Split")]
        [SerializeField] Transform _seam;
        [SerializeField] MeshRenderer _seamGlow;

        [Header("Mũi tên, theo đơn vị ô")]
        [Tooltip("Khoảng cách từ tâm block tới tâm mũi tên")]
        [SerializeField] float arrowLift = 0.35f;
        [Tooltip("Cỡ mũi tên trên block 1 ô")]
        [SerializeField] float smallArrow = 0.9f;
        [Tooltip("Cỡ mũi tên trên block nhiều ô")]
        [SerializeField] float largeArrow = 1.05f;
        [Tooltip("Cỡ mũi tên trên mỗi nửa block Split")]
        [SerializeField] float splitArrow = 0.74f;

        [Header("Nhãn và lớp bọc, theo đơn vị ô")]
        [Tooltip("Block có nhãn thì mũi tên thu nhỏ còn chừng này")]
        [SerializeField] float badgedArrow = 0.74f;
        [Tooltip("Mũi tên dịch lên để chừa chỗ cho nhãn ở block cao 1 ô")]
        [SerializeField] float badgedArrowShift = 0.13f;
        [Tooltip("Tâm nhãn cách mép dưới block")]
        [SerializeField] float badgeFromBottom = 0.27f;
        [Tooltip("Độ phóng của lớp băng so với thân block: ngang, dọc, sâu")]
        [SerializeField] Vector3 iceScale = new Vector3(1.07f, 1.07f, 1.6f);
        [Tooltip("Cỡ dấu hỏi so với cạnh ngắn của vỏ")]
        [SerializeField] float questionSize = 0.62f;

        [Header("Chuyển động")]
        [Tooltip("Lúc mới trượt hình chậm lại tối đa chừng này ô rồi bắt kịp, tạo cảm giác tăng tốc")]
        [SerializeField] float accelerationLag = 0.35f;
        [Tooltip("Độ giãn theo hướng trượt")]
        [SerializeField] float stretch = 0.14f;
        [Tooltip("Độ nén khi va chạm")]
        [SerializeField] float squash = 0.2f;
        [Tooltip("Block bị đâm xô nhẹ chừng này ô")]
        [SerializeField] float knock = 0.1f;
        [Tooltip("Block kích hoạt giật lùi lấy đà chừng này ô")]
        [SerializeField] float pullBack = 0.14f;
        [Tooltip("Bề ngang vệt năng lượng so với cạnh block")]
        [SerializeField] float trailWidth = 0.7f;

        StageLayout _layout;
        ThemeConfig _theme;
        BlockSpec _spec;
        Vector3 _from;
        Vector3 _to;
        float _moveTime;
        float _moveDuration;
        Vector3 _slideStart;
        float _slideTime;
        bool _sliding;

        float _squashTime;
        float _squashForce;
        bool _squashAsTarget;
        Vector2 _squashAxis;

        Power _power;
        float _powerTime;
        float _powerDuration;
        float _intensity;
        Color _color;
        Vector3 _contact;
        float _energy;
        float _arrowEnergy;
        float _radius;
        Vector3 _origin;

        /// <summary>Vị trí và cỡ mũi tên của block này.</summary>
        Vector3 _arrowHome;
        float _arrowSize;
        Vector3 _badgeScale;
        float _questionScale;
        bool _iced;
        float _crack;
        float _crackTarget;
        float _appearTime;
        float _wobbleTime;
        float _age;

        MaterialPropertyBlock _bodyBlock;
        MaterialPropertyBlock _arrowBlock;
        MaterialPropertyBlock _coverBlock;
        MaterialPropertyBlock _seamBlock;
        bool _painted;

        public Vector3 Center => transform.localPosition;

        public void Setup(BlockSpec spec, StageLayout layout, ThemeConfig theme)
        {
            _spec = spec;
            _layout = layout;
            _theme = theme;
            var cell = layout.CellSize;
            var shell = spec.Kind == BlockKind.Mystery;

            if (shell)
            {
                // Vỏ cỡ tới 3x3: phóng khối 2x2 theo bề ngang, bề dọc.
                _filter.sharedMesh = theme.BlockMesh(2, 2);
                _renderer.sharedMaterial = theme.mysteryShell;
                _body.localScale = new Vector3(spec.Width * 0.5f * cell, spec.Height * 0.5f * cell, cell);
            }
            else
            {
                _filter.sharedMesh = theme.BlockMesh(spec.Width, spec.Height);
                _renderer.sharedMaterial = theme.Colors((int)spec.Color).block;
                _body.localScale = Vector3.one * cell;
            }

            ArrangeArrow(cell);
            ArrangeMarks(cell);
            ArrangeCover(cell);
            ResetEffects();

            Place(spec.X, spec.Y);

            var tint = theme.Colors((int)spec.Color).tint;
            SetTrail(spec.Direction, tint, cell);
        }

        /// <summary>Block Split: hai mũi tên theo hướng của hai mảnh, khe nằm giữa.</summary>
        public void ShowPieces(BlockSpec first, BlockSpec second)
        {
            var cell = _layout.CellSize;
            PlacePieceArrow(_arrow, first, cell);
            PlacePieceArrow(_arrow2, second, cell);

            var upright = _spec.Width == 1;
            var length = (upright ? _spec.Width : _spec.Height) * cell;
            _seam.localRotation = Quaternion.Euler(0f, 0f, upright ? 90f : 0f);
            _seam.localScale = new Vector3(cell, length, cell);
        }

        public void Place(int x, int y)
        {
            _from = _to = Position(x, y);
            _moveDuration = 0f;
            _sliding = false;
            transform.localPosition = _to;
        }

        /// <summary>Trượt sang ô kế trong đúng khoảng thời gian mà Core dùng.</summary>
        public void MoveTo(int x, int y, float duration)
        {
            if (!_sliding) BeginSlide();
            _from = transform.localPosition;
            _to = Position(x, y);
            _moveTime = 0f;
            _moveDuration = duration;
        }

        public void FinishMove()
        {
            _moveDuration = 0f;
            transform.localPosition = _to;
            if (!_sliding) return;
            _sliding = false;
            _trail.emitting = false;
        }

        /// <summary>Nén theo trục va chạm.</summary>
        /// <param name="axis">Hướng của block đâm.</param>
        /// <param name="asTarget">Block này là block bị đâm.</param>
        public void Impact(Vector2 axis, float force, bool asTarget)
        {
            _squashAxis = axis;
            _squashForce = force;
            _squashAsTarget = asTarget;
            _squashTime = 0f;
        }

        /// <summary>Block đâm trao năng lượng qua điểm tiếp xúc rồi chờ vỡ.</summary>
        public void SendEnergy(Vector3 contact, Color color, float duration, float intensity) =>
            StartPower(Power.Send, contact, color, duration, intensity);

        /// <summary>Block bị đâm nhận năng lượng từ điểm tiếp xúc.</summary>
        public void ReceiveEnergy(Vector3 contact, Color color, float duration, float intensity) =>
            StartPower(Power.Receive, contact, color, duration, intensity);

        /// <summary>Băng hoặc vỏ nhận cú đâm: năng lượng chỉ lan trên lớp ngoài.</summary>
        public void AbsorbEnergy(Vector3 contact, Color color, float duration, float intensity)
        {
            StartPower(Power.Absorb, contact, color, duration, intensity);
            if (_spec.Kind == BlockKind.Mystery) _cover.enabled = true;
        }

        /// <summary>Được kích hoạt: mũi tên bùng sáng, block lấy đà.</summary>
        public void Activate(float duration)
        {
            _power = Power.Activate;
            _powerTime = 0f;
            _powerDuration = duration;
        }

        /// <summary>Mất một lớp băng. Còn lớp thì nứt, hết lớp thì băng vỡ và block sáng lên.</summary>
        public void CrackIce(int layersLeft)
        {
            if (layersLeft > 0)
            {
                _crackTarget = 1f;
                Wobble();
                return;
            }
            _iced = false;
            _cover.enabled = false;
            _power = Power.None;
            Impact(Vector2.up, 1.3f, false);
        }

        /// <summary>Nảy hiện ra (vừa lộ khỏi vỏ hoặc vừa tách).</summary>
        public void Appear() => _appearTime = 0f;

        /// <summary>Lắc nhẹ: không tap được, hoặc vừa bị đâm mà không đi.</summary>
        public void Wobble() => _wobbleTime = 0f;

        public void Tick(float delta)
        {
            if (_moveDuration > 0f)
            {
                _moveTime += delta;
                var t = Mathf.Clamp01(_moveTime / _moveDuration);
                transform.localPosition = Vector3.LerpUnclamped(_from, _to, t);
                if (t >= 1f) _moveDuration = 0f;
            }

            var cell = _layout.CellSize;
            var offset = Vector3.zero;
            var scale = Vector2.one;
            var arrowScale = 1f;
            var flash = 0f;
            _age += delta;

            if (_sliding) TickSlide(delta, cell, ref offset, ref scale);
            TickSquash(delta, cell, ref offset, ref scale, ref flash);
            TickPower(delta, cell, ref offset, ref scale, ref arrowScale);
            TickAppear(delta, ref scale, ref flash);
            TickWobble(delta, cell, ref offset);

            _visual.localPosition = offset;
            _visual.localScale = new Vector3(scale.x, scale.y, 1f);
            _arrow.localScale = _arrow2.localScale = Vector3.one * (_arrowSize * arrowScale);
            Paint(flash);
            PaintCover(delta, flash);
            TickMarks();
        }

        public void OnTakenFromPool() => _trail.emitting = false;

        public void OnReturnedToPool()
        {
            _trail.emitting = false;
            _trail.Clear();
        }

        public static float Angle(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return 90f;
                case Direction.Left: return 180f;
                case Direction.Down: return 270f;
                default: return 0f;
            }
        }

        /// <summary>Hướng trong màn chơi (y lên trên).</summary>
        public static Vector2 Heading(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Vector2.up;
                case Direction.Left: return Vector2.left;
                case Direction.Down: return Vector2.down;
                default: return Vector2.right;
            }
        }

        bool HasBadge => _spec.Kind == BlockKind.Multiplier || _spec.Kind == BlockKind.Junk;

        void ArrangeArrow(float cell)
        {
            var split = _spec.Kind == BlockKind.Split;
            _arrow.gameObject.SetActive(_spec.Kind != BlockKind.Mystery);
            _arrow2.gameObject.SetActive(split);

            _arrowSize = cell * (split ? splitArrow : _spec.Cells == 1 ? smallArrow : largeArrow);
            var shift = 0f;
            if (HasBadge)
            {
                _arrowSize = cell * smallArrow * badgedArrow;
                if (_spec.Height == 1) shift = badgedArrowShift * cell;
            }
            _arrowHome = new Vector3(0f, shift, -arrowLift * cell);
            _arrow.localPosition = _arrowHome;
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Angle(_spec.Direction));
            // Quầng sáng nằm giữa mặt block và mũi tên.
            _arrowGlow.transform.localPosition = new Vector3(0f, shift, -(arrowLift - 0.05f) * cell);
        }

        void PlacePieceArrow(Transform arrow, BlockSpec piece, float cell)
        {
            // Hàng trên board tăng xuống dưới còn trục y của màn chơi tăng lên.
            var x = (piece.X + piece.Width * 0.5f - _spec.X - _spec.Width * 0.5f) * cell;
            var y = -(piece.Y + piece.Height * 0.5f - _spec.Y - _spec.Height * 0.5f) * cell;
            arrow.localPosition = new Vector3(x, y, -arrowLift * cell);
            arrow.localRotation = Quaternion.Euler(0f, 0f, Angle(piece.Direction));
        }

        void ArrangeMarks(float cell)
        {
            _seam.gameObject.SetActive(_spec.Kind == BlockKind.Split);
            _seam.localPosition = new Vector3(0f, 0f, -0.3f * cell);

            var shell = _spec.Kind == BlockKind.Mystery;
            _question.gameObject.SetActive(shell);
            _questionScale = Mathf.Min(_spec.Width, _spec.Height) * cell * questionSize;
            _question.localPosition = new Vector3(0f, 0f, -0.34f * cell);

            var junk = _spec.Kind == BlockKind.Junk;
            _badge.gameObject.SetActive(HasBadge);
            _junkDot.gameObject.SetActive(junk);
            if (!HasBadge) return;

            // Nhãn nằm dưới mũi tên; block rộng thì lệch sang phải.
            var x = (_spec.Width - 1) * 0.3f * cell;
            var y = -(_spec.Height * 0.5f - badgeFromBottom) * cell;
            var z = -(arrowLift + 0.14f) * cell;
            _badgeScale = Vector3.one * cell;
            if (junk)
            {
                _badge.SetText("{0}", _spec.Junk);
                _junkDot.localPosition = new Vector3(x - 0.16f * cell, y, z);
                _junkDot.localScale = Vector3.one * (0.27f * cell);
                x += 0.14f * cell;
            }
            else _badge.SetText("x{0}", _spec.Factor);
            _badge.transform.localPosition = new Vector3(x, y, z);
            _badge.transform.localScale = _badgeScale;
        }

        void ArrangeCover(float cell)
        {
            _iced = _spec.Kind == BlockKind.Frozen;
            var shell = _spec.Kind == BlockKind.Mystery;
            _cover.enabled = _iced;
            if (!_iced && !shell) return;

            _coverFilter.sharedMesh = _filter.sharedMesh;
            _cover.sharedMaterial = _iced ? _theme.iceShell : _theme.shellCracks;
            var grow = _iced ? iceScale : new Vector3(1.01f, 1.01f, 1.03f);
            _cover.transform.localScale = Vector3.Scale(_body.localScale, grow);
        }

        void SetTrail(Direction direction, Color tint, float cell)
        {
            var across = (direction == Direction.Left || direction == Direction.Right
                ? _spec.Height
                : _spec.Width) * cell;
            _trail.widthMultiplier = across * trailWidth;
            _trail.startColor = new Color(tint.r, tint.g, tint.b, 0.85f);
            _trail.endColor = new Color(tint.r, tint.g, tint.b, 0f);
        }

        void BeginSlide()
        {
            _sliding = true;
            _slideTime = 0f;
            _slideStart = transform.localPosition;
            // Lao đi: hết lấy đà, năng lượng tắt dần.
            if (_power != Power.None) _power = Power.Fade;
            _trail.Clear();
            _trail.emitting = true;
        }

        void TickSlide(float delta, float cell, ref Vector3 offset, ref Vector2 scale)
        {
            _slideTime += delta;
            // Hình chậm hơn Core một chút lúc đầu rồi vọt lên bắt kịp.
            var k = _slideTime / LagPeakSeconds;
            var lag = accelerationLag * cell * k * Mathf.Exp(1f - k);
            lag = Mathf.Min(lag, Vector3.Distance(_slideStart, transform.localPosition));
            var heading = Heading(_spec.Direction);
            offset -= (Vector3)(heading * lag);
            Deform(heading, 1f + stretch * Mathf.Clamp01(_slideTime / 0.15f), ref scale);
        }

        void TickSquash(float delta, float cell, ref Vector3 offset, ref Vector2 scale, ref float flash)
        {
            if (_squashForce <= 0f) return;
            _squashTime += delta;
            if (_squashTime >= SquashSeconds)
            {
                _squashForce = 0f;
                return;
            }

            // Nén mạnh ngay lúc chạm rồi dao động tắt dần.
            var wave = Mathf.Exp(-_squashTime * 13f) * Mathf.Cos(_squashTime * 30f);
            var amount = squash * _squashForce * wave;
            Deform(_squashAxis, 1f - amount, ref scale);

            var horizontal = Mathf.Abs(_squashAxis.x) > 0.5f;
            var half = (horizontal ? _spec.Width : _spec.Height) * cell * 0.5f;
            // Giữ mặt tiếp xúc tại chỗ; block bị đâm còn bị xô nhẹ theo lực.
            var shift = _squashAsTarget ? -amount * half + knock * cell * _squashForce * wave : amount * half;
            offset += (Vector3)(_squashAxis * shift);
            flash = Mathf.Max(0f, 0.55f - _squashTime * 7f) * _squashForce;
        }

        void TickAppear(float delta, ref Vector2 scale, ref float flash)
        {
            if (_appearTime >= AppearSeconds) return;
            _appearTime += delta;
            var t = Mathf.Clamp01(_appearTime / AppearSeconds);
            // Phóng từ nhỏ, hơi quá cỡ rồi thu về.
            var back = t - 1f;
            var eased = 1f + back * back * (2.9f * back + 1.9f);
            scale *= Mathf.LerpUnclamped(0.45f, 1f, eased);
            flash = Mathf.Max(flash, 0.7f * (1f - t));
        }

        void TickWobble(float delta, float cell, ref Vector3 offset)
        {
            if (_wobbleTime >= WobbleSeconds) return;
            _wobbleTime += delta;
            var fade = 1f - Mathf.Clamp01(_wobbleTime / WobbleSeconds);
            offset.x += Mathf.Sin(_wobbleTime * 48f) * 0.07f * cell * fade;
        }

        /// <summary>Dấu hỏi, nhãn nhân bóng và khe tách nhịp nhẹ để người chơi chú ý.</summary>
        void TickMarks()
        {
            if (_spec.Kind == BlockKind.Mystery)
                _question.localScale = Vector3.one * (_questionScale * (1f + 0.06f * Mathf.Sin(_age * 3.2f)));
            else if (_spec.Kind == BlockKind.Multiplier)
                _badge.transform.localScale = _badgeScale * (1f + 0.07f * Mathf.Sin(_age * 5f));
            else if (_spec.Kind == BlockKind.Split)
            {
                if (_seamBlock == null) _seamBlock = new MaterialPropertyBlock();
                var alpha = 0.6f + 0.3f * Mathf.Sin(_age * 4.5f) + (_power != Power.None ? 0.4f : 0f);
                _seamBlock.SetColor(BaseColor, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                _seamGlow.SetPropertyBlock(_seamBlock);
            }
        }

        void StartPower(Power power, Vector3 contact, Color color, float duration, float intensity)
        {
            _power = power;
            _powerTime = 0f;
            _powerDuration = duration;
            _contact = contact;
            _color = color;
            _intensity = intensity;
        }

        void TickPower(float delta, float cell, ref Vector3 offset, ref Vector2 scale, ref float arrowScale)
        {
            if (_power == Power.None) return;
            _powerTime += delta;
            var t = _powerDuration > 0f ? Mathf.Clamp01(_powerTime / _powerDuration) : 1f;
            // Đủ để phủ hết block dù năng lượng vào từ mép nào.
            var reach = new Vector2(_spec.Width, _spec.Height).magnitude * cell * 1.15f;
            var arrowPoint = transform.position + new Vector3(_arrowHome.x, _arrowHome.y, 0f);

            switch (_power)
            {
                case Power.Send:
                    _origin = _contact;
                    _radius = reach * Mathf.Min(1f, t * 3f);
                    _energy = _intensity * (1f - t) * 0.9f;
                    _arrowEnergy = 0f;
                    // Phồng lên ngay trước khi vỡ.
                    var swell = 1f + 0.1f * Mathf.Clamp01((t - 0.65f) / 0.35f);
                    scale *= swell;
                    break;

                case Power.Receive:
                    if (t < SpreadPart)
                    {
                        var spread = t / SpreadPart;
                        _origin = _contact;
                        _radius = reach * (1f - (1f - spread) * (1f - spread));
                        _energy = _intensity;
                        _arrowEnergy = 0f;
                    }
                    else
                    {
                        // Dồn về mũi tên.
                        var gather = (t - SpreadPart) / (1f - SpreadPart);
                        _origin = Vector3.Lerp(_contact, arrowPoint, gather);
                        _radius = Mathf.Lerp(reach, 0.28f * cell, gather * gather);
                        _energy = _intensity * (1f - 0.2f * gather);
                        _arrowEnergy = _intensity * gather;
                        arrowScale = 1f + 0.25f * gather;
                    }
                    break;

                case Power.Absorb:
                    _origin = _contact;
                    _radius = reach * (1f - (1f - t) * (1f - t));
                    _energy = _intensity * (1f - 0.7f * t * t);
                    _arrowEnergy = 0f;
                    // Vỏ bí ẩn rạn dần cho tới lúc vỡ.
                    if (_spec.Kind == BlockKind.Mystery) _crackTarget = t;
                    // Hết thời gian thì tắt dần.
                    if (t >= 1f) _power = Power.Fade;
                    break;

                case Power.Activate:
                    var tense = Mathf.Sin(t * Mathf.PI * 0.5f);
                    var heading = Heading(_spec.Direction);
                    if (_spec.Kind != BlockKind.Split)
                    {
                        offset -= (Vector3)(heading * (pullBack * cell * tense));
                        Deform(heading, 1f - 0.12f * tense, ref scale);
                    }
                    else scale *= 1f + 0.08f * tense;
                    _origin = arrowPoint;
                    _radius = 0.28f * cell;
                    _energy = _intensity * 0.8f * (1f - t);
                    _arrowEnergy = _intensity * (1.35f - 0.25f * t);
                    arrowScale = 1.25f + 0.25f * Mathf.Sin(t * Mathf.PI);
                    break;

                case Power.Fade:
                    _energy = Mathf.MoveTowards(_energy, 0f, delta * 8f);
                    _arrowEnergy = Mathf.MoveTowards(_arrowEnergy, 0f, delta * 6f);
                    arrowScale = 1f + 0.2f * Mathf.Clamp01(_arrowEnergy);
                    if (_energy <= 0f && _arrowEnergy <= 0f) _power = Power.None;
                    break;
            }
        }

        /// <summary>Đưa độ sáng hiện tại xuống material của riêng block này.</summary>
        void Paint(float flash)
        {
            var lit = _power != Power.None || flash > 0f;
            if (!lit)
            {
                if (_painted) ClearPaint();
                return;
            }

            if (_bodyBlock == null)
            {
                _bodyBlock = new MaterialPropertyBlock();
                _arrowBlock = new MaterialPropertyBlock();
            }
            var energy = _power != Power.None ? _energy : 0f;
            var arrowEnergy = _power != Power.None ? _arrowEnergy : 0f;
            // Còn băng thì năng lượng chạy trên lớp băng, thân block bên trong không sáng.
            var bodyEnergy = _iced ? 0f : energy;

            _bodyBlock.SetColor(EnergyColor, _color);
            _bodyBlock.SetVector(EnergyOrigin, _origin);
            _bodyBlock.SetFloat(EnergyRadius, _radius);
            _bodyBlock.SetFloat(EnergyAmount, bodyEnergy);
            _bodyBlock.SetFloat(Glow, bodyEnergy * 0.08f);
            _bodyBlock.SetFloat(FlashAmount, Mathf.Clamp01(flash));
            _renderer.SetPropertyBlock(_bodyBlock);

            _arrowBlock.SetColor(EnergyColor, _color);
            _arrowBlock.SetFloat(Glow, arrowEnergy * 0.6f);
            _arrowBlock.SetFloat(FlashAmount, Mathf.Clamp01(arrowEnergy * 0.6f));
            _arrowRenderer.SetPropertyBlock(_arrowBlock);
            _arrow2Renderer.SetPropertyBlock(_arrowBlock);

            _arrowGlow.enabled = arrowEnergy > 0.01f;
            if (_arrowGlow.enabled)
            {
                var size = _spec.Kind == BlockKind.Split ? _arrowSize * 1.8f : _arrowSize;
                _arrowGlow.transform.localScale = Vector3.one * (size * (1.1f + 0.7f * arrowEnergy));
                _arrowBlock.Clear();
                _arrowBlock.SetColor(BaseColor,
                    new Color(_color.r, _color.g, _color.b, Mathf.Clamp01(arrowEnergy * 0.8f)));
                _arrowGlow.SetPropertyBlock(_arrowBlock);
            }
            _painted = true;
        }

        void PaintCover(float delta, float flash)
        {
            if (!_cover.enabled) return;
            if (_coverBlock == null) _coverBlock = new MaterialPropertyBlock();
            _crack = Mathf.MoveTowards(_crack, _crackTarget, delta * CrackSpeed);
            var energy = _power != Power.None ? _energy : 0f;

            _coverBlock.SetColor(EnergyColor, _color);
            _coverBlock.SetVector(EnergyOrigin, _origin);
            _coverBlock.SetFloat(EnergyRadius, _radius);
            _coverBlock.SetFloat(EnergyAmount, energy);
            _coverBlock.SetFloat(FlashAmount, Mathf.Clamp01(flash));
            _coverBlock.SetFloat(CrackAmount, _crack);
            _cover.SetPropertyBlock(_coverBlock);
        }

        void ClearPaint()
        {
            _renderer.SetPropertyBlock(null);
            _arrowRenderer.SetPropertyBlock(null);
            _arrow2Renderer.SetPropertyBlock(null);
            _arrowGlow.SetPropertyBlock(null);
            _arrowGlow.enabled = false;
            _painted = false;
        }

        void ResetEffects()
        {
            _power = Power.None;
            _energy = _arrowEnergy = 0f;
            _squashForce = 0f;
            _sliding = false;
            _crack = _crackTarget = 0f;
            _appearTime = AppearSeconds;
            _wobbleTime = WobbleSeconds;
            _age = 0f;
            _visual.localPosition = Vector3.zero;
            _visual.localScale = Vector3.one;
            _arrow.localScale = _arrow2.localScale = Vector3.one * _arrowSize;
            _question.localScale = Vector3.one * _questionScale;
            _cover.SetPropertyBlock(null);
            ClearPaint();
        }

        /// <summary>Co giãn theo một trục, trục kia bù lại một phần để khối trông mềm.</summary>
        static void Deform(Vector2 axis, float along, ref Vector2 scale)
        {
            var across = 1f + (1f - along) * 0.7f;
            if (Mathf.Abs(axis.x) > 0.5f) scale = Vector2.Scale(scale, new Vector2(along, across));
            else scale = Vector2.Scale(scale, new Vector2(across, along));
        }

        Vector3 Position(int x, int y) => _layout.CellCenter(x, y, _spec.Width, _spec.Height);
    }
}
