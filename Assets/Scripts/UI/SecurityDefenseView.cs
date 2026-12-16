using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 치안 타워디펜스 미니게임. 자동 치안 구독 상한은 담당 능력 비례
    /// 유지하고, 플레이어가 직접 치안을 선택할 때만 이 화면이 열립니다.
    ///
    /// 맵은 도시 중요도(성 크기/인구)에 따라 커지고, 지형 태그
    /// (강/호수/해안=물길, 산/고원=산지, 평야=개활지 등)에 따라
    /// 모양이 달라집니다. 도적은 왼쪽에서 랜덤 경로(길)를 따라
    /// 오른쪽 성문으로 몰려옵니다. 병사 주둔지/화살탑/감시탑을
    /// 배치해 막으며, 감시탑은 인접 방어건물의 사거리와 화력을
    /// 올려줍니다(탐지 보너스). 피해 없이 막을수록 치안이 크게
    /// 오르고 성과가 공적으로 쌓여 진급으로 이어집니다.
    ///
    /// 능력치가 부족해도 장수 개인돈으로 배치 포인트를 사거나 전체
    /// 강화를 사서 성과를 좋게 할 수 있습니다. 비용·명령 턴·기력은
    /// 민심 명령과 같은 규칙(GameState.ApplySecurityDefenseResult).
    /// 이미지 없이 코드 생성 도형/색상만 사용합니다.
    /// </summary>
    public class SecurityDefenseView : MonoBehaviour
    {
        private enum Phase { Intro, Place, Fight, Done }
        private enum TowerKind { Soldier, Arrow, Watch }

        private class Tower
        {
            public TowerKind Kind;
            public int Cell;
            public float Cooldown;
        }

        private class Bandit
        {
            public float Hp;
            public float MaxHp;
            public float PathPos; // 경로 진행도 (칸 단위)
            public float Speed;
            public RectTransform Root;
            public RectTransform Shadow;
            public Image Img;
            public Text Label;
            public float WalkPhase;
            public bool Dead;
            public bool Reached;
        }

        private GameState _state;
        private City _city;
        private CityState _cs;
        private Officer _executor;
        private Action<string> _onComplete;
        private Phase _phase = Phase.Intro;
        private readonly System.Random _rng = new System.Random();

        private int _cols;
        private int _rows;
        private float _cellSize;
        private Vector2 _origin; // 격자 왼쪽 아래 중심 기준
        private readonly List<int> _path = new List<int>(); // 셀 인덱스 순서
        private readonly HashSet<int> _pathSet = new HashSet<int>();
        private readonly HashSet<int> _blocked = new HashSet<int>();
        private int _gateCell;
        private Image[] _cellImages;
        private Text[] _cellLabels;
        private readonly Dictionary<int, Tower> _towers =
            new Dictionary<int, Tower>();
        private readonly List<Bandit> _bandits = new List<Bandit>();

        private TowerKind _selectedKind = TowerKind.Soldier;
        private int _points;
        private int _personalSpent; // 출처 무관 사용 총액
        private bool _useTreasury; // 군주면 국가 자금 기본
        private Button _fundButton;
        private float _upgradeFactor = 1f;
        private float _mightFactor = 1f; // 담당 장수 무력 화력 보정
        private int _waveTotal;
        private int _waveSpawned;
        private int _banditTotal;
        private int _banditSpawned;
        private int _kills;
        private float _gateHp = 100f;
        private float _spawnTimer;
        private float _whooshTimer;
        private float _speedScale = 1f;
        private bool _applied;
        private bool _passFloor;
        private string _resultMsg;

        private Text _statusText;
        private Text _pointsText;
        private RectTransform _introPanel;
        private Button _startButton;
        private Button _quitButton;
        private Button _closeButton;
        private readonly List<Button> _placeButtons = new List<Button>();

        public static SecurityDefenseView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("SecurityDefense",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SecurityDefenseView view =
                go.AddComponent<SecurityDefenseView>();
            Officer dialogueSpeaker =
                DialogueLines.Executor(state, city, "might");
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
            DialogueScroll.ShowContext(parent, "security",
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
                    _state.PlayerFactionId, GameState.CityCommand.Pacify);
                _useTreasury = _state.CanUseTreasuryForOfficial;
            }
            int importance = _city != null ? _city.importance : 3;
            // 성 크기(인구/중요도)에 맞는 맵 크기
            _cols = importance <= 2 ? 8 : importance == 3 ? 9
                : importance == 4 ? 10 : 11;
            _rows = importance <= 2 ? 5 : importance <= 4 ? 6 : 7;
            _cellSize = Math.Min(1080f / _cols, 430f / _rows);
            // 배치 포인트: 매력 + 무력 보너스 (무력 높은 장수가 유리)
            _points = 6 + importance * 2 +
                (_executor != null && _executor.stats != null
                    ? _executor.stats.charm / 25 +
                      _state.ManualStat(_executor, "might") / 20 : 0) +
                // 집행 장수 사병은 치안 방어 배치에 보태집니다.
                (_executor != null
                    ? Math.Min(4, OfficerLife.PrivateTroopsOf(
                        _state, _executor.id) / 300) : 0);
            _mightFactor = _executor != null
                ? 1f + Math.Max(0,
                    _state.ManualStat(_executor, "might") - 50) / 200f
                : 1f;
            _waveTotal = 3 + importance / 2;
            _banditTotal = _waveTotal * (5 + importance);

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Security);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.10f, 0.08f, 0.98f);

            // 도시 쿼터뷰 템플릿을 배경으로 (격자 뒤 도시 전경)
            if (_city != null)
            {
                CityQuarterLayout quarter = CityQuarterView.Generate(
                    _city, _cs, false);
                RectTransform quarterRoot = CityQuarterView.Render(
                    root, quarter,
                    new CityQuarterView.RenderOptions
                    {
                        Night = true, ShowLabels = false,
                        Month = _state != null ? _state.Month : 0,
                    });
                quarterRoot.anchoredPosition = new Vector2(0, -30);
                quarterRoot.localScale = new Vector3(0.96f, 0.96f, 1f);
            }

            Text title = UiFactory.CreateText(root, "Title",
                L.F("td_title", _city != null ? L.Name(_city) : "",
                    _cs != null ? _cs.Security : 0),
                28, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1000, 38);

            _statusText = UiFactory.CreateText(root, "Status",
                L.Get("td_place_hint"), 18, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_statusText.rectTransform, 0, 282, 1140, 30);

            _pointsText = UiFactory.CreateText(root, "Points", "", 17,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_pointsText.rectTransform, 0, 250, 1000, 26);

            BuildMap(root);
            BuildControls(root);
            UiFactory.CreateBackButton(root, OnBack);
            BuildIntro(root);
            RefreshPoints();
        }

        private void BuildMap(RectTransform root)
        {
            GeneratePathAndTerrain();
            _cellImages = new Image[_cols * _rows];
            _cellLabels = new Text[_cols * _rows];
            float totalW = _cols * _cellSize;
            float totalH = _rows * _cellSize;
            _origin = new Vector2(-totalW / 2f, -totalH / 2f + 10f);
            for (int row = 0; row < _rows; row++)
            for (int col = 0; col < _cols; col++)
            {
                int cell = row * _cols + col;
                int captured = cell;
                bool isPath = _pathSet.Contains(cell);
                bool isGate = cell == _gateCell;
                bool blocked = _blocked.Contains(cell);
                Color color = isGate
                    ? new Color(0.55f, 0.42f, 0.20f)
                    : isPath ? new Color(0.52f, 0.44f, 0.30f)
                    : blocked ? BlockedColor(cell)
                    : new Color(0.24f, 0.34f, 0.20f);
                string label = isGate ? L.Get("td_cell_gate")
                    : isPath ? L.Get("td_cell_road")
                    : blocked ? BlockedLabel(cell) : "";
                Button b = UiFactory.CreateButton(root, "Cell_" + cell,
                    label, 14, color, () => OnCell(captured));
                Vector2 pos = CellCenter(cell);
                Place(b.GetComponent<RectTransform>(), pos.x, pos.y,
                    _cellSize - 4f, _cellSize - 4f);
                _cellImages[cell] = b.GetComponent<Image>();
                _cellLabels[cell] = b.GetComponentInChildren<Text>();
                if (_cellLabels[cell] != null)
                    _cellLabels[cell].raycastTarget = false;
            }
        }

        private readonly HashSet<int> _waterCells = new HashSet<int>();

        private Color BlockedColor(int cell)
        {
            return _waterCells.Contains(cell)
                ? new Color(0.16f, 0.34f, 0.48f)
                : new Color(0.38f, 0.36f, 0.34f);
        }

        private string BlockedLabel(int cell)
        {
            return L.Get(_waterCells.Contains(cell)
                ? "td_cell_river" : "td_cell_mountain");
        }

        /// <summary>지형 태그에 맞는 맵 모양과 도적 경로 생성.</summary>
        private void GeneratePathAndTerrain()
        {
            List<string> terrain = _city != null && _city.terrain != null
                ? _city.terrain : new List<string>();
            bool hasWater = terrain.Contains("river") ||
                terrain.Contains("lake") || terrain.Contains("coast");
            bool hasMountain = terrain.Contains("mountain") ||
                terrain.Contains("mountain_foot") ||
                terrain.Contains("pass") || terrain.Contains("plateau");
            bool open = terrain.Contains("plain") ||
                terrain.Contains("steppe") || terrain.Contains("desert");

            int gateRow = _rows / 2;
            _gateCell = gateRow * _cols + (_cols - 1);
            // 왼쪽에서 성문까지 랜덤 워크 경로 (항상 오른쪽으로 진행)
            int row = _rng.Next(_rows);
            for (int col = 0; col < _cols; col++)
            {
                int cell = row * _cols + col;
                _path.Add(cell);
                _pathSet.Add(cell);
                if (col == _cols - 1) break;
                int target = col >= _cols - 3 ? gateRow : row;
                int step = _rng.Next(3) - 1;
                if (target > row && _rng.Next(2) == 0) step = 1;
                if (target < row && _rng.Next(2) == 0) step = -1;
                int nextRow = Mathf.Clamp(row + step, 0, _rows - 1);
                // 세로 이동 칸도 경로에 포함해 끊기지 않게
                while (row != nextRow)
                {
                    row += nextRow > row ? 1 : -1;
                    int vcell = row * _cols + col;
                    if (!_pathSet.Contains(vcell))
                    {
                        _path.Add(vcell);
                        _pathSet.Add(vcell);
                    }
                }
            }
            if (!_pathSet.Contains(_gateCell))
            {
                _path.Add(_gateCell);
                _pathSet.Add(_gateCell);
            }

            // 물길: 세로 강 한 줄 (경로와 겹치는 칸은 다리라 길로 유지)
            if (hasWater)
            {
                int riverCol = _cols / 2;
                for (int r = 0; r < _rows; r++)
                {
                    int cell = r * _cols + riverCol;
                    if (_pathSet.Contains(cell)) continue;
                    _blocked.Add(cell);
                    _waterCells.Add(cell);
                }
            }
            // 산지: 무작위 산 덩어리 (배치 불가, 도적 경로와 겹치지 않음)
            int mountains = hasMountain ? _cols : open ? 2 : _cols / 2;
            for (int i = 0; i < mountains * 3 && mountains > 0; i++)
            {
                int cell = _rng.Next(_cols * _rows);
                if (_pathSet.Contains(cell) || _blocked.Contains(cell) ||
                    cell == _gateCell) continue;
                _blocked.Add(cell);
                mountains--;
            }
        }

        private Vector2 CellCenter(int cell)
        {
            int col = cell % _cols;
            int row = cell / _cols;
            return new Vector2(
                _origin.x + (col + 0.5f) * _cellSize,
                _origin.y + (row + 0.5f) * _cellSize);
        }

        private void BuildControls(RectTransform root)
        {
            string[] keys = { "td_tower_soldier", "td_tower_arrow",
                              "td_tower_watch" };
            TowerKind[] kinds = { TowerKind.Soldier, TowerKind.Arrow,
                                  TowerKind.Watch };
            for (int i = 0; i < kinds.Length; i++)
            {
                TowerKind captured = kinds[i];
                Button b = UiFactory.CreateButton(root, "Tower_" + i,
                    L.Get(keys[i]), 16, UiFactory.PanelLight, () =>
                    {
                        _selectedKind = captured;
                        RefreshPlaceButtons();
                    });
                Place(b.GetComponent<RectTransform>(),
                    -430f + i * 215f, -262f, 205f, 44f);
                _placeButtons.Add(b);
            }
            Button buyPoint = UiFactory.CreateButton(root, "BuyPoint",
                L.Get("td_buy_point"), 15,
                new Color(0.45f, 0.36f, 0.16f), () =>
                {
                    if (_phase != Phase.Place || _executor == null) return;
                    if (_state.SpendOfficialGold(_executor.id, 30,
                        _useTreasury))
                    {
                        _personalSpent += 30;
                        _points++;
                        RefreshPoints();
                    }
                });
            Place(buyPoint.GetComponent<RectTransform>(),
                250f, -262f, 250f, 44f);
            _placeButtons.Add(buyPoint);
            Button buyUpgrade = UiFactory.CreateButton(root, "BuyUpgrade",
                L.Get("td_buy_upgrade"), 15,
                new Color(0.45f, 0.36f, 0.16f), () =>
                {
                    if (_phase != Phase.Place || _executor == null) return;
                    if (_state.SpendOfficialGold(_executor.id, 50,
                        _useTreasury))
                    {
                        _personalSpent += 50;
                        _upgradeFactor *= 1.25f;
                        RefreshPoints();
                    }
                });
            Place(buyUpgrade.GetComponent<RectTransform>(),
                510f, -262f, 250f, 44f);
            _placeButtons.Add(buyUpgrade);

            _fundButton = UiFactory.CreateButton(root, "FundSource",
                "", 14, UiFactory.PanelLight, () =>
                {
                    if (!_state.CanUseTreasuryForOfficial ||
                        _phase != Phase.Place) return;
                    _useTreasury = !_useTreasury;
                    RefreshPoints();
                });
            Place(_fundButton.GetComponent<RectTransform>(),
                -510f, -318f, 220f, 46f);
            _startButton = UiFactory.CreateButton(root, "StartWave",
                L.Get("td_start_wave"), 18, UiFactory.Accent, () =>
                {
                    if (_phase != Phase.Place) return;
                    _phase = Phase.Fight;
                    _startButton.gameObject.SetActive(false);
                    foreach (Button b in _placeButtons)
                        b.gameObject.SetActive(false);
                    if (_fundButton != null)
                        _fundButton.gameObject.SetActive(false);
                    _quitButton.gameObject.SetActive(true);
                });
            Place(_startButton.GetComponent<RectTransform>(),
                -160f, -318f, 300f, 46f);
            Button speed = UiFactory.CreateButton(root, "Speed",
                L.Get("bs_speed") + " x1", 16, UiFactory.PanelLight, () =>
                {
                    _speedScale = _speedScale >= 3f ? 1f : _speedScale + 1f;
                });
            Place(speed.GetComponent<RectTransform>(), 60f, -318f, 130f, 46f);
            _quitButton = UiFactory.CreateButton(root, "Quit",
                L.Get("minigame_pass_auto"), 16, UiFactory.PanelLight, OnQuit);
            Place(_quitButton.GetComponent<RectTransform>(),
                300f, -318f, 300f, 46f);
            _quitButton.gameObject.SetActive(true);
            _closeButton = UiFactory.CreateButton(root, "Close",
                L.Get("confirm"), 18, UiFactory.Accent, Close);
            Place(_closeButton.GetComponent<RectTransform>(),
                0f, -318f, 300f, 46f);
            _closeButton.gameObject.SetActive(false);
            RefreshPlaceButtons();
        }

        private void BuildIntro(RectTransform root)
        {
            _introPanel = UiFactory.CreatePanel(root, "Intro",
                new Color(0.12f, 0.13f, 0.10f, 0.97f));
            Place(_introPanel, 0, 0, 780, 400);
            Text body = UiFactory.CreateText(_introPanel, "IntroBody",
                L.F("td_intro",
                    GameState.CommandCost(GameState.CityCommand.Pacify)),
                19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(body.rectTransform, 0, 80, 700, 210);
            Button start = UiFactory.CreateButton(_introPanel, "Start",
                L.Get("farm_start"), 20, UiFactory.Accent, () =>
                {
                    _introPanel.gameObject.SetActive(false);
                    _phase = Phase.Place;
                });
            Place(start.GetComponent<RectTransform>(), -255, -120, 240, 54);
            Button pass = UiFactory.CreateButton(_introPanel, "Pass",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                OnQuit);
            Place(pass.GetComponent<RectTransform>(), 0, -120, 240, 54);
            Button back = UiFactory.CreateButton(_introPanel, "Back",
                L.Get("back"), 18, UiFactory.PanelLight, Close);
            Place(back.GetComponent<RectTransform>(), 255, -120, 240, 54);
        }

        private static int TowerCost(TowerKind kind)
        {
            return kind == TowerKind.Arrow ? 3 : 2;
        }

        private void OnCell(int cell)
        {
            if (_phase != Phase.Place) return;
            if (_pathSet.Contains(cell) || _blocked.Contains(cell) ||
                cell == _gateCell || _towers.ContainsKey(cell)) return;
            int cost = TowerCost(_selectedKind);
            if (_points < cost) return;
            _points -= cost;
            _towers[cell] = new Tower { Kind = _selectedKind, Cell = cell };
            Color color = _selectedKind == TowerKind.Soldier
                ? new Color(0.30f, 0.42f, 0.55f)
                : _selectedKind == TowerKind.Arrow
                    ? new Color(0.55f, 0.34f, 0.22f)
                    : new Color(0.45f, 0.40f, 0.55f);
            string key = _selectedKind == TowerKind.Soldier
                ? "td_cell_soldier"
                : _selectedKind == TowerKind.Arrow
                    ? "td_cell_arrow" : "td_cell_watch";
            _cellImages[cell].color = color;
            // 건물 팝인 + 광택으로 세워지는 무게감
            RectTransform cellRt = _cellImages[cell].rectTransform;
            RealFx.PopIn(cellRt, 0f, 0.34f);
            RealFx.AddGloss(cellRt);
            SoundManager.Ensure().PlaySfx("clunk");
            MinigameFx.RingPulse(GetComponent<RectTransform>(),
                CellCenter(cell), new Color(1f, 0.88f, 0.45f),
                _cellSize * 2.2f);
            MinigameFx.Burst(GetComponent<RectTransform>(),
                CellCenter(cell), new Color(0.85f, 0.8f, 0.6f),
                12, 180f);
            if (_cellLabels[cell] != null)
                _cellLabels[cell].text = L.Get(key);
            RefreshPoints();
        }

        private void Update()
        {
            if (_phase != Phase.Fight) return;
            float dt = Time.deltaTime * _speedScale;
            SpawnBandits(dt);
            MoveBandits(dt);
            TowersFire(dt);
            RefreshStatus();
            if (_banditSpawned >= _banditTotal &&
                _bandits.TrueForAll(b => b.Dead || b.Reached))
                Finish();
            else if (_gateHp <= 0f)
                Finish();
        }

        private void SpawnBandits(float dt)
        {
            if (_banditSpawned >= _banditTotal) return;
            _spawnTimer -= dt;
            if (_spawnTimer > 0f) return;
            _spawnTimer = 0.9f;
            int perWave = Math.Max(1, _banditTotal / _waveTotal);
            _waveSpawned = Math.Min(_waveTotal,
                _banditSpawned / perWave + 1);
            float hp = 30f + _waveSpawned * 14f +
                (_city != null ? _city.importance * 4f : 0f);
            RectTransform root = GetComponent<RectTransform>();
            RectTransform rt = UiFactory.CreatePanel(root, "Bandit",
                new Color(0.85f, 0.30f, 0.22f));
            Image banditImg = rt.GetComponent<Image>();
            if (banditImg != null)
            {
                banditImg.sprite = MinigameFx.DiamondSprite();
                banditImg.raycastTarget = false;
            }
            Text label = UiFactory.CreateText(rt, "Label",
                L.Get("td_cell_bandit"), 13, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            UiFactory.Stretch(label.rectTransform);
            label.raycastTarget = false;
            Bandit b = new Bandit
            {
                Hp = hp, MaxHp = hp, PathPos = 0f,
                Speed = 0.55f + _waveSpawned * 0.05f, Root = rt,
                Img = banditImg, Label = label,
                WalkPhase = _rng.Next(628) / 100f,
            };
            _bandits.Add(b);
            _banditSpawned++;
            PlaceBandit(b);
            b.Shadow = RealFx.AddShadow(rt, 0.95f);
            RealFx.PopIn(rt, 0f, 0.24f);
        }

        private Vector2 PathPoint(float pathPos)
        {
            if (_path.Count == 0) return Vector2.zero;
            int idx = Mathf.Clamp(Mathf.FloorToInt(pathPos),
                0, _path.Count - 1);
            int next = Math.Min(idx + 1, _path.Count - 1);
            float frac = pathPos - idx;
            return Vector2.Lerp(CellCenter(_path[idx]),
                CellCenter(_path[next]), frac);
        }

        private void PlaceBandit(Bandit b)
        {
            Vector2 pos = PathPoint(b.PathPos);
            // 걷기 보브+기울기: 시간 기반 sin이라 트윈 스팸 없음
            float ph = Time.time * 7.5f + b.WalkPhase;
            float bob = Mathf.Abs(Mathf.Sin(ph)) * _cellSize * 0.07f;
            Place(b.Root, pos.x, pos.y + bob, _cellSize * 0.62f,
                _cellSize * 0.62f);
            b.Root.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.Sin(ph) * 6f);
            if (b.Shadow != null)
            {
                // 그림자는 바닥에 남고, 뜰수록 작고 옅어짐
                float air = bob / Mathf.Max(1f, _cellSize * 0.07f);
                b.Shadow.anchoredPosition = new Vector2(0f, 2f - bob);
                float ss = 1f - 0.28f * air;
                b.Shadow.localScale = new Vector3(ss, ss, 1f);
            }
        }

        private void MoveBandits(float dt)
        {
            foreach (Bandit b in _bandits)
            {
                if (b.Dead || b.Reached) continue;
                b.PathPos += b.Speed * dt;
                if (b.PathPos >= _path.Count - 1)
                {
                    b.Reached = true;
                    _gateHp = Math.Max(0f, _gateHp - 10f);
                    MinigameFx.Flash(GetComponent<RectTransform>(),
                        new Color(0.8f, 0.15f, 0.15f), 0.28f);
                    RealFx.Shake(GetComponent<RectTransform>(),
                        13f, 0.38f);
                    if (_cellImages != null &&
                        _cellImages[_gateCell] != null)
                    {
                        RectTransform gateRt =
                            _cellImages[_gateCell].rectTransform;
                        gateRt.localScale = Vector3.one;
                        RealFx.ZoomPulse(gateRt, 1.28f, 0.32f);
                    }
                    SoundManager.Ensure().PlaySfx("thud");
                    MinigameFx.Burst(GetComponent<RectTransform>(),
                        CellCenter(_gateCell),
                        new Color(1f, 0.45f, 0.3f), 20, 300f);
                    b.Root.gameObject.SetActive(false);
                    continue;
                }
                PlaceBandit(b);
            }
        }

        private void TowersFire(float dt)
        {
            foreach (Tower tower in _towers.Values)
            {
                tower.Cooldown -= dt;
                if (tower.Cooldown > 0f) continue;
                float range;
                float damage;
                float interval;
                switch (tower.Kind)
                {
                    case TowerKind.Arrow:
                        range = 2.6f; damage = 16f; interval = 0.9f; break;
                    case TowerKind.Watch:
                        range = 3.2f; damage = 5f; interval = 0.7f; break;
                    default:
                        range = 1.6f; damage = 11f; interval = 0.6f; break;
                }
                // 감시탑 탐지 보너스: 인접 감시탑이 있으면 사거리/화력 상승
                if (tower.Kind != TowerKind.Watch &&
                    HasAdjacentWatch(tower.Cell))
                {
                    range *= 1.25f;
                    damage *= 1.25f;
                }
                damage *= _upgradeFactor * _mightFactor;
                Vector2 towerPos = CellCenter(tower.Cell);
                Bandit target = null;
                float bestProgress = -1f;
                foreach (Bandit b in _bandits)
                {
                    if (b.Dead || b.Reached) continue;
                    float dist = Vector2.Distance(towerPos,
                        PathPoint(b.PathPos)) / _cellSize;
                    if (dist <= range && b.PathPos > bestProgress)
                    {
                        bestProgress = b.PathPos;
                        target = b;
                    }
                }
                if (target == null) continue;
                tower.Cooldown = interval;
                // 발사 반동
                if (_cellImages != null &&
                    _cellImages[tower.Cell] != null)
                {
                    RectTransform towerRt =
                        _cellImages[tower.Cell].rectTransform;
                    towerRt.localScale = Vector3.one;
                    if (tower.Kind == TowerKind.Arrow)
                        RealFx.Squash(towerRt, 0.20f, 0.24f);
                    else
                        RealFx.ZoomPulse(towerRt, 1.12f, 0.20f);
                }
                Vector2 targetPos = PathPoint(target.PathPos);
                RectTransform rootRt = GetComponent<RectTransform>();
                if (tower.Kind == TowerKind.Arrow)
                {
                    // 화살 포물선 비행 + 착탄 버스트 (피해는 기존대로 즉시)
                    float dist = Vector2.Distance(towerPos, targetPos);
                    Vector2 landPos = targetPos;
                    RealFx.ArcFlight(rootRt, MinigameFx.DiamondSprite(),
                        new Color(1f, 0.85f, 0.4f), towerPos, targetPos,
                        17f, Mathf.Clamp(dist * 0.28f, 26f, 95f),
                        Mathf.Clamp(dist / 950f, 0.16f, 0.42f),
                        () => MinigameFx.Burst(rootRt, landPos,
                            new Color(1f, 0.8f, 0.45f), 7, 150f),
                        540f);
                    if (Time.time >= _whooshTimer)
                    {
                        _whooshTimer = Time.time + 0.18f;
                        SoundManager.Ensure().PlaySfx("whoosh");
                    }
                }
                else
                {
                    MinigameFx.Tracer(rootRt, towerPos, targetPos,
                        tower.Kind == TowerKind.Watch
                            ? new Color(0.55f, 0.8f, 1f)
                            : new Color(0.7f, 1f, 0.65f));
                }
                target.Hp -= damage;
                if (target.Hp <= 0f && !target.Dead)
                {
                    target.Dead = true;
                    _kills++;
                    MinigameFx.Burst(GetComponent<RectTransform>(),
                        PathPoint(target.PathPos),
                        new Color(1f, 0.6f, 0.35f), 16, 260f);
                    MinigameFx.FloatingText(
                        GetComponent<RectTransform>(),
                        PathPoint(target.PathPos) +
                            new Vector2(0f, 34f),
                        "✕", new Color(1f, 0.85f, 0.4f), 26);
                    FallAndFade(target);
                }
            }
        }

        /// <summary>도적 사망: 옆으로 쓰러지며 가라앉고 사라짐.</summary>
        private void FallAndFade(Bandit b)
        {
            RectTransform rt = b.Root;
            if (rt == null) return;
            Vector2 startPos = rt.anchoredPosition;
            float dir = b.WalkPhase > 3.14f ? 1f : -1f;
            Color imgColor = b.Img != null ? b.Img.color : Color.white;
            Color labelColor = b.Label != null
                ? b.Label.color : Color.white;
            RealFx.Tween(rt, 0.48f, 0f, k =>
            {
                if (rt == null) return false;
                float e = RealFx.EaseOutCubic(k);
                rt.localRotation = Quaternion.Euler(0f, 0f,
                    dir * 88f * e);
                rt.anchoredPosition = startPos + new Vector2(
                    dir * _cellSize * 0.22f * e, -_cellSize * 0.10f * e);
                float a = 1f - k * k;
                if (b.Img != null)
                {
                    Color c = imgColor; c.a = a; b.Img.color = c;
                }
                if (b.Label != null)
                {
                    Color c = labelColor; c.a = a; b.Label.color = c;
                }
                if (b.Shadow != null)
                {
                    float ss = 1f - 0.5f * e;
                    b.Shadow.localScale = new Vector3(ss, ss, 1f);
                }
                return true;
            }, () =>
            {
                if (rt != null) rt.gameObject.SetActive(false);
            });
        }

        private bool HasAdjacentWatch(int cell)
        {
            int col = cell % _cols;
            int row = cell / _cols;
            int[] dc = { 1, -1, 0, 0 };
            int[] dr = { 0, 0, 1, -1 };
            for (int i = 0; i < 4; i++)
            {
                int c = col + dc[i];
                int r = row + dr[i];
                if (c < 0 || r < 0 || c >= _cols || r >= _rows) continue;
                Tower t;
                if (_towers.TryGetValue(r * _cols + c, out t) &&
                    t.Kind == TowerKind.Watch) return true;
            }
            return false;
        }

        /// <summary>뒤로: 배치 전이면 취소, 진행 중이면 패스와 같은 정산.</summary>
        private void OnBack()
        {
            if (_applied) { Close(); return; }
            if (_towers.Count == 0 && _personalSpent == 0 &&
                _phase != Phase.Fight) { Close(); return; }
            OnQuit();
        }

        private bool _autoShown;
        private void OnQuit()
        {
            if (_autoShown || _applied) { OnQuitAuto(); return; }
            _autoShown = true;
            AutoProgressView.Show(
                GetComponent<RectTransform>(),
                L.Get("cmd_pacify"), _executor,
                _executor != null
                    ? _state.ManualStat(_executor, "might") : 50,
                L.Get("auto_cap_pass"), "🛡", OnQuitAuto);
        }

        private void OnQuitAuto()
        {
            // 패스 원칙: 배치 전이면 자동 민심/치안 명령으로,
            // 도중이면 자동 성과 수준 하한으로 즉시 판정합니다.
            if (_towers.Count == 0 && _personalSpent == 0 &&
                _phase != Phase.Fight)
            {
                if (_applied) return;
                _applied = true;
                _phase = Phase.Done;
                if (_introPanel != null)
                    _introPanel.gameObject.SetActive(false);
                _resultMsg = _state != null && _city != null
                    ? _state.PassMinigame(_state.PlayerFactionId,
                        _city.id, GameState.CityCommand.Pacify, _rng)
                    : null;
                _statusText.text = _resultMsg ?? "";
                _quitButton.gameObject.SetActive(false);
                _startButton.gameObject.SetActive(false);
                foreach (Button b in _placeButtons)
                    b.gameObject.SetActive(false);
                _closeButton.gameObject.SetActive(true);
                return;
            }
            _passFloor = true;
            Finish();
        }

        private void Finish()
        {
            if (_applied) return;
            _applied = true;
            _phase = Phase.Done;
            float damage01 = (100f - _gateHp) / 100f;
            float killRatio = _banditTotal > 0
                ? (float)_kills / _banditTotal : 0f;
            float score = Mathf.Clamp01(
                killRatio * 0.7f + (_gateHp / 100f) * 0.3f);
            if (_passFloor)
            {
                score = GameState.PassScore(score,
                    _executor != null ? _state.ManualStat(_executor, "might") : 50);
                damage01 = Math.Min(damage01, 0.35f);
            }
            int before = _cs != null ? _cs.Security : 0;
            _resultMsg = _state != null && _city != null
                ? _state.ApplySecurityDefenseResult(
                    _state.PlayerFactionId, _city.id, score, damage01,
                    _personalSpent, _rng)
                : null;
            _statusText.text = (_resultMsg ?? L.F("td_result", before,
                _cs != null ? _cs.Security : before, 0, _personalSpent)) +
                " · " + L.F("grade_label", L.Get(GameState.GradeKey(
                    GameState.GradeOf(score))));
            _quitButton.gameObject.SetActive(false);
            _startButton.gameObject.SetActive(false);
            foreach (Button b in _placeButtons)
                b.gameObject.SetActive(false);
            _closeButton.gameObject.SetActive(true);
        }

        private void Close()
        {
            string msg = _resultMsg;
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onComplete != null) _onComplete(msg);
        }

        private void RefreshPlaceButtons()
        {
            for (int i = 0; i < 3 && i < _placeButtons.Count; i++)
            {
                Image img = _placeButtons[i].GetComponent<Image>();
                if (img != null)
                    img.color = (int)_selectedKind == i
                        ? UiFactory.Accent : UiFactory.PanelLight;
            }
        }

        private void RefreshPoints()
        {
            if (_pointsText == null) return;
            int personal = _executor != null && _state != null
                ? _state.PersonalGoldOf(_executor.id) : 0;
            _pointsText.text = L.F("td_points", _points,
                _state != null ? _state.TreasuryGold : 0, personal,
                _personalSpent,
                L.Get(_useTreasury ? "fund_source_treasury"
                    : "fund_source_personal"));
            if (_fundButton != null)
            {
                _fundButton.GetComponentInChildren<Text>().text =
                    L.F("fund_toggle", L.Get(_useTreasury
                        ? "fund_source_treasury"
                        : "fund_source_personal"));
                _fundButton.interactable = _state != null &&
                    _state.CanUseTreasuryForOfficial &&
                    _phase == Phase.Place;
                _fundButton.GetComponent<Image>().color = _useTreasury
                    ? UiFactory.Accent : UiFactory.PanelLight;
            }
        }

        private void RefreshStatus()
        {
            if (_statusText == null || _phase != Phase.Fight) return;
            _statusText.text = L.F("td_wave", Math.Max(1, _waveSpawned),
                _waveTotal, _kills, _banditTotal,
                Mathf.CeilToInt(_gateHp));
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
