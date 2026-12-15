using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>수동 전투 시작 정보. MapView가 공격 선택 시 채워 줍니다.</summary>
    public class ManualBattleSetup
    {
        public GameState State;
        public string CityName;
        public Officer Attacker;
        public Officer Defender;
        public int AttackerTroops; // 기본 편성 총원 (사병 포함)
        public int DefenderTroops;
        // 편성 총원 안에서 일반 병사를 대체한 정예 사병 수
        public int AttackerPrivateTroops;
        public int DefenderPrivateTroops;
        public float[] AttackerComp;
        public float[] DefenderComp;
        public Color AttackerColor = Color.blue;
        public Color DefenderColor = Color.red;
        public bool IsNaval;
        public bool AutoBattle;
        public Action OnAutoComplete;
        public Action<BattleResult> OnComplete;
    }

    /// <summary>
    /// 와룡전 스타일 전투 화면 프로토타입.
    ///
    /// 1) 부대 지휘: 장수를 직접 움직이지 않고 병종 부대 단위로 조작합니다.
    ///    명령은 진형 유지/돌격 두 가지, 부대 클릭으로 일부 선택,
    ///    [전체 부대]로 전부 선택합니다. 양측 보충병은 후방에서
    ///    달려와 충원되며 진형을 갖추기 전에는 더 잘 죽습니다.
    ///    수비 진형이 무너져 보충병이 끊기고 병력이 장수당 100명
    ///    이하로 줄면 후퇴전으로 전환됩니다.
    /// 2) 일기토: 천지를 먹다 모드. 이동/손/발/점프/필살기.
    ///    흘리기는 별도 버튼 없이, 상대 손 공격은 손 버튼으로,
    ///    발 공격은 발 버튼으로 닿기 직전 타이밍에 맞춰 흘립니다.
    ///    잡기는 전용 입력 없이, 상대가 공격 중이 아닐 때 이동으로
    ///    바짝 붙으면 자동으로 잡은 상태가 되고, 그 상태에서
    ///    방향+공격으로 던집니다. 상대가 무기를 휘두르거나 발차기
    ///    중일 때 붙으면 잡지 못하고 그 공격에 맞습니다. 정면
    ///    사거리에 들어가면 상대가 공격모션으로 전환하므로 정면
    ///    접근 잡기는 거의 성립하지 않고, 공격이 끝난 틈·경직·
    ///    만두 중이거나 측면/후방으로 돌아 붙어야 잡을 수 있습니다.
    ///    던져진 장수는 날아가 병졸 부대에 부딪혀 충돌 피해를 주고
    ///    본인도 낙하 피해를 입습니다.
    ///    (체력 소모), 화살 튕겨내기, 만두 회복 중 병종 구성에 맞는
    ///    부하 등장. 오토 토글 시 무력 기반 자동 진행.
    ///    필살기는 기합·대사 컷인과 함께 짧은 준비 동작 후 발동하며
    ///    방어(엄폐·무적 포함)가 불가능하고 흘리기 타이밍으로만
    ///    흘릴 수 있습니다. 맞으면 체력 절반 정도가 깎이고, 체력이
    ///    반 이하인 상태에서 맞으면 반갈죽 장면 후 쓰러집니다.
    /// 3) 후퇴전: 후퇴 장수가 퇴각로(좌측 끝)로 이동하고 뒤에서
    ///    화살이 날아옵니다. 방향을 반대로 해 손 공격하면 튕겨낼 수
    ///    있고, 체력 0이면 사로잡히거나 사망, 끝까지 닿으면 퇴각 성공.
    ///    상대 장수는 체력이 나쁘면 만두를 먹으러 물러나고 여유
    ///    병력이 더 투입됩니다.
    /// 4) 1:100 액션: 일기토/후퇴전에서는 양측 병졸이 최대
    ///    100명 규모 풀에서 계속 투입됩니다. 무력이 높을수록 타격
    ///    범위·위력·이동 속도·기력 상한이 커서 처절하게 조종하면
    ///    100명도 쓰러뜨릴 수 있지만, 아무 조작도 안 하고 가만히
    ///    있으면 화살이 꽂혀 고슴도치가 되고 기력이 닳아 결국
    ///    사로잡히거나 죽습니다. 화살 튕겨내기, 공격 흘리기,
    ///    커맨드 기술(위+손 어퍼컷, 점프 중 손 승룡권)로 막고
    ///    베어야 합니다. 적 병사를 빨리 처리하면 적 장수를
    ///    사로잡을 기회가 커집니다.
    /// 5) 기력 회복: 적 병졸을 쓰러뜨리면 일정 확률로 만두가
    ///    드랍되어 주워 먹으면 기력(과 소량 체력)이 회복됩니다.
    ///    손+발을 동시에 길게 누르면 기모으기 모션으로 기력을
    ///    회복하지만 그 동안 화살/공격에 무방비라 피격 시 중단되고
    ///    추가 피해를 입습니다. 자기 진영 후방 엄폐 지대에서는
    ///    궁수가 화살을 쏘지 못해 안전하게 기를 모을 수 있습니다.
    ///
    /// 병종별 절차적 3D 유닛 메시를 RenderTexture로 전장 UI에 표시합니다.
    /// 궁수 발사체는 포물선으로 이동하고 말 피격 시 기병이 낙마합니다.
    /// 장수 얼굴은 기존 초상화(ArtLoader)를 체력바 옆 아이콘과
    /// 필살기 컷인으로 반영합니다.
    /// 유명 무기는 WeaponVisualFor의 교체 지점에서 무기 모양/색/길이가
    /// 바뀌며, 전용 스프라이트가 생기면 그 지점에서 갈아 끼우면 됩니다.
    /// 피해 수치는 자동전투와 같은 병종 DPS·장수 체력 공식을 씁니다.
    /// </summary>
    public class BattleScreenView : MonoBehaviour
    {
        private enum Mode { Squad, Duel, Retreat, Done }

        private class Squad
        {
            public bool PlayerSide;
            public int Unit;
            public float Troops;
            public float Reserve;      // 후방 대기 보충병
            public float Marching;     // 충원 이동 중 (취약)
            // 위 세 풀 중 정예 사병(체력 2) 몫
            public float EliteTroops;
            public float EliteReserve;
            public float EliteMarching;
            public bool Charge;
            public float TransitionTimer; // 진형 유지↔돌격 전환 중 남은 시간
            public bool Selected;
            public Vector2 Pos;
            public Vector2 Home;
            public RectTransform Root;
            public Image SelectRing;
            public Image[] Figures;
            public Sprite[] UnitFrames;
            public int[] AnimationFrames;
            public float AnimationTime;
            public BattleSoldierVisual[] Soldiers;
        }

        private class BattleSoldierVisual
        {
            public Squad Squad;
            public int Slot;
            public int Unit;
            public Transform Root;
            public Transform Model;
            public Transform Torso;
            public Transform RightArm;
            public Transform LeftArm;
            public Transform LeftLeg;
            public Transform RightLeg;
            public Transform DismountedLegsRoot;
            public Transform DismountedLeftLeg;
            public Transform DismountedRightLeg;
            public Transform HorseRoot;
            public Transform[] HorseLegs;
            public Transform[] HorseLowerLegs;
            public Transform SiegeAttackPart;
            public Transform BowString;
            public Transform NockedArrow;
            public BoxCollider HorseHitbox;
            public GameObject Lance;
            public GameObject Sword;
            public Vector3 MountedModelPosition;
            public Quaternion MountedModelRotation;
            public Vector3 MountedModelScale;
            public Vector3 HorseFallPosition;
            public Vector3 RightArmHomePosition;
            public Vector3 LeftArmHomePosition;
            public bool IsMounted;
            public bool HorseDown;
            public bool Dismounting;
            public bool DismountLegsSwapped;
            public float DismountTime;
            public float AttackCooldown;
            public float AttackTime;
            public float AttackDuration;
            public bool Attacking;
            public bool ProjectileReleased;
            public Vector3 HomePosition;
        }

        private class BattleProjectileVisual
        {
            public Transform Root;
            public BattleSoldierVisual Shooter;
            public Vector3 Start;
            public Vector3 End;
            public float Duration;
            public float Elapsed;
        }

        private class Arrow
        {
            public RectTransform Root;
            public Vector2 Pos;
            public float Vx;
            public bool FromPlayerSide;
            public bool Dead;
        }

        private class Fighter
        {
            public Officer Officer;
            public bool PlayerSide;
            public float Hp;
            public float MaxHp;
            public Vector2 Pos;
            public float Vy;
            public int Facing = 1;
            public float AttackCooldown;
            public float Stagger;
            // 예고 동작 중인 공격 (손/발 종류와 닿기까지 남은 시간)
            public bool PendingActive;
            public bool PendingFoot;
            public float PendingTimer;
            // 공격 동작(예고+휘두름) 중 남은 시간. 이 동안 상대가
            // 이동으로 붙어도 잡기가 성립하지 않고 공격에 맞습니다.
            public float AttackSwingTimer;
            // 정면 사거리에 들어온 상대를 보고 공격모션으로
            // 전환하기까지 남은 반응 시간 (-1이면 미예약)
            public float FrontalReactionTimer = -1f;
            // AI 장수의 방향 전환 지연: 측면/후방으로 돌아 붙으면
            // 즉시 돌아보지 못해 그 틈에 잡을 수 있습니다.
            public int DesiredFacing;
            public float FacingChangeTimer;
            public bool KeepFacingWhileMoving;
            // AI가 예고 공격을 보고 흘리기로 결정한 경우의 예약
            public bool AiParryPlanned;
            public bool AiParryFoot;
            public float AiParryTimer;
            public bool EatingMantou;
            // 자동 잡기: 이동으로 바짝 붙으면 잡은/잡힌 상태
            public Fighter Holding;    // 내가 잡고 있는 상대
            public Fighter HeldBy;     // 나를 잡고 있는 상대
            public float HoldTimer;    // 잡힌 쪽이 빠져나가기까지
            public float HoldElapsed;  // 잡은 뒤 지난 시간 (AI 던지기 판단)
            public float GrabCooldown; // 자동 잡기 재시도 간격
            // 잡혀 던져진 상태: 날아가는 동안 병졸 부대와 충돌
            public bool Thrown;
            public float ThrowVx;
            public int ThrowerMight;
            public readonly List<Squad> ThrowHitSquads = new List<Squad>();
            public RectTransform Root;
            public RectTransform Weapon;
            public Image BodyImage;
            public Color BodyColor;
            public float FlashTimer;
            // 1:100 액션: 기력/방치/연속 타격
            public float Stamina = 100f;
            public float MaxStamina = 100f;
            public float IdleTimer;     // 아무 조작도 안 한 시간
            public int StuckArrows;     // 몸에 꽂힌 화살 수 (고슴도치)
            public float InvulnTimer;   // 승룡권 등 무적 시간
            public int Combo;           // 연속 타격 카운터
            public float ComboTimer;
            public int MaxCombo;
            public int SoldiersDefeated; // 쓰러뜨린 적 병졸 수
            public bool Exhausted;      // 기력 고갈로 쓰러진 상태
            public bool ChargingKi;     // 기모으기 중 (무방비)
            public RectTransform ChargeAura;
            // 필살기: 기합 준비 동작 후 발동, 흘리기로만 방어 가능
            public bool SpecialPending;
            public float SpecialTimer;
            public float SpecialCooldown;
            public bool AiSpecialParryPlanned;
            public float AiSpecialParryTimer;
            // 반갈죽 연출 (실루엣 두 조각 + 베기 궤적)
            public bool Bisected;
            public float BisectTimer;
            public RectTransform BodyRoot;
            public RectTransform PortraitRoot;
            public RectTransform SplitLeft;
            public RectTransform SplitRight;
            public RectTransform SlashLine;
        }

        // 처치 시 일정 확률로 떨어지는 만두 (기력 회복 아이템)
        private class Pickup
        {
            public Vector2 Pos;
            public RectTransform Root;
            public float Life;
            public float Phase;
            public bool Dead;
        }

        // 일기토/후퇴전에 투입되는 병졸 한 명 (최대 100명 풀)
        private class Mob
        {
            public bool PlayerSide; // 어느 쪽 병졸인지
            public bool Archer;
            public bool Elite;      // 정예 사병: 정타 두 대에 사망
            public int EliteHitsTaken;
            public float Hp;
            public Vector2 Pos;
            public float Vy;
            public float KnockVx;
            public float Stagger;
            public float AttackCooldown;
            public float ShootCooldown;
            public bool Dead;
            public RectTransform Root;
            public Image Body;
        }

        private ManualBattleSetup _setup;
        private Mode _mode = Mode.Squad;
        private readonly List<Squad> _squads = new List<Squad>();
        private readonly List<Arrow> _arrows = new List<Arrow>();
        private readonly List<Text> _speedLabels = new List<Text>();
        private readonly List<BattleSoldierVisual> _battleSoldiers =
            new List<BattleSoldierVisual>();
        private readonly List<BattleProjectileVisual> _battleProjectiles =
            new List<BattleProjectileVisual>();
        private readonly List<Sprite> _unitSprites = new List<Sprite>();
        private readonly List<Texture2D> _unitTextures = new List<Texture2D>();
        private readonly Dictionary<Color, Material> _battleMaterials =
            new Dictionary<Color, Material>();
        private readonly Dictionary<string, Mesh> _battleMeshes =
            new Dictionary<string, Mesh>();
        private readonly System.Random _rng = new System.Random();

        private RectTransform _field;
        private GameObject _battleWorld;
        private Camera _battleCamera;
        private RenderTexture _battleRenderTexture;
        private RectTransform _startOverlay;
        private Text _title;
        private Text _status;
        private Text _controlsHint;
        private RectTransform _squadBar;
        private RectTransform _duelBar;
        private Image _atkHpFill;
        private Image _defHpFill;
        private Text _atkInfo;
        private Text _defInfo;
        private RectTransform _cutIn;
        private Image _cutInFace;
        private Text _cutInName;
        private Text _cutInQuote;
        private float _cutInTimer;

        private float _atkHp, _atkMaxHp, _defHp, _defMaxHp;
        private float _elapsed;
        private float _speed = 1f;
        private bool _battleStarted;
        private bool _duelFought;
        private bool _duelPlayerWon;
        private bool _duelAuto;
        private float _defMorale = 1f;
        private float _atkMorale = 1f;
        private bool _reinforceCutLogged;

        private Fighter _playerFighter;
        private Fighter _enemyFighter;
        private readonly List<Mob> _mobs = new List<Mob>();
        private readonly List<Pickup> _pickups = new List<Pickup>();
        private float _bothHoldTimer = -1f; // 손+발 동시 입력 지속 시간
        private bool _touchCharging;        // 터치 기모으기 토글
        private int _soldierPoolAtk;   // 아직 투입 안 된 공격측 병졸 풀
        private int _soldierPoolDef;   // 아직 투입 안 된 수비측 병졸 풀
        private int _soldierPoolAtkTotal;
        private int _soldierPoolDefTotal;
        private float _mobSpawnTimer;
        private float _duelElapsed;
        private bool _captureBonus;    // 병사 신속 처리로 포로 기회 상승
        private float _shakeTimer;
        private float _lastDeathSlashAt = -10f; // 병졸 사망 슬래시 스로틀
        private Text _comboText;
        private float _arrowTimer;
        private float _subordinateTimer;
        private float _touchMoveTimer;
        private int _touchMoveDir;
        private int _playerMoveDir; // 잡기 입력(이동 방향+손) 판정용
        private bool _retreatPlayerSide; // 후퇴하는 쪽이 플레이어인지
        private bool _retreatEscaped;
        private bool _generalDown;
        private float _mantouTimer;

        public static BattleScreenView Show(RectTransform parent,
            ManualBattleSetup setup)
        {
            GameObject go = new GameObject("BattleScreen",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            BattleScreenView view = go.AddComponent<BattleScreenView>();
            view.Build(setup);
            return view;
        }

        private void Build(ManualBattleSetup setup)
        {
            _setup = setup;
            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.08f, 0.07f, 0.98f);

            _atkMaxHp = BattleResolver.GeneralHp(setup.State, setup.Attacker);
            _defMaxHp = BattleResolver.GeneralHp(setup.State, setup.Defender);
            _atkHp = _atkMaxHp;
            _defHp = _defMaxHp;

            _title = UiFactory.CreateText(root, "Title",
                L.F("bs_title", setup.CityName ?? ""), 26, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(_title.rectTransform, 0, 330, 900, 36);

            _atkInfo = UiFactory.CreateText(root, "AtkInfo", "", 17,
                UiFactory.TextMain);
            Place(_atkInfo.rectTransform, -430, 292, 400, 26);
            _defInfo = UiFactory.CreateText(root, "DefInfo", "", 17,
                UiFactory.TextMain, TextAnchor.MiddleRight);
            Place(_defInfo.rectTransform, 430, 292, 400, 26);
            _atkHpFill = MakeHpBar(root, -430, 268, setup.AttackerColor,
                setup.Attacker);
            _defHpFill = MakeHpBar(root, 430, 268, setup.DefenderColor,
                setup.Defender);

            _field = UiFactory.CreatePanel(root, "Field",
                setup.IsNaval
                    ? new Color(0.10f, 0.20f, 0.30f)
                    : new Color(0.16f, 0.20f, 0.13f));
            Place(_field, 0, 20, 1200, 440);
            // 중앙선 / 퇴각로 표시
            RectTransform mid = UiFactory.CreatePanel(_field, "Mid",
                new Color(1f, 1f, 1f, 0.15f));
            Place(mid, 0, 0, 3, 440);
            RectTransform exit = UiFactory.CreatePanel(_field, "Exit",
                new Color(0.3f, 0.9f, 0.4f, 0.35f));
            Place(exit, -585, 0, 26, 440);
            // 엄폐 지대: 자기 진영 후방 모래주머니 뒤에서는 궁수가
            // 화살을 쏘지 못해 안전하게 기를 모을 수 있습니다.
            foreach (float coverX in new[] { -500f, 500f })
            {
                RectTransform cover = UiFactory.CreatePanel(_field,
                    "Cover", new Color(0.55f, 0.45f, 0.30f, 0.55f));
                cover.GetComponent<Image>().raycastTarget = false;
                Place(cover, coverX, -182, 150, 46);
                Text coverLabel = UiFactory.CreateText(_field,
                    "CoverLabel", L.Get("bs_cover"), 14,
                    new Color(1f, 0.95f, 0.8f, 0.9f),
                    TextAnchor.MiddleCenter);
                coverLabel.raycastTarget = false;
                Place(coverLabel.rectTransform, coverX, -148, 150, 22);
            }
            CreateBattle3DField();

            _comboText = UiFactory.CreateText(root, "Combo", "", 24,
                new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);
            Place(_comboText.rectTransform, 0, 215, 700, 34);
            _status = UiFactory.CreateText(root, "Status", "", 18,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, -222, 1100, 30);
            _controlsHint = UiFactory.CreateText(root, "Hint",
                setup.AutoBattle ? L.Get("bs_auto_progress")
                    : L.Get("bs_squad_controls"), 15, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            Place(_controlsHint.rectTransform, 0, -248, 1100, 26);

            BuildSquadBar(root);
            BuildDuelBar(root);
            _duelBar.gameObject.SetActive(false);

            // 필살기 컷인 (초상화 크게 + 장수 이름·기합 대사)
            _cutIn = UiFactory.CreatePanel(root, "CutIn",
                new Color(0f, 0f, 0f, 0.55f));
            Place(_cutIn, 0, 60, 520, 340);
            _cutInFace = _cutIn.gameObject.AddComponent<Image>();
            _cutInFace.preserveAspect = true;
            _cutInName = UiFactory.CreateText(_cutIn, "CutInName", "",
                30, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_cutInName.rectTransform, 0, -118, 500, 40);
            _cutInQuote = UiFactory.CreateText(_cutIn, "CutInQuote", "",
                26, Color.white, TextAnchor.MiddleCenter);
            Place(_cutInQuote.rectTransform, 0, -152, 500, 36);
            _cutIn.gameObject.SetActive(false);

            CreateSquads(true, setup.AttackerTroops, setup.AttackerComp,
                setup.AttackerPrivateTroops);
            CreateSquads(false, setup.DefenderTroops, setup.DefenderComp,
                setup.DefenderPrivateTroops);
            SetStatus(L.F("bs_formation_speed",
                BattleResolver.LeadershipOf(setup.Attacker),
                (int)Math.Round(BattleResolver.FormationSpeedFactor(
                    setup.Attacker) * 100f),
                BattleResolver.LeadershipOf(setup.Defender),
                (int)Math.Round(BattleResolver.FormationSpeedFactor(
                    setup.Defender) * 100f)));
            RefreshInfo();
            CreateSpeedButton(root, "BattleSpeed", 520f, 330f, 130f,
                44f);
            BuildStartOverlay(root);
        }

        private const int Battle3DLayer = 8;

        private void CreateBattle3DField()
        {
            _battleWorld = new GameObject("Battle3DWorld");
            _battleWorld.layer = Battle3DLayer;

            Transform ground = CreateBattlePart(_battleWorld.transform,
                "Ground", PrimitiveType.Plane, Vector3.zero,
                new Vector3(4.4f, 1f, 2.2f),
                _setup.IsNaval
                    ? new Color(0.12f, 0.30f, 0.40f)
                    : new Color(0.20f, 0.29f, 0.16f),
                Vector3.zero);
            ground.name = "Battlefield";
            CreateBattlePart(_battleWorld.transform, "CenterLine",
                PrimitiveType.Cube, new Vector3(0f, 0.012f, 0f),
                new Vector3(0.045f, 0.018f, 14f),
                new Color(0.72f, 0.72f, 0.59f), Vector3.zero);

            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -12f : 12f;
                CreateBattlePart(_battleWorld.transform, "FieldMarker",
                    PrimitiveType.Cube, new Vector3(x, 0.02f, 0f),
                    new Vector3(0.08f, 0.035f, 13f),
                    side == 0 ? _setup.AttackerColor : _setup.DefenderColor,
                    Vector3.zero);
            }

            GameObject cameraObject = new GameObject("Battle3DCamera");
            cameraObject.layer = Battle3DLayer;
            cameraObject.transform.SetParent(_battleWorld.transform, false);
            cameraObject.transform.position = new Vector3(0f, 23f, -16f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.3f, 0f));
            _battleCamera = cameraObject.AddComponent<Camera>();
            _battleCamera.clearFlags = CameraClearFlags.SolidColor;
            _battleCamera.backgroundColor = _setup.IsNaval
                ? new Color(0.12f, 0.30f, 0.40f)
                : new Color(0.20f, 0.29f, 0.16f);
            _battleCamera.orthographic = true;
            _battleCamera.orthographicSize = 6.5f;
            _battleCamera.nearClipPlane = 0.1f;
            _battleCamera.farClipPlane = 100f;
            _battleCamera.cullingMask = 1 << Battle3DLayer;

            GameObject lightObject = new GameObject("Battle3DLight");
            lightObject.layer = Battle3DLayer;
            lightObject.transform.SetParent(_battleWorld.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.92f, 0.78f);
            light.intensity = 1.15f;
            light.cullingMask = 1 << Battle3DLayer;

            _battleRenderTexture = new RenderTexture(1200, 440, 24,
                RenderTextureFormat.ARGB32);
            _battleRenderTexture.name = "Battle3DRenderTexture";
            _battleRenderTexture.filterMode = FilterMode.Bilinear;
            _battleRenderTexture.Create();
            _battleCamera.targetTexture = _battleRenderTexture;

            GameObject imageObject = new GameObject("Battle3DView",
                typeof(RectTransform), typeof(RawImage));
            imageObject.transform.SetParent(_field, false);
            RectTransform imageRect = imageObject.GetComponent<RectTransform>();
            UiFactory.Stretch(imageRect);
            RawImage image = imageObject.GetComponent<RawImage>();
            image.texture = _battleRenderTexture;
            image.raycastTarget = false;
        }

        private Transform CreateBattlePart(Transform parent, string name,
            PrimitiveType shape, Vector3 position, Vector3 scale,
            Color color, Vector3 rotation)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.layer = Battle3DLayer;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = Quaternion.Euler(rotation);
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            part.GetComponent<Renderer>().sharedMaterial =
                GetBattleMaterial(color);
            return part.transform;
        }

        private Material GetBattleMaterial(Color color)
        {
            Material material;
            if (_battleMaterials.TryGetValue(color, out material))
                return material;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null)
                throw new InvalidOperationException(
                    "A lit shader is required to render the 3D battle field.");
            material = new Material(shader);
            material.color = color;
            _battleMaterials.Add(color, material);
            return material;
        }

        private Transform CreateBattleMeshPart(Transform parent, string name,
            Mesh mesh, Vector3 position, Vector3 scale, Color color,
            Vector3 rotation)
        {
            GameObject part = new GameObject(name,
                typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = Battle3DLayer;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localRotation = Quaternion.Euler(rotation);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<Renderer>().sharedMaterial =
                GetBattleMaterial(color);
            return part.transform;
        }

        private Transform CreateBattleEllipsoid(Transform parent, string name,
            Vector3 position, Vector3 scale, Color color, Vector3 rotation)
        {
            return CreateBattleMeshPart(parent, name,
                GetBattleSphereMesh(), position, scale, color, rotation);
        }

        private Mesh GetBattleSphereMesh()
        {
            const string key = "smooth-sphere";
            Mesh mesh;
            if (_battleMeshes.TryGetValue(key, out mesh)) return mesh;

            const int longitudeSegments = 40;
            const int latitudeSegments = 28;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int latitude = 0; latitude <= latitudeSegments; latitude++)
            {
                float v = latitude / (float)latitudeSegments;
                float phi = Mathf.PI * v;
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);
                for (int longitude = 0; longitude <= longitudeSegments;
                    longitude++)
                {
                    float u = longitude / (float)longitudeSegments;
                    float theta = 2f * Mathf.PI * u;
                    vertices.Add(new Vector3(
                        sinPhi * Mathf.Cos(theta),
                        cosPhi,
                        sinPhi * Mathf.Sin(theta)));
                    uv.Add(new Vector2(u, v));
                }
            }

            int rowLength = longitudeSegments + 1;
            for (int latitude = 0; latitude < latitudeSegments; latitude++)
            for (int longitude = 0; longitude < longitudeSegments;
                longitude++)
            {
                int current = latitude * rowLength + longitude;
                int next = current + rowLength;
                triangles.Add(current);
                triangles.Add(current + 1);
                triangles.Add(next);
                triangles.Add(current + 1);
                triangles.Add(next + 1);
                triangles.Add(next);
            }

            mesh = new Mesh { name = "BattleSmoothSphere" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            List<Vector3> normals = new List<Vector3>(vertices.Count);
            foreach (Vector3 vertex in vertices)
                normals.Add(vertex.normalized);
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            _battleMeshes.Add(key, mesh);
            return mesh;
        }

        private Mesh GetBattleLamellarPlateMesh()
        {
            const string key = "lamellar-plate";
            Mesh mesh;
            if (_battleMeshes.TryGetValue(key, out mesh)) return mesh;

            Vector2[] outline =
            {
                new Vector2(-0.40f, -0.50f),
                new Vector2(0.40f, -0.50f),
                new Vector2(0.50f, -0.35f),
                new Vector2(0.50f, 0.35f),
                new Vector2(0.40f, 0.50f),
                new Vector2(-0.40f, 0.50f),
                new Vector2(-0.50f, 0.35f),
                new Vector2(-0.50f, -0.35f)
            };
            List<Vector3> vertices = new List<Vector3>(outline.Length * 2 + 2);
            List<int> triangles = new List<int>(outline.Length * 6);
            for (int i = 0; i < outline.Length; i++)
                vertices.Add(new Vector3(outline[i].x, outline[i].y, -0.42f));
            for (int i = 0; i < outline.Length; i++)
                vertices.Add(new Vector3(outline[i].x, outline[i].y, 0.42f));
            int frontCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, -0.50f));
            int backCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, 0.50f));

            for (int i = 0; i < outline.Length; i++)
            {
                int next = (i + 1) % outline.Length;
                triangles.Add(frontCenter);
                triangles.Add(next);
                triangles.Add(i);
                triangles.Add(backCenter);
                triangles.Add(outline.Length + i);
                triangles.Add(outline.Length + next);
                triangles.Add(i);
                triangles.Add(next);
                triangles.Add(outline.Length + next);
                triangles.Add(i);
                triangles.Add(outline.Length + next);
                triangles.Add(outline.Length + i);
            }

            mesh = new Mesh { name = "BattleLamellarPlate" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _battleMeshes.Add(key, mesh);
            return mesh;
        }

        private Mesh GetBattleLoftMesh(string key, Vector3[] stations,
            Vector2[] radii)
        {
            Mesh mesh;
            if (_battleMeshes.TryGetValue(key, out mesh)) return mesh;

            const int radialSegments = 32;
            const int samplesPerSection = 5;
            List<Vector3> centers = new List<Vector3>();
            List<Vector2> sectionRadii = new List<Vector2>();
            for (int section = 0; section < stations.Length - 1; section++)
            {
                Vector3 p0 = stations[Mathf.Max(0, section - 1)];
                Vector3 p1 = stations[section];
                Vector3 p2 = stations[section + 1];
                Vector3 p3 = stations[Mathf.Min(stations.Length - 1,
                    section + 2)];
                Vector2 r0 = radii[Mathf.Max(0, section - 1)];
                Vector2 r1 = radii[section];
                Vector2 r2 = radii[section + 1];
                Vector2 r3 = radii[Mathf.Min(radii.Length - 1, section + 2)];

                for (int sample = 0; sample < samplesPerSection; sample++)
                {
                    float t = sample / (float)samplesPerSection;
                    centers.Add(CatmullRom(p0, p1, p2, p3, t));
                    Vector2 radius = CatmullRom(r0, r1, r2, r3, t);
                    sectionRadii.Add(new Vector2(
                        Mathf.Max(0.005f, radius.x),
                        Mathf.Max(0.005f, radius.y)));
                }
            }
            centers.Add(stations[stations.Length - 1]);
            sectionRadii.Add(radii[radii.Length - 1]);

            int ringLength = radialSegments;
            List<Vector3> vertices = new List<Vector3>(
                centers.Count * ringLength + 2);
            List<Vector2> uv = new List<Vector2>(
                centers.Count * ringLength + 2);
            List<int> triangles = new List<int>(
                (centers.Count - 1) * radialSegments * 6 +
                radialSegments * 6);

            for (int ring = 0; ring < centers.Count; ring++)
            {
                Vector3 previous = centers[Mathf.Max(0, ring - 1)];
                Vector3 next = centers[Mathf.Min(centers.Count - 1,
                    ring + 1)];
                Vector3 tangent = (next - previous).normalized;
                if (tangent.sqrMagnitude < 0.0001f)
                    tangent = Vector3.forward;
                Vector3 reference = Mathf.Abs(
                    Vector3.Dot(tangent, Vector3.up)) > 0.95f
                    ? Vector3.forward : Vector3.up;
                Vector3 side = Vector3.Cross(reference, tangent).normalized;
                Vector3 up = Vector3.Cross(tangent, side).normalized;
                for (int segment = 0; segment < radialSegments; segment++)
                {
                    float angle = 2f * Mathf.PI * segment / radialSegments;
                    Vector2 radius = sectionRadii[ring];
                    vertices.Add(centers[ring] +
                        side * (Mathf.Cos(angle) * radius.x) +
                        up * (Mathf.Sin(angle) * radius.y));
                    uv.Add(new Vector2(segment / (float)radialSegments,
                        ring / (float)(centers.Count - 1)));
                }
            }

            for (int ring = 0; ring < centers.Count - 1; ring++)
            for (int segment = 0; segment < radialSegments; segment++)
            {
                int current = ring * ringLength + segment;
                int nextSegment = ring * ringLength +
                    (segment + 1) % radialSegments;
                int nextRing = (ring + 1) * ringLength + segment;
                int nextRingSegment = (ring + 1) * ringLength +
                    (segment + 1) % radialSegments;
                triangles.Add(current);
                triangles.Add(nextSegment);
                triangles.Add(nextRing);
                triangles.Add(nextSegment);
                triangles.Add(nextRingSegment);
                triangles.Add(nextRing);
            }

            int startCenter = vertices.Count;
            vertices.Add(centers[0]);
            uv.Add(new Vector2(0.5f, 0f));
            int endCenter = vertices.Count;
            vertices.Add(centers[centers.Count - 1]);
            uv.Add(new Vector2(0.5f, 1f));
            for (int segment = 0; segment < radialSegments; segment++)
            {
                int next = (segment + 1) % radialSegments;
                triangles.Add(startCenter);
                triangles.Add(next);
                triangles.Add(segment);

                int end = (centers.Count - 1) * ringLength + segment;
                int endNext = (centers.Count - 1) * ringLength + next;
                triangles.Add(endCenter);
                triangles.Add(end);
                triangles.Add(endNext);
            }

            mesh = new Mesh { name = key };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _battleMeshes.Add(key, mesh);
            return mesh;
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1,
            Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1,
            Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static void Place(RectTransform rt, float x, float y,
            float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private Image MakeHpBar(RectTransform root, float x, float y,
            Color color, Officer officer)
        {
            RectTransform barBg = UiFactory.CreatePanel(root, "HpBg",
                UiFactory.PanelLight);
            Place(barBg, x, y, 380, 16);
            RectTransform fill = UiFactory.CreatePanel(barBg, "HpFill", color);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            // 체력바 옆 얼굴 아이콘 (기존 초상화 재사용)
            OfficerPortraitView portrait =
                OfficerPortraits.Create(root, officer, 44f);
            Place(portrait.GetComponent<RectTransform>(),
                x + (x < 0 ? -218f : 218f), y + 8f, 44, 44);
            return fill.GetComponent<Image>();
        }

        private Button BarButton(RectTransform bar, string name, string label,
            float x, float w, Action onClick)
        {
            Button b = UiFactory.CreateButton(bar, name, label, 17,
                UiFactory.PanelLight, () => onClick());
            Place(b.GetComponent<RectTransform>(), x, 0, w, 44);
            return b;
        }

        private Button CreateSpeedButton(RectTransform parent, string name,
            float x, float y, float width, float height)
        {
            Button button = UiFactory.CreateButton(parent, name,
                SpeedLabel(), 17, UiFactory.PanelLight, CycleSpeed);
            Place(button.GetComponent<RectTransform>(), x, y, width, height);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null) _speedLabels.Add(label);
            return button;
        }

        private string SpeedLabel()
        {
            return L.Get("bs_speed") + " x" + (int)_speed;
        }

        private void CycleSpeed()
        {
            _speed = _speed >= 3f ? 1f : _speed + 1f;
            string label = SpeedLabel();
            foreach (Text speedLabel in _speedLabels)
                if (speedLabel != null) speedLabel.text = label;
        }

        private void BuildStartOverlay(RectTransform root)
        {
            _startOverlay = UiFactory.CreateFullPanel(root,
                "BattleStartOverlay", new Color(0f, 0f, 0f, 0.78f));
            RectTransform panel = UiFactory.CreatePanel(_startOverlay,
                "BattleStartPanel", UiFactory.Panel);
            Place(panel, 0f, 0f, 500f, 250f);
            Text ready = UiFactory.CreateText(panel, "Ready",
                L.Get("bs_ready"), 20, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(ready.rectTransform, 0f, 72f, 460f, 48f);
            CreateSpeedButton(panel, "BattleStartSpeed", 0f, 12f, 220f,
                48f);
            Button start = UiFactory.CreateButton(panel, "StartBattle",
                L.Get("bs_start_battle"), 21, UiFactory.Accent,
                StartBattle);
            Place(start.GetComponent<RectTransform>(), 0f, -66f, 280f, 56f);
        }

        private void StartBattle()
        {
            if (_battleStarted) return;
            _battleStarted = true;
            if (_setup.AutoBattle)
            {
                foreach (Squad squad in _squads)
                {
                    if (!squad.PlayerSide) continue;
                    squad.Charge = true;
                    squad.TransitionTimer = 2.4f /
                        BattleResolver.FormationSpeedFactor(
                            _setup.Attacker);
                }
                SetStatus(L.Get("bs_auto_progress"));
            }
            if (_startOverlay != null)
                Destroy(_startOverlay.gameObject);
        }

        private void BuildSquadBar(RectTransform root)
        {
            _squadBar = UiFactory.CreatePanel(root, "SquadBar",
                new Color(0f, 0f, 0f, 0f));
            _squadBar.GetComponent<Image>().raycastTarget = false;
            Place(_squadBar, 0, -305, 1200, 52);
            BarButton(_squadBar, "SelectAll", L.Get("bs_select_all"), -520,
                150, () =>
                {
                    foreach (Squad s in _squads)
                        if (s.PlayerSide) s.Selected = true;
                });
            BarButton(_squadBar, "Formation", L.Get("bs_formation"), -355,
                160, () => OrderSelected(false));
            BarButton(_squadBar, "Charge", L.Get("bs_charge"), -185, 160,
                () => OrderSelected(true));
            BarButton(_squadBar, "Duel", L.Get("bs_duel_challenge"), 10,
                190, ChallengeDuel);
            BarButton(_squadBar, "Auto", L.Get("battle_auto"), 340, 170,
                () => FinishByAuto());
        }

        private void BuildDuelBar(RectTransform root)
        {
            _duelBar = UiFactory.CreatePanel(root, "DuelBar",
                new Color(0f, 0f, 0f, 0f));
            _duelBar.GetComponent<Image>().raycastTarget = false;
            Place(_duelBar, 0, -305, 1200, 52);
            BarButton(_duelBar, "Left", "◀", -555, 70,
                () => TouchMove(-1));
            BarButton(_duelBar, "Right", "▶", -480, 70,
                () => TouchMove(1));
            BarButton(_duelBar, "Hand", L.Get("bs_hand"), -395, 90,
                () => PlayerAttack(false));
            BarButton(_duelBar, "Foot", L.Get("bs_foot"), -300, 90,
                () => PlayerAttack(true));
            BarButton(_duelBar, "Jump", L.Get("bs_jump"), -205, 90,
                () => PlayerJump());
            BarButton(_duelBar, "Upper", L.Get("bs_uppercut"), -105, 100,
                () => PlayerUppercut());
            BarButton(_duelBar, "Rising", L.Get("bs_rising"), 5, 110,
                () => PlayerRising());
            BarButton(_duelBar, "Special", L.Get("bs_special"), 125, 110,
                () => PlayerSpecial());
            BarButton(_duelBar, "AutoToggle", L.Get("bs_auto_toggle"), 225,
                90, () => { _duelAuto = !_duelAuto; });
            // 터치 기모으기: 눌러서 켜고, 이동/공격하면 꺼집니다
            BarButton(_duelBar, "ChargeKi", L.Get("bs_charge_ki"), 320,
                90, () => { _touchCharging = !_touchCharging; });
            // 일기토/후퇴전 도중에도 패스해 자동 판정으로 넘길 수 있음
            BarButton(_duelBar, "PassAuto",
                L.Get("minigame_pass_auto"), 465, 160,
                () => FinishByAuto());
        }

        private void TouchMove(int dir)
        {
            _touchMoveDir = dir;
            _touchMoveTimer = 0.4f;
        }

        private void OrderSelected(bool charge)
        {
            foreach (Squad s in _squads)
                if (s.PlayerSide && s.Selected && s.Charge != charge)
                {
                    s.Charge = charge;
                    // 진형 전환 시간은 통솔이 높을수록 짧습니다.
                    s.TransitionTimer = 2.4f /
                        BattleResolver.FormationSpeedFactor(_setup.Attacker);
                }
        }

        private void CreateSquads(bool playerSide, int troops,
            float[] comp, int privateTroops)
        {
            if (comp == null) comp = EconomyUnits.PresetRatios("balanced");
            // 정예 사병은 기본 편성의 모든 병종 자리에서 사병
            // 수만큼 일반 병사를 대체합니다(병종 비율대로 배분).
            int eliteTotal = OfficerLife.PrivateTroopsInFormation(
                privateTroops, troops);
            float eliteShare = troops > 0
                ? (float)eliteTotal / troops : 0f;
            int row = 0;
            for (int i = 0; i < EconomyUnits.UnitCount; i++)
            {
                float ratio = i < comp.Length ? comp[i] : 0f;
                if (ratio < 0.02f) continue;
                float total = troops * ratio;
                Officer commander = playerSide
                    ? _setup.Attacker : _setup.Defender;
                // 통솔이 높을수록 전투 시작 시 이미 진형을 갖춘 병력이 많음
                // (통솔 20→74%, 50→80%, 100→90%).
                float deployedShare = Math.Min(0.95f, 0.70f +
                    BattleResolver.LeadershipOf(commander) * 0.002f +
                    (playerSide ? 0f : 0.05f));
                Squad s = new Squad
                {
                    PlayerSide = playerSide,
                    Unit = i,
                    Troops = total * deployedShare,
                    Reserve = total * (1f - deployedShare),
                    EliteTroops = total * deployedShare * eliteShare,
                    EliteReserve = total * (1f - deployedShare) *
                                   eliteShare,
                    Charge = false,
                    Selected = playerSide,
                };
                float x = playerSide ? -380f : 380f;
                float y = 150f - row * 62f;
                s.Home = new Vector2(x, y);
                s.Pos = s.Home;
                row++;

                RectTransform rt = UiFactory.CreatePanel(_field,
                    "Squad_" + (playerSide ? "P" : "E") + i,
                    new Color(1f, 1f, 1f, 0f));
                Place(rt, s.Pos.x, s.Pos.y, 116f, 64f);
                s.Root = rt;
                Image rootImage = rt.GetComponent<Image>();
                rootImage.raycastTarget = true;
                RectTransform ring = UiFactory.CreatePanel(rt, "SelectionRing",
                    Color.white);
                Place(ring, 0f, -26f, 104f, 18f);
                Image ringImage = ring.GetComponent<Image>();
                ringImage.sprite = SelectionRingSprite();
                ringImage.color = new Color(1f, 0.82f, 0.28f, 0.9f);
                ringImage.raycastTarget = false;
                s.SelectRing = ring.GetComponent<Image>();
                s.Soldiers = new BattleSoldierVisual[3];
                for (int soldierIndex = 0;
                    soldierIndex < s.Soldiers.Length; soldierIndex++)
                    s.Soldiers[soldierIndex] =
                        CreateBattleSoldier(s, soldierIndex);
                if (playerSide)
                {
                    Button b = rt.gameObject.AddComponent<Button>();
                    b.targetGraphic = rootImage;
                    b.interactable = !_setup.AutoBattle;
                    Squad captured = s;
                    b.onClick.AddListener(() =>
                    {
                        captured.Selected = !captured.Selected;
                    });
                }
                _squads.Add(s);
            }
        }

        private BattleSoldierVisual CreateBattleSoldier(Squad squad,
            int slot)
        {
            bool mounted = squad.Unit == 3 || squad.Unit == 4;
            BattleSoldierVisual soldier = new BattleSoldierVisual
            {
                Squad = squad,
                Slot = slot,
                Unit = squad.Unit,
                IsMounted = mounted,
                AttackCooldown = (float)_rng.NextDouble() * 1.8f,
            };
            soldier.Root = CreateBattleObject(_battleWorld.transform,
                "Soldier_" + (squad.PlayerSide ? "A" : "D") +
                squad.Unit + "_" + slot);
            soldier.Root.rotation = Quaternion.Euler(0f,
                squad.PlayerSide ? 90f : -90f, 0f);

            Color factionColor = squad.PlayerSide
                ? _setup.AttackerColor : _setup.DefenderColor;
            if (mounted) BuildBattleHorse(soldier, factionColor);
            if (squad.Unit >= 5)
                BuildBattleSiegeEngine(soldier, factionColor);
            else
                BuildBattleSoldierModel(soldier, factionColor, mounted);

            _battleSoldiers.Add(soldier);
            UpdateBattleSoldierPosition(soldier, false, 0f);
            return soldier;
        }

        private Transform CreateBattleObject(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.layer = Battle3DLayer;
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private void BuildBattleSoldierModel(BattleSoldierVisual soldier,
            Color factionColor, bool mounted)
        {
            Color armor = Color.Lerp(factionColor, Color.white, 0.12f);
            Color darkArmor = new Color(0.25f, 0.30f, 0.32f);
            Color steel = new Color(0.69f, 0.75f, 0.76f);
            Color brightSteel = new Color(0.88f, 0.90f, 0.85f);
            Color gold = new Color(0.88f, 0.67f, 0.29f);
            Color leather = new Color(0.27f, 0.18f, 0.13f);
            Color skin = new Color(0.75f, 0.50f, 0.34f);
            float mountHeight = mounted ? 0.59f : 0f;
            soldier.Model = CreateBattleObject(soldier.Root, "ArmoredModel");
            soldier.Model.localPosition = Vector3.up * mountHeight;
            soldier.Model.localScale = Vector3.one;
            soldier.Model.localRotation = mounted
                ? Quaternion.Euler(5f, 0f, 0f) : Quaternion.identity;
            soldier.MountedModelPosition = soldier.Model.localPosition;
            soldier.MountedModelRotation = soldier.Model.localRotation;
            soldier.MountedModelScale = soldier.Model.localScale;

            Vector3[] torsoStations =
            {
                new Vector3(0f, 0.58f, 0f),
                new Vector3(0f, 0.68f, 0f),
                new Vector3(0f, 0.86f, 0f),
                new Vector3(0f, 1.10f, 0f),
                new Vector3(0f, 1.32f, 0f),
                new Vector3(0f, 1.46f, 0f),
                new Vector3(0f, 1.52f, 0f)
            };
            Vector2[] torsoRadii =
            {
                new Vector2(0.12f, 0.10f),
                new Vector2(0.24f, 0.16f),
                new Vector2(0.27f, 0.18f),
                new Vector2(0.30f, 0.20f),
                new Vector2(0.34f, 0.20f),
                new Vector2(0.25f, 0.16f),
                new Vector2(0.06f, 0.06f)
            };
            CreateBattleMeshPart(soldier.Model, "LamellarCoat",
                GetBattleLoftMesh("armored-torso", torsoStations,
                    torsoRadii), Vector3.zero, Vector3.one, armor,
                Vector3.zero);
            CreateBattleEllipsoid(soldier.Model, "WaistGuard",
                new Vector3(0f, 0.72f, 0f),
                new Vector3(0.30f, 0.15f, 0.22f), darkArmor,
                Vector3.zero);
            CreateBattlePart(soldier.Model, "Belt",
                PrimitiveType.Cube, new Vector3(0f, 0.80f, 0f),
                new Vector3(0.62f, 0.075f, 0.44f), gold, Vector3.zero);
            CreateBattlePart(soldier.Model, "BeltBuckle",
                PrimitiveType.Cube, new Vector3(0f, 0.80f, -0.23f),
                new Vector3(0.13f, 0.12f, 0.035f), brightSteel,
                Vector3.zero);
            Mesh lamellarPlateMesh = GetBattleLamellarPlateMesh();
            for (int row = 0; row < 4; row++)
            for (int side = -1; side <= 1; side++)
            {
                float y = 0.91f + row * 0.15f;
                CreateBattleMeshPart(soldier.Model, "LamellarPlate",
                    lamellarPlateMesh,
                    new Vector3(side * 0.17f, y, -0.205f),
                    new Vector3(0.17f, 0.09f, 0.035f),
                    row % 2 == 0 ? brightSteel : gold, Vector3.zero);
                CreateBattleMeshPart(soldier.Model, "LamellarPlate",
                    lamellarPlateMesh,
                    new Vector3(side * 0.17f, y, 0.205f),
                    new Vector3(0.17f, 0.09f, 0.035f),
                    row % 2 == 0 ? brightSteel : gold, Vector3.zero);
            }
            for (int row = 0; row < 4; row++)
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBattleMeshPart(soldier.Model, "SideLamellarPlate",
                    lamellarPlateMesh,
                    new Vector3(side * 0.30f, 0.91f + row * 0.15f, 0f),
                    new Vector3(0.30f, 0.09f, 0.035f),
                    row % 2 == 0 ? brightSteel : gold,
                    new Vector3(0f, 90f, 0f));
            }

            CreateBattleEllipsoid(soldier.Model, "NeckGuard",
                new Vector3(0f, 1.48f, 0f),
                new Vector3(0.22f, 0.12f, 0.22f), darkArmor,
                Vector3.zero);
            CreateBattleEllipsoid(soldier.Model, "HelmetFace",
                new Vector3(0f, 1.72f, 0f),
                new Vector3(0.20f, 0.21f, 0.19f), skin, Vector3.zero);
            CreateBattleEllipsoid(soldier.Model, "Helmet",
                new Vector3(0f, 1.88f, 0f),
                new Vector3(0.245f, 0.155f, 0.23f), steel,
                Vector3.zero);
            CreateBattlePart(soldier.Model, "HelmetBrim",
                PrimitiveType.Cube, new Vector3(0f, 1.78f, 0f),
                new Vector3(0.58f, 0.075f, 0.50f), gold,
                Vector3.zero);
            CreateBattlePart(soldier.Model, "HelmetNoseGuard",
                PrimitiveType.Cube, new Vector3(0f, 1.66f, -0.225f),
                new Vector3(0.075f, 0.27f, 0.055f), brightSteel,
                Vector3.zero);
            CreateBattlePart(soldier.Model, "HelmetNoseGuard",
                PrimitiveType.Cube, new Vector3(0f, 1.66f, 0.225f),
                new Vector3(0.075f, 0.27f, 0.055f), brightSteel,
                Vector3.zero);
            CreateBattlePart(soldier.Model, "HelmetCrest",
                PrimitiveType.Cube, new Vector3(0f, 2.12f, 0f),
                new Vector3(0.12f, 0.29f, 0.10f), factionColor,
                new Vector3(0f, 0f, mounted ? 16f : 0f));

            CreateBattleEllipsoid(soldier.Model, "LeftShoulder",
                new Vector3(-0.32f, 1.38f, 0f),
                new Vector3(0.19f, 0.16f, 0.22f), steel,
                new Vector3(0f, 0f, 16f));
            CreateBattleEllipsoid(soldier.Model, "RightShoulder",
                new Vector3(0.32f, 1.38f, 0f),
                new Vector3(0.19f, 0.16f, 0.22f), steel,
                new Vector3(0f, 0f, -16f));
            CreateBattlePart(soldier.Model, "VisibleArmArmor",
                PrimitiveType.Cube, new Vector3(
                    soldier.Squad.PlayerSide ? 0.30f : -0.30f,
                    1.15f, 0f), new Vector3(0.10f, 0.42f, 0.40f),
                brightSteel, Vector3.zero);

            soldier.LeftLeg = CreateBattleObject(soldier.Model, "LeftLeg");
            soldier.LeftLeg.localPosition = mounted
                ? new Vector3(-0.10f, 0.67f, 0.02f)
                : new Vector3(-0.17f, 0.62f, 0f);
            soldier.RightLeg = CreateBattleObject(soldier.Model, "RightLeg");
            soldier.RightLeg.localPosition = mounted
                ? new Vector3(0.10f, 0.67f, 0.02f)
                : new Vector3(0.17f, 0.62f, 0f);
            BuildBattleLeg(soldier.LeftLeg, leather, darkArmor, steel,
                mounted, -1);
            BuildBattleLeg(soldier.RightLeg, leather, darkArmor, steel,
                mounted, 1);
            if (mounted)
            {
                soldier.DismountedLegsRoot = CreateBattleObject(
                    soldier.Model, "DismountedLegs");
                soldier.DismountedLeftLeg = CreateBattleObject(
                    soldier.DismountedLegsRoot, "LeftLeg");
                soldier.DismountedLeftLeg.localPosition =
                    new Vector3(-0.17f, 0.62f, 0f);
                soldier.DismountedRightLeg = CreateBattleObject(
                    soldier.DismountedLegsRoot, "RightLeg");
                soldier.DismountedRightLeg.localPosition =
                    new Vector3(0.17f, 0.62f, 0f);
                BuildBattleLeg(soldier.DismountedLeftLeg, leather,
                    darkArmor, steel, false, -1);
                BuildBattleLeg(soldier.DismountedRightLeg, leather,
                    darkArmor, steel, false, 1);
                soldier.DismountedLegsRoot.gameObject.SetActive(false);
            }

            soldier.LeftArm = CreateBattleObject(soldier.Model, "LeftArm");
            soldier.LeftArm.localPosition = new Vector3(-0.34f, 1.34f, 0f);
            soldier.RightArm = CreateBattleObject(soldier.Model, "RightArm");
            soldier.RightArm.localPosition = new Vector3(0.34f, 1.34f, 0f);
            BuildBattleArm(soldier.LeftArm, armor, steel, leather);
            BuildBattleArm(soldier.RightArm, armor, steel, leather);

            if (soldier.Unit == 1)
                BuildBattleBow(soldier);
            else if (soldier.Unit == 2)
                BuildBattleCrossbow(soldier, steel, leather, gold);
            else
            {
                soldier.Sword = BuildBattleSword(soldier.RightArm, steel,
                    leather);
                if (soldier.Unit == 0)
                {
                    BuildBattleShield(soldier.LeftArm, armor, steel, gold);
                    soldier.Lance = BuildBattleLance(soldier.RightArm,
                        steel, leather);
                    soldier.Sword.SetActive(false);
                }
                if (mounted)
                    soldier.Lance = BuildBattleLance(soldier.RightArm,
                        steel, leather);
            }
            if (mounted)
            {
                soldier.Sword.SetActive(false);
                soldier.Lance.SetActive(true);
            }

            soldier.Torso = CreateBattleObject(soldier.Model,
                "TorsoPivot");
            soldier.Torso.localPosition = new Vector3(0f, 1.08f, 0f);
            for (int i = soldier.Model.childCount - 2; i >= 0; i--)
            {
                Transform child = soldier.Model.GetChild(i);
                if (child == soldier.LeftLeg || child == soldier.RightLeg)
                    continue;
                if (child == soldier.DismountedLegsRoot) continue;
                child.SetParent(soldier.Torso, true);
            }
            soldier.LeftArmHomePosition = soldier.LeftArm.localPosition;
            soldier.RightArmHomePosition = soldier.RightArm.localPosition;
        }

        private void BuildBattleLeg(Transform leg, Color leather,
            Color darkArmor, Color steel, bool mounted, int side)
        {
            if (mounted)
            {
                CreateBattleEllipsoid(leg, "ArmoredThigh",
                    new Vector3(side * 0.12f, -0.07f, 0.10f),
                    new Vector3(0.16f, 0.14f, 0.16f), darkArmor,
                    new Vector3(0f, 0f, -side * 28f));
                CreateBattleEllipsoid(leg, "RidingKnee",
                    new Vector3(side * 0.24f, -0.21f, 0.18f),
                    new Vector3(0.14f, 0.12f, 0.15f), steel,
                    new Vector3(0f, 0f, -side * 14f));
                CreateBattleEllipsoid(leg, "RidingGreave",
                    new Vector3(side * 0.30f, -0.37f, 0.10f),
                    new Vector3(0.10f, 0.17f, 0.12f), darkArmor,
                    new Vector3(0f, 0f, side * 10f));
                CreateBattlePart(leg, "RidingShinPlate",
                    PrimitiveType.Cube,
                    new Vector3(side * 0.30f, -0.37f, -0.005f),
                    new Vector3(0.095f, 0.20f, 0.035f), steel,
                    new Vector3(0f, 0f, side * 10f));
                CreateBattlePart(leg, "RidingBoot",
                    PrimitiveType.Cube,
                    new Vector3(side * 0.30f, -0.48f, 0.18f),
                    new Vector3(0.20f, 0.12f, 0.32f), leather,
                    new Vector3(8f, 0f, 0f));
                return;
            }

            CreateBattleEllipsoid(leg, "Greave",
                new Vector3(0f, -0.20f, 0f),
                new Vector3(0.18f, 0.28f, 0.20f), darkArmor,
                Vector3.zero);
            CreateBattlePart(leg, "ShinPlate", PrimitiveType.Cube,
                new Vector3(0f, -0.19f, -0.11f),
                new Vector3(0.14f, 0.29f, 0.035f), steel, Vector3.zero);
            CreateBattlePart(leg, "Boot", PrimitiveType.Cube,
                new Vector3(0f, -0.48f, 0.055f),
                new Vector3(0.20f, 0.12f, 0.32f), leather, Vector3.zero);
        }

        private void BuildBattleArm(Transform arm, Color armor, Color steel,
            Color leather)
        {
            CreateBattleEllipsoid(arm, "ArmGuard",
                new Vector3(0f, -0.18f, 0f),
                new Vector3(0.15f, 0.25f, 0.16f), armor, Vector3.zero);
            CreateBattlePart(arm, "Bracer", PrimitiveType.Cube,
                new Vector3(0f, -0.36f, -0.025f),
                new Vector3(0.18f, 0.18f, 0.20f), steel, Vector3.zero);
            CreateBattleEllipsoid(arm, "Glove",
                new Vector3(0f, -0.46f, 0.06f),
                new Vector3(0.18f, 0.14f, 0.18f), leather, Vector3.zero);
        }

        private void BuildBattleHorse(BattleSoldierVisual soldier,
            Color factionColor)
        {
            soldier.HorseRoot = CreateBattleObject(_battleWorld.transform,
                "Horse_" + (soldier.Squad.PlayerSide ? "A" : "D") +
                soldier.Slot);
            soldier.HorseRoot.rotation = soldier.Root.rotation;
            Color coat = new Color(0.38f, 0.23f, 0.15f);
            Color coatLight = new Color(0.58f, 0.37f, 0.22f);
            Vector3[] bodyStations =
            {
                new Vector3(0f, 0.84f, -0.84f),
                new Vector3(0f, 0.88f, -0.70f),
                new Vector3(0f, 0.92f, -0.43f),
                new Vector3(0f, 0.92f, -0.08f),
                new Vector3(0f, 0.91f, 0.26f),
                new Vector3(0f, 0.97f, 0.53f),
                new Vector3(0f, 1.02f, 0.66f)
            };
            Vector2[] bodyRadii =
            {
                new Vector2(0.04f, 0.06f),
                new Vector2(0.22f, 0.27f),
                new Vector2(0.29f, 0.36f),
                new Vector2(0.31f, 0.37f),
                new Vector2(0.29f, 0.35f),
                new Vector2(0.23f, 0.31f),
                new Vector2(0.08f, 0.16f)
            };
            CreateBattleMeshPart(soldier.HorseRoot, "HorseBody",
                GetBattleLoftMesh("horse-barrel", bodyStations, bodyRadii),
                Vector3.zero, Vector3.one, coat, Vector3.zero);

            Vector3[] neckStations =
            {
                new Vector3(0f, 1.02f, 0.36f),
                new Vector3(0f, 1.14f, 0.43f),
                new Vector3(0f, 1.34f, 0.56f),
                new Vector3(0f, 1.52f, 0.72f),
                new Vector3(0f, 1.59f, 0.86f)
            };
            Vector2[] neckRadii =
            {
                new Vector2(0.22f, 0.23f),
                new Vector2(0.24f, 0.25f),
                new Vector2(0.21f, 0.23f),
                new Vector2(0.16f, 0.18f),
                new Vector2(0.10f, 0.13f)
            };
            CreateBattleMeshPart(soldier.HorseRoot, "HorseNeck",
                GetBattleLoftMesh("horse-neck", neckStations, neckRadii),
                Vector3.zero, Vector3.one, coatLight, Vector3.zero);
            CreateBattleEllipsoid(soldier.HorseRoot, "HorseHead",
                new Vector3(0f, 1.58f, 0.96f),
                new Vector3(0.20f, 0.24f, 0.28f), coat, Vector3.zero);
            CreateBattleEllipsoid(soldier.HorseRoot, "HorseMuzzle",
                new Vector3(0f, 1.45f, 1.18f),
                new Vector3(0.16f, 0.12f, 0.19f), coatLight,
                new Vector3(-12f, 0f, 0f));
            CreateBattleEllipsoid(soldier.HorseRoot, "HorseJaw",
                new Vector3(0f, 1.43f, 1.04f),
                new Vector3(0.14f, 0.09f, 0.16f), coat,
                Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBattleEllipsoid(soldier.HorseRoot, "HorseEar",
                    new Vector3(side * 0.09f, 1.82f, 0.83f),
                    new Vector3(0.055f, 0.15f, 0.07f), coatLight,
                    new Vector3(-12f, 0f, side * 12f));
                CreateBattleEllipsoid(soldier.HorseRoot, "HorseEye",
                    new Vector3(side * 0.17f, 1.63f, 1.02f),
                    new Vector3(0.035f, 0.035f, 0.028f),
                    new Color(0.12f, 0.09f, 0.07f), Vector3.zero);
                CreateBattleEllipsoid(soldier.HorseRoot, "HorseNostril",
                    new Vector3(side * 0.115f, 1.48f, 1.32f),
                    new Vector3(0.025f, 0.035f, 0.018f),
                    new Color(0.20f, 0.12f, 0.08f),
                    new Vector3(0f, 0f, side * 12f));
            }
            Vector3[] maneStations =
            {
                new Vector3(0f, 1.20f, 0.40f),
                new Vector3(0f, 1.37f, 0.52f),
                new Vector3(0f, 1.56f, 0.68f),
                new Vector3(0f, 1.70f, 0.82f)
            };
            Vector2[] maneRadii =
            {
                new Vector2(0.055f, 0.05f),
                new Vector2(0.06f, 0.055f),
                new Vector2(0.055f, 0.05f),
                new Vector2(0.025f, 0.03f)
            };
            CreateBattleMeshPart(soldier.HorseRoot, "HorseMane",
                GetBattleLoftMesh("horse-mane", maneStations, maneRadii),
                Vector3.zero, Vector3.one, new Color(0.20f, 0.14f, 0.10f),
                Vector3.zero);
            Vector3[] tailStations =
            {
                new Vector3(0f, 0.88f, -0.76f),
                new Vector3(0f, 0.72f, -0.91f),
                new Vector3(0f, 0.50f, -1.02f),
                new Vector3(0f, 0.28f, -1.07f)
            };
            Vector2[] tailRadii =
            {
                new Vector2(0.07f, 0.08f),
                new Vector2(0.065f, 0.07f),
                new Vector2(0.045f, 0.05f),
                new Vector2(0.012f, 0.015f)
            };
            CreateBattleMeshPart(soldier.HorseRoot, "HorseTail",
                GetBattleLoftMesh("horse-tail", tailStations, tailRadii),
                Vector3.zero, Vector3.one, new Color(0.20f, 0.14f, 0.10f),
                Vector3.zero);

            soldier.HorseLegs = new Transform[4];
            soldier.HorseLowerLegs = new Transform[4];
            for (int i = 0; i < soldier.HorseLegs.Length; i++)
            {
                float x = i < 2 ? -0.20f : 0.20f;
                float z = i % 2 == 0 ? -0.49f : 0.49f;
                soldier.HorseLegs[i] = CreateBattleObject(
                    soldier.HorseRoot, "HorseUpperLeg");
                soldier.HorseLegs[i].localPosition =
                    new Vector3(x, 0.70f, z);
                CreateBattleEllipsoid(soldier.HorseLegs[i], "HorseThigh",
                    new Vector3(0f, -0.13f, 0f),
                    new Vector3(0.13f, 0.22f, 0.14f), coat,
                    Vector3.zero);
                CreateBattleEllipsoid(soldier.HorseLegs[i], "HorseKnee",
                    new Vector3(0f, -0.30f, 0f),
                    new Vector3(0.09f, 0.09f, 0.10f), coatLight,
                    Vector3.zero);
                soldier.HorseLowerLegs[i] = CreateBattleObject(
                    soldier.HorseLegs[i], "HorseLowerLeg");
                soldier.HorseLowerLegs[i].localPosition =
                    new Vector3(0f, -0.31f, 0f);
                CreateBattleEllipsoid(soldier.HorseLowerLegs[i],
                    "HorseCannon", new Vector3(0f, -0.14f, 0f),
                    new Vector3(0.065f, 0.19f, 0.075f), coat,
                    Vector3.zero);
                CreateBattleEllipsoid(soldier.HorseLowerLegs[i], "Hoof",
                    new Vector3(0f, -0.35f, 0.025f),
                    new Vector3(0.12f, 0.07f, 0.15f),
                    new Color(0.18f, 0.16f, 0.14f), Vector3.zero);
            }
            CreateBattleEllipsoid(soldier.HorseRoot, "Saddle",
                new Vector3(0f, 1.18f, -0.06f),
                new Vector3(0.34f, 0.11f, 0.38f),
                new Color(0.31f, 0.17f, 0.10f), Vector3.zero);
            CreateBattleEllipsoid(soldier.HorseRoot, "SaddlePommel",
                new Vector3(0f, 1.24f, 0.22f),
                new Vector3(0.20f, 0.12f, 0.10f),
                new Color(0.38f, 0.22f, 0.12f), Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBattlePart(soldier.HorseRoot, "StirrupStrap",
                    PrimitiveType.Cylinder,
                    new Vector3(side * 0.34f, 0.88f, 0.18f),
                    new Vector3(0.025f, 0.16f, 0.025f),
                    new Color(0.25f, 0.16f, 0.11f), Vector3.zero);
                CreateBattlePart(soldier.HorseRoot, "StirrupOuter",
                    PrimitiveType.Cube,
                    new Vector3(side * 0.41f, 0.79f, 0.18f),
                    new Vector3(0.035f, 0.17f, 0.035f),
                    new Color(0.73f, 0.72f, 0.65f), Vector3.zero);
                CreateBattlePart(soldier.HorseRoot, "StirrupFootplate",
                    PrimitiveType.Cube,
                    new Vector3(side * 0.38f, 0.70f, 0.18f),
                    new Vector3(0.16f, 0.035f, 0.14f),
                    new Color(0.73f, 0.72f, 0.65f), Vector3.zero);
            }
            Color barding = soldier.Unit == 4
                ? new Color(0.61f, 0.68f, 0.70f)
                : Color.Lerp(factionColor, coat, 0.4f);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBattleEllipsoid(soldier.HorseRoot, "HorseBarding",
                    new Vector3(side * 0.28f, 0.89f, -0.02f),
                    new Vector3(0.065f, 0.30f, 0.57f), barding,
                    new Vector3(0f, 0f, side * -3f));
                if (soldier.Unit == 4)
                    CreateBattleEllipsoid(soldier.HorseRoot, "BardingRidge",
                        new Vector3(side * 0.34f, 0.91f, -0.02f),
                        new Vector3(0.025f, 0.025f, 0.50f),
                        new Color(0.88f, 0.74f, 0.43f), Vector3.zero);
            }
            if (soldier.Unit == 4)
                CreateBattleEllipsoid(soldier.HorseRoot, "HorseChamfron",
                    new Vector3(0f, 1.63f, 1.10f),
                    new Vector3(0.14f, 0.19f, 0.045f), barding,
                    new Vector3(-12f, 0f, 0f));
            soldier.HorseHitbox =
                soldier.HorseRoot.gameObject.AddComponent<BoxCollider>();
            soldier.HorseHitbox.isTrigger = true;
            soldier.HorseHitbox.center = new Vector3(0f, 0.92f, 0.18f);
            soldier.HorseHitbox.size = new Vector3(0.94f, 1.86f, 2.14f);
        }

        private void BuildBattleBow(BattleSoldierVisual soldier)
        {
            Transform bow = CreateBattleObject(soldier.LeftArm, "Bow");
            bow.localPosition = new Vector3(0f, -0.24f, 0.18f);
            Color wood = new Color(0.55f, 0.35f, 0.17f);
            CreateBattlePart(bow, "BowUpper", PrimitiveType.Capsule,
                new Vector3(0f, 0.17f, 0f),
                new Vector3(0.035f, 0.25f, 0.035f), wood,
                new Vector3(0f, 0f, -18f));
            CreateBattlePart(bow, "BowLower", PrimitiveType.Capsule,
                new Vector3(0f, -0.17f, 0f),
                new Vector3(0.035f, 0.25f, 0.035f), wood,
                new Vector3(0f, 0f, 18f));
            soldier.BowString = CreateBattlePart(bow, "BowString",
                PrimitiveType.Cube,
                new Vector3(0f, 0f, 0.025f),
                new Vector3(0.015f, 0.47f, 0.015f), Color.white,
                Vector3.zero);
            soldier.NockedArrow = CreateBattleObject(bow, "NockedArrow");
            CreateBattlePart(soldier.NockedArrow, "ArrowShaft",
                PrimitiveType.Cube, new Vector3(0f, 0f, 0.10f),
                new Vector3(0.025f, 0.025f, 0.66f), wood,
                Vector3.zero);
            CreateBattlePart(soldier.NockedArrow, "ArrowHead",
                PrimitiveType.Sphere, new Vector3(0f, 0f, 0.46f),
                new Vector3(0.06f, 0.06f, 0.10f),
                new Color(0.76f, 0.80f, 0.79f), Vector3.zero);
        }

        private void BuildBattleCrossbow(BattleSoldierVisual soldier,
            Color steel, Color leather, Color gold)
        {
            Transform crossbow = CreateBattleObject(soldier.RightArm,
                "RepeatingCrossbow");
            crossbow.localPosition = new Vector3(0f, -0.30f, 0.26f);
            CreateBattlePart(crossbow, "Stock", PrimitiveType.Cube,
                new Vector3(0f, 0f, 0.05f),
                new Vector3(0.11f, 0.11f, 0.52f), leather, Vector3.zero);
            CreateBattlePart(crossbow, "BowLimbs", PrimitiveType.Cube,
                new Vector3(0f, 0.04f, 0.28f),
                new Vector3(0.62f, 0.07f, 0.08f), steel, Vector3.zero);
            CreateBattlePart(crossbow, "BoltMagazine", PrimitiveType.Cube,
                new Vector3(0f, 0.12f, 0.02f),
                new Vector3(0.16f, 0.19f, 0.36f), gold, Vector3.zero);
        }

        private GameObject BuildBattleSword(Transform arm, Color steel,
            Color leather)
        {
            Transform sword = CreateBattleObject(arm, "Sword");
            sword.localPosition = new Vector3(0f, -0.48f, 0.15f);
            CreateBattlePart(sword, "SwordBlade", PrimitiveType.Cube,
                new Vector3(0f, -0.34f, 0.04f),
                new Vector3(0.055f, 0.66f, 0.08f), steel,
                new Vector3(0f, 0f, -8f));
            CreateBattlePart(sword, "SwordGuard", PrimitiveType.Cube,
                new Vector3(0f, 0f, 0.04f),
                new Vector3(0.23f, 0.06f, 0.10f),
                new Color(0.85f, 0.67f, 0.31f), Vector3.zero);
            CreateBattlePart(sword, "SwordGrip", PrimitiveType.Cube,
                new Vector3(0f, 0.12f, 0.04f),
                new Vector3(0.08f, 0.22f, 0.08f), leather, Vector3.zero);
            return sword.gameObject;
        }

        private GameObject BuildBattleLance(Transform arm, Color steel,
            Color leather)
        {
            Transform lance = CreateBattleObject(arm, "Lance");
            lance.localPosition = new Vector3(0f, -0.10f, 0.38f);
            lance.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateBattlePart(lance, "LanceShaft", PrimitiveType.Cylinder,
                Vector3.zero, new Vector3(0.035f, 0.72f, 0.035f), leather,
                Vector3.zero);
            CreateBattlePart(lance, "LanceHead", PrimitiveType.Sphere,
                new Vector3(0f, 0f, 0.78f),
                new Vector3(0.10f, 0.22f, 0.10f), steel,
                Vector3.zero);
            return lance.gameObject;
        }

        private void BuildBattleShield(Transform arm, Color armor,
            Color steel, Color gold)
        {
            Transform shield = CreateBattleObject(arm, "Shield");
            shield.localPosition = new Vector3(-0.10f, -0.28f, 0.15f);
            CreateBattlePart(shield, "ShieldFace", PrimitiveType.Cube,
                Vector3.zero, new Vector3(0.43f, 0.60f, 0.09f), armor,
                Vector3.zero);
            CreateBattlePart(shield, "ShieldBoss", PrimitiveType.Sphere,
                new Vector3(0f, 0f, -0.06f),
                new Vector3(0.16f, 0.18f, 0.08f), steel, Vector3.zero);
            CreateBattlePart(shield, "ShieldRim", PrimitiveType.Cube,
                new Vector3(0f, 0f, -0.05f),
                new Vector3(0.06f, 0.55f, 0.035f), gold, Vector3.zero);
        }

        private void BuildBattleSiegeEngine(BattleSoldierVisual soldier,
            Color factionColor)
        {
            Color wood = new Color(0.34f, 0.23f, 0.13f);
            if (soldier.Unit == 5)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    CreateBattlePart(soldier.Root, "CatapultWheel",
                        PrimitiveType.Cylinder,
                        new Vector3(side * 0.46f, 0.42f, -0.1f),
                        new Vector3(0.12f, 0.12f, 0.60f), wood,
                        new Vector3(90f, 0f, 0f));
                    CreateBattlePart(soldier.Root, "CatapultBeam",
                        PrimitiveType.Cube,
                        new Vector3(side * 0.36f, 0.78f, 0f),
                        new Vector3(0.12f, 0.12f, 1.22f), factionColor,
                        new Vector3(-24f, 0f, 0f));
                }
                CreateBattlePart(soldier.Root, "CatapultFrame",
                    PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f),
                    new Vector3(0.20f, 0.92f, 0.18f), wood,
                    Vector3.zero);
                soldier.SiegeAttackPart = CreateBattlePart(
                    soldier.Root, "CatapultArm",
                    PrimitiveType.Cube, new Vector3(0f, 1.15f, 0.16f),
                    new Vector3(0.13f, 0.13f, 1.50f), wood,
                    new Vector3(-22f, 0f, 0f));
            }
            else
            {
                CreateBattlePart(soldier.Root, "RamCanopy",
                    PrimitiveType.Cube, new Vector3(0f, 1.25f, 0f),
                    new Vector3(1.05f, 0.20f, 1.65f), factionColor,
                    Vector3.zero);
                soldier.SiegeAttackPart = CreateBattlePart(
                    soldier.Root, "RamBeam",
                    PrimitiveType.Cylinder, new Vector3(0f, 0.82f, 0.45f),
                    new Vector3(0.12f, 0.90f, 0.12f), wood,
                    new Vector3(90f, 0f, 0f));
                CreateBattlePart(soldier.Root, "RamHead",
                    PrimitiveType.Sphere, new Vector3(0f, 0.82f, 1.38f),
                    new Vector3(0.35f, 0.30f, 0.30f),
                    new Color(0.64f, 0.69f, 0.69f), Vector3.zero);
                for (int side = -1; side <= 1; side += 2)
                    CreateBattlePart(soldier.Root, "RamWheel",
                        PrimitiveType.Cylinder,
                        new Vector3(side * 0.48f, 0.35f, 0f),
                        new Vector3(0.14f, 0.14f, 0.55f), wood,
                        new Vector3(90f, 0f, 0f));
            }
        }

        private void UpdateBattleSoldiers(Squad squad, float dt, bool moving)
        {
            bool alive = squad.Troops + squad.Marching + squad.Reserve > 1f;
            foreach (BattleSoldierVisual soldier in squad.Soldiers)
            {
                if (soldier == null || soldier.Root == null) continue;
                soldier.Root.gameObject.SetActive(alive);
                if (soldier.HorseRoot != null)
                    soldier.HorseRoot.gameObject.SetActive(alive);
                if (!alive) continue;

                UpdateBattleSoldierPosition(soldier, moving, dt);
                if (soldier.Dismounting)
                    UpdateDismount(soldier, dt);
                if (soldier.HorseDown)
                    UpdateFallenHorse(soldier);
                else if (soldier.IsMounted)
                    AnimateHorse(soldier, moving);

                soldier.AttackCooldown -= dt;
                if (soldier.Attacking)
                    UpdateBattleAttack(soldier, dt);
                else if (soldier.AttackCooldown <= 0f &&
                         HasBattleTarget(soldier))
                    BeginBattleAttack(soldier);
            }
        }

        private void UpdateBattleSoldierPosition(BattleSoldierVisual soldier,
            bool moving, float dt)
        {
            Squad squad = soldier.Squad;
            float x = squad.Pos.x * 0.03f + (soldier.Slot - 1) * 0.72f;
            float z = squad.Pos.y * 0.024f + (soldier.Slot - 1) * 0.16f;
            Vector3 position = new Vector3(x, 0f, z);
            soldier.Root.position = position;
            if (soldier.HorseRoot != null && !soldier.HorseDown)
                soldier.HorseRoot.position = position;

            float gait = moving
                ? Mathf.Sin(_elapsed * 10f + soldier.Slot * 2.3f) : 0f;
            if (soldier.IsMounted && soldier.Model != null &&
                !soldier.Dismounting)
            {
                soldier.Model.localPosition = soldier.MountedModelPosition +
                    Vector3.up * (Mathf.Abs(gait) * 0.025f);
                soldier.Model.localRotation =
                    soldier.MountedModelRotation *
                    Quaternion.Euler(gait * 1.6f, 0f, 0f);
            }
            float legSwing = soldier.IsMounted ? 4f : 28f;
            if (soldier.LeftLeg != null && !soldier.Dismounting)
                soldier.LeftLeg.localRotation =
                    Quaternion.Euler(gait * legSwing, 0f, 0f);
            if (soldier.RightLeg != null && !soldier.Dismounting)
                soldier.RightLeg.localRotation =
                    Quaternion.Euler(-gait * legSwing, 0f, 0f);
            float armSwing = soldier.IsMounted ? 3f : 14f;
            if (soldier.LeftArm != null && !soldier.Attacking)
                soldier.LeftArm.localRotation =
                    Quaternion.Euler(-gait * armSwing, 0f, 0f);
            if (soldier.RightArm != null && !soldier.Attacking)
                soldier.RightArm.localRotation =
                    Quaternion.Euler(gait * armSwing, 0f, 0f);

            if (soldier.Unit >= 5 && soldier.SiegeAttackPart != null &&
                soldier.Attacking)
            {
                float swing = Mathf.Sin(soldier.AttackTime * 10f) * 15f;
                soldier.SiegeAttackPart.localRotation =
                    Quaternion.Euler(-22f + swing, 0f, 0f);
            }
        }

        private void AnimateHorse(BattleSoldierVisual soldier, bool moving)
        {
            if (soldier.HorseLegs == null) return;
            for (int i = 0; i < soldier.HorseLegs.Length; i++)
            {
                float phase = _elapsed * 10f + soldier.Slot * 2.1f +
                    (i % 2 == 0 ? 0f : Mathf.PI) +
                    (i < 2 ? 0f : Mathf.PI * 0.65f);
                float gait = moving ? Mathf.Sin(phase) : 0f;
                soldier.HorseLegs[i].localRotation =
                    Quaternion.Euler(gait * 22f, 0f, 0f);
                if (soldier.HorseLowerLegs != null &&
                    soldier.HorseLowerLegs[i] != null)
                {
                    float kneeBend = moving
                        ? Mathf.Max(0f, -gait) * 30f : 0f;
                    soldier.HorseLowerLegs[i].localRotation =
                        Quaternion.Euler(kneeBend, 0f, 0f);
                }
            }
        }

        private void UpdateFallenHorse(BattleSoldierVisual soldier)
        {
            if (soldier.HorseRoot == null) return;
            float fall = soldier.Dismounting
                ? Mathf.Clamp01(soldier.DismountTime / 0.55f) : 1f;
            float facing = soldier.Squad.PlayerSide ? 1f : -1f;
            soldier.HorseRoot.localRotation = Quaternion.Euler(0f,
                facing * 90f, facing * 78f * fall);
            soldier.HorseRoot.position = soldier.HorseFallPosition;
            if (soldier.HorseHitbox != null)
                soldier.HorseHitbox.enabled = false;
        }

        private void UpdateDismount(BattleSoldierVisual soldier, float dt)
        {
            soldier.DismountTime += dt;
            float progress = Mathf.Clamp01(soldier.DismountTime / 0.62f);
            float eased = progress * progress * (3f - 2f * progress);
            soldier.Model.localPosition = Vector3.Lerp(
                soldier.MountedModelPosition, Vector3.zero, eased);
            Quaternion fallPose = Quaternion.Euler(
                68f * (1f - eased), 0f,
                (soldier.Slot - 1) * 8f * (1f - eased));
            soldier.Model.localRotation = Quaternion.Slerp(
                soldier.MountedModelRotation, fallPose, eased);
            soldier.Model.localScale = Vector3.Lerp(
                soldier.MountedModelScale, Vector3.one, eased);
            if (progress >= 0.82f && !soldier.DismountLegsSwapped &&
                soldier.DismountedLegsRoot != null)
            {
                soldier.LeftLeg.gameObject.SetActive(false);
                soldier.RightLeg.gameObject.SetActive(false);
                soldier.DismountedLegsRoot.gameObject.SetActive(true);
                soldier.LeftLeg = soldier.DismountedLeftLeg;
                soldier.RightLeg = soldier.DismountedRightLeg;
                soldier.DismountLegsSwapped = true;
            }
            if (progress < 1f) return;
            soldier.Dismounting = false;
            soldier.Model.localPosition = Vector3.zero;
            soldier.Model.localRotation = Quaternion.identity;
            soldier.Model.localScale = Vector3.one;
        }

        private bool HasBattleTarget(BattleSoldierVisual soldier)
        {
            foreach (BattleSoldierVisual enemy in _battleSoldiers)
            {
                if (enemy.Squad.PlayerSide == soldier.Squad.PlayerSide ||
                    enemy.Root == null || !enemy.Root.gameObject.activeSelf)
                    continue;
                float distance = Vector3.Distance(soldier.Root.position,
                    enemy.Root.position);
                if (soldier.Unit == 1 || soldier.Unit == 2 ||
                    soldier.Unit >= 5 || distance <= 4.5f)
                    return true;
            }
            return false;
        }

        private void BeginBattleAttack(BattleSoldierVisual soldier)
        {
            soldier.Attacking = true;
            soldier.AttackTime = 0f;
            soldier.ProjectileReleased = false;
            soldier.AttackDuration = soldier.Unit == 1 ? 1.05f :
                soldier.Unit == 2 ? 0.90f :
                soldier.Unit >= 5 ? 2.1f :
                soldier.Unit == 0 ? 0.95f :
                soldier.IsMounted ? 1.05f : 0.90f;
        }

        private void UpdateBattleAttack(BattleSoldierVisual soldier, float dt)
        {
            soldier.AttackTime += dt;
            float phase = Mathf.Clamp01(
                soldier.AttackTime / soldier.AttackDuration);
            if (soldier.Unit == 1 || soldier.Unit == 2)
            {
                float draw = phase < 0.45f
                    ? phase / 0.45f
                    : 1f - Mathf.Clamp01((phase - 0.45f) / 0.40f);
                if (soldier.Torso != null)
                    soldier.Torso.localRotation =
                        Quaternion.Euler(5f * draw, 0f, 0f);
                if (soldier.LeftArm != null)
                    soldier.LeftArm.localRotation = soldier.Unit == 1
                        ? Quaternion.Euler(-72f * draw, 0f, -8f * draw)
                        : Quaternion.Euler(-42f * draw, 0f, -8f * draw);
                if (soldier.RightArm != null)
                    soldier.RightArm.localRotation = soldier.Unit == 1
                        ? Quaternion.Euler(64f * draw, 0f, 18f * draw)
                        : Quaternion.Euler(-68f * draw, 0f, 0f);
                if (soldier.BowString != null)
                    soldier.BowString.localPosition = new Vector3(
                        0f, 0f, 0.025f - 0.18f * draw);
                if (soldier.NockedArrow != null)
                    soldier.NockedArrow.localPosition = new Vector3(
                        0f, 0f, -0.18f * draw);
                if (phase >= 0.45f && !soldier.ProjectileReleased)
                {
                    soldier.ProjectileReleased = true;
                    if (soldier.NockedArrow != null)
                        soldier.NockedArrow.gameObject.SetActive(false);
                    SpawnBattleArrow(soldier);
                }
            }
            else if (soldier.Unit < 5)
            {
                float windup = phase < 0.36f
                    ? phase / 0.36f
                    : Mathf.Clamp01((1f - phase) / 0.64f);
                float strike = phase >= 0.36f && phase < 0.70f
                    ? Mathf.Sin((phase - 0.36f) / 0.34f * Mathf.PI) : 0f;
                if (soldier.Lance != null &&
                    soldier.Lance.activeSelf)
                {
                    if (soldier.Torso != null)
                        soldier.Torso.localRotation = Quaternion.Euler(
                            8f * windup - 14f * strike,
                            -10f * windup + 8f * strike, 0f);
                    if (soldier.RightArm != null)
                    {
                        soldier.RightArm.localPosition =
                            soldier.RightArmHomePosition +
                            Vector3.forward * (0.32f * strike);
                        soldier.RightArm.localRotation =
                            Quaternion.Euler(-18f * windup, 0f,
                                -10f * windup);
                    }
                    if (soldier.LeftArm != null)
                        soldier.LeftArm.localRotation =
                            Quaternion.Euler(0f, 0f, -12f * strike);
                }
                else
                {
                    if (soldier.Torso != null)
                        soldier.Torso.localRotation = Quaternion.Euler(
                            4f * windup - 5f * strike,
                            -18f * windup + 32f * strike,
                            7f * windup - 5f * strike);
                    if (soldier.RightArm != null)
                        soldier.RightArm.localRotation = Quaternion.Euler(
                            -38f * windup - 50f * strike, 0f,
                            62f * windup - 128f * strike);
                    if (soldier.LeftArm != null)
                        soldier.LeftArm.localRotation =
                            Quaternion.Euler(8f * strike, 0f,
                                -20f * strike);
                }
            }
            else if (soldier.SiegeAttackPart != null)
            {
                float recoil = Mathf.Sin(phase * Mathf.PI);
                soldier.SiegeAttackPart.localRotation =
                    Quaternion.Euler(-22f - 18f * recoil, 0f, 0f);
            }

            if (phase < 1f) return;
            soldier.Attacking = false;
            if (soldier.Torso != null)
                soldier.Torso.localRotation = Quaternion.identity;
            soldier.AttackCooldown = soldier.Unit == 1 ? 1.4f :
                soldier.Unit == 2 ? 1.0f :
                soldier.Unit >= 5 ? 1.8f :
                soldier.IsMounted ? 0.9f : 1.15f;
            if (soldier.RightArm != null)
            {
                soldier.RightArm.localRotation = Quaternion.identity;
                soldier.RightArm.localPosition =
                    soldier.RightArmHomePosition;
            }
            if (soldier.LeftArm != null)
            {
                soldier.LeftArm.localRotation = Quaternion.identity;
                soldier.LeftArm.localPosition = soldier.LeftArmHomePosition;
            }
            if (soldier.BowString != null)
                soldier.BowString.localPosition =
                    new Vector3(0f, 0f, 0.025f);
            if (soldier.NockedArrow != null)
            {
                soldier.NockedArrow.localPosition = Vector3.zero;
                soldier.NockedArrow.gameObject.SetActive(true);
            }
            if (soldier.SiegeAttackPart != null)
                soldier.SiegeAttackPart.localRotation =
                    soldier.Unit == 5
                        ? Quaternion.Euler(-22f, 0f, 0f)
                        : Quaternion.Euler(90f, 0f, 0f);
        }

        private void SpawnBattleArrow(BattleSoldierVisual shooter)
        {
            BattleSoldierVisual target = FindBattleTarget(shooter);
            if (target == null) return;
            bool aimsAtHorse = target.IsMounted &&
                               _rng.NextDouble() < 0.58;
            Vector3 start = shooter.Root.TransformPoint(
                new Vector3(0f, 1.40f, 0.48f));
            Vector3 end = aimsAtHorse
                ? target.HorseRoot.TransformPoint(new Vector3(0f, 0.83f,
                    0.22f))
                : target.Root.TransformPoint(new Vector3(0f, 1.30f, 0f));

            Transform arrow = CreateBattleObject(_battleWorld.transform,
                "ArrowProjectile");
            arrow.position = start;
            CreateBattlePart(arrow, "ArrowShaft", PrimitiveType.Cube,
                Vector3.zero, new Vector3(0.035f, 0.035f, 0.82f),
                new Color(0.62f, 0.45f, 0.26f), Vector3.zero);
            CreateBattlePart(arrow, "ArrowHead", PrimitiveType.Sphere,
                new Vector3(0f, 0f, 0.43f),
                new Vector3(0.07f, 0.07f, 0.13f),
                new Color(0.76f, 0.80f, 0.79f), Vector3.zero);
            float distance = Vector3.Distance(start, end);
            _battleProjectiles.Add(new BattleProjectileVisual
            {
                Root = arrow,
                Shooter = shooter,
                Start = start,
                End = end,
                Duration = Mathf.Clamp(distance / 20f, 0.45f, 1.7f),
            });
        }

        private BattleSoldierVisual FindBattleTarget(
            BattleSoldierVisual shooter)
        {
            BattleSoldierVisual nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (BattleSoldierVisual candidate in _battleSoldiers)
            {
                if (candidate.Squad.PlayerSide == shooter.Squad.PlayerSide ||
                    candidate.Root == null ||
                    !candidate.Root.gameObject.activeSelf)
                    continue;
                float distance = (candidate.Root.position -
                                  shooter.Root.position).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            return nearest;
        }

        private void UpdateBattleProjectiles(float dt)
        {
            for (int i = _battleProjectiles.Count - 1; i >= 0; i--)
            {
                BattleProjectileVisual projectile = _battleProjectiles[i];
                projectile.Elapsed += dt;
                float t = Mathf.Clamp01(
                    projectile.Elapsed / projectile.Duration);
                Vector3 position = Vector3.Lerp(projectile.Start,
                    projectile.End, t) + Vector3.up * (2.8f * 4f * t *
                    (1f - t));
                projectile.Root.position = position;
                Vector3 tangent = projectile.End - projectile.Start +
                                  Vector3.up * (2.8f * 4f * (1f - 2f * t));
                if (tangent.sqrMagnitude > 0.001f)
                    projectile.Root.rotation =
                        Quaternion.LookRotation(tangent);

                bool hit = false;
                foreach (BattleSoldierVisual target in _battleSoldiers)
                {
                    if (target.Squad.PlayerSide ==
                        projectile.Shooter.Squad.PlayerSide)
                        continue;
                    if (target.IsMounted && target.HorseHitbox != null &&
                        target.HorseHitbox.enabled)
                    {
                        Vector3 closest =
                            target.HorseHitbox.ClosestPoint(position);
                        if ((closest - position).sqrMagnitude <= 0.025f)
                        {
                            HitBattleHorse(target);
                            hit = true;
                            break;
                        }
                    }
                    if (target.Root != null &&
                        (target.Root.position + Vector3.up * 1.25f -
                         position).sqrMagnitude <= 0.10f)
                    {
                        hit = true;
                        break;
                    }
                }
                if (hit || t >= 1f)
                {
                    Destroy(projectile.Root.gameObject);
                    _battleProjectiles.RemoveAt(i);
                }
            }
        }

        private void HitBattleHorse(BattleSoldierVisual soldier)
        {
            if (!soldier.IsMounted || soldier.HorseDown) return;
            if (soldier.HorseRoot != null)
                soldier.HorseFallPosition = soldier.HorseRoot.position +
                    Vector3.up * 0.42f;
            soldier.IsMounted = false;
            soldier.HorseDown = true;
            soldier.Dismounting = true;
            soldier.DismountLegsSwapped = false;
            soldier.DismountTime = 0f;
            soldier.Attacking = false;
            soldier.AttackCooldown = 0.9f;
            if (soldier.Torso != null)
                soldier.Torso.localRotation = Quaternion.identity;
            if (soldier.RightArm != null)
            {
                soldier.RightArm.localRotation = Quaternion.identity;
                soldier.RightArm.localPosition =
                    soldier.RightArmHomePosition;
            }
            if (soldier.LeftArm != null)
            {
                soldier.LeftArm.localRotation = Quaternion.identity;
                soldier.LeftArm.localPosition = soldier.LeftArmHomePosition;
            }
            if (soldier.HorseHitbox != null)
                soldier.HorseHitbox.enabled = false;
            if (soldier.Lance != null) soldier.Lance.SetActive(false);
            if (soldier.Sword != null) soldier.Sword.SetActive(true);
            SetStatus(L.Get("bs_horse_downed"));
        }

        private static Sprite _selectionRing;

        private void AnimateSquad(Squad squad, float dt, bool moving)
        {
            squad.AnimationTime += dt * (moving ? 1f : 0.65f);
            for (int i = 0; i < squad.Figures.Length; i++)
            {
                int frame = Mathf.FloorToInt(squad.AnimationTime *
                    (moving ? 5f : 1.5f) + i * 0.35f) %
                    squad.UnitFrames.Length;
                if (frame != squad.AnimationFrames[i])
                {
                    squad.Figures[i].sprite = squad.UnitFrames[frame];
                    squad.AnimationFrames[i] = frame;
                }
                float phase = squad.AnimationTime * (moving ? 17f : 3f) +
                              i * 2.1f;
                float bob = Mathf.Sin(phase) * (moving ? 2.2f : 0.7f);
                RectTransform figureRect =
                    squad.Figures[i].rectTransform;
                figureRect.anchoredPosition = new Vector2(
                    (i - 1) * 28f, (i == 1 ? 2f : -1f) + bob);
                figureRect.localRotation = Quaternion.Euler(0f, 0f,
                    moving ? Mathf.Sin(phase) * 2.5f : 0f);
            }
        }

        private Sprite CreateUnitSprite(int unit, Color factionColor,
            bool alternate)
        {
            const int width = 32;
            const int height = 42;
            Color32[] pixels = new Color32[width * height];
            Color main = factionColor;
            Color shadow = Color.Lerp(Color.black, factionColor, 0.30f);
            Color cloth = Color.Lerp(factionColor, Color.white, 0.24f);
            Color trim = new Color(0.88f, 0.68f, 0.30f);
            Color metal = new Color(0.66f, 0.72f, 0.74f);
            Color metalLight = new Color(0.86f, 0.88f, 0.83f);
            Color metalDark = new Color(0.27f, 0.33f, 0.36f);
            Color leather = new Color(0.30f, 0.19f, 0.12f);
            Color skin = new Color(0.78f, 0.54f, 0.38f);
            int stride = alternate ? 1 : 0;

            if (unit == 5)
            {
                // A timber siege engine with braced frame and visible wheels.
                DrawPixelLine(pixels, width, height, 3, 10, 28, 10,
                    leather);
                DrawPixelLine(pixels, width, height, 6, 10, 14, 22,
                    shadow);
                DrawPixelLine(pixels, width, height, 26, 10, 18, 22,
                    shadow);
                DrawPixelLine(pixels, width, height, 14, 13, 14, 36,
                    trim);
                DrawPixelLine(pixels, width, height, 14, 35,
                    alternate ? 25 : 23, alternate ? 30 : 31, leather);
                FillPixelRect(pixels, width, height, 7, 11, 15, 3, main);
                FillPixelRect(pixels, width, height, 8, 12, 13, 1,
                    metalLight);
                FillPixelCircle(pixels, width, height, 7 + stride, 7, 4,
                    leather);
                FillPixelCircle(pixels, width, height, 25 + stride, 7, 4,
                    leather);
                FillPixelCircle(pixels, width, height, 7 + stride, 7, 2,
                    metal);
                FillPixelCircle(pixels, width, height, 25 + stride, 7, 2,
                    metal);
                FillPixelRect(pixels, width, height, 11, 20, 7, 4, trim);
                FillPixelRect(pixels, width, height, 13, 23, 3, 10, shadow);
                DrawPixelLine(pixels, width, height, 12, 24, 16, 29,
                    cloth);
                return FinishUnitSprite(pixels, width, height);
            }
            if (unit == 6)
            {
                // Covered ram, reinforced roof and iron battering head.
                FillPixelRect(pixels, width, height, 3, 13, 25, 16,
                    leather);
                FillPixelRect(pixels, width, height, 5, 15, 21, 11, main);
                FillPixelRect(pixels, width, height, 7, 17, 17, 2, cloth);
                FillPixelRect(pixels, width, height, 5, 27, 21, 3, trim);
                DrawPixelLine(pixels, width, height, 5, 15, 2, 9, shadow);
                DrawPixelLine(pixels, width, height, 25, 15, 29, 9, shadow);
                DrawPixelLine(pixels, width, height, 26, 18,
                    alternate ? 30 : 31, 18, metalLight);
                FillPixelRect(pixels, width, height, 29, 16, 3, 5,
                    metalDark);
                FillPixelRect(pixels, width, height, 8, 30, 15, 3,
                    leather);
                int wheelOffset = alternate ? 1 : 0;
                FillPixelCircle(pixels, width, height, 8 + wheelOffset, 8,
                    5, leather);
                FillPixelCircle(pixels, width, height, 24 + wheelOffset, 8,
                    5, leather);
                FillPixelCircle(pixels, width, height, 8 + wheelOffset, 8,
                    2, metal);
                FillPixelCircle(pixels, width, height, 24 + wheelOffset, 8,
                    2, metal);
                return FinishUnitSprite(pixels, width, height);
            }

            if (unit == 3 || unit == 4)
            {
                Color horse = new Color(0.39f, 0.25f, 0.17f);
                Color horseLight = new Color(0.58f, 0.39f, 0.25f);

                // Mount silhouette, articulated legs and armored tack.
                DrawPixelLine(pixels, width, height, 8 + stride, 11,
                    6 + stride, 2, leather);
                DrawPixelLine(pixels, width, height, 12 - stride, 11,
                    13 - stride, 2, leather);
                DrawPixelLine(pixels, width, height, 21 + stride, 11,
                    23 + stride, 2, leather);
                DrawPixelLine(pixels, width, height, 25 - stride, 11,
                    27 - stride, 2, leather);
                FillPixelRect(pixels, width, height, 4, 12, 21, 9, horse);
                FillPixelRect(pixels, width, height, 7, 14, 14, 5,
                    horseLight);
                FillPixelRect(pixels, width, height, 21, 17, 6, 8, horse);
                FillPixelRect(pixels, width, height, 25, 20, 5, 3,
                    horseLight);
                FillPixelRect(pixels, width, height, 28, 20, 2, 1,
                    metalDark);
                DrawPixelLine(pixels, width, height, 5, 15, 2, 12,
                    leather);
                DrawPixelLine(pixels, width, height, 24, 16, 29, 12,
                    leather);
                FillPixelRect(pixels, width, height, 9, 18, 13, 3,
                    leather);
                DrawPixelLine(pixels, width, height, 12, 18, 24, 24,
                    trim);

                if (unit == 4)
                {
                    // Heavy cavalry wears barding as well as a plated rider.
                    FillPixelRect(pixels, width, height, 5, 13, 18, 7,
                        metalDark);
                    FillPixelRect(pixels, width, height, 6, 14, 16, 5,
                        metal);
                    FillPixelRect(pixels, width, height, 22, 18, 7, 5,
                        metal);
                    FillPixelRect(pixels, width, height, 27, 19, 4, 4,
                        metalDark);
                    for (int plate = 0; plate < 4; plate++)
                        DrawPixelLine(pixels, width, height, 7 + plate * 4,
                            14, 6 + plate * 4, 19, metalLight);
                    DrawPixelLine(pixels, width, height, 27, 18, 28, 24,
                        trim);
                }

                // Rider's boots, legs, lamellar coat, arm guards and helmet.
                FillPixelRect(pixels, width, height, 11, 18, 11, 3,
                    shadow);
                FillPixelRect(pixels, width, height, 11, 20, 3, 8,
                    leather);
                FillPixelRect(pixels, width, height, 18, 20, 3, 8,
                    leather);
                FillPixelRect(pixels, width, height, 10, 25, 5, 4, metal);
                FillPixelRect(pixels, width, height, 17, 25, 5, 4, metal);
                FillPixelRect(pixels, width, height, 10, 28, 6, 2, leather);
                FillPixelRect(pixels, width, height, 17, 28, 6, 2, leather);
                FillPixelRect(pixels, width, height, 11, 20, 10, 3,
                    shadow);
                FillPixelRect(pixels, width, height, 12, 22, 8, 8,
                    main);
                FillPixelRect(pixels, width, height, 11, 23, 2, 6,
                    metalDark);
                FillPixelRect(pixels, width, height, 19, 23, 2, 6,
                    metalDark);
                FillPixelRect(pixels, width, height, 12, 24, 8, 1,
                    metalLight);
                FillPixelRect(pixels, width, height, 12, 26, 8, 1,
                    trim);
                FillPixelRect(pixels, width, height, 12, 28, 8, 1,
                    metalLight);
                FillPixelRect(pixels, width, height, 10, 23, 3, 4,
                    metal);
                FillPixelRect(pixels, width, height, 19, 23, 3, 4,
                    metal);
                FillPixelRect(pixels, width, height, 14, 28, 5, 4,
                    skin);
                DrawHelmet(pixels, width, height, factionColor, metal,
                    metalLight, trim, alternate);
                FillPixelRect(pixels, width, height, 15, 30, 1, 1,
                    metalDark);
                FillPixelRect(pixels, width, height, 18, 30, 1, 1,
                    metalDark);
                FillPixelRect(pixels, width, height, 14, 28, 6, 1,
                    cloth);

                // The rider carries a long lance; the standard cavalry also
                // has a lighter cloth saddle while heavy cavalry is plated.
                DrawPixelLine(pixels, width, height, 27, 13, 29, 40,
                    leather);
                DrawPixelLine(pixels, width, height, 28, 38, 29, 41,
                    metalLight);
                DrawPixelLine(pixels, width, height, 10, 23, 7, 28,
                    trim);
                return FinishUnitSprite(pixels, width, height);
            }

            // Polearm, bow or repeating crossbow, drawn behind the soldier.
            if (unit == 0)
            {
                DrawPixelLine(pixels, width, height, 28, 3, 28, 40,
                    leather);
                DrawPixelLine(pixels, width, height, 28, 36, 28, 41,
                    metalLight);
                DrawPixelLine(pixels, width, height, 26, 36, 28, 41,
                    trim);
                DrawPixelLine(pixels, width, height, 30, 36, 28, 41,
                    trim);
            }
            else if (unit == 1)
            {
                DrawPixelLine(pixels, width, height, 25, 17, 29, 25,
                    trim);
                DrawPixelLine(pixels, width, height, 29, 25, 25, 34,
                    trim);
                DrawPixelLine(pixels, width, height, 25, 17, 25, 34,
                    metalLight);
                DrawPixelLine(pixels, width, height, 19, 24, 30, 24,
                    leather);
                DrawPixelLine(pixels, width, height, 9, 20, 5, 28,
                    leather);
                FillPixelRect(pixels, width, height, 7, 18, 3, 7, trim);
            }
            else if (unit == 2)
            {
                FillPixelRect(pixels, width, height, 22, 22, 9, 3,
                    leather);
                FillPixelRect(pixels, width, height, 25, 20, 2, 7,
                    trim);
                DrawPixelLine(pixels, width, height, 27, 18, 31, 18,
                    metalLight);
                DrawPixelLine(pixels, width, height, 28, 17, 28, 20,
                    metalLight);
                FillPixelRect(pixels, width, height, 9, 18, 3, 7, trim);
            }

            DrawPixelLine(pixels, width, height, 12, 11, 10 + stride, 3,
                leather);
            DrawPixelLine(pixels, width, height, 19, 11, 21 - stride, 3,
                leather);
            FillPixelRect(pixels, width, height, 9, 3, 5, 8, metalDark);
            FillPixelRect(pixels, width, height, 10, 4, 3, 6, metal);
            FillPixelRect(pixels, width, height, 17, 3, 5, 8, metalDark);
            FillPixelRect(pixels, width, height, 18, 4, 3, 6, metal);
            FillPixelRect(pixels, width, height, 9, 3, 5, 2, metalLight);
            FillPixelRect(pixels, width, height, 17, 3, 5, 2, metalLight);
            FillPixelRect(pixels, width, height, 8, 10, 16, 5,
                shadow);
            FillPixelRect(pixels, width, height, 9, 11, 14, 3, cloth);
            FillPixelRect(pixels, width, height, 10, 14, 12, 12,
                metalDark);
            FillPixelRect(pixels, width, height, 11, 15, 10, 10, main);
            FillPixelRect(pixels, width, height, 12, 15, 8, 1,
                metalLight);
            for (int row = 0; row < 4; row++)
            {
                int y = 17 + row * 2;
                FillPixelRect(pixels, width, height, 12, y, 7, 1,
                    row % 2 == 0 ? trim : cloth);
                FillPixelRect(pixels, width, height, 13 + row % 2, y + 1,
                    1, 1, metalLight);
            }
            FillPixelRect(pixels, width, height, 10, 14, 3, 3,
                metalLight);
            FillPixelRect(pixels, width, height, 20, 14, 3, 3,
                metalLight);
            FillPixelRect(pixels, width, height, 9, 16, 3, 7,
                metalDark);
            FillPixelRect(pixels, width, height, 10, 17, 2, 5, metal);
            FillPixelRect(pixels, width, height, 21, 16, 3, 7,
                metalDark);
            FillPixelRect(pixels, width, height, 22, 17, 2, 5, metal);
            FillPixelRect(pixels, width, height, 11, 25, 10, 3,
                leather);
            FillPixelRect(pixels, width, height, 12, 26, 8, 2, trim);
            FillPixelRect(pixels, width, height, 14, 26, 3, 2,
                metalLight);

            // Shield for the infantry and a protected bracer for ranged units.
            if (unit == 0)
            {
                FillPixelRect(pixels, width, height, 4, 15, 5, 11,
                    leather);
                FillPixelRect(pixels, width, height, 5, 16, 3, 8, main);
                DrawPixelLine(pixels, width, height, 4, 16, 8, 16, trim);
                DrawPixelLine(pixels, width, height, 4, 24, 6, 27, trim);
                DrawPixelLine(pixels, width, height, 8, 24, 6, 27, trim);
                FillPixelRect(pixels, width, height, 6, 19, 1, 2,
                    metalLight);
            }
            else
            {
                FillPixelRect(pixels, width, height, 8, 18, 3, 5,
                    leather);
                FillPixelRect(pixels, width, height, 9, 19, 2, 3,
                    metal);
            }

            // Neck, face, cheek guards and a layered helmet with colored crest.
            FillPixelRect(pixels, width, height, 14, 26, 5, 3, leather);
            FillPixelRect(pixels, width, height, 14, 28, 6, 7, skin);
            FillPixelRect(pixels, width, height, 18, 30, 1, 1,
                metalDark);
            FillPixelRect(pixels, width, height, 12, 28, 3, 5,
                metalDark);
            FillPixelRect(pixels, width, height, 19, 28, 3, 5,
                metalDark);
            FillPixelRect(pixels, width, height, 13, 28, 2, 3, metal);
            FillPixelRect(pixels, width, height, 19, 28, 2, 3, metal);
            DrawHelmet(pixels, width, height, factionColor, metal,
                metalLight, trim, alternate);
            FillPixelRect(pixels, width, height, 15, 30, 1, 1,
                metalDark);
            FillPixelRect(pixels, width, height, 18, 30, 1, 1,
                metalDark);

            // A wrapped lower face gives the soldiers a battle-ready look.
            FillPixelRect(pixels, width, height, 14, 27, 7, 2, cloth);
            return FinishUnitSprite(pixels, width, height);
        }

        private static void DrawHelmet(Color32[] pixels, int width,
            int height, Color factionColor, Color metal, Color metalLight,
            Color trim, bool alternate)
        {
            Color dark = new Color(0.23f, 0.28f, 0.31f);
            FillPixelRect(pixels, width, height, 12, 31, 10, 4, dark);
            FillPixelRect(pixels, width, height, 13, 32, 8, 3, metal);
            FillPixelRect(pixels, width, height, 14, 34, 6, 1,
                metalLight);
            FillPixelRect(pixels, width, height, 10, 31, 14, 2, trim);
            FillPixelRect(pixels, width, height, 11, 31, 2, 4, dark);
            FillPixelRect(pixels, width, height, 21, 31, 2, 4, dark);
            FillPixelRect(pixels, width, height, 12, 32, 10, 2, dark);
            FillPixelRect(pixels, width, height, 14, 33, 6, 2, metal);
            FillPixelRect(pixels, width, height, 15, 34, 4, 1,
                metalLight);
            FillPixelRect(pixels, width, height, 15, 32, 3, 1,
                factionColor);
            FillPixelRect(pixels, width, height, 15, 35, 3, 2,
                factionColor);
            if (alternate)
                DrawPixelLine(pixels, width, height, 16, 37, 18, 41,
                    factionColor);
            else
                DrawPixelLine(pixels, width, height, 16, 37, 14, 41,
                    factionColor);
            DrawPixelLine(pixels, width, height, 14, 36, 15, 39,
                trim);
        }

        private Sprite FinishUnitSprite(Color32[] pixels, int width,
            int height)
        {
            Texture2D texture = new Texture2D(width, height,
                TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.2f), 32f);
            _unitTextures.Add(texture);
            _unitSprites.Add(sprite);
            return sprite;
        }

        private static void FillPixelRect(Color32[] pixels, int width,
            int height, int x, int y, int rectWidth, int rectHeight,
            Color color)
        {
            Color32 pixel = color;
            for (int py = y; py < y + rectHeight; py++)
            for (int px = x; px < x + rectWidth; px++)
                if (px >= 0 && px < width && py >= 0 && py < height)
                    pixels[py * width + px] = pixel;
        }

        private static void FillPixelCircle(Color32[] pixels, int width,
            int height, int centerX, int centerY, int radius, Color color)
        {
            Color32 pixel = color;
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y > radius * radius) continue;
                int px = centerX + x;
                int py = centerY + y;
                if (px >= 0 && px < width && py >= 0 && py < height)
                    pixels[py * width + px] = pixel;
            }
        }

        private static void DrawPixelLine(Color32[] pixels, int width,
            int height, int x0, int y0, int x1, int y1, Color color)
        {
            Color32 pixel = color;
            int dx = Mathf.Abs(x1 - x0);
            int sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0);
            int sy = y0 < y1 ? 1 : -1;
            int error = dx + dy;
            while (true)
            {
                if (x0 >= 0 && x0 < width && y0 >= 0 && y0 < height)
                    pixels[y0 * width + x0] = pixel;
                if (x0 == x1 && y0 == y1) break;
                int doubledError = 2 * error;
                if (doubledError >= dy)
                {
                    error += dy;
                    x0 += sx;
                }
                if (doubledError <= dx)
                {
                    error += dx;
                    y0 += sy;
                }
            }
        }

        private static Sprite SelectionRingSprite()
        {
            if (_selectionRing != null) return _selectionRing;
            const int size = 64;
            const float outerRadius = 29f;
            const float innerRadius = 25f;
            Texture2D texture = new Texture2D(size, size,
                TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y),
                    new Vector2(size / 2f, size / 2f));
                texture.SetPixel(x, y, distance >= innerRadius &&
                    distance <= outerRadius ? Color.white : Color.clear);
            }
            texture.Apply();
            _selectionRing = Sprite.Create(texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f));
            return _selectionRing;
        }

        private void OnDestroy()
        {
            foreach (Sprite sprite in _unitSprites)
                if (sprite != null) Destroy(sprite);
            foreach (Texture2D texture in _unitTextures)
                if (texture != null) Destroy(texture);
            if (_battleCamera != null)
                _battleCamera.targetTexture = null;
            if (_battleRenderTexture != null)
            {
                _battleRenderTexture.Release();
                Destroy(_battleRenderTexture);
            }
            if (_battleWorld != null) Destroy(_battleWorld);
            foreach (Material material in _battleMaterials.Values)
                if (material != null) Destroy(material);
            _battleMaterials.Clear();
            foreach (Mesh mesh in _battleMeshes.Values)
                if (mesh != null) Destroy(mesh);
            _battleMeshes.Clear();
        }

        private float SideTroops(bool playerSide)
        {
            float total = 0f;
            foreach (Squad s in _squads)
                if (s.PlayerSide == playerSide)
                    total += s.Troops + s.Marching + s.Reserve;
            return total;
        }

        // 풀 피해: 일반 병사 체력 1, 정예 사병 체력 2(정타 두 대)
        private static void ApplyPoolDamage(ref float pool,
            ref float elitePool, float hitPoints)
        {
            float regular = Math.Max(0f, pool - elitePool);
            float elite = Math.Max(0f, Math.Min(pool, elitePool));
            BattleResolver.ApplyTroopDamage(ref regular, ref elite,
                hitPoints);
            pool = regular + elite;
            elitePool = elite;
        }

        private float SideElite(bool playerSide)
        {
            float total = 0f;
            foreach (Squad s in _squads)
                if (s.PlayerSide == playerSide)
                    total += s.EliteTroops + s.EliteMarching +
                             s.EliteReserve;
            return total;
        }

        private float DeployedTroops(bool playerSide)
        {
            float total = 0f;
            foreach (Squad s in _squads)
                if (s.PlayerSide == playerSide) total += s.Troops;
            return total;
        }

        private void SetStatus(string text)
        {
            if (_status != null) _status.text = text;
        }

        private void RefreshInfo()
        {
            _atkInfo.text = L.Name(_setup.Attacker) + " · " +
                L.Get("troops") + " " + (int)SideTroops(true) +
                ((int)SideElite(true) > 0
                    ? " " + L.F("bs_elite_short", (int)SideElite(true))
                    : "") + " · " +
                L.F("bs_formation_short",
                    BattleResolver.LeadershipOf(_setup.Attacker),
                    (int)Math.Round(BattleResolver.FormationSpeedFactor(
                        _setup.Attacker) * 100f));
            _defInfo.text = L.Name(_setup.Defender) + " · " +
                L.Get("troops") + " " + (int)SideTroops(false) +
                ((int)SideElite(false) > 0
                    ? " " + L.F("bs_elite_short", (int)SideElite(false))
                    : "") + " · " +
                L.F("bs_formation_short",
                    BattleResolver.LeadershipOf(_setup.Defender),
                    (int)Math.Round(BattleResolver.FormationSpeedFactor(
                        _setup.Defender) * 100f));
            if (_playerFighter != null && _enemyFighter != null &&
                (_mode == Mode.Duel || _mode == Mode.Retreat))
            {
                _atkInfo.text += " · " + L.F("bs_stamina",
                    (int)_playerFighter.Stamina,
                    _playerFighter.SoldiersDefeated);
                _defInfo.text += " · " + L.F("bs_stamina",
                    (int)_enemyFighter.Stamina,
                    _enemyFighter.SoldiersDefeated);
                int combo = Math.Max(_playerFighter.Combo,
                    _enemyFighter.Combo);
                _comboText.text = combo >= 3
                    ? L.F("bs_combo", combo) : "";
            }
            else if (_comboText != null) _comboText.text = "";
            SetHpFill(_atkHpFill, _atkHp / Math.Max(1f, _atkMaxHp), false);
            SetHpFill(_defHpFill, _defHp / Math.Max(1f, _defMaxHp), true);
        }

        private static void SetHpFill(Image fill, float ratio, bool rightSide)
        {
            if (fill == null) return;
            RectTransform rt = fill.rectTransform;
            ratio = Mathf.Clamp01(ratio);
            if (rightSide)
            {
                rt.anchorMin = new Vector2(1f - ratio, 0f);
                rt.anchorMax = Vector2.one;
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(ratio, 1f);
            }
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            if (!_battleStarted) return;
            float dt = Time.deltaTime * _speed;
            if (_cutInTimer > 0f)
            {
                _cutInTimer -= Time.deltaTime;
                if (_cutInTimer <= 0f) _cutIn.gameObject.SetActive(false);
            }
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                _field.anchoredPosition = new Vector2(
                    (float)(_rng.NextDouble() - 0.5) * 14f,
                    20f + (float)(_rng.NextDouble() - 0.5) * 10f);
                if (_shakeTimer <= 0f)
                    _field.anchoredPosition = new Vector2(0f, 20f);
            }
            switch (_mode)
            {
                case Mode.Squad: UpdateSquad(dt); break;
                case Mode.Duel: UpdateDuel(dt); break;
                case Mode.Retreat: UpdateRetreat(dt); break;
            }
            RefreshInfo();
        }

        // ---------- 부대 지휘 ----------
        private void UpdateSquad(float dt)
        {
            _elapsed += dt;
            // 보충병 충원: 후방에서 달려오며 진형 갖추기 전 취약.
            // 수비 진형이 무너지면(병력 열세+돌격 부대 근접) 충원이 끊김.
            bool defBroken = SideTroops(false) < SideTroops(true) * 0.45f;
            if (defBroken && !_reinforceCutLogged)
            {
                _reinforceCutLogged = true;
                SetStatus(L.Get("bs_reinforce_cut"));
            }
            foreach (Squad s in _squads)
            {
                Officer commander = s.PlayerSide
                    ? _setup.Attacker : _setup.Defender;
                float formationSpeed =
                    BattleResolver.FormationSpeedFactor(commander);
                if (s.TransitionTimer > 0f)
                    s.TransitionTimer = Math.Max(0f,
                        s.TransitionTimer - dt);
                if (s.Reserve > 0f)
                {
                    // 통솔이 높을수록 보충병 출발·합류가 빠릅니다.
                    float rate = (s.Reserve * 0.12f + 2f) *
                                 formationSpeed * dt;
                    if (!s.PlayerSide && defBroken)
                        // 진형 붕괴 후 재편/충원 회복도 통솔 비례
                        rate *= 0.15f + BattleResolver.LeadershipOf(
                            commander) * 0.004f;
                    float move = Math.Min(s.Reserve, rate);
                    float eliteMove = s.Reserve > 0f
                        ? move * s.EliteReserve / s.Reserve : 0f;
                    s.Reserve -= move;
                    s.EliteReserve = Math.Max(0f,
                        s.EliteReserve - eliteMove);
                    s.Marching += move;
                    s.EliteMarching += eliteMove;
                }
                if (s.Marching > 0f)
                {
                    // 후방에서 전방까지 도착하는 속도도 통솔 비례
                    float arrive = Math.Min(s.Marching,
                        (s.Marching * 0.5f + 3f) * formationSpeed * dt);
                    float eliteArrive = s.Marching > 0f
                        ? arrive * s.EliteMarching / s.Marching : 0f;
                    s.Marching -= arrive;
                    s.EliteMarching = Math.Max(0f,
                        s.EliteMarching - eliteArrive);
                    s.Troops += arrive;
                    s.EliteTroops += eliteArrive;
                }
                // 이동: 돌격이면 적 진영으로, 진형이면 자리 유지
                float targetX = s.Charge
                    ? (s.PlayerSide ? 240f : -240f)
                    : s.Home.x;
                float speed = (s.Unit == 3 || s.Unit == 4 ? 55f : 34f) *
                    (s.Charge ? 1f : formationSpeed);
                bool moving = Mathf.Abs(targetX - s.Pos.x) > 0.1f;
                s.Pos.x = Mathf.MoveTowards(s.Pos.x, targetX, speed * dt);
                s.Root.anchoredPosition = s.Pos;
                s.SelectRing.enabled = s.PlayerSide && s.Selected;
                UpdateBattleSoldiers(s, dt, moving);
                s.Root.gameObject.SetActive(
                    s.Troops + s.Marching + s.Reserve > 1f);
            }
            UpdateBattleProjectiles(dt);

            // 피해: 병력 규모가 커도 전투 화면에서 교전 장면을 볼 수
            // 있도록 자동전투 라운드보다 느린 실시간 계수를 씁니다.
            if (!_setup.AutoBattle)
            {
                ApplySquadDamage(true, dt);
                ApplySquadDamage(false, dt);
            }

            // AI 수비: 열세면 진형, 우세하면 돌격
            bool defCharge = SideTroops(false) > SideTroops(true) * 1.1f;
            foreach (Squad s in _squads)
                if (!s.PlayerSide && s.Charge != defCharge)
                {
                    s.Charge = defCharge;
                    s.TransitionTimer = 2.4f /
                        BattleResolver.FormationSpeedFactor(_setup.Defender);
                }

            if (_setup.AutoBattle)
            {
                if (_elapsed >= 8f) FinishAutoPreview();
            }
            else CheckSquadEnd();
        }

        private void FinishAutoPreview()
        {
            if (_mode == Mode.Done) return;
            _mode = Mode.Done;
            Action callback = _setup.OnAutoComplete;
            Destroy(gameObject);
            if (callback != null) callback();
        }

        private void ApplySquadDamage(bool attackerSide, float dt)
        {
            // 공격측 부대들의 화력을 수비 부대/장수에 분배
            float troopDps = 0f;
            float generalDps = 0f;
            foreach (Squad s in _squads)
            {
                if (s.PlayerSide != attackerSide || s.Troops <= 0f) continue;
                bool ranged = s.Unit == 1 || s.Unit == 2;
                bool inContact = Math.Abs(s.Pos.x) > 120f || s.Charge;
                if (!ranged && !inContact) continue;
                float chargeBonus = (s.Charge ? 1.25f : 0.8f) *
                    (s.TransitionTimer > 0f ? 0.75f : 1f);
                troopDps += s.Troops / 1000f *
                            EconomyUnits.UnitTroopDps[s.Unit] * chargeBonus;
                // 장수 피해는 육탄전 접촉/화살 명중에서만
                if (ranged || inContact)
                    generalDps += s.Troops / 1000f *
                                  EconomyUnits.UnitGeneralDps[s.Unit] *
                                  chargeBonus;
            }
            float morale = attackerSide ? _atkMorale : _defMorale;
            float troopDamage = troopDps * morale * dt * 0.32f;
            float generalDamage = generalDps * morale * dt * 0.32f;

            // 수비 부대에 분배 (충원 이동 중 병력은 1.6배 취약)
            float totalTarget = 0f;
            foreach (Squad s in _squads)
                if (s.PlayerSide != attackerSide)
                    totalTarget += s.Troops + s.Marching;
            if (totalTarget > 0f && troopDamage > 0f)
            {
                foreach (Squad s in _squads)
                {
                    if (s.PlayerSide != attackerSide) continue;
                    float share = (s.Troops + s.Marching) / totalTarget;
                    float dmg = troopDamage * share;
                    float marchingShare = s.Troops + s.Marching > 0f
                        ? s.Marching / (s.Troops + s.Marching) : 0f;
                    Officer commander = s.PlayerSide
                        ? _setup.Attacker : _setup.Defender;
                    float vulnerability =
                        BattleResolver.UnformedVulnerability(commander);
                    if (s.TransitionTimer > 0f)
                        vulnerability *= 1.15f; // 진형 전환 중 취약
                    float marchingHits = Math.Min(
                        s.Marching + s.EliteMarching,
                        dmg * marchingShare * vulnerability);
                    ApplyPoolDamage(ref s.Marching, ref s.EliteMarching,
                        marchingHits);
                    float formedHits = dmg - dmg * marchingShare;
                    if (s.TransitionTimer > 0f) formedHits *= 1.15f;
                    ApplyPoolDamage(ref s.Troops, ref s.EliteTroops,
                        formedHits);
                }
            }
            // 지력 진형: 지력 높을수록 장수 피해 감소
            Officer target = attackerSide ? _setup.Defender : _setup.Attacker;
            int intel = target != null && target.stats != null
                ? target.stats.intelligence : 50;
            float formation = Math.Max(0.8f,
                Math.Min(1.2f, 1f - (intel - 50) / 250f));
            if (attackerSide) _defHp -= generalDamage * formation;
            else _atkHp -= generalDamage * formation;
        }

        private void CheckSquadEnd()
        {
            if (_mode != Mode.Squad) return;
            float atk = SideTroops(true);
            float def = SideTroops(false);
            if (_defHp <= 0f || def <= 0f) { Finish(true, false); return; }
            if (_atkHp <= 0f || atk <= 0f) { Finish(false, false); return; }
            // 진형 붕괴 + 병력 장수당 100명 이하 → 후퇴전
            if (def <= 100f && def < atk * 0.6f)
            {
                StartRetreat(false);
                return;
            }
            if (atk <= 100f && atk < def * 0.6f)
            {
                StartRetreat(true);
                return;
            }
            if (_elapsed > 240f)
                Finish(atk * _atkHp > def * _defHp, false);
        }


        // ---------- 1:100 병졸 다수전 ----------
        // 일기토/후퇴전에서는 양측 병졸이 최대 100명 규모 풀에서
        // 계속 투입됩니다. 병졸 한 명은 부대 병력의 일부를 대표해
        // 쓰러지면 해당 부대 병력도 그만큼 줄어듭니다. 무력이
        // 높을수록 타격 범위·위력·이동 속도·기력 상한이 커서
        // 처절하게 조종하면 100명도 쓰러뜨릴 수 있지만, 가만히
        // 있으면 화살이 꽂혀 고슴도치가 되고 기력이 닳아
        // 사로잡히거나 죽습니다.
        private void InitSoldierPools(bool retreat)
        {
            ClearMobs();
            ClearPickups();
            _touchCharging = false;
            _bothHoldTimer = -1f;
            _soldierPoolAtkTotal = SoldierPoolSize(_setup.AttackerTroops);
            _soldierPoolDefTotal = SoldierPoolSize(_setup.DefenderTroops);
            if (retreat)
            {
                // 후퇴전: 추격측 병졸이 대거 쫓아오고 후퇴측은 소수 호위
                if (_retreatPlayerSide) _soldierPoolAtkTotal =
                    Math.Min(_soldierPoolAtkTotal, 12);
                else _soldierPoolDefTotal =
                    Math.Min(_soldierPoolDefTotal, 12);
            }
            _soldierPoolAtk = _soldierPoolAtkTotal;
            _soldierPoolDef = _soldierPoolDefTotal;
            _mobSpawnTimer = 0.5f;
            _duelElapsed = 0f;
        }

        private static int SoldierPoolSize(int troops)
        {
            // 병력이 많을수록 최대 100명까지 연출
            return Math.Max(6, Math.Min(100, troops / 20));
        }

        private void ClearMobs()
        {
            foreach (Mob m in _mobs)
                if (m.Root != null) Destroy(m.Root.gameObject);
            _mobs.Clear();
        }

        private int ActiveMobs(bool playerSide)
        {
            int n = 0;
            foreach (Mob m in _mobs)
                if (!m.Dead && m.PlayerSide == playerSide) n++;
            return n;
        }

        private void SpawnMob(bool playerSide)
        {
            float[] comp = playerSide
                ? _setup.AttackerComp : _setup.DefenderComp;
            float ranged = 0f;
            if (comp != null && comp.Length > 2)
                ranged = comp[1] + comp[2];
            bool archer = _rng.NextDouble() < ranged * 0.8;
            // 편성에서 사병이 대체한 비율만큼 정예 병졸로 투입
            int sideTroops = playerSide
                ? _setup.AttackerTroops : _setup.DefenderTroops;
            int sidePrivate = playerSide
                ? _setup.AttackerPrivateTroops
                : _setup.DefenderPrivateTroops;
            float eliteShare = sideTroops > 0
                ? (float)OfficerLife.PrivateTroopsInFormation(
                    sidePrivate, sideTroops) / sideTroops : 0f;
            bool elite = _rng.NextDouble() < eliteShare;
            float x = playerSide ? -560f : 560f;
            float y = -150f + (float)_rng.NextDouble() * 55f;
            Color color = playerSide
                ? _setup.AttackerColor : _setup.DefenderColor;
            color = Color.Lerp(color, Color.black, 0.25f);
            RectTransform rt = UiFactory.CreatePanel(_field, "Mob", color);
            rt.GetComponent<Image>().raycastTarget = false;
            Place(rt, x, y, elite ? 36 : 30, elite ? 60 : 54);
            if (elite)
            {
                // 금빛 투구 장식으로 정예 사병을 구분
                RectTransform crest = UiFactory.CreatePanel(rt, "Crest",
                    new Color(0.95f, 0.78f, 0.25f));
                Place(crest, 0, elite ? 52 : 46, 30, 8);
                crest.GetComponent<Image>().raycastTarget = false;
            }
            RectTransform head = UiFactory.CreatePanel(rt, "Head",
                new Color(0.92f, 0.78f, 0.62f));
            Place(head, 0, 36, 20, 20);
            if (archer)
            {
                RectTransform bow = UiFactory.CreatePanel(rt, "Bow",
                    new Color(0.6f, 0.4f, 0.2f));
                Place(bow, playerSide ? 20f : -20f, 8, 6, 40);
            }
            _mobs.Add(new Mob
            {
                PlayerSide = playerSide,
                Archer = archer,
                Elite = elite,
                // 일반 병졸은 한두 방, 정예 사병은 체력 2라
                // 정타 두 대를 맞아야 죽습니다.
                Hp = elite ? 60f : 30f,
                Pos = new Vector2(x, y),
                AttackCooldown = 0.4f + (float)_rng.NextDouble() * 0.6f,
                ShootCooldown = 1.2f + (float)_rng.NextDouble() * 1.6f,
                Root = rt,
                Body = rt.GetComponent<Image>(),
            });
        }

        private void UpdateMobs(float dt, Fighter p, Fighter e)
        {
            // 투입: 화면 동시 병졸 수 제한, 풀에서 계속 충원
            _mobSpawnTimer -= dt;
            if (_mobSpawnTimer <= 0f)
            {
                _mobSpawnTimer = 0.55f;
                if (_soldierPoolAtk > 0 && ActiveMobs(true) < 8)
                {
                    _soldierPoolAtk--;
                    SpawnMob(true);
                }
                if (_soldierPoolDef > 0 && ActiveMobs(false) < 8)
                {
                    _soldierPoolDef--;
                    SpawnMob(false);
                }
            }
            foreach (Mob m in _mobs)
            {
                if (m.Dead) continue;
                Fighter target = m.PlayerSide ? e : p;
                if (target == null) continue;
                if (m.Stagger > 0f) m.Stagger -= dt;
                if (m.AttackCooldown > 0f) m.AttackCooldown -= dt;
                if (m.ShootCooldown > 0f) m.ShootCooldown -= dt;
                // 밀려남/공중
                if (Math.Abs(m.KnockVx) > 1f)
                {
                    m.Pos.x += m.KnockVx * dt;
                    m.KnockVx *= Math.Max(0f, 1f - dt * 5f);
                }
                if (m.Vy != 0f || m.Pos.y > -150f)
                {
                    m.Pos.y += m.Vy * dt;
                    m.Vy -= 1100f * dt;
                    if (m.Pos.y <= -150f) { m.Pos.y = -150f; m.Vy = 0f; }
                }
                float dx = target.Pos.x - m.Pos.x;
                float dist = Math.Abs(dx);
                if (m.Stagger <= 0f && m.Pos.y <= -140f)
                {
                    if (m.Archer)
                    {
                        // 궁병 병졸: 거리 유지하며 화살
                        if (dist < 200f)
                            m.Pos.x -= Math.Sign(dx) * 90f * dt;
                        else if (dist > 340f)
                            m.Pos.x += Math.Sign(dx) * 110f * dt;
                        else if (m.ShootCooldown <= 0f)
                        {
                            m.ShootCooldown = 2.2f +
                                (float)_rng.NextDouble() * 1.4f;
                            // 엄폐 지대 안의 상대에게는 쏘지 못함
                            if (!InCover(target))
                                SpawnMobArrow(m, target);
                        }
                    }
                    else
                    {
                        float speed = 105f +
                            (float)_rng.NextDouble() * 35f;
                        if (dist > 52f)
                            m.Pos.x += Math.Sign(dx) * speed * dt;
                        else if (m.AttackCooldown <= 0f)
                        {
                            m.AttackCooldown = 1.0f +
                                (float)_rng.NextDouble() * 0.7f;
                            MobStrike(m, target);
                        }
                    }
                }
                m.Pos.x = Mathf.Clamp(m.Pos.x, -575f, 575f);
                if (m.Root != null) m.Root.anchoredPosition = m.Pos;
            }
            // 죽은 병졸 정리
            for (int i = _mobs.Count - 1; i >= 0; i--)
                if (_mobs[i].Dead)
                {
                    if (_mobs[i].Root != null)
                        Destroy(_mobs[i].Root.gameObject);
                    _mobs.RemoveAt(i);
                }
        }

        private void SpawnMobArrow(Mob m, Fighter target)
        {
            RectTransform rt = UiFactory.CreatePanel(_field, "Arrow",
                new Color(0.95f, 0.85f, 0.5f));
            rt.GetComponent<Image>().raycastTarget = false;
            Place(rt, m.Pos.x, m.Pos.y + 55f, 34, 5);
            _arrows.Add(new Arrow
            {
                Root = rt,
                Pos = new Vector2(m.Pos.x, m.Pos.y + 55f),
                Vx = (target.Pos.x >= m.Pos.x ? 1 : -1) * 540f,
                FromPlayerSide = m.PlayerSide,
            });
        }

        // 병졸의 육탄 공격: 가만히 있으면 계속 맞고 기력이 닳음
        private void MobStrike(Mob m, Fighter target)
        {
            if (target.InvulnTimer > 0f || target.Thrown) return;
            // 이동 중이거나 무력이 높으면 피하거나 막을 확률
            bool moving = target.IdleTimer < 0.4f && !target.ChargingKi;
            double evade = target.ChargingKi ? 0.0
                : moving ? 0.15 + MightOf(target.Officer) / 300.0 : 0.02;
            if (_rng.NextDouble() < evade) return;
            // 기모으기 중에는 무방비: 추가 피해 + 회복 중단
            float dmg = (4f + (float)_rng.NextDouble() * 4f) *
                        (target.ChargingKi ? 1.6f : 1f);
            InterruptCharge(target);
            target.Hp -= dmg;
            target.Stamina = Math.Max(0f, target.Stamina - 3f);
            target.Combo = 0;
            FlashFighter(target);
            if (_rng.NextDouble() < 0.35)
                target.Stagger = Math.Max(target.Stagger, 0.25f);
        }

        private void FlashFighter(Fighter f)
        {
            f.FlashTimer = 0.12f;
            if (f.BodyImage != null) f.BodyImage.color = Color.white;
        }

        // 히트스톱은 겹치면 timeScale 복원이 꼬이므로 진행 중이면
        // 건너뜁니다. 화면 흔들림은 기존 _shakeTimer가 _field 위치를
        // 직접 쓰므로 RealFx.Shake와 병행하지 않습니다.
        private static void HitStopOnce(float scale, float dur)
        {
            if (Time.timeScale >= 0.99f) RealFx.HitStop(scale, dur);
        }

        private void SlashAt(Vector2 pos, int facing, Color color,
            float size)
        {
            if (_field == null) return;
            RealFx.SlashArc(_field, pos + new Vector2(0f, 30f),
                facing >= 0 ? -25f : 155f, color, size);
        }

        // 장수 공격이 닿는 범위의 적 병졸들을 함께 벰 (무력 비례 범위)
        private int HitMobsInArc(Fighter self, float range, float dmg,
            float knock, float launchVy)
        {
            if (self == null) return 0;
            int hits = 0;
            foreach (Mob m in _mobs)
            {
                if (m.Dead || m.PlayerSide == self.PlayerSide) continue;
                float dx = m.Pos.x - self.Pos.x;
                if (Math.Abs(dx) > range) continue;
                if (Math.Abs(m.Pos.y - self.Pos.y) > 120f) continue;
                // 바라보는 쪽 위주, 등 뒤는 가까운 경우만
                if ((dx >= 0f ? 1 : -1) != self.Facing &&
                    Math.Abs(dx) > 55f) continue;
                DamageMob(self, m, dmg, knock, launchVy);
                hits++;
            }
            return hits;
        }

        private void DamageMob(Fighter self, Mob m, float dmg,
            float knock, float launchVy)
        {
            if (m.Dead) return;
            if (m.Elite)
            {
                // 정타 한 대로는 죽지 않고, 두 대째에 쓰러집니다.
                m.EliteHitsTaken++;
                m.Hp = m.EliteHitsTaken >= OfficerLife.PrivateTroopHp
                    ? 0f : 30f;
                if (m.EliteHitsTaken == 1 && m.Body != null)
                    m.Body.color = new Color(0.55f, 0.45f, 0.35f);
            }
            else m.Hp -= dmg;
            m.Stagger = Math.Max(m.Stagger, 0.45f);
            int dir = m.Pos.x >= self.Pos.x ? 1 : -1;
            m.KnockVx = dir * knock;
            if (launchVy > 0f) m.Vy = launchVy;
            if (m.Body != null && !(m.Elite && m.Hp > 0f))
                m.Body.color = Color.white;
            RegisterComboHit(self);
            if (m.Hp > 0f) return;
            m.Dead = true;
            self.SoldiersDefeated++;
            if (self.PlayerSide &&
                Time.unscaledTime - _lastDeathSlashAt > 0.28f)
            {
                _lastDeathSlashAt = Time.unscaledTime;
                SlashAt(m.Pos, self.Facing,
                    new Color(1f, 0.9f, 0.6f, 0.85f), 150f);
                SoundManager.Ensure().PlaySfx("thud");
            }
            // 병졸 한 명이 대표하는 부대 병력만큼 차감
            int poolTotal = m.PlayerSide
                ? _soldierPoolAtkTotal : _soldierPoolDefTotal;
            int troopsTotal = m.PlayerSide
                ? _setup.AttackerTroops : _setup.DefenderTroops;
            float represented = poolTotal > 0
                ? (float)troopsTotal / poolTotal : 1f;
            DeductSquadTroops(m.PlayerSide, represented, m.Elite);
            // 만두 드랍: 기력이 낮을수록 조금 더 자주 떨어짐
            double dropChance = self.Stamina < self.MaxStamina * 0.4f
                ? 0.28 : 0.18;
            if (_rng.NextDouble() < dropChance)
            {
                SpawnMantouDrop(m.Pos);
                if (self.PlayerSide)
                    SetStatus(L.Get("bs_mantou_drop"));
            }
            if (self.SoldiersDefeated % 10 == 0)
                SetStatus(L.F("bs_soldiers_down",
                    L.Name(self.Officer), self.SoldiersDefeated));
            CheckCaptureBonus(self);
        }

        private void DeductSquadTroops(bool playerSide, float amount,
            bool elite)
        {
            Squad biggest = null;
            foreach (Squad sq in _squads)
                if (sq.PlayerSide == playerSide && sq.Troops > 0f &&
                    (biggest == null || sq.Troops > biggest.Troops))
                    biggest = sq;
            if (biggest == null) return;
            if (elite)
            {
                float eliteLoss = Math.Min(biggest.EliteTroops, amount);
                biggest.EliteTroops -= eliteLoss;
                biggest.Troops = Math.Max(0f,
                    biggest.Troops - amount);
            }
            else
            {
                float regular = Math.Max(0f,
                    biggest.Troops - biggest.EliteTroops);
                float regularLoss = Math.Min(regular, amount);
                biggest.Troops = Math.Max(0f,
                    biggest.Troops - regularLoss);
                float rest = amount - regularLoss;
                if (rest > 0f)
                {
                    biggest.EliteTroops = Math.Max(0f,
                        biggest.EliteTroops - rest);
                    biggest.Troops = Math.Max(0f,
                        biggest.Troops - rest);
                }
            }
            if (biggest.EliteTroops > biggest.Troops)
                biggest.EliteTroops = biggest.Troops;
        }

        private void RegisterComboHit(Fighter self)
        {
            self.Combo++;
            self.ComboTimer = 2.2f;
            if (self.Combo > self.MaxCombo) self.MaxCombo = self.Combo;
            if (self.Combo > 0 && self.Combo % 10 == 0)
                _shakeTimer = 0.15f; // 손맛: 연속 타격 시 화면 흔들림
        }

        // 적 병사를 빨리/많이 처리하면 적 장수 포로 기회 상승
        private void CheckCaptureBonus(Fighter self)
        {
            if (_captureBonus) return;
            int enemyPoolTotal = self.PlayerSide
                ? _soldierPoolDefTotal : _soldierPoolAtkTotal;
            int enemyPoolLeft = self.PlayerSide
                ? _soldierPoolDef : _soldierPoolAtk;
            int enemyActive = ActiveMobs(!self.PlayerSide);
            bool cleared = enemyPoolLeft <= 0 && enemyActive <= 1;
            bool routed = enemyPoolTotal >= 20 &&
                self.SoldiersDefeated >= enemyPoolTotal * 0.6f;
            if ((cleared || routed) && self.PlayerSide)
            {
                _captureBonus = true;
                SetStatus(L.Get("bs_capture_chance"));
            }
        }

        // ---------- 기력 회복: 만두 드랍 / 기모으기 / 엄폐 ----------
        // 자기 진영 후방 엄폐 지대 안인지 (궁수 사격 불가 구역)
        private static bool InCover(Fighter f)
        {
            if (f == null) return false;
            return f.PlayerSide ? f.Pos.x < -425f : f.Pos.x > 425f;
        }

        // 궁수 화살이 닿는 위험 구역인지: 엄폐 안이거나 사거리
        // (200~340 유지 사격) 밖이면 궁수가 쏘지 못합니다.
        private bool InArcherDanger(Fighter f)
        {
            if (f == null || InCover(f)) return false;
            foreach (Mob m in _mobs)
            {
                if (m.Dead || !m.Archer ||
                    m.PlayerSide == f.PlayerSide) continue;
                float dist = Math.Abs(m.Pos.x - f.Pos.x);
                if (dist >= 160f && dist <= 380f) return true;
            }
            foreach (Arrow a in _arrows)
            {
                if (a.Dead || a.FromPlayerSide == f.PlayerSide) continue;
                if (Math.Abs(a.Pos.x - f.Pos.x) < 320f) return true;
            }
            return false;
        }

        private void SpawnMantouDrop(Vector2 pos)
        {
            int active = 0;
            foreach (Pickup pk in _pickups) if (!pk.Dead) active++;
            if (active >= 6) return;
            float x = Mathf.Clamp(pos.x, -545f, 545f);
            RectTransform rt = UiFactory.CreatePanel(_field, "MantouDrop",
                new Color(0.98f, 0.94f, 0.85f));
            rt.GetComponent<Image>().raycastTarget = false;
            Place(rt, x, -162f, 36, 26);
            Text label = UiFactory.CreateText(rt, "Label",
                L.Get("bs_mantou_item"), 13,
                new Color(0.45f, 0.30f, 0.15f), TextAnchor.MiddleCenter);
            label.raycastTarget = false;
            UiFactory.Stretch(label.rectTransform);
            _pickups.Add(new Pickup
            {
                Pos = new Vector2(x, -162f),
                Root = rt,
                Life = 12f,
                Phase = (float)_rng.NextDouble() * 6.28f,
            });
        }

        private void ClearPickups()
        {
            foreach (Pickup pk in _pickups)
                if (pk.Root != null) Destroy(pk.Root.gameObject);
            _pickups.Clear();
        }

        private void UpdatePickups(float dt, Fighter p, Fighter e)
        {
            foreach (Pickup pk in _pickups)
            {
                if (pk.Dead) continue;
                pk.Life -= dt;
                pk.Phase += dt * 4f;
                if (pk.Life <= 0f) { pk.Dead = true; continue; }
                if (pk.Root != null)
                {
                    pk.Root.anchoredPosition = new Vector2(pk.Pos.x,
                        pk.Pos.y + (float)Math.Sin(pk.Phase) * 4f);
                    // 사라지기 직전 깜빡임
                    pk.Root.gameObject.SetActive(
                        pk.Life > 3f || (int)(pk.Life * 4f) % 2 == 0);
                }
                foreach (Fighter f in new[] { p, e })
                {
                    if (f == null || f.Thrown || f.HeldBy != null ||
                        f.Pos.y > -80f) continue;
                    if (Math.Abs(f.Pos.x - pk.Pos.x) > 55f) continue;
                    bool needs = f.Stamina < f.MaxStamina - 5f ||
                                 f.Hp < f.MaxHp * 0.95f;
                    if (!needs) continue;
                    pk.Dead = true;
                    float before = f.Stamina;
                    f.Stamina = Math.Min(f.MaxStamina, f.Stamina + 30f);
                    f.Hp = Math.Min(f.MaxHp, f.Hp + f.MaxHp * 0.05f);
                    if (f.StuckArrows > 0) f.StuckArrows--;
                    f.IdleTimer = 0f;
                    SetStatus(L.F("bs_mantou_pickup", L.Name(f.Officer),
                        (int)(f.Stamina - before)));
                    break;
                }
            }
            for (int i = _pickups.Count - 1; i >= 0; i--)
                if (_pickups[i].Dead)
                {
                    if (_pickups[i].Root != null)
                        Destroy(_pickups[i].Root.gameObject);
                    _pickups.RemoveAt(i);
                }
        }

        private Pickup NearestPickup(Fighter f, float maxDist)
        {
            Pickup best = null;
            float bestDist = maxDist;
            foreach (Pickup pk in _pickups)
            {
                if (pk.Dead) continue;
                float d = Math.Abs(pk.Pos.x - f.Pos.x);
                if (d < bestDist) { bestDist = d; best = pk; }
            }
            return best;
        }

        private bool CanCharge(Fighter f)
        {
            return f != null && f.Stagger <= 0f && !f.EatingMantou &&
                   !f.Thrown && f.HeldBy == null && f.Holding == null &&
                   f.Pos.y <= -100f && !f.PendingActive &&
                   f.Stamina < f.MaxStamina - 1f;
        }

        private void SetCharging(Fighter f, bool on)
        {
            if (f == null) return;
            if (on && !f.ChargingKi && CanCharge(f))
            {
                f.ChargingKi = true;
                f.IdleTimer = 0f;
                if (f.ChargeAura != null)
                    f.ChargeAura.gameObject.SetActive(true);
                if (f.PlayerSide && !_duelAuto)
                    SetStatus(L.Get(InArcherDanger(f)
                        ? "bs_charge_danger" : "bs_charge_safe"));
            }
            else if (!on && f.ChargingKi)
            {
                f.ChargingKi = false;
                if (f.ChargeAura != null)
                    f.ChargeAura.gameObject.SetActive(false);
            }
        }

        // 기모으기 중 피격: 회복 중단 + 경직 (무방비 대가)
        private void InterruptCharge(Fighter f)
        {
            if (f == null || !f.ChargingKi) return;
            SetCharging(f, false);
            f.Stagger = Math.Max(f.Stagger, 0.45f);
            if (f.PlayerSide && !_duelAuto) _touchCharging = false;
            SetStatus(L.F("bs_charge_interrupted", L.Name(f.Officer)));
        }

        private void UpdateCharge(Fighter f, float dt)
        {
            if (f == null || !f.ChargingKi) return;
            if (!CanCharge(f) && f.Stamina < f.MaxStamina - 1f)
            {
                SetCharging(f, false);
                return;
            }
            f.IdleTimer = 0f;
            // 엄폐/사거리 밖(궁수가 못 쏘는 곳)에서는 빠르고 안전하게,
            // 사격 범위 안에서는 느리고 무방비하게 회복합니다.
            bool safe = !InArcherDanger(f);
            float rate = (safe ? 17f : 10f) +
                         MightOf(f.Officer) * 0.06f;
            f.Stamina = Math.Min(f.MaxStamina, f.Stamina + rate * dt);
            if (f.ChargeAura != null)
            {
                float pulse = 1f + (float)Math.Sin(
                    _duelElapsed * 8f) * 0.15f;
                f.ChargeAura.localScale = new Vector3(pulse, pulse, 1f);
            }
            if (f.Stamina >= f.MaxStamina - 0.5f)
            {
                SetCharging(f, false);
                if (f.PlayerSide && !_duelAuto) _touchCharging = false;
                SetStatus(L.F("bs_charge_full", L.Name(f.Officer)));
            }
        }

        // 손+발 동시 입력 판정: 짧게 누르면 필살기(일기토)/공격(후퇴전),
        // 길게 누르면 기모으기. 터치 기모으기 토글도 함께 처리합니다.
        // 입력이 소비됐으면 true (단일 공격 입력을 건너뜀)
        private bool PollChargeInput(float dt, bool duel)
        {
            Fighter f = _playerFighter;
            if (f == null) return false;
            bool both = Input.GetKey(KeyCode.J) && Input.GetKey(KeyCode.K);
            if (both)
            {
                if (_bothHoldTimer < 0f) _bothHoldTimer = 0f;
                _bothHoldTimer += Time.deltaTime;
                if (_bothHoldTimer >= 0.35f) SetCharging(f, true);
                return true;
            }
            if (_bothHoldTimer >= 0f)
            {
                float held = _bothHoldTimer;
                _bothHoldTimer = -1f;
                if (held >= 0.35f)
                {
                    SetCharging(f, false); // 손 떼면 기모으기 종료
                    return true;
                }
                if (held > 0.02f)
                {
                    // 짧게 눌렀다 뗌: 기존 필살기/공격으로 처리
                    if (duel) FighterSpecial(f, _enemyFighter);
                    else RetreatAttack();
                    return true;
                }
            }
            if (_touchCharging)
            {
                SetCharging(f, true);
                return f.ChargingKi;
            }
            if (f.ChargingKi && !_duelAuto) SetCharging(f, false);
            return false;
        }

        // 기력/방치: 가만히 있으면 화살이 꽂히고 기력이 닳아
        // 결국 사로잡히거나 죽습니다. 이동/공격/튕겨내기/흘리기를
        // 계속 해야 생존합니다.
        private void UpdateFighterStamina(Fighter f, bool acted, float dt)
        {
            if (f == null) return;
            if (f.InvulnTimer > 0f) f.InvulnTimer -= dt;
            if (f.ComboTimer > 0f)
            {
                f.ComboTimer -= dt;
                if (f.ComboTimer <= 0f) f.Combo = 0;
            }
            if (f.FlashTimer > 0f)
            {
                f.FlashTimer -= dt;
                if (f.FlashTimer <= 0f && f.BodyImage != null)
                    f.BodyImage.color = f.BodyColor;
            }
            bool aiControlled = !f.PlayerSide || _duelAuto;
            if (f.ChargingKi)
            {
                f.IdleTimer = 0f; // 기모으기는 방치가 아님 (회복은 UpdateCharge)
            }
            else if (acted || aiControlled)
            {
                f.IdleTimer = 0f;
                // 움직이며 싸우면 기력이 조금씩 회복
                f.Stamina = Math.Min(f.MaxStamina, f.Stamina + 2.5f * dt);
            }
            else
            {
                f.IdleTimer += dt;
                if (f.IdleTimer > 1.2f)
                {
                    // 방치할수록 기력이 빠르게 닳음
                    f.Stamina = Math.Max(0f, f.Stamina -
                        dt * (3f + f.IdleTimer * 1.5f));
                    if (f.PlayerSide && f.IdleTimer > 2.5f &&
                        (int)(f.IdleTimer * 2f) !=
                        (int)((f.IdleTimer - dt) * 2f))
                        SetStatus(L.Get("bs_idle_warning"));
                }
            }
            if (f.Stamina <= 0f && !f.Exhausted)
            {
                f.Exhausted = true;
                f.Stagger = Math.Max(f.Stagger, 2.0f);
                SetStatus(L.F("bs_exhausted", L.Name(f.Officer)));
            }
            if (f.Exhausted && f.Stamina > f.MaxStamina * 0.25f)
                f.Exhausted = false;
        }

        private bool SpendFighterStamina(Fighter f, float amount)
        {
            if (f == null) return false;
            if (f.Stamina < amount) return false;
            f.Stamina -= amount;
            f.IdleTimer = 0f;
            return true;
        }

        // 화살 튕겨내기: 날아오는 화살을 향해 칼을 휘두르면 튕겨냄
        private int TryDeflectArrows(Fighter self)
        {
            if (self == null) return 0;
            int deflected = 0;
            float range = 115f + MightOf(self.Officer) * 0.5f;
            foreach (Arrow a in _arrows)
            {
                if (a.Dead || a.FromPlayerSide == self.PlayerSide)
                    continue;
                float dx = a.Pos.x - self.Pos.x;
                bool incoming = (a.Vx > 0f && dx < 0f) ||
                                (a.Vx < 0f && dx > 0f);
                if (!incoming || Math.Abs(dx) > range) continue;
                if (Math.Abs(a.Pos.y - (self.Pos.y + 40f)) > 85f)
                    continue;
                a.Dead = true;
                if (a.Root != null) a.Root.gameObject.SetActive(false);
                deflected++;
                RegisterComboHit(self);
            }
            if (deflected > 0)
            {
                self.IdleTimer = 0f;
                SetStatus(L.Get("bs_arrow_deflect"));
            }
            return deflected;
        }

        // 커맨드 기술: 위+손 어퍼컷 (이동방향 위, 천지를 먹다 모션)
        private void PlayerUppercut()
        {
            if (_mode == Mode.Duel && !_duelAuto)
                FighterUppercut(_playerFighter, _enemyFighter);
            else if (_mode == Mode.Retreat)
                FighterUppercut(
                    _retreatPlayerSide ? _playerFighter : _enemyFighter,
                    _retreatPlayerSide ? _enemyFighter : _playerFighter);
        }

        private void FighterUppercut(Fighter self, Fighter foe)
        {
            if (self == null || self.AttackCooldown > 0f ||
                self.Stagger > 0f || self.Thrown ||
                self.HeldBy != null || self.Holding != null ||
                self.SpecialPending || self.Bisected ||
                self.ChargingKi) return;
            if (!SpendFighterStamina(self, 12f))
            {
                SetStatus(L.Get("bs_no_stamina"));
                return;
            }
            self.AttackCooldown = 0.75f;
            self.AttackSwingTimer = Math.Max(self.AttackSwingTimer, 0.4f);
            if (self.Weapon != null)
                self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * 85f); // 아래에서 위로 올려침
            int might = MightOf(self.Officer);
            float range = 125f + might * 0.6f;
            HitMobsInArc(self, range, 22f + might * 0.55f,
                180f + might * 2f, 520f);
            if (foe != null && !foe.Thrown &&
                Math.Abs(foe.Pos.x - self.Pos.x) <= range &&
                Math.Abs(foe.Pos.y - self.Pos.y) < 110f &&
                foe.InvulnTimer <= 0f)
            {
                bool foeCharging = foe.ChargingKi;
                InterruptCharge(foe);
                foe.Hp -= (16f + might * 0.5f) *
                    (foeCharging ? 1.3f : 1f);
                foe.Vy = 560f; // 공중으로 띄움
                foe.Stagger = Math.Max(foe.Stagger, 0.7f);
                foe.PendingActive = false;
                FlashFighter(foe);
                RegisterComboHit(self);
            }
            SetStatus(L.F("bs_uppercut_done", L.Name(self.Officer)));
        }

        // 커맨드 기술: 점프 중 손 승룡권 (회전하며 솟구침, 짧은 무적)
        private void PlayerRising()
        {
            if (_mode == Mode.Duel && !_duelAuto)
                FighterRising(_playerFighter, _enemyFighter);
            else if (_mode == Mode.Retreat)
                FighterRising(
                    _retreatPlayerSide ? _playerFighter : _enemyFighter,
                    _retreatPlayerSide ? _enemyFighter : _playerFighter);
        }

        private void FighterRising(Fighter self, Fighter foe)
        {
            if (self == null || self.AttackCooldown > 0f ||
                self.Stagger > 0f || self.Thrown ||
                self.HeldBy != null || self.Holding != null ||
                self.SpecialPending || self.Bisected ||
                self.ChargingKi) return;
            if (!SpendFighterStamina(self, 16f))
            {
                SetStatus(L.Get("bs_no_stamina"));
                return;
            }
            self.AttackCooldown = 0.9f;
            self.AttackSwingTimer = Math.Max(self.AttackSwingTimer, 0.5f);
            self.Vy = 640f;
            self.InvulnTimer = 0.5f;
            if (self.Root != null)
                self.Root.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * -30f);
            int might = MightOf(self.Officer);
            float range = 150f + might * 0.7f;
            // 주변 병졸을 회전 타격으로 쓸어냄
            foreach (Mob m in _mobs)
            {
                if (m.Dead || m.PlayerSide == self.PlayerSide) continue;
                if (Math.Abs(m.Pos.x - self.Pos.x) > range) continue;
                DamageMob(self, m, 26f + might * 0.6f,
                    260f + might * 2.5f, 600f);
            }
            if (foe != null && !foe.Thrown &&
                Math.Abs(foe.Pos.x - self.Pos.x) <= range &&
                Math.Abs(foe.Pos.y - self.Pos.y) < 130f &&
                foe.InvulnTimer <= 0f)
            {
                bool foeCharging2 = foe.ChargingKi;
                InterruptCharge(foe);
                foe.Hp -= (20f + might * 0.65f) *
                    (foeCharging2 ? 1.3f : 1f);
                foe.Vy = 620f;
                foe.Stagger = Math.Max(foe.Stagger, 0.8f);
                foe.PendingActive = false;
                FlashFighter(foe);
                RegisterComboHit(self);
            }
            _shakeTimer = Math.Max(_shakeTimer, 0.12f);
            SetStatus(L.F("bs_rising_done", L.Name(self.Officer)));
        }

        // ---------- 일기토 ----------
        private void ChallengeDuel()
        {
            if (_mode != Mode.Squad) return;
            Officer def = _setup.Defender;
            int defIntel = def != null && def.stats != null
                ? def.stats.intelligence : 50;
            int defMight = def != null && def.stats != null
                ? def.stats.might : 50;
            // 지력 높은 장수는 거절하되 사기 하락, 무력 높으면 응함
            if (defIntel >= 85 && defMight < 80)
            {
                _defMorale = Math.Max(0.7f, _defMorale - 0.08f);
                SetStatus(L.F("bs_duel_refused", L.Name(def)));
                return;
            }
            StartDuel();
        }

        private Fighter MakeFighter(Officer officer, bool playerSide,
            float hp, float maxHp, float x)
        {
            RectTransform root = UiFactory.CreatePanel(_field,
                playerSide ? "PlayerFighter" : "EnemyFighter",
                new Color(0f, 0f, 0f, 0f));
            root.GetComponent<Image>().raycastTarget = false;
            Place(root, x, -120f, 90, 170);
            Color bodyColor = playerSide
                ? _setup.AttackerColor : _setup.DefenderColor;
            RectTransform body = UiFactory.CreatePanel(root, "Body", bodyColor);
            Place(body, 0, -30, 56, 100);
            // 얼굴: 초상화를 몸통 머리 위치에 얹음
            OfficerPortraitView portrait =
                OfficerPortraits.Create(root, officer, 62f);
            Place(portrait.GetComponent<RectTransform>(), 0, 48, 62, 62);
            // 무기 (유명 무기 교체 지점)
            WeaponVisual weapon = WeaponVisualFor(officer);
            RectTransform weaponRt = UiFactory.CreatePanel(root, "Weapon",
                weapon.Color);
            Place(weaponRt, playerSide ? 48f : -48f, -10f,
                weapon.Length, 8f);
            weaponRt.localRotation = Quaternion.Euler(0f, 0f,
                playerSide ? -25f : 25f);
            // 반갈죽 연출용 실루엣 두 조각과 베기 궤적 (평소 숨김).
            // 과도하게 잔인하지 않게 어두운 실루엣이 갈라져 쓰러지는
            // 효과 중심으로 표현합니다.
            Color silhouette = new Color(bodyColor.r * 0.45f,
                bodyColor.g * 0.45f, bodyColor.b * 0.45f, 0.95f);
            RectTransform splitLeft = UiFactory.CreatePanel(root,
                "SplitLeft", silhouette);
            splitLeft.GetComponent<Image>().raycastTarget = false;
            Place(splitLeft, -14, -30, 28, 100);
            splitLeft.gameObject.SetActive(false);
            RectTransform splitRight = UiFactory.CreatePanel(root,
                "SplitRight", silhouette);
            splitRight.GetComponent<Image>().raycastTarget = false;
            Place(splitRight, 14, -30, 28, 100);
            splitRight.gameObject.SetActive(false);
            RectTransform slash = UiFactory.CreatePanel(root, "Slash",
                new Color(1f, 1f, 1f, 0.95f));
            slash.GetComponent<Image>().raycastTarget = false;
            Place(slash, 0, -10, 190, 7);
            slash.localRotation = Quaternion.Euler(0f, 0f, -38f);
            slash.gameObject.SetActive(false);
            // 기모으기 오라 (기모으기 중에만 표시)
            RectTransform aura = UiFactory.CreatePanel(root, "ChargeAura",
                new Color(0.35f, 0.85f, 1f, 0.30f));
            aura.GetComponent<Image>().raycastTarget = false;
            Place(aura, 0, -20, 115, 155);
            aura.gameObject.SetActive(false);
            Text name = UiFactory.CreateText(root, "Name",
                L.Name(officer) + (weapon.Name != null
                    ? " · " + weapon.Name : ""),
                15, Color.white, TextAnchor.MiddleCenter);
            Place(name.rectTransform, 0, 92, 180, 24);
            int might = MightOf(officer);
            // 무력이 높을수록 기력 상한이 커서 1:100도 버틸 수 있음
            float maxStamina = 70f + might * 0.6f;
            float startStamina = maxStamina;
            if (_setup != null && _setup.State != null && officer != null)
                startStamina = Math.Max(maxStamina * 0.45f,
                    Math.Min(maxStamina,
                        EconomyUnits.StaminaOf(_setup.State, officer.id) *
                        maxStamina / 100f));
            return new Fighter
            {
                Officer = officer,
                PlayerSide = playerSide,
                Hp = hp,
                MaxHp = maxHp,
                Pos = new Vector2(x, -120f),
                Facing = playerSide ? 1 : -1,
                Root = root,
                Weapon = weaponRt,
                BodyImage = body.GetComponent<Image>(),
                BodyColor = bodyColor,
                Stamina = startStamina,
                MaxStamina = maxStamina,
                ChargeAura = aura,
                BodyRoot = body,
                PortraitRoot =
                    portrait.GetComponent<RectTransform>(),
                SplitLeft = splitLeft,
                SplitRight = splitRight,
                SlashLine = slash,
            };
        }

        private struct WeaponVisual
        {
            public string Name;
            public Color Color;
            public float Length;
        }

        /// <summary>
        /// 유명 무기 화면 반영 교체 지점. 전용 무기 스프라이트가
        /// 준비되면 여기서 Sprite를 반환하도록 확장하면 됩니다.
        /// </summary>
        private WeaponVisual WeaponVisualFor(Officer officer)
        {
            string id = officer != null ? officer.id : "";
            // 시장에서 산 명품 무기가 있으면 그 무기로 반영
            if (_setup != null && _setup.State != null && officer != null)
            {
                ItemDef owned = OfficerLife.WeaponOf(_setup.State,
                    officer.id);
                if (owned != null)
                    return new WeaponVisual
                    {
                        Name = owned.Name,
                        Color = new Color(0.95f, 0.80f, 0.30f),
                        Length = 84f + owned.Bonus * 2f,
                    };
            }
            switch (id)
            {
                case "guan_yu": return new WeaponVisual { Name = "청룡언월도", Color = new Color(0.2f, 0.8f, 0.4f), Length = 86f };
                case "zhang_fei": return new WeaponVisual { Name = "장팔사모", Color = new Color(0.15f, 0.15f, 0.15f), Length = 92f };
                case "lu_bu": return new WeaponVisual { Name = "방천화극", Color = new Color(0.9f, 0.25f, 0.2f), Length = 90f };
                case "liu_bei": return new WeaponVisual { Name = "쌍고검", Color = new Color(0.9f, 0.9f, 0.95f), Length = 58f };
                case "cao_cao": return new WeaponVisual { Name = "의천검", Color = new Color(0.85f, 0.75f, 0.3f), Length = 62f };
                case "zhao_yun": return new WeaponVisual { Name = "용담창", Color = new Color(0.75f, 0.85f, 1f), Length = 88f };
                case "huang_zhong": return new WeaponVisual { Name = "철태궁", Color = new Color(0.6f, 0.4f, 0.2f), Length = 70f };
                case "ma_chao": return new WeaponVisual { Name = "호두창", Color = new Color(0.95f, 0.85f, 0.5f), Length = 86f };
                default: return new WeaponVisual { Name = null, Color = new Color(0.8f, 0.8f, 0.85f), Length = 64f };
            }
        }

        private void StartDuel()
        {
            _mode = Mode.Duel;
            _duelFought = true;
            _squadBar.gameObject.SetActive(false);
            _duelBar.gameObject.SetActive(true);
            _controlsHint.text = L.Get("bs_duel_controls");
            SetStatus(L.F("bs_duel_start", L.Name(_setup.Attacker),
                L.Name(_setup.Defender)));
            _playerFighter = MakeFighter(_setup.Attacker, true,
                _atkHp, _atkMaxHp, -260f);
            _enemyFighter = MakeFighter(_setup.Defender, false,
                _defHp, _defMaxHp, 260f);
            _arrowTimer = 2.5f;
            _subordinateTimer = 4f;
            InitSoldierPools(false);
            SetStatus(L.F("bs_duel_soldiers",
                _soldierPoolDefTotal, _soldierPoolAtkTotal));
        }

        private static int MightOf(Officer o)
        {
            return o != null && o.stats != null ? o.stats.might : 50;
        }

        private void PlayerAttack(bool foot)
        {
            if (_mode == Mode.Duel && !_duelAuto)
            {
                // 흘리기: 상대 예고 공격이 닿기 직전 타이밍 창 안에서
                // 같은 종류(손↔손, 발↔발) 버튼을 누르면 흘립니다.
                // 종류가 틀리면 헛스윙 경직으로 정상 피격되고,
                // 너무 일찍 누르면 그냥 내 공격으로 나갑니다.
                // 잡은 상태에서는 방향+공격으로 던지기
                // (방향 입력이 없으면 바라보는 쪽으로 던짐)
                if (_playerFighter != null &&
                    _playerFighter.Holding != null)
                {
                    int dir = _playerMoveDir != 0
                        ? _playerMoveDir : _playerFighter.Facing;
                    ExecuteThrow(_playerFighter,
                        _playerFighter.Holding, dir);
                    return;
                }
                // 잡힌 상태에서는 공격 연타로 몸부림쳐 빠져나가기
                if (_playerFighter != null &&
                    _playerFighter.HeldBy != null)
                {
                    _playerFighter.HoldTimer -= 0.35f;
                    SetStatus(L.Get("bs_grab_struggle"));
                    return;
                }
                if (_playerFighter.ChargingKi) return; // 기모으기 중 무방비
                if (TryParryInput(_playerFighter, _enemyFighter, foot))
                    return;
                // 화살 튕겨내기: 날아오는 화살을 향해 휘두르면 튕겨냄
                if (TryDeflectArrows(_playerFighter) > 0)
                {
                    _playerFighter.AttackCooldown = Math.Max(
                        _playerFighter.AttackCooldown, 0.25f);
                    return;
                }
                FighterAttack(_playerFighter, _enemyFighter, foot, false);
            }
            else if (_mode == Mode.Retreat)
                RetreatAttack();
        }

        // 흘리기 타이밍 창: 상대 공격이 닿기 전 이 시간 안에 눌러야 함
        private const float ParryWindowSeconds = 0.30f;

        private bool TryParryInput(Fighter self, Fighter foe, bool foot)
        {
            if (self == null || foe == null) return false;
            // 필살기는 방어 불가능하고 흘리기로만 흘릴 수 있습니다.
            // 발동 직전 타이밍에 손(무기) 버튼을 눌러야 흘립니다.
            if (foe.SpecialPending)
            {
                if (foe.SpecialTimer > SpecialParryWindowSeconds)
                    return false; // 너무 이름: 내 공격으로 진행
                if (Math.Abs(self.Pos.x - foe.Pos.x) >
                    SpecialRange(foe))
                    return false;
                if (self.Stagger > 0f || self.EatingMantou ||
                    self.Thrown || self.HeldBy != null ||
                    self.Holding != null || self.ChargingKi ||
                    self.Bisected)
                    return true; // 무방비 상태에서는 흘리기 불가
                if (!foot) ExecuteSpecialParry(self, foe);
                else
                {
                    self.AttackCooldown = Math.Max(
                        self.AttackCooldown, 0.55f);
                    self.Stagger = Math.Max(self.Stagger, 0.30f);
                    SetStatus(L.Get("bs_special_parry_wrong"));
                }
                return true;
            }
            if (!foe.PendingActive) return false;
            if (foe.PendingTimer > ParryWindowSeconds)
                return false; // 너무 이름: 내 공격으로 진행
            if (Math.Abs(self.Pos.x - foe.Pos.x) > 190f)
                return false; // 닿지 않는 거리면 흘릴 것도 없음
            if (self.Stagger > 0f || self.EatingMantou || self.Thrown ||
                self.HeldBy != null || self.Holding != null ||
                self.ChargingKi)
                return true; // 경직/만두/던져짐/기모으기 중에는 흘리기 불가
            if (foot == foe.PendingFoot)
            {
                ExecuteParry(self, foe, foot);
            }
            else
            {
                // 종류가 틀림: 헛스윙 경직이 생겨 상대 공격을 그대로 맞음
                self.AttackCooldown = Math.Max(self.AttackCooldown,
                    foot ? 0.55f : 0.38f);
                self.Stagger = Math.Max(self.Stagger, 0.30f);
                self.Facing = foe.Pos.x >= self.Pos.x ? 1 : -1;
                if (self.Weapon != null)
                    self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                        self.Facing * (foot ? 40f : -55f));
                SetStatus(L.Get("bs_parry_wrong"));
            }
            return true;
        }

        private void ExecuteParry(Fighter self, Fighter foe, bool foot)
        {
            // 상대 공격을 흘리고 경직시킨 뒤 반격 확정 타격
            foe.PendingActive = false;
            foe.Stagger = Math.Max(foe.Stagger, 0.8f);
            self.Facing = foe.Pos.x >= self.Pos.x ? 1 : -1;
            if (self.Weapon != null)
                self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * (foot ? 40f : -55f));
            float dmg = (foot ? 14f : 10f) +
                        MightOf(self.Officer) * (foot ? 0.35f : 0.28f);
            foe.Hp -= dmg; // 반격은 흘리기로 확정, 다시 흘릴 수 없음
            FlashFighter(foe);
            RegisterComboHit(self);
            HitMobsInArc(self, 120f + MightOf(self.Officer) * 0.5f,
                dmg, 200f, 0f);
            self.AttackCooldown = Math.Max(self.AttackCooldown, 0.30f);
            SetStatus(L.Get("bs_parry_success"));
        }

        // 자동 잡기 거리: 이동으로 이만큼 바짝 붙으면 잡은 상태가 됨
        private const float GrabRange = 58f;

        // 천지를 먹다식 자동 잡기: 잡기 전용 입력 없이, 상대가
        // 공격 중이 아닐 때 이동으로 바짝 붙으면 자동으로 잡습니다.
        // 상대가 무기를 휘두르거나 발차기 등 공격 동작 중일 때
        // 붙으면 잡기가 성립하지 않고 그 공격에 맞습니다(흘리기
        // 타이밍 규칙은 그대로). 무력 차이가 클수록 성공률이
        // 달라지고, 상대가 경직/만두 중이면 잡기 쉽습니다.
        // 실패하면 밀려나며 잠시 다시 잡을 수 없습니다.
        private void TryAutoGrab(Fighter self, Fighter foe, int moveDir)
        {
            if (self == null || foe == null || moveDir == 0) return;
            if (self.Holding != null || self.HeldBy != null ||
                foe.Holding != null || foe.HeldBy != null) return;
            if (self.Stagger > 0f || self.EatingMantou || self.Thrown ||
                self.ChargingKi || foe.Thrown ||
                self.GrabCooldown > 0f) return;
            // 상대(또는 나)가 공격 동작 중이면 잡기 불가: 붙으면 맞음
            if (foe.PendingActive || foe.AttackSwingTimer > 0f ||
                foe.SpecialPending || self.SpecialPending ||
                self.PendingActive || self.AttackSwingTimer > 0f) return;
            if (self.Pos.y > -90f || foe.Pos.y > -90f) return;
            float dx = foe.Pos.x - self.Pos.x;
            if (Math.Abs(dx) > GrabRange) return;
            if (moveDir != (dx >= 0f ? 1 : -1)) return; // 상대 쪽 이동 중
            self.GrabCooldown = 1.2f;
            self.Facing = dx >= 0f ? 1 : -1;
            double chance = 0.55 +
                (MightOf(self.Officer) - MightOf(foe.Officer)) * 0.008;
            if (foe.Stagger > 0f) chance += 0.25;
            if (foe.EatingMantou) chance += 0.20;
            if (foe.ChargingKi) chance += 0.20; // 기모으기 중 무방비
            // 정면/후방 판정: 상대가 나를 보고 있으면 정면,
            // 등지고 있으면 측면/후방으로 돌아 붙은 것입니다.
            bool frontal = (self.Pos.x >= foe.Pos.x ? 1 : -1) ==
                           foe.Facing;
            bool foeVulnerable = foe.Stagger > 0f || foe.EatingMantou ||
                                 foe.ChargingKi;
            // 공격이 끝난 직후의 틈(휘두름 종료, 쿨다운 중)
            bool foeGap = foe.AttackCooldown > 0f;
            if (!frontal)
                chance += 0.20; // 후방 접근은 잡기 쉬움
            else if (!foeVulnerable && !foeGap)
                chance *= 0.20; // 정면 무리한 잡기는 거의 안 됨
            else if (!foeVulnerable)
                chance -= 0.10; // 공격 후 틈이라도 정면은 불리
            if (chance < 0.05) chance = 0.05;
            if (chance > 0.90) chance = 0.90;
            if (_rng.NextDouble() >= chance)
            {
                // 뿌리쳐짐: 뒤로 밀려나고 빈틈 경직
                self.Pos.x = Mathf.Clamp(self.Pos.x - self.Facing * 55f,
                    -540f, 540f);
                self.Stagger = Math.Max(self.Stagger, 0.35f);
                SetStatus(L.F("bs_grab_fail", L.Name(foe.Officer)));
                return;
            }
            self.Holding = foe;
            foe.HeldBy = self;
            self.HoldElapsed = 0f;
            // 무력이 높을수록 오래 붙잡고, 잡힌 쪽 무력이 높을수록 빨리 탈출
            foe.HoldTimer = Math.Max(1.2f, 2.6f +
                (MightOf(self.Officer) - MightOf(foe.Officer)) * 0.02f);
            foe.PendingActive = false;
            foe.AiParryPlanned = false;
            foe.EatingMantou = false;
            SetCharging(foe, false);
            foe.Pos.x = self.Pos.x + self.Facing * 42f;
            foe.Facing = -self.Facing;
            SetStatus(L.F("bs_grabbed", L.Name(self.Officer),
                L.Name(foe.Officer)));
        }

        // 정면 사거리 반응: 적이 앞에 있으면 공격모션으로 전환.
        // 상대가 내 정면 사거리 안에 들어와 접근하면 짧은 반응
        // 시간 뒤 손/발 공격을 시작하므로, 정면으로 걸어 들어가
        // 잡는 것은 거의 성립하지 않습니다. 경직/만두/공격 후
        // 쿨다운 중에는 반응하지 않아 그 틈이 잡기 기회가 됩니다.
        // 측면/후방 접근은 정면이 아니라 반응하지 않습니다.
        private const float FrontalRange = 165f;

        private void UpdateFrontalReaction(Fighter self, Fighter foe,
            int foeMove, float dt)
        {
            if (self == null || foe == null) return;
            float rel = foe.Pos.x - self.Pos.x; // 상대의 내 기준 위치
            bool foeInFront = (rel >= 0f ? 1 : -1) == self.Facing;
            bool foeApproaching = foeMove != 0 &&
                foeMove == (rel >= 0f ? -1 : 1);
            bool canReact = foeInFront &&
                Math.Abs(rel) <= FrontalRange &&
                (foeApproaching || Math.Abs(rel) <= 120f) &&
                self.Stagger <= 0f && !self.EatingMantou &&
                !self.ChargingKi &&
                !self.Thrown && self.HeldBy == null &&
                self.Holding == null && !self.PendingActive &&
                self.AttackSwingTimer <= 0f &&
                self.AttackCooldown <= 0f &&
                !foe.Thrown && foe.HeldBy == null &&
                foe.Pos.y <= -90f && self.Pos.y <= -90f;
            if (!canReact)
            {
                self.FrontalReactionTimer = -1f;
                return;
            }
            if (self.FrontalReactionTimer < 0f)
            {
                // 지력이 높을수록 빨리 공격모션으로 전환
                int intel = self.Officer != null &&
                            self.Officer.stats != null
                    ? self.Officer.stats.intelligence : 50;
                self.FrontalReactionTimer = Math.Max(0.08f,
                    Math.Min(0.20f, 0.22f - intel * 0.0012f));
                return;
            }
            self.FrontalReactionTimer -= dt;
            if (self.FrontalReactionTimer > 0f) return;
            self.FrontalReactionTimer = -1f;
            // 멀면 발(사거리 김), 가까우면 주로 손
            bool foot = Math.Abs(rel) > 120f
                ? _rng.NextDouble() < 0.7
                : _rng.NextDouble() < 0.35;
            FighterAttack(self, foe, foot, false);
        }

        private void ReleaseHold(Fighter holder, bool escaped)
        {
            if (holder == null || holder.Holding == null) return;
            Fighter foe = holder.Holding;
            holder.Holding = null;
            foe.HeldBy = null;
            holder.GrabCooldown = Math.Max(holder.GrabCooldown, 1.0f);
            foe.GrabCooldown = Math.Max(foe.GrabCooldown, 0.8f);
            if (escaped)
            {
                foe.Pos.x = Mathf.Clamp(
                    foe.Pos.x + (foe.Pos.x >= holder.Pos.x ? 60f : -60f),
                    -540f, 540f);
                holder.Stagger = Math.Max(holder.Stagger, 0.4f);
                SetStatus(L.F("bs_grab_escape", L.Name(foe.Officer)));
            }
        }

        // 잡은 상태에서 방향+공격으로 던지기
        private void ExecuteThrow(Fighter self, Fighter foe, int dir)
        {
            if (self == null || foe == null) return;
            if (dir == 0) dir = self.Facing;
            self.Holding = null;
            foe.HeldBy = null;
            self.GrabCooldown = Math.Max(self.GrabCooldown, 1.0f);
            foe.GrabCooldown = Math.Max(foe.GrabCooldown, 0.8f);
            self.AttackCooldown = Math.Max(self.AttackCooldown, 0.6f);
            self.Facing = dir;
            foe.PendingActive = false;
            foe.AiParryPlanned = false;
            foe.EatingMantou = false;
            SetCharging(foe, false);
            foe.Thrown = true;
            foe.ThrowerMight = MightOf(self.Officer);
            foe.ThrowVx = dir * (360f + foe.ThrowerMight * 2.2f);
            foe.Vy = 540f;
            foe.ThrowHitSquads.Clear();
            foe.Facing = -dir;
            SetStatus(L.F("bs_grab_success", L.Name(self.Officer),
                L.Name(foe.Officer)));
        }

        // 잡은/잡힌 상태 유지: 잡힌 장수는 붙잡힌 위치에 고정되고
        // 시간이 지나면 빠져나갑니다. AI가 잡은 경우 잠시 뒤
        // 상대 진영 쪽으로 던집니다.
        private void UpdateHold(Fighter holder, Fighter foe, float dt)
        {
            if (holder == null || foe == null ||
                holder.Holding != foe) return;
            holder.HoldElapsed += dt;
            foe.HoldTimer -= dt;
            foe.Pos.x = holder.Pos.x + holder.Facing * 42f;
            foe.Pos.y = -120f;
            foe.Facing = -holder.Facing;
            bool holderIsAi = !holder.PlayerSide || _duelAuto;
            if (holderIsAi && holder.HoldElapsed >= 0.7f)
            {
                // 상대 병졸 진영 쪽으로 던져 충돌 노리기
                int dir = foe.PlayerSide ? -1 : 1;
                ExecuteThrow(holder, foe, dir);
                return;
            }
            if (foe.HoldTimer <= 0f) ReleaseHold(holder, true);
        }

        // 던져진 장수가 병졸 부대에 부딪히면 충돌 피해(병력 손실)를
        // 주고 속도가 줄며, 본인도 조금 더 다칩니다.
        private void UpdateThrownCollisions(Fighter f)
        {
            if (f == null || !f.Thrown) return;
            foreach (Squad sq in _squads)
            {
                if (sq.Troops <= 0f || f.ThrowHitSquads.Contains(sq))
                    continue;
                if (Math.Abs(sq.Pos.x - f.Pos.x) > 75f ||
                    Math.Abs(sq.Pos.y - f.Pos.y) > 85f) continue;
                f.ThrowHitSquads.Add(sq);
                float loss = Math.Min(sq.Troops,
                    25f + f.ThrowerMight * 0.6f);
                sq.Troops -= loss;
                f.Hp -= 6f;
                f.ThrowVx *= 0.55f;
                SetStatus(L.F("bs_throw_hit", (int)loss));
            }
        }

        private void PlayerJump()
        {
            if (_mode != Mode.Duel || _playerFighter == null ||
                _playerFighter.Thrown || _playerFighter.HeldBy != null ||
                _playerFighter.ChargingKi ||
                _playerFighter.SpecialPending ||
                _playerFighter.Bisected ||
                _playerFighter.Holding != null) return;
            if (_playerFighter.Pos.y <= -119f) _playerFighter.Vy = 420f;
        }

        private void PlayerSpecial()
        {
            if (_mode != Mode.Duel || _duelAuto) return;
            FighterSpecial(_playerFighter, _enemyFighter);
        }

        // 필살기 흘리기 타이밍 창: 발동 직전 이 시간 안에 손 버튼
        private const float SpecialParryWindowSeconds = 0.35f;
        private const float SpecialStaminaCost = 45f;

        private static float SpecialRange(Fighter self)
        {
            return 300f + MightOf(self.Officer) * 1.2f;
        }

        // 필살기 발동: 기합·대사 컷인과 짧은 준비 동작 후 발동.
        // 기력 소모가 크고 무력이 높을수록 준비가 빠르며 위력이 큽니다.
        // 방어(엄폐·무적 포함)는 불가능하고 흘리기로만 흘릴 수 있습니다.
        private void FighterSpecial(Fighter self, Fighter foe)
        {
            if (self == null || foe == null || self.AttackCooldown > 0f ||
                self.SpecialPending || self.SpecialCooldown > 0f ||
                self.Stagger > 0f || self.EatingMantou ||
                self.Thrown || foe.Thrown || self.Holding != null ||
                self.HeldBy != null || self.ChargingKi ||
                self.Bisected || foe.Bisected)
                return;
            if (!SpendFighterStamina(self, SpecialStaminaCost))
            {
                if (self.PlayerSide && !_duelAuto)
                    SetStatus(L.Get("bs_no_stamina"));
                return;
            }
            int might = MightOf(self.Officer);
            self.SpecialPending = true;
            // 무력이 높을수록 발동이 빠름 (0.55~0.90초 준비 동작)
            self.SpecialTimer = Math.Max(0.55f,
                Math.Min(0.90f, 0.95f - might * 0.004f));
            self.SpecialCooldown = 6f;
            self.AttackCooldown = self.SpecialTimer + 0.6f;
            self.AttackSwingTimer = self.SpecialTimer + 0.25f;
            self.IdleTimer = 0f;
            self.Facing = foe.Pos.x >= self.Pos.x ? 1 : -1;
            // 기합 자세: 무기를 높이 들고 오라를 두름
            if (self.Weapon != null)
                self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * 105f);
            if (self.ChargeAura != null)
                self.ChargeAura.gameObject.SetActive(true);
            // 자기 체력 일정 소모 (기존 규칙 유지)
            self.Hp = Math.Max(1f, self.Hp - self.MaxHp * 0.05f);
            ShowCutIn(self.Officer);
            SetStatus(L.F("bs_special_windup", L.Name(self.Officer),
                SpecialQuote(self.Officer)));
            PlanAiSpecialParry(foe, self);
        }

        // 무력 90 이상 23명의 고유 대사 (나머지는 범용 기합 대사)
        private static string SpecialQuote(Officer officer)
        {
            string id = officer != null ? officer.id : "";
            switch (id)
            {
                case "guan_yu": return L.Get("bs_quote_guan_yu");
                case "zhang_fei": return L.Get("bs_quote_zhang_fei");
                case "lu_bu": return L.Get("bs_quote_lu_bu");
                case "zhao_yun": return L.Get("bs_quote_zhao_yun");
                case "ma_chao": return L.Get("bs_quote_ma_chao");
                case "huang_zhong": return L.Get("bs_quote_huang_zhong");
                case "sun_ce": return L.Get("bs_quote_sun_ce");
                case "dian_wei": return L.Get("bs_quote_dian_wei");
                case "xu_chu": return L.Get("bs_quote_xu_chu");
                case "gan_ning": return L.Get("bs_quote_gan_ning");
                case "taishi_ci": return L.Get("bs_quote_taishi_ci");
                case "xiahou_dun": return L.Get("bs_quote_xiahou_dun");
                case "zhang_liao": return L.Get("bs_quote_zhang_liao");
                case "pang_de": return L.Get("bs_quote_pang_de");
                case "xu_huang": return L.Get("bs_quote_xu_huang");
                case "yu_jin": return L.Get("bs_quote_yu_jin");
                case "yue_jin": return L.Get("bs_quote_yue_jin");
                case "yan_liang": return L.Get("bs_quote_yan_liang");
                case "hua_xiong": return L.Get("bs_quote_hua_xiong");
                case "sun_jian": return L.Get("bs_quote_sun_jian");
                case "wang_rong": return L.Get("bs_quote_wang_rong");
                case "gongsun_zan": return L.Get("bs_quote_gongsun_zan");
                case "zhu_ran": return L.Get("bs_quote_zhu_ran");
                default: return L.Get("bs_quote_generic");
            }
        }

        private void ShowCutIn(Officer officer)
        {
            Sprite sprite = officer != null
                ? ArtLoader.LoadSprite("Commercial/Portraits/" + officer.id)
                : null;
            // 초상화가 없어도 이름·대사 컷인은 표시합니다.
            _cutInFace.sprite = sprite;
            _cutInFace.enabled = sprite != null;
            if (_cutInName != null)
                _cutInName.text = L.Name(officer);
            if (_cutInQuote != null)
                _cutInQuote.text = SpecialQuote(officer);
            _cutIn.gameObject.SetActive(true);
            _cutInTimer = 1.1f;
        }

        // AI도 필살기를 흘리려고 시도합니다. 방어 불가능한 기술이라
        // 흘리기 성공률이 일반 공격보다 낮습니다.
        private void PlanAiSpecialParry(Fighter defender, Fighter attacker)
        {
            if (defender == null || defender.Stagger > 0f ||
                defender.EatingMantou || defender.ChargingKi ||
                defender.Bisected) return;
            bool defenderIsAi = !defender.PlayerSide || _duelAuto;
            if (!defenderIsAi) return;
            if (Math.Abs(defender.Pos.x - attacker.Pos.x) >
                SpecialRange(attacker)) return;
            int might = MightOf(defender.Officer);
            int intel = defender.Officer != null &&
                        defender.Officer.stats != null
                ? defender.Officer.stats.intelligence : 50;
            double chance = 0.06 + might / 420.0 + intel / 650.0;
            if (chance > 0.45) chance = 0.45;
            if (_rng.NextDouble() < chance)
            {
                defender.AiSpecialParryPlanned = true;
                defender.AiSpecialParryTimer = Math.Max(0.02f,
                    attacker.SpecialTimer -
                    (float)(0.05 + _rng.NextDouble() * 0.26));
            }
        }

        private void UpdateAiSpecialParry(Fighter self, Fighter foe,
            float dt)
        {
            if (self == null || foe == null ||
                !self.AiSpecialParryPlanned) return;
            self.AiSpecialParryTimer -= dt;
            if (self.AiSpecialParryTimer > 0f) return;
            self.AiSpecialParryPlanned = false;
            if (foe.SpecialPending &&
                foe.SpecialTimer <= SpecialParryWindowSeconds &&
                self.Stagger <= 0f && !self.EatingMantou &&
                !self.ChargingKi && !self.Bisected &&
                Math.Abs(self.Pos.x - foe.Pos.x) <= SpecialRange(foe))
                ExecuteSpecialParry(self, foe);
        }

        // 필살기 흘리기 성공: 기술을 흘려내고 상대 경직 + 반격
        private void ExecuteSpecialParry(Fighter self, Fighter foe)
        {
            foe.SpecialPending = false;
            foe.AiSpecialParryPlanned = false;
            if (foe.ChargeAura != null && !foe.ChargingKi)
                foe.ChargeAura.gameObject.SetActive(false);
            foe.Stagger = Math.Max(foe.Stagger, 1.2f);
            self.Facing = foe.Pos.x >= self.Pos.x ? 1 : -1;
            if (self.Weapon != null)
                self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * -55f);
            float dmg = 16f + MightOf(self.Officer) * 0.4f;
            foe.Hp -= dmg;
            FlashFighter(foe);
            RegisterComboHit(self);
            self.AttackCooldown = Math.Max(self.AttackCooldown, 0.35f);
            _shakeTimer = Math.Max(_shakeTimer, 0.12f);
            SetStatus(L.F("bs_special_parried", L.Name(self.Officer),
                L.Name(foe.Officer)));
        }

        // 필살기 준비 동작 진행과 발동 판정
        private void UpdateSpecial(Fighter self, Fighter foe, float dt)
        {
            if (self == null) return;
            if (self.SpecialCooldown > 0f)
                self.SpecialCooldown -= dt;
            if (!self.SpecialPending) return;
            if (self.Stagger > 0f || self.EatingMantou ||
                self.HeldBy != null || self.Bisected)
            {
                // 준비 중 경직되면 필살기가 끊깁니다
                self.SpecialPending = false;
                if (self.ChargeAura != null && !self.ChargingKi)
                    self.ChargeAura.gameObject.SetActive(false);
                return;
            }
            self.SpecialTimer -= dt;
            if (self.ChargeAura != null)
            {
                float pulse = 1.15f + (float)Math.Sin(
                    _duelElapsed * 14f) * 0.2f;
                self.ChargeAura.localScale =
                    new Vector3(pulse, pulse, 1f);
            }
            if (self.SpecialTimer > 0f) return;
            self.SpecialPending = false;
            if (self.ChargeAura != null && !self.ChargingKi)
                self.ChargeAura.gameObject.SetActive(false);
            ResolveSpecial(self, foe);
        }

        private void ResolveSpecial(Fighter self, Fighter foe)
        {
            int might = MightOf(self.Officer);
            float range = SpecialRange(self);
            self.Facing = foe != null && foe.Pos.x >= self.Pos.x
                ? 1 : -1;
            if (self.Weapon != null)
                self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * -70f); // 크게 휘둘러 내리침
            HitMobsInArc(self, range, 45f + might * 1.1f,
                420f, 520f);
            _shakeTimer = Math.Max(_shakeTimer, 0.30f);
            HitStopOnce(0.10f, 0.10f);
            SlashAt(new Vector2(
                    self.Pos.x + self.Facing * 90f, self.Pos.y),
                self.Facing, new Color(1f, 0.85f, 0.4f, 0.95f), 320f);
            SoundManager.Ensure().PlaySfx("drum");
            if (foe == null || foe.Bisected ||
                Math.Abs(self.Pos.x - foe.Pos.x) > range ||
                Math.Abs(self.Pos.y - foe.Pos.y) >= 150f)
            {
                SetStatus(L.F("bs_special_miss", L.Name(self.Officer)));
                return;
            }
            // 방어 불가능: 엄폐·무적(승룡권)·기모으기 여부와 무관하게
            // 흘리지 못하면 그대로 맞습니다.
            bool wasHalfOrBelow = foe.Hp <= foe.MaxHp * 0.5f;
            // 맞으면 체력 절반 정도 감소 (무력 비례)
            float dmg = foe.MaxHp * (0.42f + might * 0.0016f);
            InterruptCharge(foe);
            foe.PendingActive = false;
            foe.AiParryPlanned = false;
            foe.AiSpecialParryPlanned = false;
            foe.SpecialPending = false;
            if (foe.ChargeAura != null && !foe.ChargingKi)
                foe.ChargeAura.gameObject.SetActive(false);
            FlashFighter(foe);
            RegisterComboHit(self);
            if (wasHalfOrBelow)
            {
                // 반 이하 체력에서 맞으면 반갈죽 장면 후 쓰러짐
                foe.Hp = 0f;
                StartBisect(self, foe);
                return;
            }
            foe.Hp -= dmg;
            foe.Stagger = Math.Max(foe.Stagger, 1.0f);
            foe.Pos.x = Mathf.Clamp(foe.Pos.x +
                self.Facing * (70f + might * 0.5f), -540f, 540f);
            SetStatus(L.F("bs_special_hit", L.Name(self.Officer),
                L.Name(foe.Officer)));
            if (foe.Hp <= 0f) _generalDown = true;
        }

        // 반갈죽 장면: 어두운 실루엣 두 조각이 베기 궤적과 함께
        // 갈라져 쓰러지는 효과 중심 연출 (과도한 잔인함 지양)
        private void StartBisect(Fighter self, Fighter foe)
        {
            foe.Bisected = true;
            foe.BisectTimer = 1.5f;
            foe.Stagger = 2f;
            foe.Combo = 0;
            _generalDown = true;
            if (!foe.PlayerSide) _captureBonus = true;
            if (foe.BodyRoot != null)
                foe.BodyRoot.gameObject.SetActive(false);
            if (foe.PortraitRoot != null)
                foe.PortraitRoot.gameObject.SetActive(false);
            if (foe.Weapon != null)
                foe.Weapon.gameObject.SetActive(false);
            if (foe.ChargeAura != null)
                foe.ChargeAura.gameObject.SetActive(false);
            if (foe.SplitLeft != null)
            {
                foe.SplitLeft.gameObject.SetActive(true);
                Place(foe.SplitLeft, -14, -30, 28, 100);
                foe.SplitLeft.localRotation = Quaternion.identity;
            }
            if (foe.SplitRight != null)
            {
                foe.SplitRight.gameObject.SetActive(true);
                Place(foe.SplitRight, 14, -30, 28, 100);
                foe.SplitRight.localRotation = Quaternion.identity;
            }
            if (foe.SlashLine != null)
            {
                foe.SlashLine.gameObject.SetActive(true);
                foe.SlashLine.localRotation =
                    Quaternion.Euler(0f, 0f, -38f);
            }
            _shakeTimer = Math.Max(_shakeTimer, 0.45f);
            HitStopOnce(0.06f, 0.16f);
            SlashAt(foe.Pos, self.Facing,
                new Color(1f, 1f, 1f, 0.95f), 360f);
            SetStatus(L.F("bs_special_bisect", L.Name(self.Officer),
                L.Name(foe.Officer)));
        }

        private void UpdateBisect(Fighter f, float dt)
        {
            if (f == null || !f.Bisected || f.BisectTimer <= 0f)
                return;
            f.BisectTimer -= dt;
            float t = Math.Max(0f, 1.5f - f.BisectTimer); // 경과 시간
            float apart = Math.Min(1f, t / 0.9f);
            if (f.SplitLeft != null)
            {
                f.SplitLeft.anchoredPosition = new Vector2(
                    -14f - apart * 46f, -30f - apart * 34f);
                f.SplitLeft.localRotation = Quaternion.Euler(0f, 0f,
                    apart * 42f);
            }
            if (f.SplitRight != null)
            {
                f.SplitRight.anchoredPosition = new Vector2(
                    14f + apart * 46f, -30f - apart * 34f);
                f.SplitRight.localRotation = Quaternion.Euler(0f, 0f,
                    -apart * 42f);
            }
            if (f.SlashLine != null && t > 0.35f)
                f.SlashLine.gameObject.SetActive(false);
        }

        private void FighterAttack(Fighter self, Fighter foe, bool foot,
            bool special)
        {
            if (self == null || foe == null || self.AttackCooldown > 0f ||
                self.Stagger > 0f || self.EatingMantou || self.Thrown ||
                foe.Thrown || self.Holding != null ||
                self.HeldBy != null || self.PendingActive ||
                self.SpecialPending || self.Bisected || foe.Bisected ||
                self.ChargingKi || self.Exhausted) return;
            // 공격에도 기력이 조금씩 닳음 (무력 높을수록 효율적)
            self.Stamina = Math.Max(0f, self.Stamina -
                Math.Max(1f, 3.5f - MightOf(self.Officer) / 50f));
            self.IdleTimer = 0f;
            // 예고 동작: 손/발 종류가 보이게 무기 자세를 취하고,
            // 닿기까지 짧은 시간이 있어 상대가 같은 종류로 흘릴 수 있음
            float windup = foot ? 0.48f : 0.38f;
            self.AttackCooldown = windup + (foot ? 0.35f : 0.25f);
            self.PendingActive = true;
            self.PendingFoot = foot;
            self.PendingTimer = windup;
            // 예고부터 휘두름이 끝날 때까지 공격 동작 중으로 취급
            self.AttackSwingTimer = windup + 0.18f;
            self.Facing = foe.Pos.x >= self.Pos.x ? 1 : -1;
            if (self.Weapon != null)
                self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * (foot ? -35f : 55f)); // 예고 자세
            PlanAiParry(foe, self, foot, windup);
        }

        // AI(상대 장수/오토 플레이어)도 같은 규칙으로 흘리기 시도:
        // 예고 공격 종류를 보고 무력/지력 기반 확률로 같은 종류 버튼을
        // 타이밍 창 안에서 누르는 것으로 예약합니다.
        private void PlanAiParry(Fighter defender, Fighter attacker,
            bool foot, float windup)
        {
            if (defender == null || defender.Stagger > 0f ||
                defender.EatingMantou) return;
            bool defenderIsAi = !defender.PlayerSide || _duelAuto;
            if (!defenderIsAi) return; // 수동 플레이어는 직접 입력
            if (Math.Abs(defender.Pos.x - attacker.Pos.x) > 190f) return;
            int might = MightOf(defender.Officer);
            int intel = defender.Officer != null &&
                        defender.Officer.stats != null
                ? defender.Officer.stats.intelligence : 50;
            double chance = 0.10 + might / 350.0 + intel / 500.0;
            if (chance > 0.60) chance = 0.60;
            if (_rng.NextDouble() < chance)
            {
                defender.AiParryPlanned = true;
                defender.AiParryFoot = foot; // 같은 종류로 대응
                // 타이밍 창(닿기 전 0.30초) 안의 무작위 시점에 실행
                defender.AiParryTimer = Math.Max(0.02f,
                    windup - (float)(0.05 + _rng.NextDouble() * 0.22));
            }
        }

        private void UpdatePendingAttacks(float dt)
        {
            UpdatePendingAttack(_playerFighter, _enemyFighter, dt);
            UpdatePendingAttack(_enemyFighter, _playerFighter, dt);
            UpdateAiParry(_playerFighter, _enemyFighter, dt);
            UpdateAiParry(_enemyFighter, _playerFighter, dt);
        }

        private void UpdateAiParry(Fighter self, Fighter foe, float dt)
        {
            if (self == null || foe == null || !self.AiParryPlanned) return;
            self.AiParryTimer -= dt;
            if (self.AiParryTimer > 0f) return;
            self.AiParryPlanned = false;
            // 예약 시점에도 상대 예고 공격이 살아 있고 종류가 맞을 때만
            if (foe.PendingActive && foe.PendingFoot == self.AiParryFoot &&
                foe.PendingTimer <= ParryWindowSeconds &&
                self.Stagger <= 0f && !self.EatingMantou &&
                Math.Abs(self.Pos.x - foe.Pos.x) <= 190f)
                ExecuteParry(self, foe, self.AiParryFoot);
        }

        private void UpdatePendingAttack(Fighter self, Fighter foe,
            float dt)
        {
            if (self == null || foe == null || !self.PendingActive) return;
            if (self.Stagger > 0f || self.EatingMantou)
            {
                self.PendingActive = false; // 경직되면 공격 취소
                return;
            }
            self.PendingTimer -= dt;
            if (self.PendingTimer > 0f) return;
            self.PendingActive = false;
            bool foot = self.PendingFoot;
            self.Facing = foe.Pos.x >= self.Pos.x ? 1 : -1;
            if (self.Weapon != null)
                self.Weapon.localRotation = Quaternion.Euler(0f, 0f,
                    self.Facing * (foot ? 40f : -55f));
            int might = MightOf(self.Officer);
            // 무력이 높을수록 타격 범위가 넓어 병졸 여럿을 한 번에 벰
            float range = (foot ? 150f : 125f) + might * 0.55f;
            float dmg = (foot ? 14f : 10f) +
                        might * (foot ? 0.35f : 0.28f);
            HitMobsInArc(self, range, dmg * 1.25f,
                170f + might * 2f, foot ? 260f : 0f);
            if (Math.Abs(self.Pos.x - foe.Pos.x) <= range &&
                Math.Abs(self.Pos.y - foe.Pos.y) < 90f &&
                foe.InvulnTimer <= 0f)
            {
                if (foe.ChargingKi) dmg *= 1.35f; // 기모으기 중 추가 피해
                InterruptCharge(foe);
                foe.Hp -= dmg;
                FlashFighter(foe);
                SlashAt(foe.Pos, self.Facing,
                    foot ? new Color(1f, 0.65f, 0.35f, 0.9f)
                         : new Color(1f, 0.95f, 0.75f, 0.9f),
                    foot ? 230f : 200f);
                HitStopOnce(0.15f, 0.05f);
                _shakeTimer = Math.Max(_shakeTimer, 0.08f);
                SoundManager.Ensure().PlaySfx("thud");
                RegisterComboHit(self);
                foe.Pos.x = Mathf.Clamp(foe.Pos.x +
                    self.Facing * (12f + might * 0.25f), -540f, 540f);
                // 맞으면 잠시 경직: 공격 중에 붙어 잡으려던 쪽도
                // 그대로 맞고, 곧바로 잡기로 이어지지 않습니다.
                foe.Stagger = Math.Max(foe.Stagger, 0.35f);
                if (foe.PendingActive) foe.PendingActive = false;
            }
        }

        private void DealFighterDamage(Fighter foe, float dmg, Fighter from)
        {
            // 필살기/부하 화살 등 흘리기 대상이 아닌 피해
            foe.Hp -= dmg;
        }

        private int CountMobsNear(Fighter f, float range)
        {
            int n = 0;
            foreach (Mob m in _mobs)
                if (!m.Dead && m.PlayerSide != f.PlayerSide &&
                    Math.Abs(m.Pos.x - f.Pos.x) <= range) n++;
            return n;
        }

        private void UpdateDuel(float dt)
        {
            Fighter p = _playerFighter;
            Fighter e = _enemyFighter;
            if (p == null || e == null) return;

            _duelElapsed += dt;
            // 플레이어 입력 (키보드) 또는 오토 AI
            int move = 0;
            bool playerActed = false;
            if (_duelAuto)
            {
                move = AiMove(p, e, dt);
                playerActed = true;
            }
            else
            {
                if (Input.GetKey(KeyCode.LeftArrow) ||
                    Input.GetKey(KeyCode.A)) move = -1;
                if (Input.GetKey(KeyCode.RightArrow) ||
                    Input.GetKey(KeyCode.D)) move = 1;
                if (_touchMoveTimer > 0f)
                {
                    _touchMoveTimer -= dt;
                    move = _touchMoveDir;
                }
                _playerMoveDir = move;
                if (move != 0) _touchCharging = false;
                bool upHeld = Input.GetKey(KeyCode.UpArrow) ||
                              Input.GetKey(KeyCode.W);
                bool airborne = p.Pos.y > -115f;
                // 손+발 짧게=필살기, 길게=기모으기 (무방비)
                bool chargeConsumed = PollChargeInput(dt, true);
                if (chargeConsumed)
                { playerActed = true; }
                else if (upHeld && Input.GetKeyDown(KeyCode.J))
                { PlayerUppercut(); playerActed = true; } // 위+손 어퍼컷
                else if (airborne && Input.GetKeyDown(KeyCode.J))
                { PlayerRising(); playerActed = true; } // 점프 중 손 승룡권
                else if (Input.GetKeyDown(KeyCode.J))
                { PlayerAttack(false); playerActed = true; }
                else if (Input.GetKeyDown(KeyCode.K))
                { PlayerAttack(true); playerActed = true; }
                if (Input.GetKeyDown(KeyCode.Space))
                { _touchCharging = false; PlayerJump(); playerActed = true; }
                if (move != 0 || p.ChargingKi) playerActed = true;
            }
            int playerMoveForGrab = move;
            _playerMoveDir = _duelAuto ? 0 : move;
            MoveFighter(p, move, dt);
            int enemyMove = AiMove(e, p, dt);
            MoveFighter(e, enemyMove, dt);
            // 정면 사거리 반응: 적이 앞에 있으면 공격모션으로 전환
            // (수동 플레이어 본인은 직접 조작하므로 제외, 오토면 포함)
            UpdateFrontalReaction(e, p, playerMoveForGrab, dt);
            if (_duelAuto)
                UpdateFrontalReaction(p, e, enemyMove, dt);
            // 자동 잡기: 공격 중이 아닌 상대를 틈/후방에서 잡음
            TryAutoGrab(p, e, playerMoveForGrab);
            TryAutoGrab(e, p, enemyMove);
            UpdateHold(p, e, dt);
            UpdateHold(e, p, dt);
            UpdatePendingAttacks(dt);
            // 필살기: 흘리기 판정을 발동 판정보다 먼저 처리
            UpdateAiSpecialParry(p, e, dt);
            UpdateAiSpecialParry(e, p, dt);
            UpdateSpecial(p, e, dt);
            UpdateSpecial(e, p, dt);
            UpdateBisect(p, dt);
            UpdateBisect(e, dt);
            UpdateThrownCollisions(p);
            UpdateThrownCollisions(e);

            // 병졸 다수전 + 기력/방치 판정
            UpdateMobs(dt, p, e);
            UpdatePickups(dt, p, e);
            UpdateCharge(p, dt);
            UpdateCharge(e, dt);
            UpdateFighterStamina(p, playerActed, dt);
            UpdateFighterStamina(e, true, dt);

            // 부하 등장: 병종 구성에 맞는 부하가 화살/연노/보병 공격.
            // 가만히 있을수록 화살이 더 자주 날아와 고슴도치가 됩니다.
            _subordinateTimer -= dt;
            if (_subordinateTimer <= 0f)
            {
                _subordinateTimer = p.IdleTimer > 2f ? 1.4f : 5f;
                SpawnSubordinateArrow(false); // 수비 부하 → 플레이어
                SpawnSubordinateArrow(true);  // 아군 부하 → 상대
            }
            UpdateArrows(dt, p, e);

            // 만두 회복: 체력 35% 이하 장수는 뒤로 물러나 회복
            UpdateMantou(p, dt);
            UpdateMantou(e, dt);

            _atkHp = p.Hp;
            _defHp = e.Hp;

            // 기력 고갈 + 포위/화살 꽂힘 → 사로잡히거나 쓰러짐
            if (p.Exhausted && (p.StuckArrows >= 4 ||
                CountMobsNear(p, 130f) >= 3))
                p.Hp = Math.Min(p.Hp, p.MaxHp * 0.2f);
            if (e.Exhausted && (e.StuckArrows >= 4 ||
                CountMobsNear(e, 130f) >= 3))
            {
                e.Hp = Math.Min(e.Hp, e.MaxHp * 0.2f);
                _captureBonus = true;
            }
            // 승부 결정: 체력 25% 이하 또는 0
            // 반갈죽 장면이 끝나기 전에는 종료를 미룹니다.
            if (p.BisectTimer <= 0f && e.BisectTimer <= 0f &&
                (e.Hp <= e.MaxHp * 0.25f || p.Hp <= p.MaxHp * 0.25f))
            {
                _duelPlayerWon = e.Hp / e.MaxHp <= p.Hp / p.MaxHp;
                if (_duelPlayerWon) _defMorale = Math.Max(0.7f, _defMorale - 0.12f);
                else _atkMorale = Math.Max(0.7f, _atkMorale - 0.12f);
                EndDuel();
            }
        }

        private int AiMove(Fighter self, Fighter foe, float dt)
        {
            self.KeepFacingWhileMoving = false;
            if (self.Stagger > 0f || self.EatingMantou || self.Thrown ||
                self.HeldBy != null || self.SpecialPending ||
                self.Bisected)
                return 0;
            float dist = foe.Pos.x - self.Pos.x;
            // 잡은 상태에서는 천천히 끌고 가며 UpdateHold가 던짐
            if (self.Holding != null)
                return foe.PlayerSide ? -1 : 1;
            // 체력 나쁘면 만두 쪽(자기 후방)으로 후퇴
            if (self.Hp < self.MaxHp * 0.35f && !self.EatingMantou)
            {
                SetCharging(self, false);
                return self.PlayerSide ? -1 : 1;
            }
            // 기력 회복 판단: 만두 드랍을 노리거나, 궁수가 못 쏘는
            // 엄폐/사거리 밖에서 기모으기. 상대가 가까이 붙으면 중단.
            if (self.ChargingKi)
            {
                bool foeClose = Math.Abs(dist) < 150f &&
                    foe.Stagger <= 0f && !foe.EatingMantou;
                if (self.Stamina >= self.MaxStamina * 0.8f || foeClose ||
                    (InArcherDanger(self) &&
                     self.Stamina > self.MaxStamina * 0.55f))
                    SetCharging(self, false);
                else return 0;
            }
            if (self.Stamina < self.MaxStamina * 0.35f &&
                !foe.PendingActive && foe.AttackSwingTimer <= 0f)
            {
                Pickup drop = NearestPickup(self, 430f);
                if (drop != null &&
                    Math.Abs(drop.Pos.x - self.Pos.x) > 40f)
                    return drop.Pos.x > self.Pos.x ? 1 : -1;
                if (drop == null)
                {
                    if (!InArcherDanger(self) && Math.Abs(dist) > 210f)
                    {
                        SetCharging(self, true);
                        return 0;
                    }
                    // 엄폐 지대로 물러나 안전하게 기모으기 준비
                    if (!InCover(self))
                        return self.PlayerSide ? -1 : 1;
                    SetCharging(self, true);
                    return 0;
                }
            }
            // 상대가 공격 동작 중이면 붙어 잡으려 하지 않음:
            // 무력 우세가 크면 맞을 위험을 감수하고 붙지만,
            // 보통은 물러나거나 제자리에서 흘리기를 노립니다.
            if ((foe.PendingActive || foe.AttackSwingTimer > 0f) &&
                Math.Abs(dist) <= 170f)
            {
                int mightGap = MightOf(self.Officer) -
                               MightOf(foe.Officer);
                if (mightGap >= 25 && Math.Abs(dist) > GrabRange)
                    return dist > 0 ? 1 : -1; // 위험 감수하고 접근
                if (Math.Abs(dist) <= 130f)
                {
                    // 후퇴하면서도 상대 쪽을 계속 바라봄
                    self.KeepFacingWhileMoving = true;
                    return dist > 0 ? -1 : 1; // 공격 범위 밖으로 후퇴
                }
                return 0;
            }
            // 잡기 판단: 정면 무리한 잡기 시도는 피합니다.
            // 상대가 경직/만두 중이거나 공격이 끝난 틈이거나
            // 등지고 있을 때만 바짝 붙어 잡기를 노리고, 상대가
            // 나를 보고 준비된 상태면 공격 사거리에서 멈춥니다.
            bool foeFacingMe = (dist >= 0f ? -1 : 1) == foe.Facing;
            bool grabOpening = foe.Stagger > 0f || foe.EatingMantou ||
                foe.ChargingKi ||
                !foeFacingMe ||
                (foe.AttackCooldown > 0f && !foe.PendingActive &&
                 foe.AttackSwingTimer <= 0f);
            if (grabOpening && Math.Abs(dist) > 50f)
                return dist > 0 ? 1 : -1;
            if (foeFacingMe && Math.Abs(dist) < 80f &&
                foe.AttackCooldown <= 0f && foe.Stagger <= 0f &&
                !foe.EatingMantou)
            {
                self.KeepFacingWhileMoving = true;
                return dist > 0 ? -1 : 1; // 정면 잡기 구간에서 물러남
            }
            // 병졸에 포위되면 커맨드 기술로 쓸어냄 (오토 1:100)
            if (CountMobsNear(self, 150f) >= 3 &&
                self.AttackCooldown <= 0f && _rng.NextDouble() < dt * 1.2)
            {
                if (_rng.NextDouble() < 0.5)
                    FighterRising(self, foe);
                else
                    FighterUppercut(self, foe);
                return 0;
            }
            // 마무리 필살기: 상대 체력 반 이하이고 기력이 충분하면
            // 사거리 안에서 적극적으로 노립니다 (흘리면 역전 가능).
            if (foe.Hp <= foe.MaxHp * 0.5f &&
                self.Stamina >= SpecialStaminaCost &&
                self.SpecialCooldown <= 0f &&
                Math.Abs(dist) <= SpecialRange(self) * 0.85f &&
                _rng.NextDouble() < dt * 1.4)
            {
                FighterSpecial(self, foe);
                return 0;
            }
            if (Math.Abs(dist) > 110f) return dist > 0 ? 1 : -1;
            // 근접: 무력 기반 자동 공격/필살기.
            // 흘리기는 상대 예고 공격에 반응하는 PlanAiParry가 담당
            double roll = _rng.NextDouble();
            if (roll < dt * 0.7) FighterAttack(self, foe, roll < dt * 0.25, false);
            else if (roll < dt * 0.80 && self.Hp > self.MaxHp * 0.4f)
                FighterSpecial(self, foe);
            return 0;
        }

        private void MoveFighter(Fighter f, int move, float dt)
        {
            if (f.AttackCooldown > 0f) f.AttackCooldown -= dt;
            if (f.AttackSwingTimer > 0f) f.AttackSwingTimer -= dt;
            if (f.FacingChangeTimer > 0f)
            {
                f.FacingChangeTimer -= dt;
                if (f.FacingChangeTimer <= 0f && f.DesiredFacing != 0)
                {
                    f.Facing = f.DesiredFacing;
                    f.DesiredFacing = 0;
                }
            }
            if (f.Stagger > 0f) f.Stagger -= dt;
            if (f.GrabCooldown > 0f) f.GrabCooldown -= dt;
            if (f.Thrown)
            {
                // 던져져 날아가는 중: 수평 이동 + 벽에서 튕김
                f.Pos.x += f.ThrowVx * dt;
                if (f.Pos.x < -540f || f.Pos.x > 540f)
                {
                    f.Pos.x = Mathf.Clamp(f.Pos.x, -540f, 540f);
                    f.ThrowVx = -f.ThrowVx * 0.4f;
                }
                if (f.Root != null)
                    f.Root.localRotation = Quaternion.Euler(0f, 0f,
                        f.ThrowVx > 0f ? -35f : 35f);
            }
            else if (move != 0 && f.Stagger <= 0f && !f.EatingMantou &&
                     !f.ChargingKi && !f.SpecialPending &&
                     !f.Bisected && f.HeldBy == null)
            {
                bool manualPlayer = f.PlayerSide && !_duelAuto;
                if (manualPlayer || f.Holding != null)
                {
                    f.Facing = move;
                    f.DesiredFacing = 0;
                    f.FacingChangeTimer = 0f;
                }
                else if (!f.KeepFacingWhileMoving && move != f.Facing)
                {
                    // AI는 방향 전환에 짧은 시간이 걸림 (후방 틈)
                    if (f.DesiredFacing != move)
                    {
                        f.DesiredFacing = move;
                        f.FacingChangeTimer = 0.22f;
                    }
                }
                else if (move == f.Facing)
                {
                    f.DesiredFacing = 0;
                    f.FacingChangeTimer = 0f;
                }
                // 잡은 상태에서는 끌고 가느라 느려짐.
                // 무력이 높을수록 이동이 빨라 포위를 빠져나오기 쉬움
                float speed = f.Holding != null
                    ? 110f : 215f + MightOf(f.Officer) * 0.95f;
                if (f.Exhausted) speed *= 0.45f;
                f.Pos.x = Mathf.Clamp(f.Pos.x + move * speed * dt,
                    -540f, 540f);
            }
            if (f.Vy != 0f || f.Pos.y > -120f)
            {
                f.Pos.y += f.Vy * dt;
                f.Vy -= 1100f * dt;
                if (f.Pos.y <= -120f)
                {
                    f.Pos.y = -120f;
                    f.Vy = 0f;
                    if (f.Root != null && !f.Thrown)
                        f.Root.localRotation = Quaternion.identity;
                    if (f.Thrown)
                    {
                        // 낙하 피해 + 경직
                        f.Thrown = false;
                        f.ThrowVx = 0f;
                        f.Hp -= 16f + f.ThrowerMight * 0.25f;
                        f.Stagger = Math.Max(f.Stagger, 1.0f);
                        if (f.Root != null)
                            f.Root.localRotation = Quaternion.identity;
                        SetStatus(L.F("bs_throw_land",
                            L.Name(f.Officer)));
                    }
                }
            }
            f.Root.anchoredPosition = f.Pos;
            if (f.Weapon != null)
            {
                Vector2 wp = f.Weapon.anchoredPosition;
                wp.x = f.Facing * 48f;
                f.Weapon.anchoredPosition = wp;
            }
        }

        private void UpdateMantou(Fighter f, float dt)
        {
            float mantouX = f.PlayerSide ? -500f : 500f;
            if (!f.EatingMantou && f.Hp < f.MaxHp * 0.35f &&
                Math.Abs(f.Pos.x - mantouX) < 40f)
            {
                SetCharging(f, false);
                f.EatingMantou = true;
                SetStatus(L.Get("bs_mantou"));
            }
            if (f.EatingMantou)
            {
                f.Hp = Math.Min(f.MaxHp * 0.55f, f.Hp + f.MaxHp * 0.06f * dt);
                if (f.Hp >= f.MaxHp * 0.55f) f.EatingMantou = false;
            }
        }

        private void SpawnSubordinateArrow(bool fromPlayerSide)
        {
            // 부하 1% 등장: 병종 구성에서 궁병/연노 비율만큼 화살
            float[] comp = fromPlayerSide
                ? _setup.AttackerComp : _setup.DefenderComp;
            float ranged = 0f;
            if (comp != null && comp.Length > 2)
                ranged = comp[1] + comp[2];
            if (_rng.NextDouble() > 0.3 + ranged) return;
            Fighter arrowTarget = fromPlayerSide
                ? _enemyFighter : _playerFighter;
            if (InCover(arrowTarget)) return; // 엄폐 중에는 화살 불가
            RectTransform rt = UiFactory.CreatePanel(_field, "Arrow",
                new Color(0.95f, 0.85f, 0.5f));
            float x = fromPlayerSide ? -540f : 540f;
            Place(rt, x, -60f, 34, 5);
            _arrows.Add(new Arrow
            {
                Root = rt,
                Pos = new Vector2(x, -60f),
                Vx = fromPlayerSide ? 520f : -520f,
                FromPlayerSide = fromPlayerSide,
            });
        }

        private void UpdateArrows(float dt, Fighter p, Fighter e)
        {
            foreach (Arrow a in _arrows)
            {
                if (a.Dead) continue;
                a.Pos.x += a.Vx * dt;
                a.Root.anchoredPosition = a.Pos;
                Fighter target = a.FromPlayerSide ? e : p;
                if (target != null &&
                    Math.Abs(a.Pos.x - target.Pos.x) < 34f &&
                    Math.Abs(a.Pos.y - (target.Pos.y + 40f)) < 70f)
                {
                    a.Dead = true;
                    a.Root.gameObject.SetActive(false);
                    if (InCover(target))
                    {
                        // 엄폐물이 화살을 막음 (안전한 기모으기 장소)
                        if (target.PlayerSide)
                            SetStatus(L.Get("bs_cover_block"));
                        continue;
                    }
                    if (target.InvulnTimer > 0f) continue;
                    // 움직이며 조종 중이면 무력 비례로 튕겨낼 확률.
                    // 가만히 있으면 그대로 꽂혀 고슴도치가 됩니다.
                    bool aiTarget = !target.PlayerSide || _duelAuto;
                    double deflect = target.ChargingKi ? 0.0
                        : aiTarget || target.IdleTimer < 0.4f
                        ? 0.10 + MightOf(target.Officer) / 220.0 : 0.0;
                    if (_rng.NextDouble() < deflect)
                    {
                        RegisterComboHit(target);
                        if (target.PlayerSide)
                            SetStatus(L.Get("bs_arrow_deflect"));
                        continue;
                    }
                    float dmg = (target.IdleTimer > 1.2f ? 22f : 16f) *
                                (target.ChargingKi ? 1.5f : 1f);
                    InterruptCharge(target);
                    DealFighterDamage(target, dmg, null);
                    target.StuckArrows++;
                    target.Stamina = Math.Max(0f, target.Stamina - 6f);
                    target.Combo = 0;
                    FlashFighter(target);
                    // 꽂힌 화살 연출
                    if (target.Root != null && target.StuckArrows <= 8)
                    {
                        RectTransform stuck = UiFactory.CreatePanel(
                            target.Root, "StuckArrow",
                            new Color(0.95f, 0.85f, 0.5f));
                        stuck.GetComponent<Image>().raycastTarget = false;
                        Place(stuck,
                            (a.Vx > 0f ? -34f : 34f),
                            -10f + target.StuckArrows * 13f, 36, 4);
                        stuck.localRotation = Quaternion.Euler(0f, 0f,
                            a.Vx > 0f ? 18f : -18f);
                    }
                    if (target.StuckArrows >= 5 && target.PlayerSide)
                        SetStatus(L.Get("bs_hedgehog"));
                }
                if (Math.Abs(a.Pos.x) > 600f)
                {
                    a.Dead = true;
                    a.Root.gameObject.SetActive(false);
                }
            }
        }

        private void EndDuel()
        {
            if (_playerFighter != null)
                Destroy(_playerFighter.Root.gameObject);
            if (_enemyFighter != null)
                Destroy(_enemyFighter.Root.gameObject);
            _playerFighter = null;
            _enemyFighter = null;
            foreach (Arrow a in _arrows)
                if (a.Root != null) Destroy(a.Root.gameObject);
            _arrows.Clear();
            ClearMobs();
            ClearPickups();
            _touchCharging = false;
            _mode = Mode.Squad;
            _duelBar.gameObject.SetActive(false);
            _squadBar.gameObject.SetActive(true);
            _controlsHint.text = L.Get("bs_squad_controls");
            SetStatus(L.F("manual_duel_detail",
                _duelPlayerWon ? L.Name(_setup.Attacker)
                               : L.Name(_setup.Defender)));
        }

        // ---------- 후퇴전 ----------
        private void StartRetreat(bool playerSideRetreating)
        {
            _mode = Mode.Retreat;
            _retreatPlayerSide = playerSideRetreating;
            _squadBar.gameObject.SetActive(false);
            _duelBar.gameObject.SetActive(true);
            _controlsHint.text = L.Get("bs_retreat_controls");
            Officer retreating = playerSideRetreating
                ? _setup.Attacker : _setup.Defender;
            SetStatus(L.F("bs_retreat_start", L.Name(retreating)));
            float hp = playerSideRetreating ? _atkHp : _defHp;
            float maxHp = playerSideRetreating ? _atkMaxHp : _defMaxHp;
            // 후퇴 장수는 중앙에서 좌측 퇴각로로, 추격 장수는 뒤에서
            _playerFighter = MakeFighter(_setup.Attacker, true,
                _atkHp, _atkMaxHp, playerSideRetreating ? 120f : 320f);
            _enemyFighter = MakeFighter(_setup.Defender, false,
                _defHp, _defMaxHp, playerSideRetreating ? 320f : 120f);
            _arrowTimer = 1.2f;
            _mantouTimer = 0f;
            InitSoldierPools(true);
        }

        private void RetreatAttack()
        {
            // 방향 반대로 칼 휘두르기: 날아오는 화살 튕겨내기
            Fighter self = _retreatPlayerSide ? _playerFighter : _enemyFighter;
            if (self == null || self.ChargingKi) return;
            self.Facing = 1; // 뒤(우측)를 향해 휘두름
            self.IdleTimer = 0f;
            TryDeflectArrows(self);
            // 쫓아오는 병졸도 함께 벰
            HitMobsInArc(self, 125f + MightOf(self.Officer) * 0.55f,
                14f + MightOf(self.Officer) * 0.4f, 200f, 0f);
            // 추격 중이면 상대 장수 타격도 가능
            if (!_retreatPlayerSide && _playerFighter != null &&
                _enemyFighter != null &&
                Math.Abs(_playerFighter.Pos.x - _enemyFighter.Pos.x) < 130f)
                DealFighterDamage(_enemyFighter,
                    12f + MightOf(_setup.Attacker) * 0.3f, _playerFighter);
        }

        private void UpdateRetreat(float dt)
        {
            Fighter retreating = _retreatPlayerSide
                ? _playerFighter : _enemyFighter;
            Fighter pursuer = _retreatPlayerSide
                ? _enemyFighter : _playerFighter;
            if (retreating == null || pursuer == null) return;

            // 상대 장수 만두 후퇴 + 여유 병력 투입
            _mantouTimer += dt;
            if (!_retreatPlayerSide && retreating.Hp < retreating.MaxHp * 0.3f &&
                _mantouTimer > 6f && !retreating.EatingMantou)
            {
                retreating.EatingMantou = true;
                SetStatus(L.Get("bs_mantou"));
                foreach (Squad s in _squads)
                    if (!s.PlayerSide) s.Reserve += 30f; // 여유 병력 투입
            }
            if (retreating.EatingMantou)
            {
                retreating.Hp = Math.Min(retreating.MaxHp * 0.5f,
                    retreating.Hp + retreating.MaxHp * 0.05f * dt);
                if (retreating.Hp >= retreating.MaxHp * 0.5f)
                    retreating.EatingMantou = false;
            }

            _duelElapsed += dt;
            // 후퇴 이동 (플레이어면 직접 조작, 상대면 AI)
            int move = -1;
            bool retreatActed = !_retreatPlayerSide || _duelAuto;
            if (_retreatPlayerSide && !_duelAuto)
            {
                move = 0;
                if (Input.GetKey(KeyCode.LeftArrow) ||
                    Input.GetKey(KeyCode.A)) move = -1;
                if (Input.GetKey(KeyCode.RightArrow) ||
                    Input.GetKey(KeyCode.D)) move = 1;
                if (_touchMoveTimer > 0f)
                {
                    _touchMoveTimer -= dt;
                    move = _touchMoveDir;
                }
                if (move != 0) _touchCharging = false;
                bool upHeld = Input.GetKey(KeyCode.UpArrow) ||
                              Input.GetKey(KeyCode.W);
                // 손+발 길게=기모으기 (화살에 무방비, 엄폐에서는 안전)
                bool chargeConsumed = PollChargeInput(dt, false);
                if (chargeConsumed) { /* 기모으기/짧은 입력 처리됨 */ }
                else if (upHeld && Input.GetKeyDown(KeyCode.J))
                    PlayerUppercut();
                else if (retreating.Pos.y > -115f &&
                         Input.GetKeyDown(KeyCode.J))
                    PlayerRising();
                else if (Input.GetKeyDown(KeyCode.J)) RetreatAttack();
                else if (Input.GetKeyDown(KeyCode.K)) RetreatAttack();
                if (Input.GetKeyDown(KeyCode.Space))
                { _touchCharging = false; PlayerJump(); }
                retreatActed = move != 0 || chargeConsumed ||
                    retreating.ChargingKi ||
                    Input.GetKeyDown(KeyCode.J) ||
                    Input.GetKeyDown(KeyCode.K) ||
                    Input.GetKeyDown(KeyCode.Space);
            }
            if (!retreating.EatingMantou)
                MoveFighter(retreating, move, dt);
            else
                MoveFighter(retreating, 0, dt);
            // 추격자는 뒤에서 따라붙음
            int pursueMove = pursuer.Pos.x > retreating.Pos.x + 90f ? -1 : 0;
            if (!_retreatPlayerSide && !_duelAuto)
            {
                pursueMove = 0;
                if (Input.GetKey(KeyCode.LeftArrow) ||
                    Input.GetKey(KeyCode.A)) pursueMove = -1;
                if (Input.GetKey(KeyCode.RightArrow) ||
                    Input.GetKey(KeyCode.D)) pursueMove = 1;
                if (_touchMoveTimer > 0f)
                {
                    _touchMoveTimer -= dt;
                    pursueMove = _touchMoveDir;
                }
                if (pursueMove != 0) _touchCharging = false;
                bool upHeld2 = Input.GetKey(KeyCode.UpArrow) ||
                               Input.GetKey(KeyCode.W);
                bool chargeConsumed2 = PollChargeInput(dt, false);
                if (chargeConsumed2) { /* 기모으기 처리됨 */ }
                else if (upHeld2 && Input.GetKeyDown(KeyCode.J))
                    PlayerUppercut();
                else if (pursuer.Pos.y > -115f &&
                         Input.GetKeyDown(KeyCode.J))
                    PlayerRising();
                else if (Input.GetKeyDown(KeyCode.J)) RetreatAttack();
                if (Input.GetKeyDown(KeyCode.Space)) PlayerJump();
            }
            // AI 추격자는 기력이 낮으면 만두 드랍을 노림
            if (_retreatPlayerSide && !_duelAuto &&
                pursuer.Stamina < pursuer.MaxStamina * 0.35f)
            {
                Pickup drop = NearestPickup(pursuer, 320f);
                if (drop != null &&
                    Math.Abs(drop.Pos.x - pursuer.Pos.x) > 40f)
                    pursueMove = drop.Pos.x > pursuer.Pos.x ? 1 : -1;
            }
            MoveFighter(pursuer, pursueMove, dt);
            // 추격 병졸 다수 + 기력/방치 판정
            UpdateMobs(dt, _playerFighter, _enemyFighter);
            UpdatePickups(dt, _playerFighter, _enemyFighter);
            UpdateCharge(retreating, dt);
            UpdateCharge(pursuer, dt);
            UpdateFighterStamina(retreating, retreatActed, dt);
            UpdateFighterStamina(pursuer, true, dt);

            // 뒤에서 화살: 추격측 부하가 쏨
            _arrowTimer -= dt;
            if (_arrowTimer <= 0f)
            {
                // 가만히 있으면 화살이 더 자주 날아옴
                _arrowTimer = retreating.IdleTimer > 1.5f ? 0.8f : 1.6f;
                RectTransform rt = UiFactory.CreatePanel(_field, "Arrow",
                    new Color(0.95f, 0.85f, 0.5f));
                float x = Math.Min(570f, retreating.Pos.x + 420f);
                Place(rt, x, -60f, 34, 5);
                _arrows.Add(new Arrow
                {
                    Root = rt,
                    Pos = new Vector2(x, -60f),
                    Vx = -560f,
                    FromPlayerSide = !_retreatPlayerSide,
                });
            }
            foreach (Arrow a in _arrows)
            {
                if (a.Dead) continue;
                a.Pos.x += a.Vx * dt;
                a.Root.anchoredPosition = a.Pos;
                if (Math.Abs(a.Pos.x - retreating.Pos.x) < 34f)
                {
                    a.Dead = true;
                    a.Root.gameObject.SetActive(false);
                    // 명마 보유 시 목이 따이지 않고 퇴각이 보장됩니다
                    Officer retreatOfficer = _retreatPlayerSide
                        ? _setup.Attacker : _setup.Defender;
                    bool hasHorse = _setup.State != null &&
                        retreatOfficer != null &&
                        OfficerLife.HasHorse(_setup.State,
                            retreatOfficer.id);
                    if (InCover(retreating))
                    {
                        // 엄폐물이 추격 화살을 막음
                        SetStatus(L.Get("bs_cover_block"));
                    }
                    else if (!hasHorse)
                    {
                        retreating.Hp -=
                            (retreating.IdleTimer > 1.2f ? 26f : 20f) *
                            (retreating.ChargingKi ? 1.5f : 1f);
                        InterruptCharge(retreating);
                        retreating.StuckArrows++;
                        retreating.Stamina = Math.Max(0f,
                            retreating.Stamina - 7f);
                        retreating.Combo = 0;
                        FlashFighter(retreating);
                        if (retreating.StuckArrows >= 5 &&
                            _retreatPlayerSide)
                            SetStatus(L.Get("bs_hedgehog"));
                    }
                    else SetStatus(L.Get("bs_horse_escape"));
                }
                if (a.Pos.x < -600f)
                {
                    a.Dead = true;
                    a.Root.gameObject.SetActive(false);
                }
            }

            if (_retreatPlayerSide) _atkHp = retreating.Hp;
            else _defHp = retreating.Hp;

            if (retreating.Exhausted &&
                (retreating.StuckArrows >= 4 ||
                 CountMobsNear(retreating, 140f) >= 3))
                retreating.Hp = 0f; // 기력 고갈+포위 → 사로잡힘
            if (retreating.Hp <= 0f)
            {
                _generalDown = true;
                if (!_retreatPlayerSide) _captureBonus = true;
                _retreatEscaped = false;
                SetStatus(L.Get("bs_retreat_caught"));
                Finish(!_retreatPlayerSide, true);
                return;
            }
            if (retreating.Pos.x <= -545f)
            {
                _retreatEscaped = true;
                SetStatus(L.Get("bs_retreat_escape"));
                // 퇴각 성공: 후퇴측 패배지만 장수는 살아서 본대 복귀
                Finish(!_retreatPlayerSide, true);
            }
        }

        // ---------- 종료 ----------
        private void FinishByAuto()
        {
            // 오토 전환: 남은 전투를 자동전투 수치로 즉시 판정
            // 정예 사병은 체력 2라 남은 체력 풀만큼 전력이 더 큼
            float atkPower = (SideTroops(true) + SideElite(true)) *
                BattleResolver.OfficerFactor(_setup.Attacker) *
                (_atkHp / Math.Max(1f, _atkMaxHp));
            float defPower = (SideTroops(false) + SideElite(false)) *
                BattleResolver.OfficerFactor(_setup.Defender) *
                BattleResolver.DefenderBonus *
                (_defHp / Math.Max(1f, _defMaxHp));
            // 오토 1:100: 무력 차이가 크면 소수 병력으로도
            // 병졸 다수를 베어 전세를 뒤집을 확률 반영
            int mightGap = MightOf(_setup.Attacker) -
                           MightOf(_setup.Defender);
            if (_mode == Mode.Duel || _mode == Mode.Retreat)
            {
                double heroChance = Math.Max(0.0, Math.Min(0.45,
                    mightGap * 0.008));
                if (_rng.NextDouble() < heroChance)
                {
                    atkPower *= 1.35f;
                    _captureBonus = true;
                    if (_playerFighter != null)
                        _playerFighter.SoldiersDefeated +=
                            20 + Math.Max(0, mightGap);
                }
                double enemyHeroChance = Math.Max(0.0, Math.Min(0.45,
                    -mightGap * 0.008));
                if (_rng.NextDouble() < enemyHeroChance)
                    defPower *= 1.35f;
            }
            Finish(atkPower > defPower, false);
        }

        private void Finish(bool attackerWon, bool viaRetreat)
        {
            if (_mode == Mode.Done) return;
            _mode = Mode.Done;
            int atkRemaining = Math.Max(attackerWon ? 1 : 0,
                (int)SideTroops(true));
            int defRemaining = Math.Max(attackerWon ? 0 : 1,
                (int)SideTroops(false));
            if (attackerWon) defRemaining = 0;
            else atkRemaining = Math.Min(atkRemaining,
                _setup.AttackerTroops);
            BattleResult r = new BattleResult
            {
                AttackerWon = attackerWon,
                AttackerRemaining = atkRemaining,
                DefenderRemaining = defRemaining,
                AttackerLosses = Math.Max(0,
                    _setup.AttackerTroops - atkRemaining),
                DefenderLosses = Math.Max(0,
                    _setup.DefenderTroops - defRemaining),
                Rounds = Math.Max(1, (int)(_elapsed / 2f)),
                AttackerHpRatio = Mathf.Clamp01(
                    _atkHp / Math.Max(1f, _atkMaxHp)),
                DefenderHpRatio = Mathf.Clamp01(
                    _defHp / Math.Max(1f, _defMaxHp)),
                IsNaval = _setup.IsNaval,
                ManualBattle = !_setup.AutoBattle,
                DuelFought = _duelFought,
                DuelPlayerWon = _duelPlayerWon,
                RetreatBattle = viaRetreat,
                RetreatEscaped = _retreatEscaped,
                GeneralCapturedOrKilled = _generalDown,
                ManualSoldiersDefeated = _playerFighter != null
                    ? _playerFighter.SoldiersDefeated : 0,
                ManualMaxCombo = _playerFighter != null
                    ? _playerFighter.MaxCombo : 0,
                ManualCaptureBonus = _captureBonus,
                AttackerPrivateInFormation =
                    OfficerLife.PrivateTroopsInFormation(
                        _setup.AttackerPrivateTroops,
                        _setup.AttackerTroops),
                DefenderPrivateInFormation =
                    OfficerLife.PrivateTroopsInFormation(
                        _setup.DefenderPrivateTroops,
                        _setup.DefenderTroops),
                AttackerPrivateRemaining = Math.Max(0, Math.Min(
                    atkRemaining, (int)Math.Round(SideElite(true)))),
                DefenderPrivateRemaining = attackerWon ? 0
                    : Math.Max(0, Math.Min(defRemaining,
                        (int)Math.Round(SideElite(false)))),
                PrivateRemainingKnown = true,
                AttackerFormationSpeed = BattleResolver.FormationSpeedFactor(_setup.Attacker),
                DefenderFormationSpeed = BattleResolver.FormationSpeedFactor(_setup.Defender),
                AttackerFormationRounds = Math.Max(1, (int)Math.Ceiling(3f / BattleResolver.FormationSpeedFactor(_setup.Attacker))),
                DefenderFormationRounds = Math.Max(1, (int)Math.Ceiling(3f / BattleResolver.FormationSpeedFactor(_setup.Defender))),
            };
            Action<BattleResult> cb = _setup.OnComplete;
            Destroy(gameObject);
            if (cb != null) cb(r);
        }
    }
}
