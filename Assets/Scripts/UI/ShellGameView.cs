using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 야바위 미니게임 (통솔 성장용, 훈련 명령의 대안).
    /// 엎어진 잔 세 개 중 하나에 주사위를 넣고 잔을 이리저리 바꿔
    /// 섞은 뒤, 주사위가 들어있는 잔을 맞힙니다. 부대를 눈으로 쫓는
    /// 통솔 감각을 기르는 훈련으로, 통솔이 높을수록 섞는 속도가
    /// 체감상 느려지고(잔 이동을 눈으로 따라가기 쉬움) 통솔 70
    /// 이상이면 한 번, 90 이상이면 두 번 잔 속을 엿볼 수 있습니다.
    /// 라운드가 진행될수록 섞는 횟수가 늘고 속도가 빨라집니다.
    /// 성과 등급(보통/우수/퍼펙트)에 따라 공적과 통솔 경험치가
    /// 쌓이며 퍼펙트급에서 경험치가 크게 오릅니다. 개인돈 베팅으로
    /// 돈을 벌 수도 있습니다. 패스 버튼은 항상 보입니다: 시작
    /// 전이면 자동 훈련 명령으로, 도중이면 자동 성과 수준 하한으로
    /// 넘기고 베팅금은 돌려받습니다.
    /// </summary>
    public class ShellGameView : MonoBehaviour
    {
        private const int CupCount = 3;
        private const int RoundCount = 5;
        private static readonly float[] SlotX = { -290f, 0f, 290f };
        private const float CupY = 55f;
        // 뒤 라운드일수록 배점이 큽니다 (전부 맞혀야 퍼펙트).
        private static readonly float[] RoundWeights =
            { 1f, 1f, 1.2f, 1.4f, 1.6f };

        private enum Phase { Intro, Reveal, Shuffle, Guess, Show, Done }

        private GameState _state;
        private City _city;
        private CityState _cs;
        private Officer _executor;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private Phase _phase = Phase.Intro;
        private int _leadership = 50;
        private int _round;              // 0부터
        private int _correct;
        private float _weightedScore;
        private int _diceCup;            // 주사위가 든 잔의 정체(0~2)
        private readonly int[] _slotOfCup = { 0, 1, 2 };
        private readonly Button[] _cupButtons = new Button[CupCount];
        private readonly RectTransform[] _cupDice =
            new RectTransform[CupCount];
        private readonly RectTransform[] _cupShadows =
            new RectTransform[CupCount];
        private RectTransform _ballRt;
        private RectTransform _betDiceRt;
        private bool _betDiceTumbling;
        private int _diceFace = 6;
        private readonly List<int[]> _swaps = new List<int[]>();
        private int _swapIndex;
        private float _swapT;
        private float _swapDuration = 0.5f;
        private float _phaseTimer;
        private int _peeksLeft;
        private float _peekTimer;
        private int _bet;
        private bool _betSpent;
        private bool _useTreasury; // 군주면 국가 자금 기본
        private bool _betUseTreasury;
        private Button _fundButton;
        private bool _applied;
        private string _resultMsg;

        private Text _statusText;
        private Text _infoText;
        private RectTransform _introPanel;
        private Text _introStatus;
        private readonly Button[] _betButtons = new Button[4];
        private Button _peekButton;
        private Button _passButton;
        private Button _closeButton;

        private static readonly Color CupColor =
            new Color(0.42f, 0.30f, 0.18f);
        private static readonly Color CupDiceColor =
            new Color(0.85f, 0.65f, 0.25f);
        private static readonly Color CupWrongColor =
            new Color(0.55f, 0.25f, 0.22f);
        private static readonly Color CupRightColor =
            new Color(0.30f, 0.52f, 0.30f);

        public static ShellGameView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("ShellGame",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            ShellGameView view = go.AddComponent<ShellGameView>();
            Officer dialogueSpeaker =
                DialogueLines.Executor(state, city, "leadership");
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
            DialogueScroll.ShowContext(parent, "shell",
                dialogueSpeaker);
            return view;
        }

        private void Build(GameState state, City city,
            Action<string> onComplete)
        {
            _state = state;
            _city = city;
            _onComplete = onComplete;
            if (_state != null && _city != null)
            {
                _state.Cities.TryGetValue(_city.id, out _cs);
                _executor = _state.BestOfficerForCommand(_city.id,
                    _state.PlayerFactionId, GameState.CityCommand.Train);
                _useTreasury = _state.CanUseTreasuryForOfficial;
            }
            _leadership = _executor != null
                ? _state.EffectiveStat(_executor, "leadership") : 50;
            // 통솔이 높을수록 잔 속을 엿볼 기회가 생깁니다.
            _peeksLeft = _leadership >= 90 ? 2
                : _leadership >= 70 ? 1 : 0;

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Yabawi);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.08f, 0.06f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("yabawi_title",
                    _city != null ? L.Name(_city) : "",
                    _executor != null ? L.Name(_executor) : "-",
                    _leadership),
                27, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1120, 38);

            _statusText = UiFactory.CreateText(root, "Status",
                L.Get("yabawi_hint"), 19, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_statusText.rectTransform, 0, 280, 1120, 30);
            _infoText = UiFactory.CreateText(root, "Info", "", 17,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_infoText.rectTransform, 0, 244, 1120, 26);

            // 탁자
            RectTransform table = UiFactory.CreatePanel(root, "Table",
                new Color(0.20f, 0.14f, 0.09f));
            Place(table, 0, -28, 980, 26);

            for (int i = 0; i < CupCount; i++)
            {
                int cup = i;
                Button b = UiFactory.CreateButton(root, "Cup_" + i,
                    L.Get("yabawi_cup"), 30, CupColor,
                    () => Guess(cup));
                Place(b.GetComponent<RectTransform>(),
                    SlotX[i], CupY, 230, 190);
                // 잔 그림 (글자 버튼이 아니라 엎어진 잔)
                Image cupImg = b.GetComponent<Image>();
                if (cupImg != null)
                    cupImg.sprite = MinigameFx.CupSprite();
                Text cupLabel = b.GetComponentInChildren<Text>();
                if (cupLabel != null)
                {
                    cupLabel.fontSize = 20;
                    Place(cupLabel.rectTransform, 0, -78, 230, 34);
                }
                // 바닥 그림자+광택으로 잔 입체감
                _cupShadows[i] = RealFx.AddShadow(
                    b.GetComponent<RectTransform>(), 0.95f);
                RealFx.AddGloss(b.GetComponent<RectTransform>());
                // 주사위 그림 (공개 때만 표시)
                RectTransform diceRt = UiFactory.CreatePanel(
                    b.GetComponent<RectTransform>(), "Dice",
                    Color.white);
                Image dice = diceRt.GetComponent<Image>();
                dice.sprite = RealFx.DiceFaceSprite(6);
                dice.raycastTarget = false;
                Place(diceRt, 0, 6, 74, 74);
                diceRt.gameObject.SetActive(false);
                _cupDice[i] = diceRt;
                b.interactable = false;
                _cupButtons[i] = b;
            }

            // 공개 때 굴러나오는 공 (음영 구체+광택)
            _ballRt = UiFactory.CreatePanel(root, "Ball",
                new Color(0.85f, 0.28f, 0.22f));
            Image ballImg = _ballRt.GetComponent<Image>();
            ballImg.sprite = RealFx.SphereSprite();
            ballImg.raycastTarget = false;
            Place(_ballRt, 0, CupY - 55f, 58, 58);
            RealFx.AddGloss(_ballRt);
            _ballRt.gameObject.SetActive(false);

            _peekButton = UiFactory.CreateButton(root, "Peek",
                L.Get("yabawi_peek"), 18,
                new Color(0.35f, 0.42f, 0.55f), Peek);
            Place(_peekButton.GetComponent<RectTransform>(),
                0, -150, 420, 48);
            _peekButton.gameObject.SetActive(false);

            _passButton = UiFactory.CreateButton(root, "Pass",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                OnPass);
            Place(_passButton.GetComponent<RectTransform>(),
                -230, -292, 420, 48);
            _closeButton = UiFactory.CreateButton(root, "Close",
                L.Get("confirm"), 18, UiFactory.Accent, Close);
            Place(_closeButton.GetComponent<RectTransform>(),
                230, -292, 300, 48);
            _closeButton.gameObject.SetActive(false);

            UiFactory.CreateBackButton(root, OnBack);
            BuildIntro(root);
            RefreshInfo();
        }

        private void BuildIntro(RectTransform root)
        {
            _introPanel = UiFactory.CreatePanel(root, "Intro",
                new Color(0.13f, 0.11f, 0.08f, 0.97f));
            Place(_introPanel, 0, 0, 860, 440);
            Text body = UiFactory.CreateText(_introPanel, "IntroBody",
                L.F("yabawi_intro",
                    GameState.CommandCost(GameState.CityCommand.Train),
                    _leadership, _peeksLeft),
                19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(body.rectTransform, 0, 104, 780, 220);
            _introStatus = UiFactory.CreateText(_introPanel,
                "IntroStatus", "", 17, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(_introStatus.rectTransform, 0, -22, 780, 28);

            // 베팅할 때 텀블하는 주사위 아이콘
            _betDiceRt = UiFactory.CreatePanel(_introPanel, "BetDice",
                Color.white);
            Image betDice = _betDiceRt.GetComponent<Image>();
            betDice.sprite = RealFx.DiceFaceSprite(6);
            betDice.raycastTarget = false;
            Place(_betDiceRt, 378, 168, 62, 62);
            RealFx.AddShadow(_betDiceRt, 0.9f);

            int[] bets = { 0, 10, 30, 50 };
            for (int i = 0; i < bets.Length; i++)
            {
                int captured = bets[i];
                int index = i;
                Button b = UiFactory.CreateButton(_introPanel,
                    "Bet_" + captured,
                    captured == 0
                        ? L.Get("yabawi_bet_none")
                        : L.F("yabawi_bet", captured),
                    17, UiFactory.PanelLight,
                    () => OnBet(captured));
                Place(b.GetComponent<RectTransform>(),
                    -300f + index * 200f, -72, 180, 46);
                _betButtons[i] = b;
            }
            RefreshBets();
            _fundButton = UiFactory.CreateButton(_introPanel,
                "FundSource", "", 15, UiFactory.PanelLight, () =>
                {
                    if (!_state.CanUseTreasuryForOfficial) return;
                    _useTreasury = !_useTreasury;
                    RefreshBets();
                    RefreshInfo();
                });
            Place(_fundButton.GetComponent<RectTransform>(),
                0, -112, 420, 36);

            Button start = UiFactory.CreateButton(_introPanel, "Start",
                L.Get("yabawi_start"), 20, UiFactory.Accent, StartGame);
            Place(start.GetComponent<RectTransform>(), -255, -168,
                240, 54);
            Button pass = UiFactory.CreateButton(_introPanel, "PassIntro",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                OnPass);
            Place(pass.GetComponent<RectTransform>(), 0, -168, 240, 50);
            Button back = UiFactory.CreateButton(_introPanel, "Back",
                L.Get("back"), 18, UiFactory.PanelLight, Close);
            Place(back.GetComponent<RectTransform>(), 255, -168,
                240, 54);
        }

        private void OnBet(int bet)
        {
            _bet = bet;
            RefreshBets();
            Sfx(bet > 0 ? "coin" : "tick");
            if (_betDiceRt == null || _betDiceTumbling) return;
            _betDiceTumbling = true;
            Image img = _betDiceRt.GetComponent<Image>();
            if (img != null)
                img.sprite = RealFx.DiceFaceSprite(_rng.Next(1, 7));
            RealFx.Tumble(_betDiceRt, 0.65f, 2f,
                () => _betDiceTumbling = false);
        }

        private void RefreshBets()
        {
            if (_fundButton != null)
            {
                _fundButton.GetComponentInChildren<Text>().text =
                    L.F("fund_toggle", L.Get(_useTreasury
                        ? "fund_source_treasury"
                        : "fund_source_personal"));
                _fundButton.interactable =
                    _state.CanUseTreasuryForOfficial;
                _fundButton.GetComponent<Image>().color = _useTreasury
                    ? UiFactory.Accent : UiFactory.PanelLight;
            }
            int[] bets = { 0, 10, 30, 50 };
            for (int i = 0; i < bets.Length; i++)
            {
                if (_betButtons[i] == null) continue;
                Image img = _betButtons[i].GetComponent<Image>();
                if (img != null)
                    img.color = bets[i] == _bet
                        ? UiFactory.Accent : UiFactory.PanelLight;
            }
        }

        private void StartGame()
        {
            if (_phase != Phase.Intro || _applied) return;
            if (_bet > 0)
            {
                if (_executor == null ||
                    !_state.SpendOfficialGold(_executor.id, _bet,
                        _useTreasury))
                {
                    _introStatus.text = L.Get("fund_no_money");
                    return;
                }
                _betSpent = true;
                _betUseTreasury = _useTreasury;
            }
            _introPanel.gameObject.SetActive(false);
            _round = 0;
            Sfx("drum");
            StartRound();
        }

        private void StartRound()
        {
            // 잔 위치 초기화, 주사위 잔 무작위 선택 후 잠깐 보여줍니다.
            for (int i = 0; i < CupCount; i++)
            {
                _slotOfCup[i] = i;
                SetCupPosition(i, SlotX[i], CupY);
                SetCupLiftFx(i, 0f);
                SetCupLook(i, CupColor, L.Get("yabawi_cup"));
                _cupButtons[i].interactable = false;
            }
            if (_ballRt != null)
                _ballRt.gameObject.SetActive(false);
            _diceCup = _rng.Next(CupCount);
            _diceFace = _rng.Next(1, 7);
            SetCupLook(_diceCup, CupDiceColor,
                L.Get("yabawi_cup_dice"));
            // 잔이 들어올려지며 공이 굴러나옵니다
            LiftCup(_diceCup, 78f, 0.45f);
            RollBall(SlotX[_slotOfCup[_diceCup]], 0.35f);
            Sfx("whoosh");
            _phase = Phase.Reveal;
            _phaseTimer = 1.1f;
            _peekButton.gameObject.SetActive(false);
            _statusText.text = L.F("yabawi_reveal",
                _round + 1, RoundCount);
            RefreshInfo();
        }

        private void BeginShuffle()
        {
            SetCupLook(_diceCup, CupColor, L.Get("yabawi_cup"));
            // 잔을 탁자에 내려놓고 공을 숨깁니다
            for (int i = 0; i < CupCount; i++)
            {
                SetCupPosition(i, SlotX[_slotOfCup[i]], CupY);
                SetCupLiftFx(i, 0f);
            }
            if (_ballRt != null)
                _ballRt.gameObject.SetActive(false);
            Sfx("thud");
            _swaps.Clear();
            int swapCount = 3 + (_round + 1) * 2;
            int lastA = -1, lastB = -1;
            for (int i = 0; i < swapCount; i++)
            {
                int a = _rng.Next(CupCount);
                int b = _rng.Next(CupCount);
                if (a == b) b = (b + 1) % CupCount;
                // 같은 쌍을 바로 되돌리는 섞기는 피합니다.
                if (a == lastB && b == lastA) b = (b + 1) % CupCount;
                if (a == b) b = (b + 1) % CupCount;
                _swaps.Add(new[] { a, b });
                lastA = a;
                lastB = b;
            }
            _swapIndex = 0;
            _swapT = 0f;
            // 라운드가 오를수록 빨라지고, 통솔이 높을수록
            // 잔 이동을 눈으로 쫓기 쉬워 체감 속도가 느려집니다.
            _swapDuration = Mathf.Clamp(
                0.52f - (_round + 1) * 0.045f + _leadership * 0.0016f,
                0.22f, 0.75f);
            _phase = Phase.Shuffle;
            _statusText.text = L.F("yabawi_shuffling",
                _round + 1, RoundCount);
        }

        private void Update()
        {
            if (_applied) return;
            switch (_phase)
            {
                case Phase.Reveal:
                    _phaseTimer -= Time.deltaTime;
                    if (_phaseTimer <= 0f) BeginShuffle();
                    break;
                case Phase.Shuffle:
                    UpdateShuffle();
                    break;
                case Phase.Guess:
                    if (_peekTimer > 0f)
                    {
                        _peekTimer -= Time.deltaTime;
                        if (_peekTimer <= 0f)
                        {
                            SetCupLook(_diceCup, CupColor,
                                L.Get("yabawi_cup"));
                            LiftCup(_diceCup, 0f, 0.25f);
                        }
                    }
                    break;
                case Phase.Show:
                    _phaseTimer -= Time.deltaTime;
                    if (_phaseTimer <= 0f)
                    {
                        _round++;
                        if (_round >= RoundCount) Finish(Score());
                        else StartRound();
                    }
                    break;
            }
        }

        private void UpdateShuffle()
        {
            if (_swapIndex >= _swaps.Count)
            {
                _phase = Phase.Guess;
                for (int i = 0; i < CupCount; i++)
                    _cupButtons[i].interactable = true;
                _peekButton.gameObject.SetActive(_peeksLeft > 0);
                _statusText.text = L.F("yabawi_guess",
                    _round + 1, RoundCount);
                RefreshInfo();
                return;
            }
            int a = _swaps[_swapIndex][0];
            int b = _swaps[_swapIndex][1];
            if (_swapT == 0f) Sfx("whoosh");
            _swapT += Time.deltaTime / _swapDuration;
            float t = Mathf.Clamp01(_swapT);
            // 마찰 이징: 천천히 출발해 천천히 멈춥니다
            float e = RealFx.EaseInOut(t);
            float ax = SlotX[_slotOfCup[a]];
            float bx = SlotX[_slotOfCup[b]];
            float arc = Mathf.Sin(t * Mathf.PI);
            // 앞을 지나는 잔은 떠오르며 커지고 그림자가 줄고,
            // 뒤 잔은 낮게 깔려 교차 궤적이 읽힙니다
            SetCupPosition(a, Mathf.Lerp(ax, bx, e), CupY + arc * 62f);
            SetCupPosition(b, Mathf.Lerp(bx, ax, e), CupY - arc * 30f);
            SetCupLiftFx(a, arc);
            SetCupLiftFx(b, -arc * 0.5f);
            if (_swapT >= 1f)
            {
                int tmp = _slotOfCup[a];
                _slotOfCup[a] = _slotOfCup[b];
                _slotOfCup[b] = tmp;
                SetCupPosition(a, SlotX[_slotOfCup[a]], CupY);
                SetCupPosition(b, SlotX[_slotOfCup[b]], CupY);
                SetCupLiftFx(a, 0f);
                SetCupLiftFx(b, 0f);
                Sfx("tick");
                _swapIndex++;
                _swapT = 0f;
            }
        }

        private void Peek()
        {
            if (_phase != Phase.Guess || _peeksLeft <= 0 ||
                _peekTimer > 0f) return;
            _peeksLeft--;
            _peekTimer = 0.6f;
            SetCupLook(_diceCup, CupDiceColor,
                L.Get("yabawi_cup_dice"));
            LiftCup(_diceCup, 46f, 0.25f);
            Sfx("chime");
            _peekButton.gameObject.SetActive(_peeksLeft > 0);
            _statusText.text = L.F("yabawi_peeked", _peeksLeft);
            RefreshInfo();
        }

        private void Guess(int cup)
        {
            if (_phase != Phase.Guess || _applied) return;
            _peekTimer = 0f;
            _peekButton.gameObject.SetActive(false);
            for (int i = 0; i < CupCount; i++)
                _cupButtons[i].interactable = false;
            bool right = cup == _diceCup;
            Vector2 cupPos = new Vector2(
                SlotX[_slotOfCup[cup]], CupY);
            if (right)
            {
                // 잔이 들어올려지고 공이 굴러나오며 동전이 터집니다
                LiftCup(cup, 92f, 0.45f);
                RollBall(cupPos.x, 0.3f);
                MinigameFx.Burst(GetComponent<RectTransform>(), cupPos,
                    new Color(1f, 0.88f, 0.4f), 30, 360f);
                MinigameFx.CoinRain(GetComponent<RectTransform>(), 22);
                MinigameFx.FloatingText(
                    GetComponent<RectTransform>(),
                    cupPos + new Vector2(0f, 120f), "◎",
                    new Color(0.55f, 1f, 0.55f), 44);
                Sfx("coin");
                Sfx("chime");
            }
            else
            {
                // 빈 잔을 들어올려 흔들고, 정답 잔을 뒤이어 공개합니다
                MinigameFx.Flash(GetComponent<RectTransform>(),
                    new Color(0.7f, 0.18f, 0.18f), 0.2f);
                LiftCup(cup, 92f, 0.45f);
                RectTransform cupRt =
                    _cupButtons[cup].GetComponent<RectTransform>();
                Delayed(GetComponent<RectTransform>(), 0.48f,
                    () => RealFx.Shake(cupRt, 7f, 0.35f));
                LiftCup(_diceCup, 92f, 0.45f, 0.3f);
                RollBall(SlotX[_slotOfCup[_diceCup]], 0.4f);
                Sfx("error");
            }
            if (right)
            {
                _correct++;
                _weightedScore += RoundWeights[_round];
                SetCupLook(cup, CupRightColor,
                    L.Get("yabawi_cup_dice"));
                _statusText.text = L.F("yabawi_right",
                    _round + 1, RoundCount, _correct);
            }
            else
            {
                SetCupLook(cup, CupWrongColor, L.Get("yabawi_cup"));
                SetCupLook(_diceCup, CupDiceColor,
                    L.Get("yabawi_cup_dice"));
                _statusText.text = L.F("yabawi_wrong",
                    _round + 1, RoundCount, _correct);
            }
            _phase = Phase.Show;
            _phaseTimer = 1.0f;
            RefreshInfo();
        }

        private float Score()
        {
            float total = 0f;
            for (int i = 0; i < RoundWeights.Length; i++)
                total += RoundWeights[i];
            return total > 0f
                ? Mathf.Clamp01(_weightedScore / total) : 0f;
        }

        /// <summary>뒤로: 시작 전이면 취소(베팅금 환불 포함),
        /// 진행 중이면 패스와 같은 정산.</summary>
        private void OnBack()
        {
            if (_applied || _phase == Phase.Intro) { Close(); return; }
            OnPass();
        }

        private bool _autoShown;
        private void OnPass()
        {
            if (_autoShown || _applied) { OnPassAuto(); return; }
            _autoShown = true;
            AutoProgressView.Show(
                GetComponent<RectTransform>(),
                L.Get("cmd_train_auto"), _executor, _leadership,
                L.Get("auto_cap_pass"), "🍵", OnPassAuto);
        }

        private void OnPassAuto()
        {
            if (_applied) return;
            if (_phase == Phase.Intro)
            {
                // 시작 전 패스: 미니게임 없이 자동 훈련 명령으로 처리
                _applied = true;
                _resultMsg = _state != null && _city != null
                    ? _state.PassMinigame(_state.PlayerFactionId,
                        _city.id, GameState.CityCommand.Train, _rng)
                    : null;
                ShowResult(_resultMsg);
                return;
            }
            // 도중 패스: 베팅금은 돌려받고 자동 성과 하한으로 판정
            RefundBet();
            Finish(GameState.PassScore(Score(), _leadership), true);
        }

        private void RefundBet()
        {
            if (_betSpent && _executor != null)
                _state.AddOfficialGold(_executor.id, _bet,
                    _betUseTreasury);
            _betSpent = false;
        }

        private void Finish(float score)
        {
            Finish(score, false);
        }

        private void Finish(float score, bool passed)
        {
            if (_applied) return;
            _applied = true;
            _phase = Phase.Done;
            _peekButton.gameObject.SetActive(false);
            for (int i = 0; i < CupCount; i++)
                _cupButtons[i].interactable = false;
            string msg = _state != null && _city != null
                ? _state.ApplyTrainingResult(_state.PlayerFactionId,
                    _city.id, score, _rng)
                : null;
            int betNet = 0;
            if (_betSpent && _executor != null)
            {
                if (msg == null)
                {
                    // 훈련 적용 실패 시 베팅금 반환
                    RefundBet();
                }
                else
                {
                    int grade = GameState.GradeOf(score);
                    int payout = grade >= 2 ? _bet * 4
                        : grade == 1 ? _bet * 2 : 0;
                    if (payout > 0)
                        _state.AddOfficialGold(_executor.id, payout,
                            _betUseTreasury);
                    betNet = payout - _bet;
                    _betSpent = false;
                }
            }
            _resultMsg = (msg ?? L.Get("training_cannot")) +
                " · " + L.F("yabawi_result", _correct, RoundCount) +
                " · " + L.F("grade_label",
                    L.Get(GameState.GradeKey(
                        GameState.GradeOf(score))));
            if (_bet > 0 && !passed)
                _resultMsg += " · " + L.F("yabawi_bet_result", betNet);
            if (!passed)
                Sfx(GameState.GradeOf(score) >= 1 ? "win" : "lose");
            ShowResult(_resultMsg);
        }

        private void ShowResult(string text)
        {
            if (_introPanel != null)
                _introPanel.gameObject.SetActive(false);
            _statusText.text = text;
            _passButton.gameObject.SetActive(false);
            _closeButton.gameObject.SetActive(true);
            RefreshInfo();
        }

        private void Close()
        {
            if (!_applied && _betSpent) RefundBet();
            string msg = _resultMsg;
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onComplete != null) _onComplete(msg);
        }

        private void RefreshInfo()
        {
            if (_infoText == null) return;
            int personal = _executor != null
                ? _state.PersonalGoldOf(_executor.id) : 0;
            _infoText.text = L.F("yabawi_info",
                Math.Min(_round + 1, RoundCount), RoundCount,
                _correct, _peeksLeft, _state.TreasuryGold, personal,
                _bet, L.Get(_useTreasury ? "fund_source_treasury"
                    : "fund_source_personal"));
        }

        private void SetCupPosition(int cup, float x, float y)
        {
            RectTransform rt = _cupButtons[cup]
                .GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(x, y);
        }

        private void SetCupLook(int cup, Color color, string label)
        {
            Image img = _cupButtons[cup].GetComponent<Image>();
            if (img != null) img.color = color;
            Text text = _cupButtons[cup].GetComponentInChildren<Text>();
            if (text != null) text.text = label;
            bool showDice = label == L.Get("yabawi_cup_dice");
            if (_cupDice[cup] != null)
            {
                _cupDice[cup].gameObject.SetActive(showDice);
                Image diceImg = _cupDice[cup].GetComponent<Image>();
                if (diceImg != null)
                    diceImg.sprite = RealFx.DiceFaceSprite(_diceFace);
            }
            if (showDice)
                MinigameFx.RingPulse(GetComponent<RectTransform>(),
                    new Vector2(SlotX[_slotOfCup[cup]], CupY),
                    new Color(1f, 0.88f, 0.4f), 240f);
        }

        /// <summary>잔 들어올리기/내리기. 그림자는 높이에 따라
        /// 작아지고 옅어집니다.</summary>
        private void LiftCup(int cup, float height, float dur,
            float delay = 0f)
        {
            RectTransform rt =
                _cupButtons[cup].GetComponent<RectTransform>();
            float x = SlotX[_slotOfCup[cup]];
            float fromY = rt.anchoredPosition.y;
            RealFx.Tween(rt, dur, delay, k =>
            {
                if (rt == null) return false;
                float e = RealFx.EaseOutCubic(k);
                rt.anchoredPosition = new Vector2(x,
                    Mathf.Lerp(fromY, CupY + height, e));
                SetCupLiftFx(cup, Mathf.Clamp01(
                    (rt.anchoredPosition.y - CupY) / 90f));
                return true;
            });
        }

        /// <summary>공이 잔 밑에서 굴러나와 스쿼시로 멈춥니다.</summary>
        private void RollBall(float fromX, float delay)
        {
            if (_ballRt == null) return;
            RectTransform ball = _ballRt;
            Delayed(GetComponent<RectTransform>(), delay, () =>
            {
                if (ball == null) return;
                bool toRight = fromX < 300f;
                float startX = fromX + (toRight ? -20f : 20f);
                float endX = fromX + (toRight ? 165f : -165f);
                float dir = toRight ? 1f : -1f;
                ball.gameObject.SetActive(true);
                ball.localRotation = Quaternion.identity;
                ball.localScale = Vector3.one;
                ball.anchoredPosition =
                    new Vector2(startX, CupY - 55f);
                RealFx.Tween(ball, 0.55f, 0f, k =>
                {
                    if (ball == null) return false;
                    float e = RealFx.EaseOutCubic(k);
                    ball.anchoredPosition = new Vector2(
                        Mathf.Lerp(startX, endX, e),
                        CupY - 55f +
                        Mathf.Sin(k * Mathf.PI) * 16f * (1f - k));
                    ball.localRotation = Quaternion.Euler(
                        0f, 0f, -dir * 300f * e);
                    return true;
                }, () => RealFx.Squash(ball, 0.24f, 0.32f));
                Sfx("tick");
            });
        }

        /// <summary>떠오른 정도(lift)에 따른 잔 크기·그림자 변화.</summary>
        private void SetCupLiftFx(int cup, float lift)
        {
            RectTransform rt =
                _cupButtons[cup].GetComponent<RectTransform>();
            float sc = 1f + 0.07f * lift;
            rt.localScale = new Vector3(sc, sc, 1f);
            RectTransform shadow = _cupShadows[cup];
            if (shadow == null) return;
            float ss = Mathf.Clamp(1f - 0.38f * lift, 0.5f, 1.2f);
            shadow.localScale = new Vector3(ss, ss, 1f);
            Image img = shadow.GetComponent<Image>();
            if (img != null)
            {
                Color c = img.color;
                c.a = Mathf.Clamp(1f - 0.45f * lift, 0.35f, 1f);
                img.color = c;
            }
        }

        private static void Delayed(Transform near, float delay,
            Action act)
        {
            RealFx.Tween(near, 0.01f, delay, k => true, act);
        }

        private static void Sfx(string name)
        {
            SoundManager.Ensure().PlaySfx(name);
        }

        private static void Place(RectTransform rt, float x, float y,
            float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
