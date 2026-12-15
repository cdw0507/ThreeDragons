using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 개간 미니게임 (팜류). 자동개간 구독이 켜져 있으면 이 화면을
    /// 열지 않아도 개간수치가 담당 능력치 비례 자동 상한까지 유지/상승합니다.
    /// 플레이어가 직접 개간을 선택할 때만 이 미니게임이 열리며,
    /// 수동 결과는 자동보다 좋아서 상한 95까지 오르고 수확 보너스가
    /// 붙습니다.
    ///
    /// 진행: 격자 밭 6x4에서 단계별 작업
    ///   1) 땅 고르기 — 비옥한 땅(개간수치 높음)일수록 고를 칸이 적음
    ///   2) 씨앗 뿌리기 — 고른 칸에 씨앗
    ///   3) 잡초 뽑기 — 방치해 개간수치가 낮아진 만큼 잡초가 무성함
    ///   4) 물 주기 — 씨앗 칸에 물
    ///   5) 벼 성장 연출 후 수확
    /// 제한 시간 안에 마칠수록 성과(score)가 높습니다. 비용·도시 명령
    /// 턴·장수 기력은 자동 개간 명령과 같은 규칙으로 소모합니다
    /// (GameState.ApplyFarmResult). 이미지 없이 코드 생성 도형/색상만
    /// 사용합니다.
    /// </summary>
    public class FarmMinigameView : MonoBehaviour
    {
        private enum Stage { Intro, Till, Seed, Weed, Water, Grow, Done }

        private const int Cols = 6;
        private const int Rows = 4;
        private const int CellCount = Cols * Rows;
        private const float TimeLimit = 50f;

        private GameState _state;
        private City _city;
        private CityState _cs;
        private Action<string> _onComplete;
        private Stage _stage = Stage.Intro;
        private readonly System.Random _rng = new System.Random();

        private readonly bool[] _tilled = new bool[CellCount];
        private readonly bool[] _seeded = new bool[CellCount];
        private readonly bool[] _weed = new bool[CellCount];
        private readonly bool[] _watered = new bool[CellCount];
        private readonly Image[] _cellImages = new Image[CellCount];
        private readonly Text[] _cellLabels = new Text[CellCount];
        private readonly Image[] _cellIcons = new Image[CellCount];
        private readonly RectTransform[] _cellRts =
            new RectTransform[CellCount];
        private readonly Vector2[] _cellPos = new Vector2[CellCount];

        private int _tillRequired;
        private int _tillDone;
        private int _seedDone;
        private int _weedTotal;
        private int _weedDone;
        private int _waterRequired;
        private int _waterDone;
        private int _actions;
        private float _timeLeft = TimeLimit;
        private float _growTimer;
        private bool _ripeFxDone;
        private bool _midGrowFxDone;
        private bool _applied;
        private bool _passFloor;
        private string _resultMsg;

        private Text _stageText;
        private Text _timeText;
        private RectTransform _introPanel;
        private Button _quitButton;
        private Button _closeButton;

        public static FarmMinigameView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("FarmMinigame",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            FarmMinigameView view = go.AddComponent<FarmMinigameView>();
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
            DialogueScroll.ShowContext(parent, "farm",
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
                _state.Cities.TryGetValue(_city.id, out _cs);
            int cultivation = _cs != null ? _cs.Cultivation : 55;

            // 비옥한 땅이면 땅 고르기는 덜 해도 됩니다.
            _tillRequired = Mathf.Clamp(
                Mathf.RoundToInt(19f - cultivation * 0.13f), 6, 18);
            // 관리를 안 해 수치가 낮아진 만큼 잡초가 무성합니다.
            _weedTotal = Mathf.Clamp(
                Mathf.RoundToInt((72f - cultivation) * 0.38f), 1, 18);

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Cultivate);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.07f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("farm_title", _city != null ? L.Name(_city) : "",
                    cultivation),
                28, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1000, 38);

            _stageText = UiFactory.CreateText(root, "Stage", "", 20,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_stageText.rectTransform, 0, 278, 1120, 32);

            _timeText = UiFactory.CreateText(root, "Time", "", 17,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_timeText.rectTransform, 0, 244, 800, 26);

            // 격자 밭 6x4
            const float cellW = 176f, cellH = 92f, gap = 10f;
            float totalW = Cols * cellW + (Cols - 1) * gap;
            for (int i = 0; i < CellCount; i++)
            {
                int captured = i;
                int col = i % Cols;
                int row = i / Cols;
                float x = -totalW / 2f + cellW / 2f + col * (cellW + gap);
                float y = 150f - row * (cellH + gap);
                Button cell = UiFactory.CreateButton(root, "Cell_" + i,
                    L.Get("farm_cell_rough"), 17,
                    new Color(0.30f, 0.22f, 0.14f),
                    () => OnCell(captured));
                Place(cell.GetComponent<RectTransform>(), x, y, cellW, cellH);
                _cellImages[i] = cell.GetComponent<Image>();
                _cellPos[i] = new Vector2(x, y);
                _cellRts[i] = cell.GetComponent<RectTransform>();
                // 칸 바닥 그림자+광택으로 흙덩이 입체감
                RealFx.AddShadow(_cellRts[i], 0.92f);
                RealFx.AddGloss(_cellRts[i]);
                // 칸 그림 아이콘 (글자보다 그림이 먼저 보이게)
                RectTransform iconRt = UiFactory.CreatePanel(
                    cell.GetComponent<RectTransform>(), "Icon",
                    new Color(0.55f, 0.42f, 0.28f));
                Image icon = iconRt.GetComponent<Image>();
                icon.sprite = MinigameFx.DiamondSprite();
                icon.raycastTarget = false;
                Place(iconRt, 0, 16, 46, 46);
                _cellIcons[i] = icon;
                _cellLabels[i] =
                    cell.GetComponentInChildren<Text>();
                if (_cellLabels[i] != null)
                    _cellLabels[i].raycastTarget = false;
            }

            _quitButton = UiFactory.CreateButton(root, "Quit",
                L.Get("minigame_pass_auto"), 17, UiFactory.PanelLight, OnQuit);
            Place(_quitButton.GetComponent<RectTransform>(),
                0, -292, 420, 46);
            _quitButton.gameObject.SetActive(false);

            _closeButton = UiFactory.CreateButton(root, "Close",
                L.Get("confirm"), 18, UiFactory.Accent, Close);
            Place(_closeButton.GetComponent<RectTransform>(),
                0, -292, 300, 46);
            _closeButton.gameObject.SetActive(false);

            UiFactory.CreateBackButton(root, OnBack);
            BuildIntro(root);
            RefreshStageText();
        }

        private void BuildIntro(RectTransform root)
        {
            _introPanel = UiFactory.CreatePanel(root, "Intro",
                new Color(0.13f, 0.15f, 0.11f, 0.97f));
            Place(_introPanel, 0, 0, 760, 380);
            Text body = UiFactory.CreateText(_introPanel, "IntroBody",
                L.F("farm_intro",
                    GameState.CommandCost(GameState.CityCommand.Cultivate)),
                19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(body.rectTransform, 0, 70, 680, 190);
            Button start = UiFactory.CreateButton(_introPanel, "Start",
                L.Get("farm_start"), 20, UiFactory.Accent, () =>
                {
                    _introPanel.gameObject.SetActive(false);
                    _stage = Stage.Till;
                    _quitButton.gameObject.SetActive(true);
                    RefreshStageText();
                    Sfx("drum");
                    for (int i = 0; i < CellCount; i++)
                        RealFx.PopIn(_cellRts[i],
                            (i % Cols) * 0.03f + (i / Cols) * 0.05f,
                            0.35f);
                });
            Place(start.GetComponent<RectTransform>(), -255, -110, 240, 54);
            Button pass = UiFactory.CreateButton(_introPanel, "Pass",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                OnQuit);
            Place(pass.GetComponent<RectTransform>(), 0, -110, 240, 54);
            Button back = UiFactory.CreateButton(_introPanel, "Back",
                L.Get("back"), 18, UiFactory.PanelLight, Close);
            Place(back.GetComponent<RectTransform>(), 255, -110, 240, 54);
        }

        private void Update()
        {
            if (_stage == Stage.Till || _stage == Stage.Seed ||
                _stage == Stage.Weed || _stage == Stage.Water)
            {
                _timeLeft -= Time.deltaTime;
                if (_timeLeft <= 0f)
                {
                    _timeLeft = 0f;
                    BeginGrow();
                }
                RefreshTimeText();
            }
            else if (_stage == Stage.Grow)
            {
                _growTimer += Time.deltaTime;
                // 모 -> 벼 성장 연출 (색과 라벨 변화)
                bool ripe = _growTimer >= 1.4f;
                for (int i = 0; i < CellCount; i++)
                {
                    if (!_seeded[i]) continue;
                    _cellImages[i].color = ripe
                        ? new Color(0.85f, 0.68f, 0.22f)
                        : new Color(0.35f, 0.62f, 0.28f);
                    if (_cellLabels[i] != null)
                        _cellLabels[i].text = L.Get(ripe
                            ? "farm_cell_rice" : "farm_cell_sprout");
                }
                if (_growTimer >= 0.7f && !_midGrowFxDone)
                {
                    // 모가 바람에 흔들리는 중간 성장 단계
                    _midGrowFxDone = true;
                    if (_seedDone > 0) Sfx("chime");
                    for (int i = 0; i < CellCount; i++)
                        if (_seeded[i] && _cellIcons[i] != null)
                            RealFx.Wave(
                                _cellIcons[i].rectTransform, 0.6f, 0.9f);
                }
                if (ripe && !_ripeFxDone)
                {
                    _ripeFxDone = true;
                    RectTransform root = GetComponent<RectTransform>();
                    MinigameFx.Flash(root,
                        new Color(1f, 0.85f, 0.35f), 0.3f);
                    MinigameFx.CoinRain(root, 30);
                    MinigameFx.Burst(root, new Vector2(0f, 40f),
                        new Color(1f, 0.88f, 0.4f), 30, 420f);
                    Sfx("whoosh");
                    Sfx("coin");
                    HarvestSweep(root);
                    for (int i = 0; i < CellCount; i++)
                        if (_seeded[i])
                        {
                            SetCell(i,
                                new Color(0.85f, 0.68f, 0.22f),
                                "farm_cell_rice");
                            if (_cellIcons[i] != null)
                                RealFx.PopIn(
                                    _cellIcons[i].rectTransform,
                                    (i % Cols) * 0.04f +
                                    (i / Cols) * 0.03f, 0.4f);
                        }
                }
                if (_growTimer >= 2.4f) Finish();
            }
        }

        private void OnCell(int i)
        {
            Stage acted = _stage;
            switch (_stage)
            {
                case Stage.Till:
                    if (_tilled[i]) return;
                    _tilled[i] = true;
                    _tillDone++;
                    _actions++;
                    SetCell(i, new Color(0.48f, 0.35f, 0.20f),
                        "farm_cell_tilled");
                    if (_tillDone >= _tillRequired)
                        _stage = Stage.Seed;
                    break;
                case Stage.Seed:
                    if (!_tilled[i] || _seeded[i]) return;
                    _seeded[i] = true;
                    _seedDone++;
                    _actions++;
                    SetCell(i, new Color(0.40f, 0.42f, 0.22f),
                        "farm_cell_seeded");
                    if (_seedDone >= _tillDone)
                    {
                        SpawnWeeds();
                        _stage = Stage.Weed;
                    }
                    break;
                case Stage.Weed:
                    if (!_weed[i]) return;
                    _weed[i] = false;
                    _weedDone++;
                    _actions++;
                    SetCell(i, _seeded[i]
                        ? new Color(0.40f, 0.42f, 0.22f)
                        : new Color(0.48f, 0.35f, 0.20f),
                        _seeded[i] ? "farm_cell_seeded"
                            : "farm_cell_tilled");
                    if (_weedDone >= _weedTotal)
                    {
                        _waterRequired = Math.Max(1,
                            (int)Math.Ceiling(_seedDone * 0.75f));
                        _stage = Stage.Water;
                    }
                    break;
                case Stage.Water:
                    if (!_seeded[i] || _watered[i]) return;
                    _watered[i] = true;
                    _waterDone++;
                    _actions++;
                    SetCell(i, new Color(0.22f, 0.42f, 0.45f),
                        "farm_cell_watered");
                    if (_waterDone >= _waterRequired)
                        BeginGrow();
                    break;
                default:
                    return;
            }
            // 작업 연출: 흙 뒤집기·씨앗/물방울 포물선·잡초 던지기
            RectTransform root = GetComponent<RectTransform>();
            RectTransform iconRt = _cellIcons[i] != null
                ? _cellIcons[i].rectTransform : null;
            switch (acted)
            {
                case Stage.Till:
                    // 흙덩이가 세로로 뒤집히며 가라앉습니다
                    FlipIconY(iconRt);
                    RealFx.Squash(_cellRts[i], 0.16f, 0.3f);
                    MinigameFx.Splash(root, _cellPos[i],
                        new Color(0.65f, 0.5f, 0.32f), false);
                    Sfx("thud");
                    break;
                case Stage.Seed:
                    // 씨앗이 손에서 포물선으로 날아가 박힙니다
                    for (int sd = 0; sd < 3; sd++)
                    {
                        Vector2 to = _cellPos[i] + new Vector2(
                            (sd - 1) * 34f, (sd % 2) * 14f - 6f);
                        bool last = sd == 2;
                        RealFx.ArcFlight(root, RealFx.SphereSprite(),
                            new Color(0.88f, 0.72f, 0.38f),
                            new Vector2(0f, -275f), to, 17f, 170f,
                            0.42f + sd * 0.07f, () =>
                            {
                                if (!last) return;
                                if (iconRt != null)
                                    RealFx.PopIn(iconRt, 0f, 0.3f);
                                Sfx("chime");
                            }, 240f);
                    }
                    MinigameFx.Splash(root, _cellPos[i],
                        new Color(0.75f, 0.6f, 0.35f), false);
                    Sfx("whoosh");
                    break;
                case Stage.Weed:
                    // 잡초를 뽑아 밭 밖으로 던집니다
                    RealFx.Shake(_cellRts[i], 5f, 0.25f);
                    RealFx.ZoomPulse(_cellRts[i], 1.06f, 0.28f);
                    RealFx.ArcFlight(root, MinigameFx.LeafSprite(),
                        new Color(0.4f, 0.9f, 0.35f), _cellPos[i],
                        new Vector2(
                            _cellPos[i].x >= 0f ? 560f : -560f, -260f),
                        40f, 190f, 0.55f, null, 540f);
                    MinigameFx.Splash(root, _cellPos[i],
                        new Color(0.45f, 0.9f, 0.4f), true);
                    Sfx("whoosh");
                    break;
                case Stage.Water:
                    // 물방울이 위에서 포물선으로 떨어져 튑니다
                    for (int d = 0; d < 3; d++)
                    {
                        Vector2 to = _cellPos[i] + new Vector2(
                            (d - 1) * 40f, 8f - (d % 2) * 16f);
                        bool first = d == 0;
                        RealFx.ArcFlight(root, RealFx.SphereSprite(),
                            new Color(0.45f, 0.8f, 1f),
                            _cellPos[i] + new Vector2(
                                -150f + d * 30f, 230f),
                            to, 20f, 70f, 0.38f + d * 0.08f, () =>
                            {
                                MinigameFx.Splash(root, to,
                                    new Color(0.45f, 0.8f, 1f), false);
                                if (first) Sfx("splash");
                            }, 0f);
                    }
                    MinigameFx.RingPulse(root, _cellPos[i],
                        new Color(0.5f, 0.85f, 1f), 130f);
                    break;
                default:
                    break;
            }
            RefreshStageText();
            RefreshTimeText();
        }

        private void SpawnWeeds()
        {
            // 잡초는 씨앗 뿌린 칸을 중심으로 무성하게 깔립니다.
            List<int> seededCells = new List<int>();
            List<int> otherCells = new List<int>();
            for (int i = 0; i < CellCount; i++)
                (_seeded[i] ? seededCells : otherCells).Add(i);
            Shuffle(seededCells);
            Shuffle(otherCells);
            seededCells.AddRange(otherCells);
            int count = Math.Min(_weedTotal, seededCells.Count);
            _weedTotal = count;
            for (int k = 0; k < count; k++)
            {
                int i = seededCells[k];
                _weed[i] = true;
                SetCell(i, new Color(0.16f, 0.38f, 0.14f),
                    "farm_cell_weed");
                if (_cellIcons[i] != null)
                    RealFx.PopIn(_cellIcons[i].rectTransform,
                        k * 0.04f, 0.35f);
            }
        }

        private void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                int tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private float Score()
        {
            float till = _tillRequired > 0
                ? (float)_tillDone / _tillRequired : 1f;
            float seed = _tillDone > 0
                ? (float)_seedDone / _tillDone : 0f;
            float weed = _weedTotal > 0
                ? (float)_weedDone / _weedTotal
                : (_stage >= Stage.Water ? 1f : 0f);
            float water = _waterRequired > 0
                ? (float)_waterDone / _waterRequired : 0f;
            float baseScore = (till + seed + weed + water) / 4f;
            bool complete = _waterRequired > 0 &&
                            _waterDone >= _waterRequired;
            float score = complete
                ? baseScore * 0.92f + (_timeLeft / TimeLimit) * 0.08f
                : baseScore * 0.9f;
            score = Mathf.Clamp01(score);
            if (!_passFloor) return score;
            Officer ex = _state != null && _city != null
                ? DialogueLines.Executor(_state, _city, "politics") : null;
            return GameState.PassScore(score, ex != null
                ? _state.EffectiveStat(ex, "politics") : 50);
        }

        private void BeginGrow()
        {
            if (_stage == Stage.Grow || _stage == Stage.Done) return;
            _stage = Stage.Grow;
            _growTimer = 0f;
            _midGrowFxDone = false;
            _quitButton.gameObject.SetActive(false);
            RefreshStageText();
            // 모가 칸마다 시차를 두고 솟아오릅니다
            for (int i = 0; i < CellCount; i++)
            {
                if (!_seeded[i]) continue;
                SetCell(i, new Color(0.35f, 0.62f, 0.28f),
                    "farm_cell_sprout");
                if (_cellIcons[i] != null)
                    RealFx.PopIn(_cellIcons[i].rectTransform,
                        (i % Cols) * 0.04f + (i / Cols) * 0.05f, 0.4f);
            }
            if (_seedDone > 0) Sfx("chime");
        }

        /// <summary>뒤로: 시작 전이면 취소, 진행 중이면 패스와 같은 정산.</summary>
        private void OnBack()
        {
            if (_applied || _actions == 0) { Close(); return; }
            OnQuit();
        }

        private bool _autoShown;
        private void OnQuit()
        {
            if (_autoShown || _applied) { OnQuitAuto(); return; }
            _autoShown = true;
            Officer ex = _state != null && _city != null
                ? DialogueLines.Executor(_state, _city, "politics")
                : null;
            AutoProgressView.Show(
                GetComponent<RectTransform>(),
                L.Get("cmd_cultivate_auto"), ex,
                ex != null ? _state.EffectiveStat(ex, "politics")
                           : 50,
                L.Get("auto_cap_pass"), "🌾", OnQuitAuto);
        }

        private void OnQuitAuto()
        {
            // 패스 원칙: 시작 전이면 자동 개간 명령으로, 도중이면
            // 자동 성과 수준 하한으로 즉시 넘깁니다.
            if (_actions == 0)
            {
                if (_applied) return;
                _applied = true;
                _stage = Stage.Done;
                _introPanel.gameObject.SetActive(false);
                _resultMsg = _state != null && _city != null
                    ? _state.PassMinigame(_state.PlayerFactionId,
                        _city.id, GameState.CityCommand.Cultivate, _rng)
                    : null;
                _stageText.text = _resultMsg ?? "";
                _closeButton.gameObject.SetActive(true);
                return;
            }
            _passFloor = true;
            BeginGrow();
        }

        private void Finish()
        {
            if (_applied) return;
            _applied = true;
            _stage = Stage.Done;
            int before = _cs != null ? _cs.Cultivation : 0;
            _resultMsg = _state != null && _city != null
                ? _state.ApplyFarmResult(_state.PlayerFactionId,
                    _city.id, Score(), _rng)
                : null;
            int after = _cs != null ? _cs.Cultivation : before;
            // 수확 보너스는 로그 문장에서 다시 읽지 않고 자금 변화로 표시
            _stageText.text = (_resultMsg ?? L.F("farm_stage_harvest",
                before, after, 0)) + " · " + L.F("grade_label",
                L.Get(GameState.GradeKey(
                    GameState.GradeOf(Score()))));
            _closeButton.gameObject.SetActive(true);
        }

        private void Close()
        {
            string msg = _resultMsg;
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onComplete != null) _onComplete(msg);
        }

        private void SetCell(int i, Color color, string labelKey)
        {
            if (_cellImages[i] != null) _cellImages[i].color = color;
            if (_cellLabels[i] != null)
                _cellLabels[i].text = L.Get(labelKey);
            if (_cellIcons[i] != null)
            {
                // 단계별 그림: 흙덩이/씨앗/잡초 잎/물방울/벼
                switch (labelKey)
                {
                    case "farm_cell_seeded":
                        _cellIcons[i].sprite = MinigameFx.StarSprite();
                        _cellIcons[i].color =
                            new Color(0.95f, 0.85f, 0.45f);
                        break;
                    case "farm_cell_weed":
                        _cellIcons[i].sprite = MinigameFx.LeafSprite();
                        _cellIcons[i].color =
                            new Color(0.35f, 0.85f, 0.3f);
                        break;
                    case "farm_cell_watered":
                        _cellIcons[i].sprite = MinigameFx.GlowSprite();
                        _cellIcons[i].color =
                            new Color(0.45f, 0.85f, 1f);
                        break;
                    case "farm_cell_rice":
                        _cellIcons[i].sprite = MinigameFx.CoinSprite();
                        _cellIcons[i].color = Color.white;
                        break;
                    case "farm_cell_sprout":
                        _cellIcons[i].sprite = MinigameFx.LeafSprite();
                        _cellIcons[i].color =
                            new Color(0.55f, 1f, 0.45f);
                        break;
                    default:
                        _cellIcons[i].sprite =
                            MinigameFx.DiamondSprite();
                        _cellIcons[i].color =
                            new Color(0.6f, 0.47f, 0.32f);
                        break;
                }
            }
        }

        private void RefreshStageText()
        {
            if (_stageText == null) return;
            switch (_stage)
            {
                case Stage.Till:
                    _stageText.text = L.F("farm_stage_till",
                        _tillRequired, _tillDone);
                    break;
                case Stage.Seed:
                    _stageText.text = L.F("farm_stage_seed",
                        _tillDone, _seedDone);
                    break;
                case Stage.Weed:
                    _stageText.text = L.F("farm_stage_weed",
                        _weedTotal, _weedDone);
                    break;
                case Stage.Water:
                    _stageText.text = L.F("farm_stage_water",
                        _waterRequired, _waterDone);
                    break;
                case Stage.Grow:
                    _stageText.text = L.Get("farm_stage_grow");
                    break;
                default:
                    _stageText.text = "";
                    break;
            }
        }

        private void RefreshTimeText()
        {
            if (_timeText == null) return;
            _timeText.text = L.F("farm_time",
                Mathf.CeilToInt(_timeLeft), _actions);
        }

        /// <summary>낫이 격자를 쓸고 지나가며 곡식이 자루로 날아갑니다.</summary>
        private void HarvestSweep(RectTransform root)
        {
            for (int row = 0; row < Rows; row++)
            {
                float y = 150f - row * 102f;
                for (int k = 0; k < 3; k++)
                {
                    float x = -380f + k * 380f;
                    Delayed(root, row * 0.09f + k * 0.07f, () =>
                        RealFx.SlashArc(root, new Vector2(x, y), -18f,
                            new Color(1f, 0.92f, 0.55f, 0.9f), 430f));
                }
            }
            int flown = 0;
            for (int i = 0; i < CellCount && flown < 12; i++)
            {
                if (!_seeded[i]) continue;
                flown++;
                Vector2 from = _cellPos[i];
                Delayed(root, 0.15f + flown * 0.05f, () =>
                    RealFx.ArcFlight(root, MinigameFx.CoinSprite(),
                        Color.white, from, new Vector2(0f, -275f),
                        30f, 150f, 0.55f, null, 360f));
            }
        }

        /// <summary>흙덩이 세로 뒤집기 (scaleY 플립).</summary>
        private static void FlipIconY(RectTransform rt)
        {
            if (rt == null) return;
            Vector3 b = rt.localScale;
            RealFx.Tween(rt, 0.34f, 0f, k =>
            {
                if (rt == null) return false;
                float sy = Mathf.Cos(k * Mathf.PI * 2f);
                float mag = Mathf.Max(0.06f, Mathf.Abs(sy));
                rt.localScale = new Vector3(
                    b.x * (1f + 0.12f * Mathf.Sin(k * Mathf.PI)),
                    b.y * mag * (sy < 0f ? -1f : 1f), b.z);
                if (k >= 1f) rt.localScale = b;
                return true;
            });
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
