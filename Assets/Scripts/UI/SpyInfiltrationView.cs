using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 첩자 잠입 액션 미니게임. 상대 도시(수도면 궁전)에 직접
    /// 들어가 농지·상가·관청/궁전 건물에 2초 머물러 정보를
    /// 획득하고 도시 밖 출구로 탈출합니다.
    ///
    /// - 건물 배치/크기는 도시 중요도·지형·발전도(개간/상업 수치)에
    ///   따라 달라지고, 건물마다 순찰병이 부채꼴 감시범위(손전등)를
    ///   비추며 돕니다.
    /// - 거리에서 감시범위에 1초 이상 노출되면 빨간 경보가 울려
    ///   주변 순찰이 몰려옵니다. 순찰 2명 이상 모이면 뒷병력이
    ///   그물을 던지고, 맞으면 포로가 됩니다. 경보 중에는 시간이
    ///   지날수록 건물에서 추가 순찰이 나와 출구까지 추격합니다.
    /// - 지력 100: 궁전호위병으로 변복해 감시범위 안에서도
    ///   위협이 없습니다. 지력 100 미만: 건물별 변복(농사꾼/
    ///   장사꾼/관청호위병)을 하고, 순찰범위에 2초 이상 있으면
    ///   변명 대사를 합니다. 같은 순찰자에게 또 2초 걸리면 같은
    ///   대사를 하고 감시범위가 빨간 의심 단계가 되며, 범위를
    ///   벗어나면 정상 색으로 돌아옵니다. 의심 단계에서 더 버티면
    ///   경보가 울립니다.
    /// - 무기 휘두르기(J/Z/F): 뒤에서 급습하면 조용히 처치,
    ///   정면에서 무기가 맞닿으면 발각 확률이 높습니다. 다른
    ///   순찰자가 순찰 루트에서 쓰러진 병력을 발견하면 10초간
    ///   빨간 경계 상태가 되어 건물 주변 순찰 병력이 늘고
    ///   속도가 빨라지며, 그 사이 발각되면 바로 순찰자들이
    ///   그물을 포함해 몰려옵니다. 10초가 지나면 일반 순찰로
    ///   복귀합니다. 급습 처리한 시체 위에는 옷 줍기 아이콘이
    ///   뜨고, 누르면 그 순찰병 옷으로 변복합니다. 옷 벗은
    ///   시체는 들쳐업기 아이콘으로 들쳐업을 수 있고(이동
    ///   느려짐), 손/발 키(J/Z/F)로 순찰 경로가 아닌 곳에
    ///   내려놓으면 순찰병력이 발견하지 못합니다. 순찰 경로
    ///   위에 내려놓으면 발견되어 경계 상태가 됩니다.
    ///
    /// 능력치별 플레이 스타일:
    /// - 무력형: 타이밍을 노려 뒤(고무력이면 옆까지) 급습하고
    ///   옷을 빼앗아 변복해 안전하게 움직입니다. 공격 범위·
    ///   쿨다운·이동/운반 속도와 급습 타이밍 표시가 무력에
    ///   비례합니다.
    /// - 지력형: 순찰 경로가 표시되고(지력 70+) 의심이 천천히
    ///   쌓여, 경로만 적당히 피해 건물 중심점에서 2초 머물러
    ///   정보를 얻습니다. 중심점 밖 구역 가장자리는 조사가
    ///   느립니다.
    /// - 패스(자동 처리)와 뒤로(시작 전 취소/진행 중 현재 정보로
    ///   탈출 정산)를 유지합니다. 자문 성공확률은 도시 패널의
    ///   첩보 자문(AdvisorCounsel.Spy)에 잠입 예상치가 함께
    ///   표시됩니다.
    /// </summary>
    public class SpyInfiltrationView : MonoBehaviour
    {
        private const float ArenaW = 1180f;
        private const float ArenaH = 600f;
        private const float PlayerSpeed = 215f;
        private const float RunSpeed = 305f;
        private const float ConeRange = 195f;
        private const float ConeHalfAngle = 33f;
        private const float BuildingDwell = 2f;

        private enum Phase { Intro, Playing, Done }
        private enum BuildingKind { Farm, Market, Office }

        private class Building
        {
            public BuildingKind Kind;
            public Vector2 Pos;
            public Vector2 Size;
            public RectTransform Root;
            public Text Check;
            public RectTransform ProgressBar;
            public float Dwell;
            public bool Done;
            public string InfoText = "";
        }

        private class Patrol
        {
            public Vector2 Pos;
            public Vector2 Facing = Vector2.down;
            public Building Home;
            public List<Vector2> Waypoints = new List<Vector2>();
            public int WaypointIndex;
            public float PauseTimer;
            public float Exposure;      // 플레이어 노출 누적(초)
            public float ClearTimer;    // 범위 이탈 후 정상 복귀까지
            public bool Talked;         // 변명 대사를 들은 적 있음
            public bool Suspicious;     // 빨간 의심 단계
            public bool Alerted;        // 경보 추격 중
            public bool Dead;
            public float CorpseSeen;    // 시체 발견 누적
            public float NetCooldown;
            public float SpeedJitter;
            public RectTransform Root;
            public RectTransform Cone;
            public Image ConeImage;
            public Image BodyImage;
            public Text Mark;
        }

        private class Corpse
        {
            public Vector2 Pos;
            public Patrol PatrolRef;
            public bool Discovered; // 이미 경계를 일으켰는지
            public bool HasClothes = true;
            public bool Concealed;  // 경로 아닌 곳에 숨겨 발견 불가
            public bool Carried;
            public RectTransform IconRoot;
            public Text IconLabel;
        }

        private class Net
        {
            public Vector2 Pos;
            public Vector2 Vel;
            public RectTransform Root;
            public float Life;
        }

        private GameState _state;
        private City _city;
        private CityState _cs;
        private string _targetFactionId;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private Officer _executor;
        private int _intel = 40;
        private int _might = 50;
        private Text _ambushPrompt;
        private bool _isCapital;
        private Phase _phase = Phase.Intro;
        private bool _applied;
        private string _resultMsg;
        private float _playTime;
        private float _alarmTime;       // 경보 지속 시간(증원 타이머)
        private bool _alarm;
        private bool _redAlert;        // 시체 발견 빨간 경계 상태
        private float _redAlertTimer;  // 경계 남은 시간(10초)
        private int _redAlertSpawns;   // 경계 증원 누적(상한)
        private bool _pendingRedAlertSpawns;
        private int _reinforcements;
        private int _kills;

        private RectTransform _root;
        private RectTransform _arena;
        private Text _hud;
        private Text _status;
        private RectTransform _introPanel;
        private Button _passButton;

        private Vector2 _playerPos;
        private Vector2 _playerFacing = Vector2.up;
        private RectTransform _playerRoot;
        private Image _playerBody;
        private Text _playerLabel;
        private float _attackCooldown;
        private float _slowTimer;
        private float _exitArmTimer;
        private BuildingKind _disguise = BuildingKind.Farm;
        private bool _uniformDisguise; // 시체 옷(순찰병복) 착용 중
        private bool _inBuildingZone;
        private Building _zoneBuilding;
        private Corpse _carrying;      // 들쳐업은 시체
        private Vector2 _exitPos;

        private readonly List<Building> _buildings =
            new List<Building>();
        private readonly List<Patrol> _patrols = new List<Patrol>();
        private readonly List<Net> _nets = new List<Net>();
        private readonly List<Corpse> _corpses = new List<Corpse>();

        private static Sprite _coneSprite;

        public static SpyInfiltrationView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("SpyInfiltration",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SpyInfiltrationView view =
                go.AddComponent<SpyInfiltrationView>();
            Officer speaker =
                DialogueLines.Executor(state, city, "intelligence");
            Action<string> wrapped = msg =>
            {
                bool good = msg != null &&
                    (msg.Contains("성공") || msg.Contains("탈출"));
                DialogueScroll.ShowContext(parent,
                    good ? "result_good" : "result_bad", speaker,
                    () => { if (onComplete != null) onComplete(msg); });
            };
            view.Build(state, city, wrapped);
            DialogueScroll.ShowContext(parent, "spy", speaker);
            return view;
        }

        // -------------------------------------------------- 구성

        private void Build(GameState state, City city,
            Action<string> onComplete)
        {
            _state = state;
            _city = city;
            _onComplete = onComplete;
            _state.Cities.TryGetValue(city.id, out _cs);
            _targetFactionId = _cs != null
                ? _cs.OwnerFactionId : "Neutral";
            FactionState target;
            _isCapital = _state.Factions.TryGetValue(
                    _targetFactionId, out target) &&
                target.Def != null &&
                target.Def.capital_city_id == city.id;
            _executor = _state.BestSpyOfficer(_state.PlayerFactionId);
            _intel = _executor != null
                ? _state.EffectiveIntelligence(_executor) : 40;
            _might = _executor != null
                ? _state.EffectiveMight(_executor) : 50;

            _root = GetComponent<RectTransform>();
            UiFactory.Stretch(_root);
            UiFactory.FitModal(_root, 0.92f, CommandKind.Spy);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.10f, 0.98f);

            Text title = UiFactory.CreateText(_root, "Title",
                L.F("spy_inf_title", L.Name(_city),
                    _state.FactionName(_targetFactionId),
                    _isCapital ? L.Get("spy_inf_capital") : ""),
                27, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 338, 1150, 38);

            _hud = UiFactory.CreateText(_root, "Hud", "", 17,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_hud.rectTransform, 0, 306, 1180, 30);

            _arena = UiFactory.CreatePanel(_root, "Arena",
                GroundColor());
            Place(_arena, 0, -28, ArenaW, ArenaH);
            BuildTerrain();
            BuildBuildings();
            BuildExit();
            BuildPatrols();
            if (_intel >= 70) BuildPatrolRoutes();
            BuildPlayer();

            _status = UiFactory.CreateText(_root, "Status",
                L.Get("spy_inf_controls"), 16, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, -352, 1180, 30);

            _passButton = UiFactory.CreateButton(_root, "Pass",
                L.Get("minigame_pass_auto"), 17,
                UiFactory.PanelLight, PassAuto);
            Place(_passButton.GetComponent<RectTransform>(),
                470, 338, 230, 42);

            BuildIntro();
            UiFactory.CreateBackButton(_root, OnBack);
            RefreshHud();
        }

        private Color GroundColor()
        {
            List<string> t = _city.terrain;
            if (t != null && (t.Contains("mountain") ||
                              t.Contains("frontier")))
                return new Color(0.23f, 0.20f, 0.16f);
            if (t != null && (t.Contains("coast") ||
                              t.Contains("lake")))
                return new Color(0.16f, 0.22f, 0.20f);
            return new Color(0.17f, 0.22f, 0.15f);
        }

        private void BuildTerrain()
        {
            List<string> t = _city.terrain;
            // 성벽 테두리
            RectTransform wall = UiFactory.CreatePanel(_arena, "Wall",
                new Color(0.38f, 0.34f, 0.30f, 0.9f));
            Place(wall, 0, ArenaH / 2f - 8, ArenaW, 16);
            RectTransform wallL = UiFactory.CreatePanel(_arena, "WallL",
                new Color(0.38f, 0.34f, 0.30f, 0.9f));
            Place(wallL, -ArenaW / 2f + 8, 0, 16, ArenaH);
            RectTransform wallR = UiFactory.CreatePanel(_arena, "WallR",
                new Color(0.38f, 0.34f, 0.30f, 0.9f));
            Place(wallR, ArenaW / 2f - 8, 0, 16, ArenaH);
            // 강/해안: 아래쪽 물줄기
            if (t != null && (t.Contains("river") ||
                              t.Contains("coast") ||
                              t.Contains("lake")))
            {
                RectTransform river = UiFactory.CreatePanel(_arena,
                    "River", new Color(0.16f, 0.34f, 0.55f, 0.85f));
                Place(river, 0, -ArenaH / 2f + 34, ArenaW, 52);
                for (int i = 0; i < 14; i++)
                {
                    RectTransform wave = UiFactory.CreatePanel(
                        _arena, "Wave",
                        new Color(0.55f, 0.80f, 1f, 0.5f));
                    Image wi = wave.GetComponent<Image>();
                    if (wi != null)
                    {
                        wi.sprite = MinigameFx.RingSprite();
                        wi.raycastTarget = false;
                    }
                    Place(wave, -540 + i * 82,
                        -ArenaH / 2f + 26 + (i % 3) * 12, 44, 16);
                }
            }
            // 산지: 삼각형 대신 회전 사각 봉우리
            if (t != null && (t.Contains("mountain") ||
                              t.Contains("mountain_foot")))
            {
                for (int i = 0; i < 7; i++)
                {
                    RectTransform peak = UiFactory.CreatePanel(
                        _arena, "Peak",
                        new Color(0.42f, 0.40f, 0.38f, 0.9f));
                    peak.localRotation = Quaternion.Euler(0, 0, 45);
                    float px = -520 + i * 170 + (_rng.Next(50) - 25);
                    Place(peak, px, ArenaH / 2f - 58, 62, 62);
                }
            }
            // 중앙 도로 (십자)
            RectTransform roadV = UiFactory.CreatePanel(_arena,
                "RoadV", new Color(0.45f, 0.38f, 0.27f, 0.55f));
            Place(roadV, 0, 0, 74, ArenaH);
            RectTransform roadH = UiFactory.CreatePanel(_arena,
                "RoadH", new Color(0.45f, 0.38f, 0.27f, 0.55f));
            Place(roadH, 0, -40, ArenaW, 64);
            // 반짝이는 밤 분위기
            MinigameFx.SparkleField(_arena, new Color(0.8f, 0.85f, 1f), 26);
        }

        private void BuildBuildings()
        {
            int importance = Math.Max(1, Math.Min(5,
                _city.importance));
            float scale = 0.85f + importance * 0.09f;
            int cultivation = _cs != null ? _cs.Cultivation : 50;
            int commerce = _cs != null ? _cs.Commerce : 50;

            // 농지: 왼쪽 위. 개간수치가 높을수록 논밭이 넓고 푸름
            Building farm = AddBuilding(BuildingKind.Farm,
                new Vector2(-385, 150),
                new Vector2((250 + cultivation * 1.1f) * scale,
                    185 * scale));
            int plots = 3 + cultivation / 22;
            for (int i = 0; i < plots; i++)
            {
                RectTransform plot = UiFactory.CreatePanel(farm.Root,
                    "Plot", i % 2 == 0
                        ? new Color(0.30f, 0.55f, 0.22f)
                        : new Color(0.55f, 0.62f, 0.25f));
                float pw = farm.Size.x / plots - 8;
                Place(plot,
                    -farm.Size.x / 2f + pw / 2f + 4 + i * (pw + 8),
                    -8, pw, farm.Size.y - 56);
                RectTransform sprout = UiFactory.CreatePanel(plot,
                    "Sprout", new Color(0.75f, 0.95f, 0.45f, 0.8f));
                Image si = sprout.GetComponent<Image>();
                if (si != null)
                {
                    si.sprite = MinigameFx.LeafSprite();
                    si.raycastTarget = false;
                }
                Place(sprout, 0, 18, 40, 40);
            }

            // 상가: 오른쪽 위. 상업수치가 높을수록 점포가 많음
            Building market = AddBuilding(BuildingKind.Market,
                new Vector2(385, 150),
                new Vector2((250 + commerce * 1.1f) * scale,
                    185 * scale));
            int stalls = 3 + commerce / 20;
            for (int i = 0; i < stalls; i++)
            {
                float sx = -market.Size.x / 2f + 42 +
                           i * (market.Size.x - 70) /
                           Math.Max(1, stalls - 1);
                RectTransform stall = UiFactory.CreatePanel(
                    market.Root, "Stall",
                    new Color(0.55f, 0.38f, 0.22f));
                Place(stall, sx, -18, 58, 74);
                RectTransform awning = UiFactory.CreatePanel(stall,
                    "Awning", i % 2 == 0
                        ? new Color(0.75f, 0.30f, 0.25f)
                        : new Color(0.25f, 0.45f, 0.70f));
                Place(awning, 0, 44, 68, 22);
                RectTransform coin = UiFactory.CreatePanel(stall,
                    "Coin", new Color(1f, 0.85f, 0.35f));
                Image ci = coin.GetComponent<Image>();
                if (ci != null)
                {
                    ci.sprite = MinigameFx.CoinSprite();
                    ci.raycastTarget = false;
                }
                Place(coin, 0, 2, 34, 34);
            }

            // 관청/궁전: 중앙 위 (수도면 궁전, 더 크고 화려함)
            Building office = AddBuilding(BuildingKind.Office,
                new Vector2(0, 178),
                new Vector2((_isCapital ? 300 : 235) * scale,
                    (_isCapital ? 215 : 180) * scale));
            RectTransform castle = UiFactory.CreatePanel(office.Root,
                "Castle", Color.white);
            Image castleImg = castle.GetComponent<Image>();
            if (castleImg != null)
            {
                castleImg.sprite = UiTheme.CastleSprite();
                castleImg.color = _isCapital
                    ? new Color(1f, 0.92f, 0.70f)
                    : new Color(0.85f, 0.85f, 0.90f);
                castleImg.raycastTarget = false;
            }
            Place(castle, 0, -6, office.Size.x * 0.72f,
                office.Size.y * 0.78f);
            if (_isCapital)
            {
                RectTransform flag = UiFactory.CreatePanel(
                    office.Root, "Flag", Color.white);
                Image fi = flag.GetComponent<Image>();
                if (fi != null)
                {
                    fi.sprite = MinigameFx.FlagSprite();
                    fi.color = new Color(0.85f, 0.25f, 0.22f);
                    fi.raycastTarget = false;
                }
                Place(flag, 0, office.Size.y / 2f - 4, 56, 56);
                RealFx.Wave(flag, 1.1f);
            }
        }

        private Building AddBuilding(BuildingKind kind, Vector2 pos,
            Vector2 size)
        {
            RectTransform root = UiFactory.CreatePanel(_arena,
                "Building_" + kind,
                kind == BuildingKind.Farm
                    ? new Color(0.22f, 0.34f, 0.17f, 0.95f)
                    : kind == BuildingKind.Market
                        ? new Color(0.36f, 0.27f, 0.18f, 0.95f)
                        : new Color(0.30f, 0.27f, 0.34f, 0.95f));
            Place(root, pos.x, pos.y, size.x, size.y);
            string label = kind == BuildingKind.Farm
                ? L.Get("spy_inf_farm")
                : kind == BuildingKind.Market
                    ? L.Get("spy_inf_market")
                    : _isCapital ? L.Get("spy_inf_palace")
                                 : L.Get("spy_inf_office");
            Text name = UiFactory.CreateText(root, "Name", label, 21,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(name.rectTransform, 0, size.y / 2f - 20,
                size.x, 34);
            // 완료 녹색 체크 (처음엔 숨김)
            Text check = UiFactory.CreateText(root, "Check", "✔", 54,
                new Color(0.35f, 1f, 0.45f),
                TextAnchor.MiddleCenter);
            Place(check.rectTransform, size.x / 2f - 30,
                size.y / 2f + 22, 64, 64);
            check.gameObject.SetActive(false);
            // 조사 진행 바
            RectTransform barBg = UiFactory.CreatePanel(root, "BarBg",
                new Color(0f, 0f, 0f, 0.55f));
            Place(barBg, 0, -size.y / 2f + 12, size.x * 0.8f, 12);
            RectTransform bar = UiFactory.CreatePanel(barBg, "Bar",
                new Color(0.40f, 0.95f, 0.50f));
            bar.anchorMin = new Vector2(0f, 0.5f);
            bar.anchorMax = new Vector2(0f, 0.5f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 12f);

            // 건물 중심점 정보 지점: 여기서 2초 머물면 조사 완료
            // (구역 가장자리는 느림). 지력형 플레이의 목표 지점.
            RectTransform center = UiFactory.CreatePanel(root,
                "CenterPoint", new Color(1f, 0.92f, 0.45f, 0.9f));
            Image centerImg = center.GetComponent<Image>();
            if (centerImg != null)
            {
                centerImg.sprite = MinigameFx.RingSprite();
                centerImg.raycastTarget = false;
            }
            Place(center, 0, 0, 76, 76);
            Text centerLabel = UiFactory.CreateText(root,
                "CenterLabel", L.Get("spy_inf_center_point"), 14,
                new Color(1f, 0.95f, 0.65f),
                TextAnchor.MiddleCenter);
            Place(centerLabel.rectTransform, 0, -52, 150, 24);

            Building b = new Building
            {
                Kind = kind, Pos = pos, Size = size, Root = root,
                Check = check, ProgressBar = bar,
            };
            _buildings.Add(b);
            return b;
        }

        private void BuildExit()
        {
            _exitPos = new Vector2(0, -ArenaH / 2f + 62);
            RectTransform gate = UiFactory.CreatePanel(_arena, "Exit",
                new Color(0.30f, 0.55f, 0.35f, 0.95f));
            Place(gate, _exitPos.x, _exitPos.y, 150, 66);
            RealFx.AddGloss(gate);
            Text label = UiFactory.CreateText(gate, "Label",
                L.Get("spy_inf_exit"), 20, Color.white,
                TextAnchor.MiddleCenter);
            Place(label.rectTransform, 0, 0, 150, 40);
            MinigameFx.RingPulse(_arena, _exitPos,
                new Color(0.5f, 1f, 0.6f), 170f);
        }

        private void BuildPatrols()
        {
            int security = _cs != null ? _cs.Security : 50;
            // 건물마다 순찰 1명 기본, 중요도·치안 높으면 추가
            foreach (Building b in _buildings)
            {
                AddPatrol(b);
                if (_city.importance >= 4 &&
                    b.Kind == BuildingKind.Office)
                    AddPatrol(b);
                if (security >= 75 && b.Kind != BuildingKind.Farm)
                    AddPatrol(b);
            }
        }

        /// <summary>지력 70+: 순찰 경로가 옅게 표시되어 경로만
        /// 피해 움직일 수 있습니다 (지력형 플레이).</summary>
        private void BuildPatrolRoutes()
        {
            float alpha = 0.16f + (_intel - 70) * 0.006f;
            var drawn = new List<Building>();
            foreach (Patrol patrol in _patrols)
            {
                if (patrol.Home == null ||
                    drawn.Contains(patrol.Home)) continue;
                drawn.Add(patrol.Home);
                for (int i = 0; i < patrol.Waypoints.Count; i++)
                {
                    Vector2 a = patrol.Waypoints[i];
                    Vector2 b = patrol.Waypoints[
                        (i + 1) % patrol.Waypoints.Count];
                    Vector2 mid = (a + b) * 0.5f;
                    float len = Vector2.Distance(a, b);
                    RectTransform line = UiFactory.CreatePanel(
                        _arena, "PatrolRoute",
                        new Color(0.65f, 0.85f, 1f, alpha));
                    Image img = line.GetComponent<Image>();
                    if (img != null) img.raycastTarget = false;
                    Place(line, mid.x, mid.y, len, 5);
                    line.localRotation = Quaternion.Euler(0, 0,
                        Mathf.Atan2(b.y - a.y, b.x - a.x) *
                        Mathf.Rad2Deg);
                    line.SetSiblingIndex(1);
                }
            }
        }

        private Patrol AddPatrol(Building home)
        {
            Patrol p = new Patrol
            {
                Home = home,
                SpeedJitter = 0.9f + (float)_rng.NextDouble() * 0.25f,
                NetCooldown = 2f + (float)_rng.NextDouble() * 2f,
            };
            float hx = home.Size.x / 2f + 46;
            float hy = home.Size.y / 2f + 40;
            p.Waypoints.Add(home.Pos + new Vector2(-hx, -hy));
            p.Waypoints.Add(home.Pos + new Vector2(hx, -hy));
            p.Waypoints.Add(home.Pos + new Vector2(hx, hy));
            p.Waypoints.Add(home.Pos + new Vector2(-hx, hy));
            p.WaypointIndex = _rng.Next(p.Waypoints.Count);
            p.Pos = p.Waypoints[p.WaypointIndex];

            // 감시 부채꼴 (손전등): 몸통보다 먼저 그려 아래에 깔림
            RectTransform cone = UiFactory.CreatePanel(_arena, "Cone",
                new Color(1f, 0.9f, 0.45f, 0.30f));
            Image coneImg = cone.GetComponent<Image>();
            if (coneImg != null)
            {
                coneImg.sprite = ConeSprite();
                coneImg.raycastTarget = false;
            }
            Place(cone, p.Pos.x, p.Pos.y, ConeRange, ConeRange * 1.25f);
            cone.pivot = new Vector2(0f, 0.5f);
            p.Cone = cone;
            p.ConeImage = coneImg;

            RectTransform root = UiFactory.CreatePanel(_arena,
                "Patrol", new Color(0.30f, 0.38f, 0.62f));
            Image body = root.GetComponent<Image>();
            if (body != null)
            {
                body.sprite = UiFactory.CircleSprite();
                body.raycastTarget = false;
            }
            Place(root, p.Pos.x, p.Pos.y, 40, 40);
            RectTransform head = UiFactory.CreatePanel(root, "Head",
                new Color(0.95f, 0.80f, 0.62f));
            Image headImg = head.GetComponent<Image>();
            if (headImg != null)
            {
                headImg.sprite = UiFactory.CircleSprite();
                headImg.raycastTarget = false;
            }
            Place(head, 0, 8, 20, 20);
            RectTransform spear = UiFactory.CreatePanel(root, "Spear",
                new Color(0.85f, 0.85f, 0.90f));
            Place(spear, 20, 4, 30, 5);
            spear.localRotation = Quaternion.Euler(0, 0, 35);
            Text mark = UiFactory.CreateText(root, "Mark", "", 26,
                new Color(1f, 0.85f, 0.3f),
                TextAnchor.MiddleCenter);
            Place(mark.rectTransform, 0, 34, 40, 34);
            p.Root = root;
            p.BodyImage = body;
            p.Mark = mark;
            _patrols.Add(p);
            return p;
        }

        private void BuildPlayer()
        {
            _playerPos = _exitPos + new Vector2(0, 64);
            RectTransform root = UiFactory.CreatePanel(_arena,
                "Player", DisguiseColor());
            Image body = root.GetComponent<Image>();
            if (body != null)
            {
                body.sprite = UiFactory.CircleSprite();
                body.raycastTarget = false;
            }
            Place(root, _playerPos.x, _playerPos.y, 42, 42);
            RectTransform head = UiFactory.CreatePanel(root, "Head",
                new Color(0.98f, 0.84f, 0.66f));
            Image headImg = head.GetComponent<Image>();
            if (headImg != null)
            {
                headImg.sprite = UiFactory.CircleSprite();
                headImg.raycastTarget = false;
            }
            Place(head, 0, 9, 21, 21);
            RectTransform glow = UiFactory.CreatePanel(root, "Glow",
                new Color(1f, 0.9f, 0.45f, 0.55f));
            Image glowImg = glow.GetComponent<Image>();
            if (glowImg != null)
            {
                glowImg.sprite = MinigameFx.RingSprite();
                glowImg.raycastTarget = false;
            }
            Place(glow, 0, 0, 58, 58);
            glow.SetAsFirstSibling();
            _playerLabel = UiFactory.CreateText(root, "Label", "", 15,
                Color.white, TextAnchor.MiddleCenter);
            Place(_playerLabel.rectTransform, 0, 38, 130, 26);
            _playerRoot = root;
            _playerBody = body;
            RefreshDisguiseLabel();
            // 급습 타이밍 표시 (무력형 조작감)
            _ambushPrompt = UiFactory.CreateText(_arena,
                "AmbushPrompt", L.Get("spy_inf_ambush_prompt"), 19,
                new Color(1f, 0.85f, 0.35f),
                TextAnchor.MiddleCenter);
            _ambushPrompt.fontStyle = FontStyle.Bold;
            Place(_ambushPrompt.rectTransform, _playerPos.x,
                _playerPos.y + 58, 240, 30);
            _ambushPrompt.gameObject.SetActive(false);
        }

        /// <summary>능력치별 플레이 스타일 튜토리얼 힌트.</summary>
        private string StyleHint()
        {
            string style;
            if (_might >= 75 && _intel >= 75)
                style = L.Get("spy_inf_style_both");
            else if (_might >= 75)
                style = L.Get("spy_inf_style_might");
            else if (_intel >= 75)
                style = L.Get("spy_inf_style_intel");
            else
                style = L.Get("spy_inf_style_balanced");
            return L.F("spy_inf_style_header", _might, _intel) +
                   "\n" + style + "\n" +
                   L.Get("spy_inf_style_common");
        }

        private void BuildIntro()
        {
            _introPanel = UiFactory.CreatePanel(_root, "Intro",
                new Color(0.08f, 0.09f, 0.14f, 0.94f));
            Place(_introPanel, 0, -20, 900, 540);
            Text desc = UiFactory.CreateText(_introPanel, "Desc",
                L.F("spy_inf_intro",
                    _executor != null ? L.Name(_executor) : "-",
                    _intel, GameState.SpyMissionCost,
                    _intel >= 100
                        ? L.Get("spy_inf_disguise_perfect")
                        : L.Get("spy_inf_disguise_normal")) +
                    "\n\n" + StyleHint(),
                18, UiFactory.TextMain, TextAnchor.UpperLeft);
            Place(desc.rectTransform, 0, 105, 820, 300);
            Button start = UiFactory.CreateButton(_introPanel,
                "Start", L.Get("spy_inf_start"), 22,
                UiFactory.Accent, () =>
                {
                    _phase = Phase.Playing;
                    _introPanel.gameObject.SetActive(false);
                    _status.text = L.Get("spy_inf_controls");
                    SoundManager.Ensure().PlaySfx("whoosh");
                });
            Place(start.GetComponent<RectTransform>(), -200, -205,
                360, 56);
            Button pass = UiFactory.CreateButton(_introPanel, "Pass",
                L.Get("minigame_pass_auto"), 19,
                UiFactory.PanelLight, PassAuto);
            Place(pass.GetComponent<RectTransform>(), 200, -205,
                360, 56);
        }

        // -------------------------------------------------- 변복

        private Color DisguiseColor()
        {
            if (_intel >= 100)
                return new Color(0.72f, 0.58f, 0.22f); // 궁전호위병
            if (_uniformDisguise)
                return new Color(0.30f, 0.38f, 0.62f); // 순찰병복
            switch (_disguise)
            {
                case BuildingKind.Farm:
                    return new Color(0.45f, 0.62f, 0.30f);
                case BuildingKind.Market:
                    return new Color(0.72f, 0.48f, 0.28f);
                default:
                    return new Color(0.38f, 0.45f, 0.68f);
            }
        }

        private string DisguiseName()
        {
            if (_intel >= 100) return L.Get("spy_inf_guard");
            if (_uniformDisguise)
                return L.F("spy_inf_uniform", BuildingName(_disguise));
            switch (_disguise)
            {
                case BuildingKind.Farm:
                    return L.Get("spy_inf_farmer");
                case BuildingKind.Market:
                    return L.Get("spy_inf_merchant");
                default:
                    return L.Get("spy_inf_office_guard");
            }
        }

        private string BuildingName(BuildingKind kind)
        {
            return kind == BuildingKind.Farm
                ? L.Get("spy_inf_farm")
                : kind == BuildingKind.Market
                    ? L.Get("spy_inf_market")
                    : _isCapital ? L.Get("spy_inf_palace")
                                 : L.Get("spy_inf_office");
        }

        private void RefreshDisguiseLabel()
        {
            if (_playerLabel != null)
                _playerLabel.text = "▼ " + DisguiseName();
            if (_playerBody != null)
                _playerBody.color = DisguiseColor();
        }

        private string ExcuseLine()
        {
            // 사용자 지정 변명 대사 (건물별 변복에 맞춤)
            switch (_disguise)
            {
                case BuildingKind.Farm:
                    return "아이고, 농장에 늑대가 들어왔나하여…";
                case BuildingKind.Market:
                    return "쥐들이 쌀을 훔쳐먹어서…";
                default:
                    return "군주님이 순찰을 늘리라고 얘기하셨다.";
            }
        }

        // -------------------------------------------------- 진행

        private void Update()
        {
            if (_phase != Phase.Playing) return;
            // 두루마리 대사 중에는 잠시 멈춤
            if (DialogueScroll.IsOpen) return;
            float dt = Math.Min(Time.deltaTime, 0.05f);
            _playTime += dt;
            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_slowTimer > 0f) _slowTimer -= dt;
            if (_exitArmTimer < 3f) _exitArmTimer += dt;

            UpdatePlayer(dt);
            UpdateCorpses();
            UpdateBuildings(dt);
            UpdatePatrols(dt);
            UpdateRedAlert(dt);
            UpdateNets(dt);
            UpdateAlarm(dt);
            CheckExit();
            RefreshHud();
        }

        private void UpdatePlayer(float dt)
        {
            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.LeftArrow) ||
                Input.GetKey(KeyCode.A)) move.x -= 1;
            if (Input.GetKey(KeyCode.RightArrow) ||
                Input.GetKey(KeyCode.D)) move.x += 1;
            if (Input.GetKey(KeyCode.UpArrow) ||
                Input.GetKey(KeyCode.W)) move.y += 1;
            if (Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.S)) move.y -= 1;
            // 마우스 꾹 누르면 그쪽으로 이동 (터치 보조)
            if (move == Vector2.zero && Input.GetMouseButton(0))
            {
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _arena, Input.mousePosition, null, out local);
                Vector2 to = local - _playerPos;
                if (to.magnitude > 24f) move = to.normalized;
            }
            bool running = Input.GetKey(KeyCode.LeftShift) ||
                           Input.GetKey(KeyCode.RightShift);
            if (move != Vector2.zero)
            {
                move = move.normalized;
                _playerFacing = move;
                float speed = (running ? RunSpeed : PlayerSpeed) *
                              (0.92f + _might / 500f) *
                              (_slowTimer > 0f ? 0.45f : 1f) *
                              (_carrying != null
                                  ? 0.40f + _might * 0.004f : 1f);
                _playerPos += move * speed * dt;
                _playerPos.x = Mathf.Clamp(_playerPos.x,
                    -ArenaW / 2f + 30, ArenaW / 2f - 30);
                _playerPos.y = Mathf.Clamp(_playerPos.y,
                    -ArenaH / 2f + 30, ArenaH / 2f - 30);
                // 건물 안 중심점까지 들어갈 수 있습니다.
            }
            Place(_playerRoot, _playerPos.x, _playerPos.y, 42, 42);
            _playerRoot.localRotation = Quaternion.Euler(0, 0,
                Mathf.Atan2(_playerFacing.y, _playerFacing.x) *
                Mathf.Rad2Deg - 90f);
            if (_playerLabel != null)
                _playerLabel.rectTransform.localRotation =
                    Quaternion.Inverse(_playerRoot.localRotation);

            bool handFootKey = Input.GetKeyDown(KeyCode.J) ||
                               Input.GetKeyDown(KeyCode.Z) ||
                               Input.GetKeyDown(KeyCode.F);
            if (_carrying != null)
            {
                // 들쳐업은 상태: 손/발 키로 내려놓기
                if (handFootKey || Input.GetKeyDown(KeyCode.E))
                    DropCorpse();
            }
            else if (Input.GetKeyDown(KeyCode.E))
                InteractCorpse();
            else if (handFootKey && _attackCooldown <= 0f)
                Attack();
            RefreshAmbushPrompt();
        }

        private float AttackRange()
        {
            return 56f + _might * 0.18f;
        }

        private bool IsAmbushAngle(Patrol p)
        {
            Vector2 toPlayer = (_playerPos - p.Pos).normalized;
            float threshold = _might >= 85 ? 0.25f
                : _might >= 70 ? 0.05f : -0.15f;
            return Vector2.Dot(p.Facing, toPlayer) < threshold;
        }

        private void RefreshAmbushPrompt()
        {
            if (_ambushPrompt == null) return;
            bool show = false;
            if (_carrying == null && _attackCooldown <= 0f)
            {
                foreach (Patrol p in _patrols)
                {
                    if (p.Dead) continue;
                    Vector2 to = p.Pos - _playerPos;
                    if (to.magnitude <= AttackRange() &&
                        Vector2.Angle(_playerFacing, to) <= 62f &&
                        IsAmbushAngle(p))
                    {
                        show = true;
                        break;
                    }
                }
            }
            _ambushPrompt.gameObject.SetActive(show);
            if (show)
            {
                Place(_ambushPrompt.rectTransform, _playerPos.x,
                    _playerPos.y + 58 +
                    Mathf.Sin(Time.time * 8f) * 4f, 240, 30);
                _ambushPrompt.rectTransform.SetAsLastSibling();
            }
        }

        private Building ZoneOf(Vector2 pos)
        {
            foreach (Building b in _buildings)
            {
                Vector2 half = b.Size * 0.5f + new Vector2(38, 38);
                Vector2 d = pos - b.Pos;
                if (Mathf.Abs(d.x) <= half.x &&
                    Mathf.Abs(d.y) <= half.y)
                    return b;
            }
            return null;
        }

        private void UpdateBuildings(float dt)
        {
            Building zone = ZoneOf(_playerPos);
            _inBuildingZone = zone != null;
            _zoneBuilding = zone;
            if (zone != null && _intel < 100 && !_uniformDisguise &&
                _disguise != zone.Kind)
            {
                _disguise = zone.Kind;
                RefreshDisguiseLabel();
                _status.text = L.F("spy_inf_disguise_changed",
                    DisguiseName());
            }
            foreach (Building b in _buildings)
            {
                if (b.Done) continue;
                if (zone == b)
                {
                    // 중심점에서 2초, 구역 가장자리는 느리게 조사
                    float centerDist =
                        Vector2.Distance(_playerPos, b.Pos);
                    float rate = centerDist <= 58f ? 1f : 0.55f;
                    b.Dwell += dt * rate;
                    if (b.Dwell >= BuildingDwell)
                        CompleteBuilding(b);
                }
                else if (b.Dwell > 0f)
                    b.Dwell = Math.Max(0f, b.Dwell - dt * 0.5f);
                if (b.ProgressBar != null)
                    b.ProgressBar.sizeDelta = new Vector2(
                        b.Size.x * 0.8f *
                        Mathf.Clamp01(b.Dwell / BuildingDwell), 12f);
            }
        }

        private void CompleteBuilding(Building b)
        {
            b.Done = true;
            b.Check.gameObject.SetActive(true);
            RealFx.PopIn(b.Check.rectTransform, 0f, 0.35f);
            MinigameFx.Burst(_arena, b.Pos + new Vector2(0, 40),
                new Color(0.45f, 1f, 0.55f), 22, 260f);
            MinigameFx.RingPulse(_arena, b.Pos,
                new Color(0.45f, 1f, 0.55f), b.Size.x * 0.9f);
            SoundManager.Ensure().PlaySfx("chime");
            b.InfoText = BuildingInfo(b.Kind);
            _status.text = b.InfoText;
            MinigameFx.FloatingText(_arena,
                b.Pos + new Vector2(0, b.Size.y / 2f + 44),
                L.Get("spy_inf_info_got"),
                new Color(0.55f, 1f, 0.65f), 26);
            if (_executor != null)
                DialogueScroll.Show(_root,
                    new List<DialogueLine>
                    {
                        new DialogueLine(_executor, b.InfoText),
                    });
        }

        private string BuildingInfo(BuildingKind kind)
        {
            FactionState target;
            _state.Factions.TryGetValue(_targetFactionId, out target);
            switch (kind)
            {
                case BuildingKind.Farm:
                    return L.F("spy_inf_info_farm",
                        _cs != null ? _cs.Cultivation : 0,
                        _cs != null ? _cs.EffectiveIncome : 0);
                case BuildingKind.Market:
                    return L.F("spy_inf_info_market",
                        _cs != null ? _cs.Commerce : 0,
                        _cs != null ? _cs.EffectiveIncome : 0);
                default:
                {
                    var names = new List<string>();
                    foreach (Officer o in _state.OfficersIn(_city.id))
                    {
                        string f;
                        if (_state.OfficerFaction.TryGetValue(o.id,
                                out f) && f == _targetFactionId)
                            names.Add(L.Name(o));
                    }
                    string officers = names.Count > 0
                        ? string.Join(", ", names.ToArray())
                        : L.Get("spy_inf_no_officers");
                    int gold = target != null ? target.Gold : 0;
                    int rice = _state.RiceStockOf(_targetFactionId);
                    int troops = _cs != null ? _cs.Troops : 0;
                    if (!_isCapital)
                    {
                        // 관청은 대략치만
                        gold = (gold + 250) / 500 * 500;
                        rice = (rice + 250) / 500 * 500;
                        troops = (troops + 250) / 500 * 500;
                    }
                    return L.F(_isCapital
                            ? "spy_inf_info_palace"
                            : "spy_inf_info_office",
                        rice, troops, gold, officers);
                }
            }
        }

        private bool InCone(Patrol p, Vector2 point)
        {
            Vector2 to = point - p.Pos;
            float dist = to.magnitude;
            if (dist > ConeRange || dist < 1f) return false;
            float angle = Vector2.Angle(p.Facing, to);
            if (angle > ConeHalfAngle) return false;
            // 건물 본체가 시야를 가림 (자기 건물은 제외)
            foreach (Building b in _buildings)
            {
                if (b == p.Home) continue;
                if (SegmentHitsRect(p.Pos, point, b.Pos,
                        b.Size * 0.5f - new Vector2(10, 10)))
                    return false;
            }
            return true;
        }

        private static bool SegmentHitsRect(Vector2 a, Vector2 b,
            Vector2 center, Vector2 half)
        {
            // 구간 샘플링으로 충분 (건물 3개뿐)
            for (int i = 1; i < 8; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / 8f);
                if (Mathf.Abs(p.x - center.x) < half.x &&
                    Mathf.Abs(p.y - center.y) < half.y)
                    return true;
            }
            return false;
        }

        private void UpdatePatrols(float dt)
        {
            foreach (Patrol p in _patrols)
            {
                if (p.Dead) continue;
                if (p.NetCooldown > 0f) p.NetCooldown -= dt;
                bool seesPlayer = InCone(p, _playerPos);
                UpdateExposure(p, seesPlayer, dt);
                MovePatrol(p, seesPlayer, dt);
                // 시체 발견: 뒤에서 급습해 조용히 처리했어도 다른
                // 순찰자가 순찰 루트에서 쓰러진 병력을 발견하면
                // 빨간 경계 상태가 됩니다 (즉시 경보는 아님).
                if (!_alarm)
                {
                    Corpse seenCorpse = null;
                    foreach (Corpse corpse in _corpses)
                        if (!corpse.Discovered && !corpse.Concealed &&
                            !corpse.Carried &&
                            InCone(p, corpse.Pos))
                            seenCorpse = corpse;
                    if (seenCorpse != null)
                    {
                        p.CorpseSeen += dt;
                        if (p.CorpseSeen >= 1f)
                        {
                            seenCorpse.Discovered = true;
                            p.CorpseSeen = 0f;
                            EnterRedAlert(p);
                        }
                    }
                    else p.CorpseSeen = 0f;
                }
                // 경보 중 접촉하면 느려짐 (그물이 본 포획 수단)
                if (p.Alerted &&
                    Vector2.Distance(p.Pos, _playerPos) < 38f)
                    _slowTimer = Math.Max(_slowTimer, 0.5f);
                RefreshPatrolVisual(p);
            }
            // 경계 증원은 순회 밖에서 스폰 (컬렉션 변경 방지)
            if (_pendingRedAlertSpawns)
            {
                _pendingRedAlertSpawns = false;
                SpawnRedAlertPatrols();
            }
            TryThrowNets(dt);
        }

        private void UpdateExposure(Patrol p, bool seesPlayer,
            float dt)
        {
            if (_intel >= 100 && !_alarm)
            {
                // 궁전호위병 변복: 감시범위 안에서도 위협 없음
                p.Exposure = 0f;
                p.Suspicious = false;
                return;
            }
            if (p.Alerted)
            {
                p.Exposure = 2f;
                return;
            }
            if (_redAlert && seesPlayer)
            {
                // 빨간 경계 상태에서 발각되면 변명 없이 바로
                // 순찰자들이 몰려옵니다 (그물 포함).
                RaiseAlarm(p, L.Get("spy_inf_red_alert_spotted"));
                return;
            }
            if (!seesPlayer)
            {
                p.ClearTimer += dt;
                if (p.ClearTimer >= 1.2f)
                {
                    // 범위를 벗어나면 의심 단계 해제, 정상 색 복귀
                    p.Exposure = 0f;
                    p.Suspicious = false;
                }
                else
                    p.Exposure = Math.Max(0f, p.Exposure - dt * 0.7f);
                return;
            }
            p.ClearTimer = 0f;
            // 지력이 높을수록 큰 의심 없이 움직여 노출 누적이 느림
            float exposureRate = _intel >= 90 ? 0.35f
                : _intel >= 80 ? 0.55f
                : _intel >= 70 ? 0.75f : 1f;
            p.Exposure += dt * exposureRate;

            if (_alarm)
            {
                // 경보 중에는 1초 노출로 이 순찰도 추격 합류
                if (p.Exposure >= 1f) p.Alerted = true;
                return;
            }
            // 변복 유효 구간: 건물별 변복은 그 건물 구역에서만,
            // 순찰병복은 거리와 해당 건물 구역에서 통합니다.
            bool disguiseValid = _uniformDisguise
                ? (!_inBuildingZone ||
                   (_zoneBuilding != null &&
                    _zoneBuilding.Kind == _disguise))
                : _inBuildingZone;
            if (!disguiseValid)
            {
                // 거리(또는 옷과 다른 건물 구역)에서 1초 이상
                // 노출 → 빨간 경보, 주변 몰려옴
                if (p.Exposure >= 1f)
                    RaiseAlarm(p, L.Get("spy_inf_spotted_street"));
                return;
            }
            // 변복이 통하는 구간
            if (p.Exposure < 2f) return;
            if (!p.Talked)
            {
                p.Talked = true;
                p.Exposure = 0f;
                p.PauseTimer = Math.Max(p.PauseTimer, 2.2f);
                _status.text = L.F("spy_inf_excuse_status",
                    DisguiseName());
                if (_executor != null)
                    DialogueScroll.Show(_root,
                        new List<DialogueLine>
                        {
                            new DialogueLine(L.Get("spy_inf_patrol"),
                                L.Get("spy_inf_who"), null),
                            new DialogueLine(_executor, ExcuseLine()),
                        });
            }
            else if (!p.Suspicious)
            {
                // 같은 순찰자에게 또 걸림: 같은 대사 + 빨간 의심
                p.Suspicious = true;
                p.Exposure = 0f;
                p.PauseTimer = Math.Max(p.PauseTimer, 1.6f);
                _status.text = L.Get("spy_inf_suspicious");
                SoundManager.Ensure().PlaySfx("tick");
                if (_executor != null)
                    DialogueScroll.Show(_root,
                        new List<DialogueLine>
                        {
                            new DialogueLine(L.Get("spy_inf_patrol"),
                                L.Get("spy_inf_who_again"), null),
                            new DialogueLine(_executor, ExcuseLine()),
                        });
            }
            else if (p.Exposure >= 2f)
            {
                // 의심 단계에서 2초 더 버티면 경보
                RaiseAlarm(p, L.Get("spy_inf_suspicion_alarm"));
            }
        }

        private void MovePatrol(Patrol p, bool seesPlayer, float dt)
        {
            float security = _cs != null ? _cs.Security : 50;
            if (p.Alerted)
            {
                Vector2 to = _playerPos - p.Pos;
                if (to.magnitude > 34f)
                {
                    p.Facing = to.normalized;
                    float speed = (168f + security * 0.35f) *
                                  p.SpeedJitter;
                    p.Pos += p.Facing * speed * dt;
                }
                else if (to.magnitude > 1f)
                    p.Facing = to.normalized;
                return;
            }
            if (p.Suspicious && seesPlayer)
            {
                // 의심 단계: 플레이어를 주시하며 천천히 접근
                Vector2 to = _playerPos - p.Pos;
                if (to.magnitude > 70f)
                {
                    p.Facing = to.normalized;
                    p.Pos += p.Facing * (_redAlert ? 98f : 62f) * dt;
                }
                else if (to.magnitude > 1f)
                    p.Facing = to.normalized;
                return;
            }
            if (p.PauseTimer > 0f)
            {
                p.PauseTimer -= dt;
                // 멈춰서 좌우를 살핌
                float sway = Mathf.Sin(Time.time * 1.6f +
                                       p.SpeedJitter * 10f) * 0.6f;
                Vector2 baseDir = p.Facing;
                float ang = Mathf.Atan2(baseDir.y, baseDir.x) + sway;
                p.Facing = new Vector2(Mathf.Cos(ang),
                    Mathf.Sin(ang));
                return;
            }
            Vector2 target = p.Waypoints[p.WaypointIndex];
            Vector2 delta = target - p.Pos;
            if (delta.magnitude < 14f)
            {
                p.WaypointIndex =
                    (p.WaypointIndex + 1) % p.Waypoints.Count;
                p.PauseTimer = _redAlert
                    ? 0.25f + (float)_rng.NextDouble() * 0.35f
                    : 0.9f + (float)_rng.NextDouble() * 1.1f;
                return;
            }
            p.Facing = delta.normalized;
            // 빨간 경계: 순찰 속도 1.5배
            float patrolSpeed = (86f + security * 0.30f) *
                                p.SpeedJitter *
                                (_redAlert ? 1.5f : 1f);
            p.Pos += p.Facing * patrolSpeed * dt;
        }

        private void RefreshPatrolVisual(Patrol p)
        {
            Place(p.Root, p.Pos.x, p.Pos.y, 40, 40);
            float ang = Mathf.Atan2(p.Facing.y, p.Facing.x) *
                        Mathf.Rad2Deg;
            p.Cone.localRotation = Quaternion.Euler(0, 0, ang);
            Place(p.Cone, p.Pos.x, p.Pos.y, ConeRange,
                ConeRange * 1.25f);
            p.Cone.pivot = new Vector2(0f, 0.5f);
            Color coneColor;
            if (p.Alerted)
                coneColor = new Color(1f, 0.22f, 0.18f, 0.42f);
            else if (_redAlert)
                coneColor = new Color(1f, 0.32f, 0.22f, 0.38f);
            else if (p.Suspicious)
                coneColor = new Color(1f, 0.30f, 0.20f, 0.38f);
            else if (p.Exposure > 0.05f)
                coneColor = Color.Lerp(
                    new Color(1f, 0.9f, 0.45f, 0.30f),
                    new Color(1f, 0.45f, 0.15f, 0.42f),
                    Mathf.Clamp01(p.Exposure / 2f));
            else
                coneColor = new Color(1f, 0.9f, 0.45f, 0.28f);
            if (p.ConeImage != null) p.ConeImage.color = coneColor;
            if (p.Mark != null)
                p.Mark.text = p.Alerted || _redAlert ? "!"
                    : p.Suspicious ? "?"
                    : p.Exposure > 0.4f ? "?" : "";
            if (p.BodyImage != null)
                p.BodyImage.color = p.Alerted
                    ? new Color(0.72f, 0.28f, 0.25f)
                    : _redAlert
                        ? new Color(0.62f, 0.34f, 0.34f)
                        : new Color(0.30f, 0.38f, 0.62f);
        }

        /// <summary>시체 발견 시 빨간 경계 상태 진입: 10초간
        /// 건물 주변 순찰 병력 증가·속도 상승. 경계 중 발각되면
        /// UpdateExposure에서 바로 경보(몰려옴+그물)로 넘어갑니다.
        /// 또 다른 시체가 발견되면 타이머가 10초로 갱신됩니다.</summary>
        private void EnterRedAlert(Patrol finder)
        {
            if (_phase != Phase.Playing || _alarm) return;
            bool first = !_redAlert;
            _redAlert = true;
            _redAlertTimer = 10f;
            _pendingRedAlertSpawns = true;
            // 발견한 순찰자는 잠시 멈춰 주변을 살핌
            finder.PauseTimer = Math.Max(finder.PauseTimer, 1.2f);
            _status.text = L.Get("spy_inf_corpse_found");
            SoundManager.Ensure().PlaySfx("tick");
            MinigameFx.Flash(_root,
                new Color(1f, 0.30f, 0.22f, 0.28f), 0.30f);
            if (first && _executor != null)
                DialogueScroll.Show(_root,
                    new List<DialogueLine>
                    {
                        new DialogueLine(L.Get("spy_inf_patrol"),
                            L.Get("spy_inf_red_alert_line"), null),
                        new DialogueLine(_executor,
                            L.Get("spy_inf_red_alert_self")),
                    });
        }

        private void SpawnRedAlertPatrols()
        {
            // 건물마다 순찰 1명씩 추가 (누적 상한 6명, 경계가
            // 끝나도 일반 순찰로 남습니다)
            foreach (Building home in _buildings)
            {
                if (_redAlertSpawns >= 6) break;
                _redAlertSpawns++;
                Patrol p = AddPatrol(home);
                p.Pos = home.Pos + new Vector2(
                    (_rng.Next(2) == 0 ? -1 : 1) *
                    (home.Size.x / 2f + 30),
                    -home.Size.y / 2f - 30);
                p.Facing = Vector2.down;
                RefreshPatrolVisual(p);
                MinigameFx.Burst(_arena, p.Pos,
                    new Color(1f, 0.45f, 0.35f), 10, 170f);
            }
        }

        private void UpdateRedAlert(float dt)
        {
            if (!_redAlert || _alarm) return;
            _redAlertTimer -= dt;
            if (_redAlertTimer > 0f) return;
            // 10초 경과: 일반 순찰로 복귀
            _redAlert = false;
            _redAlertTimer = 0f;
            foreach (Patrol p in _patrols)
            {
                if (p.Dead || p.Alerted) continue;
                p.Exposure = 0f;
                p.Suspicious = false;
                RefreshPatrolVisual(p);
            }
            _status.text = L.Get("spy_inf_red_alert_end");
        }

        private void RaiseAlarm(Patrol source, string reason)
        {
            if (_phase != Phase.Playing) return;
            bool first = !_alarm;
            _alarm = true;
            _redAlert = false;
            _redAlertTimer = 0f;
            source.Alerted = true;
            source.Suspicious = false;
            // 주변 순찰이 몰려옴
            foreach (Patrol p in _patrols)
            {
                if (p.Dead || p.Alerted) continue;
                if (Vector2.Distance(p.Pos, _playerPos) < 430f)
                    p.Alerted = true;
            }
            _status.text = reason;
            if (first)
            {
                SoundManager.Ensure().PlaySfx("clunk");
                RealFx.Shake(_arena, 7f, 0.4f);
                MinigameFx.Flash(_root,
                    new Color(1f, 0.25f, 0.2f, 0.35f), 0.35f);
                if (_executor != null)
                    DialogueScroll.Show(_root,
                        new List<DialogueLine>
                        {
                            new DialogueLine(_executor,
                                L.Get("spy_inf_alarm_line")),
                        });
            }
        }

        private void UpdateAlarm(float dt)
        {
            if (!_alarm) return;
            _alarmTime += dt;
            // 시간이 지날수록 건물에서 추가 순찰이 나와 추격
            int due = (int)(_alarmTime / 12f);
            if (due > _reinforcements && _reinforcements < 6)
            {
                _reinforcements++;
                Building home = _buildings[
                    _rng.Next(_buildings.Count)];
                Patrol p = AddPatrol(home);
                p.Pos = home.Pos + new Vector2(0,
                    -home.Size.y / 2f - 34);
                p.Alerted = true;
                _status.text = L.Get("spy_inf_reinforcement");
                SoundManager.Ensure().PlaySfx("tick");
            }
        }

        private void TryThrowNets(float dt)
        {
            // 순찰 2명 이상 모이면 뒷병력이 그물 발사
            var alerted = new List<Patrol>();
            foreach (Patrol p in _patrols)
                if (!p.Dead && p.Alerted) alerted.Add(p);
            if (alerted.Count < 2) return;
            alerted.Sort((a, b) =>
                Vector2.Distance(a.Pos, _playerPos).CompareTo(
                    Vector2.Distance(b.Pos, _playerPos)));
            for (int i = 1; i < alerted.Count; i++)
            {
                Patrol p = alerted[i]; // 뒷병력부터
                float dist = Vector2.Distance(p.Pos, _playerPos);
                if (p.NetCooldown > 0f || dist < 120f ||
                    dist > 380f) continue;
                p.NetCooldown = 3.6f;
                Vector2 aim = _playerPos +
                    _playerFacing * 26f; // 이동 방향 예측 조준
                Vector2 vel = (aim - p.Pos).normalized * 345f;
                RectTransform root = UiFactory.CreatePanel(_arena,
                    "Net", new Color(0.92f, 0.88f, 0.72f, 0.95f));
                Image img = root.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = MinigameFx.RingSprite();
                    img.raycastTarget = false;
                }
                Place(root, p.Pos.x, p.Pos.y, 54, 54);
                _nets.Add(new Net
                {
                    Pos = p.Pos, Vel = vel, Root = root, Life = 1.6f,
                });
                _status.text = L.Get("spy_inf_net_thrown");
                SoundManager.Ensure().PlaySfx("whoosh");
                break; // 한 번에 하나씩
            }
        }

        private void UpdateNets(float dt)
        {
            for (int i = _nets.Count - 1; i >= 0; i--)
            {
                Net net = _nets[i];
                net.Life -= dt;
                net.Pos += net.Vel * dt;
                Place(net.Root, net.Pos.x, net.Pos.y, 54, 54);
                net.Root.localRotation = Quaternion.Euler(0, 0,
                    Time.time * 540f);
                if (Vector2.Distance(net.Pos, _playerPos) < 30f)
                {
                    Captured();
                    return;
                }
                if (net.Life <= 0f ||
                    Mathf.Abs(net.Pos.x) > ArenaW / 2f ||
                    Mathf.Abs(net.Pos.y) > ArenaH / 2f)
                {
                    Destroy(net.Root.gameObject);
                    _nets.RemoveAt(i);
                }
            }
        }

        private void Attack()
        {
            _attackCooldown = Math.Max(0.28f, 0.55f - _might * 0.0025f);
            RealFx.SlashArc(_arena,
                _playerPos + _playerFacing * 34f,
                Mathf.Atan2(_playerFacing.y, _playerFacing.x) *
                Mathf.Rad2Deg, new Color(0.9f, 0.95f, 1f, 0.9f),
                130f);
            SoundManager.Ensure().PlaySfx("whoosh");
            Patrol best = null;
            float bestDist = AttackRange();
            foreach (Patrol p in _patrols)
            {
                if (p.Dead) continue;
                Vector2 to = p.Pos - _playerPos;
                float dist = to.magnitude;
                if (dist > bestDist) continue;
                if (Vector2.Angle(_playerFacing, to) > 62f) continue;
                best = p;
                bestDist = dist;
            }
            if (best == null) return;
            // 뒤에서 급습: 무력이 높으면 옆에서 노려도 조용히 처치
            bool fromBehind = IsAmbushAngle(best);
            KillPatrol(best);
            if (fromBehind)
            {
                _status.text = L.Get("spy_inf_silent_kill");
                SoundManager.Ensure().PlaySfx("thud");
            }
            else
            {
                // 무기가 맞닿음: 발각 확률 높음
                int detectChance = Math.Max(35, 88 - _might / 3);
                if (_rng.Next(100) < detectChance)
                    RaiseAlarm(best, L.Get("spy_inf_clash_alarm"));
                else
                {
                    _status.text = L.Get("spy_inf_clash_lucky");
                    foreach (Patrol p in _patrols)
                        if (!p.Dead && !p.Alerted &&
                            Vector2.Distance(p.Pos, _playerPos) < 300f)
                            p.Suspicious = true;
                }
            }
        }

        private void KillPatrol(Patrol p)
        {
            p.Dead = true;
            _kills++;
            var corpse = new Corpse { Pos = p.Pos, PatrolRef = p };
            _corpses.Add(corpse);
            if (p.Cone != null) p.Cone.gameObject.SetActive(false);
            if (p.BodyImage != null)
                p.BodyImage.color = new Color(0.35f, 0.32f, 0.32f);
            if (p.Mark != null) p.Mark.text = "✚";
            p.Root.localRotation = Quaternion.Euler(0, 0, 90);
            MinigameFx.Burst(_arena, p.Pos,
                new Color(0.85f, 0.35f, 0.30f), 14, 200f);
            CreateCorpseIcon(corpse);
        }

        /// <summary>시체 위 아이콘: 옷 있으면 옷 줍기, 옷 벗은
        /// 시체는 들쳐업기. 클릭하거나 가까이서 E 키.</summary>
        private void CreateCorpseIcon(Corpse corpse)
        {
            Corpse captured = corpse;
            Button icon = UiFactory.CreateButton(_arena, "CorpseIcon",
                "", 16, new Color(0.16f, 0.20f, 0.30f, 0.94f),
                () =>
                {
                    if (_phase != Phase.Playing) return;
                    if (Vector2.Distance(_playerPos, captured.Pos) >
                        110f)
                    {
                        _status.text =
                            L.Get("spy_inf_corpse_too_far");
                        return;
                    }
                    UseCorpse(captured);
                });
            corpse.IconRoot = icon.GetComponent<RectTransform>();
            corpse.IconLabel = icon.GetComponentInChildren<Text>();
            RefreshCorpseIcon(corpse);
        }

        private void RefreshCorpseIcon(Corpse corpse)
        {
            if (corpse.IconRoot == null) return;
            corpse.IconRoot.gameObject.SetActive(!corpse.Carried);
            if (corpse.IconLabel != null)
                corpse.IconLabel.text = corpse.HasClothes
                    ? L.Get("spy_inf_pick_clothes")
                    : L.Get("spy_inf_carry_body");
            Place(corpse.IconRoot, corpse.Pos.x, corpse.Pos.y + 46,
                132, 38);
            corpse.IconRoot.SetAsLastSibling();
        }

        private void InteractCorpse()
        {
            Corpse best = null;
            float bestDist = 78f;
            foreach (Corpse corpse in _corpses)
            {
                if (corpse.Carried) continue;
                float dist = Vector2.Distance(_playerPos, corpse.Pos);
                if (dist < bestDist)
                {
                    best = corpse;
                    bestDist = dist;
                }
            }
            if (best != null) UseCorpse(best);
        }

        private void UseCorpse(Corpse corpse)
        {
            if (corpse.HasClothes)
            {
                // 그 옷으로 변복: 순찰병 소속 건물 복장
                corpse.HasClothes = false;
                if (corpse.PatrolRef != null &&
                    corpse.PatrolRef.Home != null)
                    _disguise = corpse.PatrolRef.Home.Kind;
                _uniformDisguise = true;
                RefreshDisguiseLabel();
                if (corpse.PatrolRef != null &&
                    corpse.PatrolRef.BodyImage != null)
                    corpse.PatrolRef.BodyImage.color =
                        new Color(0.78f, 0.72f, 0.66f); // 옷 벗은 시체
                _status.text = L.F("spy_inf_uniform_worn",
                    DisguiseName());
                SoundManager.Ensure().PlaySfx("tick");
                MinigameFx.Burst(_arena, _playerPos,
                    new Color(0.55f, 0.75f, 1f), 12, 180f);
                RefreshCorpseIcon(corpse);
            }
            else if (_carrying == null)
            {
                // 옷 벗은 시체 들쳐업기 (이동 느려짐)
                _carrying = corpse;
                corpse.Carried = true;
                corpse.Concealed = false;
                _status.text = L.Get("spy_inf_carrying");
                SoundManager.Ensure().PlaySfx("thud");
                RefreshCorpseIcon(corpse);
            }
        }

        private void UpdateCorpses()
        {
            if (_carrying == null) return;
            _carrying.Pos = _playerPos - _playerFacing * 36f;
            if (_carrying.PatrolRef != null)
                Place(_carrying.PatrolRef.Root, _carrying.Pos.x,
                    _carrying.Pos.y, 40, 40);
        }

        /// <summary>순찰 경로(건물 주변 웨이포인트 루트) 위인지.</summary>
        private bool OnPatrolRoute(Vector2 pos)
        {
            foreach (Patrol p in _patrols)
            {
                if (p.Waypoints.Count < 2) continue;
                for (int i = 0; i < p.Waypoints.Count; i++)
                {
                    Vector2 a = p.Waypoints[i];
                    Vector2 b = p.Waypoints[
                        (i + 1) % p.Waypoints.Count];
                    if (DistanceToSegment(pos, a, b) <= 46f)
                        return true;
                }
            }
            return false;
        }

        private static float DistanceToSegment(Vector2 point,
            Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = Vector2.Dot(ab, ab);
            float t = lenSq < 0.01f ? 0f
                : Mathf.Clamp01(Vector2.Dot(point - a, ab) / lenSq);
            return Vector2.Distance(point, a + ab * t);
        }

        private void DropCorpse()
        {
            if (_carrying == null) return;
            Corpse corpse = _carrying;
            _carrying = null;
            corpse.Carried = false;
            corpse.Pos = _playerPos + _playerFacing * 40f;
            corpse.Pos.x = Mathf.Clamp(corpse.Pos.x,
                -ArenaW / 2f + 26, ArenaW / 2f - 26);
            corpse.Pos.y = Mathf.Clamp(corpse.Pos.y,
                -ArenaH / 2f + 26, ArenaH / 2f - 26);
            if (corpse.PatrolRef != null)
                Place(corpse.PatrolRef.Root, corpse.Pos.x,
                    corpse.Pos.y, 40, 40);
            if (OnPatrolRoute(corpse.Pos))
            {
                // 순찰 경로 위: 순찰병력이 발견하면 경계 상태
                corpse.Concealed = false;
                corpse.Discovered = false;
                _status.text = L.Get("spy_inf_dropped_route");
            }
            else
            {
                // 순찰 경로 아닌 곳: 발견되지 않음
                corpse.Concealed = true;
                _status.text = L.Get("spy_inf_dropped_hidden");
            }
            SoundManager.Ensure().PlaySfx("thud");
            RefreshCorpseIcon(corpse);
        }

        private void CheckExit()
        {
            if (_phase != Phase.Playing || _exitArmTimer < 2f) return;
            if (Vector2.Distance(_playerPos, _exitPos) > 58f) return;
            // 도시 밖으로 탈출: 획득 정보로 정산
            Finish(false);
        }

        private void Captured()
        {
            if (_phase != Phase.Playing) return;
            _status.text = L.Get("spy_inf_captured");
            RealFx.Shake(_arena, 9f, 0.5f);
            SoundManager.Ensure().PlaySfx("clunk");
            Finish(true);
        }

        // -------------------------------------------------- 정산

        private bool DoneOf(BuildingKind kind)
        {
            foreach (Building b in _buildings)
                if (b.Kind == kind) return b.Done;
            return false;
        }

        private int DoneCount()
        {
            int n = 0;
            foreach (Building b in _buildings) if (b.Done) n++;
            return n;
        }

        private void PassAuto()
        {
            if (_applied || _phase == Phase.Done) return;
            _applied = true;
            _phase = Phase.Done;
            string msg = _state.ApplySpyInfiltrationResult(
                _state.PlayerFactionId, _targetFactionId, _city.id,
                false, false, false, false, 0, true, _rng);
            ShowResult(msg);
        }

        private void Finish(bool caught)
        {
            if (_applied) return;
            _applied = true;
            _phase = Phase.Done;
            string msg = _state.ApplySpyInfiltrationResult(
                _state.PlayerFactionId, _targetFactionId, _city.id,
                DoneOf(BuildingKind.Farm),
                DoneOf(BuildingKind.Market),
                DoneOf(BuildingKind.Office),
                caught, _kills, false, _rng);
            ShowResult(msg);
        }

        private void ShowResult(string msg)
        {
            _resultMsg = msg;
            if (_introPanel != null)
                _introPanel.gameObject.SetActive(false);
            if (_passButton != null)
                _passButton.gameObject.SetActive(false);
            RectTransform panel = UiFactory.CreatePanel(_root,
                "Result", new Color(0.08f, 0.09f, 0.14f, 0.96f));
            Place(panel, 0, -20, 860, 400);
            var lines = new List<string>();
            foreach (Building b in _buildings)
                if (b.Done) lines.Add("✔ " + b.InfoText);
            Text desc = UiFactory.CreateText(panel, "Desc",
                (msg ?? L.Get("spy_cannot")) +
                (lines.Count > 0
                    ? "\n\n" + string.Join("\n", lines.ToArray())
                    : ""),
                18, UiFactory.TextMain, TextAnchor.UpperLeft);
            Place(desc.rectTransform, 0, 70, 780, 260);
            Button ok = UiFactory.CreateButton(panel, "Ok",
                L.Get("confirm"), 21, UiFactory.Accent,
                () => Close(_resultMsg));
            Place(ok.GetComponent<RectTransform>(), 0, -150,
                320, 54);
            _status.text = msg ?? L.Get("spy_cannot");
        }

        /// <summary>뒤로: 시작 전이면 취소, 진행 중이면 현재 획득
        /// 정보로 탈출 정산합니다.</summary>
        private void OnBack()
        {
            if (_phase == Phase.Done)
            {
                Close(_resultMsg);
                return;
            }
            if (_phase == Phase.Intro)
            {
                Close(null);
                return;
            }
            Finish(false);
        }

        private void Close(string msg)
        {
            if (_onComplete != null) _onComplete(msg);
            UiTransitions.PopOutAndDestroy(gameObject);
        }

        private void RefreshHud()
        {
            if (_hud == null) return;
            string checks = "";
            foreach (Building b in _buildings)
            {
                string name = b.Kind == BuildingKind.Farm
                    ? L.Get("spy_inf_farm")
                    : b.Kind == BuildingKind.Market
                        ? L.Get("spy_inf_market")
                        : _isCapital ? L.Get("spy_inf_palace")
                                     : L.Get("spy_inf_office");
                checks += (b.Done ? "✔" : "○") + name + "  ";
            }
            _hud.text = L.F("spy_inf_hud",
                _executor != null ? L.Name(_executor) : "-",
                _intel, DisguiseName() +
                    (_carrying != null
                        ? " · " + L.Get("spy_inf_carrying_short")
                        : ""), checks,
                _alarm ? L.Get("spy_inf_alarm_on")
                       : _redAlert
                           ? L.F("spy_inf_red_alert_hud",
                                 (int)Math.Ceiling(_redAlertTimer))
                           : L.Get("spy_inf_alarm_off"));
            _hud.color = _alarm || _redAlert
                ? new Color(1f, 0.55f, 0.45f) : UiFactory.TextMain;
        }

        private static Sprite ConeSprite()
        {
            if (_coneSprite != null) return _coneSprite;
            const int w = 256;
            const int h = 320;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32,
                false);
            // 꼭짓점(왼쪽 중앙)에서 오른쪽으로 퍼지는 부채꼴.
            // 거리에 따라 옅어지는 손전등 그라데이션.
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x;
                float dy = y - h / 2f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(Mathf.Abs(dy),
                    Mathf.Max(1f, dx)) * Mathf.Rad2Deg;
                float a = 0f;
                if (angle <= ConeHalfAngle && dist <= w)
                {
                    float radial = 1f - dist / w;
                    float edge = 1f - angle / ConeHalfAngle;
                    a = Mathf.Clamp01(radial * 1.15f) *
                        (0.35f + 0.65f * edge);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            _coneSprite = Sprite.Create(tex, new Rect(0, 0, w, h),
                new Vector2(0f, 0.5f));
            return _coneSprite;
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
