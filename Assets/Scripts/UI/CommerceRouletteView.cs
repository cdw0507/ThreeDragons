using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 상업 룰렛 미니게임. 상업 발달은 확실한 도박이라 룰렛으로
    /// 결정됩니다. 자동상업 구독이 켜져 있으면 수치로만 상업수치가
    /// 담당 능력치 비례 자동 상한까지 유지되고, 수동 상업을 고를 때만 이 화면이
    /// 열립니다.
    ///
    /// 설계 원칙: 지력 쪽은 도박 관련으로 다 합니다. 지력이 높을수록
    /// 유리한 칸(배당 1배 이상)이 많고 배당 배수가 크며, 지력 70
    /// 이상이면 다음 칸 미리보기, 90 이상이면 한 번 더 돌릴 수
    /// 있습니다. 베팅은 세력 자금/장수 개인돈 중 고를 수 있고
    /// 올인도 가능합니다. 결과에 따라 상업수치와 자금이 크게
    /// 오르내립니다. 성과 등급에 따라 공적과 지력 경험치가 쌓입니다.
    /// </summary>
    public class CommerceRouletteView : MonoBehaviour
    {
        private const int PocketCount = 12;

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

        private int _nextPocket;
        private bool _spinning;
        private float _spinTime;
        private int _highlight = -1;

        private Text _status;
        private Text _info;
        private Text _preview;
        private readonly Image[] _pocketImages = new Image[PocketCount];
        private readonly Color[] _pocketColors = new Color[PocketCount];
        private Button _spinButton;
        private Button _factionPoolButton;
        private Button _personalPoolButton;
        private Image _ball;
        private float _ballAngle;
        private Button _finishButton;

        public static CommerceRouletteView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("CommerceRoulette",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CommerceRouletteView view =
                go.AddComponent<CommerceRouletteView>();
            view.Build(state, city, onComplete);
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
                ? _state.EffectiveIntelligence(_executor) : 40;
            _payoutScale = 1f + _intel / 250f;
            _spinsLeft = _intel >= 90 ? 4 : 3;
            BuildWheel();
            _nextPocket = _rng.Next(PocketCount);

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.88f, CommandKind.Commerce);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.08f, 0.05f, 0.98f);

            CityState cs;
            int commerce = _state.Cities.TryGetValue(_city.id, out cs)
                ? cs.Commerce : 50;
            Text title = UiFactory.CreateText(root, "Title",
                L.F("roulette_title", L.Name(_city), commerce), 28,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1000, 38);

            Text intro = UiFactory.CreateText(root, "Intro",
                L.F("roulette_intro",
                    GameState.CommandCost(
                        GameState.CityCommand.Commerce)),
                16, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(intro.rectTransform, 0, 272, 1140, 52);

            // 룰렛 칸 12개를 원형으로 배치
            for (int i = 0; i < PocketCount; i++)
            {
                float angle = i * Mathf.PI * 2f / PocketCount;
                float x = Mathf.Sin(angle) * 300f;
                float y = 95f + Mathf.Cos(angle) * 118f;
                RectTransform cell = UiFactory.CreatePanel(root,
                    "Pocket_" + i, _pocketColors[i]);
                Place(cell, x, y, 108, 52);
                _pocketImages[i] = cell.GetComponent<Image>();
                string label = _pockets[i] <= 0f ? "0"
                    : "x" + _pockets[i].ToString("0.0");
                Text t = UiFactory.CreateText(cell, "Label", label, 20,
                    Color.white, TextAnchor.MiddleCenter);
                Place(t.rectTransform, 0, 0, 108, 52);
            }

            // 룰렛 중심 허브 + 공 + 반짝이 배경
            RectTransform hub = UiFactory.CreatePanel(root, "Hub",
                new Color(0.45f, 0.32f, 0.12f));
            hub.GetComponent<Image>().sprite =
                MinigameFx.CoinSprite();
            hub.GetComponent<Image>().raycastTarget = false;
            Place(hub, 0, 95, 120, 120);
            RectTransform ballRt = UiFactory.CreatePanel(root, "Ball",
                Color.white);
            _ball = ballRt.GetComponent<Image>();
            _ball.sprite = MinigameFx.GlowSprite();
            _ball.raycastTarget = false;
            Place(ballRt, 0, 213, 44, 44);
            MinigameFx.SparkleField(root,
                new Color(1f, 0.85f, 0.4f), 20);

            _preview = UiFactory.CreateText(root, "Preview", "", 17,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_preview.rectTransform, 0, -48, 1140, 30);
            _info = UiFactory.CreateText(root, "Info", "", 18,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_info.rectTransform, 0, -92, 1140, 56);
            _status = UiFactory.CreateText(root, "Status",
                _intel >= 90 ? L.Get("roulette_extra_spin") : "", 18,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, -138, 1140, 32);

            // 베팅 자금 선택: 세력 자금 / 장수 개인돈
            Button factionPool = _factionPoolButton =
                UiFactory.CreateButton(root,
                "PoolFaction", L.Get("roulette_pool_faction"), 16,
                UiFactory.PanelLight,
                () => { _usePersonal = false; RefreshInfo(); });
            Place(factionPool.GetComponent<RectTransform>(),
                -300, -188, 280, 42);
            Button personalPool = _personalPoolButton =
                UiFactory.CreateButton(root,
                "PoolPersonal", L.Get("roulette_pool_personal"), 16,
                UiFactory.PanelLight,
                () => { _usePersonal = true; RefreshInfo(); });
            Place(personalPool.GetComponent<RectTransform>(),
                0, -188, 280, 42);
            Button allIn = UiFactory.CreateButton(root, "AllIn",
                L.Get("roulette_allin"), 17,
                new Color(0.55f, 0.22f, 0.18f),
                () => { _allIn = true; RefreshInfo(); });
            Place(allIn.GetComponent<RectTransform>(),
                300, -188, 280, 42);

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
                    (i - 1) * 200f, -240, 180, 42);
            }

            _spinButton = UiFactory.CreateButton(root, "Spin",
                L.Get("roulette_spin"), 20, UiFactory.Accent, Spin);
            Place(_spinButton.GetComponent<RectTransform>(),
                -220, -300, 400, 50);
            _finishButton = UiFactory.CreateButton(root, "Finish",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                Finish);
            Place(_finishButton.GetComponent<RectTransform>(),
                220, -300, 400, 50);

            UiFactory.CreateBackButton(root, OnBack);
            RefreshInfo();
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
            for (int i = 0; i < PocketCount; i++)
                _pocketColors[i] = _pockets[i] >= 3f
                    ? new Color(0.62f, 0.45f, 0.10f)
                    : _pockets[i] >= 1f
                        ? new Color(0.20f, 0.45f, 0.25f)
                        : _pockets[i] > 0f
                            ? new Color(0.35f, 0.35f, 0.38f)
                            : new Color(0.45f, 0.18f, 0.18f);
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
            RefreshInfo();
        }

        private int _pendingBet;

        private void Update()
        {
            if (!_spinning) return;
            _spinTime += Time.deltaTime;
            // 하이라이트가 칸을 빠르게 돌다 결과 칸에서 멈춥니다
            int step = (int)(_spinTime * 18f);
            int totalSteps = 24 + _nextPocket;
            int current = Math.Min(step, totalSteps) % PocketCount;
            if (_spinTime >= 1.4f) current = _nextPocket;
            if (current != _highlight)
            {
                if (_highlight >= 0)
                    _pocketImages[_highlight].color =
                        _pocketColors[_highlight];
                _highlight = current;
                _pocketImages[_highlight].color =
                    new Color(0.95f, 0.85f, 0.35f);
            }
            // 공이 칸 궤도를 빠르게 돌다 결과 칸에서 멈춥니다
            float progress = Mathf.Clamp01(_spinTime / 1.4f);
            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            float targetAngle = _nextPocket * Mathf.PI * 2f /
                PocketCount;
            _ballAngle = Mathf.Lerp(_ballAngle,
                _ballAngle + Mathf.PI * 2f * 3f +
                (targetAngle - _ballAngle % (Mathf.PI * 2f)),
                eased * Time.deltaTime * 6f);
            if (_spinTime >= 1.4f) _ballAngle = targetAngle;
            if (_ball != null)
                Place(_ball.rectTransform,
                    Mathf.Sin(_ballAngle) * 300f,
                    95f + Mathf.Cos(_ballAngle) * 118f, 44, 44);
            if (_spinTime >= 1.4f)
            {
                _spinning = false;
                SettleSpin();
            }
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
            // 결과 연출: 배당에 비례해 화려하게
            RectTransform root = GetComponent<RectTransform>();
            float pa = _nextPocket * Mathf.PI * 2f / PocketCount;
            Vector2 pocketPos = new Vector2(
                Mathf.Sin(pa) * 300f, 95f + Mathf.Cos(pa) * 118f);
            if (multiplier >= 3f)
            {
                MinigameFx.Flash(root,
                    new Color(1f, 0.8f, 0.25f), 0.4f);
                MinigameFx.CoinRain(root, 40);
                MinigameFx.Burst(root, pocketPos,
                    new Color(1f, 0.85f, 0.3f), 34, 380f);
            }
            else if (multiplier >= 1f)
                MinigameFx.Burst(root, pocketPos,
                    new Color(0.5f, 1f, 0.55f), 24, 300f);
            else if (multiplier <= 0f)
                MinigameFx.Flash(root,
                    new Color(0.7f, 0.15f, 0.15f), 0.22f);
            if (net != 0)
                MinigameFx.FloatingText(root,
                    pocketPos + new Vector2(0f, 46f),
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

        private void Finish()
        {
            if (_applied)
            {
                Close(_resultMsg);
                return;
            }
            if (_spinning)
            {
                // 회전 중 종료: 결과를 즉시 확정하고 정산합니다.
                _spinning = false;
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
                score = GameState.MinigamePassScore;
                msg = _state.PassMinigame(_state.PlayerFactionId,
                    _city.id, GameState.CityCommand.Commerce, _rng);
            }
            else
            {
                // 도중 패스: 성과 하한 보장(베팅 손익은 이미 확정)
                score = GameState.PassScore(Mathf.Clamp01(
                    0.15f + ratio * 0.45f + _bestMultiplier / 25f));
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
    }
}
