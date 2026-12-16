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
    /// 들어가 농지→상가→관청/궁전 순차로 건물에 2초 머물러
    /// 정보를 획득하고 도시 밖 출구로 탈출합니다. 앞 건물을
    /// 완료해야 다음 건물이 열리며, 난이도는 농지가 가장 쉽고
    /// 상가, 관청/궁전 순으로 올라갑니다(순찰 추가 배정 순서,
    /// 감시 범위·노출 누적·변명 엄격도 차등). 정보 단계는
    /// 농지=1, +상가=2, +관청=3, 전부+탈출=4입니다.
    ///
    /// - 건물 배치/크기는 도시 중요도·지형·발전도(개간/상업 수치)에
    ///   따라 달라지고, 건물마다 순찰병이 부채꼴 감시범위(손전등)를
    ///   비추며 돕니다.
    /// - 거리에서 감시범위에 1초 이상 노출되면 빨간 경보가 울려
    ///   주변 순찰이 몰려옵니다. 순찰 2명 이상 모이면 뒷병력이
    ///   그물을 던지고, 맞으면 포로가 됩니다. 경보 중에는 시간이
    ///   지날수록 건물에서 추가 순찰이 나와 출구까지 추격합니다.
    /// - 지력 100: 아무도 의심하지 않습니다. 순찰 감시·대사·
    ///   경계·추격·그물이 전부 무효라 건물 중심 2초 조사와
    ///   탈출만 하면 임무 완수입니다. 지력 95~99: 건물별 둘러대기 대사를
    ///   여러 개 준비해 같은 순찰자에게 3번까지 적당히
    ///   둘러대기에 성공하고, 4번째부터 빨간 의심 단계가 됩니다.
    ///   지력 95 미만: 건물별 변복(농사꾼/장사꾼/관청호위병)
    ///   변명이 같은 순찰자에게 1번만 통하고, 또 2초 걸리면
    ///   같은 대사를 하며 의심 단계가 됩니다. 범위를 벗어나면
    ///   정상 색으로 돌아오고, 의심 단계에서 더 버티면 경보가
    ///   울립니다. 둘러대기 횟수는 순찰자별로 누적됩니다.
    /// - 무력: 실패해도 잡힐 확률을 낮추는 역할입니다.
    ///   이동/추격 탈출 속도와 그물 조준·판정 회피, 접촉
    ///   감속 저항이 무력에 비례해 단계적으로 좋아지고,
    ///   무력 95+는 순찰 추격 속도(최대 약 233)보다 훨씬
    ///   빠르게 이동해 거의 잡히지 않습니다. 자동에서는
    ///   발각 시 포로 확률이 무력에 반비례합니다
    ///   (무력 100 약 0%, 무력 0은 높음).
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
    ///   옷을 빼앗아 변복하고 시체를 치우면 지력이 높은
    ///   것처럼 의심을 늦추며 임무를 완수할 수 있습니다.
    ///   공격 범위·
    ///   쿨다운·이동/운반 속도와 급습 타이밍 표시가 무력에
    ///   비례하고, 무력 95+면 순찰보다 빨라 거의 잡히지
    ///   않습니다.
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
        // 순찰 총량이 많을수록 부채꼴을 줄여 겹침으로 인한
        // 진입 불가 구간을 방지 (총량 상한 6, CityQuarterView)
        private float ConeRange
        {
            get
            {
                int n = _layout != null ? _layout.PatrolCount : 3;
                return n >= 6 ? 175f : n >= 5 ? 185f : 195f;
            }
        }
        // 경계·경보 증원을 합쳐도 동시 순찰 총량 상한
        private const int MaxPatrolsAlive = 9;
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
            public Text Lock;
            public Text NameLabel;
            public RectTransform ProgressBar;
            public float Dwell;
            public bool Done;
            public List<Vector2> Route; // 쿼터뷰 템플릿 순찰경로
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
            public int ExcuseCount;     // 이 순찰자에게 둘러댄 횟수
            public bool Suspicious;     // 빨간 의심 단계
            public bool Alerted;        // 경보 추격 중
            public bool Dead;
            public float CorpseSeen;    // 시체 발견 누적
            public float NetCooldown;
            public float SpeedJitter;
            public List<Vector2> Path = new List<Vector2>();
            public float PathTimer;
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
        // 지력 100: 아무도 의심하지 않음 — 감시/대사/경계/
        // 추격/그물 전부 무효, 조사와 탈출만 하면 됩니다.
        private bool PerfectIntel { get { return _intel >= 100; } }
        private Text _ambushPrompt;
        private bool _isCapital;
        private Phase _phase = Phase.Intro;
        private bool _applied;
        private bool _retryUsed; // 사병 재도전은 임무당 1회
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

        private CityQuarterLayout _layout;
        private RectTransform _root;
        private RectTransform _arena;
        private Text _hud;
        private Text _status;
        private RectTransform _introPanel;
        private Button _passButton;
        // 오토/패스: 완료율 스탑와치 + 클릭 엿보기(실제 잠입 AI)
        private bool _auto;
        private bool _autoPeek;
        private bool _autoFlee;
        private float _autoElapsed;
        private int _autoPlannedBuildings = 3;
        private bool _autoDangerRealized;
        private bool _autoCaughtPlanned; // 발각 시 포로 판정
        private float _autoFleeTime;
        private bool _hasHorse;      // 명마 소지: 포획 무효
        private string _horseName = "";
        private float _horseDashTimer; // 명마 탈출 질주
        private float _horseCallCooldown;
        private float _horseRunTimer = -1f; // 말 달려오는 중
        private Vector2 _horseFrom;
        private RectTransform _horseToken;
        private Text _horseTokenLabel;
        private RectTransform _autoPanel;
        private Text _autoPercent;
        private Text _autoWatch;
        private RectTransform _autoBarFill;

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
                ? _state.ManualStat(_executor, "intelligence") : 40;
            _might = _executor != null
                ? _state.ManualStat(_executor, "might") : 50;
            ItemDef horse = _executor != null
                ? OfficerLife.HorseOf(_state, _executor.id) : null;
            _hasHorse = horse != null;
            _horseName = horse != null
                ? (L.IsEnglish ? horse.NameEn : horse.NameKo) : "";
            if (_hasHorse && string.IsNullOrEmpty(_horseName))
                _horseName = L.Get("life_kind_horse");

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
            // 전 도시 공용 쿼터뷰 템플릿: 지형/수치로 결정되는
            // 건물 배치 위에 잠입 구역(농지·상가·관청)을 얹습니다.
            CityQuarterLayout layout = CityQuarterView.Generate(
                _city, _cs, _isCapital);
            _layout = layout;
            CityQuarterView.Render(_arena, layout,
                new CityQuarterView.RenderOptions
                {
                    // 계략·첩보 타국 미션: 도시 명령 UI 금지.
                    // 조사 구역·순찰·탈출 표현만 사용합니다.
                    Mode = QuarterMode.SpyMission,
                    Night = false, // 첩보도 낮밤 구분 없이 계속 낮으로 표시
                    ShowLabels = false,
                    Month = _state.Month,
                    ShowPatrolRoutes = _intel >= 70,
                });
            BuildBuildings(layout);
            RefreshLocks();
            BuildExit();
            BuildPatrols();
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

        private void BuildBuildings(CityQuarterLayout layout)
        {
            // 건물 위치·크기·세부 개수는 쿼터뷰 템플릿이 결정합니다.
            // 여기서는 조사 구역(중심점·진행바·체크)만 얹습니다.
            QuarterBuildingLayout farm =
                layout.Find(QuarterBuilding.Farm);
            QuarterBuildingLayout shops =
                layout.Find(QuarterBuilding.Shops);
            QuarterBuildingLayout office =
                layout.Find(QuarterBuilding.Office);
            AddBuilding(BuildingKind.Farm, farm.Pos, farm.Size)
                .Route = farm.PatrolRoute;
            AddBuilding(BuildingKind.Market, shops.Pos, shops.Size)
                .Route = shops.PatrolRoute;
            Building officeBuilding = AddBuilding(
                BuildingKind.Office, office.Pos, office.Size);
            officeBuilding.Route = office.PatrolRoute;
            if (_isCapital)
            {
                RectTransform flag = UiFactory.CreatePanel(
                    officeBuilding.Root, "Flag", Color.white);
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
            _exitPos = layout.GatePos;
        }

        private Building AddBuilding(BuildingKind kind, Vector2 pos,
            Vector2 size)
        {
            RectTransform root = UiFactory.CreatePanel(_arena,
                "Building_" + kind,
                kind == BuildingKind.Farm
                    ? new Color(0.22f, 0.34f, 0.17f, 0.30f)
                    : kind == BuildingKind.Market
                        ? new Color(0.36f, 0.27f, 0.18f, 0.30f)
                        : new Color(0.30f, 0.27f, 0.34f, 0.30f));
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
            // 순차 잠금 표시: 앞 건물 완료 전에는 🔒
            Text lockLabel = UiFactory.CreateText(root, "Lock",
                "🔒", 40, new Color(1f, 0.85f, 0.4f),
                TextAnchor.MiddleCenter);
            Place(lockLabel.rectTransform, 0, 8, 80, 64);
            lockLabel.gameObject.SetActive(false);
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
                Lock = lockLabel, NameLabel = name,
            };
            _buildings.Add(b);
            return b;
        }

        private void BuildExit()
        {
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
            // 발전도별 배정(건물당 1~2명, 총량 상한 6)은
            // CityQuarterView.PatrolPlan이 결정합니다. 같은 건물
            // 순찰 2명은 루프 위상을 반 바퀴 어긋나게 배치해
            // 부채꼴이 한곳에 겹치지 않게 합니다.
            foreach (Building b in _buildings)
            {
                int count = b.Kind == BuildingKind.Farm
                    ? _layout.PatrolFarm
                    : b.Kind == BuildingKind.Market
                        ? _layout.PatrolShops
                        : _layout.PatrolOffice;
                for (int i = 0; i < count; i++)
                    AddPatrol(b, count > 1
                        ? (float)i / count : 0f);
            }
        }

        private int AlivePatrols()
        {
            int n = 0;
            foreach (Patrol p in _patrols)
                if (!p.Dead) n++;
            return n;
        }

        private Patrol AddPatrol(Building home,
            float phase = -1f)
        {
            Patrol p = new Patrol
            {
                Home = home,
                SpeedJitter = 0.9f + (float)_rng.NextDouble() * 0.25f,
                NetCooldown = 2f + (float)_rng.NextDouble() * 2f,
            };
            if (home.Route != null && home.Route.Count > 0)
                p.Waypoints.AddRange(home.Route);
            else
            {
                float hx = home.Size.x / 2f + 46;
                float hy = home.Size.y / 2f + 40;
                p.Waypoints.Add(home.Pos + new Vector2(-hx, -hy));
                p.Waypoints.Add(home.Pos + new Vector2(hx, -hy));
                p.Waypoints.Add(home.Pos + new Vector2(hx, hy));
                p.Waypoints.Add(home.Pos + new Vector2(-hx, hy));
            }
            if (phase >= 0f && p.Waypoints.Count > 1)
            {
                // 루프 둘레 기준 위상 위치에서 시작 (분산 배치)
                float per = 0f;
                for (int i = 0; i < p.Waypoints.Count; i++)
                    per += Vector2.Distance(p.Waypoints[i],
                        p.Waypoints[(i + 1) % p.Waypoints.Count]);
                float dist = phase * per;
                for (int i = 0; i < p.Waypoints.Count; i++)
                {
                    Vector2 a = p.Waypoints[i];
                    Vector2 c = p.Waypoints[
                        (i + 1) % p.Waypoints.Count];
                    float seg = Vector2.Distance(a, c);
                    if (dist <= seg)
                    {
                        p.WaypointIndex =
                            (i + 1) % p.Waypoints.Count;
                        p.Pos = Vector2.Lerp(a, c,
                            seg > 0f ? dist / seg : 0f);
                        p.Facing = seg > 0f
                            ? (c - a) / seg : Vector2.down;
                        break;
                    }
                    dist -= seg;
                }
            }
            else
            {
                p.WaypointIndex = _rng.Next(p.Waypoints.Count);
                p.Pos = p.Waypoints[p.WaypointIndex];
            }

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
            string perks = "";
            if (PerfectIntel)
                perks += "\n" + L.Get("spy_inf_perk_intel100");
            if (_might >= 95)
                perks += "\n" + L.Get("spy_inf_perk_might95");
            // 고지력+고무력: 안 걸리는 이득과 걸려도 안 잡히는
            // 이득이 전부 중첩됩니다 (둘러대기·변복·질주 동시).
            if (_might >= 75 && _intel >= 75)
                perks += "\n" + L.Get("spy_inf_perk_both");
            if (_hasHorse)
                perks += "\n" + L.F("spy_inf_perk_horse",
                    _horseName);
            return L.F("spy_inf_style_header", _might, _intel) +
                   "\n" + style + perks + "\n" +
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
                        : _intel >= 95
                            ? L.Get("spy_inf_perk_intel95")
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

        // ---- 순차 순서/난이도: 농지(쉬움)→상가→관청/궁전(어려움)
        private static int OrderIndex(BuildingKind kind)
        {
            return kind == BuildingKind.Farm ? 0
                : kind == BuildingKind.Market ? 1 : 2;
        }

        private bool IsUnlocked(Building b)
        {
            // 앞 건물을 완료해야 다음 건물이 열립니다.
            foreach (Building other in _buildings)
                if (OrderIndex(other.Kind) <
                        OrderIndex(b.Kind) && !other.Done)
                    return false;
            return true;
        }

        private Building NextTarget()
        {
            Building best = null;
            foreach (Building b in _buildings)
                if (!b.Done && IsUnlocked(b) &&
                    (best == null ||
                     OrderIndex(b.Kind) < OrderIndex(best.Kind)))
                    best = b;
            return best;
        }

        // 현재 정보 단계: 농지=1, +상가=2, +관청=3 (전부+탈출=4)
        private int CurrentInfoLevel()
        {
            int level = 0;
            foreach (BuildingKind kind in new[]
                     { BuildingKind.Farm, BuildingKind.Market,
                       BuildingKind.Office })
            {
                bool done = false;
                foreach (Building b in _buildings)
                    if (b.Kind == kind) done = b.Done;
                if (!done) break;
                level++;
            }
            return level;
        }

        private void RefreshLocks()
        {
            foreach (Building b in _buildings)
            {
                bool locked = !b.Done && !IsUnlocked(b);
                if (b.Lock != null)
                    b.Lock.gameObject.SetActive(locked);
                if (b.NameLabel != null)
                    b.NameLabel.text =
                        (locked ? "🔒 " : "") +
                        BuildingName(b.Kind) +
                        " " + (OrderIndex(b.Kind) + 1) + "/3";
            }
        }

        // 건물 난이도: 감시 범위 배율 (농지 좁게, 관청 넓게)
        private float ConeRangeFor(Patrol p)
        {
            float mul = p.Home == null ? 1f
                : p.Home.Kind == BuildingKind.Farm ? 0.85f
                : p.Home.Kind == BuildingKind.Market ? 1f
                : _isCapital ? 1.18f : 1.12f;
            return ConeRange * mul;
        }

        // 노출 누적 배율: 농지 느리게, 관청 빠르게
        private float ExposureMul(Patrol p)
        {
            return p.Home == null ? 1f
                : p.Home.Kind == BuildingKind.Farm ? 0.75f
                : p.Home.Kind == BuildingKind.Market ? 1f
                : 1.3f;
        }

        // 변명 엄격도: 질문까지 걸리는 노출 시간
        // (농지 너그럽게 2.6초, 상가 2초, 관청/궁전 1.5초)
        private float ExcuseTriggerSeconds(Patrol p)
        {
            float sec = p.Home == null ? 2f
                : p.Home.Kind == BuildingKind.Farm ? 2.6f
                : p.Home.Kind == BuildingKind.Market ? 2f
                : 1.5f;
            // 순찰병복 변복이면 질문까지 더 오래 걸립니다.
            if (_uniformDisguise) sec += 0.8f;
            return sec;
        }

        // 시체를 숨겨 치웠고 발견된 시체가 없으면 변복이
        // 더 오래 통합니다 (무력형이 지력형처럼 완수 가능).
        private bool CorpseCleanupClean
        {
            get
            {
                bool concealed = false;
                foreach (Corpse c in _corpses)
                {
                    if (c.Discovered) return false;
                    if (c.Concealed) concealed = true;
                }
                return concealed;
            }
        }

        private void RefreshDisguiseLabel()
        {
            if (_playerLabel != null)
                _playerLabel.text = "▼ " + DisguiseName();
            if (_playerBody != null)
                _playerBody.color = DisguiseColor();
        }

        // 같은 순찰자에게 둘러대기가 통하는 횟수.
        // 지력 95~99는 대사 풀을 바꿔가며 3번까지 성공하고
        // 4번째부터 의심 단계, 그 아래는 1번만 통합니다.
        // 단, 순찰병복으로 변복했으면 무력형도 2번(무력 70+
        // 이고 시체까지 치웠으면 3번)까지 둘러댈 수 있어
        // 지력이 높은 것처럼 임무 완수가 가능합니다.
        // (지력 100은 궁전호위 변복이라 변명 자체가 불필요)
        private int ExcuseLimit
        {
            get
            {
                int limit = _intel >= 95 ? 3 : 1;
                if (_uniformDisguise)
                    limit = Math.Max(limit,
                        _might >= 70 && CorpseCleanupClean ? 3 : 2);
                return limit;
            }
        }

        // 무력 비례 이동 속도: 도망이 유리해지는 핵심 수치.
        // 달리기 기준 무력 0 약 250, 50 약 304, 70 약 325,
        // 90 약 347, 95+ 약 380 (순찰 추격 최대 약 233).
        private float PlayerMoveSpeed(bool running)
        {
            float might95 = _might >= 95
                ? (running ? 1.08f : 1.16f) : 1f;
            float slow = _slowTimer > 0f
                ? 0.35f + _might * 0.004f : 1f;
            float carry = _carrying != null
                ? 0.40f + _might * 0.004f : 1f;
            float horseDash = _horseDashTimer > 0f ? 1.5f : 1f;
            return (running ? RunSpeed : PlayerSpeed) *
                   (0.82f + _might * 0.0035f) * might95 *
                   slow * carry * horseDash;
        }

        private string ExcuseLine(int index)
        {
            // 건물별 변복에 맞춘 둘러대기 대사 풀.
            // 0번은 기존 지정 대사, 1·2번은 지력 95+용 추가
            // 대사, 3번은 한계(4번째)에서 궁색해지는 대사입니다.
            string kind = _disguise == BuildingKind.Farm
                ? "farm"
                : _disguise == BuildingKind.Market
                    ? "market" : "office";
            int i = Math.Max(0, Math.Min(3, index));
            return L.Get("spy_inf_excuse_" + kind + "_" +
                         (i + 1));
        }

        // -------------------------------------------------- 진행

        private void Update()
        {
            if (_phase != Phase.Playing) return;
            // 두루마리 대사 중에는 잠시 멈춤 (오토는 대사 없이 진행)
            if (!_auto && DialogueScroll.IsOpen) return;
            float dt = Math.Min(Time.deltaTime, 0.05f);
            _playTime += dt;
            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_slowTimer > 0f) _slowTimer -= dt;
            if (_horseDashTimer > 0f) _horseDashTimer -= dt;
            if (_horseCallCooldown > 0f)
                _horseCallCooldown -= dt;
            UpdateHorseCall(dt);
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
            if (_auto)
            {
                _autoElapsed += dt;
                RefreshAutoPanel();
            }
        }

        private void UpdatePlayer(float dt)
        {
            if (_auto)
            {
                UpdateAutoPlayer(dt);
                return;
            }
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
                // 무력이 높을수록 추격에서 도망치기 쉽습니다.
                float speed = PlayerMoveSpeed(running);
                // 건물 충돌: 단단한 건물은 통과 불가 (축 분리 이동이라
                // 벽을 따라 미끄러집니다). 농지·상가·관청 마당은
                // 조사 구역이라 중심점까지 들어갈 수 있습니다.
                Vector2 step = move * speed * dt;
                Vector2 tryX = _playerPos + new Vector2(step.x, 0);
                if (!CityQuarterView.PointInSolid(_layout, tryX, 14f))
                    _playerPos = tryX;
                Vector2 tryY = _playerPos + new Vector2(0, step.y);
                if (!CityQuarterView.PointInSolid(_layout, tryY, 14f))
                    _playerPos = tryY;
                _playerPos.x = Mathf.Clamp(_playerPos.x,
                    -ArenaW / 2f + 30, ArenaW / 2f - 30);
                _playerPos.y = Mathf.Clamp(_playerPos.y,
                    -ArenaH / 2f + 30, ArenaH / 2f - 30);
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
            if (zone != null && !zone.Done && !IsUnlocked(zone))
                _status.text = L.F("spy_inf_locked",
                    BuildingName(zone.Kind),
                    BuildingName(NextTarget() != null
                        ? NextTarget().Kind
                        : BuildingKind.Farm));
            foreach (Building b in _buildings)
            {
                if (b.Done) continue;
                if (zone == b && IsUnlocked(b))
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
            RefreshLocks();
            Building next = NextTarget();
            _status.text = b.InfoText + (next != null
                ? " " + L.F("spy_inf_next_target",
                      BuildingName(next.Kind))
                : " " + L.Get("spy_inf_all_done_escape"));
            MinigameFx.FloatingText(_arena,
                b.Pos + new Vector2(0, b.Size.y / 2f + 44),
                L.Get("spy_inf_info_got"),
                new Color(0.55f, 1f, 0.65f), 26);
            if (!_auto && _executor != null)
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
            if (dist > ConeRangeFor(p) || dist < 1f) return false;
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
                if (!_alarm && !PerfectIntel)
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
                if (!PerfectIntel && !_hasHorse && p.Alerted &&
                    Vector2.Distance(p.Pos, _playerPos) < 38f)
                    _slowTimer = Math.Max(_slowTimer,
                        Math.Max(0.2f, 0.65f - _might * 0.004f));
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
            if (PerfectIntel)
            {
                // 지력 100: 아무도 의심하지 않음. 감시범위·
                // 대사·의심·경보 전부 무효입니다.
                p.Exposure = 0f;
                p.Suspicious = false;
                p.Alerted = false;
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
            // 순찰병복 변복 + 시체 치우기: 의심 누적이 늦어져
            // 무력형도 지력형처럼 조사 시간을 벌 수 있습니다.
            if (_uniformDisguise)
            {
                exposureRate *= 0.55f;
                if (CorpseCleanupClean) exposureRate *= 0.8f;
                if (_inBuildingZone && _zoneBuilding != null &&
                    _zoneBuilding.Kind != _disguise)
                    exposureRate *= 1.6f; // 소속과 다른 건물
            }
            p.Exposure += dt * exposureRate * ExposureMul(p);

            if (_alarm)
            {
                // 경보 중에는 1초 노출로 이 순찰도 추격 합류
                if (p.Exposure >= 1f) p.Alerted = true;
                return;
            }
            // 변복 유효 구간: 건물별 변복은 그 건물 구역에서만,
            // 순찰병복은 거리와 해당 건물 구역에서 통합니다.
            // 순찰병복은 거리와 어느 건물 구역에서든 통하되,
            // 소속과 다른 건물에서는 의심이 더 빨리 쌓입니다.
            bool disguiseValid = _uniformDisguise ||
                                 _inBuildingZone;
            if (!disguiseValid)
            {
                // 거리(또는 옷과 다른 건물 구역)에서 1초 이상
                // 노출 → 빨간 경보, 주변 몰려옴
                if (p.Exposure >= 1f)
                    RaiseAlarm(p, L.Get("spy_inf_spotted_street"));
                return;
            }
            // 변복이 통하는 구간 (건물별 엄격도 차등)
            if (p.Exposure < ExcuseTriggerSeconds(p)) return;
            if (p.ExcuseCount < ExcuseLimit)
            {
                // 둘러대기 성공. 지력 95+는 매번 다른 대사로
                // 같은 순찰자에게 3번까지 통합니다.
                int nth = p.ExcuseCount;
                p.ExcuseCount++;
                p.Exposure = 0f;
                p.PauseTimer = Math.Max(p.PauseTimer, 2.2f);
                _status.text = ExcuseLimit > 1
                    ? L.F("spy_inf_excuse_status_count",
                          DisguiseName(), p.ExcuseCount,
                          ExcuseLimit)
                    : L.F("spy_inf_excuse_status",
                          DisguiseName());
                if (!_auto && _executor != null)
                    DialogueScroll.Show(_root,
                        new List<DialogueLine>
                        {
                            new DialogueLine(L.Get("spy_inf_patrol"),
                                L.Get(nth == 0
                                    ? "spy_inf_who"
                                    : nth == 1
                                        ? "spy_inf_who_again"
                                        : "spy_inf_who_third"),
                                null),
                            new DialogueLine(_executor,
                                ExcuseLine(nth)),
                        });
            }
            else if (!p.Suspicious)
            {
                // 한계 초과(지력 95+는 4번째, 그 아래는 2번째):
                // 빨간 의심 단계. 지력 95 미만은 같은 대사를
                // 반복하고, 95+는 궁색한 4번째 대사가 나옵니다.
                p.Suspicious = true;
                p.Exposure = 0f;
                p.PauseTimer = Math.Max(p.PauseTimer, 1.6f);
                _status.text = L.Get("spy_inf_suspicious");
                SoundManager.Ensure().PlaySfx("tick");
                if (!_auto && _executor != null)
                    DialogueScroll.Show(_root,
                        new List<DialogueLine>
                        {
                            new DialogueLine(L.Get("spy_inf_patrol"),
                                L.Get("spy_inf_who_again"), null),
                            new DialogueLine(_executor,
                                ExcuseLine(ExcuseLimit > 1
                                    ? 3 : 0)),
                        });
            }
            else if (p.Exposure >= ExcuseTriggerSeconds(p))
            {
                // 의심 단계에서 더 버티면 경보
                RaiseAlarm(p, L.Get("spy_inf_suspicion_alarm"));
            }
        }

        private void MovePatrol(Patrol p, bool seesPlayer, float dt)
        {
            float security = _cs != null ? _cs.Security : 50;
            if (PerfectIntel) p.Alerted = false;
            if (p.Alerted)
            {
                float speed = (168f + security * 0.35f) *
                              p.SpeedJitter;
                ChaseAlongRoads(p, speed, dt, 34f);
                return;
            }
            if (!PerfectIntel && p.Suspicious && seesPlayer)
            {
                // 의심 단계: 도로를 따라 천천히 접근
                ChaseAlongRoads(p, _redAlert ? 98f : 62f, dt, 70f);
                return;
            }
            if (p.PauseTimer > 0f)
            {
                p.PauseTimer -= dt;
                float sway = Mathf.Sin(Time.time * 1.6f +
                                       p.SpeedJitter * 10f) * 0.6f;
                Vector2 baseDir = p.Facing;
                float ang = Mathf.Atan2(baseDir.y, baseDir.x) + sway;
                p.Facing = new Vector2(Mathf.Cos(ang),
                    Mathf.Sin(ang));
                return;
            }
            // 일반 순찰: 도로 회랑 루프 웨이포인트
            Vector2 target = p.Waypoints[p.WaypointIndex];
            Vector2 delta = target - p.Pos;
            if (delta.magnitude < 14f)
            {
                p.WaypointIndex =
                    (p.WaypointIndex + 1) % p.Waypoints.Count;
                p.PauseTimer = _redAlert && !PerfectIntel
                    ? 0.25f + (float)_rng.NextDouble() * 0.35f
                    : 0.9f + (float)_rng.NextDouble() * 1.1f;
                return;
            }
            p.Facing = delta.normalized;
            float patrolSpeed = (86f + security * 0.30f) *
                                p.SpeedJitter *
                                (_redAlert && !PerfectIntel ? 1.5f : 1f);
            p.Pos += p.Facing * patrolSpeed * dt;
        }

        /// <summary>
        /// 추격 이동: 직선이 건물을 가로지르면 도로 그래프 A*
        /// 경로를 따라갑니다. 0.4초마다 경로를 다시 계산합니다.
        /// </summary>
        private void ChaseAlongRoads(Patrol p, float speed, float dt,
            float stopDist)
        {
            Vector2 toPlayer = _playerPos - p.Pos;
            if (toPlayer.magnitude <= stopDist)
            {
                if (toPlayer.magnitude > 1f)
                    p.Facing = toPlayer.normalized;
                return;
            }
            p.PathTimer -= dt;
            if (p.PathTimer <= 0f || p.Path.Count == 0)
            {
                p.Path = CityQuarterView.FindRoadPath(
                    _layout, p.Pos, _playerPos);
                p.PathTimer = 0.4f;
            }
            Vector2 target = p.Path.Count > 0
                ? p.Path[0] : _playerPos;
            Vector2 delta = target - p.Pos;
            if (delta.magnitude < 16f && p.Path.Count > 1)
            {
                p.Path.RemoveAt(0);
                target = p.Path[0];
                delta = target - p.Pos;
            }
            if (delta.magnitude > 1f)
            {
                p.Facing = delta.normalized;
                Vector2 next = p.Pos + p.Facing * speed * dt;
                // 안전장치: 단단한 건물 안으로는 들어가지 않음
                if (!CityQuarterView.PointInSolid(_layout, next, 12f))
                    p.Pos = next;
                else
                    p.PathTimer = 0f; // 다음 프레임 경로 재계산
            }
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
            if (PerfectIntel)
                // 무의심: 감시범위가 옅은 청록으로만 표시됨
                coneColor = new Color(0.45f, 0.85f, 0.75f, 0.13f);
            else if (p.Alerted)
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
                p.Mark.text = PerfectIntel ? ""
                    : p.Alerted || _redAlert ? "!"
                    : p.Suspicious ? "?"
                    : p.Exposure > 0.4f ? "?" : "";
            if (p.BodyImage != null)
                p.BodyImage.color = !PerfectIntel && p.Alerted
                    ? new Color(0.72f, 0.28f, 0.25f)
                    : !PerfectIntel && _redAlert
                        ? new Color(0.62f, 0.34f, 0.34f)
                        : new Color(0.30f, 0.38f, 0.62f);
        }

        /// <summary>시체 발견 시 빨간 경계 상태 진입: 10초간
        /// 건물 주변 순찰 병력 증가·속도 상승. 경계 중 발각되면
        /// UpdateExposure에서 바로 경보(몰려옴+그물)로 넘어갑니다.
        /// 또 다른 시체가 발견되면 타이머가 10초로 갱신됩니다.</summary>
        private void EnterRedAlert(Patrol finder)
        {
            // 자동은 사전 판정(위험율 공식)이 결과를 정하므로
            // 위험 실현 전에는 우연한 경계로 결과가 바뀌지 않음
            if (_auto && !_autoDangerRealized) return;
            if (PerfectIntel || _phase != Phase.Playing || _alarm) return;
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
            if (!_auto && first && _executor != null)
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
            // 건물마다 순찰 1명씩 추가하되 누적 상한 3명,
            // 동시 총량 8명 이하로 캡 (탐색 불가능 방지).
            // 경계가 끝나도 일반 순찰로 남습니다.
            foreach (Building home in _buildings)
            {
                if (_redAlertSpawns >= 3 ||
                    AlivePatrols() >= MaxPatrolsAlive - 1) break;
                _redAlertSpawns++;
                Patrol p = AddPatrol(home);
                // 도로 루프 모서리에서 등장
                p.Pos = home.Route != null && home.Route.Count > 0
                    ? home.Route[_rng.Next(home.Route.Count)]
                    : NearestRoadNode(home.Pos);
                p.Facing = Vector2.down;
                RefreshPatrolVisual(p);
                MinigameFx.Burst(_arena, p.Pos,
                    new Color(1f, 0.45f, 0.35f), 10, 170f);
            }
        }

        private void UpdateRedAlert(float dt)
        {
            if (PerfectIntel) { _redAlert = false; return; }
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
            if (_auto && !_autoDangerRealized) return;
            if (PerfectIntel || _phase != Phase.Playing) return;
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
                if (!_auto && _executor != null)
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
            if (PerfectIntel || !_alarm) return;
            _alarmTime += dt;
            // 시간이 지날수록 건물에서 추가 순찰이 나와 추격
            int due = (int)(_alarmTime / 12f);
            if (due > _reinforcements && _reinforcements < 3 &&
                AlivePatrols() < MaxPatrolsAlive)
            {
                _reinforcements++;
                Building home = _buildings[
                    _rng.Next(_buildings.Count)];
                Patrol p = AddPatrol(home);
                // 건물에서 나와 가장 가까운 도로 노드에 등장
                p.Pos = NearestRoadNode(home.Pos);
                p.Alerted = true;
                _status.text = L.Get("spy_inf_reinforcement");
                SoundManager.Ensure().PlaySfx("tick");
            }
        }

        private void TryThrowNets(float dt)
        {
            if (PerfectIntel) return;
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
                // 무력이 높을수록 몸을 빼는 속도가 빨라 예측
                // 조준이 빗나갑니다 (무력 95+는 현재 위치 조준).
                float lead = Mathf.Clamp(
                    42f - _might * 0.45f, 0f, 42f);
                Vector2 aim = _playerPos + _playerFacing * lead;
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
                // 무력이 높을수록 그물 판정 반경이 좁아집니다
                // (무력 0: 34, 50: 26, 90: 약 20, 100: 18).
                float netRadius = Mathf.Clamp(
                    34f - _might * 0.16f, 17f, 34f);
                if (Vector2.Distance(net.Pos, _playerPos) <
                    netRadius)
                {
                    // 오토: 포로 판정이면 그물에 잡히고, 아니면
                    // 빠져나가 도망을 계속합니다.
                    if (_auto && !_autoCaughtPlanned)
                    {
                        _slowTimer = Math.Max(_slowTimer,
                            Math.Max(0.15f,
                                0.55f - _might * 0.004f));
                        Destroy(net.Root.gameObject);
                        _nets.RemoveAt(i);
                        continue;
                    }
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
            else if (PerfectIntel)
            {
                // 지력 100: 정면으로 처리해도 아무도 의심 안 함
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
        private Vector2 NearestRoadNode(Vector2 pos)
        {
            Vector2 best = pos;
            float bd = float.MaxValue;
            if (_layout != null)
                foreach (Vector2 node in _layout.RoadNodes)
                {
                    float d = Vector2.Distance(node, pos);
                    if (d < bd) { bd = d; best = node; }
                }
            return best;
        }

        private bool OnPatrolRoute(Vector2 pos)
        {
            // 도로 위(간선 46 이내)에 버린 시체는 발견됩니다.
            if (_layout == null) return false;
            foreach (int[] e in _layout.RoadEdges)
            {
                if (DistanceToSegment(pos, _layout.RoadNodes[e[0]],
                        _layout.RoadNodes[e[1]]) <= 46f)
                    return true;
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
            // 오토 포로 판정이면 출구 앞에서 포위망에 잡힙니다.
            if (_auto && _autoDangerRealized &&
                _autoCaughtPlanned)
            {
                Captured();
                return;
            }
            // 도시 밖으로 탈출: 획득 정보로 정산
            Finish(false);
        }

        // 명마 이름 호격 조사: 받침 있으면 "아", 없으면 "야".
        // 단, "적토마/백마"처럼 마로 끝나면 조사 없이 부릅니다.
        // 예: 적로→"적로야", 절영→"절영아", 적토마→"적토마".
        private string HorseCallName()
        {
            string name = string.IsNullOrEmpty(_horseName)
                ? L.Get("life_kind_horse") : _horseName;
            if (L.IsEnglish) return name;
            if (name.EndsWith("마")) return name;
            char last = name[name.Length - 1];
            bool hasBatchim = last >= 0xAC00 && last <= 0xD7A3 &&
                              (last - 0xAC00) % 28 != 0;
            return name + (hasBatchim ? "아" : "야");
        }

        // 말이 출구 쪽에서 달려오는 연출 시작.
        private void StartHorseRun()
        {
            if (_phase != Phase.Playing) return;
            _horseRunTimer = 0f;
            _horseFrom = _exitPos + new Vector2(0, -70f);
            if (_horseToken == null)
            {
                _horseToken = UiFactory.CreatePanel(_arena,
                    "Horse", new Color(0.55f, 0.32f, 0.18f, 0.95f));
                Image img = _horseToken.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = UiFactory.CircleSprite();
                    img.raycastTarget = false;
                }
                _horseTokenLabel = UiFactory.CreateText(
                    _horseToken, "Label", "🐎", 34,
                    Color.white, TextAnchor.MiddleCenter);
                Place(_horseTokenLabel.rectTransform, 0, 4, 70, 44);
            }
            _horseToken.gameObject.SetActive(true);
            Place(_horseToken, _horseFrom.x, _horseFrom.y, 64, 52);
            _horseToken.SetAsLastSibling();
            SoundManager.Ensure().PlaySfx("whoosh");
        }

        private void UpdateHorseCall(float dt)
        {
            if (_horseToken == null) return;
            if (_horseRunTimer >= 0f)
            {
                _horseRunTimer += dt;
                float k = Mathf.Clamp01(_horseRunTimer / 0.9f);
                float ease = 1f - (1f - k) * (1f - k);
                Vector2 pos = Vector2.Lerp(_horseFrom,
                    _playerPos, ease);
                // 질주 바운스 + 먼지
                pos.y += Mathf.Abs(Mathf.Sin(
                    _horseRunTimer * 18f)) * 10f;
                Place(_horseToken, pos.x, pos.y, 64, 52);
                _horseToken.SetAsLastSibling();
                if (_rng.NextDouble() < 0.5)
                    MinigameFx.Burst(_arena,
                        pos + new Vector2(0, -18),
                        new Color(0.85f, 0.75f, 0.55f, 0.7f),
                        4, 90f);
                if (k >= 1f)
                {
                    // 도착: 올라타고 탈출 질주 시작
                    _horseRunTimer = -1f;
                    _horseDashTimer = 2.5f;
                    _slowTimer = 0f;
                    _status.text = L.F("spy_inf_horse_mounted",
                        _horseName);
                    MinigameFx.Burst(_arena, _playerPos,
                        new Color(1f, 0.85f, 0.4f), 20, 280f);
                    SoundManager.Ensure().PlaySfx("chime");
                }
                return;
            }
            if (_horseDashTimer > 0f)
            {
                // 탄 상태: 말이 플레이어를 따라 질주
                Vector2 pos = _playerPos - _playerFacing * 8f +
                    new Vector2(0,
                        Mathf.Abs(Mathf.Sin(Time.time * 16f)) * 7f);
                Place(_horseToken, pos.x, pos.y, 64, 52);
                _horseToken.SetAsLastSibling();
                if (_rng.NextDouble() < 0.6)
                    MinigameFx.Burst(_arena,
                        pos - _playerFacing * 30f,
                        new Color(0.85f, 0.75f, 0.55f, 0.7f),
                        4, 110f);
            }
            else if (_horseToken.gameObject.activeSelf)
                _horseToken.gameObject.SetActive(false);
        }

        private void Captured()
        {
            if (_phase != Phase.Playing) return;
            if (_hasHorse)
            {
                // 명마 호출 연출: 두루마리 대사 후 말이 달려와
                // 태우고 탈출 질주합니다. 포획은 무조건 무효.
                _slowTimer = 0f;
                if (_horseCallCooldown > 0f ||
                    _horseRunTimer >= 0f)
                {
                    _horseDashTimer =
                        Math.Max(_horseDashTimer, 2.5f);
                    return;
                }
                _horseCallCooldown = 7f;
                _status.text = L.F("spy_inf_horse_escape",
                    _horseName);
                Action startRun = StartHorseRun;
                if (_executor != null)
                    DialogueScroll.Show(_root,
                        new List<DialogueLine>
                        {
                            new DialogueLine(_executor,
                                L.F("spy_inf_horse_call",
                                    HorseCallName())),
                        }, _auto ? null : startRun);
                if (_auto) StartHorseRun();
                return;
            }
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

        /// <summary>패스/오토: 완료율 스탑와치가 기본 화면이고,
        /// 클릭하면 실제 잠입을 능력치대로 수행하는 AI를 엿볼 수
        /// 있습니다. 자동 상한 없이 농지→상가→관청 순차로
        /// 시도하며, 전체 위험율=(100-지력)%(치안·수도 보정;
        /// 지력 90 수도 기준 약 10%, 지력 0은 100%)를 건물별로
        /// 나눠 사전 판정합니다. 지력은 발각 여부를, 무력은
        /// 발각된 뒤 포로로 잡힐지 도망칠지를 정합니다
        /// (무력 100 포로 약 0%, 무력 0은 높음). 도망치면
        /// 건물 조사 완료분만 정보에 반영되고, 전부 성공해
        /// 탈출하면 정보 4단계입니다.</summary>
        private void PassAuto()
        {
            if (_applied || _phase == Phase.Done || _auto) return;
            _auto = true;
            _autoFlee = false;
            _autoElapsed = 0f;
            _autoDangerRealized = false;
            _autoPlannedBuildings =
                GameState.RollAutoInfiltrationBuildings(
                    _intel, _might,
                    _cs != null ? _cs.Security : 50,
                    _isCapital, _rng);
            _autoFleeTime = 0f;
            // 발각될 계획이면 무력으로 포로/도망을 판정합니다.
            _autoCaughtPlanned = _autoPlannedBuildings < 3 &&
                GameState.RollAutoInfiltrationCapture(
                    _might, _cs != null ? _cs.Security : 50,
                    _isCapital, _rng, _hasHorse);
            _phase = Phase.Playing;
            if (_introPanel != null)
                _introPanel.gameObject.SetActive(false);
            if (_passButton != null)
                _passButton.gameObject.SetActive(false);
            BuildAutoPanel();
            _status.text = L.Get("spy_inf_auto_peek_hint");
        }

        private Building AutoTarget()
        {
            if (_autoFlee || _alarm || _redAlert) return null;
            // 농지→상가→관청/궁전 순차 (쉬운 것부터)
            BuildingKind[] order =
            {
                BuildingKind.Farm, BuildingKind.Market,
                BuildingKind.Office,
            };
            foreach (BuildingKind kind in order)
                foreach (Building b in _buildings)
                    if (b.Kind == kind && !b.Done) return b;
            return null;
        }

        private float AutoProgress01()
        {
            // 목표 건물 조사 비중 80% + 탈출 20%
            int cap = 3; // 농지·상가·관청 전부 (상한 없음)
            float done = Math.Min(DoneCount(), cap);
            Building target = AutoTarget();
            float partial = target != null
                ? Mathf.Clamp01(target.Dwell / BuildingDwell)
                : 0f;
            float survey = Mathf.Clamp01(
                (done + partial) / cap);
            float exitDist = Vector2.Distance(_playerPos,
                _exitPos);
            float escape = _autoFlee || target == null
                ? Mathf.Clamp01(1f - exitDist / 900f) : 0f;
            return Mathf.Clamp01(survey * 0.8f + escape * 0.2f);
        }

        private void BuildAutoPanel()
        {
            _autoPanel = UiFactory.CreatePanel(_root, "AutoWatch",
                new Color(0.08f, 0.09f, 0.14f, 0.97f));
            Place(_autoPanel, 0, 0, 640, 440);
            Button click =
                _autoPanel.gameObject.AddComponent<Button>();
            click.onClick.AddListener(() =>
            {
                _autoPeek = true;
                _autoPanel.gameObject.SetActive(false);
            });
            Text title = UiFactory.CreateText(_autoPanel, "Title",
                L.Get("spy_inf_auto_title"), 26,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 180, 600, 40);
            if (_executor != null)
            {
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(_autoPanel, _executor,
                        110f);
                Place(portrait.GetComponent<RectTransform>(),
                    -195, 75, 110, 110);
            }
            Text who = UiFactory.CreateText(_autoPanel, "Who",
                (_executor != null ? L.Name(_executor) : "-") +
                "\n" + L.F("auto_stat", _intel) +
                "\n" + L.F("spy_inf_auto_danger",
                    Mathf.RoundToInt((float)GameState
                        .AutoInfiltrationDanger01(_intel, _might,
                            _cs != null ? _cs.Security : 50,
                            _isCapital) * 100f),
                    Mathf.RoundToInt((float)GameState
                        .AutoInfiltrationCapture01(_might,
                            _cs != null ? _cs.Security : 50,
                            _isCapital, _hasHorse) * 100f)),
                18, UiFactory.TextMain, TextAnchor.MiddleLeft);
            Place(who.rectTransform, 75, 75, 370, 110);
            _autoPercent = UiFactory.CreateText(_autoPanel,
                "Percent", "0%", 62, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(_autoPercent.rectTransform, 0, -40, 500, 78);
            RectTransform barBg = UiFactory.CreatePanel(
                _autoPanel, "BarBg",
                new Color(0.16f, 0.17f, 0.22f, 1f));
            Place(barBg, 0, -100, 520, 22);
            _autoBarFill = UiFactory.CreatePanel(barBg, "Fill",
                UiFactory.Accent);
            _autoBarFill.anchorMin = new Vector2(0f, 0.5f);
            _autoBarFill.anchorMax = new Vector2(0f, 0.5f);
            _autoBarFill.pivot = new Vector2(0f, 0.5f);
            _autoBarFill.anchoredPosition = Vector2.zero;
            _autoBarFill.sizeDelta = new Vector2(0, 22);
            _autoWatch = UiFactory.CreateText(_autoPanel,
                "Stopwatch", "⏱ 00:00.0", 30,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_autoWatch.rectTransform, 0, -145, 500, 42);
            Text hint = UiFactory.CreateText(_autoPanel, "Hint",
                L.Get("spy_inf_auto_peek_hint"), 16,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, 0, -188, 610, 30);
            // 엿보기 중 스탑와치로 복귀 버튼 (아레나 위)
            Button back = UiFactory.CreateButton(_root,
                "AutoPeekClose", L.Get("auto_peek_close"), 17,
                UiFactory.PanelLight, () =>
                {
                    _autoPeek = false;
                    if (_autoPanel != null &&
                        _phase == Phase.Playing)
                        _autoPanel.gameObject.SetActive(true);
                });
            Place(back.GetComponent<RectTransform>(),
                -430, 338, 300, 42);
            RefreshAutoPanel();
        }

        private void RefreshAutoPanel()
        {
            if (_autoPanel == null) return;
            float p = AutoProgress01();
            if (_autoPercent != null)
                _autoPercent.text = L.F("auto_progress",
                    Mathf.RoundToInt(p * 100f));
            if (_autoBarFill != null)
                _autoBarFill.sizeDelta =
                    new Vector2(520f * p, 22f);
            if (_autoWatch != null)
                _autoWatch.text = string.Format(
                    "⏱ {0:00}:{1:00.0}",
                    (int)(_autoElapsed / 60f),
                    _autoElapsed % 60f);
        }

        /// <summary>잠입 자동 AI: 능력치대로 동작합니다.
        /// 지력 높으면 순찰 부채꼴을 피해 건물 중심 조사,
        /// 지력 100 무의심, 무력 높으면 뒤 급습 후 질주.
        /// 발각/순찰 강화 시 완료 정보만 들고 성 밖으로 도망.</summary>
        private void UpdateAutoPlayer(float dt)
        {
            // 사전 판정한 위험 실현 지점: 완료 건물 수가 계획에
            // 닿으면 다음 건물에서 발각돼 완료분만 들고 도망.
            // 계획 0곳이면 농지에 가까이 간 뒤 발각됩니다.
            if (!_autoFlee && _autoPlannedBuildings < 3 &&
                DoneCount() >= _autoPlannedBuildings)
            {
                Building next = AutoTarget();
                bool nearNext = next == null ||
                    _autoPlannedBuildings > 0 ||
                    Vector2.Distance(_playerPos, next.Pos) < 170f;
                if (nearNext)
                {
                    _autoDangerRealized = true;
                    _autoFlee = true;
                    _status.text = L.Get("spy_inf_auto_flee");
                    Patrol nearest = null;
                    float best = float.MaxValue;
                    foreach (Patrol patrol in _patrols)
                    {
                        if (patrol.Dead) continue;
                        float d = Vector2.Distance(
                            patrol.Pos, _playerPos);
                        if (d < best) { best = d; nearest = patrol; }
                    }
                    if (nearest != null && !PerfectIntel)
                        RaiseAlarm(nearest,
                            L.Get("spy_inf_auto_flee"));
                }
            }
            if ((_alarm || _redAlert) && !_autoFlee)
            {
                _autoFlee = true;
                _status.text = L.Get("spy_inf_auto_flee");
            }
            if (_autoFlee)
            {
                _autoFleeTime += dt;
                // 포로 판정이면 추격 끝에 그물/포위망에 잡힙니다.
                // (그물 명중이 먼저 일어나면 그때 잡힙니다.)
                if (_autoCaughtPlanned && _autoFleeTime > 2.4f)
                {
                    foreach (Patrol patrol in _patrols)
                        if (!patrol.Dead && patrol.Alerted &&
                            Vector2.Distance(patrol.Pos,
                                _playerPos) < 300f)
                        {
                            Captured();
                            return;
                        }
                    if (_autoFleeTime > 5f)
                    {
                        Captured();
                        return;
                    }
                }
            }
            Building target = AutoTarget();
            Vector2 goal = target != null ? target.Pos : _exitPos;
            Vector2 toGoal = goal - _playerPos;
            Vector2 move = toGoal.magnitude > 8f
                ? toGoal.normalized : Vector2.zero;

            // 무력형: 뒤에서 급습 가능한 순찰은 처리
            if (_might >= 70 && _attackCooldown <= 0f &&
                !_autoFlee)
            {
                foreach (Patrol p in _patrols)
                {
                    if (p.Dead) continue;
                    Vector2 to = p.Pos - _playerPos;
                    if (to.magnitude <= AttackRange())
                    {
                        _playerFacing = to.normalized;
                        if (IsAmbushAngle(p)) Attack();
                        break;
                    }
                }
            }

            // 지력형 회피: 다음 위치가 감시 부채꼴이면 우회/대기
            if (!PerfectIntel && !_autoFlee &&
                move != Vector2.zero)
            {
                Vector2 probe = _playerPos + move * 90f;
                foreach (Patrol p in _patrols)
                {
                    if (p.Dead || p.Alerted) continue;
                    if (!InCone(p, probe)) continue;
                    // 지력이 높을수록 일찍, 정확히 피합니다
                    float skill = _intel / 100f;
                    Vector2 side = new Vector2(-move.y, move.x);
                    if (Vector2.Dot(side, p.Pos - _playerPos) > 0)
                        side = -side;
                    move = (move * (1f - skill * 0.8f) +
                            side * (0.4f + skill)).normalized;
                    if (_intel >= 70 &&
                        Vector2.Distance(_playerPos, goal) > 120f &&
                        InCone(p, _playerPos + move * 60f))
                        move = Vector2.zero; // 순찰 지나갈 때까지 대기
                    break;
                }
            }

            bool running = _autoFlee || _might >= 95;
            if (move != Vector2.zero)
            {
                _playerFacing = move;
                float speed = PlayerMoveSpeed(running);
                Vector2 step = move * speed * dt;
                Vector2 tryX = _playerPos + new Vector2(step.x, 0);
                if (!CityQuarterView.PointInSolid(_layout, tryX,
                        14f))
                    _playerPos = tryX;
                else
                {
                    Vector2 slide = _playerPos +
                        new Vector2(0, step.y >= 0 ? speed * dt
                                                   : -speed * dt);
                    if (!CityQuarterView.PointInSolid(_layout,
                            slide, 14f))
                        _playerPos = slide;
                }
                Vector2 tryY = _playerPos + new Vector2(0, step.y);
                if (!CityQuarterView.PointInSolid(_layout, tryY,
                        14f))
                    _playerPos = tryY;
                else
                {
                    Vector2 slide = _playerPos +
                        new Vector2(step.x >= 0 ? speed * dt
                                                : -speed * dt, 0);
                    if (!CityQuarterView.PointInSolid(_layout,
                            slide, 14f))
                        _playerPos = slide;
                }
                _playerPos.x = Mathf.Clamp(_playerPos.x,
                    -ArenaW / 2f + 30, ArenaW / 2f - 30);
                _playerPos.y = Mathf.Clamp(_playerPos.y,
                    -ArenaH / 2f + 30, ArenaH / 2f - 30);
            }
            Place(_playerRoot, _playerPos.x, _playerPos.y, 42, 42);
            _playerRoot.localRotation = Quaternion.Euler(0, 0,
                Mathf.Atan2(_playerFacing.y, _playerFacing.x) *
                Mathf.Rad2Deg - 90f);
            if (_playerLabel != null)
                _playerLabel.rectTransform.localRotation =
                    Quaternion.Inverse(_playerRoot.localRotation);
            RefreshAmbushPrompt();
        }

        private void Finish(bool caught)
        {
            if (_applied) return;
            // 사병 보너스 기회: 직접 플레이에서 발각돼 도망/포로가
            // 되거나 정보를 다 못 모았으면, 정산 전에 사병 100명을
            // 써서 처음부터 재도전할 수 있습니다. 자동은 해당 없음.
            bool allDone = _buildings.TrueForAll(b => b.Done);
            if (!_auto && !_retryUsed && _executor != null &&
                (caught || !allDone) &&
                OfficerLife.CanRetryWithPrivateTroops(
                    _state, _executor.id))
            {
                _phase = Phase.Done;
                ShowRetryOffer(caught);
                return;
            }
            ApplyFinish(caught);
        }

        private void ShowRetryOffer(bool caught)
        {
            if (_passButton != null)
                _passButton.gameObject.SetActive(false);
            RectTransform panel = UiFactory.CreatePanel(_root,
                "RetryOffer", new Color(0.08f, 0.09f, 0.14f, 0.96f));
            Place(panel, 0, -20, 860, 360);
            Text desc = UiFactory.CreateText(panel, "Desc",
                L.F("spy_inf_retry_offer",
                    OfficerLife.RetryTroopCost,
                    OfficerLife.PrivateTroopsOf(
                        _state, _executor.id)),
                19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(desc.rectTransform, 0, 80, 780, 160);
            Button retry = UiFactory.CreateButton(panel, "Retry",
                L.F("retry_private_troops",
                    OfficerLife.RetryTroopCost),
                20, UiFactory.Accent, () =>
                {
                    if (!OfficerLife.ConsumeRetryTroops(
                            _state, _executor.id))
                    {
                        ApplyFinish(caught);
                        return;
                    }
                    // 정산 없이 새 잠입으로 교체 (비용/행동은
                    // 재도전 결과에서 한 번만 정산)
                    RectTransform parent =
                        _root.parent as RectTransform;
                    Action<string> complete = _onComplete;
                    _onComplete = null;
                    Destroy(gameObject);
                    SpyInfiltrationView view = Show(parent, _state,
                        _city, complete);
                    view._retryUsed = true;
                });
            Place(retry.GetComponent<RectTransform>(),
                -190, -110, 340, 54);
            Button settle = UiFactory.CreateButton(panel, "Settle",
                L.Get("spy_inf_retry_accept_result"), 20,
                UiFactory.PanelLight, () =>
                {
                    Destroy(panel.gameObject);
                    ApplyFinish(caught);
                });
            Place(settle.GetComponent<RectTransform>(),
                190, -110, 340, 54);
        }

        private void ApplyFinish(bool caught)
        {
            if (_applied) return;
            _applied = true;
            _phase = Phase.Done;
            if (_autoPanel != null)
                _autoPanel.gameObject.SetActive(false);
            // 오토 도망/탈출: 건물 조사 완료분만 정보 반영,
            // 미완료 건물 정보는 없음 (DoneOf가 완료분만 전달).
            // 오토도 발각 후 무력 판정에 따라 포로가 될 수
            // 있습니다 (뒤로 눌러 판정을 피할 수 없음).
            if (_auto && _autoDangerRealized &&
                _autoCaughtPlanned)
                caught = true;
            else if (_auto && !_autoCaughtPlanned)
                caught = false;
            string msg = _state.ApplySpyInfiltrationResult(
                _state.PlayerFactionId, _targetFactionId, _city.id,
                DoneOf(BuildingKind.Farm),
                DoneOf(BuildingKind.Market),
                DoneOf(BuildingKind.Office),
                caught, _kills, _auto, _rng);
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
                checks += (b.Done ? "✔"
                    : IsUnlocked(b) ? "◎" : "🔒") +
                    name + (OrderIndex(b.Kind) < 2 ? " → " : "");
            }
            _hud.text = L.F("spy_inf_hud",
                _executor != null ? L.Name(_executor) : "-",
                _intel, DisguiseName() +
                    (_carrying != null
                        ? " · " + L.Get("spy_inf_carrying_short")
                        : ""), checks,
                PerfectIntel ? L.Get("spy_inf_no_suspicion")
                : _alarm ? L.Get("spy_inf_alarm_on")
                       : _redAlert
                           ? L.F("spy_inf_red_alert_hud",
                                 (int)Math.Ceiling(_redAlertTimer))
                           : L.Get("spy_inf_alarm_off"));
            _hud.text += " · " + L.F("spy_inf_hud_level",
                CurrentInfoLevel());
            if (PerfectIntel)
                _hud.text += " · " +
                    L.Get("spy_inf_perk_hud_intel100");
            else if (_intel >= 95)
                _hud.text += " · " +
                    L.Get("spy_inf_perk_hud_intel");
            if (_might >= 95)
                _hud.text += " · " +
                    L.Get("spy_inf_perk_hud_might");
            if (_hasHorse)
                _hud.text += " · 🐎 " + _horseName + " " +
                    L.Get("spy_inf_perk_hud_horse");
            _hud.color = !PerfectIntel && (_alarm || _redAlert)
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
