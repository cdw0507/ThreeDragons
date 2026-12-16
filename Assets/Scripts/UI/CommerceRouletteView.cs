using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 상업 룰렛 미니게임. 실물 룰렛처럼 휠(로터)이 한 방향으로 돌고
    /// 구슬은 반대 방향으로 외곽 트랙을 돌다가 속도가 줄면 안쪽으로
    /// 나선형으로 떨어져 칸막이에 부딪히며 튀다가 포켓에 안착합니다.
    /// 결과 포켓은 미리 정해지지만(지력 미리보기용), 구슬의 최종
    /// 각도가 그 포켓과 정확히 일치하도록 회전량을 계산해 애니메이션
    /// 으로 착지시킵니다. 배당/베팅/자금 출처/패스 규칙은 기존과 동일.
    ///
    /// 설계 원칙: 지력 쪽은 도박 관련으로 다 합니다. 지력이 높을수록
    /// 유리한 칸(배당 1배 이상)이 많고 배당 배수가 크며, 지력 70
    /// 이상이면 다음 칸 미리보기, 90 이상이면 한 번 더 돌릴 수
    /// 있습니다. 베팅은 세력 자금/장수 개인돈 중 고를 수 있고
    /// 올인도 가능합니다.
    /// </summary>
    public class CommerceRouletteView : MonoBehaviour
    {
        private ArcadeMetal _metal;
        private const int PocketCount = 12;
        private const float PocketDeg = 360f / PocketCount;
        // 휠 로컬 좌표(타원 압축 전 원형 기준) 반지름들
        private const float TrackRadius = 252f;   // 구슬 외곽 트랙
        private const float PocketRadius = 196f;  // 포켓 중심
        private const float EllipseY = 0.72f;     // 원근 타원 압축
        private const float SpinDuration = 6.8f;
        private static readonly Vector2 TableCenter =
            new Vector2(-305f, 8f);

        private GameState _state;
        private City _city;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private Officer _executor;
        private int _intel = 40;
        private float[] _pockets;
        private int _favorable;
        private float _payoutScale = 1f;
        private int _spinsLeft = 3;
        private bool _usePersonal;
        private int _bet = 100;
        private bool _allIn;
        private int _factionNet;
        private int _personalNet;
        private int _totalWagered;
        private int _totalPayout;
        private float _bestMultiplier;
        private bool _applied;
        private string _resultMsg;
        private int _pendingBet;

        private int _nextPocket;
        private bool _spinning;
        private float _spinTime;
        private int _highlight = -1;
        private int _settledPocket = -1;

        // 물리 상태 (각도는 도 단위, 누적)
        private float _rotorAngle;      // 휠 회전각 (반시계 +)
        private float _ballAngle;       // 구슬 각도 (시계 - 로 이동)
        private float _ballRadius = TrackRadius;
        private float _spinRotorFrom, _spinRotorTravel;
        private float _spinBallFrom, _spinBallTravel;
        private float _spinBallRadiusFrom;
        private float _zoom = 1f;
        private int _lastRelCell;
        private float _lastTickAt;
        private bool _clatterAlt;

        private RectTransform _table;
        private RectTransform _rotor;
        private Image _ball;
        private Image _ballShadow;
        private Image _winGlow;
        private Text _status;
        private Text _info;
        private Text _preview;
        private readonly Color[] _pocketColors = new Color[PocketCount];
        private Button _spinButton;
        private Button _factionPoolButton;
        private Button _personalPoolButton;
        private Button _finishButton;

        public static CommerceRouletteView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("CommerceRoulette",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CommerceRouletteView view =
                go.AddComponent<CommerceRouletteView>();
            Officer dialogueSpeaker =
                DialogueLines.Executor(state, city, "politics");
            Action<string> wrappedComplete = msg =>
            {
                bool good = msg != null &&
                    (msg.Contains("성공") || msg.Contains("대박") ||
                     msg.Contains("승리") || msg.Contains("풍년") ||
                     msg.Contains("잭팟") || msg.Contains("당첨"));
                DialogueScroll.ShowContext(parent,
                    good ? "result_good" : "result_bad",
                    dialogueSpeaker,
                    () => { if (onComplete != null) onComplete(msg); });
            };
            view.Build(state, city, wrappedComplete);
            DialogueScroll.ShowContext(parent, "roulette",
                dialogueSpeaker);
            return view;
        }

        private void Build(GameState state, City city,
            Action<string> onComplete)
        {
            _state = state;
            _city = city;
            _onComplete = onComplete;
            _executor = _state.BestOfficerForCommand(_city.id,
                _state.PlayerFactionId, GameState.CityCommand.Commerce);
            _intel = _executor != null
                ? _state.ManualStat(_executor, "intelligence") : 40;
            _payoutScale = 1f + _intel / 250f;
            _spinsLeft = _intel >= 90 ? 4 : 3;
            BuildWheel();
            _nextPocket = _rng.Next(PocketCount);
            _ballAngle = 90f;

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.88f, CommandKind.Commerce);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.10f, 0.07f, 0.98f);

            CityState cs;
            int commerce = _state.Cities.TryGetValue(_city.id, out cs)
                ? cs.Commerce : 50;
            Text title = UiFactory.CreateText(root, "Title",
                L.F("roulette_title", L.Name(_city), commerce), 28,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 326, 1100, 38);

            BuildTable(root);
            MinigameFx.SparkleField(root,
                new Color(1f, 0.85f, 0.4f), 14);

            // 오른쪽 컨트롤 패널
            const float px = 315f;
            Text intro = UiFactory.CreateText(root, "Intro",
                L.F("roulette_intro",
                    GameState.CommandCost(
                        GameState.CityCommand.Commerce)),
                15, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(intro.rectTransform, px, 238, 520, 86);

            _preview = UiFactory.CreateText(root, "Preview", "", 17,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_preview.rectTransform, px, 178, 520, 30);
            _info = UiFactory.CreateText(root, "Info", "", 17,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_info.rectTransform, px, 128, 520, 56);
            _status = UiFactory.CreateText(root, "Status",
                _intel >= 90 ? L.Get("roulette_extra_spin") : "", 17,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_status.rectTransform, px, 78, 520, 52);

            _factionPoolButton = UiFactory.CreateButton(root,
                "PoolFaction", L.Get("roulette_pool_faction"), 16,
                UiFactory.PanelLight,
                () => { _usePersonal = false; RefreshInfo(); });
            Place(_factionPoolButton.GetComponent<RectTransform>(),
                px - 132, 22, 256, 44);
            _personalPoolButton = UiFactory.CreateButton(root,
                "PoolPersonal", L.Get("roulette_pool_personal"), 16,
                UiFactory.PanelLight,
                () => { _usePersonal = true; RefreshInfo(); });
            Place(_personalPoolButton.GetComponent<RectTransform>(),
                px + 132, 22, 256, 44);

            int[] bets = { 50, 100, 200 };
            for (int i = 0; i < bets.Length; i++)
            {
                int captured = bets[i];
                Button betButton = UiFactory.CreateButton(root,
                    "Bet_" + captured, L.F("roulette_bet", captured),
                    16, UiFactory.PanelLight,
                    () =>
                    {
                        _bet = captured;
                        _allIn = false;
                        RefreshInfo();
                    });
                Place(betButton.GetComponent<RectTransform>(),
                    px + (i - 1) * 176f, -36, 168, 44);
            }
            Button allIn = UiFactory.CreateButton(root, "AllIn",
                L.Get("roulette_allin"), 17,
                new Color(0.55f, 0.22f, 0.18f),
                () => { _allIn = true; RefreshInfo(); });
            Place(allIn.GetComponent<RectTransform>(),
                px, -94, 520, 44);

            _spinButton = UiFactory.CreateButton(root, "Spin",
                L.Get("roulette_spin"), 21, UiFactory.Accent, Spin);
            Place(_spinButton.GetComponent<RectTransform>(),
                px, -162, 520, 56);
            _finishButton = UiFactory.CreateButton(root, "Finish",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                Finish);
            Place(_finishButton.GetComponent<RectTransform>(),
                px, -228, 520, 50);

            Text legend = UiFactory.CreateText(root, "Legend",
                "x10 · x5 · x3 · x2 · x1.5 · x1 · x0.5 · 0",
                15, UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(legend.rectTransform, TableCenter.x, -238, 520, 26);

            UiFactory.CreateBackButton(root, OnBack);
            ApplyTransforms();
            RefreshInfo();
        }

        /// <summary>실물 룰렛 테이블: 정지 림/트랙 + 회전 로터
        /// (포켓·칸막이·콘·십자 핸들) + 구슬. 타원 압축으로 원근감.</summary>
        private void BuildTable(RectTransform root)
        {
            _table = UiFactory.CreatePanel(root, "RouletteTable",
                Color.clear);
            _table.GetComponent<Image>().raycastTarget = false;
            Place(_table, TableCenter.x, TableCenter.y, 580, 580);
            _table.localScale = new Vector3(1f, EllipseY, 1f);

            // 테이블 그림자
            RectTransform shadow = UiFactory.CreatePanel(_table,
                "TableShadow", new Color(0f, 0f, 0f, 0.45f));
            shadow.GetComponent<Image>().sprite =
                MinigameFx.GlowSprite();
            shadow.GetComponent<Image>().raycastTarget = false;
            Place(shadow, 0, -26, 600, 600);

            // 정지 림: 목재 테두리 + 금테 + 구슬 트랙 + 다이아 디플렉터
            RectTransform rim = UiFactory.CreatePanel(_table, "Rim",
                Color.white);
            Image rimImg = rim.GetComponent<Image>();
            rimImg.sprite = RimSprite();
            rimImg.raycastTarget = false;
            Place(rim, 0, 0, 580, 580);

            // 회전 로터
            _rotor = UiFactory.CreatePanel(_table, "Rotor",
                Color.clear);
            _rotor.GetComponent<Image>().raycastTarget = false;
            Place(_rotor, 0, 0, 580, 580);

            for (int i = 0; i < PocketCount; i++)
            {
                float a = i * PocketDeg;
                RectTransform wedge = UiFactory.CreatePanel(_rotor,
                    "Pocket_" + i, _pocketColors[i]);
                Image wImg = wedge.GetComponent<Image>();
                wImg.sprite = WedgeSprite();
                wImg.raycastTarget = false;
                Place(wedge, 0, 0, 580, 580);
                wedge.localRotation =
                    Quaternion.Euler(0f, 0f, a);

                // 배당 라벨 (포켓 중심, 방사 방향)
                float rad = a * Mathf.Deg2Rad;
                string label = _pockets[i] <= 0f ? "0"
                    : "x" + _pockets[i].ToString("0.0");
                Text t = UiFactory.CreateText(_rotor,
                    "PocketLabel_" + i, label, 23, Color.white,
                    TextAnchor.MiddleCenter);
                t.fontStyle = FontStyle.Bold;
                t.raycastTarget = false;
                Place(t.rectTransform,
                    Mathf.Cos(rad) * PocketRadius,
                    Mathf.Sin(rad) * PocketRadius, 92, 40);
                t.rectTransform.localRotation =
                    Quaternion.Euler(0f, 0f, a - 90f);
                // 타원 압축 보정
                t.rectTransform.localScale =
                    new Vector3(1f, 1f / EllipseY, 1f);
            }

            // 당첨 포켓 글로우 (로터와 함께 회전)
            RectTransform glow = UiFactory.CreatePanel(_rotor,
                "WinGlow", new Color(1f, 0.88f, 0.35f, 0f));
            _winGlow = glow.GetComponent<Image>();
            _winGlow.sprite = WedgeSprite();
            _winGlow.raycastTarget = false;
            Place(glow, 0, 0, 580, 580);

            // 칸막이 (포켓 경계 금속 바)
            for (int i = 0; i < PocketCount; i++)
            {
                float a = (i + 0.5f) * PocketDeg;
                float rad = a * Mathf.Deg2Rad;
                RectTransform bar = UiFactory.CreatePanel(_rotor,
                    "Separator_" + i,
                    new Color(0.82f, 0.72f, 0.42f));
                bar.GetComponent<Image>().raycastTarget = false;
                Place(bar, Mathf.Cos(rad) * PocketRadius,
                    Mathf.Sin(rad) * PocketRadius, 58, 6);
                bar.localRotation = Quaternion.Euler(0f, 0f, a);
            }

            // 중앙 콘 (음영 디스크)
            RectTransform cone = UiFactory.CreatePanel(_rotor, "Cone",
                Color.white);
            Image coneImg = cone.GetComponent<Image>();
            coneImg.sprite = ConeSprite();
            coneImg.raycastTarget = false;
            Place(cone, 0, 0, 580, 580);
            _metal = ArcadeMetal.Create(_table, trim: true);

            // 십자 핸들 (터렛): 팔 4개 + 끝 손잡이
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                float rad = a * Mathf.Deg2Rad;
                RectTransform arm = UiFactory.CreatePanel(_rotor,
                    "HandleArm_" + i, new Color(0.72f, 0.56f, 0.22f));
                arm.GetComponent<Image>().raycastTarget = false;
                Place(arm, Mathf.Cos(rad) * 78f,
                    Mathf.Sin(rad) * 78f, 156, 15);
                arm.localRotation = Quaternion.Euler(0f, 0f, a);
                RectTransform knob = UiFactory.CreatePanel(_rotor,
                    "HandleKnob_" + i,
                    new Color(0.88f, 0.70f, 0.30f));
                Image knobImg = knob.GetComponent<Image>();
                knobImg.sprite = SphereSprite();
                knobImg.raycastTarget = false;
                Place(knob, Mathf.Cos(rad) * 152f,
                    Mathf.Sin(rad) * 152f, 40, 40);
            }
            // 중앙 스핀들
            RectTransform spindle = UiFactory.CreatePanel(_rotor,
                "Spindle", new Color(0.95f, 0.78f, 0.36f));
            Image spindleImg = spindle.GetComponent<Image>();
            spindleImg.sprite = SphereSprite();
            spindleImg.raycastTarget = false;
            Place(spindle, 0, 0, 74, 74);

            // 구슬 그림자 + 구슬 (테이블 직속: 로터와 독립)
            RectTransform bs = UiFactory.CreatePanel(_table,
                "BallShadow", new Color(0f, 0f, 0f, 0.5f));
            _ballShadow = bs.GetComponent<Image>();
            _ballShadow.sprite = MinigameFx.GlowSprite();
            _ballShadow.raycastTarget = false;
            Place(bs, 0, TrackRadius, 40, 40);

            RectTransform ballRt = UiFactory.CreatePanel(_table,
                "Ball", Color.white);
            _ball = ballRt.GetComponent<Image>();
            _ball.sprite = SphereSprite();
            _ball.raycastTarget = false;
            Place(ballRt, 0, TrackRadius, 34, 34);
        }

        /// <summary>
        /// 지력이 높을수록 유리한 칸(배당 1배 이상)이 많습니다.
        /// 지력 40이면 5칸, 75면 7칸, 100이면 8칸이 유리합니다.
        /// 나머지는 반환(0.5배)과 꽝(0배)입니다.
        /// </summary>
        private void BuildWheel()
        {
            _favorable = Math.Max(4, Math.Min(8, 4 + _intel / 25));
            float[] favMultipliers =
                { 10f, 5f, 3f, 2f, 2f, 1.5f, 1.5f, 1f };
            _pockets = new float[PocketCount];
            int idx = 0;
            for (int i = 0; i < _favorable; i++)
                _pockets[idx++] = favMultipliers[i];
            int half = Math.Max(1, (PocketCount - _favorable) / 3);
            for (int i = 0; i < half && idx < PocketCount; i++)
                _pockets[idx++] = 0.5f;
            while (idx < PocketCount) _pockets[idx++] = 0f;
            // 칸 위치 섞기
            for (int i = PocketCount - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                float tmp = _pockets[i];
                _pockets[i] = _pockets[j];
                _pockets[j] = tmp;
            }
            // 실물 포켓처럼 깊이감 있는 색 (금/녹/회/적)
            for (int i = 0; i < PocketCount; i++)
                _pocketColors[i] = _pockets[i] >= 3f
                    ? new Color(0.72f, 0.52f, 0.12f)
                    : _pockets[i] >= 1f
                        ? new Color(0.13f, 0.42f, 0.22f)
                        : _pockets[i] > 0f
                            ? new Color(0.16f, 0.16f, 0.20f)
                            : new Color(0.52f, 0.13f, 0.13f);
        }

        private int AvailableBet()
        {
            if (_usePersonal)
                return _executor != null
                    ? Math.Max(0,
                        _state.PersonalGoldOf(_executor.id) +
                        _personalNet)
                    : 0;
            int cost = GameState.CommandCost(
                GameState.CityCommand.Commerce);
            return _state.PlayerFaction != null
                ? Math.Max(0, _state.PlayerFaction.Gold - cost +
                              _factionNet)
                : 0;
        }

        private void RefreshInfo()
        {
            _info.text = L.F("roulette_info",
                _executor != null ? L.Name(_executor) : "-",
                _intel, _favorable, _payoutScale.ToString("0.00"),
                _spinsLeft,
                _state.TreasuryGold + _factionNet, _factionNet,
                (_executor != null
                    ? _state.PersonalGoldOf(_executor.id) : 0) +
                    _personalNet,
                _personalNet,
                L.Get(_usePersonal ? "fund_source_personal"
                    : "fund_source_treasury"));
            if (_factionPoolButton != null)
                _factionPoolButton.GetComponent<Image>().color =
                    _usePersonal ? UiFactory.PanelLight
                        : UiFactory.Accent;
            if (_personalPoolButton != null)
                _personalPoolButton.GetComponent<Image>().color =
                    _usePersonal ? UiFactory.Accent
                        : UiFactory.PanelLight;
            // 지력 70 이상: 다음 칸 미리보기
            _preview.text = _intel >= 70 && _spinsLeft > 0
                ? L.Get(_pockets[_nextPocket] >= 1f
                    ? "roulette_preview_good" : "roulette_preview_bad")
                : "";
            if (_spinButton != null)
                _spinButton.interactable =
                    !_applied && !_spinning && _spinsLeft > 0;
        }

        private void Spin()
        {
            if (_applied || _spinning || _spinsLeft <= 0) return;
            int available = AvailableBet();
            int bet = _allIn ? available : _bet;
            if (bet <= 0 || bet > available)
            {
                _status.text = L.Get("roulette_no_funds");
                return;
            }
            _spinsLeft--;
            _totalWagered += bet;
            _pendingBet = bet;
            _spinning = true;
            _spinTime = 0f;
            _settledPocket = -1;
            _highlight = -1;
            if (_winGlow != null)
                _winGlow.color = new Color(1f, 0.88f, 0.35f, 0f);

            // 착지 계산: 휠은 반시계로, 구슬은 시계 방향으로 돕니다.
            // 종료 시 구슬 각도 ≡ 휠각 + 결과 포켓각 이 되도록
            // 구슬 총 회전량을 맞춥니다.
            _spinRotorFrom = _rotorAngle;
            _spinRotorTravel = 720f + (float)_rng.NextDouble() * 220f;
            float rotorFinal = _spinRotorFrom + _spinRotorTravel;
            float targetWorld = rotorFinal + _nextPocket * PocketDeg;
            _spinBallFrom = _ballAngle;
            float residue = Mod(_spinBallFrom - targetWorld, 360f);
            _spinBallTravel = 360f * (7 + _rng.Next(2)) + residue;
            _spinBallRadiusFrom = _ballRadius;
            _lastRelCell = RelCell();
            _lastTickAt = 0f;

            SoundManager.Ensure().PlaySfx("whoosh");
            SoundManager.Ensure().PlaySfx("ballroll");
            RefreshInfo();
        }

        private static float Mod(float a, float m)
        {
            float r = a % m;
            return r < 0f ? r + m : r;
        }

        private int RelCell()
        {
            return Mathf.FloorToInt(
                (_ballAngle - _rotorAngle) / PocketDeg);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!_spinning)
            {
                // 대기 중: 휠이 천천히 돌고, 안착한 구슬은 포켓에 실려 돕니다
                _rotorAngle += 6f * dt;
                if (_settledPocket >= 0)
                {
                    _ballAngle = _rotorAngle +
                        _settledPocket * PocketDeg;
                    _ballRadius = PocketRadius;
                }
                if (_highlight >= 0 && _winGlow != null)
                {
                    float pulse = 0.35f + 0.25f *
                        Mathf.Sin(Time.time * 6f);
                    _winGlow.color =
                        new Color(1f, 0.88f, 0.35f, pulse);
                }
                _zoom = Mathf.Lerp(_zoom, 1f, dt * 1.5f);
                ApplyTransforms();
                return;
            }

            _spinTime += dt;
            float t = Mathf.Clamp01(_spinTime / SpinDuration);

            // 휠: 관성 감속 (끝에서도 천천히 계속 도는 느낌)
            float rotorEase = 1f - Mathf.Pow(1f - t, 2.4f);
            _rotorAngle = _spinRotorFrom +
                _spinRotorTravel * rotorEase;
            // 구슬: 빠르게 출발해 강하게 감속
            float ballEase = 1f - Mathf.Pow(1f - t, 3.2f);
            _ballAngle = _spinBallFrom -
                _spinBallTravel * ballEase;

            // 반지름: 트랙 유지 → 나선 낙하 → 포켓 안착 + 튐
            float radius;
            if (t < 0.08f)
            {
                // 발사: 포켓/트랙에서 외곽 트랙으로 올라붙음
                radius = Mathf.Lerp(_spinBallRadiusFrom,
                    TrackRadius, Smooth(t / 0.08f));
            }
            else if (t < 0.52f)
            {
                radius = TrackRadius +
                    Mathf.Sin(t * 40f) * 1.6f; // 트랙 진동
            }
            else if (t < 0.82f)
            {
                float k = Smooth((t - 0.52f) / 0.30f);
                radius = Mathf.Lerp(TrackRadius, 214f, k);
            }
            else
            {
                float k = (t - 0.82f) / 0.18f;
                radius = Mathf.Lerp(214f, PocketRadius, Smooth(k));
                // 칸막이에 부딪혀 튀는 반경 바운스 (감쇠)
                radius += 16f * Mathf.Exp(-k * 5.5f) *
                    Mathf.Abs(Mathf.Sin(k * 26f));
            }
            _ballRadius = radius;

            // 낙하 구간 각도 덜컹임 (칸막이 충돌 지터, 종료 시 0)
            float jitter = 0f;
            if (t > 0.80f)
            {
                float k = (t - 0.80f) / 0.20f;
                jitter = 3.2f * Mathf.Exp(-k * 4.5f) *
                    Mathf.Sin(k * 64f) * (1f - Smooth(
                        Mathf.Clamp01((t - 0.93f) / 0.07f)));
            }
            _ballAngle += jitter;

            // 칸막이 통과 소리: 상대 각도가 칸 경계를 넘을 때마다
            int cell = RelCell();
            if (cell != _lastRelCell)
            {
                _lastRelCell = cell;
                if (t > 0.45f &&
                    _spinTime - _lastTickAt > 0.07f)
                {
                    _lastTickAt = _spinTime;
                    _clatterAlt = !_clatterAlt;
                    SoundManager.Ensure().PlaySfx(
                        t > 0.80f ? "clatter" : "tick");
                }
            }

            // 마지막 구간 줌인 (슬로모 체감은 감속 곡선이 만듭니다)
            _zoom = 1f + 0.11f * Smooth(
                Mathf.Clamp01((t - 0.70f) / 0.30f));
            ApplyTransforms();

            if (t >= 1f)
            {
                _spinning = false;
                _settledPocket = _nextPocket;
                _ballAngle = _rotorAngle +
                    _settledPocket * PocketDeg;
                _ballRadius = PocketRadius;
                ApplyTransforms();
                SoundManager.Ensure().PlaySfx("pocket");
                SettleSpin();
            }
        }

        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        private void ApplyTransforms()
        {
            if (_table == null) return;
            _table.localScale = new Vector3(_zoom,
                EllipseY * _zoom, 1f);
            if (_metal != null) _metal.SetAngle(_rotorAngle);
            float rad = _ballAngle * Mathf.Deg2Rad;
            float bx = Mathf.Cos(rad) * _ballRadius;
            float by = Mathf.Sin(rad) * _ballRadius;
            // 줌 시 구슬 쪽으로 살짝 팬
            _table.anchoredPosition = TableCenter +
                new Vector2(bx * 0.05f * (_zoom - 1f) * 10f,
                    by * 0.03f * (_zoom - 1f) * 10f);
            if (_rotor != null)
                _rotor.localRotation =
                    Quaternion.Euler(0f, 0f, _rotorAngle);
            if (_ball != null)
            {
                Place(_ball.rectTransform, bx, by, 34, 34);
                // 구슬도 타원 압축 보정으로 동그랗게
                _ball.rectTransform.localScale =
                    new Vector3(1f, 1f / EllipseY, 1f);
            }
            if (_ballShadow != null)
                Place(_ballShadow.rectTransform, bx + 7f, by - 11f,
                    42, 42);
        }

        private Vector2 PocketScreenPos(int pocket)
        {
            float a = (_rotorAngle + pocket * PocketDeg) *
                Mathf.Deg2Rad;
            return TableCenter + new Vector2(
                Mathf.Cos(a) * PocketRadius * _zoom,
                Mathf.Sin(a) * PocketRadius * EllipseY * _zoom);
        }

        private void SettleSpin()
        {
            float multiplier = _pockets[_nextPocket];
            _bestMultiplier = Math.Max(_bestMultiplier, multiplier);
            int payout = (int)Math.Round(
                _pendingBet * multiplier * _payoutScale);
            _totalPayout += payout;
            int net = payout - _pendingBet;
            if (_usePersonal) _personalNet += net;
            else _factionNet += net;
            _status.text = multiplier <= 0f
                ? L.F("roulette_result_lose", _pendingBet)
                : multiplier < 1f
                    ? L.F("roulette_result_half", _pendingBet, payout)
                    : L.F("roulette_result_win",
                        (multiplier * _payoutScale).ToString("0.0"),
                        _pendingBet, payout);
            // 당첨 포켓 글로우 켜기 (로터와 함께 회전)
            _highlight = _nextPocket;
            if (_winGlow != null)
            {
                _winGlow.rectTransform.localRotation =
                    Quaternion.Euler(0f, 0f,
                        _nextPocket * PocketDeg);
                _winGlow.color = new Color(1f, 0.88f, 0.35f, 0.55f);
            }
            RectTransform root = GetComponent<RectTransform>();
            Vector2 pocketPos = PocketScreenPos(_nextPocket);
            if (multiplier >= 3f)
            {
                MinigameFx.Flash(root,
                    new Color(1f, 0.8f, 0.25f), 0.4f);
                MinigameFx.CoinRain(root, 40);
                MinigameFx.Burst(root, pocketPos,
                    new Color(1f, 0.85f, 0.3f), 34, 380f);
                SoundManager.Ensure().PlaySfx("coin");
            }
            else if (multiplier >= 1f)
            {
                MinigameFx.Burst(root, pocketPos,
                    new Color(0.5f, 1f, 0.55f), 24, 300f);
                SoundManager.Ensure().PlaySfx("win");
            }
            else if (multiplier <= 0f)
                MinigameFx.Flash(root,
                    new Color(0.7f, 0.15f, 0.15f), 0.22f);
            if (net != 0)
                MinigameFx.FloatingText(root,
                    pocketPos + new Vector2(0f, 52f),
                    (net > 0 ? "+" : "") + net,
                    net > 0 ? new Color(1f, 0.88f, 0.35f)
                            : new Color(1f, 0.45f, 0.4f), 34);
            MinigameFx.RingPulse(root, pocketPos,
                new Color(1f, 0.9f, 0.45f), 150f);
            _nextPocket = _rng.Next(PocketCount);
            RefreshInfo();
        }

        /// <summary>뒤로: 베팅 전이면 명령을 쓰지 않고 취소하고,
        /// 이미 돌렸으면 현재 손익으로 정산한 뒤 결과 확인으로 넘어갑니다.
        /// 패스 자동 처리는 패스 버튼을 눌렀을 때만 합니다.</summary>
        private void OnBack()
        {
            if (_applied) { Close(_resultMsg); return; }
            if (_totalWagered <= 0 && !_spinning) { Close(null); return; }
            Finish();
        }

        private bool _autoShown;
        private void Finish()
        {
            if (!_autoShown && !_applied)
            {
                _autoShown = true;
                AutoProgressView.Show(
                    GetComponent<RectTransform>(),
                    L.Get("cmd_commerce_auto"), _executor, _intel,
                    L.Get("auto_cap_pass"), "🎡", FinishAuto);
                return;
            }
            FinishAuto();
        }

        private void FinishAuto()
        {
            if (_applied)
            {
                Close(_resultMsg);
                return;
            }
            if (_spinning)
            {
                // 회전 중 종료: 최종 착지 상태로 스냅하고 정산합니다.
                _spinning = false;
                _rotorAngle = _spinRotorFrom + _spinRotorTravel;
                _settledPocket = _nextPocket;
                _ballAngle = _rotorAngle +
                    _settledPocket * PocketDeg;
                _ballRadius = PocketRadius;
                ApplyTransforms();
                SettleSpin();
            }
            _applied = true;
            float ratio = _totalWagered > 0
                ? _totalPayout / (float)_totalWagered : 0f;
            string msg;
            float score;
            if (_totalWagered <= 0)
            {
                // 시작 전 패스: 자동 상업 명령으로 처리
                score = GameState.PassFloorForStat(_intel);
                msg = _state.PassMinigame(_state.PlayerFactionId,
                    _city.id, GameState.CityCommand.Commerce, _rng);
            }
            else
            {
                // 도중 패스: 성과 하한 보장(베팅 손익은 이미 확정)
                score = GameState.PassScore(Mathf.Clamp01(
                    0.15f + ratio * 0.45f + _bestMultiplier / 25f), _intel);
                msg = _state.ApplyCommerceRouletteResult(
                    _state.PlayerFactionId, _city.id, score,
                    _factionNet, _personalNet, _rng);
            }
            _resultMsg = msg;
            _status.text = (msg ?? L.Get("roulette_cannot")) + " · " +
                L.Get(GameState.GradeKey(GameState.GradeOf(score)));
            _spinButton.gameObject.SetActive(false);
            _finishButton.GetComponentInChildren<Text>().text =
                L.Get("confirm");
            _finishButton.onClick.RemoveAllListeners();
            _finishButton.onClick.AddListener(() => Close(msg));
            RefreshInfo();
        }

        private void Close(string msg)
        {
            if (_onComplete != null) _onComplete(msg);
            UiTransitions.PopOutAndDestroy(gameObject);
        }

        private static void Place(RectTransform rt, float x, float y,
            float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        // ---------- 코드 생성 텍스처 (실물 질감) ----------

        private static Sprite _rimSprite;
        private static Sprite _wedgeSprite;
        private static Sprite _coneSprite;
        private static Sprite _sphereSprite;

        private static Sprite MakeSprite(Texture2D tex)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
        }

        /// <summary>목재 림 + 금테 + 광택 구슬 트랙 + 다이아 디플렉터.</summary>
        private static Sprite RimSprite()
        {
            if (_rimSprite != null) return _rimSprite;
            const int size = 512;
            Texture2D tex = new Texture2D(size, size,
                TextureFormat.RGBA32, false);
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                Color c = Color.clear;
                if (r <= 1f && r > 0.795f)
                {
                    if (r > 0.975f)
                    {
                        // 바깥 금테
                        float shine = 0.75f + 0.25f *
                            Mathf.Sin(ang * 2f + 0.8f);
                        c = new Color(0.80f * shine, 0.62f * shine,
                            0.24f * shine);
                    }
                    else if (r > 0.925f)
                    {
                        // 목재 테두리 (나이테 결)
                        float grain = 0.82f + 0.18f *
                            Mathf.Sin(ang * 36f + r * 60f);
                        float light = 0.8f + 0.35f *
                            Mathf.Max(0f, Mathf.Sin(ang + 2.2f));
                        c = new Color(0.36f * grain * light,
                            0.20f * grain * light,
                            0.10f * grain * light);
                    }
                    else if (r > 0.905f)
                    {
                        c = new Color(0.85f, 0.68f, 0.30f); // 금줄
                    }
                    else if (r > 0.825f)
                    {
                        // 구슬 트랙: 어두운 광택면 + 빛 반사 띠
                        float refl = Mathf.Pow(Mathf.Max(0f,
                            Mathf.Sin(ang + 2.4f)), 6f);
                        float bowl = 1f - Mathf.Abs(r - 0.865f) *
                            9f;
                        float v = 0.16f + 0.10f * bowl +
                            0.30f * refl;
                        c = new Color(v * 0.9f, v * 0.85f, v);
                        // 다이아몬드 디플렉터 4개
                        for (int d = 0; d < 4; d++)
                        {
                            float da = d * Mathf.PI / 2f +
                                Mathf.PI / 4f;
                            float dd = Mathf.Abs(Mathf.DeltaAngle(
                                ang * Mathf.Rad2Deg,
                                da * Mathf.Rad2Deg));
                            if (dd < 2.6f &&
                                Mathf.Abs(r - 0.865f) < 0.022f)
                                c = new Color(0.90f, 0.74f, 0.34f);
                        }
                    }
                    else
                    {
                        // 트랙 안쪽 벽 그림자
                        float v = 0.10f + (r - 0.795f) * 1.4f;
                        c = new Color(v, v * 0.9f, v * 0.8f);
                    }
                    if (r > 0.995f) c.a = (1f - r) / 0.005f;
                }
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            _rimSprite = MakeSprite(tex);
            return _rimSprite;
        }

        /// <summary>포켓 부채꼴 (annulus sector, +x 중심, 음영 포함).
        /// 흰색으로 그려 포켓 색으로 틴트합니다.</summary>
        private static Sprite WedgeSprite()
        {
            if (_wedgeSprite != null) return _wedgeSprite;
            const int size = 512;
            Texture2D tex = new Texture2D(size, size,
                TextureFormat.RGBA32, false);
            float half = size / 2f;
            float halfDeg = PocketDeg / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angDeg = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                Color c = Color.clear;
                // 포켓 링: 반지름 0.585 ~ 0.795 (로터 580 기준
                // 170 ~ 231, 포켓 중심 196)
                if (r > 0.585f && r < 0.795f &&
                    Mathf.Abs(angDeg) < halfDeg)
                {
                    // 안쪽이 깊고 바깥쪽이 밝은 오목 음영 +
                    // 경계 근처 그림자
                    float depth = 0.62f + 0.38f *
                        ((r - 0.585f) / 0.21f);
                    float edge = 1f - 0.35f * Mathf.Pow(
                        Mathf.Abs(angDeg) / halfDeg, 6f);
                    float v = depth * edge;
                    c = new Color(v, v, v);
                    if (r > 0.782f) // 바깥 금속 립 하이라이트
                        c = new Color(1.15f, 1.10f, 0.95f);
                }
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            _wedgeSprite = MakeSprite(tex);
            return _wedgeSprite;
        }

        /// <summary>중앙 콘: 방사 음영 + 금 링.</summary>
        private static Sprite ConeSprite()
        {
            if (_coneSprite != null) return _coneSprite;
            const int size = 512;
            Texture2D tex = new Texture2D(size, size,
                TextureFormat.RGBA32, false);
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                Color c = Color.clear;
                if (r < 0.59f)
                {
                    if (r > 0.565f)
                    {
                        c = new Color(0.82f, 0.64f, 0.26f);
                    }
                    else
                    {
                        // 원뿔: 중심이 솟고 빛 방향 음영 + 스포크 결
                        float light = 0.55f + 0.45f *
                            Mathf.Max(0f, Mathf.Cos(ang - 2.2f)) *
                            (1f - r);
                        float spoke = 0.92f + 0.08f *
                            Mathf.Sin(ang * 12f);
                        float v = (0.30f + 0.55f * light) * spoke;
                        c = new Color(v * 0.55f, v * 0.75f,
                            v * 0.58f);
                    }
                }
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            _coneSprite = MakeSprite(tex);
            return _coneSprite;
        }

        /// <summary>구슬/손잡이용 구 음영 (하이라이트 포함).</summary>
        private static Sprite SphereSprite()
        {
            if (_sphereSprite != null) return _sphereSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size,
                TextureFormat.RGBA32, false);
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r2 = dx * dx + dy * dy;
                Color c = Color.clear;
                if (r2 < 1f)
                {
                    float nz = Mathf.Sqrt(1f - r2);
                    // 광원 방향 (-0.45, 0.55, 0.7) 정규화 근사
                    float diff = Mathf.Max(0f,
                        dx * -0.45f + dy * 0.55f + nz * 0.70f);
                    float spec = Mathf.Pow(diff, 24f);
                    float v = 0.35f + 0.65f * diff;
                    c = new Color(
                        Mathf.Clamp01(v + spec),
                        Mathf.Clamp01(v + spec),
                        Mathf.Clamp01(v * 1.02f + spec));
                    if (r2 > 0.94f) c.a = (1f - Mathf.Sqrt(r2)) /
                        0.03f;
                }
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            _sphereSprite = MakeSprite(tex);
            return _sphereSprite;
        }
    }
}
