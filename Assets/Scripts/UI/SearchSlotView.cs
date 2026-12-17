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
    /// 기본 RTP ≈ 93.3%로 확률표는 지력과 무관하게 동일합니다.
    /// 대신 지력이 높으면 릴이 느리게 돌고, 회전 중 손/발 키
    /// (J/Z/F·스페이스)를 누르면 패링 같은 슬로모션이 걸려
    /// 정지 타이밍에 줄을 맞추기 쉬워집니다 (조작 보정).
    /// tools/simulate_gambling.py 참조.
    /// 베팅은 5/10/30으로 낮춰 참가비 부담을 줄였습니다.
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
        private float SearchStat()
        {
            return _executor != null && _state != null
                ? _state.ManualStat(_executor, "intelligence") * 0.7f +
                  _state.ManualStat(_executor, "charm") * 0.3f : 50f;
        }
        private int _spinsLeft = 3;
        private int _bet = 5;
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
        private readonly Image[] _lineGlowOverlays = new Image[8];
        private readonly Image[] _blurOverlays = new Image[3];
        private readonly Image[] _reelFlashes = new Image[3];
        private readonly Image[] _reelDims = new Image[3];
        private Image _spotlight;
        private RectTransform _shineSweep;
        private RectTransform _rays;
        private Image _raysImage;
        private RectTransform _banner;
        private Text _bannerText;
        private Text _countText;
        // 최종 셀 아이콘 (열, 행) — 정지 팝/당첨 부유 연출용
        private readonly RectTransform[,] _finalIcons =
            new RectTransform[3, 3];
        private readonly bool[] _winCell = new bool[9];
        private int _winTier; // 0 없음 1 일반 2 대박 3 잭팟
        private int _spinGen;
        private float _celebrateUntil;
        private float _bannerStart;
        private float _nextHeartbeat;
        private float _shakeDuration = 0.22f;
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
        // 패링 슬로모션: 지력 비례 강도/길이, 회전당 횟수 제한
        private float _slowmoUntil;
        private float _slowmoFactor = 1f;
        private int _slowmoCharges;
        private float _slowmoCooldownUntil;
        private readonly bool[] _nudgeArmed = new bool[3];
        private readonly bool[] _reelStopped = new bool[3];
        private Image[] _slowmoEdges;
        private readonly System.Collections.Generic.List<Image> _neonStrips = new System.Collections.Generic.List<Image>();

        public static SearchSlotView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("SearchSlot",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SearchSlotView view = go.AddComponent<SearchSlotView>();
            Officer dialogueSpeaker =
                DialogueLines.Executor(state, city, "charm");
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
            DialogueScroll.ShowContext(parent, "slot",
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
                _state.PlayerFactionId, GameState.CityCommand.Search);
            _useTreasury = _state.CanUseTreasuryForOfficial;
            _symbolSprites = SlotSymbolArt.BuildAll();

            RectTransform root = GetComponent<RectTransform>();
            _root = root;
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Search);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.04f, 0.08f, 1f);

            // 대박/잭팟 때 캐비닛 뒤에서 회전하는 빛줄기
            _rays = UiFactory.CreatePanel(root, "WinRays",
                new Color(1f, 0.85f, 0.35f, 0f));
            _raysImage = _rays.GetComponent<Image>();
            _raysImage.sprite = RaysSprite();
            _raysImage.raycastTarget = false;
            Place(_rays, -70, -8, 1240, 1240);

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

            // 라스베가스 네온 테두리 (캐비닛 안쪽 + 릴 창 주변)
            for (int i = 0; i < 4; i++)
            {
                RectTransform neon = UiFactory.CreatePanel(cabinet,
                    "Neon_" + i, Color.white);
                neon.GetComponent<Image>().raycastTarget = false;
                if (i == 0) Place(neon, 0, 228, 840, 7);
                else if (i == 1) Place(neon, 0, -112, 840, 7);
                else if (i == 2) Place(neon, -424, 58, 7, 348);
                else Place(neon, 424, 58, 7, 348);
                _neonStrips.Add(neon.GetComponent<Image>());
            }
            MinigameFx.SparkleField(cabinet,
                new Color(1f, 0.75f, 0.35f), 30);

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
                ArcadeMetal.Create(window, strip: strip);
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

            BuildReelOverlays(cabinet);
            BuildCellHighlights(cabinet);
            BuildLineOverlays(cabinet);
            // 대기 중 심볼 위를 지나가는 광택 스윕
            _shineSweep = UiFactory.CreatePanel(cabinet, "ShineSweep",
                new Color(1f, 1f, 1f, 0f));
            _shineSweep.GetComponent<Image>().raycastTarget = false;
            Place(_shineSweep, ColX(0), GridCenterY, 70, 340);
            _shineSweep.localRotation = Quaternion.Euler(0, 0, 16f);
            BuildPaytable(cabinet);

            _info = UiFactory.CreateText(cabinet, "Info", "", 19,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_info.rectTransform, 0, -124, 820, 30);
            _status = UiFactory.CreateText(cabinet, "Status", "", 17,
                new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, -154, 840, 30);

            int[] bets = { 5, 10, 30 };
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

            // 대박/잭팟 배너 (슬램인) + 배당 카운트업
            _banner = UiFactory.CreatePanel(root, "WinBanner",
                new Color(0.45f, 0.06f, 0.10f, 0.92f));
            _banner.GetComponent<Image>().raycastTarget = false;
            Place(_banner, -70, 150, 620, 104);
            RectTransform bannerFrame = UiFactory.CreatePanel(_banner,
                "BannerFrame", new Color(1f, 0.82f, 0.25f, 0.9f));
            bannerFrame.GetComponent<Image>().raycastTarget = false;
            Place(bannerFrame, 0, 48, 620, 8);
            RectTransform bannerFrame2 = UiFactory.CreatePanel(_banner,
                "BannerFrame2", new Color(1f, 0.82f, 0.25f, 0.9f));
            bannerFrame2.GetComponent<Image>().raycastTarget = false;
            Place(bannerFrame2, 0, -48, 620, 8);
            _bannerText = UiFactory.CreateText(_banner, "BannerText",
                "", 54, new Color(1f, 0.88f, 0.35f),
                TextAnchor.MiddleCenter);
            _bannerText.fontStyle = FontStyle.Bold;
            _bannerText.raycastTarget = false;
            Place(_bannerText.rectTransform, 0, 0, 620, 104);
            _banner.gameObject.SetActive(false);

            _countText = UiFactory.CreateText(root, "PayoutCount",
                "", 44, new Color(1f, 0.85f, 0.30f),
                TextAnchor.MiddleCenter);
            _countText.fontStyle = FontStyle.Bold;
            _countText.raycastTarget = false;
            Place(_countText.rectTransform, GridCenterX - 70f,
                GridCenterY + 180f, 420, 60);
            _countText.gameObject.SetActive(false);

            _slowmoEdges = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                RectTransform edge = UiFactory.CreatePanel(root,
                    "SlowmoEdge_" + i, new Color(0.35f, 0.55f, 1f, 0f));
                edge.GetComponent<Image>().raycastTarget = false;
                if (i == 0) Place(edge, 0, 345, 1280, 46);
                else if (i == 1) Place(edge, 0, -345, 1280, 46);
                else if (i == 2) Place(edge, -615, 0, 46, 720);
                else Place(edge, 615, 0, 46, 720);
                _slowmoEdges[i] = edge.GetComponent<Image>();
            }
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

        private int Intel()
        {
            return _executor != null && _state != null
                ? _state.ManualStat(_executor, "intelligence") : 50;
        }

        // 확률표는 지력과 무관하게 동일합니다. 지력은 릴 속도와
        // 슬로모션(정지 타이밍) 조작 보정으로만 작용합니다.
        private float ReelDurationScale()
        {
            return 0.75f + Intel() / 200f; // 지력0 0.75배속길이, 100 1.25
        }

        private float SlowmoFactorForIntel()
        {
            return Mathf.Max(0.12f, 0.45f - Intel() * 0.0033f);
        }

        private float SlowmoDurationForIntel()
        {
            return 0.8f + Intel() / 100f * 1.4f;
        }

        private int SlowmoChargesPerSpin()
        {
            return 1 + Intel() / 50; // 0~49:1, 50~99:2, 100:3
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

        /// <summary>릴별 플래시/딤/스포트라이트 오버레이.</summary>
        private void BuildReelOverlays(RectTransform cabinet)
        {
            for (int i = 0; i < 3; i++)
            {
                RectTransform dim = UiFactory.CreatePanel(cabinet,
                    "ReelDim_" + i, new Color(0.02f, 0.02f, 0.06f, 0f));
                dim.GetComponent<Image>().raycastTarget = false;
                Place(dim, ColX(i), GridCenterY, 152, 324);
                _reelDims[i] = dim.GetComponent<Image>();

                RectTransform flash = UiFactory.CreatePanel(cabinet,
                    "ReelFlash_" + i, new Color(1f, 0.95f, 0.80f, 0f));
                flash.GetComponent<Image>().raycastTarget = false;
                Place(flash, ColX(i), GridCenterY, 152, 324);
                _reelFlashes[i] = flash.GetComponent<Image>();
            }
            // 니어미스 때 마지막 릴만 비추는 스포트라이트
            RectTransform spot = UiFactory.CreatePanel(cabinet,
                "Spotlight", new Color(1f, 0.88f, 0.45f, 0f));
            _spotlight = spot.GetComponent<Image>();
            _spotlight.sprite = MinigameFx.GlowSprite();
            _spotlight.raycastTarget = false;
            Place(spot, ColX(2), GridCenterY, 300, 460);
        }

        private static Sprite _raysSprite;

        /// <summary>방사형 빛줄기 스프라이트 (코드 생성, 캐시).</summary>
        private static Sprite RaysSprite()
        {
            if (_raysSprite != null) return _raysSprite;
            const int size = 256;
            Texture2D tex = new Texture2D(size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f;
                float dy = y - size / 2f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) /
                    (size / 2f);
                float ang = Mathf.Atan2(dy, dx);
                // 12개 쐐기 빛줄기, 중심에서 멀어질수록 옅게
                float wedge = Mathf.Pow(
                    Mathf.Abs(Mathf.Sin(ang * 6f)), 3f);
                float alpha = wedge *
                    Mathf.Clamp01(1f - dist) *
                    Mathf.Clamp01(dist * 4f);
                tex.SetPixel(x, y,
                    new Color(1f, 1f, 1f, alpha));
            }
            tex.Apply();
            _raysSprite = Sprite.Create(tex,
                new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _raysSprite;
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
                // 굵은 글로우 빔 (얇은 선 아래 깔림)
                Color glowColor = color;
                glowColor.a = 0.32f;
                RectTransform glow = UiFactory.CreatePanel(cabinet,
                    "WinLineGlow_" + i, glowColor);
                RectTransform line = UiFactory.CreatePanel(cabinet,
                    "WinLine_" + i, color);
                if (i < 3)
                {
                    Place(glow, GridCenterX, RowY(i),
                        2f * ColSpacing + 72f, 30);
                    Place(line, GridCenterX, RowY(i),
                        2f * ColSpacing + 72f, 7);
                }
                else if (i < 6)
                {
                    Place(glow, ColX(i - 3), GridCenterY,
                        30, 2f * CellH + 72f);
                    Place(line, ColX(i - 3), GridCenterY,
                        7, 2f * CellH + 72f);
                }
                else
                {
                    Place(glow, GridCenterX, GridCenterY,
                        diagLength, 30);
                    glow.localRotation = Quaternion.Euler(0, 0,
                        i == 6 ? -diagAngle : diagAngle);
                    Place(line, GridCenterX, GridCenterY,
                        diagLength, 7);
                    line.localRotation = Quaternion.Euler(0, 0,
                        i == 6 ? -diagAngle : diagAngle);
                }
                glow.GetComponent<Image>().raycastTarget = false;
                glow.gameObject.SetActive(false);
                _lineGlowOverlays[i] = glow.GetComponent<Image>();
                line.GetComponent<Image>().raycastTarget = false;
                line.gameObject.SetActive(false);
                _lineOverlays[i] = line.GetComponent<Image>();
            }
        }

        private void ClearWinDisplay()
        {
            foreach (Image line in _lineOverlays)
                if (line != null) line.gameObject.SetActive(false);
            foreach (Image glow in _lineGlowOverlays)
                if (glow != null) glow.gameObject.SetActive(false);
            foreach (GameObject hl in _cellHighlights)
                if (hl != null) hl.SetActive(false);
            for (int i = 0; i < 9; i++) _winCell[i] = false;
            ResetFinalIcons();
            SetNearMissDim(false);
            if (_banner != null) _banner.gameObject.SetActive(false);
            if (_countText != null)
                _countText.gameObject.SetActive(false);
            if (_raysImage != null)
                _raysImage.color = new Color(1f, 0.85f, 0.35f, 0f);
            _winTier = 0;
            _celebrateUntil = 0f;
            _winLineIdx.Clear();
            _jackpot = false;
        }

        private void ResetFinalIcons()
        {
            for (int c = 0; c < 3; c++)
            for (int r = 0; r < 3; r++)
            {
                RectTransform icon = _finalIcons[c, r];
                if (icon == null) continue;
                icon.localScale = Vector3.one;
                icon.anchoredPosition = new Vector2(0, 10);
            }
        }

        /// <summary>니어미스: 앞 두 릴을 어둡게, 마지막 릴에
        /// 스포트라이트를 켭니다.</summary>
        private void SetNearMissDim(bool on)
        {
            for (int i = 0; i < 3; i++)
                if (_reelDims[i] != null)
                    _reelDims[i].color = new Color(
                        0.02f, 0.02f, 0.06f,
                        on && i < 2 ? 0.52f : 0f);
            if (_spotlight != null && !on)
                _spotlight.color = new Color(1f, 0.88f, 0.45f, 0f);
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
                if (i >= cells - 3)
                    _finalIcons[reel, i - (cells - 3)] = icon;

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
            _slowmoCharges = SlowmoChargesPerSpin();
            _slowmoUntil = 0f;
            for (int i = 0; i < 3; i++)
            { _nudgeArmed[i] = false; _reelStopped[i] = false; }
            _spinCancelled = false;
            _spinGen++;
            _nextHeartbeat = 0f;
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
            _status.text = "돌아갑니다… J/Z/F·스페이스: 패링 슬로모션 (남은 " + _slowmoCharges + "회)";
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
            float scale = ReelDurationScale();
            float[] durations =
            {
                1.35f * scale, 1.85f * scale,
                (_anticipation ? 3.3f : 2.45f) * scale
            };
            float elapsed = 0f;
            float total = durations[2];
            float[] prevY = new float[3];
            int[] prevCell = new int[3];
            bool[] stopped = new bool[3];
            while (elapsed < total && !_spinCancelled)
            {
                float slow = Time.time < _slowmoUntil
                    ? _slowmoFactor : 1f;
                elapsed += Time.deltaTime * slow;
                float rolling=0;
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
                    rolling+=blurK;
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
                        if (speed > 500f) SoundManager.Ensure().PlayImpact("ratchet",.13f);
                    }
                    // 니어미스 기대: 앞 릴은 어둡게, 마지막 릴만
                    // 스포트라이트 + 프레임 발광 + 심장 박동 소리.
                    // 마지막 릴은 이미 길게(3.3초) 슬로모로 돕니다.
                    if (_anticipation && i == 2 && stopped[1] &&
                        !stopped[2])
                    {
                        SetNearMissDim(true);
                        float glow = 0.65f + 0.35f *
                            Mathf.Sin(Time.time * 14f);
                        _windowFrames[2].color = new Color(
                            1f, 0.72f * glow + 0.2f, 0.15f);
                        if (_spotlight != null)
                            _spotlight.color = new Color(
                                1f, 0.88f, 0.45f,
                                0.30f + 0.22f * glow);
                        if (Time.time >= _nextHeartbeat)
                        {
                            _nextHeartbeat = Time.time + 0.58f;
                            PlaySfx("heartbeat");
                        }
                        if (elapsed > durations[1] + 0.05f &&
                            _status.text != "…!")
                            _status.text = "…!";
                    }
                    if (p >= 1f && !stopped[i])
                    {
                        stopped[i] = true;
                        _reelStopped[i] = true;
                        if (_nudgeArmed[i]) ApplyLineNudge(i);
                        _strips[i].anchoredPosition =
                            new Vector2(0, target);
                        _strips[i].localScale = Vector3.one;
                        if (_blurOverlays[i] != null)
                            _blurOverlays[i].color =
                                new Color(0.98f, 0.95f, 0.88f, 0f);
                        // 쿵 — 캐비닛 흔들림 + 심볼 팝 + 링 충격파
                        // + 릴 전체 라이트 플래시
                        SoundManager.Ensure().PlayImpact("brake",.61f);
                        _shakeAmp = i == 2 ? 6f : 3.5f;
                        _shakeDuration = 0.24f;
                        _shakeUntil = Time.time + _shakeDuration;
                        RectTransform rootRt =
                            GetComponent<RectTransform>();
                        Vector2 reelPos = new Vector2(
                            ColX(i) - 70f, GridCenterY);
                        MinigameFx.RingPulse(rootRt, reelPos,
                            new Color(1f, 0.85f, 0.4f, 0.9f), 210f);
                        MinigameFx.RingPulse(rootRt, reelPos,
                            new Color(1f, 1f, 1f, 0.55f), 130f);
                        MinigameFx.Burst(rootRt, reelPos,
                            new Color(1f, 0.88f, 0.45f), 12, 220f);
                        StartCoroutine(ReelStopFx(i, _spinGen));
                        if (i == 2) SetNearMissDim(false);
                    }
                }
                SoundManager.Ensure().Motor(false,slow,rolling/3f);
                yield return null;
            }
            SoundManager.Ensure().Motor(false,0,0);
            if (_spinCancelled) yield break;
            SnapReelsToResult();
            _spinRoutine = null;
            ApplySpinResult();
        }

        /// <summary>릴 정지 연출: 심볼이 행 순서대로 팝하고
        /// 릴 전체에 빛이 번쩍입니다.</summary>
        private IEnumerator ReelStopFx(int reel, int gen)
        {
            Image flash = _reelFlashes[reel];
            float t = 0f;
            const float duration = 0.42f;
            while (t < duration && gen == _spinGen)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                if (flash != null)
                    flash.color = new Color(1f, 0.95f, 0.80f,
                        0.42f * (1f - p));
                for (int r = 0; r < 3; r++)
                {
                    RectTransform icon = _finalIcons[reel, r];
                    if (icon == null) continue;
                    if (_winCell[r * 3 + reel]) continue;
                    float local = Mathf.Clamp01(
                        (t - r * 0.06f) / 0.30f);
                    float pop = 1f + 0.38f *
                        Mathf.Sin(local * Mathf.PI) *
                        (1f - local * 0.4f);
                    icon.localScale = new Vector3(pop, pop, 1f);
                }
                yield return null;
            }
            if (flash != null)
                flash.color = new Color(1f, 0.95f, 0.80f, 0f);
            if (gen != _spinGen) yield break;
            for (int r = 0; r < 3; r++)
            {
                if (_winCell[r * 3 + reel]) continue;
                RectTransform icon = _finalIcons[reel, r];
                if (icon == null) continue;
                icon.localScale = Vector3.one;
                icon.anchoredPosition = new Vector2(0, 10);
            }
        }

        // 패링 슬로모션 발동: 근처 동작이 느려지고, 다음에 멈출
        // 릴의 줄 보정이 무장됩니다.
        private void TrySlowmo()
        {
            if (!_spinning || _slowmoCharges <= 0 ||
                Time.time < _slowmoCooldownUntil) return;
            _slowmoCharges--;
            _slowmoFactor = SlowmoFactorForIntel();
            _slowmoUntil = Time.time + SlowmoDurationForIntel();
            _slowmoCooldownUntil = _slowmoUntil + 0.8f;
            // 줄 보정은 마지막 릴 정지 때 한 번만 적용됩니다.
            if (!_reelStopped[2]) _nudgeArmed[2] = true;
            _status.text = "패링 슬로모션! 정지 타이밍을 노리세요 (남은 "
                + _slowmoCharges + "회)";
            PlaySfx("parry");
            RefreshInfo();
        }

        // 줄 보정: 멈추는 릴의 열을 회전시켜 당첨선이 가장
        // 좋아지는 정렬로 맞춥니다 (심볼 구성은 그대로).
        private void ApplyLineNudge(int reel)
        {
            _nudgeArmed[reel] = false;
            if (_pendingResult == null) return;
            int bestRot = 0, bestMult = -1;
            for (int rot = 0; rot < 3; rot++)
            {
                int[] trial = (int[])_pendingResult.Clone();
                for (int r = 0; r < 3; r++)
                    trial[r * 3 + reel] =
                        _pendingResult[((r + rot) % 3) * 3 + reel];
                int mult = 0;
                foreach (int[] line in Paylines)
                {
                    int sym = trial[line[0]];
                    if (trial[line[1]] == sym && trial[line[2]] == sym)
                        mult += SymbolPayouts[sym];
                }
                if (mult > bestMult) { bestMult = mult; bestRot = rot; }
            }
            if (bestRot == 0) return;
            int[] col = new int[3];
            for (int r = 0; r < 3; r++)
                col[r] = _pendingResult[((r + bestRot) % 3) * 3 + reel];
            for (int r = 0; r < 3; r++)
                _pendingResult[r * 3 + reel] = col[r];
            FillStrip(reel, col, 3);
            _strips[reel].anchoredPosition =
                new Vector2(0, CellH);
            _status.text = "줄 보정 성공! 한 줄 맞췄습니다";
            PlaySfx("chime");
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
            bool[] winCell = _winCell;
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
                _lineGlowOverlays[i].gameObject.SetActive(true);
                _lineOverlays[i].gameObject.SetActive(true);
                if (summary.Length > 0) summary.Append(" · ");
                summary.Append(lineNames[i]).Append(' ')
                    .Append(SymbolNames[symbol]).Append(" ×")
                    .Append(SymbolPayouts[symbol]);
            }
            for (int i = 0; i < 9; i++)
                _cellHighlights[i].SetActive(winCell[i]);

            // 여러 줄 동시 당첨 보너스: 3줄+ x1.5, 5줄+ x2,
            // 가로·세로·대각선 8줄 전부 x3으로 크게 터집니다.
            float lineBonus = winLines >= 8 ? 3f
                : winLines >= 5 ? 2f : winLines >= 3 ? 1.5f : 1f;
            if (lineBonus > 1f)
                summary.Append(" · ").Append(winLines)
                    .Append("줄 보너스 ×").Append(lineBonus);
            int payout = (int)Math.Round(bet * totalMult * lineBonus);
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
            // 당첨 단계: 일반 / 대박(×12+) / 잭팟(행운7 또는 ×35+)
            _winTier = !_lastWin ? 0
                : _jackpot && totalMult >= 35 ? 3
                : totalMult >= 12 ? 2 : 1;
            if (_jackpot && _winTier < 2) _winTier = 2;
            _winLineStart = Time.time;
            _winFlashUntil = Time.time +
                (_winTier >= 3 ? 5.2f
                    : _winTier == 2 ? 4.0f
                    : _lastWin ? 2.6f : 0.6f);
            _celebrateUntil = _winFlashUntil;
            if (_lastWin)
                StartCoroutine(CelebrationRoutine(payout, _spinGen, totalMult, winLines));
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

        /// <summary>당첨 축하 연출 (상업 슬롯의 잭팟 언어):
        /// 배너 슬램인 → 당첨선 순차 빔+파티클 → 금화 분수/
        /// 색종이 → 배당 카운트업이 잔액 쪽으로 날아갑니다.</summary>
        private IEnumerator CelebrationRoutine(int payout, int gen, int totalMult = 1, int winLines = 1)
        {
            RectTransform rootRt = GetComponent<RectTransform>();
            Vector2 center = new Vector2(
                GridCenterX - 70f, GridCenterY);
            PlaySfx(_winTier >= 2 ? "win" : "coin");
            if (_winTier >= 2)
            {
                PlaySfx("cheer");
                PlaySfx("drum");
                MinigameFx.Flash(rootRt,
                    new Color(1f, 0.85f, 0.3f),
                    _winTier >= 3 ? 0.5f : 0.35f);
                _shakeAmp = _winTier >= 3 ? 11f : 8f;
                _shakeDuration = _winTier >= 3 ? 0.9f : 0.65f;
                _shakeUntil = Time.time + _shakeDuration;
                // 배너 슬램인
                _bannerText.text = L.Get(_winTier >= 3
                    ? "slot_jackpot_banner" : "slot_big_win");
                _banner.gameObject.SetActive(true);
                _bannerStart = Time.time;
                _banner.localScale = new Vector3(2.6f, 2.6f, 1f);
                MinigameFx.Burst(rootRt,
                    new Vector2(-70f, 150f),
                    new Color(1f, 0.85f, 0.35f), 36, 380f);
            }

            // 배수만큼 금화가 우수수 떨어져 아래 트레이에 쌓입니다.
            StartCoroutine(CoinPileRoutine(totalMult, winLines, gen));
            // 배당 카운트업은 축하와 동시에 시작
            StartCoroutine(PayoutCountRoutine(payout, gen));

            // 당첨선 순차 축하: 빔을 따라 입자가 흐르고 셀마다 폭발
            int[] lines = _winLineIdx.ToArray();
            foreach (int lineIdx in lines)
            {
                if (gen != _spinGen) yield break;
                int[] line = Paylines[lineIdx];
                Vector2 from = CellRootPos(line[0]);
                Vector2 to = CellRootPos(line[2]);
                Color beam = _lineOverlays[lineIdx].color;
                beam.a = 1f;
                MinigameFx.Tracer(rootRt, from, to, beam);
                MinigameFx.Tracer(rootRt, to, from, beam);
                foreach (int cell in line)
                {
                    MinigameFx.Burst(rootRt, CellRootPos(cell),
                        new Color(1f, 0.88f, 0.40f),
                        _winTier >= 2 ? 18 : 10, 260f);
                    MinigameFx.RingPulse(rootRt, CellRootPos(cell),
                        new Color(1f, 0.85f, 0.4f, 0.8f), 150f);
                }
                PlaySfx("chime");
                yield return new WaitForSeconds(
                    _winTier >= 2 ? 0.34f : 0.24f);
            }
            if (gen != _spinGen) yield break;

            // 금화 분수 + 색종이 (단계가 높을수록 오래/많이)
            int waves = _winTier >= 3 ? 4 : _winTier == 2 ? 3 : 1;
            Color[] confetti =
            {
                new Color(1f, 0.35f, 0.35f),
                new Color(0.35f, 0.75f, 1f),
                new Color(0.45f, 0.95f, 0.50f),
                new Color(1f, 0.85f, 0.30f),
                new Color(0.85f, 0.50f, 1f),
            };
            for (int w = 0; w < waves; w++)
            {
                if (gen != _spinGen) yield break;
                MinigameFx.CoinRain(rootRt,
                    _winTier >= 3 ? 56 : _winTier == 2 ? 40 : 26);
                // 아래에서 솟구치는 금화 분수
                MinigameFx.Burst(rootRt,
                    new Vector2(center.x, center.y - 190f),
                    new Color(1f, 0.85f, 0.30f),
                    _winTier >= 2 ? 34 : 16, 460f);
                if (_winTier >= 2)
                {
                    for (int c = 0; c < confetti.Length; c++)
                        MinigameFx.Burst(rootRt,
                            new Vector2(center.x +
                                (c - 2) * 150f, center.y + 210f),
                            confetti[c], 16, 300f);
                    PlaySfx("coin");
                }
                yield return new WaitForSeconds(0.55f);
            }
            if (_winTier >= 3 && gen == _spinGen)
            {
                PlaySfx("cheer");
                MinigameFx.Burst(rootRt, center,
                    new Color(1f, 0.90f, 0.40f), 60, 520f);
            }
        }

        private static Vector2 CellRootPos(int cell)
        {
            return new Vector2(ColX(cell % 3) - 70f, RowY(cell / 3));
        }

        /// <summary>배당 숫자가 0부터 카운트업되며 잔액 표시
        /// 쪽으로 포물선을 그리며 날아갑니다.</summary>
        private IEnumerator CoinPileRoutine(int totalMult,
            int winLines, int gen)
        {
            RectTransform rootRt = GetComponent<RectTransform>();
            int coins = Mathf.Clamp(12 + totalMult * 3 + winLines * 8,
                16, 140);
            var pile = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < coins; i++)
            {
                if (gen != _spinGen) break;
                RectTransform coin = UiFactory.CreatePanel(rootRt,
                    "PileCoin", Color.white);
                coin.GetComponent<Image>().sprite =
                    MinigameFx.CoinSprite();
                coin.GetComponent<Image>().raycastTarget = false;
                float size = UnityEngine.Random.Range(24f, 40f);
                float startX = -70f + UnityEngine.Random.Range(-300f, 300f);
                int row = i / 18;
                float endX = -70f + (i % 18 - 8.5f) * 34f +
                    UnityEngine.Random.Range(-8f, 8f);
                float endY = -318f + row * 17f;
                Place(coin, startX, 300f, size, size);
                pile.Add(coin.gameObject);
                StartCoroutine(CoinFall(coin, startX, endX, endY));
                yield return new WaitForSeconds(0.035f);
            }
            yield return new WaitForSeconds(2.6f);
            foreach (GameObject go in pile)
                if (go != null) Destroy(go);
        }

        private IEnumerator CoinFall(RectTransform coin,
            float startX, float endX, float endY)
        {
            float t = 0f;
            const float duration = 0.85f;
            while (t < duration && coin != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                float y = Mathf.Lerp(300f, endY, p * p);
                if (p > 0.82f) // 착지 바운스
                    y += Mathf.Sin((p - 0.82f) / 0.18f * Mathf.PI) * 16f;
                coin.anchoredPosition = new Vector2(
                    Mathf.Lerp(startX, endX, p), y);
                coin.localRotation = Quaternion.Euler(0, 0,
                    p * 540f);
                yield return null;
            }
            if (coin != null)
            {
                SoundManager.Ensure().PlayImpact("metal1",.25f);
                coin.anchoredPosition = new Vector2(endX, endY);
                coin.localRotation = Quaternion.identity;
            }
        }

        private IEnumerator PayoutCountRoutine(int payout, int gen)
        {
            if (_countText == null) yield break;
            Vector2 from = new Vector2(
                GridCenterX - 70f, GridCenterY + 185f);
            Vector2 to = new Vector2(-70f, -132f);
            float duration = _winTier >= 3 ? 2.2f
                : _winTier == 2 ? 1.7f : 1.1f;
            _countText.gameObject.SetActive(true);
            float t = 0f;
            int lastShown = -1;
            while (t < duration && gen == _spinGen)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duration);
                float eased = 1f - Mathf.Pow(1f - p, 3f);
                int shown = Mathf.RoundToInt(payout * eased);
                if (shown != lastShown)
                {
                    lastShown = shown;
                    _countText.text = "+" + shown;
                    if (p < 0.9f && shown % 10 == 0)
                        PlaySfx("tick");
                }
                // 처음 60%는 제자리 카운트업, 이후 잔액으로 비행
                float fly = Mathf.Clamp01((p - 0.55f) / 0.45f);
                float flyEased = fly * fly * (3f - 2f * fly);
                Vector2 pos = Vector2.Lerp(from, to, flyEased);
                pos.y += Mathf.Sin(flyEased * Mathf.PI) * 90f;
                _countText.rectTransform.anchoredPosition = pos;
                float scale = 1f + 0.35f *
                    Mathf.Sin(Mathf.Clamp01(p * 3f) * Mathf.PI) -
                    0.35f * flyEased;
                _countText.rectTransform.localScale =
                    new Vector3(scale, scale, 1f);
                yield return null;
            }
            if (gen != _spinGen) yield break;
            _countText.text = "+" + payout;
            PlaySfx("coin");
            yield return new WaitForSeconds(0.35f);
            if (gen == _spinGen)
                _countText.gameObject.SetActive(false);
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
            if (!_state.SpendOfficialGold(_executor.id, 10,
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
                    : "fund_source_personal")) +
                " · " + L.F("slot_intel_bonus",
                    _executor != null
                        ? _state.ManualStat(_executor, "intelligence")
                        : 50,
                    _slowmoCharges);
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
                int value = i == 0 ? 5 : i == 1 ? 10 : 30;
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

        private bool _autoShown;
        private void Finish()
        {
            if (!_autoShown && !_applied)
            {
                _autoShown = true;
                AutoProgressView.Show(
                    GetComponent<RectTransform>(),
                    L.Get("cmd_search"), _executor,
                    _executor != null ? _state.ManualStat(
                        _executor, "charm") : 50,
                    L.Get("auto_cap_pass"), "🎰", FinishAuto);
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
                score = GameState.PassFloorForStat(SearchStat());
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
                        : _bestMatch == 2 ? 0.15f : 0f)), SearchStat());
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

        void OnEnable() => SoundManager.Ensure().TableMusic(true);
        void OnDisable()
        {
            if(!SoundManager.Instance)return;
            SoundManager.Instance.Motor(false,0,0);
            SoundManager.Instance.TableMusic(false);
        }

        private void Update()
        {
            if (_spinning && (Input.GetKeyDown(KeyCode.J) ||
                Input.GetKeyDown(KeyCode.Z) ||
                Input.GetKeyDown(KeyCode.F) ||
                Input.GetKeyDown(KeyCode.Space)))
                TrySlowmo();
            // 슬로모션 가장자리 비네트 + 잔상(블러) 강화
            bool slowmo = Time.time < _slowmoUntil;
            if (_slowmoEdges != null)
                foreach (Image edge in _slowmoEdges)
                    if (edge != null)
                    {
                        Color ec = edge.color;
                        ec.a = Mathf.MoveTowards(ec.a,
                            slowmo ? 0.55f : 0f, Time.deltaTime * 3f);
                        edge.color = ec;
                    }
            if (slowmo)
                for (int i = 0; i < 3; i++)
                    if (_blurOverlays[i] != null && !_reelStopped[i])
                        _blurOverlays[i].color = new Color(
                            0.75f, 0.85f, 1f, 0.30f);
            // 네온 테두리 색 순환 (라스베가스 반짝임)
            for (int i = 0; i < _neonStrips.Count; i++)
                if (_neonStrips[i] != null)
                    _neonStrips[i].color = Color.HSVToRGB(
                        (Time.time * 0.35f + i * 0.13f) % 1f,
                        0.75f, 1f);
            bool flashing = Time.time < _winFlashUntil;
            bool celebrating = Time.time < _celebrateUntil &&
                _winTier >= 2;
            Color on = new Color(1f, 0.80f, 0.25f);
            Color onAlt = new Color(1f, 0.35f, 0.30f);
            Color off = new Color(0.45f, 0.32f, 0.18f);
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                if (_spinning || celebrating)
                {
                    // 회전/대박 축하: 전구가 빠르게 쫓아갑니다
                    float chaseSpeed = celebrating ? 34f : 18f;
                    int head = (int)(Time.time * chaseSpeed) %
                        _lights.Length;
                    int dist = (i - head + _lights.Length) %
                        _lights.Length;
                    bool lit = dist < 4;
                    _lights[i].color = lit
                        ? (dist == 0 ? Color.white : on) : off;
                    continue;
                }
                if (flashing && _lastWin)
                {
                    int phase = (int)(Time.time * 14f) % 2;
                    _lights[i].color = (i % 2 == phase)
                        ? (i % 4 < 2 ? on : onAlt) : off;
                    continue;
                }
                // 대기: 전구가 물결치듯 숨 쉬듯 밝아졌다 어두워짐
                float breath = 0.5f + 0.5f * Mathf.Sin(
                    Time.time * 2.4f - i * 0.55f);
                Color baseColor = i % 4 < 2 ? on : onAlt;
                _lights[i].color = Color.Lerp(off, baseColor,
                    0.25f + 0.75f * breath);
            }

            // 캐비닛 흔들림 (릴 정지 충격 / 대박 슬램)
            if (_cabinet != null)
            {
                if (Time.time < _shakeUntil)
                {
                    float k = Mathf.Clamp01(
                        (_shakeUntil - Time.time) /
                        Mathf.Max(_shakeDuration, 0.01f));
                    float amp = _shakeAmp * k;
                    _cabinet.anchoredPosition = _cabinetBase +
                        new Vector2(
                            Mathf.Sin(Time.time * 90f) * amp,
                            Mathf.Cos(Time.time * 110f) * amp * 0.6f);
                }
                else _cabinet.anchoredPosition = _cabinetBase;
            }

            // 대박 빛줄기 회전 + 페이드
            if (_rays != null && _raysImage != null)
            {
                float target = celebrating
                    ? (_winTier >= 3 ? 0.55f : 0.40f) : 0f;
                Color c = _raysImage.color;
                c.a = Mathf.MoveTowards(c.a, target,
                    Time.deltaTime * 1.4f);
                _raysImage.color = c;
                if (c.a > 0.01f)
                    _rays.localRotation = Quaternion.Euler(0, 0,
                        Time.time * (_winTier >= 3 ? 26f : 17f));
            }

            // 배너 슬램인 펀치 (크게 들어와 튕기며 정착)
            if (_banner != null && _banner.gameObject.activeSelf)
            {
                float p = Mathf.Clamp01(
                    (Time.time - _bannerStart) / 0.45f);
                float scale = p < 1f
                    ? 1f + 1.6f * Mathf.Pow(1f - p, 2f) -
                      0.18f * Mathf.Sin(p * Mathf.PI * 2f) * (1f - p)
                    : 1f + 0.03f * Mathf.Sin(Time.time * 6f);
                _banner.localScale =
                    new Vector3(scale, scale, 1f);
                if (!celebrating && Time.time > _celebrateUntil)
                    _banner.gameObject.SetActive(false);
            }

            // 대기 광택 스윕: 심볼 위를 빛이 주기적으로 지나감
            if (_shineSweep != null)
            {
                bool idle = !_spinning && !flashing;
                float cycle = Time.time % 5.2f;
                if (idle && cycle < 1.5f)
                {
                    float p = cycle / 1.5f;
                    float x = Mathf.Lerp(ColX(0) - 130f,
                        ColX(2) + 130f, p);
                    _shineSweep.anchoredPosition =
                        new Vector2(x, GridCenterY);
                    _shineSweep.GetComponent<Image>().color =
                        new Color(1f, 1f, 1f,
                            0.13f * Mathf.Sin(p * Mathf.PI));
                }
                else
                    _shineSweep.GetComponent<Image>().color =
                        new Color(1f, 1f, 1f, 0f);
            }

            // 당첨선 빔 그어지는 애니메이션 + 맥동
            float pulse = 0.65f + 0.35f *
                Mathf.Sin(Time.time * 9f);
            for (int n = 0; n < _winLineIdx.Count; n++)
            {
                int i = _winLineIdx[n];
                float draw = Mathf.Clamp01(
                    (Time.time - _winLineStart - n * 0.18f) / 0.32f);
                float eased = 1f - Mathf.Pow(1f - draw, 3f);
                Vector3 lineScale = i >= 3 && i < 6
                    ? new Vector3(1f, Mathf.Max(0.02f, eased), 1f)
                    : new Vector3(Mathf.Max(0.02f, eased), 1f, 1f);
                Image line = _lineOverlays[i];
                if (line != null)
                {
                    line.rectTransform.localScale = lineScale;
                    Color c = line.color;
                    c.a = pulse;
                    line.color = c;
                }
                Image glow = _lineGlowOverlays[i];
                if (glow != null)
                {
                    // 빔 두께도 맥동
                    Vector3 glowScale = lineScale;
                    float thick = 0.85f + 0.45f * pulse;
                    if (i >= 3 && i < 6) glowScale.x = thick;
                    else glowScale.y = thick;
                    glow.rectTransform.localScale = glowScale;
                    Color c = glow.color;
                    c.a = 0.20f + 0.25f * pulse;
                    glow.color = c;
                }
            }
            foreach (GameObject hl in _cellHighlights)
            {
                if (hl == null || !hl.activeSelf) continue;
                float scale = 1f + 0.05f *
                    Mathf.Sin(Time.time * 9f);
                hl.transform.localScale =
                    new Vector3(scale, scale, 1f);
            }

            // 당첨 심볼 부유 + 맥동
            if (!_spinning && _lastWin)
            {
                for (int cell = 0; cell < 9; cell++)
                {
                    if (!_winCell[cell]) continue;
                    RectTransform icon =
                        _finalIcons[cell % 3, cell / 3];
                    if (icon == null) continue;
                    float phase = Time.time * 7f + cell * 0.9f;
                    float scale = 1.14f + 0.13f *
                        Mathf.Sin(phase);
                    icon.localScale =
                        new Vector3(scale, scale, 1f);
                    icon.anchoredPosition = new Vector2(0,
                        10f + 7f * Mathf.Sin(phase + 0.8f));
                }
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
            SoundManager.Ensure().PlayImpact("handle",.56f);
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
            SoundManager.Ensure().PlayImpact("handle",.56f);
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
            _shakeDuration = 0.18f;
            _shakeUntil = Time.time + _shakeDuration;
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
