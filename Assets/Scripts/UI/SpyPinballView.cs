using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 첩자 미션 핀볼 미니게임. 자동 첩자 구독은 성과가 제한되어
    /// 기본 정보(1단계)만 가끔 얻고, 수동으로 첩자 미션을 고를
    /// 때만 이 화면이 열립니다.
    ///
    /// 지력이 높을수록 공이 많고 점수 배수가 큽니다. 범퍼와 목표
    /// 지점을 맞힐수록 점수가 쌓이고, 많이 딸수록 얻는 정보 단계가
    /// 오릅니다(도시 정보→장수 위치→동맹→금/쌀 총량). 안전/베팅/
    /// 올인 중 위험도를 고를 수 있는데, 쓸데없이 올인하면 발각
    /// 확률이 크게 올라 잡힐 수 있습니다(포로). 이미지 없이 코드
    /// 생성 도형/색상만 사용합니다.
    /// </summary>
    public class SpyPinballView : MonoBehaviour
    {
        private const float BoardW = 560f;
        private const float BoardH = 620f;
        private const float BallR = 13f;
        private const float Gravity = 900f;

        private GameState _state;
        private City _city;
        private string _targetFactionId;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private Officer _executor;
        private int _intel = 40;
        private int _ballsTotal;
        private int _ballsLeft;
        private int _multiplier = 1;
        private int _betTier; // 0 안전 / 1 베팅 / 2 올인
        private bool _useTreasury; // 군주면 국가 자금 기본
        private Button _fundButton;
        private int _points;
        private bool _applied;
        private bool _started;
        private string _resultMsg;
        private bool _ballActive;
        private Vector2 _ballPos;
        private Vector2 _ballVel;
        private float _leftFlipper;
        private float _rightFlipper;
        private float _trailTimer;

        private RectTransform _board;
        private RectTransform _ball;
        private RectTransform _leftFlipRect;
        private RectTransform _rightFlipRect;
        private Text _info;
        private Text _status;
        private Button _launchButton;
        private Button _collectButton;

        private class Bumper
        {
            public Vector2 Pos;
            public float Radius;
            public int Score;
            public string Label;
            public RectTransform Rect;
            public float Flash;
        }

        private readonly List<Bumper> _bumpers = new List<Bumper>();

        public static SpyPinballView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("SpyPinball",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SpyPinballView view = go.AddComponent<SpyPinballView>();
            view.Build(state, city, onComplete);
            return view;
        }

        private void Build(GameState state, City city,
            Action<string> onComplete)
        {
            _state = state;
            _city = city;
            _onComplete = onComplete;
            CityState cs;
            _targetFactionId = _state.Cities.TryGetValue(city.id, out cs)
                ? cs.OwnerFactionId : "Neutral";
            _executor = _state.BestSpyOfficer(_state.PlayerFactionId);
            _useTreasury = _state.CanUseTreasuryForOfficial;
            _intel = _executor != null
                ? _state.EffectiveIntelligence(_executor) : 40;
            // 지력이 높을수록 공이 많고 배수가 큽니다.
            _ballsTotal = 2 + _intel / 25;          // 지력 40→3, 100→6
            _ballsLeft = _ballsTotal;
            _multiplier = 1 + _intel / 50;          // 지력 100→3배

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.88f, CommandKind.Spy);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.08f, 0.13f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("spy_title", L.Name(_city),
                    _state.FactionName(_targetFactionId)),
                27, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 330, 1100, 38);

            Text intro = UiFactory.CreateText(root, "Intro",
                L.F("spy_intro", GameState.SpyMissionCost),
                16, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(intro.rectTransform, 0, 282, 1140, 52);

            _board = UiFactory.CreatePanel(root, "Board",
                new Color(0.12f, 0.13f, 0.22f));
            Place(_board, -170, -40, BoardW, BoardH);

            // 범퍼/목표: 위쪽일수록 고득점 정보 지점
            AddBumper(new Vector2(0, 240), 34, 300, "spy_target_treasury");
            AddBumper(new Vector2(-170, 170), 30, 200, "spy_target_alliance");
            AddBumper(new Vector2(170, 170), 30, 200, "spy_target_officers");
            AddBumper(new Vector2(-110, 60), 28, 120, "spy_target_city");
            AddBumper(new Vector2(110, 60), 28, 120, "spy_target_city");
            AddBumper(new Vector2(0, -40), 26, 80, "spy_target_city");
            AddBumper(new Vector2(-190, -130), 24, 50, "spy_target_city");
            AddBumper(new Vector2(190, -130), 24, 50, "spy_target_city");

            _leftFlipRect = UiFactory.CreatePanel(_board, "LeftFlipper",
                UiFactory.Accent);
            Place(_leftFlipRect, -95, -262, 130, 18);
            _rightFlipRect = UiFactory.CreatePanel(_board, "RightFlipper",
                UiFactory.Accent);
            Place(_rightFlipRect, 95, -262, 130, 18);

            _ball = UiFactory.CreatePanel(_board, "Ball",
                new Color(0.95f, 0.9f, 0.6f));
            Image ballImage = _ball.GetComponent<Image>();
            if (ballImage != null) ballImage.sprite = UiFactory.CircleSprite();
            Place(_ball, 240, -240, BallR * 2, BallR * 2);
            _ballPos = new Vector2(240, -240);

            float panelX = 330f;
            _info = UiFactory.CreateText(root, "Info", "", 18,
                UiFactory.TextMain, TextAnchor.UpperLeft);
            Place(_info.rectTransform, panelX, 150, 430, 190);
            _status = UiFactory.CreateText(root, "Status",
                L.Get("spy_pick_risk"), 17, UiFactory.TextSub,
                TextAnchor.UpperLeft);
            Place(_status.rectTransform, panelX, 20, 430, 90);

            string[] riskKeys =
                { "spy_risk_safe", "spy_risk_bet", "spy_risk_allin" };
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                Button risk = UiFactory.CreateButton(root, "Risk_" + i,
                    L.Get(riskKeys[i]), 16,
                    i == 2 ? new Color(0.55f, 0.25f, 0.25f)
                           : UiFactory.PanelLight,
                    () => PickRisk(captured));
                Place(risk.GetComponent<RectTransform>(),
                    panelX, -70 - i * 56, 400, 48);
            }

            _fundButton = UiFactory.CreateButton(root, "FundSource",
                "", 15, UiFactory.PanelLight, () =>
                {
                    if (!_state.CanUseTreasuryForOfficial ||
                        _betTier != 0 || _started) return;
                    _useTreasury = !_useTreasury;
                    RefreshInfo();
                });
            Place(_fundButton.GetComponent<RectTransform>(),
                panelX, -212, 400, 36);
            _launchButton = UiFactory.CreateButton(root, "Launch",
                L.Get("spy_launch"), 20, UiFactory.Accent, Launch);
            Place(_launchButton.GetComponent<RectTransform>(),
                panelX, -262, 400, 48);
            _collectButton = UiFactory.CreateButton(root, "Collect",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight, Collect);
            Place(_collectButton.GetComponent<RectTransform>(),
                panelX, -316, 400, 50);

            Button left = UiFactory.CreateButton(root, "FlipLeft",
                L.Get("spy_flip_left"), 17, UiFactory.PanelLight,
                () => Flip(true));
            Place(left.GetComponent<RectTransform>(), -330, -330, 240, 48);
            Button right = UiFactory.CreateButton(root, "FlipRight",
                L.Get("spy_flip_right"), 17, UiFactory.PanelLight,
                () => Flip(false));
            Place(right.GetComponent<RectTransform>(), -40, -330, 240, 48);

            UiFactory.CreateBackButton(root, OnBack);
            RefreshInfo();
        }

        private void AddBumper(Vector2 pos, float radius, int score,
            string labelKey)
        {
            RectTransform rect = UiFactory.CreatePanel(_board,
                "Bumper_" + _bumpers.Count,
                new Color(0.30f, 0.35f, 0.60f));
            Image img = rect.GetComponent<Image>();
            if (img != null)
            {
                // 고득점일수록 보석, 나머지는 글로우 범퍼
                img.sprite = score >= 200
                    ? MinigameFx.DiamondSprite()
                    : MinigameFx.GlowSprite();
                img.color = score >= 300
                    ? new Color(1f, 0.8f, 0.3f)
                    : score >= 200
                        ? new Color(0.55f, 0.9f, 1f)
                        : new Color(0.45f, 0.6f, 1f);
                img.raycastTarget = false;
            }
            Place(rect, pos.x, pos.y, radius * 2, radius * 2);
            Text label = UiFactory.CreateText(rect, "Label",
                L.Get(labelKey), 13, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(label.rectTransform, 0, 0, radius * 2 + 30, 30);
            _bumpers.Add(new Bumper
            {
                Pos = pos, Radius = radius, Score = score,
                Label = L.Get(labelKey), Rect = rect,
            });
        }

        private void PickRisk(int tier)
        {
            if (_applied || _points > 0 || _ballActive) return;
            _betTier = tier;
            if (tier == 1 && _executor != null &&
                !_state.SpendOfficialGold(_executor.id, 30,
                    _useTreasury))
            {
                _betTier = 0;
                _status.text = L.Get("fund_no_money");
            }
            else if (tier == 2 && _executor != null)
            {
                int all = Math.Min(150,
                    _state.OfficialBalance(_executor.id,
                        _useTreasury));
                if (all <= 0 ||
                    !_state.SpendOfficialGold(_executor.id, all,
                        _useTreasury))
                {
                    _betTier = 0;
                    _status.text = L.Get("fund_no_money");
                }
                else
                {
                    // 올인: 배수 추가, 대신 발각 위험 급증
                    _multiplier += 1;
                    _status.text = L.F("spy_allin_on", all);
                }
            }
            else _status.text = L.Get("spy_risk_set");
            RefreshInfo();
        }

        private void Launch()
        {
            if (_applied || _ballActive || _ballsLeft <= 0) return;
            _ballsLeft--;
            _started = true;
            _ballActive = true;
            _ballPos = new Vector2(240, -240);
            _ballVel = new Vector2(-60f - _rng.Next(80),
                1050f + _rng.Next(250));
            _status.text = L.Get("spy_ball_live");
            RefreshInfo();
        }

        private void Flip(bool left)
        {
            if (left) _leftFlipper = 0.18f;
            else _rightFlipper = 0.18f;
            if (!_ballActive) return;
            // 플리퍼 근처 공을 위로 쳐올립니다.
            Vector2 flipperPos = new Vector2(left ? -95 : 95, -262);
            if (Vector2.Distance(_ballPos, flipperPos) < 105f &&
                _ballVel.y < 250f)
            {
                _ballVel = new Vector2(
                    (left ? 1f : -1f) * (180f + _rng.Next(160)),
                    780f + _rng.Next(220));
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) ||
                Input.GetKeyDown(KeyCode.A)) Flip(true);
            if (Input.GetKeyDown(KeyCode.RightArrow) ||
                Input.GetKeyDown(KeyCode.D)) Flip(false);
            if (_leftFlipper > 0f)
            {
                _leftFlipper -= Time.deltaTime;
                _leftFlipRect.localRotation =
                    Quaternion.Euler(0, 0, 28f);
            }
            else _leftFlipRect.localRotation = Quaternion.identity;
            if (_rightFlipper > 0f)
            {
                _rightFlipper -= Time.deltaTime;
                _rightFlipRect.localRotation =
                    Quaternion.Euler(0, 0, -28f);
            }
            else _rightFlipRect.localRotation = Quaternion.identity;

            foreach (Bumper b in _bumpers)
            {
                if (b.Flash <= 0f) continue;
                b.Flash -= Time.deltaTime;
                Image img = b.Rect.GetComponent<Image>();
                if (img != null)
                    img.color = b.Flash > 0f
                        ? UiFactory.Accent
                        : new Color(0.30f, 0.35f, 0.60f);
            }

            if (!_ballActive) return;
            float dt = Math.Min(Time.deltaTime, 0.033f);
            _ballVel.y -= Gravity * dt;
            _ballPos += _ballVel * dt;

            float halfW = BoardW / 2f - BallR;
            float halfH = BoardH / 2f - BallR;
            if (_ballPos.x < -halfW)
            {
                _ballPos.x = -halfW;
                _ballVel.x = Math.Abs(_ballVel.x) * 0.82f;
            }
            else if (_ballPos.x > halfW)
            {
                _ballPos.x = halfW;
                _ballVel.x = -Math.Abs(_ballVel.x) * 0.82f;
            }
            if (_ballPos.y > halfH)
            {
                _ballPos.y = halfH;
                _ballVel.y = -Math.Abs(_ballVel.y) * 0.82f;
            }

            foreach (Bumper b in _bumpers)
            {
                Vector2 delta = _ballPos - b.Pos;
                float dist = delta.magnitude;
                float minDist = b.Radius + BallR;
                if (dist >= minDist || dist < 0.01f) continue;
                Vector2 normal = delta / dist;
                _ballPos = b.Pos + normal * minDist;
                float dot = _ballVel.x * normal.x +
                            _ballVel.y * normal.y;
                if (dot < 0f)
                    _ballVel -= (1.85f * dot) * normal;
                _ballVel += normal * 260f;
                int gained = b.Score * _multiplier;
                _points += gained;
                b.Flash = 0.25f;
                // 범퍼 명중: 보드 좌표 -> 루트 좌표로 변환해 폭발
                Vector2 rootPos = b.Pos + new Vector2(-170f, -40f);
                MinigameFx.Burst(GetComponent<RectTransform>(),
                    rootPos, new Color(0.6f, 0.9f, 1f), 16, 240f);
                MinigameFx.RingPulse(GetComponent<RectTransform>(),
                    rootPos, new Color(1f, 0.9f, 0.45f),
                    b.Radius * 3.2f);
                MinigameFx.FloatingText(
                    GetComponent<RectTransform>(),
                    rootPos + new Vector2(0f, 44f),
                    "+" + gained, new Color(1f, 0.9f, 0.45f), 28);
                _status.text = L.F("spy_bumper_hit", b.Label, gained,
                    _points);
                RefreshInfo();
            }

            // 플리퍼 구간: 공이 아래로 떨어질 때 플리퍼가 켜져 있으면 반사
            if (_ballPos.y < -245f && _ballVel.y < 0f)
            {
                bool leftZone = _ballPos.x < -20f && _ballPos.x > -180f;
                bool rightZone = _ballPos.x > 20f && _ballPos.x < 180f;
                if ((leftZone && _leftFlipper > 0f) ||
                    (rightZone && _rightFlipper > 0f))
                {
                    _ballVel = new Vector2(
                        (leftZone ? 1f : -1f) * (160f + _rng.Next(180)),
                        760f + _rng.Next(240));
                    _ballPos.y = -245f;
                }
            }

            if (_ballPos.y < -halfH - 10f)
            {
                _ballActive = false;
                _status.text = _ballsLeft > 0
                    ? L.F("spy_ball_drained", _ballsLeft)
                    : L.Get("spy_no_balls");
                RefreshInfo();
            }
            Place(_ball, _ballPos.x, _ballPos.y, BallR * 2, BallR * 2);
            // 공 잔상 궤적
            _trailTimer -= Time.deltaTime;
            if (_ballActive && _trailTimer <= 0f)
            {
                _trailTimer = 0.03f;
                MinigameFx.Tracer(GetComponent<RectTransform>(),
                    _ballPos + new Vector2(-170f, -40f),
                    _ballPos + new Vector2(-170f, -40f) -
                        _ballVel * 0.03f,
                    new Color(0.65f, 0.85f, 1f, 0.7f));
            }
        }

        private int CurrentLevel()
        {
            return _points >= 3000 ? 4
                : _points >= 1800 ? 3
                : _points >= 900 ? 2
                : _points >= 300 ? 1 : 0;
        }

        private void RefreshInfo()
        {
            int personal = _executor != null
                ? _state.PersonalGoldOf(_executor.id) : 0;
            int level = CurrentLevel();
            _info.text = L.F("spy_info",
                _executor != null ? L.Name(_executor) : "-",
                _intel, _state.TreasuryGold, personal, _ballsLeft,
                _ballsTotal, _multiplier, _points,
                L.Get(_useTreasury ? "fund_source_treasury"
                    : "fund_source_personal")) +
                "\n" + (level > 0
                    ? L.Get(GameState.IntelLevelKey(level))
                    : L.Get("spy_level_none"));
            if (_fundButton != null)
            {
                _fundButton.GetComponentInChildren<Text>().text =
                    L.F("fund_toggle", L.Get(_useTreasury
                        ? "fund_source_treasury"
                        : "fund_source_personal"));
                _fundButton.interactable = !_applied &&
                    _state.CanUseTreasuryForOfficial &&
                    _betTier == 0 && !_started;
                _fundButton.GetComponent<Image>().color = _useTreasury
                    ? UiFactory.Accent : UiFactory.PanelLight;
            }
        }

        /// <summary>뒤로: 공을 쏘기 전(베팅 전)이면 취소하고,
        /// 이미 시작했으면 현재 점수로 정산합니다. 베팅금은 정산에 포함됩니다.</summary>
        private void OnBack()
        {
            if (_applied) { Close(_resultMsg); return; }
            if (!_started && _betTier == 0 && !_ballActive)
            {
                Close(null);
                return;
            }
            Collect();
        }

        private void Collect()
        {
            if (_applied)
            {
                Close(_resultMsg);
                return;
            }
            _applied = true;
            _ballActive = false;
            // 패스 원칙: 자동 첩자 수준(기본~장수 위치 정보)에
            // 해당하는 점수 하한을 보장합니다. 이미 선택한
            // 베팅/올인 위험은 그대로 남습니다.
            _points = Math.Max(_points, 900);
            string msg = _state.ApplySpyPinballResult(
                _state.PlayerFactionId, _targetFactionId, _city.id,
                _points, _betTier, _rng);
            float score = Math.Max(0f, Math.Min(1f, _points / 3500f));
            _resultMsg = msg;
            _status.text = (msg ?? L.Get("spy_cannot")) + " · " +
                L.Get(GameState.GradeKey(GameState.GradeOf(score)));
            _launchButton.gameObject.SetActive(false);
            _collectButton.GetComponentInChildren<Text>().text =
                L.Get("confirm");
            _collectButton.onClick.RemoveAllListeners();
            _collectButton.onClick.AddListener(() => Close(msg));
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
    }
}
