using System;
using System.Collections;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 탐색 슬롯머신 미니게임. 자동탐색 구독이 켜져 있으면 수치로만
    /// 재야 장수 목격/발견 확률이 유지되고, 수동 탐색을 고를 때만
    /// 이 화면이 열립니다.
    ///
    /// 같은 무늬가 많이 겹칠수록 개인돈을 많이 따고, 돈을 많이 딸수록
    /// 구경꾼이 더 모여듭니다. 구경꾼이 많을수록 그중에서 재야 인물을
    /// 만날 확률이 오릅니다(연고지가 이 도시/지역에 가까울수록 우선).
    /// 개인돈 베팅으로 추가 플레이를 할 수 있습니다. 성과 등급에 따라
    /// 공적과 지력 경험치가 쌓입니다.
    ///
    /// 화면은 캐비닛+마퀴+전구+릴 창+오른쪽 당김 레버로 구성된
    /// 슬롯머신 형태입니다. 심볼은 글자가 아니라 코드로 그린 아이콘
    /// (용/봉황/금괴/보석/종/행운7)이고, 릴은 심볼 스트립이 실제로
    /// 돌아가다 왼쪽부터 차례로 멈춥니다.
    ///
    /// 3열×3행 그리드에 당첨선 8줄(가로 3 + 세로 3 + 대각선 2)이
    /// 있고, 한 줄에서 같은 심볼 3개가 맞으면 심볼별 배당을 받습니다.
    /// 여러 줄이 동시에 맞으면 합산됩니다.
    ///
    /// 배당 설계: 심볼 가중치 종30/금괴25/보석20/봉황12/용8/행운7 5,
    /// 줄당 배당 종×1 금괴×2 보석×4 봉황×8 용×16 행운7×35.
    /// 줄당 기대값 Σ p³·배당 = 0.1166, 8줄 RTP ≈ 93.3%.
    /// 시뮬레이션(40만 회): RTP 93.6%, 당첨 확률 34.7%,
    /// 다중 줄 당첨 6.3%, 최대 70배.
    /// </summary>
    public class SearchSlotView : MonoBehaviour
    {
        private static readonly string[] SymbolNames =
            { "용", "봉황", "금괴", "보석", "종", "행운7" };

        // 심볼 순서: 용/봉황/금괴/보석/종/행운7
        private static readonly int[] SymbolWeights =
            { 8, 12, 25, 20, 30, 5 };
        private static readonly int[] SymbolPayouts =
            { 16, 8, 2, 4, 1, 35 };

        // 당첨선 8줄 (셀 인덱스 = 행*3+열):
        // 가로 3줄 + 세로 3줄 + 대각선 2줄
        private static readonly int[][] Paylines =
        {
            new[] { 0, 1, 2 },
            new[] { 3, 4, 5 },
            new[] { 6, 7, 8 },
            new[] { 0, 3, 6 },
            new[] { 1, 4, 7 },
            new[] { 2, 5, 8 },
            new[] { 0, 4, 8 },
            new[] { 2, 4, 6 },
        };

        private const float CellH = 104f;
        private const float GridCenterX = -140f;
        private const float GridCenterY = 62f;
        private const float ColSpacing = 152f;
        private const float LeverTopY = 150f;
        private const float LeverBottomY = -60f;
        private const float LeverPivotX = 472f;
        private const float LeverPivotY = -105f;

        private GameState _state;
        private City _city;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private Officer _executor;
        private int _spinsLeft = 3;
        private int _bet = 10;
        private int _crowd = 5;
        private int _totalWon;
        // 공무(탐색) 자금 출처: 군주면 국가 자금 기본, 아니면 개인돈
        private bool _useTreasury;
        private bool _pendingUseTreasury;
        private Button _fundButton;
        private int _bestMatch;
        private bool _applied;
        private bool _started;
        private string _resultMsg;

        private Text _status;
        private Text _info;
        private Button _spinButton;
        private Button _extraButton;
        private Button _finishButton;
        private readonly Button[] _betButtons = new Button[3];

        // 릴 스트립
        private readonly RectTransform[] _strips = new RectTransform[3];
        private readonly Image[] _windowFrames = new Image[3];
        private readonly int[] _stripCellCount = new int[3];
        private readonly Image[] _lineOverlays = new Image[8];
        private readonly Image[] _blurOverlays = new Image[3];
        private RectTransform _cabinet;
        private Vector2 _cabinetBase;
        private float _shakeUntil;
        private float _shakeAmp;
        private readonly System.Collections.Generic.List<int> _winLineIdx =
            new System.Collections.Generic.List<int>();
        private float _winLineStart;
        private bool _jackpot;
        private readonly GameObject[] _cellHighlights =
            new GameObject[9];
        private Sprite[] _symbolSprites;

        // 전구/레버
        private readonly Image[] _lights = new Image[14];
        private RectTransform _leverKnob;
        private RectTransform _leverRod;
        private RectTransform _root;
        private float _leverProgress; // 0=위, 1=끝까지 당김
        private bool _leverBusy;
        private bool _leverDragging;
        private float _leverGrabOffset;
        private float _leverVel;
        private float _leverLastProgress;
        private float _leverLastTime;
        private bool _anticipation;

        // 회전 상태
        private bool _spinning;
        private int[] _pendingResult;
        private int _pendingBet;
        private Coroutine _spinRoutine;
        private bool _spinCancelled;
        private float _winFlashUntil;
        private bool _lastWin;

        public static SearchSlotView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("SearchSlot",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SearchSlotView view = go.AddComponent<SearchSlotView>();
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
                _state.PlayerFactionId, GameState.CityCommand.Search);
            _useTreasury = _state.CanUseTreasuryForOfficial;
            _symbolSprites = SlotSymbolArt.BuildAll();

            RectTransform root = GetComponent<RectTransform>();
            _root = root;
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Search);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.04f, 0.08f, 1f);

            // 캐비닛 (레버 자리를 오른쪽에 비워 둠)
            RectTransform cabinetOuter = UiFactory.CreatePanel(root,
                "CabinetOuter", new Color(0.55f, 0.38f, 0.12f));
            Place(cabinetOuter, -70, -8, 896, 648);
            RectTransform cabinet = UiFactory.CreatePanel(root,
                "Cabinet", new Color(0.16f, 0.10f, 0.22f));
            Place(cabinet, -70, -8, 880, 632);
            _cabinet = cabinet;
            _cabinetBase = cabinet.anchoredPosition;

            // 마퀴 헤더
            RectTransform marquee = UiFactory.CreatePanel(cabinet,
                "Marquee", new Color(0.35f, 0.08f, 0.16f));
            Place(marquee, 0, 278, 820, 48);
            Text title = UiFactory.CreateText(marquee, "Title",
                "★ " + L.F("slot_title", L.Name(_city)) + " ★", 28,
                new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 0, 820, 48);

            // 전구 줄
            for (int i = 0; i < _lights.Length; i++)
            {
                RectTransform lamp = UiFactory.CreatePanel(cabinet,
                    "Lamp_" + i, Color.white);
                lamp.GetComponent<Image>().sprite =
                    UiFactory.CircleSprite();
                lamp.GetComponent<Image>().raycastTarget = false;
                Place(lamp, -390f + i * 60f, 242, 18, 18);
                _lights[i] = lamp.GetComponent<Image>();
            }

            // 릴 열 3개 (각 열에 3행 표시)
            for (int i = 0; i < 3; i++)
            {
                float x = GridCenterX + (i - 1) * ColSpacing;
                RectTransform frame = UiFactory.CreatePanel(cabinet,
                    "ReelFrame_" + i, new Color(0.72f, 0.52f, 0.16f));
                Place(frame, x, GridCenterY, 152, 324);
                _windowFrames[i] = frame.GetComponent<Image>();

                RectTransform window = UiFactory.CreatePanel(frame,
                    "ReelWindow_" + i, new Color(0.96f, 0.93f, 0.85f));
                Place(window, 0, 0, 140, 312);
                window.gameObject.AddComponent<RectMask2D>();

                RectTransform strip = CreateStrip(window, i);
                _strips[i] = strip;
                FillStrip(i, RandomColumn(), 3);

                // 행 구분선
                for (int r = -1; r <= 1; r += 2)
                {
                    RectTransform divider = UiFactory.CreatePanel(
                        frame, "RowDivider",
                        new Color(0.72f, 0.52f, 0.16f, 0.55f));
                    Place(divider, 0, r * CellH * 0.5f, 140, 3);
                    divider.GetComponent<Image>().raycastTarget = false;
                }

                // 유리 반사
                RectTransform glass = UiFactory.CreatePanel(frame,
                    "Glass_" + i, new Color(1f, 1f, 1f, 0.08f));
                Place(glass, -40, 0, 44, 312);
                glass.localRotation = Quaternion.Euler(0, 0, 10f);
                glass.GetComponent<Image>().raycastTarget = false;

                // 고속 회전 모션 블러 오버레이 (속도에 따라 진해짐)
                RectTransform blur = UiFactory.CreatePanel(frame,
                    "MotionBlur_" + i, new Color(0.98f, 0.95f, 0.88f, 0f));
                Place(blur, 0, 0, 140, 312);
                blur.GetComponent<Image>().raycastTarget = false;
                _blurOverlays[i] = blur.GetComponent<Image>();

                // 행 표시 마커 (왼쪽 열에만)
                if (i == 0)
                {
                    for (int r = 0; r < 3; r++)
                    {
                        Text marker = UiFactory.CreateText(cabinet,
                            "RowMarker", "▶", 20,
                            new Color(1f, 0.35f, 0.35f),
                            TextAnchor.MiddleCenter);
                        Place(marker.rectTransform, x - 92f,
                            RowY(r), 28, 28);
                        marker.raycastTarget = false;
                    }
                }
            }

            BuildCellHighlights(cabinet);
            BuildLineOverlays(cabinet);
            BuildPaytable(cabinet);

            _info = UiFactory.CreateText(cabinet, "Info", "", 19,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_info.rectTransform, 0, -124, 820, 30);
            _status = UiFactory.CreateText(cabinet, "Status", "", 17,
                new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, -154, 840, 30);

            int[] bets = { 10, 30, 50 };
            for (int i = 0; i < bets.Length; i++)
            {
                int captured = bets[i];
                int index = i;
                Button betButton = UiFactory.CreateButton(cabinet,
                    "Bet_" + captured,
                    L.F("slot_bet", captured), 16, UiFactory.PanelLight,
                    () => { _bet = captured; RefreshInfo(); });
                Place(betButton.GetComponent<RectTransform>(),
                    (i - 1) * 200f, -192, 180, 40);
                _betButtons[index] = betButton;
            }

            _spinButton = UiFactory.CreateButton(cabinet, "Spin",
                "▶ " + L.Get("slot_spin"), 22,
                new Color(0.75f, 0.16f, 0.20f), () => StartSpin(false));
            Place(_spinButton.GetComponent<RectTransform>(),
                -215, -240, 410, 52);
            _extraButton = UiFactory.CreateButton(cabinet, "Extra",
                L.Get("slot_extra"), 17, UiFactory.PanelLight, ExtraSpin);
            Place(_extraButton.GetComponent<RectTransform>(),
                215, -240, 410, 52);
            _finishButton = UiFactory.CreateButton(cabinet, "Finish",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                Finish);
            Place(_finishButton.GetComponent<RectTransform>(),
                215, -288, 410, 42);
            // 자금 출처 전환 (군주만 국가 자금 선택 가능)
            _fundButton = UiFactory.CreateButton(cabinet, "FundSource",
                "", 16, UiFactory.PanelLight, () =>
                {
                    if (!_state.CanUseTreasuryForOfficial) return;
                    _useTreasury = !_useTreasury;
                    RefreshInfo();
                });
            Place(_fundButton.GetComponent<RectTransform>(),
                -215, -288, 410, 42);

            BuildLever(root);
            UiFactory.CreateBackButton(root, OnBack);
            RefreshInfo();
        }

        private static float ColX(int col)
        {
            return GridCenterX + (col - 1) * ColSpacing;
        }

        private static float RowY(int row)
        {
            return GridCenterY + (1 - row) * CellH;
        }

        private int WeightedSymbol()
        {
            int total = 0;
            foreach (int w in SymbolWeights) total += w;
            int roll = _rng.Next(total);
            for (int i = 0; i < SymbolWeights.Length; i++)
            {
                roll -= SymbolWeights[i];
                if (roll < 0) return i;
            }
            return SymbolWeights.Length - 1;
        }

        private int[] RandomColumn()
        {
            return new[]
            {
                WeightedSymbol(), WeightedSymbol(), WeightedSymbol()
            };
        }

        private void BuildCellHighlights(RectTransform cabinet)
        {
            for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
            {
                RectTransform hl = UiFactory.CreatePanel(cabinet,
                    "CellHighlight_" + r + "_" + c,
                    new Color(1f, 0.82f, 0.25f, 0.22f));
                Place(hl, ColX(c), RowY(r), 140, CellH);
                hl.GetComponent<Image>().raycastTarget = false;
                Color border = new Color(1f, 0.82f, 0.25f, 0.95f);
                // 테두리 4변
                RectTransform top = UiFactory.CreatePanel(hl, "B",
                    border);
                Place(top, 0, CellH * 0.5f - 3, 140, 6);
                RectTransform bottom = UiFactory.CreatePanel(hl, "B",
                    border);
                Place(bottom, 0, -CellH * 0.5f + 3, 140, 6);
                RectTransform left = UiFactory.CreatePanel(hl, "B",
                    border);
                Place(left, -67, 0, 6, CellH);
                RectTransform right = UiFactory.CreatePanel(hl, "B",
                    border);
                Place(right, 67, 0, 6, CellH);
                foreach (Image img in
                         hl.GetComponentsInChildren<Image>())
                    img.raycastTarget = false;
                hl.gameObject.SetActive(false);
                _cellHighlights[r * 3 + c] = hl.gameObject;
            }
        }

        private void BuildLineOverlays(RectTransform cabinet)
        {
            const float diagAngle = 34.4f;
            float diagLength = Mathf.Sqrt(
                4f * ColSpacing * ColSpacing +
                4f * CellH * CellH) + 56f;
            for (int i = 0; i < Paylines.Length; i++)
            {
                // 가로=빨강, 세로=초록, 대각선=하늘색
                Color color = i < 3
                    ? new Color(1f, 0.30f, 0.30f, 0.9f)
                    : i < 6
                        ? new Color(0.30f, 0.95f, 0.45f, 0.9f)
                        : new Color(0.35f, 0.85f, 1f, 0.9f);
                RectTransform line = UiFactory.CreatePanel(cabinet,
                    "WinLine_" + i, color);
                if (i < 3)
                {
                    Place(line, GridCenterX, RowY(i),
                        2f * ColSpacing + 72f, 7);
                }
                else if (i < 6)
                {
                    Place(line, ColX(i - 3), GridCenterY,
                        7, 2f * CellH + 72f);
                }
                else
                {
                    Place(line, GridCenterX, GridCenterY,
                        diagLength, 7);
                    line.localRotation = Quaternion.Euler(0, 0,
                        i == 6 ? -diagAngle : diagAngle);
                }
                line.GetComponent<Image>().raycastTarget = false;
                line.gameObject.SetActive(false);
                _lineOverlays[i] = line.GetComponent<Image>();
            }
        }

        private void ClearWinDisplay()
        {
            foreach (Image line in _lineOverlays)
                if (line != null) line.gameObject.SetActive(false);
            foreach (GameObject hl in _cellHighlights)
                if (hl != null) hl.SetActive(false);
            _winLineIdx.Clear();
            _jackpot = false;
        }

        private void BuildPaytable(RectTransform cabinet)
        {
            RectTransform panel = UiFactory.CreatePanel(cabinet,
                "Paytable", new Color(0.22f, 0.14f, 0.30f));
            Place(panel, 262, GridCenterY, 316, 324);

            Text head = UiFactory.CreateText(panel, "PayHead",
                L.Get("slot_lines_title"), 16,
                new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter);
            Place(head.rectTransform, 0, 140, 308, 26);

            // 당첨선 미니 다이어그램 8개 (4개×2줄)
            string[] lineNames =
            {
                L.Get("slot_line_top"), L.Get("slot_line_mid"),
                L.Get("slot_line_bottom"), L.Get("slot_line_left"),
                L.Get("slot_line_midcol"), L.Get("slot_line_right"),
                L.Get("slot_line_diag_down"), L.Get("slot_line_diag_up"),
            };
            for (int i = 0; i < Paylines.Length; i++)
            {
                float cx = (i % 4 - 1.5f) * 76f;
                float cy = i < 4 ? 112f : 62f;
                Color dotColor = i < 3
                    ? new Color(1f, 0.80f, 0.25f)
                    : i < 6
                        ? new Color(0.30f, 0.95f, 0.45f)
                        : new Color(0.35f, 0.85f, 1f);
                for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    bool onLine = Array.IndexOf(Paylines[i],
                        r * 3 + c) >= 0;
                    RectTransform dot = UiFactory.CreatePanel(panel,
                        "LineDot",
                        onLine ? dotColor
                            : new Color(0.45f, 0.42f, 0.52f));
                    dot.GetComponent<Image>().sprite =
                        UiFactory.CircleSprite();
                    dot.GetComponent<Image>().raycastTarget = false;
                    Place(dot, cx + (c - 1) * 12f,
                        cy + (1 - r) * 12f, 9, 9);
                }
                Text label = UiFactory.CreateText(panel, "LineName",
                    lineNames[i], 11, UiFactory.TextSub,
                    TextAnchor.MiddleCenter);
                Place(label.rectTransform, cx, cy - 26f, 72, 18);
                label.raycastTarget = false;
            }

            Text payHead = UiFactory.CreateText(panel, "PayHead2",
                L.Get("slot_pay_title"), 15,
                new Color(1f, 0.85f, 0.35f), TextAnchor.MiddleCenter);
            Place(payHead.rectTransform, 0, 22, 308, 24);

            // 배당표: 높은 배당부터 2열×3행, 아이콘+배율
            int[] order = { 5, 0, 1, 3, 2, 4 };
            for (int k = 0; k < order.Length; k++)
            {
                int symbol = order[k];
                float cx = k % 2 == 0 ? -78f : 78f;
                float cy = -14f - (k / 2) * 38f;
                RectTransform icon = UiFactory.CreatePanel(panel,
                    "PayIcon", Color.white);
                icon.GetComponent<Image>().sprite =
                    _symbolSprites[symbol];
                icon.GetComponent<Image>().raycastTarget = false;
                Place(icon, cx - 42f, cy, 36, 36);
                Text text = UiFactory.CreateText(panel, "PayText",
                    SymbolNames[symbol] + " ×" +
                    SymbolPayouts[symbol], 16,
                    UiFactory.TextMain, TextAnchor.MiddleLeft);
                Place(text.rectTransform, cx + 28f, cy, 104, 30);
                text.raycastTarget = false;
            }

            Text note = UiFactory.CreateText(panel, "PayNote",
                L.F("slot_lines_note",
                    GameState.CommandCost(
                        GameState.CityCommand.Search)),
                12, UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(note.rectTransform, 0, -136, 300, 44);
            note.raycastTarget = false;
        }

        private void BuildLever(RectTransform root)
        {
            // 받침대
            RectTransform basePlate = UiFactory.CreatePanel(root,
                "LeverBase", new Color(0.30f, 0.30f, 0.34f));
            Place(basePlate, 472, -8, 84, 420);
            RectTransform slot = UiFactory.CreatePanel(root,
                "LeverSlot", new Color(0.10f, 0.10f, 0.12f));
            Place(slot, 472, 45, 18, 250);

            _leverRod = UiFactory.CreatePanel(root, "LeverRod",
                new Color(0.78f, 0.80f, 0.84f));
            _leverRod.GetComponent<Image>().raycastTarget = false;

            RectTransform knob = UiFactory.CreatePanel(root,
                "LeverKnob", new Color(0.85f, 0.12f, 0.16f));
            knob.GetComponent<Image>().sprite = UiFactory.CircleSprite();
            Place(knob, 472, LeverTopY, 76, 76);
            _leverKnob = knob;

            RectTransform shine = UiFactory.CreatePanel(knob,
                "KnobShine", new Color(1f, 1f, 1f, 0.45f));
            shine.GetComponent<Image>().sprite = UiFactory.CircleSprite();
            shine.GetComponent<Image>().raycastTarget = false;
            Place(shine, -16, 16, 24, 24);

            // 회전축 허브
            RectTransform hub = UiFactory.CreatePanel(root,
                "LeverHub", new Color(0.55f, 0.45f, 0.20f));
            hub.GetComponent<Image>().sprite = UiFactory.CircleSprite();
            hub.GetComponent<Image>().raycastTarget = false;
            Place(hub, LeverPivotX, LeverPivotY, 44, 44);

            Text hint = UiFactory.CreateText(root, "LeverHint",
                "당겨서\n돌리기", 16, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            Place(hint.rectTransform, 472, -170, 110, 52);
            hint.raycastTarget = false;

            LeverHandle handle = knob.gameObject.AddComponent<LeverHandle>();
            handle.Init(this);
            SetLeverProgress(0f);
        }

        /// <summary>레버를 진행도(0~1)로 배치합니다. 손잡이는
        /// 회전축을 중심으로 호를 그리며 내려가고, 로드는 축에서
        /// 손잡이까지 회전해 연결됩니다. 실물 슬롯 레버처럼요.</summary>
        private void SetLeverProgress(float progress)
        {
            _leverProgress = progress;
            float p = Mathf.Clamp01(progress);
            // 호 궤적: 내려가면서 바깥으로 벌어졌다가 다시 붙음
            float knobX = LeverPivotX +
                Mathf.Sin(p * Mathf.PI * 0.72f) * 62f;
            float knobY = Mathf.Lerp(LeverTopY, LeverBottomY,
                p * p * (3f - 2f * p));
            if (_leverKnob != null)
            {
                _leverKnob.anchoredPosition =
                    new Vector2(knobX, knobY);
                float squash = 1f - 0.08f * Mathf.Sin(p * Mathf.PI);
                _leverKnob.localScale =
                    new Vector3(1f / squash, squash, 1f);
            }
            if (_leverRod != null)
            {
                Vector2 pivot = new Vector2(LeverPivotX, LeverPivotY);
                Vector2 knob = new Vector2(knobX, knobY);
                Vector2 mid = (pivot + knob) * 0.5f;
                float len = Vector2.Distance(pivot, knob);
                float ang = Mathf.Atan2(knob.y - pivot.y,
                    knob.x - pivot.x) * Mathf.Rad2Deg - 90f;
                Place(_leverRod, mid.x, mid.y, 14f, len);
                _leverRod.localRotation = Quaternion.Euler(0, 0, ang);
            }
        }

        private static void PlaySfx(string name)
        {
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlaySfx(name);
        }

        // ---- 릴 스트립 ----

        private RectTransform CreateStrip(RectTransform window, int reel)
        {
            GameObject go = new GameObject("Strip_" + reel,
                typeof(RectTransform));
            go.transform.SetParent(window, false);
            RectTransform strip = go.GetComponent<RectTransform>();
            strip.anchorMin = new Vector2(0.5f, 0.5f);
            strip.anchorMax = new Vector2(0.5f, 0.5f);
            strip.pivot = new Vector2(0.5f, 0.5f);
            strip.anchoredPosition = Vector2.zero;
            strip.sizeDelta = new Vector2(140, CellH);
            return strip;
        }

        /// <summary>스트립을 채웁니다. 마지막 3칸이 최종 열
        /// (위→아래 행 순서)이 됩니다. cells=3이면 정지 상태입니다.</summary>
        private void FillStrip(int reel, int[] finalColumn, int cells)
        {
            RectTransform strip = _strips[reel];
            for (int i = strip.childCount - 1; i >= 0; i--)
                Destroy(strip.GetChild(i).gameObject);
            _stripCellCount[reel] = cells;
            for (int i = 0; i < cells; i++)
            {
                int symbol = i >= cells - 3
                    ? finalColumn[i - (cells - 3)]
                    : WeightedSymbol();
                RectTransform cell = UiFactory.CreatePanel(strip,
                    "Cell_" + i, new Color(0f, 0f, 0f, 0f));
                cell.GetComponent<Image>().raycastTarget = false;
                Place(cell, 0, -i * CellH, 140, CellH);

                RectTransform icon = UiFactory.CreatePanel(cell,
                    "Icon", Color.white);
                icon.GetComponent<Image>().sprite =
                    _symbolSprites[symbol];
                icon.GetComponent<Image>().raycastTarget = false;
                Place(icon, 0, 10, 76, 76);

                Text label = UiFactory.CreateText(cell, "Label",
                    SymbolNames[symbol], 14,
                    new Color(0.25f, 0.18f, 0.10f),
                    TextAnchor.MiddleCenter);
                Place(label.rectTransform, 0, -40, 140, 20);
                label.raycastTarget = false;
            }
            strip.anchoredPosition =
                new Vector2(0, (cells - 2) * CellH);
            strip.localScale = Vector3.one;
        }

        private void SnapReelsToResult()
        {
            if (_pendingResult == null) return;
            for (int i = 0; i < 3; i++)
            {
                _strips[i].anchoredPosition = new Vector2(0,
                    (_stripCellCount[i] - 2) * CellH);
                _strips[i].localScale = Vector3.one;
            }
        }

        // ---- 회전 ----

        private void StartSpin(bool fromLever)
        {
            if (_applied || _spinning || _spinsLeft <= 0) return;
            if (_executor == null ||
                !_state.SpendOfficialGold(_executor.id, _bet,
                    _useTreasury))
            {
                _status.text = L.Get("fund_no_money");
                return;
            }
            _spinsLeft--;
            _started = true;
            _pendingBet = _bet;
            _pendingUseTreasury = _useTreasury;
            _pendingResult = new int[9];
            for (int i = 0; i < 9; i++)
                _pendingResult[i] = WeightedSymbol();
            ClearWinDisplay();
            int[] cellCounts = { 18, 24, 30 };
            for (int i = 0; i < 3; i++)
            {
                int[] column =
                {
                    _pendingResult[i], _pendingResult[3 + i],
                    _pendingResult[6 + i]
                };
                FillStrip(i, column, cellCounts[i]);
                // 회전 시작 위치로 되돌림
                _strips[i].anchoredPosition = Vector2.zero;
                _windowFrames[i].color =
                    new Color(0.72f, 0.52f, 0.16f);
            }
            _spinning = true;
            _spinCancelled = false;
            // 니어미스 판정: 1·2열이 같은 심볼로 맞은 줄이 있으면
            // 마지막 릴에서 뜸을 들입니다 (실물 슬롯의 기대 연출)
            _anticipation = false;
            foreach (int[] line in Paylines)
            {
                int c0 = line[0] % 3, c1 = line[1] % 3;
                if (c0 == 0 && c1 == 1 &&
                    _pendingResult[line[0]] == _pendingResult[line[1]])
                    _anticipation = true;
            }
            _status.text = "돌아갑니다…";
            SetControlsEnabled(false);
            RefreshInfo();
            PlaySfx("clunk");
            if (!fromLever && !_leverBusy)
                StartCoroutine(LeverAutoPull());
            _spinRoutine = StartCoroutine(SpinRoutine());
        }

        /// <summary>릴 속도 곡선: 천천히 가속(무게감) → 고속 유지 →
        /// 관성으로 감속 → 살짝 지나쳤다 되돌아오는 오버슈트 정착.</summary>
        private static float ReelEase(float p)
        {
            if (p >= 1f) return 1f;
            // 가속 0~0.18, 등속, 감속을 하나의 부드러운 곡선으로
            float eased = p < 0.18f
                ? 0.10f * (p / 0.18f) * (p / 0.18f)
                : 0.10f + 0.90f * (1f - Mathf.Pow(
                    1f - (p - 0.18f) / 0.82f, 2.6f));
            // 정착 직전 오버슈트 (지나쳤다 돌아옴)
            if (p > 0.86f)
            {
                float q = (p - 0.86f) / 0.14f;
                eased += 0.012f * Mathf.Sin(q * Mathf.PI) *
                    (1f - q);
            }
            return eased;
        }

        private IEnumerator SpinRoutine()
        {
            float[] durations =
            {
                1.35f, 1.85f, _anticipation ? 3.3f : 2.45f
            };
            float elapsed = 0f;
            float total = durations[2];
            float[] prevY = new float[3];
            int[] prevCell = new int[3];
            bool[] stopped = new bool[3];
            while (elapsed < total && !_spinCancelled)
            {
                elapsed += Time.deltaTime;
                for (int i = 0; i < 3; i++)
                {
                    float p = Mathf.Clamp01(elapsed / durations[i]);
                    float target = (_stripCellCount[i] - 2) * CellH;
                    float y = ReelEase(p) * target;
                    _strips[i].anchoredPosition = new Vector2(0, y);
                    float speed = Mathf.Abs(y - prevY[i]) /
                        Mathf.Max(Time.deltaTime, 0.001f);
                    prevY[i] = y;
                    // 고속 구간: 세로 잔상 + 블러 오버레이
                    float blurK = Mathf.Clamp01(speed / 2400f);
                    _strips[i].localScale = new Vector3(1f,
                        1f + blurK * 0.38f, 1f);
                    if (_blurOverlays[i] != null)
                        _blurOverlays[i].color = new Color(
                            0.98f, 0.95f, 0.88f, blurK * 0.34f);
                    // 심볼이 지날 때마다 딸깍 (라쳇 소리)
                    int cell = (int)(y / CellH);
                    if (cell != prevCell[i] && p < 0.97f)
                    {
                        prevCell[i] = cell;
                        if (speed > 500f) PlaySfx("tick");
                    }
                    // 니어미스 기대: 마지막 릴 프레임 발광
                    if (_anticipation && i == 2 && stopped[1] &&
                        !stopped[2])
                    {
                        float glow = 0.65f + 0.35f *
                            Mathf.Sin(Time.time * 14f);
                        _windowFrames[2].color = new Color(
                            1f, 0.72f * glow + 0.2f, 0.15f);
                        if (elapsed > durations[1] + 0.05f &&
                            _status.text != "…!")
                            _status.text = "…!";
                    }
                    if (p >= 1f && !stopped[i])
                    {
                        stopped[i] = true;
                        _strips[i].anchoredPosition =
                            new Vector2(0, target);
                        _strips[i].localScale = Vector3.one;
                        if (_blurOverlays[i] != null)
                            _blurOverlays[i].color =
                                new Color(0.98f, 0.95f, 0.88f, 0f);
                        // 쿵 — 캐비닛이 살짝 흔들립니다
                        PlaySfx("thud");
                        _shakeAmp = i == 2 ? 5f : 3f;
                        _shakeUntil = Time.time + 0.22f;
                        MinigameFx.RingPulse(
                            GetComponent<RectTransform>(),
                            new Vector2(ColX(i) - 70f, GridCenterY),
                            new Color(1f, 0.85f, 0.4f, 0.8f), 150f);
                    }
                }
                yield return null;
            }
            if (_spinCancelled) yield break;
            SnapReelsToResult();
            _spinRoutine = null;
            ApplySpinResult();
        }

        private void ApplySpinResult()
        {
            if (!_spinning || _pendingResult == null) return;
            _spinning = false;
            int[] result = _pendingResult;
            int bet = _pendingBet;
            _pendingResult = null;

            string[] lineNames =
            {
                L.Get("slot_line_top"), L.Get("slot_line_mid"),
                L.Get("slot_line_bottom"), L.Get("slot_line_left"),
                L.Get("slot_line_midcol"), L.Get("slot_line_right"),
                L.Get("slot_line_diag_down"),
                L.Get("slot_line_diag_up"),
            };
            int totalMult = 0;
            int winLines = 0;
            bool[] winCell = new bool[9];
            System.Text.StringBuilder summary =
                new System.Text.StringBuilder();
            for (int i = 0; i < Paylines.Length; i++)
            {
                int[] line = Paylines[i];
                int symbol = result[line[0]];
                if (result[line[1]] != symbol ||
                    result[line[2]] != symbol)
                    continue;
                winLines++;
                _winLineIdx.Add(i);
                if (symbol == 5) _jackpot = true;
                totalMult += SymbolPayouts[symbol];
                foreach (int cell in line) winCell[cell] = true;
                _lineOverlays[i].gameObject.SetActive(true);
                if (summary.Length > 0) summary.Append(" · ");
                summary.Append(lineNames[i]).Append(' ')
                    .Append(SymbolNames[symbol]).Append(" ×")
                    .Append(SymbolPayouts[symbol]);
            }
            for (int i = 0; i < 9; i++)
                _cellHighlights[i].SetActive(winCell[i]);

            int payout = bet * totalMult;
            int crowdGain = winLines == 0
                ? 3
                : 12 + Math.Min(30, totalMult) + bet / 5;
            if (winLines > 0) _bestMatch = 3;
            if (payout > 0)
            {
                _state.AddOfficialGold(_executor.id, payout,
                    _pendingUseTreasury);
                _totalWon += payout - bet;
            }
            else _totalWon -= bet;
            _crowd += crowdGain;
            _status.text = winLines > 0
                ? L.F("slot_win_lines", summary.ToString(), payout,
                    crowdGain)
                : L.F("slot_miss", crowdGain);

            _lastWin = winLines > 0;
            if (totalMult >= 25) _jackpot = true;
            _winLineStart = Time.time;
            _winFlashUntil = Time.time +
                (_jackpot ? 4.2f : _lastWin ? 2.6f : 0.6f);
            if (_lastWin)
            {
                PlaySfx(_jackpot ? "win" : "coin");
                RectTransform rootRt = GetComponent<RectTransform>();
                MinigameFx.CoinRain(rootRt, _jackpot ? 64 : 30);
                MinigameFx.Burst(rootRt,
                    new Vector2(GridCenterX - 70f, GridCenterY),
                    new Color(1f, 0.85f, 0.35f),
                    _jackpot ? 42 : 22, 320f);
                if (_jackpot)
                    MinigameFx.Flash(rootRt,
                        new Color(1f, 0.85f, 0.3f), 0.4f);
                MinigameFx.FloatingText(rootRt,
                    new Vector2(GridCenterX - 70f, GridCenterY + 190f),
                    "+" + payout, new Color(1f, 0.85f, 0.3f), 40);
            }
            for (int i = 0; i < 3; i++)
            {
                bool columnWin = winCell[i] || winCell[3 + i] ||
                    winCell[6 + i];
                _windowFrames[i].color = _lastWin && columnWin
                    ? new Color(1f, 0.82f, 0.25f)
                    : _lastWin
                        ? new Color(0.72f, 0.52f, 0.16f)
                        : new Color(0.42f, 0.36f, 0.30f);
            }
            SetControlsEnabled(true);
            RefreshInfo();
        }

        private void SetControlsEnabled(bool enabled)
        {
            if (_spinButton != null)
                _spinButton.interactable = enabled && !_applied;
            if (_extraButton != null)
                _extraButton.interactable = enabled && !_applied;
            foreach (Button b in _betButtons)
                if (b != null) b.interactable = enabled && !_applied;
            if (_fundButton != null)
                _fundButton.interactable = enabled && !_applied &&
                    _state.CanUseTreasuryForOfficial;
            // 패스/마치기는 회전 중에도 항상 가능
            if (_finishButton != null)
                _finishButton.interactable = true;
        }

        private void ExtraSpin()
        {
            if (_applied || _spinning || _executor == null) return;
            if (!_state.SpendOfficialGold(_executor.id, 20,
                    _useTreasury))
            {
                _status.text = L.Get("fund_no_money");
                return;
            }
            _spinsLeft++;
            _status.text = L.Get("slot_extra_bought");
            RefreshInfo();
        }

        private void RefreshInfo()
        {
            int personal = _executor != null
                ? _state.PersonalGoldOf(_executor.id) : 0;
            _info.text = L.F("slot_info",
                _executor != null ? L.Name(_executor) : "-",
                _state.TreasuryGold, personal, _bet, _spinsLeft,
                _crowd, _totalWon,
                L.Get(_useTreasury ? "fund_source_treasury"
                    : "fund_source_personal"));
            if (_fundButton != null)
            {
                _fundButton.GetComponentInChildren<Text>().text =
                    L.F("fund_toggle", L.Get(_useTreasury
                        ? "fund_source_treasury"
                        : "fund_source_personal"));
                _fundButton.interactable = !_spinning && !_applied &&
                    _state.CanUseTreasuryForOfficial;
                _fundButton.GetComponent<Image>().color = _useTreasury
                    ? UiFactory.Accent : UiFactory.PanelLight;
            }
            for (int i = 0; i < _betButtons.Length; i++)
            {
                if (_betButtons[i] == null) continue;
                int value = i == 0 ? 10 : i == 1 ? 30 : 50;
                _betButtons[i].GetComponent<Image>().color =
                    value == _bet
                        ? UiFactory.Accent
                        : UiFactory.PanelLight;
            }
        }

        /// <summary>뒤로: 돌리기 전이면 명령을 쓰지 않고 취소하고,
        /// 이미 돌렸으면 현재 구경꾼/손익으로 정산합니다.</summary>
        private void OnBack()
        {
            if (_applied) { Close(_resultMsg); return; }
            if (!_started && !_spinning) { Close(null); return; }
            Finish();
        }

        private void Finish()
        {
            if (_applied)
            {
                Close(_resultMsg);
                return;
            }
            // 회전 중 패스: 결과를 즉시 확정하고 진행
            if (_spinning)
            {
                _spinCancelled = true;
                _spinRoutine = null;
                SnapReelsToResult();
                ApplySpinResult();
            }
            _applied = true;
            string msg;
            float score;
            if (!_started)
            {
                // 시작 전 패스: 자동 수색 명령으로 처리
                score = GameState.MinigamePassScore;
                msg = _state.PassMinigame(_state.PlayerFactionId,
                    _city.id, GameState.CityCommand.Search, _rng);
            }
            else
            {
                // 도중 패스: 자동 성과 수준 하한 보장
                _crowd = Math.Max(_crowd, 45);
                score = GameState.PassScore(Mathf.Clamp01(
                    _crowd / 120f +
                    (_bestMatch >= 3 ? 0.3f
                        : _bestMatch == 2 ? 0.15f : 0f)));
                msg = _state.ApplySearchSlotResult(
                    _state.PlayerFactionId, _city.id, _crowd, score,
                    _rng);
            }
            _resultMsg = msg;
            _status.text = (msg ?? L.Get("slot_cannot")) + " · " +
                L.Get(GameState.GradeKey(GameState.GradeOf(score)));
            _spinButton.gameObject.SetActive(false);
            _extraButton.gameObject.SetActive(false);
            foreach (Button b in _betButtons)
                if (b != null) b.gameObject.SetActive(false);
            _finishButton.GetComponentInChildren<Text>().text =
                L.Get("confirm");
            // 확인 버튼을 다시 누르면 닫힙니다
            _finishButton.onClick.RemoveAllListeners();
            _finishButton.onClick.AddListener(() => Close(msg));
            RefreshInfo();
        }

        private void Close(string msg)
        {
            if (_onComplete != null) _onComplete(msg);
            UiTransitions.PopOutAndDestroy(gameObject);
        }

        private void Update()
        {
            // 전구: 회전 중엔 추격(chase), 당첨/잭팟엔 빠른 점멸
            bool flashing = Time.time < _winFlashUntil;
            Color on = new Color(1f, 0.80f, 0.25f);
            Color onAlt = new Color(1f, 0.35f, 0.30f);
            Color off = new Color(0.45f, 0.32f, 0.18f);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                bool lit;
                if (_spinning)
                {
                    int head = (int)(Time.time * 18f) %
                        _lights.Length;
                    int dist = (i - head + _lights.Length) %
                        _lights.Length;
                    lit = dist < 4;
                    _lights[i].color = lit
                        ? (dist == 0 ? Color.white : on) : off;
                    continue;
                }
                float speed = flashing && _jackpot ? 20f
                    : flashing && _lastWin ? 14f : 3f;
                int phase = (int)(Time.time * speed) % 2;
                lit = (i % 2 == phase);
                _lights[i].color = lit
                    ? (i % 4 < 2 ? on : onAlt)
                    : off;
            }

            // 캐비닛 흔들림 (릴 정지 충격)
            if (_cabinet != null)
            {
                if (Time.time < _shakeUntil)
                {
                    float k = (_shakeUntil - Time.time) / 0.22f;
                    float amp = _shakeAmp * k;
                    _cabinet.anchoredPosition = _cabinetBase +
                        new Vector2(
                            Mathf.Sin(Time.time * 90f) * amp,
                            Mathf.Cos(Time.time * 110f) * amp * 0.6f);
                }
                else _cabinet.anchoredPosition = _cabinetBase;
            }

            // 당첨선 그어지는 애니메이션 + 맥동
            float pulse = 0.65f + 0.35f *
                Mathf.Sin(Time.time * 9f);
            for (int n = 0; n < _winLineIdx.Count; n++)
            {
                int i = _winLineIdx[n];
                Image line = _lineOverlays[i];
                if (line == null) continue;
                float draw = Mathf.Clamp01(
                    (Time.time - _winLineStart - n * 0.18f) / 0.32f);
                float eased = 1f - Mathf.Pow(1f - draw, 3f);
                RectTransform rt = line.rectTransform;
                rt.localScale = i >= 3 && i < 6
                    ? new Vector3(1f, Mathf.Max(0.02f, eased), 1f)
                    : new Vector3(Mathf.Max(0.02f, eased), 1f, 1f);
                Color c = line.color;
                c.a = pulse;
                line.color = c;
            }
            foreach (GameObject hl in _cellHighlights)
            {
                if (hl == null || !hl.activeSelf) continue;
                float scale = 1f + 0.04f *
                    Mathf.Sin(Time.time * 9f);
                hl.transform.localScale =
                    new Vector3(scale, scale, 1f);
            }
        }

        // ---- 레버 입력 (실물처럼 손으로 당김) ----

        internal bool LeverLocked
        {
            get { return _leverBusy || _spinning || _applied; }
        }

        internal void OnLeverGrab(float pointerY)
        {
            if (LeverLocked) return;
            _leverDragging = true;
            // 잡은 지점과 현재 진행도의 차이 (튀지 않게)
            _leverGrabOffset = PointerToProgress(pointerY) -
                _leverProgress;
            _leverVel = 0f;
            _leverLastProgress = _leverProgress;
            _leverLastTime = Time.time;
            PlaySfx("lever");
        }

        private static float PointerToProgress(float pointerY)
        {
            // 포인터 y(루트 로컬)를 진행도로: 위=0, 아래=1
            return (LeverTopY - pointerY) /
                (LeverTopY - LeverBottomY);
        }

        internal void OnLeverDragTo(float pointerY)
        {
            if (!_leverDragging || LeverLocked) return;
            float raw = PointerToProgress(pointerY) - _leverGrabOffset;
            // 저항감: 끝을 넘어서면 고무줄처럼 무겁게 늘어남
            float progress = raw < 0f
                ? raw * 0.25f
                : raw > 1f ? 1f + (raw - 1f) * 0.22f : raw;
            // 스프링 저항: 당길수록 무거워지는 느낌으로 살짝 지연
            float current = _leverProgress;
            float target = Mathf.Clamp(progress, -0.06f, 1.08f);
            float blended = Mathf.Lerp(current, target,
                1f - Mathf.Exp(-Time.deltaTime * 22f));
            float now = Time.time;
            if (now > _leverLastTime)
                _leverVel = (blended - _leverLastProgress) /
                    (now - _leverLastTime);
            _leverLastProgress = blended;
            _leverLastTime = now;
            SetLeverProgress(blended);
            // 라쳇: 일정 구간마다 딸깍
            if (Mathf.Abs(blended * 10f -
                    Mathf.Round(blended * 10f)) < 0.08f &&
                blended > 0.05f && blended < 0.98f)
                PlaySfx("tick");
        }

        internal void OnLeverRelease(bool wasClick)
        {
            _leverDragging = false;
            if (LeverLocked)
            {
                StartCoroutine(LeverSpringBackRoutine());
                return;
            }
            // 클릭(드래그 없음)이거나 문턱(55%)을 넘겨 당겼거나
            // 빠르게 휘둘렀으면 끝까지 당겨 회전, 아니면 스프링 복귀
            bool trigger = wasClick || _leverProgress > 0.55f ||
                _leverVel > 1.6f;
            if (trigger) StartCoroutine(LeverPullAndSpin());
            else StartCoroutine(LeverSpringBackRoutine());
        }

        private IEnumerator LeverPullAndSpin()
        {
            _leverBusy = true;
            float from = _leverProgress;
            float t = 0f;
            PlaySfx("lever");
            while (t < 1f)
            {
                t += Time.deltaTime / 0.14f;
                float p = Mathf.Clamp01(t);
                // 가속하며 끝까지 — 철컥
                SetLeverProgress(Mathf.Lerp(from, 1f, p * p));
                yield return null;
            }
            SetLeverProgress(1f);
            PlaySfx("clunk");
            _shakeAmp = 2.5f;
            _shakeUntil = Time.time + 0.18f;
            StartSpin(true);
            yield return new WaitForSeconds(0.12f);
            yield return LeverSpringBackRoutine();
            _leverBusy = false;
        }

        /// <summary>돌리기 버튼을 눌러도 레버가 같이 당겨집니다.</summary>
        private IEnumerator LeverAutoPull()
        {
            _leverBusy = true;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.22f;
                float p = Mathf.Clamp01(t);
                SetLeverProgress(p * p);
                yield return null;
            }
            PlaySfx("clunk");
            yield return new WaitForSeconds(0.1f);
            yield return LeverSpringBackRoutine();
            _leverBusy = false;
        }

        /// <summary>스프링 복귀: 오버슈트로 위에서 살짝 튕기며
        /// 흔들리다 멈춥니다 (감쇠 진동).</summary>
        private IEnumerator LeverSpringBackRoutine()
        {
            float from = _leverProgress;
            if (Mathf.Abs(from) < 0.01f)
            {
                SetLeverProgress(0f);
                yield break;
            }
            float t = 0f;
            const float duration = 0.65f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float p = t / duration;
                // 감쇠 코사인: 1 → 0 으로 가며 0 아래로 튕김
                float k = Mathf.Exp(-4.2f * p) *
                    Mathf.Cos(p * Mathf.PI * 3.2f);
                SetLeverProgress(from * k);
                yield return null;
            }
            SetLeverProgress(0f);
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

        /// <summary>레버 손잡이 드래그/클릭 입력. 포인터 위치를
        /// 루트 로컬 좌표로 바꿔 손잡이가 손을 따라오게 합니다.</summary>
        public class LeverHandle : MonoBehaviour,
            IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private SearchSlotView _view;
            private bool _dragging;
            private float _downTime;
            private Vector2 _downPos;

            public void Init(SearchSlotView view)
            {
                _view = view;
            }

            private float LocalY(PointerEventData eventData)
            {
                if (_view == null || _view._root == null) return 0f;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _view._root, eventData.position,
                    eventData.pressEventCamera, out local);
                return local.y;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                _dragging = true;
                _downTime = Time.time;
                _downPos = eventData.position;
                if (_view != null)
                    _view.OnLeverGrab(LocalY(eventData));
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (!_dragging || _view == null) return;
                _view.OnLeverDragTo(LocalY(eventData));
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (!_dragging) return;
                _dragging = false;
                bool wasClick = Time.time - _downTime < 0.35f &&
                    Vector2.Distance(_downPos, eventData.position) <
                    18f;
                if (_view != null) _view.OnLeverRelease(wasClick);
            }
        }
    }

    /// <summary>
    /// 슬롯 심볼 아이콘을 코드로 그립니다. 글자 대신 도형으로 그린
    /// 용/봉황/금괴/보석/종/행운7 텍스처를 만듭니다.
    /// </summary>
    internal static class SlotSymbolArt
    {
        private const int S = 128;

        public static Sprite[] BuildAll()
        {
            return new[]
            {
                Make(DrawDragon),
                Make(DrawPhoenix),
                Make(DrawGold),
                Make(DrawGem),
                Make(DrawBell),
                Make(DrawSeven),
            };
        }

        private delegate void Painter(Texture2D tex);

        private static Sprite Make(Painter painter)
        {
            Texture2D tex = new Texture2D(S, S);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
                tex.SetPixel(x, y, Color.clear);
            painter(tex);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S),
                new Vector2(0.5f, 0.5f));
        }

        // 좌표계: x 오른쪽, y 위쪽 (0~127)
        private static void Disc(Texture2D tex, float cx, float cy,
            float r, Color color)
        {
            int x0 = Mathf.Max(0, (int)(cx - r - 1));
            int x1 = Mathf.Min(S - 1, (int)(cx + r + 1));
            int y0 = Mathf.Max(0, (int)(cy - r - 1));
            int y1 = Mathf.Min(S - 1, (int)(cy + r + 1));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                if (dx * dx + dy * dy <= r * r)
                    tex.SetPixel(x, y, color);
            }
        }

        private static void Ellipse(Texture2D tex, float cx, float cy,
            float rx, float ry, Color color)
        {
            int x0 = Mathf.Max(0, (int)(cx - rx - 1));
            int x1 = Mathf.Min(S - 1, (int)(cx + rx + 1));
            int y0 = Mathf.Max(0, (int)(cy - ry - 1));
            int y1 = Mathf.Min(S - 1, (int)(cy + ry + 1));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                if (dx * dx + dy * dy <= 1f)
                    tex.SetPixel(x, y, color);
            }
        }

        private static void ThickLine(Texture2D tex, float x1, float y1,
            float x2, float y2, float width, Color color)
        {
            int steps = Mathf.Max(2,
                (int)(Vector2.Distance(new Vector2(x1, y1),
                    new Vector2(x2, y2)) * 2f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Disc(tex, Mathf.Lerp(x1, x2, t),
                    Mathf.Lerp(y1, y2, t), width * 0.5f, color);
            }
        }

        private static void Polygon(Texture2D tex, Color color,
            params Vector2[] points)
        {
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            foreach (Vector2 p in points)
            {
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
            }
            int y0 = Mathf.Max(0, (int)minY);
            int y1 = Mathf.Min(S - 1, (int)maxY);
            for (int y = y0; y <= y1; y++)
            {
                float minX = float.MaxValue;
                float maxX = float.MinValue;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector2 a = points[i];
                    Vector2 b = points[(i + 1) % points.Length];
                    if ((a.y <= y && b.y > y) ||
                        (b.y <= y && a.y > y))
                    {
                        float x = a.x + (y - a.y) / (b.y - a.y) *
                            (b.x - a.x);
                        minX = Mathf.Min(minX, x);
                        maxX = Mathf.Max(maxX, x);
                    }
                }
                if (maxX < minX) continue;
                int x0 = Mathf.Max(0, (int)minX);
                int x1 = Mathf.Min(S - 1, (int)maxX);
                for (int x = x0; x <= x1; x++)
                    tex.SetPixel(x, y, color);
            }
        }

        private static void DrawDragon(Texture2D tex)
        {
            Color body = new Color(0.12f, 0.55f, 0.30f);
            Color belly = new Color(0.85f, 0.80f, 0.45f);
            Color horn = new Color(0.95f, 0.85f, 0.55f);
            // 몸통 곡선
            Vector2[] spine =
            {
                new Vector2(24, 30), new Vector2(44, 52),
                new Vector2(38, 78), new Vector2(58, 96),
                new Vector2(84, 92),
            };
            for (int i = 0; i < spine.Length - 1; i++)
                ThickLine(tex, spine[i].x, spine[i].y,
                    spine[i + 1].x, spine[i + 1].y, 20f, body);
            for (int i = 0; i < spine.Length - 1; i++)
                ThickLine(tex, spine[i].x + 4, spine[i].y - 4,
                    spine[i + 1].x + 4, spine[i + 1].y - 4, 8f, belly);
            // 꼬리
            Polygon(tex, body, new Vector2(24, 30),
                new Vector2(8, 16), new Vector2(34, 14));
            // 머리
            Disc(tex, 92, 94, 17f, body);
            Ellipse(tex, 106, 88, 13f, 9f, body);
            Disc(tex, 112, 84, 4f, new Color(0.75f, 0.20f, 0.20f));
            // 뿔/수염
            ThickLine(tex, 84, 108, 74, 122, 6f, horn);
            ThickLine(tex, 94, 110, 90, 124, 6f, horn);
            ThickLine(tex, 114, 92, 126, 98, 4f, horn);
            ThickLine(tex, 114, 84, 126, 78, 4f, horn);
            // 눈
            Disc(tex, 94, 99, 5f, Color.white);
            Disc(tex, 95, 99, 2.6f, Color.black);
            // 다리
            ThickLine(tex, 52, 44, 62, 28, 9f, body);
            ThickLine(tex, 44, 76, 30, 64, 9f, body);
        }

        private static void DrawPhoenix(Texture2D tex)
        {
            Color body = new Color(0.85f, 0.30f, 0.16f);
            Color wing = new Color(0.95f, 0.55f, 0.15f);
            Color tail = new Color(0.90f, 0.70f, 0.20f);
            // 꼬리 깃
            ThickLine(tex, 56, 52, 26, 14, 9f, tail);
            ThickLine(tex, 62, 50, 46, 10, 9f, body);
            ThickLine(tex, 68, 50, 66, 12, 9f, tail);
            ThickLine(tex, 52, 54, 14, 34, 8f, wing);
            // 몸통
            Ellipse(tex, 66, 66, 20f, 26f, body);
            // 날개
            Polygon(tex, wing, new Vector2(58, 78),
                new Vector2(18, 104), new Vector2(30, 70),
                new Vector2(16, 62), new Vector2(52, 52));
            Polygon(tex, wing, new Vector2(74, 80),
                new Vector2(110, 108), new Vector2(102, 72),
                new Vector2(116, 66), new Vector2(82, 54));
            // 머리/벼슬/부리
            Disc(tex, 72, 98, 13f, body);
            ThickLine(tex, 66, 108, 58, 122, 6f, tail);
            ThickLine(tex, 74, 110, 72, 125, 6f, tail);
            ThickLine(tex, 80, 108, 86, 121, 6f, tail);
            Polygon(tex, tail, new Vector2(83, 100),
                new Vector2(100, 94), new Vector2(83, 90));
            Disc(tex, 75, 101, 4f, Color.white);
            Disc(tex, 76, 101, 2f, Color.black);
        }

        private static void DrawGold(Texture2D tex)
        {
            Color gold = new Color(0.96f, 0.76f, 0.22f);
            Color dark = new Color(0.78f, 0.55f, 0.10f);
            Color light = new Color(1f, 0.90f, 0.45f);
            // 금괴 본체 (원보)
            Polygon(tex, gold, new Vector2(24, 34),
                new Vector2(104, 34), new Vector2(92, 62),
                new Vector2(36, 62));
            Polygon(tex, dark, new Vector2(24, 34),
                new Vector2(104, 34), new Vector2(100, 44),
                new Vector2(28, 44));
            Ellipse(tex, 64, 70, 30f, 18f, gold);
            Ellipse(tex, 64, 76, 20f, 12f, light);
            // 동전
            Disc(tex, 34, 96, 15f, gold);
            Disc(tex, 34, 96, 11f, light);
            Polygon(tex, dark, new Vector2(29, 91),
                new Vector2(39, 91), new Vector2(39, 101),
                new Vector2(29, 101));
            Disc(tex, 94, 98, 13f, gold);
            Disc(tex, 94, 98, 9f, light);
            Polygon(tex, dark, new Vector2(90, 94),
                new Vector2(98, 94), new Vector2(98, 102),
                new Vector2(90, 102));
            // 반짝임
            ThickLine(tex, 64, 104, 64, 118, 5f, light);
            ThickLine(tex, 57, 111, 71, 111, 5f, light);
        }

        private static void DrawGem(Texture2D tex)
        {
            Color main = new Color(0.20f, 0.75f, 0.90f);
            Color light = new Color(0.65f, 0.95f, 1f);
            Color dark = new Color(0.08f, 0.45f, 0.70f);
            Polygon(tex, main, new Vector2(34, 92),
                new Vector2(94, 92), new Vector2(64, 22));
            Polygon(tex, light, new Vector2(34, 92),
                new Vector2(52, 92), new Vector2(64, 22));
            Polygon(tex, dark, new Vector2(76, 92),
                new Vector2(94, 92), new Vector2(64, 22));
            Polygon(tex, light, new Vector2(34, 92),
                new Vector2(46, 108), new Vector2(82, 108),
                new Vector2(94, 92));
            ThickLine(tex, 34, 92, 94, 92, 4f, Color.white);
            ThickLine(tex, 46, 108, 64, 92, 3f, Color.white);
            ThickLine(tex, 82, 108, 64, 92, 3f, Color.white);
            // 반짝임
            ThickLine(tex, 100, 104, 100, 120, 5f, light);
            ThickLine(tex, 92, 112, 108, 112, 5f, light);
        }

        private static void DrawBell(Texture2D tex)
        {
            Color gold = new Color(0.95f, 0.72f, 0.20f);
            Color dark = new Color(0.72f, 0.48f, 0.08f);
            Color light = new Color(1f, 0.88f, 0.42f);
            // 고리
            Disc(tex, 64, 112, 9f, dark);
            Disc(tex, 64, 112, 5f, new Color(0.96f, 0.93f, 0.85f));
            // 종 몸통
            Ellipse(tex, 64, 88, 26f, 22f, gold);
            Polygon(tex, gold, new Vector2(40, 88),
                new Vector2(88, 88), new Vector2(98, 44),
                new Vector2(30, 44));
            Polygon(tex, dark, new Vector2(30, 44),
                new Vector2(98, 44), new Vector2(102, 34),
                new Vector2(26, 34));
            Ellipse(tex, 50, 76, 8f, 20f, light);
            ThickLine(tex, 38, 62, 90, 62, 5f, dark);
            // 추
            Disc(tex, 64, 26, 9f, dark);
            // 리본
            Polygon(tex, new Color(0.80f, 0.16f, 0.22f),
                new Vector2(64, 104), new Vector2(42, 116),
                new Vector2(46, 98));
            Polygon(tex, new Color(0.80f, 0.16f, 0.22f),
                new Vector2(64, 104), new Vector2(86, 116),
                new Vector2(82, 98));
        }

        private static void DrawSeven(Texture2D tex)
        {
            Color red = new Color(0.85f, 0.14f, 0.20f);
            Color dark = new Color(0.55f, 0.06f, 0.12f);
            Color light = new Color(1f, 0.45f, 0.42f);
            // 그림자
            ThickLine(tex, 36, 102, 98, 102, 20f, dark);
            ThickLine(tex, 94, 100, 58, 26, 20f, dark);
            // 본체
            ThickLine(tex, 32, 106, 94, 106, 20f, red);
            ThickLine(tex, 90, 104, 54, 30, 20f, red);
            ThickLine(tex, 32, 111, 94, 111, 6f, light);
            // 별 장식
            Disc(tex, 30, 34, 7f, new Color(0.96f, 0.76f, 0.22f));
            Disc(tex, 102, 44, 6f, new Color(0.96f, 0.76f, 0.22f));
            ThickLine(tex, 30, 22, 30, 46, 4f,
                new Color(0.96f, 0.76f, 0.22f));
            ThickLine(tex, 18, 34, 42, 34, 4f,
                new Color(0.96f, 0.76f, 0.22f));
        }
    }
}
