using System;
using System.Collections.Generic;
using ThreeDragons.Data;
using UnityEngine;

namespace ThreeDragons.Core
{
    public class FactionState
    {
        public ScenarioFaction Def;
        internal GameState Ledger;
        int startingGold;
        public int Gold
        {
            get => Ledger==null ? startingGold : CityAccounts.Capital(Ledger,Id)?.StoredGold??0;
            set {
                if(Ledger==null)startingGold=value;
                else {
                    var capital=CityAccounts.Capital(Ledger,Id);
                    if(capital!=null)capital.StoredGold=value;
                }
            }
        }
        public bool IsPlayer;
        public bool Alive = true;
        public string RulerOfficerId; // 군주 사망 시 후계자로 교체됩니다
        // 유지보수 자동화 구독 항목 (플레이어가 켜고 끔, AI는 항상 켬)
        public bool AutoScout = true;
        public bool AutoSecurity = true;
        public bool AutoWater = true;
        public bool AutoTraining = true;
        public bool AutoCultivation = true; // 자동개간: 켜면 미니게임 없이 개간수치 유지/상승
        public bool AutoSearch = true; // 자동탐색: 켜면 수치로 재야 장수 목격/발견 확률 유지
        public bool AutoSpy = true; // 자동 첩자: 성과 제한(기본 정보만), 수동 핀볼이 상위 정보
        public bool AutoCommerce = true; // 자동상업: 상한은 담당 지력 비례, 수동 룰렛이 상위 성과
        // 병종 투자 비율 (목표)과 유지비 부족 시 다운그레이드된 실제 구성
        public string UnitPreset = "balanced";
        public float[] UnitRatios;
        public float[] EffectiveUnitRatios;
        public bool CavalryDiscount; // 서량/북방 수도: 기병 유지비 30% 할인
        // 전투용 배 투자 비율 (목표)과 유지비 부족 시 줄어든 실제 비율
        public float WarshipRatio = 0.3f;
        public float EffectiveWarshipRatio = 0.3f;
        public bool NavalDiscount; // 강동/수군 세력: 배 유지비 40% 할인
        // 군사(1명)/모사(최대 3명) 등록: 지력이 높을수록 자동 운영과
        // 외교 상황 관리가 편해집니다 (DiplomacyAdvisor 참고)
        public string StrategistOfficerId = "";
        public List<string> AdvisorOfficerIds = new List<string>();
        // 칭왕/칭제: 0=제후, 1=왕, 2=황제
        public int TitleRank;
        public int PeakCities;
        // 전구옥새 보유 / 선양(황위 양위) 명분
        public bool HasImperialSeal;
        public bool AbdicationGranted;
        // 외교 신뢰도: 동맹 배신 등으로 하락(음수), 외교 성공률에 반영
        public int DiplomaticTrust;
        // 처형 악명 0~100: 포로 처형으로 쌓입니다. 증가폭은
        // 체감하고(이미 악명이 높으면 추가 충격이 작음) 불이익은
        // 소프트 캡(EffectiveExecutionInfamyOf)이 있어 상한이
        // 있으며, 비례 감쇠와 석방·몸값·포로 등용·외교 같은
        // 관용·화해 행위로 옅어져 균형점을 찾습니다. 무조건
        // 석방만 하게 만들 만큼 크지도, 칭왕 이상 확장 세력의
        // 신뢰도를 디플레이션으로만 끌고 가지도 않습니다.
        public int ExecutionInfamy;
        // 외교 쌀 조건 등으로 늘고 주는 비축 쌀 증감 (추정치에 가산)
        public int RiceDelta;
        public string Id { get { return Def.id; } }
    }

    public class CityState
    {
        public string AccountOwner;
        public int StoredGold, StoredRice;
        public int ReserveMonths = 6;
        public int GrainTrade, GrainGold, GrainTax, GrainShortage, GrainAid;
        public int MonthlyRations => (Troops + 59) / 60;
        public City Def;
        public string OwnerFactionId;
        public int Troops;
        public int Development; // 0~100, 수입과 병력 상한에 영향
        public int Morale = 65; // 민심 0~100, 수입에 영향 (65에서 약 0.95배)
        public int LastCommandTurn = -1; // 마지막 도시 명령 턴(표시용)
        // 명령 종류별 마지막 실행 턴 (CityCommand 순서, 종류당 턴 1회).
        // 한 장수는 한 턴에 주요 명령 1개만 맡으므로, 도시에서는
        // 서로 다른 장수가 서로 다른 종류의 명령을 나눠 수행합니다.
        public int[] CommandDoneTurns =
            { -1, -1, -1, -1, -1, -1, -1 };
        // 플레이어가 직접 지정한 명령별 담당 장수 id (비면 자동 최적 배치)
        public string[] CommandOfficerIds =
            { "", "", "", "", "", "", "" };
        public int Security = 50; // 치안 0~100 (자동 상한 담당 능력 비례, 수동 90)
        public float Training = 50f; // 훈련 35~95 (자동 상한 담당 통솔 비례 최대90, 수동 95)
        public int WaterDamage; // 재해 피해도 0~100 (수입 감소, 치수로 복구)
        public int Cultivation = 55; // 개간수치 0~100 (쌀수입 반영, 자동 상한 담당 정치 비례/수동 95)
        public int Commerce = 50; // 상업수치 0~100 (수입 반영, 자동 상한 담당 지력 비례/수동 룰렛 95)
        // 플레이어 지정 자동 담당관 id (비어 있으면 항목별 최고 장수 자동 선정)
        public string AutoOfficerId = "";
        // 이번 달 구독 결제 여부 (월말 정산에서 결정)
        public bool AutoScoutPaid;
        public bool AutoSecurityPaid;
        public bool AutoWaterPaid;
        public bool AutoTrainingPaid;
        public bool AutoCultivationPaid;
        public bool AutoSearchPaid;
        public bool AutoSpyPaid;
        public bool AutoCommercePaid;
        public string Id { get { return Def.id; } }
        public int TroopCap { get { return Def.importance * 3000 + Development * 30; } }
        public int MonthlyIncome { get { return Def.importance * 80 + Development; } }
        // 민심 보정 수입: 민심 70에서 1.0배, 100에서 약 1.27배, 30에서 약 0.64배
        // 개간수치(쌀수입): 50에서 1.0배, 65에서 1.03배,
        // 수동 미니게임 상한 95에서 1.09배, 방치해 20까지 떨어지면 0.94배
        // 상업수치: 50에서 1.0배, 65에서 약 1.045배,
        // 수동 룰렛 상한 95에서 약 1.135배, 도박 실패로 20까지
        // 떨어지면 0.91배 (개간보다 변동성이 큰 확실한 도박)
        // 재해 피해도만큼 수입 감소 (피해 100이면 절반)
        public int EffectiveIncome
        {
            get
            {
                int income = MonthlyIncome * (40 + Morale) / 110;
                income = income * (900 + Math.Max(0, Math.Min(100, Cultivation)) * 2) / 1000;
                income = income * (850 + Math.Max(0, Math.Min(100, Commerce)) * 3) / 1000;
                return income - income * WaterDamage / 200;
            }
        }
        // 병력 유지비: 병력 1,000당 월 25자금 (자금 무한 누적 방지, tools/simulate.py와 동일 수치)
        public int MonthlyUpkeep { get { return Troops * 25 / 1000 * CityAccounts.GoldScale; } }
    }

    /// <summary>
    /// 첩자 미션으로 얻은 정보 보고서. 단계: 1 도시 정보 /
    /// 2 장수 위치 / 3 동맹 정보 / 4 금·쌀 총량. 획득 시점
    /// 스냅샷이며 ExpireTurn까지만 유효합니다.
    /// </summary>
    public class IntelReport
    {
        public string OwnerFactionId;
        public string TargetFactionId;
        public int Level;
        public int CapturedTurn;
        public bool DistrictOnly;
        public int ExpireTurn;
        public string CityId;
        public int CityTroopsApprox;
        public int CitySecurity;
        public int CityTraining;
        public int CityWaterDamage;
        public string OfficerLocations = ""; // "장수id@도시id;..."
        public string AllianceIds = "";      // 쉼표 구분 세력 id
        public int Gold;
        public int Rice;
    }

    /// <summary>
    /// 한 판의 게임 상태. 시나리오 데이터로 초기화하고,
    /// 턴 진행/이동/공격은 TurnEngine과 이 클래스의 메서드로 처리합니다.
    /// Unity 오브젝트에 의존하지 않아 규칙만 따로 테스트할 수 있습니다.
    /// </summary>
    public partial class GameState
    {
        public GameData Data;
        public Scenario Scenario;
        public int Year;
        public int Month;
        public string PlayerFactionId;
        // 플레이어 장수 id (장수제 시작). 비어 있으면 군주 모드입니다.
        // 장수제에서도 세력 운영은 기존과 같고, 플레이어 장수가 있는
        // 도시에서는 그 장수가 명령·미니게임 실행자로 우선됩니다.
        public string PlayerOfficerId = "";

        public Dictionary<string, FactionState> Factions =
            new Dictionary<string, FactionState>();
        public Dictionary<string, CityState> Cities =
            new Dictionary<string, CityState>();
        // 장수 id -> 소속 세력 id / 배치 도시 id
        public Dictionary<string, string> OfficerFaction =
            new Dictionary<string, string>();
        public Dictionary<string, string> OfficerCity =
            new Dictionary<string, string>();
        public List<string> Log = new List<string>();
        public int TurnCount;
        public bool GameOver;
        public bool PlayerWon;
        public string ResultText = "";
        // 외교: "세력A|세력B"(사전순) -> 우호도 -100~100, 동맹 쌍 집합
        public Dictionary<string, int> Relations = new Dictionary<string, int>();
        public HashSet<string> Alliances = new HashSet<string>();
        // 혼인동맹 쌍 (동맹의 하위: 파기/배신 반발이 더 큼)
        public HashSet<string> MarriageAlliances =
            new HashSet<string>();
        // 동맹 기간: pair -> 체결 턴 / 만료 턴. 기간을 지키면
        // 신뢰도가 오르고, 만료 전 파기하면 남은 기간만큼 더
        // 크게 떨어집니다.
        public Dictionary<string, int> AllianceStartTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> AllianceUntilTurn =
            new Dictionary<string, int>();
        public const int AllianceMonths = 24;
        public const int MarriageAllianceMonths = 36;
        // 동맹 파기 기록 pair -> "파기자세력|턴" (파기 후 공격 배신 판정)
        public Dictionary<string, string> BrokenAllianceRecord =
            new Dictionary<string, string>();
        // 외교 상황: 전쟁/불가침 만료 턴, 선물 호의 누적, 제안 쿨다운
        public Dictionary<string, int> WarUntilTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> NonAggressionUntilTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> DiplomaticGoodwill =
            new Dictionary<string, int>();
        public Dictionary<string, int> LastDiplomacyTurn =
            new Dictionary<string, int>();
        // 장수 충성도 0~100, 마지막 활동 턴(장기 방치 판정), 사망 장수
        public Dictionary<string, int> OfficerLoyalty = new Dictionary<string, int>();
        public Dictionary<string, int> OfficerLastActiveTurn =
            new Dictionary<string, int>();
        // 세력 합류 턴 / 포로 회유로 합류한 턴. 소국 군주가
        // 회유 장수에게 포상을 자주 해 유지하는 AI 판단에 씁니다.
        public Dictionary<string, int> OfficerJoinedTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerPrisonerRecruitTurn =
            new Dictionary<string, int>();
        public HashSet<string> DeadOfficers = new HashSet<string>();
        // 포로: 장수 id -> 잡은 세력 id / 원래 세력 id
        public Dictionary<string, string> PrisonerOf = new Dictionary<string, string>();
        public Dictionary<string, string> PrisonerOrigin =
            new Dictionary<string, string>();
        // 플레이어가 처우를 정해야 하는 포로 목록
        public List<string> PendingPrisoners = new List<string>();
        // 감옥: 수감 도시 / 수감 시작 턴 / 형기 만료 턴(-1=무기한
        // 구속, 등용·해방·몸값·처형으로만 해제) / 마지막 등용
        // 요청 턴(같은 포로는 월 1회). 구속을 고르면 이 공간에
        // 남아 있고, 플레이어/도시 무장이 찾아가 등용을 청합니다.
        public Dictionary<string, string> PrisonerCity =
            new Dictionary<string, string>();
        public Dictionary<string, int> PrisonerSinceTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> PrisonerReleaseTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> PrisonerLastRecruitTurn =
            new Dictionary<string, int>();
        // 사망/후계/이반 등 플레이어에게 알릴 사건 (UI가 소비)
        public List<string> Alerts = new List<string>();
        /// <summary>직전 공성전 상세(사다리/성벽 사격 희생) — 결과 패널 표시용.</summary>
        public string LastSiegeDetail;
        // 역사 이벤트: 이미 발생한 이벤트 id, 팝업 선택 대기 중인 이벤트 id
        // 장수 기력 0~100 / 병 0 건강·1 가벼운 병·2 심한 병 /
        // 영구 능력치 하락 누적 / 마지막 명령·전투 턴
        public Dictionary<string, int> OfficerStamina =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerIllness =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerStatPenalty =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerLastCommandTurn =
            new Dictionary<string, int>();
        // 장수 개인돈 / 공적(누적 성과). 개인돈은 월급·포상·수확 보너스
        // 등으로 쌓이고 미니게임 추가 배치/강화와 시장 명품 구입에 씁니다.
        // 공적 구간마다 진급(계급 상승)해 명령 능력 보너스와 월급이 오릅니다.
        public Dictionary<string, int> OfficerPersonalGold =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerMerit =
            new Dictionary<string, int>();
        // 공적은 그 군주/세력에 대한 공적입니다. 어느 세력에서
        // 쌓은 공적인지 기록해, 타국에 임관하면 초기화하고 같은
        // 세력으로 복귀(석방·함락 도시 수감자 해방 등)하면
        // 그대로 유지합니다.
        public Dictionary<string, string> OfficerMeritFaction =
            new Dictionary<string, string>();
        // 명품 보유 / 장수 간 친밀도 / 실제 방문 상태 / 능력치 경험치·성장
        public readonly Dictionary<string,List<string>> MarketSales = new Dictionary<string,List<string>>();
        public readonly List<string> MarketHubs = new List<string>();
        public Dictionary<string, HashSet<string>> OfficerItems =
            new Dictionary<string, HashSet<string>>();
        public Dictionary<string, int> OfficerAffinity =
            new Dictionary<string, int>();
        // 개인돈 사용처: 장수 사병(전투·치안 보탬, 개인돈 유지비)과
        // 단체 술 대접/연회 쿨다운(호감작 반복 방지).
        public Dictionary<string, int> OfficerPrivateTroops =
            new Dictionary<string, int>();
        // 소장 책 권수: 문관이 녹봉으로 사 모읍니다. 고유능력치가
        // 아니라 직접 미니게임에서만 실효 능력치 보너스로 작용하고
        // 자동 처리에는 아무 효과가 없습니다.
        public Dictionary<string,int> LastReading = new Dictionary<string,int>();
        public Dictionary<string, Dictionary<int,int>> BookPrices = new Dictionary<string, Dictionary<int,int>>();
        public Dictionary<string, int> OfficerBooks =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerLastGroupDrinkTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerLastBanquetTurn =
            new Dictionary<string, int>();
        public List<OfficerVisit> OfficerVisits = new List<OfficerVisit>();
        public Dictionary<string, int> OfficerExp =
            new Dictionary<string, int>(); // "장수id|능력" -> 경험치
        public Dictionary<string, int> OfficerStatGrowth =
            new Dictionary<string, int>(); // "장수id|능력" -> 성장 보너스
        // 첩자 정보 보고서 (획득 시점 스냅샷, 일정 기간 유효)
        public List<SpyTrip> SpyTrips = new List<SpyTrip>();
        public List<DistrictIntel> DistrictReports = new List<DistrictIntel>();
        public List<IntelReport> IntelReports = new List<IntelReport>();
        // 군사 부재 판정: 전투 출정 등으로 직무 불가한 마지막 턴과 사유 키.
        // 병/포로/사망은 각 상태로 직접 판정합니다 (DiplomacyAdvisor).
        public Dictionary<string, int> OfficerAwayUntilTurn =
            new Dictionary<string, int>();
        public Dictionary<string, string> OfficerAwayReason =
            new Dictionary<string, string>();
        // 방출 원한: 장수 id -> 원한 대상 세력 id / 원한 강도.
        // 의탁한 세력에서의 충성도와 원래 세력 재등용 확률에 반영됩니다.
        public Dictionary<string, string> OfficerGrudgeFaction =
            new Dictionary<string, string>();
        public Dictionary<string, int> OfficerGrudge =
            new Dictionary<string, int>();
        // 장수 쌍 원한/악연: "원한 품은 장수>대상 장수" -> 0~100.
        // 내기에서 가족 담보를 차례로 빼앗길수록 깊어지고,
        // 60 이상이면 악연이라 같은 도시에서 마주치면 일기토가
        // 벌어질 수 있습니다. 가족은 비성적 관계 수치로만 표현합니다.
        public Dictionary<string, int> PairGrudge =
            new Dictionary<string, int>();
        public Dictionary<string, int> PairGrudgeLastEncounterTurn =
            new Dictionary<string, int>();
        // FA 시장: 방출되어 영입 대기 중인 장수 id -> 방출 턴.
        // 다른 세력이 등용 화면(FA 시장)에서 영입할 수 있습니다.
        public Dictionary<string, int> OfficerFreeAgentSinceTurn =
            new Dictionary<string, int>();
        public HashSet<string> FiredEvents = new HashSet<string>();
        public List<string> PendingEventIds = new List<string>();
        // 이동 중 이벤트 선택 대기열 / 상인 호의 / 화타 수명 보너스
        public List<PendingTravelEvent> PendingTravelEvents =
            new List<PendingTravelEvent>();
        public Dictionary<string, int> MerchantGoodwill =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerLifeBonusYears =
            new Dictionary<string, int>();
        // 주점 도박 빚 / 누적 도박 횟수(중독 단계 표시)
        public readonly Dictionary<string, int> TroopMealRemainders = new Dictionary<string, int>();
        public readonly Dictionary<string, TavernAccount> Taverns =
            new Dictionary<string, TavernAccount>();
        public Dictionary<string, int> OfficerGamblingDebt =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerGamblingPlays =
            new Dictionary<string, int>();
        // 취기: 장수 id -> 단계(0~3) + 마신 턴*10. 턴이 지나면
        // 단계가 1씩 줄며, 취했을 때만 도박 대결/담보까지 갑니다.
        public Dictionary<string, int> OfficerDrunk =
            new Dictionary<string, int>();
        // 함께 술 마신 장수 쌍 -> 마지막 호감도 반영 턴.
        // 무장은 누가 사든 함께 마시면 호감도 +10이지만
        // 같은 쌍은 한 달에 한 번만 반영해 반복 구매 남용을 막습니다.
        public Dictionary<string, int> PairDrinkAffinityLastTurn =
            new Dictionary<string, int>();
        // 장수 신뢰도 0~100 / 배신 횟수 / 마지막 배신 턴.
        // 배신(이반·동맹/불가침 파기·포로 귀순·담보 강탈 등)을
        // 반복하면 떨어지고, 약속 이행과 시간이 지나면 회복됩니다.
        // 여포처럼 역사적 배신자는 초기값이 낮습니다.
        public Dictionary<string, int> OfficerTrust =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerBetrayals =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerLastBetrayalTurn =
            new Dictionary<string, int>();
        // 적국 첩자 조우 대기열 / 가족 담보 이행 상태.
        // 가족은 인질/의탁/가문 관계 수치로만 표현합니다.
        public List<PendingSpyEncounter> PendingSpyEncounters =
            new List<PendingSpyEncounter>();
        public Dictionary<string, string> OfficerFamilyHeldBy =
            new Dictionary<string, string>(); // 장수 id -> 보유 세력 id
        public Dictionary<string, string> OfficerFamilyHostageKind =
            new Dictionary<string, string>(); // daughter/wife/daughter_wife
        public Dictionary<string, int> OfficerFamilyHostageSinceTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> OfficerFamilyBond =
            new Dictionary<string, int>(); // 가문 관계 수치 -100~100
        // 혼인관계: 가족 담보 이행 후 부인/성인 딸을 정실/측실로
        // 맞이한 기록. 가문·관계·자식 수치로만 표현합니다.
        public List<SpouseRecord> OfficerSpouses =
            new List<SpouseRecord>();
        // 하녀(가사 담당) 기록: 마당/부엌 담당 상태로만 표현합니다.
        public List<HouseholdServantRecord> OfficerServants =
            new List<HouseholdServantRecord>();
        // 포로/세력 멸망 시 가문 혼인관계 선택 대기열 /
        // 세력을 마지막으로 점령한 세력(멸망 시 귀속 판정용)
        public List<PendingCaptureMarriage> PendingCaptureMarriages =
            new List<PendingCaptureMarriage>();
        // 플레이어 점령 직후 약탈 여부 선택 대기열: "도시id|지휘관id".
        // AI는 신뢰도 확률로 즉시 정하고, 플레이어는 직접 고릅니다.
        public List<string> PendingPlunderDecisions =
            new List<string>();
        // 이번 달 이미 약탈한 조세 행렬 id (도시|세력|턴)
        public HashSet<string> RaidedTaxCaravans =
            new HashSet<string>();
        // 과부 혼인관계 선택 대기열: 배우자 있는 장수가 사망하면
        // 같은 세력 군주가 처우를 정합니다.
        public List<PendingWidowMarriage> PendingWidowMarriages =
            new List<PendingWidowMarriage>();
        public Dictionary<string, string> LastConquerorOf =
            new Dictionary<string, string>();
        // 유명 여성 혼인 특별 연출: 이미 발생한 여성 키 집합과
        // 팝업 대기열(여성당 한 번만).
        public HashSet<string> ShownMarriageScenes =
            new HashSet<string>();
        public List<PendingMarriageScene> PendingMarriageScenes =
            new List<PendingMarriageScene>();
        // 친밀도 혼인 제안 쿨다운: "청혼 장수id|아버지 장수id" ->
        // 다시 제안할 수 있는 턴. 실패 시 친밀도 하락과 함께 적용.
        public Dictionary<string, int> MarriageProposalCooldownUntil =
            new Dictionary<string, int>();
        // 인척 관계: 하녀 혼인 제안 성립 시 제안 장수-상대 장수 사이에
        // 생기는 혈연/인척 관계. 친밀도·충성도·이반 수치에 반영.
        public List<InLawRelationRecord> OfficerInLawRelations =
            new List<InLawRelationRecord>();
        // 자식 기록: 항목별 부모 유전으로 확정된 예상 능력치와
        // 드문 재능(부모 둘보다 나은 한 항목)을 보관합니다.
        public List<ChildRecord> OfficerChildren =
            new List<ChildRecord>();
        // 개인 자택 상호작용: "주인장수id|구성원키" -> 호감도 0~100,
        // 마지막 호감 상호작용 턴(구성원당 턴 1회), 담당 일 코드.
        // 구버전 저장은 빈 값에서 기본 호감도/기본 담당으로 시작합니다.
        public Dictionary<string, int> ResidenceAffinity =
            new Dictionary<string, int>();
        public Dictionary<string, int> ResidenceLastInteractionTurn =
            new Dictionary<string, int>();
        public Dictionary<string, int> ResidenceDuty =
            new Dictionary<string, int>();

        // 자문 예측용 사전 판정 결과: 키(상황|턴|대상) -> 실제 결과.
        // 조언자가 예측을 말할 때 실제 결과를 먼저 굴려 두고,
        // 명령 실행 시 그 결과를 소비합니다. 예측 정확도는 조언자
        // 지력 비례(지력 100이면 항상 정확)이며 AdvisorCounsel 참고.
        private readonly Dictionary<string, bool> _preRolledOutcomes =
            new Dictionary<string, bool>();

        /// <summary>실제 결과를 사전 판정해 보관하고 반환합니다.
        /// 같은 키는 한 번만 굴립니다.</summary>
        public bool PreRollOutcome(string key, int chancePercent,
            System.Random rng)
        {
            bool existing;
            if (_preRolledOutcomes.TryGetValue(key, out existing))
                return existing;
            if (rng == null) rng = new System.Random();
            bool result = rng.Next(100) <
                Math.Max(0, Math.Min(100, chancePercent));
            _preRolledOutcomes[key] = result;
            return result;
        }

        /// <summary>사전 판정 결과가 있으면 소비하고, 없으면 지금 굴립니다.</summary>
        public bool ConsumeOutcome(string key, int chancePercent,
            System.Random rng)
        {
            bool existing;
            if (_preRolledOutcomes.TryGetValue(key, out existing))
            {
                _preRolledOutcomes.Remove(key);
                return existing;
            }
            if (rng == null) rng = new System.Random();
            return rng.Next(100) <
                Math.Max(0, Math.Min(100, chancePercent));
        }

        /// <summary>사전 판정 폐기 (조건이 바뀌어 예측이 무효일 때).</summary>
        public void DiscardPreRolled(string key)
        {
            _preRolledOutcomes.Remove(key);
        }

        public static string SearchOutcomeKey(int turn, string cityId)
        { return "search|" + turn + "|" + cityId; }
        public static string RecruitOutcomeKey(int turn, string officerId)
        { return "recruit|" + turn + "|" + officerId; }
        public static string PrisonerOutcomeKey(int turn, string officerId)
        { return "prisoner|" + turn + "|" + officerId; }
        public static string DiplomacyOutcomeKey(int turn, string fromId,
            string toId, DiplomacyKind kind)
        { return "diplomacy|" + turn + "|" + fromId + "|" + toId +
                 "|" + (int)kind; }
        public static string SpyOutcomeKey(int turn, string targetFactionId)
        { return "spy|" + turn + "|" + targetFactionId; }
        public static string PlotOutcomeKey(int turn, string holderId,
            string spouseKey)
        { return "plot|" + turn + "|" + holderId + "|" + spouseKey; }

        /// <summary>탐색 명령 인재 발견 확률(%). 실행 판정과 동일식.</summary>
        public int SearchDiscoveryChance(string factionId, string cityId)
        {
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Search);
            int stat = CommandStat(executor, CityCommand.Search) -
                (executor != null
                    ? EconomyUnits.StatPenaltyOf(this, executor.id) : 0) +
                (executor != null ? RankTierOf(executor.id) : 0);
            SkillEffects eff = SkillEffectsOf(executor);
            if (FreeOfficers().Count == 0) return 0;
            return Math.Max(0, Math.Min(100, 30 + stat / 3 +
                (eff != null ? eff.search_bonus : 0)));
        }

        /// <summary>첩자 발각 확률(%). 실행 판정과 동일식.</summary>
        public static int SpyDetectChance(int executorIntel, int betTier,
            int level)
        {
            int detectChance = betTier >= 2 ? 45
                : betTier == 1 ? 14 : 4;
            detectChance -= executorIntel / 4;
            if (level >= 3) detectChance += 6;
            return Math.Max(2, Math.Min(70, detectChance));
        }

        /// <summary>첩자 잠입 자동(패스) 전체 위험율 0~1.
        /// 기본 위험율 = (100-지력)% (지력 90→10%, 0→100%,
        /// 100→0%). 무력은 발각 자체를 줄이지 않고, 발각된 뒤
        /// 포로로 잡힐지 도망칠지를 정합니다(아래 Capture01).
        /// 도시 치안·수도 여부는 위험
        /// 지수(cityFactor)로 보정합니다: 수도+치안85에서
        /// 지수가 약 1.0이라 지력 90이면 위험 약 10%이고,
        /// 치안이 낮은 소도시는 지수가 작아 위험이 줄지만
        /// 지력 0이면 어느 도시든 100% 위험합니다.
        /// 자동은 상한 없이 농지→상가→관청 순차 시도하며,
        /// 위험이 실현되면 완료한 정보만 들고 도망을 시도하며,
        /// 무력이 낮으면 포로로 잡힐 수 있습니다.
        /// 전부 성공+탈출이면 정보 4단계.</summary>
        public static double AutoInfiltrationDanger01(
            int intel, int might, int security, bool capital)
        {
            // might는 발각 위험이 아니라 탈출/포로 판정용입니다.
            double baseDanger = (100.0 - Math.Max(0,
                Math.Min(100, intel))) / 100.0;
            if (baseDanger <= 0) return 0;
            if (baseDanger >= 1) return 1;
            double cityFactor = 0.55
                + Math.Max(0, Math.Min(100, security)) / 100.0 * 0.35
                + (capital ? 0.15 : 0);
            return 1.0 - Math.Pow(1.0 - baseDanger, cityFactor);
        }

        /// <summary>자동 잠입에서 발각됐을 때 포로로 잡힐
        /// 조건부 확률 0~1. 무력의 역할은 임무 성공이 아니라
        /// 실패했을 때 잡히지 않고 도망치는 것입니다:
        /// 무력 100이면 0%(거의 잡히지 않음), 무력 0이면
        /// 소도시 약 82%·수도 고치안 약 95%로 높습니다.
        /// 무력 50은 약 32~39%, 70은 약 16~20%,
        /// 90은 약 4%, 95는 약 2%입니다. 치안이 높고
        /// 수도일수록 도망이 조금 더 어렵습니다.</summary>
        public static double AutoInfiltrationCapture01(
            int might, int security, bool capital,
            bool hasFamousHorse = false)
        {
            // 명마 소지: 무조건 안 잡히고 도망 보장.
            if (hasFamousHorse) return 0;
            double m = Math.Max(0, Math.Min(100, might));
            if (m >= 100) return 0;
            double baseCapture = 0.90 *
                Math.Pow((100.0 - m) / 100.0, 1.35);
            double cityMul = 0.85
                + Math.Max(0, Math.Min(100, security)) / 500.0
                + (capital ? 0.08 : 0);
            return Math.Max(0, Math.Min(0.95,
                baseCapture * cityMul));
        }

        /// <summary>발각 후 포로 판정. true면 포로,
        /// false면 완료한 정보만 들고 도망 성공입니다.</summary>
        public static bool RollAutoInfiltrationCapture(
            int might, int security, bool capital,
            System.Random rng, bool hasFamousHorse = false)
        {
            if (hasFamousHorse) return false;
            if (rng == null) rng = new System.Random();
            return rng.NextDouble() <
                AutoInfiltrationCapture01(might, security, capital);
        }

        /// <summary>건물별 조건부 위험율. 전체 위험을
        /// 농지 18%·상가 32%·관청/궁전 50% 비중으로 나눠
        /// 난이도가 농지&lt;상가&lt;관청 순으로 오르고, 세 건물
        /// 전부 무사할 확률이 1-전체위험과 정확히 같습니다.
        /// buildingIndex: 0 농지, 1 상가, 2 관청/궁전.</summary>
        public static double AutoInfiltrationBuildingDanger01(
            double totalDanger, int buildingIndex)
        {
            if (totalDanger <= 0) return 0;
            if (totalDanger >= 1) return 1;
            double weight = buildingIndex <= 0 ? 0.18
                : buildingIndex == 1 ? 0.32 : 0.50;
            return 1.0 - Math.Pow(1.0 - totalDanger, weight);
        }

        /// <summary>자동 잠입 사전 판정: 농지→상가→관청
        /// 순차로 건물별 위험을 굴려 완료 건물 수(0~3)를
        /// 돌려줍니다. 3이면 전부 성공해 탈출 시 4단계,
        /// 그 아래면 다음 건물에서 발각돼 완료분만 들고
        /// 도망을 시도하는 것으로 연출합니다(포로 여부는
        /// RollAutoInfiltrationCapture로 따로 판정).</summary>
        public static int RollAutoInfiltrationBuildings(
            int intel, int might, int security, bool capital,
            System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            double total = AutoInfiltrationDanger01(
                intel, might, security, capital);
            for (int i = 0; i < 3; i++)
            {
                double p = AutoInfiltrationBuildingDanger01(
                    total, i);
                if (rng.NextDouble() < p) return i;
            }
            return 3;
        }

        public FactionState PlayerFaction
        {
            get
            {
                FactionState f;
                return !string.IsNullOrEmpty(PlayerFactionId) &&
                       Factions.TryGetValue(PlayerFactionId, out f) ? f : null;
            }
        }

        /// <summary>장수제 시작 여부 (플레이어 장수가 지정됐으면 true).</summary>
        public bool IsOfficerMode
        {
            get { return !string.IsNullOrEmpty(PlayerOfficerId); }
        }

        /// <summary>플레이어 장수 (군주 모드이거나 없으면 null).</summary>
        public Officer PlayerOfficer
        {
            get
            {
                Officer o;
                return Data != null && IsOfficerMode &&
                       Data.OfficerById.TryGetValue(PlayerOfficerId, out o)
                    ? o : null;
            }
        }

        public bool IsPlayerOfficer(string officerId)
        {
            return IsOfficerMode && officerId == PlayerOfficerId;
        }

        /// <summary>
        /// 플레이어 장수를 지정합니다. 플레이어 세력 소속이고 살아
        /// 있으며 포로가 아닌 장수만 가능합니다. 충성도는 군주처럼
        /// 100으로 고정되어 이반하지 않습니다.
        /// </summary>
        public bool SetPlayerOfficer(string officerId)
        {
            string factionId;
            Officer officer;
            if (string.IsNullOrEmpty(officerId) || Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out officer) ||
                !OfficerFaction.TryGetValue(officerId, out factionId) ||
                factionId != PlayerFactionId ||
                DeadOfficers.Contains(officerId) ||
                PrisonerOf.ContainsKey(officerId))
                return false;
            PlayerOfficerId = officerId;
            OfficerLoyalty[officerId] = 100;
            OfficerLastActiveTurn[officerId] = TurnCount;
            AddLog(L.F("log_player_officer_start", L.Name(officer),
                FactionName(PlayerFactionId)));
            return true;
        }

        public static GameState Create(GameData data, Scenario scenario,
            string playerFactionId)
        {
            return Create(data, scenario, playerFactionId, "");
        }

        /// <summary>
        /// 새 게임 상태 생성. playerOfficerId를 주면 장수제 시작으로,
        /// 그 장수가 플레이어 세력 소속일 때만 적용됩니다(아니면
        /// 군주 모드로 시작). 비어 있으면 기존 군주 모드입니다.
        /// </summary>
        public static GameState Create(GameData data, Scenario scenario,
            string playerFactionId, string playerOfficerId)
        {
            if (data == null) data = new GameData();
            if (scenario == null) scenario = new Scenario();
            // 이전 게임에서 성장한 동적 신무장은 새 게임에 섞이지
            // 않게 제거합니다(불러오기에서는 저장 기록으로 재등록).
            MarriageSystem.ClearDynamicChildOfficers(data);
            GameState s = new GameState
            {
                Data = data,
                Scenario = scenario,
                Year = scenario.year,
                Month = scenario.start_month > 0 ? scenario.start_month : 1,
                PlayerFactionId = playerFactionId,
            };

            if (scenario.factions != null)
            foreach (ScenarioFaction def in scenario.factions)
            {
                if (def == null || string.IsNullOrEmpty(def.id)) continue;
                s.Factions[def.id] = new FactionState
                {
                    Def = def,
                    Gold = 1000 * CityAccounts.GoldScale,
                    IsPlayer = def.id == playerFactionId,
                    RulerOfficerId = def.ruler_officer_id,
                };
            }

            Dictionary<string, string> ownerByCity = new Dictionary<string, string>();
            if (scenario.city_owners != null)
                foreach (ScenarioCityOwner o in scenario.city_owners)
                    if (o != null && !string.IsNullOrEmpty(o.city_id) &&
                        !string.IsNullOrEmpty(o.faction_id))
                        ownerByCity[o.city_id] = o.faction_id;

            if (data.Cities != null)
            foreach (City c in data.Cities)
            {
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                string owner;
                if (!ownerByCity.TryGetValue(c.id, out owner) ||
                    !s.Factions.ContainsKey(owner))
                    owner = "Neutral";
                CityState cs = new CityState
                {
                    Def = c,
                    OwnerFactionId = owner,
                    Development = 30 + c.importance * 8,
                    Morale = 55 + c.importance * 4,
                    Cultivation = EconomyUnits.InitialCultivation(c),
                    Commerce = EconomyUnits.InitialCommerce(c),
                };
                // 빈도시(중립)는 후한 호족·지방세력의 방어 전용
                // 민병대만 거느립니다. 정규군 편성이 아니라서
                // 병력 상한의 6할이 아니라 민병대 규모로 시작합니다.
                cs.Troops = owner == "Neutral"
                    ? MilitiaCap(cs) : cs.TroopCap * 6 / 10;
                if(owner=="Neutral")
                {
                    cs.StoredRice=cs.Cultivation*c.importance*12+cs.Troops/10;
                    cs.AccountOwner=owner;
                }
                s.Cities[c.id] = cs;
            }

            // 병종 프리셋 배정: 기병 할인 세력은 기병형, 나머지는 세력별 고정 분산
            string[] presetCycle =
                { "balanced", "infantry", "archer", "cavalry", "siege" };
            int factionIndex = 0;
            foreach (FactionState f in s.Factions.Values)
            {
                CityState cap = null;
                if (f.Def != null &&
                    !string.IsNullOrEmpty(f.Def.capital_city_id) &&
                    s.Cities.TryGetValue(f.Def.capital_city_id, out cap) &&
                    cap.Def != null)
                    f.CavalryDiscount = cap.Def.longitude <= 108f ||
                                        cap.Def.latitude >= 36f;
                f.UnitPreset = f.Id == "Neutral" ? "infantry"
                    : f.CavalryDiscount ? "cavalry"
                    : presetCycle[factionIndex % presetCycle.Length];
                f.UnitRatios = EconomyUnits.PresetRatios(f.UnitPreset);
                f.EffectiveUnitRatios =
                    EconomyUnits.PresetRatios(f.UnitPreset);
                // 수군 개성: 손씨/오/사섭 등 강동·남방 세력은 배 유지비
                // 할인과 높은 전투용 배 비율로 시작합니다.
                f.NavalDiscount = f.Id == "SunJian" || f.Id == "SunCe" ||
                    f.Id == "SunQuan" || f.Id == "Wu" || f.Id == "ShiXie";
                f.WarshipRatio = f.Id == "Neutral" ? 0.2f
                    : f.NavalDiscount ? 0.6f
                    : cap != null && cap.Def != null &&
                      cap.Def.terrain != null &&
                      (cap.Def.terrain.Contains("river") ||
                       cap.Def.terrain.Contains("coast") ||
                       cap.Def.terrain.Contains("lake")) ? 0.4f : 0.2f;
                f.EffectiveWarshipRatio = f.WarshipRatio;
                factionIndex++;
            }

            // 전구옥새: 원술이 보유한 것으로 시작합니다(칭제 명분).
            FactionState yuanShu;
            if (s.Factions.TryGetValue("YuanShu", out yuanShu))
                yuanShu.HasImperialSeal = true;
            foreach(var side in s.Factions.Values)
                side.PeakCities=s.CitiesOf(side.Id).Count;
            s.AssignOfficers();
            s.SeedScenarioService();
            OfficerLife.AssignSignatureItems(s);
            // AI 세력은 군사/모사를 자동 등록합니다. 플레이어는 외교
            // 패널에서 직접 등록해야 보너스가 붙습니다.
            foreach (FactionState f in s.Factions.Values)
                DiplomacyAdvisor.EnsureAiAppointments(s, f);
            s.AddLog(L.F("log_scenario_start", scenario.year, L.Name(scenario)));
            if (!string.IsNullOrEmpty(playerOfficerId))
                s.SetPlayerOfficer(playerOfficerId);
            EventEngine.Check(s, new System.Random()); // 시작 연월 이벤트
            CityAccounts.SyncAll(s);
            return s;
        }

        // Estimated service at scenario start, not a bonus on later recruitment.
        int StartingServiceScore(Officer o)
        {
            int age=o.birth>0 ? Year-o.birth : 32;
            int service=Math.Max(0,Math.Min(25,age-18));
            int veteran=0;
            switch(o.id){
                case "guan_yu": case "zhang_fei":
                case "xiahou_dun": case "cao_ren":
                    veteran=130; break;
                case "zhou_yu": case "zhao_yun": case "zhang_liao":
                    if(Year>=200)veteran=90;
                    break;
            }
            return TotalStats(o)+MaxStat(o)*2+service*6+veteran;
        }

        void SeedScenarioService()
        {
            int percent;
            switch(Scenario.id){
                case "anti_dong_zhuo_190":percent=25;break;
                case "guandu_200":percent=45;break;
                case "red_cliffs_208":percent=65;break;
                case "three_kingdoms_220":percent=85;break;
                default:return;
            }
            foreach(var f in Factions.Values){
                if(f.Id=="Neutral" || !f.Alive)continue;
                if(Scenario.id=="three_kingdoms_220" && (f.Id=="Wei" || f.Id=="Shu" || f.Id=="Wu"))
                    f.TitleRank=1;
                var staff=new List<Officer>();
                foreach(var pair in OfficerFaction)
                    if(pair.Value==f.Id && pair.Key!=f.RulerOfficerId && !DeadOfficers.Contains(pair.Key)
                        && !PrisonerOf.ContainsKey(pair.Key) && Data.OfficerById.TryGetValue(pair.Key,out var o))
                        staff.Add(o);
                staff.Sort((a,b)=>{
                    int difference=StartingServiceScore(b).CompareTo(StartingServiceScore(a));
                    return difference!=0 ? difference : string.CompareOrdinal(a.id,b.id);
                });
                int slots=ServiceSlots(OfficerCountOf(f.Id),1);
                int qualified=Math.Min(staff.Count,(slots*percent+50)/100);
                // Spread veterans over the merit bands. Even the strongest must
                // compete for promotion, and junior officers begin below 50.
                for(int i=0;i<staff.Count;i++){
                    double seniority=1.0-i/(double)Math.Max(1,qualified);
                    int peak=percent*10;
                    int points=i<qualified ? 50+(int)((peak-50)*seniority*seniority*seniority)
                        : 30*(staff.Count-i)/Math.Max(1,staff.Count-qualified);
                    OfficerMerit[staff[i].id]=points;
                }
            }
        }

        private void AssignOfficers()
        {
            // officers.json faction -> 시나리오 세력 매핑
            Dictionary<string, string> sourceToFaction = new Dictionary<string, string>();
            if (Scenario.factions != null)
            foreach (ScenarioFaction def in Scenario.factions)
            {
                if (def == null || def.officer_source_factions == null) continue;
                foreach (string src in def.officer_source_factions)
                    if (!string.IsNullOrEmpty(src) &&
                        !string.IsNullOrEmpty(def.id))
                        sourceToFaction[src] = def.id;
            }

            Dictionary<string, ScenarioOfficerOverride> overrides =
                new Dictionary<string, ScenarioOfficerOverride>();
            if (Scenario.officer_overrides != null)
                foreach (ScenarioOfficerOverride o in Scenario.officer_overrides)
                    if (o != null && !string.IsNullOrEmpty(o.officer_id))
                        overrides[o.officer_id] = o;

            // 세력별 도시 목록 (중요도 높은 순) - 장수 분산 배치용
            Dictionary<string, List<CityState>> citiesByFaction =
                new Dictionary<string, List<CityState>>();
            foreach (CityState cs in Cities.Values)
            {
                List<CityState> list;
                if (!citiesByFaction.TryGetValue(cs.OwnerFactionId, out list))
                    citiesByFaction[cs.OwnerFactionId] = list = new List<CityState>();
                list.Add(cs);
            }
            foreach (List<CityState> list in citiesByFaction.Values)
                list.Sort((a, b) => b.Def.importance.CompareTo(a.Def.importance));

            Dictionary<string, int> roundRobin = new Dictionary<string, int>();

            // 세력 규모에 비해 장수가 과다해지지 않도록, 능력치 상위 장수만 등장시킵니다.
            // (생몰년 미상 장수가 많아 생존 필터만으로는 부족합니다. 군주/override는 항상 포함)
            Dictionary<string, List<Officer>> candidates =
                new Dictionary<string, List<Officer>>();
            if (Data.Officers == null) return;
            foreach (Officer o in Data.Officers)
            {
                if (o == null || string.IsNullOrEmpty(o.id)) continue;
                if (!IsAliveIn(o, Year)) continue;
                string fid;
                ScenarioOfficerOverride ov0;
                if (overrides.TryGetValue(o.id, out ov0)) fid = ov0.faction_id;
                else if (!sourceToFaction.TryGetValue(o.faction ?? "", out fid)) continue;
                if (string.IsNullOrEmpty(fid)) continue;
                List<Officer> list;
                if (!candidates.TryGetValue(fid, out list))
                    candidates[fid] = list = new List<Officer>();
                list.Add(o);
            }
            HashSet<string> included = new HashSet<string>();
            foreach (KeyValuePair<string, List<Officer>> kv in candidates)
            {
                List<CityState> owned;
                int cityCount = citiesByFaction.TryGetValue(kv.Key, out owned)
                    ? owned.Count : 0;
                int limit = 10 + cityCount * 10;
                kv.Value.Sort((a, b) => BattlePower(b).CompareTo(BattlePower(a)));
                string rulerId = Factions.TryGetValue(kv.Key, out FactionState fs)
                    ? fs.Def.ruler_officer_id : null;
                int taken = 0;
                foreach (Officer o in kv.Value)
                {
                    bool forced = o.id == rulerId || overrides.ContainsKey(o.id);
                    if (!forced && taken >= limit) continue;
                    included.Add(o.id);
                    taken++;
                }
            }

            foreach (Officer o in Data.Officers)
            {
                if (o == null || !included.Contains(o.id)) continue;

                string factionId;
                string cityId = null;
                ScenarioOfficerOverride ov;
                if (overrides.TryGetValue(o.id, out ov))
                {
                    factionId = ov.faction_id;
                    cityId = ov.city_id;
                }
                else if (!sourceToFaction.TryGetValue(o.faction ?? "", out factionId))
                {
                    continue; // 이 시나리오에 등장하지 않는 세력의 장수
                }
                if (string.IsNullOrEmpty(factionId) ||
                    !Factions.ContainsKey(factionId)) continue;

                if (string.IsNullOrEmpty(cityId) || !Cities.ContainsKey(cityId))
                {
                    ScenarioFaction def = Factions[factionId].Def;
                    if (o.id == def.ruler_officer_id &&
                        !string.IsNullOrEmpty(def.capital_city_id))
                    {
                        cityId = def.capital_city_id;
                    }
                    else
                    {
                        List<CityState> owned;
                        if (!citiesByFaction.TryGetValue(factionId, out owned) ||
                            owned.Count == 0)
                            continue; // 도시 없는 세력 장수는 등장시키지 않음
                        int idx;
                        roundRobin.TryGetValue(factionId, out idx);
                        // 상위 도시 위주로 분산 (중요도 4 이상 도시 우선 순환)
                        int pool = Math.Min(owned.Count, 6);
                        cityId = owned[idx % pool].Id;
                        roundRobin[factionId] = idx + 1;
                    }
                }

                OfficerFaction[o.id] = factionId;
                OfficerMeritFaction[o.id] = factionId;
                OfficerCity[o.id] = cityId;
                OfficerLoyalty[o.id] =
                    o.id == Factions[factionId].RulerOfficerId
                        ? 100 : 65 + TotalStats(o) % 20;
                OfficerLastActiveTurn[o.id] = 0;
            }
        }

        public static bool IsAliveIn(Officer o, int year)
        {
            if (o == null) return false;
            if (o.birth > 0 && o.birth > year - 15) return false; // 15세 미만 제외
            if (o.death > 0 && o.death < year) return false;
            return true;
        }

        // ---------- 조회 ----------

        public List<CityState> CitiesOf(string factionId)
        {
            List<CityState> result = new List<CityState>();
            foreach (CityState cs in Cities.Values)
                if (cs.OwnerFactionId == factionId) result.Add(cs);
            result.Sort((a, b) => b.Def.importance.CompareTo(a.Def.importance));
            return result;
        }

        public List<Officer> OfficersIn(string cityId)
        {
            List<Officer> result = new List<Officer>();
            foreach (KeyValuePair<string, string> kv in OfficerCity)
            {
                if (kv.Value != cityId) continue;
                Officer o;
                if (Data.OfficerById.TryGetValue(kv.Key, out o)) result.Add(o);
            }
            result.Sort((a, b) => BattlePower(b).CompareTo(BattlePower(a)));
            return result;
        }

        /// <summary>세력 소속 장수 목록 (전투력 높은 순).</summary>
        public List<Officer> OfficersOf(string factionId)
        {
            List<Officer> result = new List<Officer>();
            if (Data == null || string.IsNullOrEmpty(factionId))
                return result;
            foreach (KeyValuePair<string, string> kv in OfficerFaction)
            {
                if (kv.Value != factionId) continue;
                Officer o;
                if (Data.OfficerById.TryGetValue(kv.Key, out o))
                    result.Add(o);
            }
            result.Sort((a, b) =>
                BattlePower(b).CompareTo(BattlePower(a)));
            return result;
        }

        public int OfficerCountOf(string factionId)
        {
            int n = 0;
            foreach (string f in OfficerFaction.Values)
                if (f == factionId) n++;
            return n;
        }

        /// <summary>군주의 기본 목표. 장수가 적으면 장수 늘리기가
        /// 우선이고, 도시 대비 장수가 포화되면 빈땅·타국 도시를
        /// 빼앗는 확장이 목표가 되며, 칭왕 이후에는 황제가 목표라
        /// 주변국가 도시를 빼앗는 데 집중합니다.</summary>
        public enum RulerGoal
        {
            RecruitOfficers,
            ExpandTerritory,
            ImperialAmbition,
        }

        /// <summary>도시 수 대비 적정 장수 수(도시당 3명).
        /// 도시 명령·수비·출병을 나눠 맡길 최소 규모입니다.</summary>
        public int OfficerTargetCount(string factionId)
        {
            return Math.Max(3, CitiesOf(factionId).Count * 3);
        }

        public RulerGoal RulerGoalOf(string factionId)
        {
            FactionState f;
            if (string.IsNullOrEmpty(factionId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return RulerGoal.RecruitOfficers;
            if (f.TitleRank >= 1)
                return RulerGoal.ImperialAmbition;
            int officers = OfficerCountOf(factionId);
            int cities = Math.Max(1, CitiesOf(factionId).Count);
            // 도시당 2명 미만이면 장수 부족입니다. 절대 수가
            // 12명 이하인 소국도 도시가 적어 비율만 높아 보여도
            // 명령·수비·출병을 나눌 장수가 부족하므로 확보 우선.
            if (officers <= 12 || officers < cities * 2)
                return RulerGoal.RecruitOfficers;
            // 포화는 도시당 3명 이상이면서 절대 수도 충분할 때.
            if (officers >= cities * 3 && officers >= 20)
                return RulerGoal.ExpandTerritory;
            // 중간 구간은 부족 압박이 남아 있으면 장수 확보,
            // 아니면 확장 준비로 봅니다.
            return OfficerScarcityPressure(factionId) >= 12
                ? RulerGoal.RecruitOfficers
                : RulerGoal.ExpandTerritory;
        }

        public string RulerGoalName(string factionId)
        {
            RulerGoal goal = RulerGoalOf(factionId);
            return L.Get(goal == RulerGoal.ImperialAmbition
                ? "ruler_goal_imperial"
                : goal == RulerGoal.ExpandTerritory
                    ? "ruler_goal_expand" : "ruler_goal_recruit");
        }

        /// <summary>최근 포로 회유로 합류한 장수인지(합류 후
        /// 24개월). 충성이 낮아 이반하기 쉬워 포상 우선 대상입니다.</summary>
        public bool IsRecentPrisonerRecruit(string officerId)
        {
            int turn;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerPrisonerRecruitTurn.TryGetValue(
                       officerId, out turn) &&
                   TurnCount - turn <= 24;
        }

        public int TotalTroopsOf(string factionId)
        {
            int n = 0;
            foreach (CityState cs in Cities.Values)
                if (cs.OwnerFactionId == factionId) n += cs.Troops;
            foreach(var j in Journeys)if(j.Owner==factionId && j.Departure<=TurnCount)n+=j.Troops;
            return n;
        }

        public static int BattlePower(Officer o)
        {
            if (o == null || o.stats == null) return 50;
            return o.stats.leadership * 2 + o.stats.might + o.stats.intelligence / 2;
        }

        /// <summary>영구 능력치 하락을 반영한 장수 전투력.</summary>
        public int EffectiveBattlePower(Officer o)
        {
            if (o == null) return 50;
            return BattlePower(o) -
                   EconomyUnits.StatPenaltyOf(this, o.id) * 2;
        }

        // ---------- 장수 특기 ----------

        public OfficerSkill SkillOf(Officer o)
        {
            return Data != null ? Data.SkillOf(o) : null;
        }

        public SkillEffects SkillEffectsOf(Officer o)
        {
            OfficerSkill skill = SkillOf(o);
            return skill != null ? skill.effects : null;
        }

        /// <summary>특기 공격/수비 전력 배율 (특기 없으면 1).</summary>
        public float SkillPowerMultiplier(Officer o, bool defender)
        {
            SkillEffects e = SkillEffectsOf(o);
            if (e == null) return 1f;
            int pct = defender ? e.defense_pct : e.attack_pct;
            return 1f + pct / 100f;
        }

        public int SkillLossReduction(Officer o)
        {
            SkillEffects e = SkillEffectsOf(o);
            return e != null ? e.loss_reduction_pct : 0;
        }

        /// <summary>
        /// 도시 수입 배율: 소유 세력 장수가 배치된 도시에서 가장 높은
        /// 특기 income_pct를 적용합니다 (중첩 없음).
        /// </summary>
        public float CityIncomeMultiplier(CityState cs)
        {
            int best = 0;
            foreach (Officer o in OfficersIn(cs.Id))
            {
                string f;
                if (!OfficerFaction.TryGetValue(o.id, out f) ||
                    f != cs.OwnerFactionId) continue;
                SkillEffects e = SkillEffectsOf(o);
                if (e != null && e.income_pct > best) best = e.income_pct;
            }
            // 국가 신뢰도가 높으면 상인이 모이고 민심이 안정돼
            // 수입이 늘고, 낮으면 상인이 피하고 수입이 줄어듭니다.
            float trustMul = 1f +
                (NationalTrustOf(cs.OwnerFactionId) - 60) / 500f;
            return (1f + best / 100f) * trustMul;
        }

        public Officer BestOfficerIn(string cityId, string factionId,
            bool excludeActed = false)
        {
            Officer best = null;
            foreach (Officer o in OfficersIn(cityId))
            {
                string f;
                if (!OfficerFaction.TryGetValue(o.id, out f) || f != factionId) continue;
                if (DeadOfficers.Contains(o.id) ||
                    PrisonerOf.ContainsKey(o.id)) continue;
                // 출병 지휘는 이번 턴 주요 행동을 마친 장수를 제외합니다.
                // (수비 대표는 이미 행동했어도 도시를 지키므로 제외하지 않음)
                if (excludeActed && OfficerActedThisTurn(o.id)) continue;
                if (best == null || BattlePower(o) > BattlePower(best)) best = o;
            }
            return best;
        }

        /// <summary>이번 턴 주요 행동(도시 명령/직접 미니게임/첩자/
        /// 출병 전투)을 이미 마쳤는지. 기력 소모 시점에 기록됩니다.
        /// 유지보수 자동화 구독은 행동으로 치지 않습니다.</summary>
        public bool OfficerActedThisTurn(string officerId)
        {
            int turn;
            return !string.IsNullOrEmpty(officerId) &&
                (SpyDispatch.Busy(this, officerId) ||
                 (OfficerLastCommandTurn.TryGetValue(officerId, out turn) && turn == TurnCount));
        }

        /// <summary>
        /// 빈도시(중립) 민병대 상한. 후한 호족·지방세력이 자기
        /// 고을을 지키는 방어 전용 병력이라 정규군 도시 병력보다
        /// 훨씬 작고, 공격하러 나가지 않습니다.
        /// </summary>
        public static int MilitiaCap(CityState cs)
        {
            if (cs == null || cs.Def == null) return 0;
            return 350 + cs.Def.importance * 300 +
                   cs.Development * 5;
        }

        public static int MilitiaTroops(CityState cs)
        {
            if (cs == null || cs.OwnerFactionId != "Neutral") return 0;
            return Math.Max(0, Math.Min(cs.Troops, MilitiaCap(cs)));
        }

        /// <summary>거병에 필요한 최소 사병 수 (도시 중요도 비례).</summary>
        public static int RaiseBannerRequiredPrivate(CityState cs)
        {
            if (cs == null || cs.Def == null) return int.MaxValue;
            return 250 + cs.Def.importance * 150;
        }

        public bool CanRaiseBanner(string officerId, string cityId)
        {
            Officer o;
            CityState cs;
            if (string.IsNullOrEmpty(officerId) ||
                string.IsNullOrEmpty(cityId) || Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o) ||
                !Cities.TryGetValue(cityId, out cs))
                return false;
            if (OfficerFaction.ContainsKey(officerId) ||
                DeadOfficers.Contains(officerId) ||
                PrisonerOf.ContainsKey(officerId) ||
                !IsAliveIn(o, Year))
                return false;
            if (AgeOf(o) >= 0 && AgeOf(o) < 15) return false;
            if (cs.OwnerFactionId != "Neutral" || IsOfficerAway(officerId)) return false;
            return OfficerLife.PrivateTroopsOf(this, officerId) >=
                   RaiseBannerRequiredPrivate(cs);
        }

        /// <summary>
        /// 거병: 재야 장수가 사병을 거느리고 빈도시를 거점으로
        /// 자기 세력을 세웁니다. 빈도시 민병대(호족·지방세력)와
        /// 전투를 거쳐 이겨야 도시를 접수할 수 있고, 지면 사병을
        /// 잃고 재야로 남습니다. 성공하면 새 세력이 생깁니다.
        /// </summary>
        public string RaiseBanner(string officerId, string cityId,
            System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            if (!CanRaiseBanner(officerId, cityId)) return null;
            Officer o = Data.OfficerById[officerId];
            CityState cs = Cities[cityId];
            int privateTroops =
                OfficerLife.PrivateTroopsOf(this, officerId);
            int militia = Math.Max(1, MilitiaTroops(cs));
            float gateHp = (450f + cs.Def.importance * 220f +
                            cs.Development * 6f) *
                           EconomyUnits.GateScale * 0.45f;
            BattleResult r = BattleResolver.ResolveSiege(this,
                o, privateTroops,
                EconomyUnits.PresetRatios("balanced"), 55f,
                null, militia,
                EconomyUnits.PresetRatios("infantry"),
                Math.Min(cs.Training, 45f),
                gateHp, cs.Def.importance, cs.Development, rng,
                FireArrowMode.Auto, null, privateTroops, 0, SpyDispatch.MonthDays);
            int privateRemaining = r.PrivateRemainingKnown
                ? Math.Max(0, Math.Min(privateTroops,
                    r.AttackerPrivateRemaining))
                : Math.Max(0, r.AttackerRemaining);
            OfficerPrivateTroops[officerId] = privateRemaining;
            MarkOfficerAway(o, "absence_battle");
            if (!r.AttackerWon)
            {
                cs.Troops = Math.Max(1, r.DefenderRemaining);
                string fail = L.F("log_raise_banner_fail",
                    L.Name(o), L.Name(cs.Def), militia,
                    privateTroops - privateRemaining);
                if(r.TimedOut)fail=(L.IsEnglish?"30 days elapsed. ":"30일 경과 · ")+fail;
                AddLog(fail);
                Alerts.Add(fail);
                return fail;
            }
            string factionId = "Rebel_" + officerId;
            int suffix = 1;
            while (Factions.ContainsKey(factionId))
                factionId = "Rebel_" + officerId + "_" + (++suffix);
            string[] colors = { "#b5651d", "#6a994e", "#577590",
                "#9d4edd", "#bc4749", "#277da1" };
            var def = new ScenarioFaction
            {
                id = factionId,
                name_ko = L.Name(o) + "군",
                name_en = L.Name(o) + " Army",
                ruler_officer_id = officerId,
                color = colors[Math.Abs(officerId.GetHashCode()) %
                               colors.Length],
                capital_city_id = cityId,
                playable = false,
                officer_source_factions =
                    new System.Collections.Generic.List<string>(),
            };
            var faction = new FactionState
            {
                Def = def,
                Gold = 600 + PersonalGoldOf(officerId),
                IsPlayer = false,
                Alive = true,
                RulerOfficerId = officerId,
                UnitPreset = "balanced",
                UnitRatios = EconomyUnits.PresetRatios("balanced"),
                EffectiveUnitRatios =
                    EconomyUnits.PresetRatios("balanced"),
                WarshipRatio = 0.2f,
                EffectiveWarshipRatio = 0.2f,
            };
            Factions[factionId] = faction;
            cs.OwnerFactionId = factionId;
            // Preserve the exact pre-siege grain, including an empty warehouse.
            cs.AccountOwner = factionId;
            cs.StoredGold = faction.Gold;
            faction.Ledger=this;
            // 접수한 도시 병력: 살아남은 사병 중 일부가 정규군으로
            // 편입되고, 나머지는 사병 풀로 남습니다.
            int regularized = privateRemaining / 2;
            OfficerPrivateTroops[officerId] =
                privateRemaining - regularized;
            cs.Troops = Math.Max(100, regularized +
                MilitiaCap(cs) / 4);
            cs.Morale = Math.Max(35, cs.Morale - 10);
            ClearPrisoner(officerId);
            ResetMeritForFaction(officerId, factionId);
            OfficerFaction[officerId] = factionId;
            OfficerCity[officerId] = cityId;
            OfficerLoyalty[officerId] = 100;
            OfficerLastActiveTurn[officerId] = TurnCount;
            OfficerFreeAgentSinceTurn.Remove(officerId);
            AddMerit(officerId, 30);
            DiplomacyAdvisor.EnsureAiAppointments(this, faction);
            string msg = L.F("log_raise_banner", L.Name(o),
                L.Name(cs.Def), militia, FactionName(factionId))+
                (L.IsEnglish?$" · Day {r.Rounds} · Rice {cs.StoredRice}":$" · {r.Rounds}일 만에 승리 · 군량 {cs.StoredRice} 인수");
            AddLog(msg);
            Alerts.Add(msg);
            UpdateFactionAlive();
            return msg;
        }

        /// <summary>거병 후보 빈도시: 연고 주 우선, 민병대 약한 순.</summary>
        public CityState BestRaiseBannerCity(string officerId)
        {
            Officer o;
            if (Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o))
                return null;
            string homeId = OfficerLife.HomeCityOf(this, o);
            CityState home;
            string homeProvince = homeId != null &&
                Cities.TryGetValue(homeId, out home)
                ? home.Def.province : null;
            CityState best = null;
            foreach (CityState cs in Cities.Values)
            {
                if (!CanRaiseBanner(officerId, cs.Id)) continue;
                if (best == null) { best = cs; continue; }
                bool csHome = cs.Def.province == homeProvince;
                bool bestHome = best.Def.province == homeProvince;
                if (csHome != bestHome)
                {
                    if (csHome) best = cs;
                }
                else if (MilitiaTroops(cs) < MilitiaTroops(best))
                    best = cs;
            }
            return best;
        }

        public bool AreAdjacent(string a, string b)
        {
            City ca;
            if (Data == null || string.IsNullOrEmpty(a) ||
                !Data.CityById.TryGetValue(a, out ca) || ca.connections == null)
                return false;
            foreach (CityConnection conn in ca.connections)
                if (conn.to == b) return true;
            return false;
        }

        /// <summary>두 도시 연결의 crossing 종류 (없으면 null).</summary>
        public string ConnectionCrossing(string a, string b)
        {
            City ca;
            if (Data == null || string.IsNullOrEmpty(a) ||
                !Data.CityById.TryGetValue(a, out ca) || ca.connections == null)
                return null;
            foreach (CityConnection conn in ca.connections)
                if (conn.to == b) return conn.crossing;
            return null;
        }

        public Color FactionColor(string factionId)
        {
            FactionState f;
            Color c;
            if (!string.IsNullOrEmpty(factionId) &&
                Factions.TryGetValue(factionId, out f) && f.Def != null &&
                ColorUtility.TryParseHtmlString(f.Def.color, out c))
                return c;
            return Color.gray;
        }

        public string FactionName(string factionId)
        {
            if (factionId == "Neutral")
                return L.Get("faction_neutral");
            FactionState f;
            return !string.IsNullOrEmpty(factionId) &&
                   Factions.TryGetValue(factionId, out f)
                ? L.Name(f.Def) : (factionId ?? "");
        }

        public void AddLog(string message)
        {
            Log.Add(L.YearMonthText(Year, Month) + ": " + message);
            if (Log.Count > 200) Log.RemoveAt(0);
            Debug.Log("[ThreeDragons] " + message);
        }

        // ---------- 이동 / 공격 ----------

        /// <summary>
        /// 인접 도시로 부대 이동. 아군 도시면 병력 합류, 적/중립 도시면 전투.
        /// 결과 설명 문자열을 반환하고, 불가능하면 null을 반환합니다.
        /// </summary>
        public string OrderMove(string factionId, string fromCityId, string toCityId,
            int troops, System.Random rng)
        {
            return OrderMoveInternal(factionId, fromCityId, toCityId, troops,
                rng, null);
        }

        /// <summary>
        /// 수동 전투 화면에서 이미 판정된 결과(preset)를 적용하는 이동/공격.
        /// 자동전투 수치 계산만 건너뛰고 점령·포로·기력·로그 적용은
        /// 기존 OrderMove와 완전히 같은 경로를 탑니다.
        /// </summary>
        public string OrderMoveWithResult(string factionId, string fromCityId,
            string toCityId, int troops, System.Random rng, BattleResult preset)
        {
            return OrderMoveInternal(factionId, fromCityId, toCityId, troops,
                rng, preset);
        }

        private string OrderMoveInternal(string factionId, string fromCityId,
            string toCityId, int troops, System.Random rng,
            BattleResult? preset, Journey march=null)
        {
            if (rng == null) rng = new System.Random();
            CityState from, to;
            if (string.IsNullOrEmpty(fromCityId) ||
                string.IsNullOrEmpty(toCityId) ||
                !Cities.TryGetValue(fromCityId, out from) ||
                !Cities.TryGetValue(toCityId, out to))
                return null;
            if (from.OwnerFactionId != factionId) return null;
            if (!AreAdjacent(fromCityId, toCityId)) return null;
            troops = Math.Min(troops, from.Troops);
            if (troops <= 0) return null;

            bool battle = to.OwnerFactionId != factionId && !AreAllied(factionId, to.OwnerFactionId);
            Officer attacker = march!=null ? Traveller(march) : battle
                ? SpyDispatch.Commander(this, fromCityId, factionId, true)
                : BestOfficerIn(fromCityId, factionId, true);
            if (battle && march==null)
            {
                SpyDispatch.Resolve(this, SpyDispatch.Deadline(this, fromCityId, toCityId, true), rng, fromCityId);
                SpyDispatch.Resolve(this, SpyDispatch.Deadline(this, fromCityId, toCityId, false), rng, toCityId);
            }
            from.Troops -= troops;

            if (to.OwnerFactionId == factionId)
            {
                to.Troops += troops;
                if (attacker != null)
                {
                    OfficerCity[attacker.id] = toCityId;
                    OfficerLastActiveTurn[attacker.id] = TurnCount;
                }
                string msg = L.F("log_move", FactionName(factionId),
                    L.Name(from.Def), L.Name(to.Def), troops);
                AddLog(msg);
                return msg;
            }

            string defenderFaction = to.OwnerFactionId;
            if (AreAllied(factionId, defenderFaction))
            {
                string blocked = L.F("log_allied_block", FactionName(defenderFaction));
                AddLog(blocked);
                from.Troops += troops;
                return blocked;
            }
            if (defenderFaction != "Neutral")
            {
                ApplyAllianceBetrayalIfAny(factionId, defenderFaction);
                // 불가침 파기 공격은 신뢰를 크게 잃습니다.
                if (DiplomacyAdvisor.HasNonAggression(this, factionId,
                        defenderFaction))
                {
                    NonAggressionUntilTurn.Remove(
                        PairKey(factionId, defenderFaction));
                    DiplomaticGoodwill.Remove(
                        PairKey(factionId, defenderFaction));
                    AddRelation(factionId, defenderFaction, -30);
                    Officer naRuler = RulerOf(factionId);
                    if (naRuler != null)
                        RecordBetrayal(naRuler.id, 20,
                            "trust_reason_nonaggression");
                    AddLog(L.F("log_nonaggression_broken",
                        FactionName(factionId),
                        FactionName(defenderFaction)));
                }
                AddRelation(factionId, defenderFaction, -20);
                bool newWar = !DiplomacyAdvisor.AtWar(this, factionId,
                    defenderFaction);
                WarUntilTurn[PairKey(factionId, defenderFaction)] =
                    TurnCount + DiplomacyAdvisor.WarDurationMonths;
                DiplomaticGoodwill.Remove(
                    PairKey(factionId, defenderFaction));
                if (newWar &&
                    DiplomacyAdvisor.WarCount(this, factionId) >= 2)
                    AddLog(L.F("log_multifront_warning",
                        FactionName(factionId),
                        DiplomacyAdvisor.WarCount(this, factionId)));
            }
            Officer defender = SpyDispatch.Commander(this, toCityId, defenderFaction, false, fromCityId,
                march==null?(int?)null:TurnCount*SpyDispatch.MonthDays+Day);
            // 정예 사병(체력 2)은 기본 부대 편성 총원 안에서
            // 사병 수만큼 일반 병사를 대체합니다. 편성 총원은
            // 늘지 않고, 편성을 넘는 사병은 출전하지 않습니다.
            int attackerPrivate = attacker != null
                ? OfficerLife.PrivateTroopsOf(this, attacker.id) : 0;
            int defenderPrivate = defender != null
                ? OfficerLife.PrivateTroopsOf(this, defender.id) : 0;
            int attackerPrivateInFormation =
                OfficerLife.PrivateTroopsInFormation(
                    attackerPrivate, troops);
            bool defenderIsMilitia = defenderFaction == "Neutral";
            int defenderFormationTroops = defenderIsMilitia
                ? Math.Max(1, MilitiaTroops(to)) : to.Troops;
            int defenderPrivateInFormation = defenderIsMilitia
                ? 0
                : OfficerLife.PrivateTroopsInFormation(
                    defenderPrivate, defenderFormationTroops);
            int effectiveAttackerTroops = troops;
            int effectiveDefenderTroops = defenderFormationTroops;
            // 전투에 나선 장수는 이번 달 군사 직무를 볼 수 없습니다.
            // 군사가 출정하면 모사 중 공적 최고자가 대행합니다.
            MarkOfficerAway(attacker, "absence_battle");
            MarkOfficerAway(defender, "absence_battle");
            FactionState atkFaction, defFaction;
            Factions.TryGetValue(factionId, out atkFaction);
            Factions.TryGetValue(defenderFaction, out defFaction);
            // 강·바다를 건너는 연결이면 수전(배 위 전투), 아니면 공성전
            bool naval = EconomyUnits.IsNavalCrossing(
                ConnectionCrossing(fromCityId, toCityId));
            BattleResult r;
            if (preset.HasValue)
            {
                r = preset.Value;
            }
            else if (naval)
            {
                r = BattleResolver.ResolveNaval(this,
                    attacker, effectiveAttackerTroops,
                    atkFaction != null ? atkFaction.EffectiveUnitRatios : null,
                    from.Training,
                    atkFaction != null ? atkFaction.EffectiveWarshipRatio : 0.2f,
                    defender, effectiveDefenderTroops,
                    defFaction != null ? defFaction.EffectiveUnitRatios : null,
                    to.Training,
                    defFaction != null ? defFaction.EffectiveWarshipRatio : 0.2f,
                    rng, attackerPrivateInFormation,
                    defenderPrivateInFormation);
            }
            else
            {
                // 공성전: 성문을 깨야 수비 장수 공격 가능
                float gateHp = (450f + to.Def.importance * 220f +
                                to.Development * 6f) * EconomyUnits.GateScale *
                               (defenderIsMilitia ? 0.45f : 1f);
                r = BattleResolver.ResolveSiege(this,
                    attacker, effectiveAttackerTroops,
                    atkFaction != null ? atkFaction.EffectiveUnitRatios : null,
                    from.Training,
                    defender, effectiveDefenderTroops,
                    defFaction != null ? defFaction.EffectiveUnitRatios : null,
                    to.Training, gateHp, to.Def.importance, to.Development, rng,
                    FireArrowMode.Auto, null,
                    attackerPrivateInFormation,
                    defenderPrivateInFormation);
            }
            if (!string.IsNullOrEmpty(r.DuelLog)) AddLog(r.DuelLog);
            LastSiegeDetail = null;
            if (r.IsNaval)
            {
                string bridgeText = r.BridgeRound > 0
                    ? L.F("naval_bridge", r.BridgeRound)
                    : L.Get("naval_no_bridge");
                string archerText = r.NavalArcherLosses > 0
                    ? L.F("naval_archer_fire", r.NavalArcherLosses) : "";
                string cavText = r.NavalCavalryWaiting > 0
                    ? L.F("naval_cavalry_waiting", r.NavalCavalryWaiting)
                    : "";
                string burnText = r.ShipBurnRound > 0
                    ? L.F("naval_ship_burned", r.ShipBurnRound) : "";
                string flagshipText = r.FlagshipExposedRound > 0
                    ? L.F("naval_flagship", r.FlagshipExposedRound) : "";
                LastSiegeDetail = (L.Get("naval_battle") + " " + bridgeText +
                                   " " + archerText + " " + cavText + " " +
                                   burnText + " " + flagshipText).Trim();
                AddLog(L.F("log_naval_detail", L.Name(to.Def),
                    LastSiegeDetail));
            }
            if (r.LadderInstalled || r.WallLosses > 0 || r.WallShelterUsed)
            {
                string ladderText = r.LadderInstalled
                    ? L.F("siege_ladder", r.LadderRound) : "";
                string wallText = r.WallLosses > 0
                    ? L.F("siege_wall_fire", r.WallLosses) : "";
                string shelterText = r.WallShelterUsed
                    ? L.F("siege_wall_shelter", r.GuardCavalryProtected)
                    : "";
                string waitingText = r.CavalryWaiting > 0
                    ? L.F("siege_cavalry_waiting", r.CavalryWaiting) : "";
                string breachText = r.WallBreached
                    ? L.F("siege_wall_breach", r.BreachRound) : "";
                string ramText = r.RamBurned
                    ? L.F("siege_ram_burned", r.RamBurnRound) : "";
                string crewText = r.CatapultCrewLosses > 0
                    ? L.F("siege_catapult_crew", r.CatapultCrewLosses)
                    : "";
                string fireText = r.RamFireAttempts > 0
                    ? L.F("siege_ram_fire_attempts", r.RamFireAttempts,
                        r.RamFireStaminaSpent) : "";
                LastSiegeDetail = (ladderText + " " + wallText + " " +
                                   shelterText + " " + waitingText + " " +
                                   breachText + " " + ramText + " " +
                                   crewText + " " + fireText).Trim();
                AddLog(L.F("log_siege_detail", L.Name(to.Def),
                    LastSiegeDetail));
            }

            if (r.ManualBattle)
            {
                string manualText = L.Get("manual_battle_detail");
                if (r.DuelFought)
                    manualText += " " + L.F("manual_duel_detail",
                        r.DuelPlayerWon ? L.Name(attacker) : L.Name(defender));
                if (r.RetreatBattle)
                    manualText += " " + L.Get(r.RetreatEscaped
                        ? "manual_retreat_escaped" : "manual_retreat_caught");
                if (r.ManualSoldiersDefeated > 0)
                    manualText += " " + L.F("manual_soldiers_down",
                        r.ManualSoldiersDefeated, r.ManualMaxCombo);
                if (r.ManualCaptureBonus)
                    manualText += " " + L.Get("manual_capture_bonus");
                LastSiegeDetail = string.IsNullOrEmpty(LastSiegeDetail)
                    ? manualText : LastSiegeDetail + " " + manualText;
                AddLog(L.F("log_manual_detail", L.Name(to.Def), manualText));
            }
            if (r.AttackerFormationSpeed > 0f)
            {
                string formationText = L.F("formation_speed_detail",
                    (int)Math.Round(r.AttackerFormationSpeed * 100f),
                    r.AttackerFormationRounds,
                    (int)Math.Round(r.DefenderFormationSpeed * 100f),
                    r.DefenderFormationRounds);
                LastSiegeDetail = string.IsNullOrEmpty(LastSiegeDetail)
                    ? formationText
                    : LastSiegeDetail + " " + formationText;
            }
            string causeText = L.F("damage_causes", r.ArrowHits,
                r.ArrowDeaths, r.ArrowGrazes, r.MeleeDeaths,
                r.GeneralArrowHits);
            LastSiegeDetail = string.IsNullOrEmpty(LastSiegeDetail)
                ? causeText : LastSiegeDetail + " " + causeText;
            // 사병 잔존: 판정 결과의 정예 잔존을 쓰고, 편성에
            // 들어가지 못한 사병은 그대로 풀에 남습니다.
            int attackerPrivateRemaining = r.PrivateRemainingKnown
                ? Math.Max(0, Math.Min(attackerPrivateInFormation,
                    Math.Min(r.AttackerRemaining,
                        r.AttackerPrivateRemaining)))
                : OfficerLife.CitySurvivors(
                    attackerPrivateInFormation,
                    Math.Max(0, troops - attackerPrivateInFormation),
                    r.AttackerRemaining);
            int defenderPrivateRemaining = r.PrivateRemainingKnown
                ? Math.Max(0, Math.Min(defenderPrivateInFormation,
                    Math.Min(r.DefenderRemaining,
                        r.DefenderPrivateRemaining)))
                : OfficerLife.CitySurvivors(
                    defenderPrivateInFormation,
                    Math.Max(0, to.Troops - defenderPrivateInFormation),
                    r.DefenderRemaining);
            if (attackerPrivateInFormation > 0 ||
                defenderPrivateInFormation > 0)
            {
                string eliteText = L.F("elite_private_detail",
                    attackerPrivateInFormation, attackerPrivateRemaining,
                    defenderPrivateInFormation, defenderPrivateRemaining);
                LastSiegeDetail += " " + eliteText;
            }
            if (defenderIsMilitia)
                LastSiegeDetail += " " + L.F("militia_defense_detail",
                    defenderFormationTroops);
            int attackerCitySurvivors = Math.Max(0,
                r.AttackerRemaining - attackerPrivateRemaining);
            int defenderCitySurvivors = Math.Max(0,
                r.DefenderRemaining - defenderPrivateRemaining);
            if (attacker != null)
                OfficerPrivateTroops[attacker.id] =
                    (attackerPrivate - attackerPrivateInFormation) +
                    attackerPrivateRemaining;
            if (defender != null)
                OfficerPrivateTroops[defender.id] =
                    (defenderPrivate - defenderPrivateInFormation) +
                    defenderPrivateRemaining;
            string result;
            if (r.AttackerWon)
            {
                if (!string.IsNullOrEmpty(defenderFaction) &&
                    defenderFaction != "Neutral")
                    LastConquerorOf[defenderFaction] = factionId;
                to.OwnerFactionId = factionId;
                to.Troops = attackerCitySurvivors;
                to.Development = Math.Max(10, to.Development - 10);
                to.Morale = Math.Max(10, to.Morale - 20); // 점령으로 민심 하락
                to.Cultivation = Math.Max(10, to.Cultivation - 8); // 전란으로 논밭 황폐
                to.Commerce = Math.Max(10, to.Commerce - 10); // 전란으로 상업 위축
                if (attacker != null)
                {
                    OfficerCity[attacker.id] = toCityId;
                    OfficerLastActiveTurn[attacker.id] = TurnCount;
                    AddLoyalty(attacker.id, 3); // 승리로 충성도 상승
                    AddMerit(attacker.id, 20); // 점령 공적
                }
                // 약탈: 신뢰도 낮은 군주/지휘관일수록 점령지를
                // 약탈하기 쉽습니다. 자금은 얻지만 민심·개발이
                // 더 떨어지고 신뢰도가 추가로 하락합니다.
                {
                    Officer atkRuler = RulerOf(factionId);
                    if (factionId == PlayerFactionId)
                    {
                        // 플레이어 점령은 약탈 커맨드를 강제하지
                        // 않고 선택 대기열에 넣어 직접 고르게 합니다.
                        string key = toCityId + "|" +
                            (attacker != null ? attacker.id : "");
                        if (!PendingPlunderDecisions.Contains(key))
                            PendingPlunderDecisions.Add(key);
                        Alerts.Add(L.F("plunder_decision_alert",
                            L.Name(to.Def)));
                    }
                    else if (rng.Next(100) <
                             PlunderChance(atkRuler, attacker))
                    {
                        ApplyPlunder(to, factionId, attacker,
                            atkRuler);
                    }
                    else if (rng.Next(100) <
                             StabilizeChance(atkRuler, attacker))
                    {
                        // 질서안정: 비용을 들여 민심과 발전을
                        // 지키고 신뢰를 쌓습니다. 저신뢰 AI는
                        // 이 선택을 잘 하지 않습니다.
                        ApplyStabilize(to, factionId, attacker,
                            atkRuler);
                    }
                    else if (atkRuler != null &&
                             NationalTrustOf(factionId) >= 70)
                    {
                        to.Morale = Math.Min(100, to.Morale + 5);
                        AddTrust(atkRuler.id, 1);
                    }
                }
                // 감옥이 있는 도시가 함락되면 수감자는 점령 세력
                // 감옥으로 넘어가고, 원래 소속이면 해방됩니다.
                foreach (string pid in PrisonersInCity(toCityId))
                {
                    string porigin;
                    PrisonerOrigin.TryGetValue(pid, out porigin);
                    if (porigin == factionId)
                    {
                        ClearPrisoner(pid);
                        JoinFaction(pid, factionId, 70);
                    }
                    else
                    {
                        PrisonerOf[pid] = factionId;
                        PendingPrisoners.Remove(pid);
                        if (factionId == PlayerFactionId &&
                            !PendingPrisoners.Contains(pid))
                            PendingPrisoners.Add(pid);
                    }
                }
                // 패한 쪽 장수 일부는 포로, 나머지는 인접 아군 도시로 후퇴
                // 수동 전투에서 적 병사를 빨리 처리하면 수비 장수 포로 확정
                HandleCapturedOfficers(toCityId, defenderFaction, factionId, rng,
                    r.ManualCaptureBonus && defender != null
                        ? defender.id : null);
                result = L.F("log_capture", FactionName(factionId),
                    L.Name(to.Def), attackerCitySurvivors,
                    r.DefenderLosses);
            }
            else
            {
                to.Troops = defenderCitySurvivors;
                from.Troops += attackerCitySurvivors; // 잔존 병력 귀환
                if (attacker != null)
                {
                    OfficerLastActiveTurn[attacker.id] = TurnCount;
                    AddLoyalty(attacker.id, -3); // 패배로 충성도 하락
                }
                if (defender != null) AddLoyalty(defender.id, 2);
                result = L.F("log_attack_fail", FactionName(factionId),
                    L.Name(to.Def), r.AttackerLosses,
                    defenderCitySurvivors);
            }
            // 전투 기력 소모, 심한 병+패전 시 사망 가능
            EconomyUnits.BattleStamina(this, attacker, r.AttackerWon, rng);
            EconomyUnits.BattleStamina(this, defender, !r.AttackerWon, rng);
            AddLog(result);
            UpdateFactionAlive();
            CheckGameEnd();
            return result;
        }

        /// <summary>
        /// 도시 점령 시 수비 장수 처리: 각 장수 40% 확률로 포로가 되고,
        /// 나머지는 인접 아군 도시로 후퇴(없으면 재야)합니다.
        /// 플레이어가 잡은 포로는 처우 선택 대기 목록에, AI 포로는 즉시 판정합니다.
        /// </summary>
        private void HandleCapturedOfficers(string cityId, string defenderFaction,
            string captorFaction, System.Random rng,
            string guaranteedCaptureId = null)
        {
            if (rng == null) rng = new System.Random();
            City city;
            if (Data == null || string.IsNullOrEmpty(cityId) ||
                !Data.CityById.TryGetValue(cityId, out city)) return;
            string retreatTo = null;
            if (city.connections != null)
            {
                foreach (CityConnection conn in city.connections)
                {
                    CityState cs;
                    if (Cities.TryGetValue(conn.to, out cs) &&
                        cs.OwnerFactionId == defenderFaction)
                    {
                        retreatTo = conn.to;
                        break;
                    }
                }
            }
            List<string> ids = new List<string>();
            foreach (KeyValuePair<string, string> kv in OfficerCity)
            {
                string f;
                if (kv.Value == cityId &&
                    OfficerFaction.TryGetValue(kv.Key, out f) && f == defenderFaction)
                    ids.Add(kv.Key);
            }
            foreach (string id in ids)
            {
                Officer o;
                if (!Data.OfficerById.TryGetValue(id, out o)) continue;
                OfficerCity.Remove(id);
                OfficerFaction.Remove(id);
                OfficerLoyalty.Remove(id);
                SkillEffects capEff = SkillEffectsOf(o);
                // 처형 악명이 높은 세력에는 항복하느니 도망·항전을 택합니다.
                int captureChance = 40 - (capEff != null ? capEff.capture_avoid : 0)
                    - EffectiveExecutionInfamyOf(captorFaction) / 3;
                if (id == guaranteedCaptureId) captureChance = 100;
                if (rng.Next(100) < Math.Max(0, captureChance))
                {
                    PrisonerOf[id] = captorFaction;
                    PrisonerOrigin[id] = defenderFaction;
                    PrisonerCity[id] = cityId;
                    PrisonerSinceTurn[id] = TurnCount;
                    PrisonerReleaseTurn[id] = -1;
                    string msg = L.F("log_prisoner", L.Name(o),
                        FactionName(captorFaction));
                    AddLog(msg);
                    MarriageSystem.TryQueueCaptureEvent(this,
                        captorFaction, id, defenderFaction,
                        "prisoner", rng);
                    if (captorFaction == PlayerFactionId)
                    {
                        PendingPrisoners.Add(id);
                        Alerts.Add(msg + L.Get("alert_prisoner_decide"));
                    }
                    else
                    {
                        DecidePrisonerAi(id, rng);
                    }
                    // 군주가 포로가 되면 후계자를 세웁니다
                    FactionState df;
                    if (Factions.TryGetValue(defenderFaction, out df) &&
                        df.RulerOfficerId == id)
                        ChooseSuccessor(defenderFaction, L.F("reason_prisoner", L.Name(o)));
                }
                else if (retreatTo != null)
                {
                    // 같은 세력으로 후퇴하므로 공적은 유지됩니다.
                    OfficerFaction[id] = defenderFaction;
                    OfficerCity[id] = retreatTo;
                    OfficerLoyalty[id] = 60;
                    OfficerLastActiveTurn[id] = TurnCount;
                }
                // 후퇴할 곳이 없으면 재야가 됩니다
            }
        }

        /// <summary>
        /// 판돈 대결/첩자 차단으로 장수를 포로로 잡습니다. 군주가
        /// 잡히면 후계자를 세웁니다. 플레이어 세력이 잡으면 처우
        /// 대기열에, AI 세력이 잡으면 즉시 등용/석방을 판정합니다.
        /// 플레이어 장수가 져도 같은 규칙입니다.
        /// </summary>
        public string CaptureOfficerForStakeDuel(string officerId,
            string originFaction, string captorFaction, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            Officer o;
            if (string.IsNullOrEmpty(officerId) || Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o) ||
                string.IsNullOrEmpty(captorFaction) ||
                originFaction == captorFaction)
                return null;
            if (string.IsNullOrEmpty(originFaction))
                OfficerFaction.TryGetValue(officerId, out originFaction);
            // 감옥 정원: 빈 감옥이 없으면 수감할 수 없습니다.
            // 호출 쪽은 처형/석방(순찰 체포는 석방)으로 처리합니다.
            string prisonCityId = PrisonCityWithSpaceFor(
                captorFaction, null, officerId);
            if (prisonCityId == null)
            {
                string full = L.F("log_prison_full", L.Name(o));
                AddLog(full);
                return full;
            }
            OfficerFaction.Remove(officerId);
            OfficerCity.Remove(officerId);
            OfficerLoyalty.Remove(officerId);
            OfficerFreeAgentSinceTurn.Remove(officerId);
            OfficerVisits.RemoveAll(v => v.OfficerId == officerId);
            PrisonerOf[officerId] = captorFaction;
            PrisonerOrigin[officerId] = originFaction ?? "";
            PrisonerCity[officerId] = prisonCityId;

            PrisonerSinceTurn[officerId] = TurnCount;
            PrisonerReleaseTurn[officerId] = -1;
            string msg = L.F("log_prisoner", L.Name(o),
                FactionName(captorFaction));
            AddLog(msg);
            MarriageSystem.TryQueueCaptureEvent(this, captorFaction,
                officerId, originFaction, "prisoner", rng);
            if (captorFaction == PlayerFactionId)
            {
                if (!PendingPrisoners.Contains(officerId))
                    PendingPrisoners.Add(officerId);
                Alerts.Add(msg + L.Get("alert_prisoner_decide"));
            }
            else
            {
                DecidePrisonerAi(officerId, rng);
            }
            FactionState originState;
            if (!string.IsNullOrEmpty(originFaction) &&
                Factions.TryGetValue(originFaction, out originState) &&
                originState.RulerOfficerId == officerId)
                ChooseSuccessor(originFaction,
                    L.F("reason_prisoner", L.Name(o)));
            return msg;
        }


        /// <summary>포로 기록 일괄 제거(해방·등용·처형·사망·멸망).</summary>
        public void ClearPrisoner(string officerId)
        {
            if (officerId == CustodyId) ResetCustody();
            PrisonerOf.Remove(officerId);
            PrisonerOrigin.Remove(officerId);
            PendingPrisoners.Remove(officerId);
            PrisonerCity.Remove(officerId);
            PrisonerSinceTurn.Remove(officerId);
            PrisonerReleaseTurn.Remove(officerId);
            PrisonerLastRecruitTurn.Remove(officerId);
        }

        /// <summary>수감 개월 수.</summary>
        public int PrisonMonthsOf(string officerId)
        {
            int since;
            return PrisonerSinceTurn.TryGetValue(officerId, out since)
                ? Math.Max(0, TurnCount - since) : 0;
        }

        /// <summary>도시 감옥 수감자 목록.</summary>
        public List<string> PrisonersInCity(string cityId)
        {
            var list = new List<string>();
            foreach (KeyValuePair<string, string> kv in PrisonerCity)
                if (kv.Value == cityId &&
                    PrisonerOf.ContainsKey(kv.Key)) list.Add(kv.Key);
            list.Sort();
            return list;
        }

        /// <summary>도시 감옥 정원: 도시발전도에 따라 2~12명.
        /// 발전도 0이면 2명, 50이면 7명, 100이면 12명입니다.</summary>
        public int PrisonCapacityOf(string cityId)
        {
            CityState cs;
            if (string.IsNullOrEmpty(cityId) ||
                !Cities.TryGetValue(cityId, out cs)) return 0;
            int dev = Math.Max(0, Math.Min(100, cs.Development));
            return 2 + dev / 10;
        }

        /// <summary>도시 감옥 현재 수감자 수. 처우 대기 중인
        /// 포로(PendingPrisoners)는 아직 수감이 확정되지 않아
        /// 정원 계산에서 제외합니다.</summary>
        public int PrisonOccupancyOf(string cityId,
            string excludeOfficerId = null)
        {
            int count = 0;
            foreach (KeyValuePair<string, string> kv in PrisonerCity)
                if (kv.Value == cityId &&
                    kv.Key != excludeOfficerId &&
                    PrisonerOf.ContainsKey(kv.Key) &&
                    !PendingPrisoners.Contains(kv.Key)) count++;
            return count;
        }

        public bool PrisonHasSpace(string cityId,
            string excludeOfficerId = null)
        {
            return PrisonCapacityOf(cityId) > 0 &&
                PrisonOccupancyOf(cityId, excludeOfficerId) <
                    PrisonCapacityOf(cityId);
        }

        /// <summary>수감 가능한 도시: 선호 도시 → 수도 → 발전도
        /// 높은 아군 도시 순으로 빈 감옥이 있는 곳. 전부
        /// 꽉 차면 null이라 수감할 수 없습니다.</summary>
        public string PrisonCityWithSpaceFor(string captorFaction,
            string preferredCityId = null,
            string excludeOfficerId = null)
        {
            CityState cs;
            if (!string.IsNullOrEmpty(preferredCityId) &&
                Cities.TryGetValue(preferredCityId, out cs) &&
                cs.OwnerFactionId == captorFaction &&
                PrisonHasSpace(preferredCityId, excludeOfficerId))
                return preferredCityId;
            FactionState f;
            if (Factions.TryGetValue(captorFaction, out f) &&
                f.Def != null &&
                Cities.TryGetValue(f.Def.capital_city_id, out cs) &&
                cs.OwnerFactionId == captorFaction &&
                PrisonHasSpace(f.Def.capital_city_id,
                    excludeOfficerId))
                return f.Def.capital_city_id;
            if (captorFaction == "Neutral") return null;
            string best = null;
            int bestDev = -1;
            foreach (CityState mine in CitiesOf(captorFaction))
                if (mine.Development > bestDev &&
                    PrisonHasSpace(mine.Id, excludeOfficerId))
                {
                    best = mine.Id;
                    bestDev = mine.Development;
                }
            return best;
        }

        /// <summary>이 포로를 수감할 빈 감옥이 있는지.</summary>
        public bool CanImprisonPrisoner(string officerId)
        {
            string captor;
            if (string.IsNullOrEmpty(officerId) ||
                !PrisonerOf.TryGetValue(officerId, out captor))
                return false;
            string cityId;
            PrisonerCity.TryGetValue(officerId, out cityId);
            return PrisonCityWithSpaceFor(captor, cityId,
                officerId) != null;
        }

        /// <summary>잡은 세력의 수감 도시 id. 빈 감옥이 있는
        /// 도시를 우선하고, 전부 꽉 차면 처우 대기 표시용으로
        /// 선호 도시/수도/최대 도시를 돌려줍니다(수감 자체는
        /// ImprisonOfficer가 정원 검사로 막습니다).</summary>
        public string PrisonCityFor(string captorFaction,
            string preferredCityId = null)
        {
            string withSpace = PrisonCityWithSpaceFor(
                captorFaction, preferredCityId);
            if (withSpace != null) return withSpace;
            CityState cs;
            if (!string.IsNullOrEmpty(preferredCityId) &&
                Cities.TryGetValue(preferredCityId, out cs) &&
                cs.OwnerFactionId == captorFaction)
                return preferredCityId;
            FactionState f;
            if (Factions.TryGetValue(captorFaction, out f) &&
                f.Def != null &&
                Cities.TryGetValue(f.Def.capital_city_id, out cs) &&
                cs.OwnerFactionId == captorFaction)
                return f.Def.capital_city_id;
            List<CityState> mine = CitiesOf(captorFaction);
            return mine.Count > 0 ? mine[0].Id : preferredCityId ?? "";
        }

        /// <summary>감옥 구속: 소속을 떼고 수감 도시·시작 턴·형기를
        /// 기록합니다. releaseTurn -1이면 무기한 구속이라 등용·해방·
        /// 몸값·처형·도시 함락으로만 풀립니다. 수감이 길어질수록
        /// 원한이 자연히 내려가 등용이 쉬워집니다(월간 처리).</summary>
        public string ImprisonOfficer(string officerId,
            string captorFaction, string originFaction,
            string cityId, int releaseTurn)
        {
            Officer o;
            if (string.IsNullOrEmpty(officerId) || Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o) ||
                string.IsNullOrEmpty(captorFaction)) return null;
            if (string.IsNullOrEmpty(originFaction))
                OfficerFaction.TryGetValue(officerId, out originFaction);
            // 감옥 정원: 빈 감옥이 없으면 수감할 수 없습니다.
            // 호출 쪽은 처형/석방(순찰 체포는 석방)으로 처리합니다.
            string prisonCityId = PrisonCityWithSpaceFor(
                captorFaction, cityId, officerId);
            if (prisonCityId == null)
            {
                string full = L.F("log_prison_full", L.Name(o));
                AddLog(full);
                return full;
            }
            OfficerFaction.Remove(officerId);
            OfficerCity.Remove(officerId);
            OfficerLoyalty.Remove(officerId);
            OfficerFreeAgentSinceTurn.Remove(officerId);
            OfficerVisits.RemoveAll(v => v.OfficerId == officerId);
            PrisonerOf[officerId] = captorFaction;
            PrisonerOrigin[officerId] = originFaction ?? "";
            PrisonerCity[officerId] = prisonCityId;
            PrisonerSinceTurn[officerId] = TurnCount;
            PrisonerReleaseTurn[officerId] = releaseTurn;
            PrisonerLastRecruitTurn.Remove(officerId);
            // 잡힌 원한: 수감 기간에 걸쳐 자연히 옅어집니다.
            if (!string.IsNullOrEmpty(originFaction) &&
                originFaction != captorFaction)
            {
                OfficerGrudgeFaction[officerId] = captorFaction;
                OfficerGrudge[officerId] = Math.Max(
                    GrudgeOf(officerId), 30);
            }
            CityState prisonCity;
            string cityName = Cities.TryGetValue(
                PrisonerCity[officerId], out prisonCity) &&
                prisonCity.Def != null
                ? L.Name(prisonCity.Def) : PrisonerCity[officerId];
            string msg = releaseTurn > TurnCount
                ? L.F("log_imprisoned_sentence", L.Name(o), cityName,
                    releaseTurn - TurnCount)
                : L.F("log_imprisoned", L.Name(o), cityName);
            AddLog(msg);
            return msg;
        }

        /// <summary>해방: 감옥에서 풀어 재야로 돌려보냅니다.
        /// 원래 세력과 우호도가 오르고 잡은 군주 신뢰도가 오릅니다.</summary>
        public string ReleasePrisoner(string officerId)
        {
            string captor;
            Officer o;
            if (!PrisonerOf.TryGetValue(officerId, out captor) ||
                Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o))
                return null;
            string origin;
            PrisonerOrigin.TryGetValue(officerId, out origin);
            ClearPrisoner(officerId);
            if (!string.IsNullOrEmpty(origin) && origin != captor)
                AddRelation(captor, origin, 5);
            // 관용 행위: 악명이 옅어지고 군주 신뢰도가 회복됩니다
            // (70까지만, 석방 farming 인플레이션 방지).
            ReduceExecutionInfamy(captor, 4);
            AddMercyTrust(captor, 2);
            string msg = L.F("log_prisoner_released", L.Name(o));
            AddLog(msg);
            return msg;
        }

        /// <summary>감옥 등용 요청: 플레이어/도시 무장(visitor)이
        /// 찾아가 청합니다. 방문자 매력과 수감 개월이 성공률을
        /// 올리고, 실패해도 해방되지 않고 감옥에 남습니다(월 1회).</summary>
        public string RecruitPrisonerInPrison(string officerId,
            Officer visitor, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            string captor;
            Officer o;
            if (!PrisonerOf.TryGetValue(officerId, out captor) ||
                Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o))
                return null;
            int last;
            if (PrisonerLastRecruitTurn.TryGetValue(officerId,
                    out last) && last >= TurnCount)
                return L.Get("prison_recruit_cooldown");
            PrisonerLastRecruitTurn[officerId] = TurnCount;
            int chance = PrisonerRecruitChance(captor, o, visitor);
            string origin;
            PrisonerOrigin.TryGetValue(officerId, out origin);
            if (rng.Next(100) < chance)
            {
                string familyHolder;
                int loyalty = OfficerFamilyHeldBy.TryGetValue(
                    officerId, out familyHolder) &&
                    familyHolder == captor ? 65 : 45;
                // 수감 중 등용이라 공적 절반 인정: 포로 기록을
                // 지우기 전에 합류시켜야 절반 규칙이 적용됩니다.
                JoinFaction(officerId, captor, loyalty, true);
                ClearPrisoner(officerId);
                OfficerPrisonerRecruitTurn[officerId] = TurnCount;
                if (!string.IsNullOrEmpty(origin) &&
                    origin != captor)
                    RecordBetrayal(officerId, 8,
                        "trust_reason_surrender");
                string msg = L.F("log_prisoner_join_player",
                    L.Name(o), FactionName(captor));
                AddLog(msg);
                return msg;
            }
            string refused = L.F("log_prison_recruit_refused",
                L.Name(o), PrisonMonthsOf(officerId));
            AddLog(refused);
            return refused;
        }

        /// <summary>보석금: 형기 남은 개월 비례. 소속 세력 자금으로
        /// 내면 즉시 해방되어 원래 세력으로 복귀합니다.</summary>
        public int PrisonBailAmount(string officerId)
        {
            int release;
            if (!PrisonerReleaseTurn.TryGetValue(officerId,
                    out release) || release < 0) return -1;
            return 50 + Math.Max(0, release - TurnCount) * 50;
        }

        public string PayPrisonBail(string officerId)
        {
            string captor;
            Officer o;
            int bail = PrisonBailAmount(officerId);
            if (bail < 0 ||
                !PrisonerOf.TryGetValue(officerId, out captor) ||
                Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o))
                return null;
            string origin;
            PrisonerOrigin.TryGetValue(officerId, out origin);
            FactionState payer, captorState;
            string payerId = !string.IsNullOrEmpty(origin)
                ? origin : captor;
            if (!Factions.TryGetValue(payerId, out payer) ||
                payer.Gold < bail) return null;
            payer.Gold -= bail;
            if (payerId != captor &&
                Factions.TryGetValue(captor, out captorState))
                captorState.Gold += bail;
            ClearPrisoner(officerId);
            if (!string.IsNullOrEmpty(origin) &&
                Factions.TryGetValue(origin, out payer) &&
                payer.Alive)
                JoinFaction(officerId, origin, 70);
            string msg = L.F("log_prison_bail", L.Name(o), bail);
            AddLog(msg);
            return msg;
        }

        /// <summary>월간 감옥 처리: 수감 원한 자연 하락, 형기 만료
        /// 해방, 탈옥(무력·치안), AI 감옥 등용/장기 수감 해방·몸값.
        /// 플레이어 감옥 포로는 플레이어가 직접 처우를 정합니다.</summary>
        public void ProcessMonthlyPrisoners(System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            foreach (string officerId in
                     new List<string>(PrisonerOf.Keys))
            {
                string captor;
                Officer o;
                if (!PrisonerOf.TryGetValue(officerId, out captor) ||
                    Data == null ||
                    !Data.OfficerById.TryGetValue(officerId, out o))
                    continue;
                int months = PrisonMonthsOf(officerId);
                if (officerId == CustodyId)
                {
                    AdvanceCustody(captor, months + 1);
                    continue;
                }
                // 수감 오래될수록 원한 자연 하락 → 등용 쉬워짐
                if (months > 0 && GrudgeFactionOf(officerId) == captor)
                {
                    int left = GrudgeOf(officerId) - 2;
                    if (left <= 0)
                    {
                        OfficerGrudge.Remove(officerId);
                        OfficerGrudgeFaction.Remove(officerId);
                    }
                    else OfficerGrudge[officerId] = left;
                }
                Officer captorRuler = RulerOf(captor);
                if (captorRuler != null && months > 0)
                    AddPairGrudge(officerId, captorRuler.id, -2);
                int release;
                PrisonerReleaseTurn.TryGetValue(officerId,
                    out release);
                if (release >= 0 && TurnCount + 1 >= release)
                {
                    string origin;
                    PrisonerOrigin.TryGetValue(officerId, out origin);
                    ClearPrisoner(officerId);
                    FactionState originState;
                    if (!string.IsNullOrEmpty(origin) &&
                        Factions.TryGetValue(origin, out originState) &&
                        originState.Alive)
                        JoinFaction(officerId, origin, 70);
                    string msg = L.F("log_prison_sentence_done",
                        L.Name(o));
                    AddLog(msg);
                    if (origin == PlayerFactionId ||
                        captor == PlayerFactionId) Alerts.Add(msg);
                    continue;
                }
                // 탈옥: 무력 높고 감옥 도시 치안 낮을수록
                string prisonCityId;
                PrisonerCity.TryGetValue(officerId, out prisonCityId);
                CityState prisonCity;
                int security = Cities.TryGetValue(prisonCityId ?? "",
                    out prisonCity) ? prisonCity.Security : 50;
                int escape = Math.Max(0, Math.Min(12,
                    (o.stats != null ? o.stats.might : 50) / 10 -
                    security / 12));
                if (months >= 1 && rng.Next(100) < escape)
                {
                    ClearPrisoner(officerId);
                    string msg = L.F("log_prison_escape", L.Name(o));
                    AddLog(msg);
                    if (captor == PlayerFactionId) Alerts.Add(msg);
                    continue;
                }
                if (captor == PlayerFactionId ||
                    captor == "Neutral") continue;
                // 정원 초과 수감자(도시 함락 이관 등)는 AI가
                // 처형/석방으로 정리합니다.
                string overflowCity;
                PrisonerCity.TryGetValue(officerId,
                    out overflowCity);
                if (!string.IsNullOrEmpty(overflowCity) &&
                    PrisonOccupancyOf(overflowCity) >
                        PrisonCapacityOf(overflowCity) &&
                    PrisonersInCity(overflowCity).IndexOf(
                        officerId) >=
                        PrisonCapacityOf(overflowCity))
                {
                    DecidePrisonerChoice(officerId,
                        rng.Next(100) <
                            AiPrisonerExecuteChance(captor, o)
                            ? "execute" : "release", rng);
                    continue;
                }
                // AI 감옥: 매달 등용 시도, 오래되면 해방/몸값 정리
                if (months >= 1 &&
                    rng.Next(100) < PrisonerRecruitChance(captor, o))
                {
                    string origin;
                    PrisonerOrigin.TryGetValue(officerId, out origin);
                    JoinFaction(officerId, captor, 45, true);
                    ClearPrisoner(officerId);
                    OfficerPrisonerRecruitTurn[officerId] = TurnCount;
                    if (!string.IsNullOrEmpty(origin) &&
                        origin != captor)
                        RecordBetrayal(officerId, 8,
                            "trust_reason_surrender");
                    AddLog(L.F("log_prisoner_join", L.Name(o),
                        FactionName(captor)));
                }
                else if (months >= AiPrisonerPatienceMonths(captor))
                {
                    // 장기 수감 AI 포로: 등용을 오래 시도한 뒤에야
                    // 정리합니다. 매력 높은 군주는 오래 참다 석방을
                    // 선호하고, 매력·신뢰도 낮은 군주는 처형하기도
                    // 합니다(처형 확률은 정원 초과 때의 절반).
                    if (rng.Next(100) <
                        AiPrisonerExecuteChance(captor, o) / 2)
                        DecidePrisonerChoice(officerId,
                            "execute", rng);
                    else
                    {
                        Officer aiRuler = RulerOf(captor);
                        int releaseChance = Math.Max(5, Math.Min(70,
                            30 + CharmVirtueBias(aiRuler)));
                        DecidePrisonerChoice(officerId,
                            rng.Next(100) < releaseChance
                                ? "release" : "ransom", rng);
                    }
                }
            }
        }

        /// <summary>AI가 잡은 포로 처우: 등용을 시도하고 실패하면 석방(재야).</summary>
        private void DecidePrisonerAi(string officerId, System.Random rng)
        {
            // AI도 즉시 풀지 않고 감옥에 구속합니다. 매달 등용을
            // 시도하고 6개월 넘으면 몸값/해방으로 정리합니다
            // (ProcessMonthlyPrisoners). 플레이어 장수가 잡혀도
            // 같은 규칙이라 몸값·탈옥·장기 수감 해방이 해제 조건.
            string captor;
            if (string.IsNullOrEmpty(officerId) ||
                !PrisonerOf.TryGetValue(officerId, out captor)) return;
            // 감옥이 꽉 차면 AI도 수감할 수 없어 처형/석방만
            // 고릅니다. 군주 매력이 클수록 처형 대신 석방을,
            // 신뢰도·매력이 낮을수록 처형을 고릅니다.
            Officer prisonerOfficer = null;
            if (Data != null)
                Data.OfficerById.TryGetValue(officerId,
                    out prisonerOfficer);
            if (!CanImprisonPrisoner(officerId))
            {
                DecidePrisonerChoice(officerId,
                    rng.Next(100) < AiPrisonerExecuteChance(
                        captor, prisonerOfficer)
                        ? "execute" : "release", rng);
                return;
            }
            // 매력 높은 군주는 위협 낮은 포로를 바로 석방해
            // 인심을 얻기도 합니다(PrisonerReleaseChance).
            // 위협 큰 유명 장수는 감옥에 두고 등용을 시도합니다.
            if (prisonerOfficer != null &&
                MaxStat(prisonerOfficer) < 75 &&
                rng.Next(100) < PrisonerReleaseChance(captor))
            {
                DecidePrisonerChoice(officerId, "release", rng);
                return;
            }
            if (!PrisonerCity.ContainsKey(officerId))
                PrisonerCity[officerId] = PrisonCityFor(captor);
            if (!PrisonerSinceTurn.ContainsKey(officerId))
                PrisonerSinceTurn[officerId] = TurnCount;
            if (!PrisonerReleaseTurn.ContainsKey(officerId))
                PrisonerReleaseTurn[officerId] = -1;
            Officer o;
            if (Data != null &&
                Data.OfficerById.TryGetValue(officerId, out o))
            {
                CityState pc;
                string cityName = Cities.TryGetValue(
                    PrisonerCity[officerId], out pc) && pc.Def != null
                    ? L.Name(pc.Def) : PrisonerCity[officerId];
                AddLog(L.F("log_imprisoned", L.Name(o), cityName));
            }
        }

        /// <summary>AI 포로 회유 보너스(%p). 장수 확보가 목표인
        /// 군주는 포상·선물을 써서 회유합니다(자금 200 지출).
        /// 결과 확률 자체를 공짜로 올리는 게 아니라 행위 비용입니다.
        /// 플레이어 포로 처우 확률 표시에는 적용하지 않습니다.</summary>
        public int PrisonerPersuasionBonus(string captorFaction)
        {
            if (RulerGoalOf(captorFaction) !=
                    RulerGoal.RecruitOfficers)
                return 0;
            FactionState f;
            if (!Factions.TryGetValue(captorFaction, out f) ||
                f.Gold < RewardCost + 300)
                return 0;
            f.Gold -= RewardCost;
            return 12;
        }

        /// <summary>AI 군주가 포로를 자발적으로 석방할 확률(%).
        /// 매력 0이면 0%, 50이면 2%, 100이면 27%입니다.</summary>
        public int PrisonerReleaseChance(string captorFaction)
        {
            Officer ruler = RulerOf(captorFaction);
            int bias = CharmVirtueBias(ruler);
            return Math.Max(0, Math.Min(30, 2 + bias));
        }

        /// <summary>포로 등용 성공 확률(%).</summary>
        public int PrisonerRecruitChance(string captorFaction, Officer o,
            Officer visitor = null)
        {
            if (o == null || string.IsNullOrEmpty(o.id)) return 5;
            int rulerCharm = 50;
            Officer ruler = RulerOf(captorFaction);
            if (ruler != null && ruler.stats != null) rulerCharm = ruler.stats.charm;
            string origin;
            int bonus = 0;
            FactionState of;
            if (PrisonerOrigin.TryGetValue(o.id, out origin) &&
                Factions.TryGetValue(origin, out of) && !of.Alive)
                bonus = 10; // 원래 세력이 멸망했으면 귀순하기 쉬움
            int chance = 15 + rulerCharm / 2 - MaxStat(o) / 3 + bonus;
            // 가족 인질/의탁과 가문 관계 수치는 등용 판단에 반영됩니다.
            string familyHolder;
            if (OfficerFamilyHeldBy.TryGetValue(o.id, out familyHolder) &&
                familyHolder == captorFaction)
                chance += 15 + SpyStakeDuel.FamilyBondOf(this, o.id) / 5;
            // 방출 원한이 있는 세력에는 쉽게 다시 귀순하지 않습니다.
            if (GrudgeFactionOf(o.id) == captorFaction)
                chance -= Math.Min(25, GrudgeOf(o.id) / 2);
            SkillEffects rulerEff = SkillEffectsOf(ruler);
            if (rulerEff != null) chance += rulerEff.recruit_bonus;
            SkillEffects targetEff = SkillEffectsOf(o);
            if (targetEff != null) chance -= targetEff.recruit_resist;
            chance += (NationalTrustOf(captorFaction) - 60) / 4;
            chance -= EffectiveExecutionInfamyOf(captorFaction) / 3; // 처형 악명: 회유 어려움(소프트 캡)
            chance += (60 - TrustOf(o.id)) / 5;
            // 수감 오래될수록 원한이 옅어져 등용이 쉬워집니다.
            chance += Math.Min(30, PrisonMonthsOf(o.id) * 2);
            // 감옥에 찾아간 무장의 매력이 설득에 보탬이 됩니다.
            if (visitor != null && visitor.stats != null)
                chance += (visitor.stats.charm - 50) / 5;
            return Math.Max(5, Math.Min(90, chance));
        }

        /// <summary>
        /// 플레이어의 포로 처우 선택. recruit=true면 등용 시도(실패 시 석방),
        /// false면 석방(원래 세력과 우호도 +5).
        /// </summary>
        public string DecidePrisoner(string officerId, bool recruit, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            string captor;
            if (string.IsNullOrEmpty(officerId) ||
                !PrisonerOf.TryGetValue(officerId, out captor)) return null;
            Officer o;
            if (Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o)) return null;
            string origin;
            PrisonerOrigin.TryGetValue(officerId, out origin);
            // 감옥이 꽉 찬 처우 대기 포로는 수감할 수 없어
            // 처형/석방만 가능합니다(등용 실패 시 구속 불가).
            if (recruit && PendingPrisoners.Contains(officerId) &&
                !CanImprisonPrisoner(officerId))
            {
                string full = L.F("log_prison_full_decide",
                    L.Name(o));
                AddLog(full);
                return full;
            }
            int chance = PrisonerRecruitChance(captor, o);
            string msg;
            if (recruit && ConsumeOutcome(
                    PrisonerOutcomeKey(TurnCount, officerId), chance, rng))
            {
                string familyHolder;
                int loyalty = (OfficerFamilyHeldBy.TryGetValue(officerId,
                    out familyHolder) && familyHolder == captor ? 65 : 45)
                    - EffectiveExecutionInfamyOf(captor) / 10;
                JoinFaction(officerId, captor, loyalty, true);
                ClearPrisoner(officerId);
                OfficerPrisonerRecruitTurn[officerId] = TurnCount;
                if (!string.IsNullOrEmpty(origin) &&
                    origin != captor)
                    RecordBetrayal(officerId, 8,
                        "trust_reason_surrender");
                msg = L.F("log_prisoner_join_player", L.Name(o),
                    FactionName(captor));
            }
            else if (recruit)
            {
                // 거부해도 해방되지 않고 감옥에 구속된 채 남습니다.
                // 수감이 길어지면 원한이 내려가 다시 청할 수 있습니다.
                PendingPrisoners.Remove(officerId);
                if (!PrisonerCity.ContainsKey(officerId))
                    PrisonerCity[officerId] = PrisonCityFor(captor);
                if (!PrisonerSinceTurn.ContainsKey(officerId))
                    PrisonerSinceTurn[officerId] = TurnCount;
                if (!PrisonerReleaseTurn.ContainsKey(officerId))
                    PrisonerReleaseTurn[officerId] = -1;
                PrisonerLastRecruitTurn[officerId] = TurnCount;
                msg = L.F("log_prison_recruit_refused", L.Name(o),
                    PrisonMonthsOf(officerId));
            }
            else
            {
                ClearPrisoner(officerId);
                if (!string.IsNullOrEmpty(origin))
                    AddRelation(captor, origin, 5);
                ReduceExecutionInfamy(captor, 4);
                AddMercyTrust(captor, 2); // 석방 약속 이행(70까지)
                msg = L.F("log_prisoner_released", L.Name(o));
            }
            AddLog(msg);
            return msg;
        }

        /// <summary>포로 몸값 (능력 합 비례).</summary>
        public int PrisonerRansomAmount(Officer o)
        {
            return 150 + TotalStats(o);
        }

        /// <summary>
        /// 플레이어 포로 처우 확장판: recruit/release/ransom/execute.
        /// 몸값은 원래 세력이 살아 있고 자금이 있을 때만 받고,
        /// 처형은 원래 세력과 관계·외교 신뢰가 크게 떨어집니다.
        /// </summary>
        public string DecidePrisonerChoice(string officerId, string choice,
            System.Random rng)
        {
            if (choice == "recruit" || choice == "release")
                return DecidePrisoner(officerId, choice == "recruit", rng);
            if (choice == "imprison")
            {
                // 구속: 감옥 공간에 남겨 두고 나중에 찾아가 등용
                // 요청하거나 해방·몸값·처형을 정합니다. 정원이
                // 꽉 차면 수감할 수 없어 처형/석방만 남습니다.
                string captor0;
                if (!PrisonerOf.TryGetValue(officerId, out captor0))
                    return null;
                if (!CanImprisonPrisoner(officerId))
                {
                    Officer po;
                    string full = Data != null &&
                        Data.OfficerById.TryGetValue(officerId, out po)
                        ? L.F("log_prison_full_decide", L.Name(po))
                        : L.Get("log_prison_full_decide");
                    AddLog(full);
                    return full;
                }
                string origin0;
                PrisonerOrigin.TryGetValue(officerId, out origin0);
                string city0;
                PrisonerCity.TryGetValue(officerId, out city0);
                PendingPrisoners.Remove(officerId);
                return ImprisonOfficer(officerId, captor0, origin0,
                    city0, -1);
            }
            // 처우 대기 포로인데 감옥이 꽉 차면 처형/석방만
            // 가능합니다(몸값도 불가). 이미 수감 중인 포로의
            // 몸값·해방·처형은 그대로입니다.
            if (choice == "ransom" &&
                PendingPrisoners.Contains(officerId) &&
                !CanImprisonPrisoner(officerId))
            {
                Officer po;
                string full = Data != null &&
                    Data.OfficerById.TryGetValue(officerId, out po)
                    ? L.F("log_prison_full_decide", L.Name(po))
                    : L.Get("log_prison_full_decide");
                AddLog(full);
                return full;
            }
            if (rng == null) rng = new System.Random();
            string captor;
            if (string.IsNullOrEmpty(officerId) ||
                !PrisonerOf.TryGetValue(officerId, out captor)) return null;
            Officer o;
            if (Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o)) return null;
            string origin;
            PrisonerOrigin.TryGetValue(officerId, out origin);
            ClearPrisoner(officerId);
            string msg;
            if (choice == "ransom")
            {
                FactionState captorState, originState;
                int amount = PrisonerRansomAmount(o);
                if (!string.IsNullOrEmpty(origin) &&
                    Factions.TryGetValue(origin, out originState) &&
                    originState.Alive && originState.Gold >= amount &&
                    Factions.TryGetValue(captor, out captorState))
                {
                    originState.Gold -= amount;
                    captorState.Gold += amount;
                    AddRelation(captor, origin, -3);
                    ReduceExecutionInfamy(captor, 2);
                    AddMercyTrust(captor, 1);
                    // 몸값으로 돌아온 장수는 원래 세력 수도에 복귀
                    JoinFaction(officerId, origin, 70);
                    msg = L.F("log_prisoner_ransom", L.Name(o), amount);
                }
                else
                {
                    // 몸값을 못 받아 풀어주는 것도 관용으로 봅니다.
                    if (!string.IsNullOrEmpty(origin))
                        AddRelation(captor, origin, 5);
                    ReduceExecutionInfamy(captor, 2);
                    AddMercyTrust(captor, 1);
                    msg = L.F("log_prisoner_ransom_refused", L.Name(o));
                }
            }
            else // execute
            {
                DeadOfficers.Add(officerId);
                OfficerFaction.Remove(officerId);
                OfficerCity.Remove(officerId);
                OfficerLoyalty.Remove(officerId);
                // 유명 장수 처형일수록 파장이 크지만, 이미 악명이
                // 높으면 추가 충격은 체감합니다(악명 증가폭 감소).
                // 전시 적장 처형은 동맹 배신과 달라 배신 기록으로
                // 누적되지 않고 신뢰도 회복도 막히지 않습니다.
                // 그래서 칭왕 이상 확장 세력이 가끔 처형해도
                // 신뢰도가 디플레이션으로만 가지 않고, 석방·외교
                // 같은 관용 행위와 회복으로 균형을 찾습니다.
                // 전원 처형하면 여전히 신뢰도가 무너집니다.
                int fame = MaxStat(o) >= 85 ? 6
                    : MaxStat(o) >= 70 ? 3 : 0;
                int priorInfamy = ExecutionInfamyOf(captor);
                int infamyGain = Math.Max(2,
                    (7 + fame) * (100 - priorInfamy) / 100);
                FactionState captorState;
                if (Factions.TryGetValue(captor, out captorState))
                {
                    captorState.ExecutionInfamy = Math.Min(100,
                        captorState.ExecutionInfamy + infamyGain);
                    captorState.DiplomaticTrust = Math.Max(-100,
                        captorState.DiplomaticTrust - 3 - fame / 2);
                }
                Officer execRuler = RulerOf(captor);
                if (execRuler != null)
                    AddTrust(execRuler.id, -(2 + fame / 3));
                if (!string.IsNullOrEmpty(origin))
                {
                    AddRelation(captor, origin, -15 - fame);
                    FactionState originState;
                    if (Factions.TryGetValue(origin, out originState) &&
                        originState.RulerOfficerId == officerId)
                        ChooseSuccessor(origin,
                            L.F("reason_death", L.Name(o)));
                }
                // 천하가 술렁임: 유명 장수 처형만 다른 세력에도
                // 소문이 퍼져 관계가 소폭 하락합니다.
                int rumor = fame >= 6 ? 2 : fame >= 3 ? 1 : 0;
                if (rumor > 0)
                    foreach (FactionState other in Factions.Values)
                        if (other.Alive && other.Id != captor &&
                            other.Id != origin &&
                            other.Id != "Neutral")
                            AddRelation(captor, other.Id,
                                AreAllied(captor, other.Id)
                                    ? -rumor / 2 : -rumor);
                // 아군 충성: 신뢰도 높은 장수일수록 더 반발합니다.
                int loyaltyHit = 1 +
                    EffectiveExecutionInfamyOf(captor) / 30;
                foreach (KeyValuePair<string, string> kv in
                         new List<KeyValuePair<string, string>>(
                             OfficerFaction))
                    if (kv.Value == captor &&
                        !IsPlayerOfficer(kv.Key))
                        AddLoyalty(kv.Key, -(loyaltyHit +
                            (TrustOf(kv.Key) >= 80 ? 1 : 0)));
                // 자국 민심 동요(수도는 소문이 빨라 더 큼)
                foreach (CityState cs in CitiesOf(captor))
                    cs.Morale = Math.Max(5, cs.Morale -
                        (captorState != null && captorState.Def != null &&
                         cs.Id == captorState.Def.capital_city_id
                            ? 2 : 1));
                msg = L.F("log_prisoner_executed", L.Name(o),
                    ExecutionInfamyOf(captor));
            }
            AddLog(msg);
            return msg;
        }

        /// <summary>장수를 세력에 편입하고 수도(없으면 최대 도시)에 배치합니다.</summary>
        public void JoinFaction(string officerId, string factionId, int loyalty,
            bool recruited = false)
        {
            FactionState f;
            if (string.IsNullOrEmpty(officerId) ||
                string.IsNullOrEmpty(factionId) ||
                !Factions.TryGetValue(factionId, out f) || f.Def == null) return;
            string cityId = f.Def.capital_city_id;
            CityState cap;
            if (string.IsNullOrEmpty(cityId) ||
                !Cities.TryGetValue(cityId, out cap) ||
                cap.OwnerFactionId != factionId)
            {
                List<CityState> mine = CitiesOf(factionId);
                if (mine.Count == 0) return;
                cityId = mine[0].Id;
            }
            // 포로 회유 합류는 관용·통합 행위로 악명이 옅어집니다.
            string prisonerCaptor;
            if (PrisonerOf.TryGetValue(officerId,
                    out prisonerCaptor) &&
                prisonerCaptor == factionId)
                ReduceExecutionInfamy(factionId, 2);
            ResetMeritForFaction(officerId, factionId);
            OfficerFaction[officerId] = factionId;
            OfficerCity[officerId] = cityId;
            OfficerLoyalty[officerId] = loyalty;
            OfficerLastActiveTurn[officerId] = TurnCount;
            OfficerJoinedTurn[officerId] = TurnCount;
            // 포로 회유 기록은 회유 합류 경로에서 다시 기록합니다.
            OfficerPrisonerRecruitTurn.Remove(officerId);
        }


        /// <summary>
        /// 유저가 이름·성별·탄생년도·능력치·배치 세력을 정해
        /// 신무장을 등록합니다. 남성/여성 모두 가능하며, 여성은
        /// 여성 장수 규칙을 따릅니다. 배치 세력이 비어 있거나
        /// 15세 미만이면 재야 장수로 등록되어 성년이 되면
        /// 등용 대상이 됩니다.
        /// </summary>
        public Officer RegisterCustomOfficer(string name,
            string gender, int birthYear, OfficerStats stats,
            string factionId, string portraitId = "")
        {
            if (Data == null || string.IsNullOrEmpty(
                    (name ?? "").Trim()))
                return null;
            string trimmed = name.Trim();
            if (trimmed.Length > 12)
                trimmed = trimmed.Substring(0, 12);
            string baseId = "custom_" + TurnCount + "_" +
                Data.Officers.Count;
            string id = baseId;
            int suffix = 1;
            while (Data.OfficerById.ContainsKey(id))
                id = baseId + "_" + (++suffix);
            var officer = new Officer
            {
                id = id,
                name_ko = trimmed,
                name_en = trimmed,
                name_hanja = "",
                courtesy_ko = "",
                courtesy_en = "",
                faction = factionId ?? "",
                birth = Math.Max(1, birthYear),
                death = 0,
                portrait_id = portraitId ?? "",
                stats = new OfficerStats
                {
                    leadership = ClampStat(stats != null
                        ? stats.leadership : 50),
                    might = ClampStat(stats != null
                        ? stats.might : 50),
                    intelligence = ClampStat(stats != null
                        ? stats.intelligence : 50),
                    politics = ClampStat(stats != null
                        ? stats.politics : 50),
                    charm = ClampStat(stats != null
                        ? stats.charm : 50),
                },
            };
            Data.Officers.Add(officer);
            Data.OfficerById[id] = officer;
            if (gender == "female")
                MarriageSystem.RegisterFemaleOfficer(id);
            FactionState f;
            bool placed = false;
            if (!string.IsNullOrEmpty(factionId) &&
                Factions.TryGetValue(factionId, out f) && f.Alive &&
                Year - officer.birth >= 15)
            {
                JoinFaction(id, factionId,
                    factionId == PlayerFactionId ? 80 : 70);
                placed = OfficerFaction.ContainsKey(id);
            }
            string msg = L.F("custom_officer_registered",
                L.Name(officer),
                L.Get(gender == "female"
                    ? "child_gender_female" : "child_gender_male"),
                officer.birth,
                placed ? FactionName(factionId)
                    : L.Get("custom_officer_free"));
            AddLog(msg);
            Alerts.Add(msg);
            return officer;
        }

        private static int ClampStat(int value)
        {
            return Math.Max(1, Math.Min(100, value));
        }

        // ---------- 승리 / 패배 ----------

        public const float VictoryCityRatio = 0.8f;

        /// <summary>승패가 결정됐으면 GameOver를 세우고 true 반환.</summary>
        public bool CheckGameEnd()
        {
            if (GameOver) return true;
            int total = Cities.Count;
            if (total == 0) return false;
            int mine = CitiesOf(PlayerFactionId).Count;
            if (mine == 0)
            {
                GameOver = true; PlayerWon = false;
                ResultText = L.F("result_faction_destroyed", FactionName(PlayerFactionId));
                AddLog(ResultText);
                return true;
            }
            if (mine >= total * VictoryCityRatio)
            {
                GameOver = true; PlayerWon = true;
                ResultText = mine >= total
                    ? L.Get("result_unified")
                    : L.F("result_victory_ratio", (int)(VictoryCityRatio * 100));
                AddLog(ResultText);
                return true;
            }
            foreach (FactionState f in Factions.Values)
            {
                if (f.Id == PlayerFactionId || f.Id == "Neutral" || !f.Alive) continue;
                if (CitiesOf(f.Id).Count >= total * VictoryCityRatio)
                {
                    GameOver = true; PlayerWon = false;
                    ResultText = L.F("result_rival_dominant", L.Name(f.Def));
                    AddLog(ResultText);
                    return true;
                }
            }
            return false;
        }

        public string ElapsedText()
        {
            int months = TurnCount;
            return L.F("elapsed", months / 12, months % 12);
        }

        // ---------- 외교 ----------

        public static string PairKey(string a, string b)
        {
            a = a ?? ""; b = b ?? "";
            return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
        }

        public int GetRelation(string a, string b)
        {
            int v;
            return Relations.TryGetValue(PairKey(a, b), out v) ? v : 0;
        }

        public void AddRelation(string a, string b, int delta)
        {
            if (a == b || a == "Neutral" || b == "Neutral") return;
            string key = PairKey(a, b);
            int v = Math.Max(-100, Math.Min(100, GetRelation(a, b) + delta));
            Relations[key] = v;
        }

        public string RelationLabel(string a, string b)
        {
            if (AreAllied(a, b)) return L.Get("relation_allied");
            int v = GetRelation(a, b);
            if (v >= 40) return L.Get("relation_friendly");
            if (v <= -40) return L.Get("relation_hostile");
            return L.Get("relation_neutral");
        }

        public bool AreAllied(string a, string b)
        {
            if (a == b) return false;
            return Alliances.Contains(PairKey(a, b));
        }

        /// <summary>동맹 체결/갱신. 일반 동맹 24개월, 혼인동맹
        /// 36개월 기간이 정해지고 갱신하면 만료가 연장됩니다.</summary>
        public void RegisterAlliance(string a, string b,
            bool marriage = false)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) ||
                a == b) return;
            string key = PairKey(a, b);
            bool isNew = Alliances.Add(key);
            if (marriage) MarriageAlliances.Add(key);
            if (isNew || !AllianceStartTurn.ContainsKey(key))
                AllianceStartTurn[key] = TurnCount;
            int months = MarriageAlliances.Contains(key)
                ? MarriageAllianceMonths : AllianceMonths;
            int until;
            AllianceUntilTurn.TryGetValue(key, out until);
            AllianceUntilTurn[key] = Math.Max(until,
                TurnCount + months);
            WarUntilTurn.Remove(key);
        }

        public int AllianceMonthsLeft(string a, string b)
        {
            int until;
            return AllianceUntilTurn.TryGetValue(PairKey(a, b),
                out until) ? Math.Max(0, until - TurnCount) : 0;
        }

        public void ClearAlliancePeriod(string key)
        {
            AllianceStartTurn.Remove(key);
            AllianceUntilTurn.Remove(key);
        }

        /// <summary>
        /// 동맹 기간 유지 보상: 6개월마다 양쪽 군주 신뢰도 +1,
        /// 만료까지 지키면 양쪽 +6(혼인동맹 +9)과 관계 +5를
        /// 받고 동맹이 기간 만료로 종료됩니다(파기 아님).
        /// </summary>
        public void ProcessMonthlyAlliances()
        {
            foreach (string key in new List<string>(Alliances))
            {
                string[] parts = (key ?? "").Split('|');
                if (parts.Length < 2) continue;
                int until;
                if (!AllianceUntilTurn.TryGetValue(key, out until))
                {
                    // 구버전 저장의 무기한 동맹은 지금부터 기간 부여
                    AllianceStartTurn[key] = TurnCount;
                    AllianceUntilTurn[key] = TurnCount +
                        (MarriageAlliances.Contains(key)
                            ? MarriageAllianceMonths : AllianceMonths);
                    continue;
                }
                int start;
                if (!AllianceStartTurn.TryGetValue(key, out start))
                {
                    start = until - AllianceMonths;
                    AllianceStartTurn[key] = start;
                }
                bool marriage = MarriageAlliances.Contains(key);
                Officer rulerA = RulerOf(parts[0]);
                Officer rulerB = RulerOf(parts[1]);
                if (TurnCount >= until)
                {
                    Alliances.Remove(key);
                    MarriageAlliances.Remove(key);
                    ClearAlliancePeriod(key);
                    int bonus = marriage ? 9 : 6;
                    if (rulerA != null) AddTrust(rulerA.id, bonus);
                    if (rulerB != null) AddTrust(rulerB.id, bonus);
                    // 동맹을 끝까지 지킨 약속 이행은 악명을 옅게 합니다.
                    ReduceExecutionInfamy(parts[0], 3);
                    ReduceExecutionInfamy(parts[1], 3);
                    AddRelation(parts[0], parts[1], 5);
                    string msg = L.F("log_alliance_expired",
                        FactionName(parts[0]), FactionName(parts[1]),
                        bonus);
                    AddLog(msg);
                    if (parts[0] == PlayerFactionId ||
                        parts[1] == PlayerFactionId)
                        Alerts.Add(msg);
                    continue;
                }
                int elapsed = TurnCount - start;
                if (elapsed > 0 && elapsed % 6 == 0)
                {
                    if (rulerA != null) AddTrust(rulerA.id, 1);
                    if (rulerB != null) AddTrust(rulerB.id, 1);
                }
            }
        }

        public const int GiftCost = 500;

        /// <summary>자금 선물로 우호도 +15와 호의 누적. 호의는 외교
        /// 성공률 요인으로 쌓였다가 매월 감쇠합니다(상황 관리).</summary>
        public string SendGift(string fromId, string toId)
        {
            FactionState from, to;
            if (string.IsNullOrEmpty(fromId) || string.IsNullOrEmpty(toId) ||
                !Factions.TryGetValue(fromId, out from) ||
                !Factions.TryGetValue(toId, out to) || !to.Alive) return null;
            if (from.Gold < GiftCost) return null;
            from.Gold -= GiftCost;
            AddRelation(fromId, toId, 15);
            string key = PairKey(fromId, toId);
            int goodwill;
            DiplomaticGoodwill.TryGetValue(key, out goodwill);
            DiplomaticGoodwill[key] = Math.Min(24, goodwill + 6);
            Officer giftRuler = RulerOf(fromId);
            if (giftRuler != null) AddTrust(giftRuler.id, 1);
            ReduceExecutionInfamy(fromId, 1);
            string msg = L.F("log_gift", FactionName(fromId),
                FactionName(toId), GetRelation(fromId, toId));
            AddLog(msg);
            return msg;
        }

        /// <summary>
        /// 외교 제안(동맹/불가침/강화). 성공률은 사신 능력뿐 아니라
        /// 관계·공통의 적·상대 다면전·호의 누적·불가침 신뢰 등 상황
        /// 요인으로 결정됩니다 (DiplomacyAdvisor.Evaluate).
        /// </summary>
        public string ProposeDiplomacy(string fromId, string toId,
            DiplomacyKind kind, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            DiplomacyFactors f = DiplomacyAdvisor.Evaluate(this, fromId,
                toId, kind);
            if (!f.Eligible)
            {
                string blocked = L.F(f.BlockedKey ?? "diplomacy_blocked_invalid",
                    FactionName(toId), f.RequiredRelation,
                    GetRelation(fromId, toId));
                AddLog(blocked);
                return blocked;
            }
            LastDiplomacyTurn[PairKey(fromId, toId) + "|" + (int)kind] =
                TurnCount;
            string kindName = L.Get(kind == DiplomacyKind.Alliance
                ? "diplomacy_kind_alliance"
                : kind == DiplomacyKind.NonAggression
                    ? "diplomacy_kind_nonaggression"
                    : "diplomacy_kind_peace");
            if (ConsumeOutcome(DiplomacyOutcomeKey(TurnCount, fromId,
                    toId, kind), f.Chance, rng))
            {
                string key = PairKey(fromId, toId);
                if (kind == DiplomacyKind.Alliance)
                {
                    RegisterAlliance(fromId, toId);
                    WarUntilTurn.Remove(key);
                    AddRelation(fromId, toId, 10);
                }
                else if (kind == DiplomacyKind.NonAggression)
                {
                    NonAggressionUntilTurn[key] = TurnCount +
                        DiplomacyAdvisor.NonAggressionMonths;
                    AddRelation(fromId, toId, 5);
                }
                else
                {
                    WarUntilTurn.Remove(key);
                    NonAggressionUntilTurn[key] = TurnCount +
                        DiplomacyAdvisor.PeaceNonAggressionMonths;
                    AddRelation(fromId, toId, 10);
                }
                Officer fromRuler = RulerOf(fromId);
                Officer toRuler = RulerOf(toId);
                if (fromRuler != null) AddTrust(fromRuler.id, 2);
                if (toRuler != null) AddTrust(toRuler.id, 2);
                // 외교 성공·강화는 화해 행위로 악명이 옅어집니다.
                int mercy = kind == DiplomacyKind.Peace ? 3 : 1;
                ReduceExecutionInfamy(fromId, mercy);
                ReduceExecutionInfamy(toId, mercy);
                string msg = L.F("log_diplomacy_success", FactionName(fromId),
                    FactionName(toId), kindName, f.Chance);
                AddLog(msg);
                return msg;
            }
            AddRelation(fromId, toId,
                kind == DiplomacyKind.Peace ? -2 : -5);
            string rejected = L.F("log_diplomacy_rejected",
                FactionName(toId), kindName, f.Chance);
            AddLog(rejected);
            return rejected;
        }

        /// <summary>외교 조건: 자금·쌀·명품·혼인(1=첩 측실, 2=딸 정실).</summary>
        public class DiplomacyOfferTerms
        {
            public int Gold;
            public int Rice;
            public string ItemId = "";
            public int Marriage; // 0 없음 / 1 첩 / 2 딸
            public string Signature()
            {
                return Gold + "_" + Rice + "_" + (ItemId ?? "") +
                    "_" + Marriage;
            }
        }

        public static string DiplomacyOfferOutcomeKey(int turn,
            string fromId, string toId, DiplomacyKind kind,
            DiplomacyOfferTerms offer)
        {
            return "diplomacy_offer|" + turn + "|" + fromId + "|" +
                toId + "|" + (int)kind + "|" +
                (offer != null ? offer.Signature() : "none");
        }

        /// <summary>조건 가치 점수 (1점 ≈ 수락 확률 +1%).</summary>
        public int OfferValuePoints(string fromId,
            DiplomacyOfferTerms offer)
        {
            if (offer == null) return 0;
            int points = offer.Gold / 25 + offer.Rice / 100;
            if (!string.IsNullOrEmpty(offer.ItemId))
            {
                ItemDef item = OfficerLife.ItemById(offer.ItemId);
                if (item != null)
                    points += Math.Min(60, item.Price / 25);
            }
            if (offer.Marriage > 0)
            {
                var women = MarriageSystem.UnmarriedFemaleOfficers(
                    this, fromId);
                int charm = women.Count > 0
                    ? EffectiveStat(women[0], "charm") : 40;
                points += offer.Marriage >= 2
                    ? 30 + charm / 4 : 18 + charm / 5;
            }
            return points;
        }

        /// <summary>조건을 건 제안의 수락 확률(%)과 필요 점수.
        /// 필요 점수는 수락 확률 65%에 닿는 데 부족한 만큼입니다.</summary>
        public int OfferChance(string fromId, string toId,
            DiplomacyKind kind, DiplomacyOfferTerms offer,
            out int requiredPoints, out int baseChance)
        {
            DiplomacyFactors f = DiplomacyAdvisor.Evaluate(this,
                fromId, toId, kind);
            baseChance = f.Chance;
            requiredPoints = Math.Max(0, 65 - f.Chance);
            if (!f.Eligible) return 0;
            return Math.Max(5, Math.Min(95,
                f.Chance + OfferValuePoints(fromId, offer)));
        }

        /// <summary>
        /// 돈·쌀·명품·혼인 조건을 걸고 외교 제안. 수락될 때만
        /// 조건을 지불합니다(자금·쌀 차감, 명품 양도, 혼인 성립).
        /// </summary>
        public string ProposeDiplomacyWithOffer(string fromId,
            string toId, DiplomacyKind kind, DiplomacyOfferTerms offer,
            System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            if (offer == null) offer = new DiplomacyOfferTerms();
            FactionState from, to;
            if (!Factions.TryGetValue(fromId, out from) ||
                !Factions.TryGetValue(toId, out to) || !to.Alive)
                return null;
            if (from.Gold < offer.Gold ||
                RiceStockOf(fromId) < offer.Rice) return null;
            Officer ruler = RulerOf(fromId);
            if (!string.IsNullOrEmpty(offer.ItemId) &&
                (ruler == null ||
                 !OfficerLife.Owns(this, ruler.id, offer.ItemId)))
                return null;
            if (offer.Marriage > 0 &&
                MarriageSystem.UnmarriedFemaleOfficers(this, fromId)
                    .Count == 0)
                return null;
            DiplomacyFactors f = DiplomacyAdvisor.Evaluate(this,
                fromId, toId, kind);
            if (!f.Eligible)
            {
                string blocked = L.F(
                    f.BlockedKey ?? "diplomacy_blocked_invalid",
                    FactionName(toId), f.RequiredRelation,
                    GetRelation(fromId, toId));
                AddLog(blocked);
                return blocked;
            }
            int required, baseChance;
            int chance = OfferChance(fromId, toId, kind, offer,
                out required, out baseChance);
            LastDiplomacyTurn[PairKey(fromId, toId) + "|" + (int)kind] =
                TurnCount;
            string kindName = L.Get(kind == DiplomacyKind.Alliance
                ? "diplomacy_kind_alliance"
                : kind == DiplomacyKind.NonAggression
                    ? "diplomacy_kind_nonaggression"
                    : "diplomacy_kind_peace");
            bool accepted = ConsumeOutcome(
                DiplomacyOfferOutcomeKey(TurnCount, fromId, toId, kind,
                    offer), chance, rng);
            if (!accepted)
            {
                AddRelation(fromId, toId,
                    kind == DiplomacyKind.Peace ? -2 : -5);
                string rejected = L.F("log_diplomacy_rejected",
                    FactionName(toId), kindName, chance);
                AddLog(rejected);
                return rejected;
            }
            // 조건 지불
            from.Gold -= offer.Gold;
            to.Gold += offer.Gold;
            from.RiceDelta -= offer.Rice;
            to.RiceDelta += offer.Rice;
            Officer targetRuler = RulerOf(toId);
            if (!string.IsNullOrEmpty(offer.ItemId) && ruler != null &&
                targetRuler != null)
            {
                HashSet<string> fromSet, toSet;
                if (OfficerItems.TryGetValue(ruler.id, out fromSet))
                    fromSet.Remove(offer.ItemId);
                if (!OfficerItems.TryGetValue(targetRuler.id, out toSet))
                {
                    toSet = new HashSet<string>();
                    OfficerItems[targetRuler.id] = toSet;
                }
                toSet.Add(offer.ItemId);
            }
            if (offer.Marriage > 0)
                MarriageSystem.ApplyOfferMarriage(this, fromId, toId,
                    offer.Marriage >= 2 ? "primary" : "secondary");
            string key = PairKey(fromId, toId);
            if (kind == DiplomacyKind.Alliance)
            {
                RegisterAlliance(fromId, toId, offer.Marriage > 0);
                WarUntilTurn.Remove(key);
                AddRelation(fromId, toId, 10);
            }
            else if (kind == DiplomacyKind.NonAggression)
            {
                NonAggressionUntilTurn[key] = TurnCount +
                    DiplomacyAdvisor.NonAggressionMonths;
                AddRelation(fromId, toId, 5);
            }
            else
            {
                WarUntilTurn.Remove(key);
                NonAggressionUntilTurn[key] = TurnCount +
                    DiplomacyAdvisor.PeaceNonAggressionMonths;
                AddRelation(fromId, toId, 10);
            }
            Officer offerFromRuler = RulerOf(fromId);
            Officer offerToRuler = RulerOf(toId);
            if (offerFromRuler != null) AddTrust(offerFromRuler.id, 2);
            if (offerToRuler != null) AddTrust(offerToRuler.id, 2);
            string msg = L.F("log_diplomacy_success", FactionName(fromId),
                FactionName(toId), kindName, chance);
            AddLog(msg);
            return msg;
        }

        /// <summary>동맹 제안 (기존 호출 호환).</summary>
        public string ProposeAlliance(string fromId, string toId,
            System.Random rng)
        {
            return ProposeDiplomacy(fromId, toId, DiplomacyKind.Alliance,
                rng);
        }

        public string BreakAlliance(string fromId, string toId)
        {
            string key = PairKey(fromId, toId);
            if (!Alliances.Remove(key)) return null;
            bool marriage = MarriageAlliances.Remove(key);
            int untilTurn;
            int remaining = AllianceUntilTurn.TryGetValue(key,
                out untilTurn)
                ? Math.Max(0, untilTurn - TurnCount) : 0;
            ClearAlliancePeriod(key);
            AddRelation(fromId, toId, marriage ? -45 : -30);
            DiplomaticGoodwill.Remove(key);
            // 파기 기록: 12개월 안에 공격하면 동맹 배신으로
            // 전 세력 적대감과 신뢰도 하락이 발생합니다.
            BrokenAllianceRecord[key] = fromId + "|" + TurnCount +
                (marriage ? "|m" : "");
            Officer breakRuler = RulerOf(fromId);
            if (breakRuler != null)
            {
                // 기간 만료 전 조기 파기: 남은 기간이 길수록
                // 신뢰도 패널티가 커집니다(일반 최대 +12,
                // 혼인동맹 최대 +18 추가).
                int earlyPenalty = remaining <= 0 ? 0 : marriage
                    ? Math.Min(18, (remaining * 2 + 2) / 3)
                    : Math.Min(12, (remaining + 1) / 2);
                RecordBetrayal(breakRuler.id,
                    (marriage ? 14 : 8) + earlyPenalty,
                    "trust_reason_break_alliance");
            }
            string msg = L.F(marriage
                    ? "log_marriage_alliance_broken"
                    : "log_alliance_broken",
                FactionName(fromId), FactionName(toId));
            if (remaining > 0)
                msg += " " + L.F("log_alliance_broken_early",
                    remaining);
            AddLog(msg);
            Alerts.Add(msg);
            return msg;
        }

        public bool IsMarriageAlliance(string a, string b)
        {
            return MarriageAlliances.Contains(PairKey(a, b));
        }

        /// <summary>
        /// 동맹 배신 처벌: 동맹(혼인동맹 포함)을 파기한 뒤 12개월
        /// 안에 옛 동맹을 공격하면 모든 군웅에게 적대감이 생기고
        /// 외교 신뢰도가 크게 떨어집니다.
        /// </summary>
        public void ApplyAllianceBetrayalIfAny(string attackerId,
            string defenderId)
        {
            string key = PairKey(attackerId, defenderId);
            string record;
            if (!BrokenAllianceRecord.TryGetValue(key, out record))
                return;
            string[] parts = (record ?? "").Split('|');
            int brokenTurn;
            if (parts.Length < 2 || parts[0] != attackerId ||
                !int.TryParse(parts[1], out brokenTurn) ||
                TurnCount - brokenTurn > 12)
                return;
            bool marriage = parts.Length > 2 && parts[2] == "m";
            BrokenAllianceRecord.Remove(key);
            FactionState attacker;
            if (Factions.TryGetValue(attackerId, out attacker))
                attacker.DiplomaticTrust = Math.Max(-100,
                    attacker.DiplomaticTrust - (marriage ? 40 : 30));
            Officer betrayRuler = RulerOf(attackerId);
            if (betrayRuler != null)
                RecordBetrayal(betrayRuler.id, marriage ? 35 : 25,
                    "trust_reason_alliance_betrayal");
            foreach (FactionState other in Factions.Values)
            {
                if (other.Id == attackerId || other.Id == "Neutral" ||
                    !other.Alive) continue;
                AddRelation(attackerId, other.Id,
                    other.Id == defenderId
                        ? (marriage ? -50 : -40)
                        : (marriage ? -20 : -15));
            }
            string msg = L.F("log_alliance_betrayal",
                FactionName(attackerId), FactionName(defenderId));
            AddLog(msg);
            Alerts.Add(msg);
        }

        // ---------- 칭왕 / 칭제 ----------

        public int ProvinceCountOf(string factionId)
        {
            var provinces = new HashSet<string>();
            foreach (CityState cs in CitiesOf(factionId))
                if (cs.Def != null &&
                    !string.IsNullOrEmpty(cs.Def.province))
                    provinces.Add(cs.Def.province);
            return provinces.Count;
        }

        /// <summary>칭왕 조건: 도시 3개 또는 두 주에 걸친 도시 2개.</summary>
        public bool CanClaimKing(string factionId)
        {
            FactionState f;
            return Factions.TryGetValue(factionId, out f) && f.Alive &&
                   f.TitleRank < 1 &&
                   (CitiesOf(factionId).Count >= 3 || ProvinceCountOf(factionId) >= 2);
        }

        public bool HasSealOrAbdication(string factionId)
        {
            FactionState f;
            if (!Factions.TryGetValue(factionId, out f)) return false;
            if (f.HasImperialSeal || f.AbdicationGranted) return true;
            Officer ruler = RulerOf(factionId);
            return ruler != null &&
                   OfficerLife.Owns(this, ruler.id, "chuanguo_yuxi");
        }

        /// <summary>
        /// 칭제 조건: 전구옥새 보유 또는 선양 이벤트 명분이 있어야
        /// 하며, 도시 두 개 이상을 보유해야 합니다.
        /// </summary>
        public bool CanClaimEmperor(string factionId)
        {
            FactionState f;
            return Factions.TryGetValue(factionId, out f) && f.Alive &&
                   f.TitleRank < 2 &&
                   CitiesOf(factionId).Count >= 2 &&
                   HasSealOrAbdication(factionId);
        }

        public string TitleName(string factionId)
        {
            FactionState f;
            int rank = Factions.TryGetValue(factionId, out f)
                ? f.TitleRank : 0;
            return L.Get(rank >= 2 ? "title_emperor"
                : rank == 1 ? "title_king" : "title_warlord");
        }

        public string ClaimKing(string factionId)
        {
            if (!CanClaimKing(factionId)) return null;
            FactionState f = Factions[factionId];
            f.TitleRank = 1;
            foreach (KeyValuePair<string, string> kv in OfficerFaction)
                if (kv.Value == factionId &&
                    !DeadOfficers.Contains(kv.Key))
                    AddLoyalty(kv.Key, 5);
            foreach (CityState cs in CitiesOf(factionId))
                cs.Morale = Math.Min(100, cs.Morale + 3);
            // 반발: 다른 제후들과 관계 하락 (왕·황제는 더 크게)
            foreach (FactionState other in Factions.Values)
            {
                if (other.Id == factionId || other.Id == "Neutral" ||
                    !other.Alive) continue;
                AddRelation(factionId, other.Id,
                    other.TitleRank >= 1 ? -15 : -8);
            }
            Officer ruler = RulerOf(factionId);
            string msg = L.F("log_claim_king",
                ruler != null ? L.Name(ruler) : FactionName(factionId),
                FactionName(factionId), ProvinceCountOf(factionId));
            AddLog(msg);
            Alerts.Add(msg);
            return msg;
        }

        public string ClaimEmperor(string factionId)
        {
            if (!CanClaimEmperor(factionId)) return null;
            FactionState f = Factions[factionId];
            bool bySeal = f.HasImperialSeal ||
                (RulerOf(factionId) != null &&
                 OfficerLife.Owns(this, RulerOf(factionId).id,
                     "chuanguo_yuxi"));
            f.TitleRank = 2;
            foreach (KeyValuePair<string, string> kv in OfficerFaction)
                if (kv.Value == factionId &&
                    !DeadOfficers.Contains(kv.Key))
                    AddLoyalty(kv.Key, 8);
            foreach (CityState cs in CitiesOf(factionId))
                cs.Morale = Math.Min(100, cs.Morale + 5);
            // 반발: 명분 없는 칭제는 전 세력 적대와 전쟁 명분 제공
            f.DiplomaticTrust = Math.Max(-100,
                f.DiplomaticTrust - (bySeal && !f.AbdicationGranted
                    ? 15 : 5));
            foreach (FactionState other in Factions.Values)
            {
                if (other.Id == factionId || other.Id == "Neutral" ||
                    !other.Alive) continue;
                AddRelation(factionId, other.Id,
                    other.TitleRank >= 2 ? -30
                    : other.TitleRank == 1 ? -20 : -15);
            }
            Officer ruler = RulerOf(factionId);
            string msg = L.F(bySeal && !f.AbdicationGranted
                    ? "log_claim_emperor_seal"
                    : "log_claim_emperor_abdication",
                ruler != null ? L.Name(ruler) : FactionName(factionId),
                FactionName(factionId));
            AddLog(msg);
            Alerts.Add(msg);
            return msg;
        }

        /// <summary>AI 칭왕/칭제 월말 판정.</summary>
        public void ProcessAiTitles(System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            foreach (FactionState f in
                     new List<FactionState>(Factions.Values))
            {
                if (!f.Alive || f.IsPlayer || f.Id == "Neutral")
                    continue;
                // 장수가 도시 대비 포화돼 확장이 목표인 군주는
                // 칭왕을 서두르고, 왕이 된 뒤에는 황제가 목표라
                // 칭제 판정도 더 자주 시도합니다.
                bool saturated = OfficerCountOf(f.Id) >=
                    Math.Max(1, CitiesOf(f.Id).Count) * 2;
                if (CanClaimEmperor(f.Id) &&
                    rng.NextDouble() < (f.TitleRank >= 1 ? 0.35 : 0.20))
                    ClaimEmperor(f.Id);
                else if (CanClaimKing(f.Id) &&
                         rng.NextDouble() < (saturated ? 0.25 : 0.10))
                    ClaimKing(f.Id);
            }
        }

        // ---------- 등용 ----------

        /// <summary>현재 연도에 살아 있고 어느 세력에도 속하지 않은 재야 장수.</summary>
        public List<Officer> FreeOfficers()
        {
            List<Officer> result = new List<Officer>();
            if (Data == null || Data.Officers == null) return result;
            foreach (Officer o in Data.Officers)
            {
                if (o == null || string.IsNullOrEmpty(o.id)) continue;
                if (OfficerFaction.ContainsKey(o.id)) continue;
                if (DeadOfficers.Contains(o.id) || PrisonerOf.ContainsKey(o.id))
                    continue;
                if (!IsAliveIn(o, Year)) continue;
                result.Add(o);
            }
            result.Sort((a, b) => TotalStats(b).CompareTo(TotalStats(a)));
            return result;
        }

        public static int TotalStats(Officer o)
        {
            if (o == null || o.stats == null) return 0;
            return o.stats.leadership + o.stats.might + o.stats.intelligence +
                   o.stats.politics + o.stats.charm;
        }

        public static int MaxStat(Officer o)
        {
            if (o == null || o.stats == null) return 50;
            int m = o.stats.leadership;
            m = Math.Max(m, o.stats.might);
            m = Math.Max(m, o.stats.intelligence);
            m = Math.Max(m, o.stats.politics);
            return Math.Max(m, o.stats.charm);
        }

        public int RecruitCost(Officer o)
        {
            return 200 + MaxStat(o) * 5;
        }

        /// <summary>
        /// 세력별 영입 비용. FA 장수는 원한 대상과 적대적인 세력에는
        /// 싸게, 원한 대상 세력에는 비싸게 제시됩니다.
        /// </summary>
        public int RecruitCostFor(string factionId, Officer o)
        {
            int cost = RecruitCost(o);
            if (o == null || !IsFreeAgent(o.id)) return cost;
            string grudgeTarget = GrudgeFactionOf(o.id);
            if (string.IsNullOrEmpty(grudgeTarget)) return cost;
            if (grudgeTarget == factionId) return cost * 2;
            if (DiplomacyAdvisor.AtWar(this, factionId, grudgeTarget))
                return cost * 7 / 10;
            if (GetRelation(factionId, grudgeTarget) <= -40)
                return cost * 85 / 100;
            if (AreAllied(factionId, grudgeTarget))
                return cost * 13 / 10;
            return cost;
        }

        /// <summary>등용 성공 확률(%). 군주 매력이 높고 장수가 평범할수록, 자금을 쓸수록 상승.</summary>
        public int RecruitChance(string factionId, Officer o, int goldSpend)
        {
            int rulerCharm = 50;
            Officer ruler = RulerOf(factionId);
            if (ruler != null && ruler.stats != null)
                rulerCharm = ruler.stats.charm;
            int chance = 25 + rulerCharm / 2 - MaxStat(o) / 3 + goldSpend / 50;
            if (o != null && IsFreeAgent(o.id))
            {
                string grudgeTarget = GrudgeFactionOf(o.id);
                if (!string.IsNullOrEmpty(grudgeTarget))
                {
                    if (grudgeTarget == factionId)
                    {
                        // 원한이 크면 아예 가지 않습니다.
                        if (GrudgeOf(o.id) >= 30) return 0;
                        chance -= Math.Min(30, GrudgeOf(o.id));
                    }
                    else if (DiplomacyAdvisor.AtWar(this, factionId,
                                 grudgeTarget))
                        chance += 20; // 적대 세력에는 유리하게 의탁
                    else if (GetRelation(factionId, grudgeTarget) <= -40)
                        chance += 10;
                    else if (AreAllied(factionId, grudgeTarget))
                        chance -= 15;
                    else if (DiplomacyAdvisor.HasNonAggression(this,
                                 factionId, grudgeTarget))
                        chance -= 8;
                }
            }
            else if (o != null && GrudgeFactionOf(o.id) == factionId)
                chance -= Math.Min(25, GrudgeOf(o.id) / 2);
            SkillEffects rulerEff = SkillEffectsOf(ruler);
            if (rulerEff != null) chance += rulerEff.recruit_bonus;
            SkillEffects targetEff = SkillEffectsOf(o);
            if (targetEff != null) chance -= targetEff.recruit_resist;
            // 신뢰도: 믿을 만한 군주/국가에는 장수가 오려 하고,
            // 신뢰도 낮은 장수는 쉽게 넘어오지만 충성은 낮습니다.
            chance += (NationalTrustOf(factionId) - 60) / 4;
            chance -= EffectiveExecutionInfamyOf(factionId) / 4; // 처형 악명: 등용 꺼림(소프트 캡)
            if (o != null) chance += (60 - TrustOf(o.id)) / 5;
            return Math.Max(5, Math.Min(90, chance));
        }

        /// <summary>재야 장수 등용 시도. 비용을 지출하고 성공 시 수도(없으면 최대 도시)에 배치.</summary>
        public string TryRecruit(string factionId, string officerId, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            Officer o;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(officerId) || Data == null ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive) return null;
            if (!Data.OfficerById.TryGetValue(officerId, out o)) return null;
            if (OfficerFaction.ContainsKey(officerId) ||
                PrisonerOf.ContainsKey(officerId)) return null;
            if (CitiesOf(factionId).Count == 0) return null;
            int cost = RecruitCostFor(factionId, o);
            if (f.Gold < cost) return null;
            int chance = RecruitChance(factionId, o, cost);
            if (chance <= 0)
            {
                string refused = L.F("log_fa_refused_grudge", L.Name(o),
                    FactionName(factionId));
                AddLog(refused);
                return refused;
            }
            f.Gold -= cost;
            if (ConsumeOutcome(RecruitOutcomeKey(TurnCount, officerId),
                    chance, rng))
            {
                bool wasFreeAgent = IsFreeAgent(officerId);
                int loyalty = 60;
                string grudgeTarget = GrudgeFactionOf(officerId);
                if (wasFreeAgent && !string.IsNullOrEmpty(grudgeTarget))
                {
                    if (DiplomacyAdvisor.AtWar(this, factionId,
                            grudgeTarget)) loyalty += 15;
                    else if (AreAllied(factionId, grudgeTarget))
                        loyalty -= 15;
                }
                loyalty += (TrustOf(officerId) - 60) / 4;
                OfficerFreeAgentSinceTurn.Remove(officerId);
                JoinFaction(officerId, factionId,
                    Math.Max(20, Math.Min(90, loyalty)), true);
                string cityId;
                if (!OfficerCity.TryGetValue(officerId, out cityId) ||
                    !Cities.ContainsKey(cityId))
                    return null;
                string msg = wasFreeAgent
                    ? L.F("log_fa_signed", L.Name(o),
                        FactionName(factionId), cost)
                    : L.F("log_recruited", L.Name(o),
                        FactionName(factionId),
                        L.Name(Cities[cityId].Def));
                AddLog(msg);
                return msg;
            }
            string fail = L.F("log_recruit_fail", L.Name(o), cost);
            AddLog(fail);
            return fail;
        }

        // ---------- 충성도 / 나이 ----------

        public readonly Dictionary<string,int> UnpaidMonths=new Dictionary<string,int>();

        public void RecordPay(string id,int due,int paid)
        {
            if(paid>=due || !OfficerFaction.TryGetValue(id,out var owner) ||
                IsPlayerOfficer(id) || Factions[owner].RulerOfficerId==id){
                UnpaidMonths.Remove(id);
                return;
            }
            UnpaidMonths.TryGetValue(id,out int months);
            UnpaidMonths[id]=Math.Min(12,months+1);
            AddLoyalty(id,-((due-paid)*10+due-1)/due);
        }

        // Resolve moves after all payrolls so a transfer cannot collect twice.
        public void ResolveUnpaidOfficers(System.Random rng)
        {
            foreach(string id in new List<string>(UnpaidMonths.Keys)){
                if(!OfficerFaction.TryGetValue(id,out var owner) || !Factions.TryGetValue(owner,out var f)
                    || !f.Alive || DeadOfficers.Contains(id) || PrisonerOf.ContainsKey(id)
                    || IsPlayerOfficer(id) || f.RulerOfficerId==id){
                    UnpaidMonths.Remove(id);
                    continue;
                }
                int months=UnpaidMonths[id];
                if(months<3 || LoyaltyOf(id)>=60 || IsOfficerAway(id) ||
                    Travelling(id) || !Data.OfficerById.TryGetValue(id,out var officer))continue;
                int chance=Math.Min(50,5*(months-2)+(60-LoyaltyOf(id))/3);
                if(MarriageSystem.HasInLawInFaction(this,id,owner))chance/=2;
                if(rng.Next(100)>=chance)continue;
                string target=null;
                if(rng.Next(2)==0){
                    var choices=new List<string>();
                    foreach(var other in Factions.Values)
                        if(other.Alive && other.Id!="Neutral" && other.Id!=owner && other.Gold>=1000 &&
                            CityAccounts.Capital(this,other.Id)!=null && !DiplomacyAdvisor.AtWar(this,owner,other.Id))
                            choices.Add(other.Id);
                    if(choices.Count>0)target=choices[rng.Next(choices.Count)];
                }
                ClearDepartingOfficer(id,f);
                if(target==null){
                    OfficerFaction.Remove(id);
                    OfficerCity.Remove(id);
                    OfficerLoyalty.Remove(id);
                }else JoinFaction(id,target,60,true);
                string to=target==null?(L.IsEnglish?"Free agent":"재야"):FactionName(target);
                string msg=(L.IsEnglish?"Unpaid for ":"녹봉 부족 ")+months+
                    (L.IsEnglish?" months · ":"개월 · ")+L.Name(officer)+" · "+FactionName(owner)+" → "+to;
                AddLog(msg);
                if(owner==PlayerFactionId || target==PlayerFactionId)Alerts.Add(msg);
            }
        }

        void ClearDepartingOfficer(string id,FactionState f)
        {
            UnpaidMonths.Remove(id);
            if(f.StrategistOfficerId==id)f.StrategistOfficerId="";
            f.AdvisorOfficerIds?.Remove(id);
            OfficerVisits.RemoveAll(v=>v.OfficerId==id);
            foreach(var city in CitiesOf(f.Id)){
                if(city.AutoOfficerId==id)city.AutoOfficerId="";
                if(city.CommandOfficerIds!=null)
                    for(int i=0;i<city.CommandOfficerIds.Length;i++)
                        if(city.CommandOfficerIds[i]==id)city.CommandOfficerIds[i]="";
            }
        }

        public int LoyaltyOf(string officerId)
        {
            int v;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerLoyalty.TryGetValue(officerId, out v) ? v : 0;
        }

        public void AddLoyalty(string officerId, int delta)
        {
            if (string.IsNullOrEmpty(officerId) ||
                !OfficerFaction.ContainsKey(officerId)) return;
            string factionId = OfficerFaction[officerId];
            FactionState f;
            if (IsPlayerOfficer(officerId) ||
                (Factions.TryGetValue(factionId, out f) &&
                 f.RulerOfficerId == officerId))
            {
                OfficerLoyalty[officerId] = 100;
                return;
            }
            OfficerLoyalty[officerId] =
                Math.Max(0, Math.Min(100, LoyaltyOf(officerId) + delta));
        }



        // ---------- 신뢰도 ----------
        // 장수 개인 신뢰도 0~100. 배신을 반복하면 떨어지고
        // 약속 이행·시간으로 회복됩니다. 군주 신뢰도는 국가
        // 신뢰도로 이어져 외교 수락, 상인·민심, 약탈 경향에
        // 영향을 줍니다.

        private static readonly Dictionary<string, int>
            HistoricalTrust = new Dictionary<string, int>
        {
            // 역사적 배신자/변절자: 초기 신뢰도 낮음
            { "lu_bu", 15 }, { "meng_da", 25 }, { "mi_fang", 30 },
            { "dong_zhuo", 25 }, { "li_ru", 35 }, { "yuan_shu", 35 },
            { "zhang_miao", 35 }, { "sima_yi", 40 },
            { "zhong_hui", 35 }, { "wei_yan", 45 },
            { "jia_xu", 45 }, { "cao_cao", 45 },
            { "hou_cheng", 40 }, { "song_xian", 40 },
            { "wei_xu", 40 }, { "chen_gong", 50 },
            // 의리/충절로 이름난 장수: 초기 신뢰도 높음
            { "liu_bei", 85 }, { "guan_yu", 95 },
            { "zhao_yun", 95 }, { "zhuge_liang", 95 },
            { "zhang_fei", 85 }, { "huang_zhong", 85 },
            { "taishi_ci", 85 }, { "lu_su", 85 },
            { "xun_yu", 85 }, { "pang_de", 85 },
            { "gao_shun", 85 }, { "xu_shu", 80 },
            { "sun_ce", 75 }, { "zhou_yu", 80 },
            { "lu_xun", 80 }, { "sun_quan", 70 },
            { "kong_rong", 80 }, { "tao_qian", 75 },
        };

        public static int InitialTrustOf(Officer o)
        {
            if (o == null) return 60;
            int v;
            if (HistoricalTrust.TryGetValue(o.id ?? "", out v))
                return v;
            int charm = o.stats != null ? o.stats.charm : 50;
            return Math.Max(40, Math.Min(75,
                55 + (charm - 50) / 5));
        }

        public int TrustOf(string officerId)
        {
            if (string.IsNullOrEmpty(officerId)) return 60;
            int v;
            if (OfficerTrust.TryGetValue(officerId, out v))
                return Math.Max(0, Math.Min(100, v));
            Officer o;
            return Data != null &&
                   Data.OfficerById.TryGetValue(officerId, out o)
                ? InitialTrustOf(o) : 60;
        }

        /// <summary>
        /// 매력 성향 보정(%p): 매력이 높을수록 신뢰도를 올리는
        /// 결정을 많이 하고, 낮으면 반대입니다. 매력 0=-25,
        /// 50=0, 100=+25입니다.
        /// </summary>
        public static int CharmVirtueBias(Officer o)
        {
            int charm = o != null && o.stats != null
                ? o.stats.charm : 50;
            return (Math.Max(0, Math.Min(100, charm)) - 50) / 2;
        }

        public int CharmVirtueBiasOf(string officerId)
        {
            Officer o;
            return Data != null && !string.IsNullOrEmpty(officerId) &&
                   Data.OfficerById.TryGetValue(officerId, out o)
                ? CharmVirtueBias(o) : 0;
        }

        private static int WeightedCharmBias(Officer ruler,
            Officer commander)
        {
            if (ruler == null) return CharmVirtueBias(commander);
            if (commander == null || commander.id == ruler.id)
                return CharmVirtueBias(ruler);
            return (CharmVirtueBias(ruler) * 2 +
                    CharmVirtueBias(commander)) / 3;
        }

        public int BetrayalsOf(string officerId)
        {
            int v;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerBetrayals.TryGetValue(officerId, out v)
                ? v : 0;
        }

        public string TrustLevelName(string officerId)
        {
            int t = TrustOf(officerId);
            return L.Get(t >= 80 ? "trust_level_high"
                : t >= 60 ? "trust_level_normal"
                : t >= 40 ? "trust_level_low"
                : t >= 20 ? "trust_level_bad"
                : "trust_level_none");
        }

        public int AddTrust(string officerId, int delta)
        {
            if (string.IsNullOrEmpty(officerId)) return 60;
            int value = Math.Max(0, Math.Min(100,
                TrustOf(officerId) + delta));
            OfficerTrust[officerId] = value;
            return value;
        }

        /// <summary>
        /// 배신 기록: 횟수가 쌓일수록 신뢰도가 더 크게 떨어지고,
        /// 군주의 배신은 국가 외교 신뢰도도 함께 깎습니다.
        /// </summary>
        public int RecordBetrayal(string officerId, int severity,
            string reasonKey)
        {
            if (string.IsNullOrEmpty(officerId)) return 60;
            int count = BetrayalsOf(officerId) + 1;
            OfficerBetrayals[officerId] = count;
            OfficerLastBetrayalTurn[officerId] = TurnCount;
            int value = AddTrust(officerId,
                -(severity + Math.Min(10, (count - 1) * 2)));
            string factionId;
            FactionState f;
            if (OfficerFaction.TryGetValue(officerId,
                    out factionId) &&
                Factions.TryGetValue(factionId, out f) &&
                f.RulerOfficerId == officerId)
                f.DiplomaticTrust = Math.Max(-100,
                    f.DiplomaticTrust - severity / 2);
            Officer o;
            if (Data != null &&
                Data.OfficerById.TryGetValue(officerId, out o))
                AddLog(L.F("log_trust_betrayal", L.Name(o),
                    L.Get(reasonKey ?? "trust_reason_betrayal"),
                    count, value));
            return value;
        }

        /// <summary>
        /// 국가 신뢰도 0~100: 군주 개인 신뢰도가 중심이고
        /// 외교 배신 누적(DiplomaticTrust 음수)이 더해집니다.
        /// 여포가 군주면 약 30, 유비면 약 77 수준입니다.
        /// </summary>
        /// <summary>처형 악명 0~100.</summary>
        public int ExecutionInfamyOf(string factionId)
        {
            FactionState f;
            return !string.IsNullOrEmpty(factionId) &&
                   Factions.TryGetValue(factionId, out f)
                ? Math.Max(0, Math.Min(100, f.ExecutionInfamy)) : 0;
        }

        /// <summary>불이익 계산용 유효 악명: 30까지는 그대로,
        /// 초과분은 1/3만 반영되는 소프트 캡(최대 약 53)이라
        /// 국가 신뢰도·등용·회유·포획 불이익에 상한이 있습니다.
        /// 악명이 극단까지 쌓여도 무조건 석방만 하게 되지 않고,
        /// 칭왕 이상 확장 세력의 신뢰도가 끝없이 떨어지지
        /// 않습니다.</summary>
        public int EffectiveExecutionInfamyOf(string factionId)
        {
            int raw = ExecutionInfamyOf(factionId);
            return raw <= 30 ? raw : 30 + (raw - 30) / 3;
        }

        /// <summary>관용·화해 행위로 처형 악명을 줄입니다.</summary>
        public void ReduceExecutionInfamy(string factionId, int amount)
        {
            FactionState f;
            if (amount <= 0 || string.IsNullOrEmpty(factionId) ||
                !Factions.TryGetValue(factionId, out f)) return;
            f.ExecutionInfamy = Math.Max(0,
                f.ExecutionInfamy - amount);
        }

        /// <summary>석방·몸값 같은 관용 행위의 군주 신뢰도 회복.
        /// 70까지만 올라 석방 farming으로 신뢰도 100을 만들 수
        /// 없습니다(고신뢰 군주의 프리미엄은 처형하면 깎입니다).</summary>
        public void AddMercyTrust(string factionId, int amount)
        {
            Officer ruler = RulerOf(factionId);
            if (ruler == null || amount <= 0) return;
            int trust = TrustOf(ruler.id);
            if (trust < 70)
                AddTrust(ruler.id, Math.Min(amount, 70 - trust));
        }

        /// <summary>AI가 포로를 처형할 확률(%). 군주 매력이 클수록
        /// 처형 대신 감옥 수감·석방을 고르고(매력 80+ 상한),
        /// 신뢰도·매력이 낮을수록, 포로가 유명·위협적일수록
        /// (최고능력 70+/85+, 원래 군주), 칭왕 이상 확장 중
        /// 유명 적장일수록 처형 쪽으로 기웁니다. 악명이 쌓이면
        /// 꺼리지만 유효악명 소프트 캡이라 0으로 사라지지는
        /// 않습니다.</summary>
        public int AiPrisonerExecuteChance(string captorFaction,
            Officer prisoner)
        {
            Officer ruler = RulerOf(captorFaction);
            int trust = ruler != null ? TrustOf(ruler.id) : 60;
            int charm = ruler != null && ruler.stats != null
                ? ruler.stats.charm : 50;
            int maxStat = prisoner != null ? MaxStat(prisoner) : 50;
            int threat = maxStat >= 85 ? 8 : maxStat >= 70 ? 4 : 0;
            string origin;
            bool originRuler = false;
            if (prisoner != null &&
                PrisonerOrigin.TryGetValue(prisoner.id, out origin))
            {
                FactionState originState;
                originRuler = !string.IsNullOrEmpty(origin) &&
                    Factions.TryGetValue(origin, out originState) &&
                    originState.RulerOfficerId == prisoner.id;
            }
            FactionState captorState;
            bool kingPlus = Factions.TryGetValue(captorFaction,
                out captorState) && captorState.TitleRank >= 1;
            int chance = (trust < 35 ? 28 : trust < 50 ? 14 : 6)
                - CharmVirtueBias(ruler)
                - EffectiveExecutionInfamyOf(captorFaction) / 4
                + threat + (originRuler ? 6 : 0)
                + (kingPlus && threat > 0 ? 3 : 0);
            chance = Math.Max(1, Math.Min(55, chance));
            if (charm >= 90) chance = Math.Min(chance, 8);
            else if (charm >= 80) chance = Math.Min(chance, 15);
            return chance;
        }

        /// <summary>AI가 장기 수감 포로를 정리하기까지 참는 개월.
        /// 매력 높은 군주는 오래 등용을 시도하고(최대 12개월),
        /// 매력 낮은 군주는 빨리 정리합니다(최소 4개월).</summary>
        public int AiPrisonerPatienceMonths(string captorFaction)
        {
            int bias = CharmVirtueBias(RulerOf(captorFaction));
            return 6 + Math.Max(0, bias) / 4 - (bias < 0 ? 2 : 0);
        }

        public int NationalTrustOf(string factionId)
        {
            FactionState f;
            if (string.IsNullOrEmpty(factionId) ||
                !Factions.TryGetValue(factionId, out f))
                return 60;
            Officer ruler = RulerOf(factionId);
            int rulerTrust = ruler != null
                ? TrustOf(ruler.id) : 60;
            int value = 60 + (rulerTrust - 60) * 2 / 3 +
                        f.DiplomaticTrust / 3 -
                        EffectiveExecutionInfamyOf(factionId) / 4;
            return Math.Max(0, Math.Min(100, value));
        }

        /// <summary>
        /// 장수 부족 압박(0~30). 이것은 배우자 획득 확률에 더하는
        /// 가상 보너스가 아니라, 소국 장수가 약탈 같은 행위를
        /// 얼마나 자주 선택하는지를 정하는 행동 압력입니다.
        /// 결과 확률(상인 가족 동행 35%, 포로 가문 발생 등)은
        /// 세력 크기와 무관하게 모두에게 같은 정해진 값을 씁니다.
        /// 소속 장수 6명 이하 30, 10명 이하 24, 16명 이하 18,
        /// 25명 이하 12, 40명 이하 6, 그 이상 0입니다.
        /// </summary>
        public int OfficerScarcityPressure(string factionId)
        {
            if (string.IsNullOrEmpty(factionId) ||
                factionId == "Neutral")
                return 0;
            int officers = OfficerCountOf(factionId);
            if (officers <= 0) return 0;
            return officers <= 6 ? 30
                : officers <= 10 ? 24
                : officers <= 16 ? 18
                : officers <= 25 ? 12
                : officers <= 40 ? 6 : 0;
        }

        /// <summary>세력 소속 장수 평균 신뢰도. 관직 임명에서
        /// 신뢰도를 절대값이 아니라 세력 안 상대값으로 평가하는
        /// 기준입니다. 소국 전반이 다 낮으면 평균도 낮아 특정
        /// 장수만 단점을 받지 않습니다.</summary>
        public int FactionAverageTrust(string factionId)
        {
            if (string.IsNullOrEmpty(factionId)) return 60;
            int sum = 0, count = 0;
            foreach (KeyValuePair<string, string> kv in
                     OfficerFaction)
            {
                if (kv.Value != factionId ||
                    DeadOfficers.Contains(kv.Key)) continue;
                sum += TrustOf(kv.Key);
                count++;
            }
            return count > 0 ? sum / count : 60;
        }

        /// <summary>
        /// 관직(군사·모사) 임명 점수 보정. 일반적인(신뢰도 높은)
        /// 군주는 신뢰도 낮은 장수에게 관직 주기를 꺼리지만,
        /// 평가는 세력 평균 대비 상대값입니다. 세력 전반의
        /// 신뢰도가 다 낮으면 평균도 낮아 단점이 사라지고,
        /// 평균보다 유독 낮은 장수만 임명에서 밀립니다.
        /// 군주 신뢰도가 낮을수록 꺼림 자체도 약해집니다.
        /// </summary>
        public int AppointmentTrustAdjustment(string officerId,
            string factionId)
        {
            if (string.IsNullOrEmpty(officerId) ||
                string.IsNullOrEmpty(factionId)) return 0;
            int gap = FactionAverageTrust(factionId) -
                      TrustOf(officerId);
            if (gap <= 0) return 0;
            Officer ruler = RulerOf(factionId);
            int rulerTrust = ruler != null
                ? TrustOf(ruler.id) : 60;
            // 군주 신뢰도 85면 gap의 60%, 60이면 35%,
            // 35 이하면 10%만 임명 점수에서 깎습니다.
            int pct = rulerTrust >= 85 ? 60
                : rulerTrust >= 60 ? 35
                : rulerTrust >= 45 ? 20 : 10;
            // 칭왕 이상은 관직 정원이 장수수보다 적어 경쟁이
            // 생기므로 신뢰도 심사가 더 엄격해집니다. 칭왕
            // 이하 소국은 경쟁자가 없어 상대 평가만 남습니다.
            FactionState fs;
            if (Factions.TryGetValue(factionId, out fs) &&
                fs.TitleRank >= 1)
                pct = Math.Min(90, pct + 25);
            return -gap * pct / 100;
        }

        /// <summary>
        /// 직급이 낮고(종사·부장) 돈이 적으며(개인돈 80 미만)
        /// 지력보다 무력이 높은 무장형 장수인지 여부. 녹봉이
        /// 적고 잃을 직급도 작아, 민간인 약탈의 유인이 가장
        /// 크게 작용하는 부류입니다.
        /// </summary>
        public bool IsLowRankPoorWarrior(Officer officer)
        {
            return officer != null && officer.stats != null &&
                officer.stats.might > officer.stats.intelligence &&
                PersonalGoldOf(officer.id) < 80 &&
                RankTierOf(officer.id) <= 1;
        }

        /// <summary>
        /// 약탈 행위를 하기로 한 AI 장수가 상인단보다 도시
        /// 민간인을 먼저 노릴 선호도(%). 직급 낮고 돈 적은
        /// 무장은 가까운 민간인을 선호하고(75%), 직급이
        /// 높고 돈이 넉넉하면 민간인을 피합니다(20%).
        /// </summary>
        public int CommonerRaidPreference(Officer officer)
        {
            if (officer == null || officer.stats == null)
                return 40;
            if (IsLowRankPoorWarrior(officer)) return 75;
            bool warrior = officer.stats.might >
                officer.stats.intelligence;
            bool poor = PersonalGoldOf(officer.id) < 80;
            if (warrior && poor) return 55;
            if (RankTierOf(officer.id) >= 3 &&
                PersonalGoldOf(officer.id) >= 150)
                return 20;
            return 40;
        }

        /// <summary>
        /// AI 장수가 이번 달 약탈 행위를 선택할 확률(%).
        /// 매력이 낮다는 것만으로는 약탈하지 않습니다. 동인은
        /// 필요(장수 부족 압박·미혼·개인돈 부족)와 잃을 것의
        /// 크기입니다. 칭왕 이상은 구품관인법으로 관직 정원이
        /// 장수수보다 적고 승진 심사에 신뢰도가 들어가므로,
        /// 품계 안이거나 진급을 앞둔 장수는 신뢰도를 지키려
        /// 약탈을 자제합니다(이미 신뢰도가 무너져 진급이 막힌
        /// 장수는 잃을 것이 적어 덜 자제합니다). 칭왕 이하
        /// 소국은 경쟁이 없어 신뢰도가 낮아도 진급이 막히지
        /// 않으므로 자제할 이유가 없고, 장수 부족 압박까지
        /// 겹쳐 약탈을 자주 선택합니다. 행위 빈도일 뿐 결과
        /// 확률(가족 동행·전투·처우)은 정해진 값을 씁니다.
        /// </summary>
        public int RaidActionChance(Officer officer,
            string factionId)
        {
            if (officer == null) return 0;
            int trust = TrustOf(officer.id);
            int pressure = OfficerScarcityPressure(factionId);
            // 필요 기반 동기: 미혼자를 정렬로 앞세우지 않고
            // 각자 확률로 자원합니다. 처가 없으면 가문·후계
            // 필요로 동기가 높고 나이 들수록 더합니다. 다만
            // 대국 미혼자는 딸 주선 등 정상 혼인 경로를 기다릴
            // 수 있어 동기가 약하게 작용하고, 장수 부족한
            // 소국에서는 정상 경로가 없어 그대로 약탈로
            // 이어집니다. 처가 여럿이면 포화입니다.
            int spouses = MarriageSystem.SpousesOf(
                this, officer.id).Count;
            int need;
            if (spouses == 0)
                need = 4 + (AgeOf(officer) >= 32 ? 2 : 0);
            else if (spouses == 1 &&
                     MarriageSystem.ChildrenOf(this, officer.id) < 2)
                need = 1;
            else if (spouses >= 2) need = -2;
            else need = 0;
            if (need > 0)
                need = pressure >= 12 ? need
                    : pressure >= 6 ? Math.Max(1, need / 2) : 1;
            // 무관급(지력보다 무력이 상대적으로 높은 장수)은
            // 전투 자신감으로, 문관급은 무력이 낮아 꺼립니다.
            // 신뢰도 하락을 신경 쓰지 않는 소국 무장은
            // 타국/중립 약탈 기회를 더 찾아다닙니다.
            int warrior = officer.stats == null ? 0 :
                Math.Max(-3, Math.Min(3,
                    (officer.stats.might -
                     officer.stats.intelligence) / 10));
            if (warrior > 0 && pressure >= 12 && trust < 50)
                warrior += 2;
            // 기혼자는 돈·사병이 부족할 때만 다른 목표로
            // 움직이고, 둘 다 충분하면 위험을 감수할 이유가
            // 없어 자제합니다.
            bool satiated = spouses > 0 &&
                PersonalGoldOf(officer.id) >= 150 &&
                OfficerLife.PrivateTroopsOf(this, officer.id) >= 1000;
            // 직급 낮고 돈 적은 무장은 녹봉이 적고 잃을
            // 직급도 작아 민간인 약탈 유인이 큽니다. 단,
            // 아래 진급 경쟁구도에 들면 이 유인보다 탈락
            // 위험이 커서 자제 상한이 그대로 적용됩니다.
            int lowRankPoorWarrior =
                IsLowRankPoorWarrior(officer) ? 4 : 0;
            int chance = 1 + pressure / 3 +
                Math.Max(0, 60 - trust) / 8 + need + warrior +
                lowRankPoorWarrior +
                (PersonalGoldOf(officer.id) < 80 ? 2 : 0) +
                (OfficerLife.PrivateTroopsOf(this, officer.id) < 600
                    ? 1 : 0) +
                (satiated ? -3 : 0);
            FactionState fs;
            if (!string.IsNullOrEmpty(factionId) &&
                Factions.TryGetValue(factionId, out fs) &&
                fs.TitleRank >= 1 &&
                officer.id != fs.RulerOfficerId &&
                HasPromotionCompetition(officer.id))
            {
                // 공적으로 정해진 직급의 후보가 정원보다 많아
                // 경쟁구도에 든 장수는 신뢰도 저하가 곧 탈락이라
                // 약탈을 사실상 하지 않습니다. 경쟁이 없으면
                // (후보가 정원 이하) 자제할 이유도 없습니다.
                int grade = GradeOf(officer.id);
                int stake = (grade > 0 ? (10 - grade) / 2 + 6 : 6) +
                            (trust >= 50 ? 2 : 0);
                chance = Math.Min(chance - stake,
                    trust < 35 ? 3 : 1);
            }
            return Math.Max(0, Math.Min(25, chance));
        }

        /// <summary>
        /// 포로 가문 부인/성인 딸을 정실·측실·하인으로 빼앗는
        /// AI 선택 확률(%). 신뢰도가 낮을수록 크게 오릅니다.
        /// 신뢰도 15면 부인 65%·딸 77%, 60이면 20%·32%,
        /// 85면 5%·7%입니다. 플레이어 선택지에는 강제하지 않습니다.
        /// </summary>
        public int FamilySeizeChance(string holderOfficerId,
            string kind)
        {
            // 정해진 확률: 신뢰도·매력만으로 정해지며 세력
            // 크기 보너스는 없습니다.
            int chance = 88 - TrustOf(holderOfficerId) -
                CharmVirtueBiasOf(holderOfficerId);
            // 처 없는 장수는 가문 필요로 정실·측실로 들이는
            // 경우가 많고, 처가 여럿이면 포화라 놓아줍니다.
            int holderSpouses = MarriageSystem.SpousesOf(
                this, holderOfficerId).Count;
            if (holderSpouses == 0) chance += 15;
            else if (holderSpouses >= 2) chance -= 10;
            if (kind == "wife") chance -= 8;
            else if (kind == "daughter") chance += 4;
            else if (kind == "daughter_wife") chance += 8;
            return Math.Max(5, Math.Min(88, chance));
        }

        /// <summary>
        /// 도박에서 이긴 AI가 가족 담보를 놓아주거나 몸값으로
        /// 돌려주지 않고 모두 차지하는(혼인관계/하인) 확률(%).
        /// 명품 담보는 이미 전부 몰수되며, 신뢰도 15면 77%
        /// (둘 다 걸렸으면 85%), 60이면 32%(40%), 85면 7%(15%).
        /// </summary>
        public int CollateralKeepAllChance(string winnerOfficerId,
            string kind)
        {
            int chance = 92 - TrustOf(winnerOfficerId) -
                CharmVirtueBiasOf(winnerOfficerId);
            if (kind == "daughter_wife") chance += 8;
            return Math.Max(5, Math.Min(90, chance));
        }

        /// <summary>약탈 실행: 자금 획득, 발전도·상업·개간과
        /// 백성 충성심(민심)이 크게 떨어지고 신뢰도가 하락합니다.</summary>
        public string ApplyPlunder(CityState city, string factionId,
            Officer commander, Officer ruler)
        {
            if (city == null) return "";
            int loot = 100 + city.Def.importance * 60 +
                city.Development * 2;
            FactionState atkState;
            if (Factions.TryGetValue(factionId, out atkState))
                atkState.Gold += loot;
            city.Morale = Math.Max(5, city.Morale - 20);
            city.Development = Math.Max(5, city.Development - 12);
            city.Commerce = Math.Max(5, city.Commerce - 10);
            city.Cultivation = Math.Max(5, city.Cultivation - 5);
            if (commander != null) AddTrust(commander.id, -4);
            if (ruler != null &&
                (commander == null || ruler.id != commander.id))
                AddTrust(ruler.id, -3);
            string msg = L.F("log_plunder", FactionName(factionId),
                L.Name(city.Def), loot);
            AddLog(msg);
            Alerts.Add(msg);
            return msg;
        }

        /// <summary>질서안정 비용: 도시 규모·발전도에 비례.</summary>
        public int StabilizeCost(CityState city)
        {
            if (city == null) return 0;
            return 50 + city.Def.importance * 30 +
                city.Development;
        }

        /// <summary>질서안정 실행 가능 여부(자금 충분).</summary>
        public bool CanStabilize(CityState city, string factionId)
        {
            FactionState fs;
            return city != null &&
                Factions.TryGetValue(factionId, out fs) &&
                fs.Gold >= StabilizeCost(city);
        }

        /// <summary>
        /// 질서안정: 비용을 내고 치안·구휼로 민심을 회복하며
        /// 전란으로 떨어진 발전·상업·개간 일부를 되돌리고
        /// 군주·지휘관 신뢰도가 오릅니다.
        /// </summary>
        public string ApplyStabilize(CityState city,
            string factionId, Officer commander, Officer ruler)
        {
            if (city == null) return "";
            int cost = StabilizeCost(city);
            FactionState fs;
            if (Factions.TryGetValue(factionId, out fs))
                fs.Gold = Math.Max(0, fs.Gold - cost);
            city.Morale = Math.Min(100, city.Morale + 12);
            city.Development = Math.Min(100,
                city.Development + 5);
            city.Commerce = Math.Min(100, city.Commerce + 3);
            city.Cultivation = Math.Min(100,
                city.Cultivation + 3);
            if (ruler != null) AddTrust(ruler.id, 4);
            if (commander != null &&
                (ruler == null || commander.id != ruler.id))
                AddTrust(commander.id, 3);
            string msg = L.F("log_stabilize",
                FactionName(factionId), L.Name(city.Def), cost);
            AddLog(msg);
            Alerts.Add(msg);
            return msg;
        }

        /// <summary>
        /// AI가 약탈하지 않았을 때 질서안정을 고를 확률(%).
        /// 신뢰도가 높을수록 높고, 저신뢰(여포급 15)는
        /// 거의 고르지 않습니다.
        /// </summary>
        public int StabilizeChance(Officer ruler,
            Officer commander)
        {
            int rulerTrust = ruler != null
                ? TrustOf(ruler.id) : 60;
            int commanderTrust = commander != null
                ? TrustOf(commander.id) : rulerTrust;
            int trust = (rulerTrust * 2 + commanderTrust) / 3;
            return Math.Max(0, Math.Min(90, trust - 25 +
                WeightedCharmBias(ruler, commander)));
        }

        /// <summary>플레이어 점령 후 선택 해결:
        /// "plunder" 약탈 / "spare" 접수 / "stabilize" 질서안정.</summary>
        public string ResolvePlunderDecision(string key,
            string choice)
        {
            if (string.IsNullOrEmpty(key) ||
                !PendingPlunderDecisions.Contains(key)) return "";
            string[] parts = key.Split('|');
            CityState city;
            if (!Cities.TryGetValue(parts[0], out city) ||
                city.OwnerFactionId != PlayerFactionId)
            {
                PendingPlunderDecisions.Remove(key);
                return "";
            }
            if (choice == "stabilize" &&
                !CanStabilize(city, PlayerFactionId))
                return ""; // 자금 부족: 선택 유지
            PendingPlunderDecisions.Remove(key);
            Officer commander = null;
            if (parts.Length > 1 && Data != null)
                Data.OfficerById.TryGetValue(parts[1], out commander);
            Officer ruler = RulerOf(PlayerFactionId);
            if (choice == "plunder")
                return ApplyPlunder(city, PlayerFactionId, commander,
                    ruler);
            if (choice == "stabilize")
                return ApplyStabilize(city, PlayerFactionId,
                    commander, ruler);
            string msg = L.F("log_no_plunder", L.Name(city.Def));
            if (ruler != null && NationalTrustOf(PlayerFactionId) >= 70)
            {
                city.Morale = Math.Min(100, city.Morale + 5);
                AddTrust(ruler.id, 1);
            }
            AddLog(msg);
            return msg;
        }

        public string ResolvePlunderDecision(string key, bool plunder)
        {
            return ResolvePlunderDecision(key,
                plunder ? "plunder" : "spare");
        }

        /// <summary>
        /// 점령 시 약탈 확률(%): 군주·지휘관 신뢰도가 낮을수록
        /// 높습니다. 신뢰도 15(여포급)면 약 77%, 45면 44%,
        /// 60이면 약 27%, 85 이상이면 약탈하지 않습니다.
        /// </summary>
        public int PlunderChance(Officer ruler, Officer commander)
        {
            int rulerTrust = ruler != null
                ? TrustOf(ruler.id) : 60;
            int commanderTrust = commander != null
                ? TrustOf(commander.id) : rulerTrust;
            int trust = (rulerTrust * 2 + commanderTrust) / 3;
            // 장수 부족한 소국은 자원 압박 때문에 약탈 행위를
            // 더 자주 선택합니다(행위 빈도). 약탈 결과 자체에
            // 붙는 보너스는 없습니다.
            string factionId;
            int scarcity = 0;
            Officer actor = commander ?? ruler;
            if (actor != null && OfficerFaction.TryGetValue(
                    actor.id, out factionId))
                scarcity = OfficerScarcityPressure(factionId) / 2;
            return Math.Max(0, Math.Min(85,
                (85 - trust) * 11 / 10 -
                WeightedCharmBias(ruler, commander) + scarcity));
        }

        /// <summary>
        /// 신뢰도 회복: 마지막 배신 후 12개월이 지나면 3개월마다
        /// +1씩, 초기값과 70 중 높은 쪽까지 서서히 회복됩니다.
        /// 약속 이행(외교 성공·선물·포로 석방)은 즉시 오릅니다.
        /// </summary>
        public void ProcessMonthlyTrust()
        {
            ProcessMonthlyAlliances();
            var ids = new HashSet<string>(OfficerTrust.Keys);
            foreach (string id in OfficerFaction.Keys) ids.Add(id);
            foreach (string id in ids)
            {
                if (DeadOfficers.Contains(id)) continue;
                int last;
                bool hasBetrayal = OfficerLastBetrayalTurn
                    .TryGetValue(id, out last);
                if (hasBetrayal && TurnCount - last < 12) continue;
                if (TurnCount % 3 != 0) continue;
                Officer o;
                int cap = 70;
                if (Data != null &&
                    Data.OfficerById.TryGetValue(id, out o))
                    cap = Math.Max(70, InitialTrustOf(o));
                if (TrustOf(id) < cap) AddTrust(id, 1);
            }
            // 외교 신뢰도(음수 누적)도 시간이 지나면 옅어집니다.
            if (TurnCount % 3 == 0)
                foreach (FactionState f in Factions.Values)
                    if (f.DiplomaticTrust < 0)
                        f.DiplomaticTrust++;
            // 처형 악명은 비례 감쇠로 옅어집니다(월 악명/20 +
            // 격월 1). 높을수록 빨리 잊혀 균형점을 찾고, 낮으면
            // 천천히 사라집니다. 관용 행위로도 줄어듭니다.
            foreach (FactionState f in Factions.Values)
                if (f.ExecutionInfamy > 0)
                    f.ExecutionInfamy = Math.Max(0,
                        f.ExecutionInfamy - f.ExecutionInfamy / 20
                        - (TurnCount % 2 == 0 ? 1 : 0));
        }

        /// <summary>이번 달 직무 불가(전투 출정 등)로 표시합니다.</summary>
        public void MarkOfficerAway(Officer officer, string reasonKey)
        {
            if (officer == null || string.IsNullOrEmpty(officer.id)) return;
            OfficerAwayUntilTurn[officer.id] = TurnCount;
            OfficerAwayReason[officer.id] = reasonKey ?? "absence_away";
        }

        public bool IsOfficerAway(string officerId)
        {
            int until;
            return !string.IsNullOrEmpty(officerId) &&
                   (SpyDispatch.Busy(this, officerId) ||
                    (OfficerAwayUntilTurn.TryGetValue(officerId, out until) && until >= TurnCount));
        }

        public string GrudgeFactionOf(string officerId)
        {
            string factionId;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerGrudgeFaction.TryGetValue(officerId,
                       out factionId) ? factionId : "";
        }

        public int GrudgeOf(string officerId)
        {
            int v;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerGrudge.TryGetValue(officerId, out v) ? v : 0;
        }

        public static string PairGrudgeKey(string fromId, string toId)
        {
            return (fromId ?? "") + ">" + (toId ?? "");
        }

        public int PairGrudgeOf(string fromId, string toId)
        {
            int v;
            return !string.IsNullOrEmpty(fromId) &&
                   !string.IsNullOrEmpty(toId) && fromId != toId &&
                   PairGrudge.TryGetValue(
                       PairGrudgeKey(fromId, toId), out v) ? v : 0;
        }

        /// <summary>원한 단계: 0 없음, 1 원한, 2 깊은 원한, 3 악연.</summary>
        public static int PairGrudgeLevel(int value)
        {
            return value >= 60 ? 3 : value >= 35 ? 2
                : value > 0 ? 1 : 0;
        }

        public string PairGrudgeLevelName(string fromId, string toId)
        {
            int level = PairGrudgeLevel(PairGrudgeOf(fromId, toId));
            return L.Get(level >= 3 ? "pair_grudge_level3"
                : level == 2 ? "pair_grudge_level2"
                : level == 1 ? "pair_grudge_level1"
                : "pair_grudge_level0");
        }

        /// <summary>
        /// 장수 쌍 원한을 더하고 새 값을 반환합니다. 가족 담보를
        /// 빼앗긴 쪽이 승자를 향한 원한이 깊어지는 식으로 씁니다.
        /// </summary>
        public int AddPairGrudge(string fromId, string toId, int delta)
        {
            if (string.IsNullOrEmpty(fromId) ||
                string.IsNullOrEmpty(toId) || fromId == toId)
                return 0;
            string key = PairGrudgeKey(fromId, toId);
            int value = Math.Max(0, Math.Min(100,
                PairGrudgeOf(fromId, toId) + delta));
            if (value <= 0) PairGrudge.Remove(key);
            else PairGrudge[key] = value;
            return value;
        }

        /// <summary>원한을 한 단계 낮춥니다:
        /// 악연→깊은 원한→원한→없음. 새 값을 반환합니다.</summary>
        public int LowerPairGrudgeOneLevel(string fromId,
            string toId)
        {
            int value = PairGrudgeOf(fromId, toId);
            int level = PairGrudgeLevel(value);
            if (level <= 0) return 0;
            int lowered = level >= 3 ? 59 : level == 2 ? 34 : 0;
            string key = PairGrudgeKey(fromId, toId);
            if (lowered <= 0) PairGrudge.Remove(key);
            else PairGrudge[key] = lowered;
            return lowered;
        }

        public bool IsFreeAgent(string officerId)
        {
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerFreeAgentSinceTurn.ContainsKey(officerId) &&
                   !OfficerFaction.ContainsKey(officerId) &&
                   !DeadOfficers.Contains(officerId) &&
                   !PrisonerOf.ContainsKey(officerId);
        }

        /// <summary>FA 시장 목록 (방출된 장수, 공적 높은 순).</summary>
        public List<Officer> FreeAgents()
        {
            List<Officer> result = new List<Officer>();
            if (Data == null) return result;
            foreach (string id in OfficerFreeAgentSinceTurn.Keys)
            {
                Officer o;
                if (IsFreeAgent(id) &&
                    Data.OfficerById.TryGetValue(id, out o) &&
                    IsAliveIn(o, Year))
                    result.Add(o);
            }
            result.Sort((a, b) =>
            {
                int d = MeritOf(b.id).CompareTo(MeritOf(a.id));
                return d != 0 ? d
                    : TotalStats(b).CompareTo(TotalStats(a));
            });
            return result;
        }

        // ---------- 개인돈 / 공적 / 진급 ----------

        public const int PersonalGoldStart = 100;
        private static readonly int[] RankMeritThresholds =
            { 0, 50, 120, 250, 450, 750 };
        private static readonly string[] RankKeys =
        {
            "rank_0", "rank_1", "rank_2", "rank_3", "rank_4", "rank_5",
        };

        public int PersonalGoldOf(string officerId)
        {
            int v;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerPersonalGold.TryGetValue(officerId, out v)
                ? v : PersonalGoldStart;
        }

        public int MeritOf(string officerId)
        {
            int v;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerMerit.TryGetValue(officerId, out v) ? v : 0;
        }

        /// <summary>공적이 쌓인 세력 id (없으면 빈 문자열).</summary>
        public string MeritFactionOf(string officerId)
        {
            string f;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerMeritFaction.TryGetValue(officerId, out f)
                ? f ?? "" : "";
        }

        /// <summary>
        /// 임관 시 공적 처리: 공적은 해당 군주/세력에 대한
        /// 공적이므로 다른 세력에서 쌓은 공적은 새 세력에서
        /// 원칙적으로 인정되지 않아 0으로 초기화됩니다(직급·
        /// 경쟁구도도 공적 0 기준으로 다시 계산됨). 다만
        /// 타국에 소속된 인물을 등용으로 데려오거나 포로
        /// 수감 중 등용/회유하는 경우(recruited)에는 이전
        /// 세력 공적의 절반(버림)을 인정해 가져옵니다. 반면
        /// 석방돼 재야가 된 뒤 등용으로 얻는 경우를 포함해
        /// 재야 상태에서 등용하면 소속이 없어 절반 인정이
        /// 아니라 공적이 0으로 초기화됩니다. 같은 세력으로
        /// 복귀하는 경우(포로 석방 후 원소속 복귀, 함락 도시
        /// 수감자 해방 등)에는 그대로 유지됩니다. 중간에 타국에
        /// 임관했다면 그때 이미 처리됐으므로 옛 공적은
        /// 되살아나지 않습니다. 소속 없이 쌓은 공적은 등용
        /// 경로라도 타국 공적이 아니므로 인정되지 않습니다.
        /// </summary>
        public void ResetMeritForFaction(string officerId,
            string factionId, bool recruited = false)
        {
            if (string.IsNullOrEmpty(officerId) ||
                string.IsNullOrEmpty(factionId)) return;
            if(!OfficerFaction.TryGetValue(officerId,out var previous) || previous!=factionId)
                UnpaidMonths.Remove(officerId);
            string meritFaction = MeritFactionOf(officerId);
            int merit = MeritOf(officerId);
            string currentFaction;
            bool hasFaction = OfficerFaction.TryGetValue(
                    officerId, out currentFaction) &&
                !string.IsNullOrEmpty(currentFaction);
            // 석방 후 재야 상태에서 등용하면 원래 세력이 다시
            // 데려가도 공적은 초기화됩니다. 석방·몸값·형기
            // 만료로 원소속에 바로 복귀하는 경우(recruited가
            // 아님)만 공적이 유지됩니다.
            bool freeAgentRecruit = recruited && !hasFaction &&
                !PrisonerOf.ContainsKey(officerId);
            if (meritFaction == factionId && !freeAgentRecruit)
                return;
            bool directPoach = hasFaction &&
                currentFaction != factionId;
            bool half = recruited &&
                !string.IsNullOrEmpty(meritFaction) &&
                (directPoach ||
                 PrisonerOf.ContainsKey(officerId));
            int kept = half ? merit / 2 : 0;
            OfficerMerit[officerId] = kept;
            OfficerMeritFaction[officerId] = factionId;
            if (merit <= 0) return;
            Officer o;
            if (Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o))
                return;
            string msg = half
                ? L.F("log_merit_half", L.Name(o),
                    FactionName(factionId), merit, kept)
                : L.F("log_merit_reset", L.Name(o),
                    FactionName(factionId), merit);
            AddLog(msg);
            if (factionId == PlayerFactionId ||
                meritFaction == PlayerFactionId)
                Alerts.Add(msg);
        }

        /// <summary>공적만으로 본 계급 단계 0~5 (진급 자격).</summary>
        public int MeritTierOf(string officerId)
        {
            int merit = MeritOf(officerId);
            int tier = 0;
            for (int i = 0; i < RankMeritThresholds.Length; i++)
                if (merit >= RankMeritThresholds[i]) tier = i;
            return tier;
        }

        /// <summary>
        /// 구품관인법 승진 심사 점수: 공적에 신뢰도를 더합니다.
        /// 신뢰도 30이면 공적 120만큼, 85면 공적 100만큼
        /// 가감되므로 칭왕 이상에서는 공적을 쌓아도 신뢰도가
        /// 낮으면 경쟁자에게 밀려 진급이 막힙니다.
        /// </summary>
        public int PromotionScoreOf(string officerId)
        {
            return MeritOf(officerId) +
                   (TrustOf(officerId) - 60) * 4;
        }

        /// <summary>
        /// 칭왕 이상 관직 정원: 품계 안(계급 1 이상) 자리는
        /// 장수수의 2/3뿐이라 항상 장수수보다 적고, 높은
        /// 계급일수록 더 희소합니다. 칭왕 이하는 정원 없음.
        /// </summary>
        public int RankSlotsOf(string factionId, int tier)
        {
            FactionState f;
            if (string.IsNullOrEmpty(factionId) ||
                !Factions.TryGetValue(factionId, out f) ||
                f.TitleRank < 1 || tier <= 0)
                return int.MaxValue;
            return ServiceSlots(OfficerCountOf(factionId),tier);
        }

        static int ServiceSlots(int officers,int tier)
        {
            int slots = tier == 1 ? officers * 2 / 3
                : tier == 2 ? officers / 2
                : tier == 3 ? officers / 3
                : tier == 4 ? officers / 6
                : officers / 12;
            return Math.Max(1, slots);
        }

        // 같은 계급 자격자 중 심사 점수가 앞선 경쟁자 수.
        private int PromotionRivalsAhead(string officerId,
            string factionId, int tier)
        {
            FactionState f;
            Factions.TryGetValue(factionId, out f);
            int myScore = PromotionScoreOf(officerId);
            int ahead = 0;
            foreach (KeyValuePair<string, string> kv in
                     OfficerFaction)
            {
                if (kv.Value != factionId || kv.Key == officerId ||
                    DeadOfficers.Contains(kv.Key) ||
                    (f != null && kv.Key == f.RulerOfficerId) ||
                    MeritTierOf(kv.Key) < tier)
                    continue;
                int score = PromotionScoreOf(kv.Key);
                if (score > myScore ||
                    (score == myScore &&
                     string.CompareOrdinal(kv.Key, officerId) < 0))
                    ahead++;
            }
            return ahead;
        }

        /// <summary>
        /// 실제 계급 단계 0~5. 칭왕 이하는 공적 구간 그대로
        /// 진급합니다(경쟁이 없어 신뢰도가 낮아도 막히지 않음).
        /// 칭왕 이상은 구품관인법 정원에 들어야 하며, 심사
        /// 점수(공적+신뢰도) 순으로 자리가 찹니다. 군주 제외.
        /// </summary>
        public int RankTierOf(string officerId)
        {
            int desired = MeritTierOf(officerId);
            string factionId;
            FactionState f;
            if (string.IsNullOrEmpty(officerId) ||
                !OfficerFaction.TryGetValue(officerId,
                    out factionId) ||
                !Factions.TryGetValue(factionId, out f) ||
                f.TitleRank < 1 || officerId == f.RulerOfficerId)
                return desired;
            if(desired==0)return 0;
            // Slots are cumulative. A high-merit applicant must also place
            // inside the overall quota when a junior has a higher trust score.
            int score=PromotionScoreOf(officerId);
            int officers=0,first=0,second=0,third=0,fourth=0,fifth=0;
            foreach(var pair in OfficerFaction){
                if(pair.Value!=factionId)continue;
                officers++;
                string other=pair.Key;
                if(other==officerId || other==f.RulerOfficerId || DeadOfficers.Contains(other))continue;
                int eligible=MeritTierOf(other);
                if(eligible==0)continue;
                int rival=PromotionScoreOf(other);
                if(rival<score || (rival==score && string.CompareOrdinal(other,officerId)>0))continue;
                first++;
                if(eligible>=2)second++;
                if(eligible>=3)third++;
                if(eligible>=4)fourth++;
                if(eligible>=5)fifth++;
            }
            if(first>=ServiceSlots(officers,1))return 0;
            if(desired==1 || second>=ServiceSlots(officers,2))return 1;
            if(desired==2 || third>=ServiceSlots(officers,3))return 2;
            if(desired==3 || fourth>=ServiceSlots(officers,4))return 3;
            return desired==4 || fifth>=ServiceSlots(officers,5) ? 4 : 5;
        }

        /// <summary>
        /// 구품 품계 1~9 (0=무품/구품 밖). 칭왕 이상에서만
        /// 매겨지며 계급과 정원 내 순위로 정해집니다:
        /// 대장군 1~2품, 장군 3~4품, 중랑장 5~6품, 교위 7품,
        /// 부장 8~9품. 품계 안 녹봉이 많고 무품은 적습니다.
        /// </summary>
        public int GradeOf(string officerId)
        {
            string factionId;
            FactionState f;
            if (string.IsNullOrEmpty(officerId) ||
                !OfficerFaction.TryGetValue(officerId,
                    out factionId) ||
                !Factions.TryGetValue(factionId, out f) ||
                f.TitleRank < 1)
                return 0;
            if (officerId == f.RulerOfficerId) return 1;
            int tier = RankTierOf(officerId);
            if (tier <= 0) return 0;
            int ahead = PromotionRivalsAhead(officerId,
                factionId, tier);
            int slots = RankSlotsOf(factionId, tier);
            bool upperHalf = ahead * 2 < slots;
            return tier == 5 ? (upperHalf ? 1 : 2)
                : tier == 4 ? (upperHalf ? 3 : 4)
                : tier == 3 ? (upperHalf ? 5 : 6)
                : tier == 2 ? 7
                : (upperHalf ? 8 : 9);
        }

        /// <summary>
        /// 공적 수치로 먼저 정해진 직급(MeritTier)의 후보 수.
        /// 같은 직급 자격을 갖춘 경쟁 후보가 정원보다 많으면
        /// 경쟁구도이며, 심사 점수(공적+신뢰도) 순으로 밀린
        /// 장수는 그 직급을 받지 못합니다.
        /// </summary>
        public int PromotionCandidatesOf(string officerId)
        {
            string factionId;
            FactionState f;
            if (string.IsNullOrEmpty(officerId) ||
                !OfficerFaction.TryGetValue(officerId,
                    out factionId) ||
                !Factions.TryGetValue(factionId, out f) ||
                f.TitleRank < 1 || officerId == f.RulerOfficerId)
                return 0;
            int tier = MeritTierOf(officerId);
            if (tier <= 0) return 0;
            int count = 0;
            foreach (KeyValuePair<string, string> kv in
                     OfficerFaction)
                if (kv.Value == factionId &&
                    kv.Key != f.RulerOfficerId &&
                    !DeadOfficers.Contains(kv.Key) &&
                    MeritTierOf(kv.Key) >= tier)
                    count++;
            return count;
        }

        /// <summary>경쟁 후보 중 심사 순위(1위부터). 경쟁이
        /// 없으면 0.</summary>
        public int PromotionRankOf(string officerId)
        {
            if (!HasPromotionCompetition(officerId)) return 0;
            string factionId = OfficerFaction[officerId];
            return PromotionRivalsAhead(officerId, factionId,
                       MeritTierOf(officerId)) + 1;
        }

        /// <summary>후보가 정원보다 많아 한 명 이상 탈락하는
        /// 경쟁구도인지 여부.</summary>
        public bool HasPromotionCompetition(string officerId)
        {
            string factionId;
            if (string.IsNullOrEmpty(officerId) ||
                !OfficerFaction.TryGetValue(officerId,
                    out factionId))
                return false;
            int tier = MeritTierOf(officerId);
            return tier >= 1 &&
                   PromotionCandidatesOf(officerId) >
                   RankSlotsOf(factionId, tier);
        }

        /// <summary>공적으로 정해진 직급 이름(경쟁 대상 직급).</summary>
        public string MeritRankNameOf(string officerId)
        {
            return L.Get(RankKeys[MeritTierOf(officerId)]);
        }

        public string RankNameOf(string officerId)
        {
            string name = L.Get(RankKeys[RankTierOf(officerId)]);
            string factionId;
            FactionState f;
            if (!string.IsNullOrEmpty(officerId) &&
                OfficerFaction.TryGetValue(officerId,
                    out factionId) &&
                Factions.TryGetValue(factionId, out f) &&
                f.TitleRank >= 1)
            {
                int grade = GradeOf(officerId);
                name += " · " + (grade > 0
                    ? L.F("officer_grade", grade)
                    : L.Get("officer_grade_none"));
            }
            return name;
        }

        /// <summary>다음 진급까지 남은 공적 (최고 계급이면 -1).
        /// 칭왕 이상에서는 공적을 채워도 정원·신뢰도 심사에서
        /// 밀리면 진급이 보류될 수 있습니다.</summary>
        public int MeritToNextRank(string officerId)
        {
            int tier = MeritTierOf(officerId);
            if (tier >= RankMeritThresholds.Length - 1) return -1;
            return RankMeritThresholds[tier + 1] - MeritOf(officerId);
        }

        public void AddPersonalGold(string officerId, int amount)
        {
            if (string.IsNullOrEmpty(officerId)) return;
            OfficerPersonalGold[officerId] =
                Math.Max(0, PersonalGoldOf(officerId) + amount);
        }

        /// <summary>개인돈 지출. 부족하면 false이고 차감하지 않습니다.</summary>
        public bool SpendPersonalGold(string officerId, int amount)
        {
            if (string.IsNullOrEmpty(officerId) || amount < 0 ||
                PersonalGoldOf(officerId) < amount) return false;
            OfficerPersonalGold[officerId] =
                PersonalGoldOf(officerId) - amount;
            return true;
        }

        // ---------- 공무 자금 출처 (국가 자금 / 개인돈) ----------
        // 내정·외교·등용·탐색·첩보·치안·훈련 같은 공무 명령의
        // 진입 비용은 원래부터 국가 자금(세력 Gold)에서 나갑니다.
        // 공무 미니게임 안의 베팅·강화 비용도, 플레이어가 군주
        // 본인이면 국가 자금으로 낼 수 있게 출처를 고를 수
        // 있습니다(기본값 국가 자금). 부하 장수제에서는 개인돈만
        // 쓸 수 있고, 주점 도박·사치품·선물·연회 같은 사적
        // 지출은 군주라도 항상 개인돈입니다. 당첨금은 건 출처로
        // 돌아갑니다.

        /// <summary>플레이어가 군주 본인인지 (군주 모드이거나
        /// 플레이어 장수가 곧 군주인 경우).</summary>
        public bool PlayerIsRuler
        {
            get
            {
                FactionState f = PlayerFaction;
                return f != null && (!IsOfficerMode ||
                    PlayerOfficerId == f.RulerOfficerId);
            }
        }

        /// <summary>공무 비용을 국가 자금으로 낼 수 있는지.</summary>
        public bool CanUseTreasuryForOfficial
        {
            get { return PlayerIsRuler; }
        }

        // ---------- 역할별 메뉴 노출 (장수 → 군사 → 군주) ----------
        // 군주만 국가 결정(전쟁·외교·인사·내정 정책)을 내립니다.
        // 군사/모사이거나 계급 3단계(공적 250) 이상인 장수는 국가
        // 메뉴를 열람만 할 수 있고, 그 아래 장수에게는 국가 메뉴
        // 자체를 숨깁니다(개인 행동 메뉴만 표시).

        /// <summary>플레이어 장수가 소속 세력의 군사인지.</summary>
        public bool PlayerIsStrategist
        {
            get
            {
                FactionState f = PlayerFaction;
                return IsOfficerMode && f != null &&
                    !string.IsNullOrEmpty(PlayerOfficerId) &&
                    PlayerOfficerId == f.StrategistOfficerId;
            }
        }

        /// <summary>플레이어 장수가 소속 세력의 모사인지.</summary>
        public bool PlayerIsAdvisor
        {
            get
            {
                FactionState f = PlayerFaction;
                return IsOfficerMode && f != null &&
                    f.AdvisorOfficerIds != null &&
                    f.AdvisorOfficerIds.Contains(PlayerOfficerId);
            }
        }

        /// <summary>국가 메뉴 단계: 0=일반 장수(국가 메뉴 숨김),
        /// 1=모사급(외교·첩보·계략 열람/제안), 2=군사급(전쟁·
        /// 인사·외교·내정 열람/제안), 3=군주(전부 결정).
        /// 임명이 우선하고, 임명이 없으면 계급으로 보정합니다
        /// (계급 3~4단계=모사급, 5단계=군사급).</summary>
        public int PlayerNationTier
        {
            get
            {
                if (PlayerIsRuler) return 3;
                if (!IsOfficerMode) return 0;
                if (PlayerIsStrategist) return 2;
                if (PlayerIsAdvisor) return 1;
                int rank = RankTierOf(PlayerOfficerId);
                if (rank >= 5) return 2;
                if (rank >= 3) return 1;
                return 0;
            }
        }

        /// <summary>국가 메뉴를 볼 수 있는지 (모사급 이상).</summary>
        public bool PlayerCanViewNation
        {
            get { return PlayerNationTier >= 1; }
        }

        /// <summary>국가 결정을 직접 내릴 수 있는지 (군주만).</summary>
        public bool PlayerCanDecideNation
        {
            get { return PlayerIsRuler; }
        }

        public int TreasuryGold
        {
            get
            {
                FactionState f = PlayerFaction;
                return f != null ? Math.Max(0, f.Gold) : 0;
            }
        }

        public int OfficialBalance(string officerId, bool useTreasury)
        {
            return useTreasury ? TreasuryGold
                : PersonalGoldOf(officerId);
        }

        /// <summary>공무 비용 지출. useTreasury인데 군주가 아니면
        /// 거부하고, 잔액 부족이면 차감하지 않고 false.</summary>
        public bool SpendOfficialGold(string officerId, int amount,
            bool useTreasury)
        {
            if (amount < 0) return false;
            if (!useTreasury)
                return SpendPersonalGold(officerId, amount);
            FactionState f = PlayerFaction;
            if (!CanUseTreasuryForOfficial || f == null ||
                f.Gold < amount) return false;
            f.Gold -= amount;
            return true;
        }

        /// <summary>공무 당첨금/환불을 건 출처로 돌려줍니다.</summary>
        public void AddOfficialGold(string officerId, int amount,
            bool useTreasury)
        {
            if (amount == 0) return;
            if (!useTreasury)
            {
                AddPersonalGold(officerId, amount);
                return;
            }
            FactionState f = PlayerFaction;
            if (f != null) f.Gold = Math.Max(0, f.Gold + amount);
        }

        // ---------- 주점 도박 ----------
        public int GamblingDebtOf(string officerId)
        {
            int v;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerGamblingDebt.TryGetValue(officerId, out v)
                ? v : 0;
        }

        public int GamblingPlaysOf(string officerId)
        {
            int v;
            return !string.IsNullOrEmpty(officerId) &&
                   OfficerGamblingPlays.TryGetValue(officerId, out v)
                ? v : 0;
        }

        /// <summary>도박 빚 빌리기(최대 200). 가벼운 대가로 충성도 -1.</summary>
        public bool BorrowGamblingDebt(string officerId, int amount)
        {
            if (string.IsNullOrEmpty(officerId) || amount <= 0 ||
                GamblingDebtOf(officerId) + amount > 200) return false;
            OfficerGamblingDebt[officerId] =
                GamblingDebtOf(officerId) + amount;
            AddPersonalGold(officerId, amount);
            AddLoyalty(officerId, -1);
            return true;
        }

        /// <summary>
        /// 주점 도박 1회 기록. net은 베팅 차감 후 지급액입니다.
        /// 지급액은 빚 상환에 먼저 쓰이고, 5회마다 기력이 소모되며
        /// 지력 경험치가 소량 쌓입니다. 구경꾼이 많으면 재야 인물이
        /// 주점에 나타날 수 있습니다. 반환값은 만남 로그 또는 null.
        /// </summary>
        public string RecordTavernGambling(string officerId,
            string cityId, int net, int crowd, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            Officer o;
            if (string.IsNullOrEmpty(officerId) || Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o))
                return null;
            int plays = GamblingPlaysOf(officerId) + 1;
            OfficerGamblingPlays[officerId] = plays;
            if (net > 0)
            {
                int repay = Math.Min(GamblingDebtOf(officerId), net);
                if (repay > 0)
                    OfficerGamblingDebt[officerId] =
                        GamblingDebtOf(officerId) - repay;
                AddPersonalGold(officerId, net - repay);
            }
            else if (net < 0) AddPersonalGold(officerId, net);
            if (plays % 5 == 0)
                EconomyUnits.SpendStamina(this, o, 6, rng);
            if (plays % 10 == 0) AddExp(officerId, "intelligence", 2);
            OfficerLastActiveTurn[officerId] = TurnCount;
            if (crowd < 35 || rng.Next(100) >= Math.Min(45, crowd / 2))
                return null;
            var candidates = new List<Officer>();
            CityState cs;
            Cities.TryGetValue(cityId, out cs);
            foreach (Officer free in FreeOfficers())
            {
                string home = OfficerLife.HomeCityOf(this, free);
                CityState homeState;
                if (home == cityId ||
                    (cs != null && home != null &&
                     Cities.TryGetValue(home, out homeState) &&
                     homeState.Def.province == cs.Def.province))
                    candidates.Add(free);
            }
            if (candidates.Count == 0) return null;
            Officer found = candidates[rng.Next(candidates.Count)];
            OfficerVisits.RemoveAll(v => v.OfficerId == found.id);
            OfficerVisits.Add(new OfficerVisit
            {
                OfficerId = found.id,
                CityId = cityId,
                Reason = "wander",
                ExpireTurn = TurnCount + 1,
            });
            string msg = L.F("log_tavern_gambling_crowd",
                L.Name(found), cs != null ? L.Name(cs.Def) : "-");
            AddLog(msg);
            string factionId;
            if (OfficerFaction.TryGetValue(officerId, out factionId) &&
                factionId == PlayerFactionId) Alerts.Add(msg);
            return msg;
        }

        /// <summary>
        /// 공적 누적. 계급 구간을 넘으면 진급 로그/알림을 남깁니다.
        /// 진급 혜택: 명령 능력치 +계급단계, 월급 증가, 충성도 +3.
        /// </summary>
        // ---------- 성과 등급 / 경험치 / 능력치 성장 ----------
        // 수동 미니게임 성과 등급: 보통(<0.6) / 우수(<0.9) / 퍼펙트(>=0.9).
        // 퍼펙트급에서만 경험치가 크게 쌓이고, 경험치 100마다 관련
        // 능력치가 +1 오릅니다(성장 보너스 상한 +10, 능력치 상한 100).
        // 자동 처리(구독/자동 명령)는 경험치가 거의 오르지 않습니다(+1).
        public static int GradeOf(float score01)
        {
            return score01 >= 0.9f ? 2 : score01 >= 0.6f ? 1 : 0;
        }

        public static string GradeKey(int grade)
        {
            return grade >= 2 ? "grade_perfect"
                : grade == 1 ? "grade_great" : "grade_normal";
        }

        public int ExpOf(string officerId, string stat)
        {
            int v;
            return OfficerExp.TryGetValue(officerId + "|" + stat, out v)
                ? v : 0;
        }

        public int GrowthOf(string officerId, string stat)
        {
            int v;
            return OfficerStatGrowth.TryGetValue(officerId + "|" + stat,
                out v) ? v : 0;
        }

        /// <summary>경험치 추가. 능력치가 오르면 true.</summary>
        public bool AddExp(string officerId, string stat, int amount)
        {
            if (string.IsNullOrEmpty(officerId) || amount <= 0) return false;
            string key = officerId + "|" + stat;
            int exp = ExpOf(officerId, stat) + amount;
            bool grew = false;
            while (exp >= 100 && GrowthOf(officerId, stat) < 10)
            {
                exp -= 100;
                OfficerStatGrowth[key] = GrowthOf(officerId, stat) + 1;
                grew = true;
            }
            if (GrowthOf(officerId, stat) >= 10) exp = Math.Min(exp, 99);
            OfficerExp[key] = exp;
            if (grew)
            {
                Officer o;
                if (Data != null &&
                    Data.OfficerById.TryGetValue(officerId, out o))
                {
                    string msg = L.F("log_stat_growth", L.Name(o),
                        L.Get("stat_" + stat), GrowthOf(officerId, stat));
                    AddLog(msg);
                    string factionId;
                    if (OfficerFaction.TryGetValue(officerId, out factionId) &&
                        factionId == PlayerFactionId)
                        Alerts.Add(msg);
                }
            }
            return grew;
        }

        /// <summary>미니게임 성과 등급에 따른 경험치 지급.</summary>
        public int AddGradeExp(string officerId, string stat, float score01)
        {
            int grade = GradeOf(score01);
            int exp = grade >= 2 ? 40 : grade == 1 ? 10 : 2;
            AddExp(officerId, stat, exp);
            return exp;
        }

        public void AddMerit(string officerId, int amount)
        {
            if (string.IsNullOrEmpty(officerId) || amount <= 0) return;
            // 공적은 현재 소속 세력에 대한 공적으로 기록합니다.
            // 소속이 없으면 세력 없는 공적으로 남아, 어느 세력에
            // 임관하든 그 세력 공적으로 인정되지 않습니다.
            string currentFaction;
            if (OfficerFaction.TryGetValue(officerId,
                    out currentFaction) &&
                MeritFactionOf(officerId) != currentFaction)
            {
                OfficerMerit[officerId] = 0;
                OfficerMeritFaction[officerId] = currentFaction;
            }
            int beforeTier = RankTierOf(officerId);
            int beforeMeritTier = MeritTierOf(officerId);
            OfficerMerit[officerId] = MeritOf(officerId) + amount;
            int afterTier = RankTierOf(officerId);
            if (afterTier <= beforeTier)
            {
                // 공적 자격은 넘었지만 구품 정원·신뢰도 심사에서
                // 밀려 진급이 보류된 경우 플레이어에게 알립니다.
                if (MeritTierOf(officerId) > beforeMeritTier &&
                    MeritTierOf(officerId) > afterTier)
                {
                    Officer held;
                    string fid;
                    if (Data != null &&
                        Data.OfficerById.TryGetValue(officerId,
                            out held) &&
                        OfficerFaction.TryGetValue(officerId,
                            out fid) && fid == PlayerFactionId)
                    {
                        string heldMsg = L.F(
                            "log_promotion_held", L.Name(held),
                            TrustOf(officerId));
                        AddLog(heldMsg);
                        Alerts.Add(heldMsg);
                    }
                }
                return;
            }
            AddLoyalty(officerId, 3);
            Officer o;
            if (Data != null &&
                Data.OfficerById.TryGetValue(officerId, out o))
            {
                string msg = L.F("log_promotion", L.Name(o),
                    RankNameOf(officerId), MeritOf(officerId));
                AddLog(msg);
                string factionId;
                if (OfficerFaction.TryGetValue(officerId, out factionId) &&
                    factionId == PlayerFactionId)
                    Alerts.Add(msg);
            }
        }

        /// <summary>현재 연도 기준 나이. 생년 미상이면 -1.</summary>
        public int AgeOf(Officer o)
        {
            return o != null && o.birth > 0 ? Year - o.birth : -1;
        }

        public Officer RulerOf(string factionId)
        {
            FactionState f;
            Officer ruler;
            if (Data != null && !string.IsNullOrEmpty(factionId) &&
                Factions.TryGetValue(factionId, out f) &&
                !string.IsNullOrEmpty(f.RulerOfficerId) &&
                Data.OfficerById.TryGetValue(f.RulerOfficerId, out ruler))
                return ruler;
            return null;
        }

        public const int RewardCost = 200;

        /// <summary>장수에게 포상(자금 200)해 충성도 +12.</summary>
        public string RewardOfficer(string factionId, string officerId)
        {
            FactionState f;
            Officer o;
            string owner;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(officerId) || Data == null ||
                !Factions.TryGetValue(factionId, out f) || f.Gold < RewardCost)
                return null;
            if (!Data.OfficerById.TryGetValue(officerId, out o)) return null;
            if (!OfficerFaction.TryGetValue(officerId, out owner) ||
                owner != factionId) return null;
            f.Gold -= RewardCost;
            AddLoyalty(officerId, 12);
            AddPersonalGold(officerId, 100); // 포상금은 개인돈으로 쌓임
            OfficerLastActiveTurn[officerId] = TurnCount;
            string msg = L.F("log_reward", L.Name(o),
                LoyaltyOf(officerId));
            AddLog(msg);
            return msg;
        }

        /// <summary>장수를 자기 세력의 다른 도시로 재배치합니다.</summary>
        public string MoveOfficer(string factionId, string officerId, string toCityId)
        {
            if (SpyDispatch.Busy(this, officerId)) return null;
            Officer o;
            string owner;
            CityState to;
            if (string.IsNullOrEmpty(officerId) ||
                string.IsNullOrEmpty(toCityId) || Data == null ||
                !Data.OfficerById.TryGetValue(officerId, out o)) return null;
            if (!OfficerFaction.TryGetValue(officerId, out owner) ||
                owner != factionId) return null;
            if (!Cities.TryGetValue(toCityId, out to) ||
                to.OwnerFactionId != factionId) return null;
            string fromCityId;
            OfficerCity.TryGetValue(officerId, out fromCityId);
            OfficerCity[officerId] = toCityId;
            TravelEvents.MaybeTrigger(this, officerId, factionId,
                fromCityId, toCityId, new System.Random());
            OfficerLastActiveTurn[officerId] = TurnCount;
            string msg = L.F("log_officer_moved", L.Name(o), L.Name(to.Def));
            AddLog(msg);
            return msg;
        }

        /// <summary>
        /// 월말 충성도 변동: 70으로 서서히 회복, 민심 낮은 도시/자금 고갈/
        /// 장기 방치(24개월 이상 무활동) 시 하락. 35 미만이면 이반 가능.
        /// </summary>
        public void ProcessMonthlyLoyalty(System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            List<string> ids = new List<string>(OfficerFaction.Keys);
            foreach (string id in ids)
            {
                string factionId = OfficerFaction[id];
                FactionState f;
                if (!Factions.TryGetValue(factionId, out f)) continue;
                if (f.RulerOfficerId == id || IsPlayerOfficer(id))
                {
                    OfficerLoyalty[id] = 100;
                    continue;
                }
                int loyalty = LoyaltyOf(id);
                if (loyalty < 70) loyalty++;
                else if (loyalty > 90) loyalty--;
                string cityId;
                CityState cs;
                if (OfficerCity.TryGetValue(id, out cityId) &&
                    Cities.TryGetValue(cityId, out cs) && cs.Morale < 40)
                    loyalty--;
                if (f.Gold <= 0) loyalty -= 2;
                int lastActive;
                if (!OfficerLastActiveTurn.TryGetValue(id, out lastActive))
                    lastActive = 0;
                if (TurnCount - lastActive > 24) loyalty--;
                Officer officer;
                if (Data.OfficerById.TryGetValue(id, out officer))
                {
                    SkillEffects eff = SkillEffectsOf(officer);
                    if (eff != null) loyalty += eff.loyalty_drift;
                }
                SkillEffects rulerEff = SkillEffectsOf(RulerOf(factionId));
                if (rulerEff != null) loyalty += rulerEff.faction_loyalty_drift;
                // 인척 관계: 같은 세력에 인척이 있으면 충성도가 서서히
                // 오르고 이반 확률이 절반으로 줄어 배신이 어려워집니다.
                bool hasInLaw = MarriageSystem.HasInLawInFaction(
                    this, id, factionId);
                if (hasInLaw && loyalty < 90) loyalty++;
                loyalty = Math.Max(0, Math.Min(100, loyalty));
                OfficerLoyalty[id] = loyalty;

                int defectChance = 35 - loyalty;
                // 신뢰도 낮은 장수는 충성이 흔들릴 때 더 쉽게
                // 배신하고, 신뢰도 높은 장수는 버팁니다.
                defectChance += (60 - TrustOf(id)) / 2;
                if (hasInLaw) defectChance /= 2;
                if (loyalty < 35 && !PrisonerOf.ContainsKey(id) && !DeadOfficers.Contains(id)
                    && !IsOfficerAway(id) && !Travelling(id)
                    && rng.Next(100) < defectChance)
                {
                    Officer o;
                    if (Data == null ||
                        !Data.OfficerById.TryGetValue(id, out o)) continue;
                    ClearDepartingOfficer(id,f);
                    OfficerFaction.Remove(id);
                    OfficerCity.Remove(id);
                    OfficerLoyalty.Remove(id);
                    RecordBetrayal(id, 18, "trust_reason_defect");
                    string msg = L.F("log_defected", L.Name(o),
                        FactionName(factionId));
                    AddLog(msg);
                    if (factionId == PlayerFactionId) Alerts.Add(msg);
                }
            }
        }

        // ---------- 사망 / 후계 ----------

        /// <summary>
        /// 연초 사망 처리: 사망 연도가 지난 장수는 사망합니다.
        /// 몰년 미상이라도 생년 기준 80세 이상이면 확률로 사망합니다.
        /// 군주 사망 시 후계자를 세우고, 후계자가 없으면 세력이 멸망합니다.
        /// </summary>
        public void ProcessDeaths(System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            if (Data == null || Data.Officers == null) return;
            foreach (Officer o in Data.Officers)
            {
                if (o == null || string.IsNullOrEmpty(o.id)) continue;
                if (DeadOfficers.Contains(o.id)) continue;
                bool died = false;
                int lifeBonus = TravelEvents.LifeBonusOf(this, o.id);
                if (o.death > 0 && o.death + lifeBonus < Year) died = true;
                else if (o.death == 0 && o.birth > 0 &&
                         Year - o.birth >= 80 + lifeBonus)
                {
                    int chance = Math.Min(60,
                        (Year - o.birth - 75 - lifeBonus) * 3);
                    died = rng.Next(100) < chance;
                }
                if (!died) continue;
                DeadOfficers.Add(o.id);
                if (IsPlayerOfficer(o.id))
                {
                    // 플레이어 장수가 죽으면 군주 모드로 이어갑니다.
                    PlayerOfficerId = "";
                    string deadMsg = L.F("log_player_officer_died",
                        L.Name(o));
                    AddLog(deadMsg);
                    Alerts.Add(deadMsg);
                }

                string factionId;
                bool assigned = OfficerFaction.TryGetValue(o.id, out factionId);
                bool wasPrisoner = PrisonerOf.ContainsKey(o.id);
                if (wasPrisoner)
                {
                    ClearPrisoner(o.id);
                }
                if (!assigned && !wasPrisoner)
                {
                    // 재야 장수 사망은 조용히, 배우자 기록만 정리
                    MarriageSystem.OnOfficerDeath(this, o.id, null,
                        "natural", rng);
                    continue;
                }

                OfficerFaction.Remove(o.id);
                OfficerCity.Remove(o.id);
                OfficerLoyalty.Remove(o.id);
                string msg = L.F("log_died", L.Name(o)) +
                             (AgeOf(o) >= 0 ? L.F("log_died_age", AgeOf(o)) : "");
                AddLog(msg);
                if (assigned && factionId == PlayerFactionId) Alerts.Add(msg);

                FactionState f;
                if (assigned && Factions.TryGetValue(factionId, out f) &&
                    f.RulerOfficerId == o.id)
                    ChooseSuccessor(factionId, L.F("reason_death", L.Name(o)));
                // 과부 혼인관계 이벤트(후계자 선정 뒤 군주 기준)
                MarriageSystem.OnOfficerDeath(this, o.id,
                    assigned ? factionId : null, "natural", rng);
            }
            UpdateFactionAlive();
        }

        /// <summary>
        /// 군주 공석 시 후계자 선정: 매력·통솔·정치 합이 가장 높은 장수.
        /// 후계자가 없으면 도시가 중립이 되고 세력이 멸망합니다.
        /// </summary>
        public void ChooseSuccessor(string factionId, string reason)
        {
            FactionState f;
            if (string.IsNullOrEmpty(factionId) ||
                !Factions.TryGetValue(factionId, out f)) return;
            Officer best = null;
            int bestScore = -1;
            foreach (KeyValuePair<string, string> kv in OfficerFaction)
            {
                if (kv.Value != factionId) continue;
                Officer o;
                if (Data == null ||
                    !Data.OfficerById.TryGetValue(kv.Key, out o) ||
                    o.stats == null) continue;
                int score = o.stats.charm * 2 + o.stats.leadership +
                            o.stats.politics;
                if (score > bestScore) { bestScore = score; best = o; }
            }
            if (best == null)
            {
                // 소속 장수가 없으면 재야 장수를 추대합니다 (군주만 있던 세력 보호)
                List<Officer> free = FreeOfficers();
                if (free.Count > 0 && CitiesOf(factionId).Count > 0)
                {
                    best = free[0];
                    JoinFaction(best.id, factionId, 100);
                }
            }
            if (best == null)
            {
                f.RulerOfficerId = null;
                foreach (CityState cs in Cities.Values)
                {
                    if (cs.OwnerFactionId == factionId)
                    {
                        cs.OwnerFactionId = "Neutral";
                        cs.Morale = Math.Max(10, cs.Morale - 10);
                    }
                }
                string msg = L.F("log_no_successor", reason,
                    FactionName(factionId));
                AddLog(msg);
                if (factionId == PlayerFactionId) Alerts.Add(msg);
                UpdateFactionAlive();
                return;
            }
            f.RulerOfficerId = best.id;
            OfficerLoyalty[best.id] = 100;
            OfficerLastActiveTurn[best.id] = TurnCount;
            // 군주 교체 충격으로 전 장수 충성도 -5
            foreach (KeyValuePair<string, string> kv in OfficerFaction)
                if (kv.Value == factionId && kv.Key != best.id)
                    AddLoyalty(kv.Key, -5);
            string succession = L.F("log_succession", reason, L.Name(best),
                FactionName(factionId));
            AddLog(succession);
            Alerts.Add(succession);
        }

        // ---------- 도시 명령 ----------

        public enum CityCommand { Develop, Conscript, Search, Pacify, Cultivate, Commerce, Train }

        public static int CommandCost(CityCommand command)
        {
            switch (command)
            {
                case CityCommand.Develop: return 300;
                case CityCommand.Conscript: return 300;
                case CityCommand.Search: return 300;
                case CityCommand.Pacify: return 200;
                case CityCommand.Cultivate: return 150;
                case CityCommand.Commerce: return 200;
                case CityCommand.Train: return 200;
                default: return 300;
            }
        }

        public static string CommandName(CityCommand command)
        {
            switch (command)
            {
                case CityCommand.Develop: return L.Get("cmd_develop");
                case CityCommand.Conscript: return L.Get("cmd_conscript");
                case CityCommand.Search: return L.Get("cmd_search");
                case CityCommand.Pacify: return L.Get("cmd_pacify");
                case CityCommand.Cultivate: return L.Get("cmd_cultivate_auto");
                case CityCommand.Commerce: return L.Get("cmd_commerce_auto");
                case CityCommand.Train: return L.Get("cmd_train_auto");
                default: return L.Get("cmd_generic");
            }
        }

        /// <summary>명령별 기대 효과 점수. 관련 능력치 가중합에
        /// 기력·병 상태를 반영합니다. 자동 배치 최적화와 효과
        /// 등급 표시의 기준입니다.</summary>
        public float CommandEffectScore(Officer o, CityCommand command)
        {
            if (o == null || o.stats == null) return 0f;
            float lead = EffectiveStat(o, "leadership");
            float might = EffectiveMight(o);
            float intel = EffectiveIntelligence(o);
            float politics = EffectiveStat(o, "politics");
            float charm = EffectiveStat(o, "charm");
            float score;
            switch (command)
            {
                case CityCommand.Develop:
                    score = politics * 0.8f + intel * 0.2f; break;
                case CityCommand.Cultivate:
                    score = politics * 0.85f + lead * 0.15f; break;
                case CityCommand.Conscript:
                    score = lead * 0.7f + charm * 0.3f; break;
                case CityCommand.Train:
                    score = lead * 0.8f + might * 0.2f; break;
                case CityCommand.Search:
                    score = intel * 0.6f + charm * 0.4f; break;
                case CityCommand.Commerce:
                    score = intel * 0.7f + politics * 0.3f; break;
                default: // Pacify: 민심·치안
                    score = charm * 0.45f + might * 0.35f +
                        lead * 0.20f; break;
            }
            int stamina = EconomyUnits.StaminaOf(this, o.id);
            if (stamina < 25) score *= 0.85f;
            else if (stamina < 50) score *= 0.95f;
            int illness = EconomyUnits.IllnessOf(this, o.id);
            if (illness == 1) score *= 0.8f;
            else if (illness >= 2) score *= 0.6f;
            return score;
        }

        public static string CommandEffectGrade(float score)
        {
            if (score >= 90f) return "S";
            if (score >= 80f) return "A";
            if (score >= 65f) return "B";
            if (score >= 50f) return "C";
            return "D";
        }

        public bool ReadyForMission(string id)=>!string.IsNullOrEmpty(id) &&
            !IsOfficerAway(id) &&
            EconomyUnits.StaminaOf(this,id)>=EconomyUnits.CommandStaminaCost;

        /// <summary>이번 턴 명령을 맡을 수 있는 도시 내 장수.
        /// 기력 부족·사망·포로는 제외하고, AI는 가벼운 병부터
        /// 명령을 거부합니다(플레이어는 무리 가능).</summary>
        public List<Officer> EligibleCommandOfficers(string cityId,
            string factionId)
        {
            var result = new List<Officer>();
            FactionState faction;
            bool isPlayer = Factions.TryGetValue(factionId,
                out faction) && faction.IsPlayer;
            foreach (Officer o in OfficersIn(cityId))
            {
                string f;
                if (!OfficerFaction.TryGetValue(o.id, out f) ||
                    f != factionId) continue;
                if (o.stats == null || DeadOfficers.Contains(o.id) ||
                    PrisonerOf.ContainsKey(o.id)) continue;
                if (!ReadyForMission(o.id)) continue;
                if (!isPlayer &&
                    EconomyUnits.IllnessOf(this, o.id) >= 1) continue;
                result.Add(o);
            }
            return result;
        }

        public bool HasFactionOfficersIn(string cityId, string factionId)
        {
            foreach (Officer o in OfficersIn(cityId))
            {
                string f;
                if (OfficerFaction.TryGetValue(o.id, out f) &&
                    f == factionId && !DeadOfficers.Contains(o.id) &&
                    !PrisonerOf.ContainsKey(o.id))
                    return true;
            }
            return false;
        }

        public bool CityCommandDoneThisTurn(CityState cs,
            CityCommand command)
        {
            return cs != null && cs.CommandDoneTurns != null &&
                (int)command < cs.CommandDoneTurns.Length &&
                cs.CommandDoneTurns[(int)command] == TurnCount;
        }

        private void MarkCityCommandDone(CityState cs,
            CityCommand command)
        {
            if (cs == null) return;
            cs.LastCommandTurn = TurnCount;
            if (cs.CommandDoneTurns == null ||
                cs.CommandDoneTurns.Length < 7)
                cs.CommandDoneTurns =
                    new[] { -1, -1, -1, -1, -1, -1, -1 };
            cs.CommandDoneTurns[(int)command] = TurnCount;
        }

        /// <summary>
        /// 도시 명령 담당 배치 계획. 한 번의 배치 계획에서는 7개 명령에 서로 다른 장수를 배치해 기대 효과
        /// 합이 최대가 되게 합니다(헝가리안 알고리즘). 플레이어가
        /// 직접 지정한 담당은 먼저 고정하고 나머지만 최적화합니다.
        /// 이미 끝낸 명령 종류와 행동 완료 장수는 제외됩니다.
        /// </summary>
        public Dictionary<CityCommand, Officer>
            OptimalCommandAssignments(string cityId, string factionId)
        {
            var plan = new Dictionary<CityCommand, Officer>();
            CityState cs;
            if (string.IsNullOrEmpty(cityId) ||
                !Cities.TryGetValue(cityId, out cs)) return plan;
            var commands = new List<CityCommand>();
            foreach (CityCommand cmd in
                     Enum.GetValues(typeof(CityCommand)))
                if (!CityCommandDoneThisTurn(cs, cmd))
                    commands.Add(cmd);
            List<Officer> officers =
                EligibleCommandOfficers(cityId, factionId);
            if (commands.Count == 0 || officers.Count == 0)
                return plan;

            var usedOfficers = new HashSet<string>();
            var remaining = new List<CityCommand>();
            // 수동 지정 고정 (중복 지정은 먼저 온 명령만 인정)
            foreach (CityCommand cmd in commands)
            {
                Officer manual = null;
                if (cs.CommandOfficerIds != null &&
                    (int)cmd < cs.CommandOfficerIds.Length &&
                    !string.IsNullOrEmpty(
                        cs.CommandOfficerIds[(int)cmd]))
                    foreach (Officer o in officers)
                        if (o.id == cs.CommandOfficerIds[(int)cmd] &&
                            !usedOfficers.Contains(o.id))
                            manual = o;
                if (manual != null)
                {
                    plan[cmd] = manual;
                    usedOfficers.Add(manual.id);
                }
                else remaining.Add(cmd);
            }
            var pool = new List<Officer>();
            foreach (Officer o in officers)
                if (!usedOfficers.Contains(o.id)) pool.Add(o);
            if (remaining.Count == 0 || pool.Count == 0) return plan;

            // 헝가리안: 정사각 행렬로 패딩해 이익 최대화.
            // 장수제 플레이어 장수는 +5 보너스로 가장 잘 맞는
            // 명령 하나에 우선 배치되되 전부를 맡지는 않습니다.
            int n = Math.Max(remaining.Count, pool.Count);
            var profit = new int[n + 1, n + 1];
            for (int i = 0; i < remaining.Count; i++)
                for (int j = 0; j < pool.Count; j++)
                {
                    float score = CommandEffectScore(pool[j],
                        remaining[i]);
                    if (IsOfficerMode &&
                        pool[j].id == PlayerOfficerId)
                        score += 5f;
                    profit[i + 1, j + 1] =
                        (int)Math.Round(score * 100f);
                }
            int[] assignment = HungarianMax(profit, n);
            for (int i = 0; i < remaining.Count; i++)
            {
                int j = assignment[i + 1] - 1;
                if (j >= 0 && j < pool.Count)
                    plan[remaining[i]] = pool[j];
            }
            return plan;
        }

        /// <summary>이익 행렬(1-indexed n×n) 최대화 배정.
        /// assignment[row] = column (1-indexed).</summary>
        private static int[] HungarianMax(int[,] profit, int n)
        {
            var u = new int[n + 1];
            var v = new int[n + 1];
            var p = new int[n + 1];   // p[col] = row
            var way = new int[n + 1];
            for (int i = 1; i <= n; i++)
            {
                p[0] = i;
                int j0 = 0;
                var minv = new int[n + 1];
                var used = new bool[n + 1];
                for (int j = 0; j <= n; j++) minv[j] = int.MaxValue;
                do
                {
                    used[j0] = true;
                    int i0 = p[j0];
                    int delta = int.MaxValue;
                    int j1 = 0;
                    for (int j = 1; j <= n; j++)
                    {
                        if (used[j]) continue;
                        // 비용 = -이익 으로 변환한 축소비용
                        int cur = -profit[i0, j] - u[i0] - v[j];
                        if (cur < minv[j])
                        {
                            minv[j] = cur;
                            way[j] = j0;
                        }
                        if (minv[j] < delta)
                        {
                            delta = minv[j];
                            j1 = j;
                        }
                    }
                    for (int j = 0; j <= n; j++)
                    {
                        if (used[j]) { u[p[j]] += delta; v[j] -= delta; }
                        else minv[j] -= delta;
                    }
                    j0 = j1;
                } while (p[j0] != 0);
                do
                {
                    int j1 = way[j0];
                    p[j0] = p[j1];
                    j0 = j1;
                } while (j0 != 0);
            }
            var assignment = new int[n + 1];
            for (int j = 1; j <= n; j++)
                if (p[j] != 0) assignment[p[j]] = j;
            return assignment;
        }

        /// <summary>명령 담당 장수 수동 지정. 다른 명령에 이미
        /// 지정된 장수면 두 명령의 담당을 서로 바꿉니다(중복 금지).
        /// 행동 완료 장수는 지정할 수 없습니다.</summary>
        public bool SetCommandOfficer(string cityId,
            CityCommand command, string officerId)
        {
            CityState cs;
            if (string.IsNullOrEmpty(cityId) ||
                !Cities.TryGetValue(cityId, out cs)) return false;
            if (cs.CommandOfficerIds == null ||
                cs.CommandOfficerIds.Length < 7)
                cs.CommandOfficerIds =
                    new[] { "", "", "", "", "", "", "" };
            if (string.IsNullOrEmpty(officerId))
            {
                cs.CommandOfficerIds[(int)command] = "";
                return true;
            }
            bool eligible = false;
            foreach (Officer o in EligibleCommandOfficers(cityId,
                         cs.OwnerFactionId))
                if (o.id == officerId) eligible = true;
            if (!eligible) return false;
            string previous = cs.CommandOfficerIds[(int)command];
            for (int i = 0; i < cs.CommandOfficerIds.Length; i++)
            {
                if (i == (int)command) continue;
                if (cs.CommandOfficerIds[i] == officerId)
                    cs.CommandOfficerIds[i] = previous ?? "";
            }
            cs.CommandOfficerIds[(int)command] = officerId;
            return true;
        }

        /// <summary>수동 지정을 모두 지우고 자동 최적 배치로 복귀.</summary>
        public void ClearCommandOfficers(string cityId)
        {
            CityState cs;
            if (!string.IsNullOrEmpty(cityId) &&
                Cities.TryGetValue(cityId, out cs))
                cs.CommandOfficerIds =
                    new[] { "", "", "", "", "", "", "" };
        }

        /// <summary>명령 담당 장수: 최적 배치 계획에서 이 명령에
        /// 배정된 장수 (없으면 null — 행동 가능 장수 부족).</summary>
        public Officer BestOfficerForCommand(string cityId,
            string factionId, CityCommand command)
        {
            Officer o;
            if (OptimalCommandAssignments(cityId, factionId)
                .TryGetValue(command, out o)) return o;
            // 배치 계획에 이 명령 담당이 없어도(도시 장수가
            // 명령 수보다 적을 때) 행동 가능한 장수가 있으면
            // 그중 가장 잘 맞는 장수가 맡습니다. 계획은 제안일
            // 뿐이라, 직접 실행하려는 명령이 담당 없음으로
            // 막히면 안 됩니다 (훈련 버튼이 꺼지던 문제).
            Officer best = null;
            float bestScore = float.MinValue;
            foreach (Officer cand in EligibleCommandOfficers(
                         cityId, factionId))
            {
                float score = CommandEffectScore(cand, command);
                if (IsOfficerMode && cand.id == PlayerOfficerId)
                    score += 5f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = cand;
                }
            }
            return best;
        }

        public bool PlayerAssignment(out CityState city,out CityCommand task)
        {
            city=null;
            task=default;
            var player=PlayerOfficer??RulerOf(PlayerFactionId);
            if(player==null || GameOver || InCustody || SpyDispatch.Busy(this,player.id) ||
                !OfficerCity.TryGetValue(player.id,out var home) || !Cities.TryGetValue(home,out city) ||
                city.OwnerFactionId!=PlayerFactionId || !ReadyForMission(player.id))return false;
            foreach(var pair in OptimalCommandAssignments(home,PlayerFactionId))
                if(pair.Value.id==player.id){
                    // Do not silently assign another job after the current one is finished.
                    // The office may explicitly assign another if stamina remains.
                    bool assigned=city.CommandOfficerIds!=null && (int)pair.Key<city.CommandOfficerIds.Length &&
                        city.CommandOfficerIds[(int)pair.Key]==player.id;
                    if(!assigned && (OfficerActedThisTurn(player.id) || !IsOfficerMode))return false;
                    task=pair.Key;
                    return true;
                }
            return false;
        }

        public static int AssignmentMerit(CityCommand task)=>task==CityCommand.Cultivate?6:4;

        public int AssignmentChance(Officer actor,CityCommand task) =>
            Math.Min(95,Math.Max(5,15+(int)(CommandEffectScore(actor,task)*.8f)));

        // Routine support work is separate from city-wide orders. It must not
        // repeat their large gains or charge a full command for every aide.
        public void MonthlyOfficerDuties(System.Random rng)
        {
            var completed=new HashSet<string>();
            foreach(var pair in OfficerFaction){
                string id=pair.Key;
                if(!Factions.TryGetValue(pair.Value,out var f) || !f.Alive || pair.Value=="Neutral" ||
                    f.RulerOfficerId==id || IsPlayerOfficer(id) || DeadOfficers.Contains(id) ||
                    PrisonerOf.ContainsKey(id) || OfficerActedThisTurn(id) || !ReadyForMission(id) ||
                    Travelling(id) || EconomyUnits.IllnessOf(this,id)>0 ||
                    !OfficerCity.TryGetValue(id,out var home) || !Cities.TryGetValue(home,out var c) ||
                    c.OwnerFactionId!=f.Id || !Data.OfficerById.TryGetValue(id,out var o) || o.stats==null)
                    continue;
                var stats=o.stats;
                CityCommand task;
                if(stats.might>stats.intelligence)
                    task=stats.leadership>stats.might ? CityCommand.Train : CityCommand.Pacify;
                else task=stats.politics>=stats.intelligence ? CityCommand.Cultivate : CityCommand.Commerce;
                bool success=rng.Next(100)<AssignmentChance(o,task);
                EconomyUnits.SpendStamina(this,o,EconomyUnits.CommandStaminaCost,rng);
                OfficerLastActiveTurn[id]=TurnCount;
                if(!success)continue;
                MissionMerit(id,task,AssignmentMerit(task)/2);
                // Cap the local impact at one point per field per month.
                if(!completed.Add(home+"|"+task))continue;
                switch(task){
                    case CityCommand.Train: if(c.Training<90)c.Training=Math.Min(90f,c.Training+1);break;
                    case CityCommand.Pacify: if(c.Security<85)c.Security++;break;
                    case CityCommand.Cultivate: if(c.Cultivation<85)c.Cultivation++;break;
                    case CityCommand.Commerce: if(c.Commerce<85)c.Commerce++;break;
                }
            }
        }

        public string AutoAssignment(System.Random rng)
        {
            if(!PlayerAssignment(out var city,out var task))return null;
            var officer=PlayerOfficer??RulerOf(PlayerFactionId);
            int cost=CommandCost(task);
            if(PlayerFaction.Gold<cost){
                string shortage=CommandName(task)+" · 수도 금 부족 ("+cost+")";
                AddLog(shortage);
                return shortage;
            }
            if(rng==null)rng=new System.Random();
            int chance=AssignmentChance(officer,task);
            string result;
            if(rng.Next(100)<chance){
                string message=ExecuteCityCommand(PlayerFactionId,city.Id,task,rng);
                if(message==null)return null;
                result=message+" · 공적 +"+AssignmentMerit(task);
            }else{
                PlayerFaction.Gold-=cost;
                MarkCityCommandDone(city,task);
                OfficerLastActiveTurn[officer.id]=TurnCount;
                EconomyUnits.SpendStamina(this,officer,EconomyUnits.CommandStaminaCost,rng);
                result=L.Name(officer)+" · "+CommandName(task)+" 실패 · 공적 +0";
                AddLog(result);
            }
            return result;
        }

        private static int CommandStat(Officer executor, CityCommand command)
        {
            if (executor == null || executor.stats == null) return 40;
            switch (command)
            {
                case CityCommand.Develop:
                case CityCommand.Cultivate: return executor.stats.politics;
                case CityCommand.Conscript:
                case CityCommand.Train: return executor.stats.leadership;
                case CityCommand.Search:
                case CityCommand.Commerce: return executor.stats.intelligence;
                default: return executor.stats.charm +
                    executor.stats.might / 3 +
                    executor.stats.leadership / 4;
            }
        }

        /// <summary>
        /// 도시 명령 실행 (도시당 턴 1회). 실행 장수는 관련 능력치 최고 장수 자동 선정.
        /// 개발: 개발도 상승 / 징병: 병력 추가(민심 소폭 하락) /
        /// 수색: 재야 장수 발견·등용 기회 / 민심 안정: 민심 상승.
        /// </summary>
        public string ExecuteCityCommand(string factionId, string cityId,
            CityCommand command, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive) return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, command)) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId, command);
            // 행동 가능 장수가 없으면 명령 불가 (전원 행동 완료/병).
            // 장수가 아예 없는 도시만 관청 처리로 허용합니다.
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            int cost = CommandCost(command);
            if (f.Gold < cost) return null;
            f.Gold -= cost;
            MarkCityCommandDone(cs, command);

            int stat = CommandStat(executor, command) -
                (executor != null
                    ? EconomyUnits.StatPenaltyOf(this, executor.id) : 0) +
                (executor != null ? RankTierOf(executor.id) : 0);
            SkillEffects execEff = SkillEffectsOf(executor);
            string who = executor != null ? L.Name(executor) : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }

            string msg;
            switch (command)
            {
                case CityCommand.Develop:
                {
                    int gain = 3 + stat / 20 +
                        (execEff != null ? execEff.develop_bonus : 0);
                    cs.Development = Math.Min(100, cs.Development + gain);
                    cs.Morale = Math.Min(100, cs.Morale + 2);
                    // 치수 복구: 무력 높은 장수가 인력 동원·복구에서 유리
                    int repair = 15 + (executor != null
                        ? EffectiveMight(executor) / 4 + stat / 10 : 0);
                    bool hadDamage = cs.WaterDamage > 0;
                    cs.WaterDamage = Math.Max(0, cs.WaterDamage - repair);
                    if (hadDamage && executor != null)
                    {
                        AddExp(executor.id, "politics", 2);
                        AddExp(executor.id, "might", 2);
                    }
                    msg = L.F("log_cmd_develop", L.Name(cs.Def), who,
                        cs.Development);
                    break;
                }
                case CityCommand.Conscript:
                {
                    int gain = 300 + stat * 8;
                    if (execEff != null)
                        gain = gain * (100 + execEff.conscript_pct) / 100;
                    int cap = cs.TroopCap * 13 / 10;
                    cs.Troops = Math.Min(cap, cs.Troops + gain);
                    cs.Morale = Math.Max(5, cs.Morale - 3);
                    // 수동 훈련 상한 90 (자동 상한은 담당 통솔 비례)
                    cs.Training = Math.Min(90f, cs.Training + 6f);
                    msg = L.F("log_cmd_conscript", L.Name(cs.Def), who,
                        cs.Troops);
                    break;
                }
                case CityCommand.Cultivate:
                {
                    // 자동 개간 명령: 미니게임 없이 처리되며 상한은
                    // 실행 장수 정치에 비례합니다(정치 100이면 100).
                    // 구독 자동개간이 켜져 있으면 굳이 명령을 쓰지 않아도
                    // 매월 유지/상승합니다. 직접 미니게임은 상한 95+수확 보너스.
                    int gain = 4 + stat / 15 +
                        (execEff != null ? execEff.develop_bonus / 2 : 0);
                    int cultivateCap = (int)Math.Round(
                        EconomyUnits.AutoCapForScore(stat,
                            EconomyUnits.AutoCultivationKind));
                    cs.Cultivation = Math.Min(cultivateCap,
                        cs.Cultivation + gain);
                    cs.Morale = Math.Min(100, cs.Morale + 1);
                    msg = L.F("log_cmd_cultivate", L.Name(cs.Def), who,
                        cs.Cultivation);
                    break;
                }
                case CityCommand.Commerce:
                {
                    // 자동 상업 명령: 도박 없이 수치만, 상한은
                    // 실행 장수 지력에 비례합니다(지력 100이면 100).
                    // 자동상업 구독이 켜져 있으면 매월 유지/상승하고,
                    // 직접 룰렛은 상한 95와 큰 자금 득실을 노립니다.
                    // 지력이 높을수록 상승폭이 크고 하락 위험이 줄어듭니다.
                    int gain = 2 + stat / 18 + rng.Next(5) - 2;
                    if (stat >= 80) gain += 2;
                    int commerceCap = (int)Math.Round(
                        EconomyUnits.AutoCapForScore(stat,
                            EconomyUnits.AutoCommerceKind));
                    cs.Commerce = Math.Max(10, Math.Min(
                        commerceCap, cs.Commerce + gain));
                    if (executor != null)
                        AddExp(executor.id, "intelligence", 1);
                    msg = L.F("log_cmd_commerce", L.Name(cs.Def), who,
                        cs.Commerce);
                    break;
                }
                case CityCommand.Pacify:
                {
                    int gain = 8 + stat / 10 +
                        (execEff != null ? execEff.pacify_bonus : 0);
                    cs.Morale = Math.Min(100, cs.Morale + gain);
                    // 수동 치안 상한 90 (자동 상한은 담당 능력 비례).
                    // 무력 높은 장수일수록 치안 상승폭이 큽니다.
                    int securityGain = 12 + (executor != null
                        ? EffectiveMight(executor) / 12 : 0);
                    cs.Security = Math.Min(90, cs.Security + securityGain);
                    msg = L.F("log_cmd_pacify", L.Name(cs.Def), who,
                        cs.Morale);
                    break;
                }
                case CityCommand.Train:
                {
                    // 자동 훈련 명령: 미니게임 없이 담당 통솔 비례
                    // 자동 상한(최대 90)까지만 오르고 경험치는 +1뿐.
                    // 직접 훈련 미니게임은 상한 95와 등급 경험치를 노립니다.
                    float beforeTraining = cs.Training;
                    float trainCap = EconomyUnits.AutoCapForScore(stat,
                        EconomyUnits.AutoTrainingKind);
                    cs.Training = Math.Min(trainCap, cs.Training +
                        3f + stat / 20f);
                    if (executor != null)
                        AddExp(executor.id, "leadership", 1);
                    msg = L.F("log_cmd_train", L.Name(cs.Def), who,
                        (int)Math.Round(beforeTraining),
                        (int)Math.Round(cs.Training));
                    break;
                }
                default: // Search
                {
                    List<Officer> free = FreeOfficers();
                    int searchChance = 30 + stat / 3 +
                        (execEff != null ? execEff.search_bonus : 0);
                    if (free.Count == 0 || !ConsumeOutcome(
                            SearchOutcomeKey(TurnCount, cityId),
                            searchChance, rng))
                    {
                        msg = L.F("log_cmd_search_none", L.Name(cs.Def), who);
                        break;
                    }
                    Officer found = free[rng.Next(Math.Min(50, free.Count))];
                    if (rng.Next(100) < RecruitChance(factionId, found, 0) + 10)
                    {
                        ResetMeritForFaction(found.id, factionId, true);
                        OfficerFaction[found.id] = factionId;
                        OfficerCity[found.id] = cityId;
                        OfficerLoyalty[found.id] = 55;
                        OfficerLastActiveTurn[found.id] = TurnCount;
                        msg = L.F("log_cmd_search_recruited",
                            L.Name(cs.Def), who, L.Name(found));
                        if (factionId == PlayerFactionId) Alerts.Add(msg);
                    }
                    else
                    {
                        msg = L.F("log_cmd_search_failed",
                            L.Name(cs.Def), who, L.Name(found));
                    }
                    break;
                }
            }
            if (executor != null)
                MissionMerit(executor.id,command,AssignmentMerit(command));
            AddLog(msg);
            // 내정 수행 중 드물게 적국 첩자 조우 (플레이어만)
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, command, rng);
            return msg;
        }

        // ---------- 미니게임 패스 원칙 ----------
        // 미니게임은 선택 사항입니다. 시작 전에는 자동 명령으로,
        // 도중에는 자동 성과 수준(score 하한)으로 언제든 넘길 수
        // 있어 반복 플레이 피로를 강제하지 않습니다. 퍼펙트급
        // 경험치·수동 상한은 직접 플레이의 보상으로만 남습니다.
        // 패스 하한은 담당 능력치 비례: 0→0.15, 50→0.525,
        // 90→0.825, 100→0.90. 수동 퍼펙트(1.0)는 직접 플레이 보상.
        public static float PassFloorForStat(float stat)
        {
            float s = Math.Max(0f, Math.Min(100f, stat));
            return Math.Min(0.90f, 0.15f + s * 0.0075f);
        }

        public static float PassScore(float currentScore, float stat)
        {
            return Math.Max(PassFloorForStat(stat),
                Math.Max(0f, Math.Min(1f, currentScore)));
        }

        /// <summary>미니게임을 열지 않고 자동 명령으로 패스.</summary>
        public string PassMinigame(string factionId, string cityId,
            CityCommand command, System.Random rng)
        {
            if(factionId==PlayerFactionId && PlayerAssignment(out var assigned,out var duty) &&
                assigned.Id==cityId && duty==command)return AutoAssignment(rng);
            return ExecuteCityCommand(factionId, cityId, command, rng);
        }

        /// <summary>
        /// 훈련 미니게임 결과 적용. 부대 지휘 타이밍 게임에서 빨리
        /// 정확히 진형을 갖출수록 score가 높습니다. 자동훈련 구독/
        /// 자동 명령은 담당 통솔 비례 상한(최대 90)만 유지하고
        /// 경험치가 거의 오르지 않지만, 수동 훈련은 상한 95까지
        /// 오르고 퍼펙트급에서 통솔 경험치가 크게 쌓입니다.
        /// 비용·도시 명령 턴·장수 기력은 자동 명령과 같은 규칙입니다.
        /// </summary>
        public string ApplyTrainingResult(string factionId, string cityId,
            float score01, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, CityCommand.Train))
                return null;
            int cost = CommandCost(CityCommand.Train);
            if (f.Gold < cost) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Train);
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            f.Gold -= cost;
            MarkCityCommandDone(cs, CityCommand.Train);
            int stat = CommandStat(executor, CityCommand.Train) -
                (executor != null
                    ? EconomyUnits.StatPenaltyOf(this, executor.id) : 0) +
                (executor != null ? RankTierOf(executor.id) : 0);
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }
            float score = Math.Max(0f, Math.Min(1f, score01));
            int before = (int)Math.Round(cs.Training);
            float gain = 3f + score * 14f + stat / 25f;
            cs.Training = Math.Min(EconomyUnits.TrainingManualCap,
                cs.Training + gain);
            int after = (int)Math.Round(cs.Training);
            int meritGain = 0;
            int expGain = 0;
            if (executor != null)
            {
                meritGain = (int)Math.Round(score * 35f);
                MissionMerit(executor.id, CityCommand.Train, meritGain);
                expGain = AddGradeExp(executor.id, "leadership", score);
            }
            if (score >= 0.9f)
                cs.Morale = Math.Min(100, cs.Morale + 2);
            string msg = L.F("log_training_result", L.Name(cs.Def), who,
                before, after,
                L.Get(GradeKey(GradeOf(score))), expGain, meritGain);
            AddLog(msg);
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, CityCommand.Train, rng);
            return msg;
        }

        /// <summary>
        /// 개간 미니게임(팜류) 결과 적용. score01은 작업 완료율+시간 보너스
        /// 0~1. 자동개간 구독/자동 명령과 달리 상한 95까지 오르고
        /// 수확 보너스 자금이 들어옵니다. 비용·도시 명령 턴·장수 기력은
        /// 자동 명령과 같은 규칙으로 소모합니다. 실패하면 null.
        /// </summary>
        public string ApplyFarmResult(string factionId, string cityId,
            float score01, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, CityCommand.Cultivate))
                return null;
            int cost = CommandCost(CityCommand.Cultivate);
            if (f.Gold < cost) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Cultivate);
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            f.Gold -= cost;
            MarkCityCommandDone(cs, CityCommand.Cultivate);
            int stat = CommandStat(executor, CityCommand.Cultivate) -
                (executor != null
                    ? EconomyUnits.StatPenaltyOf(this, executor.id) : 0) +
                (executor != null ? RankTierOf(executor.id) : 0);
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }
            float score = Math.Max(0f, Math.Min(1f, score01));
            int before = cs.Cultivation;
            int gain = (int)Math.Round(3f + score * 15f + stat / 20f);
            cs.Cultivation = Math.Min(EconomyUnits.CultivationManualCap,
                cs.Cultivation + gain);
            int harvest = (int)Math.Round(score *
                (cs.Def.importance * 35f + score * 260f + stat));
            f.Gold += harvest;
            if (executor != null)
            {
                // 수확 보너스 일부는 장수 개인돈으로, 성과는 공적으로 누적
                AddPersonalGold(executor.id, harvest / 5);
                MissionMerit(executor.id, CityCommand.Cultivate, (int)Math.Round(score * 30f));
                AddGradeExp(executor.id, "politics", score);
            }
            cs.Morale = Math.Min(100, cs.Morale + (score >= 0.8f ? 3 : 1));
            string msg = L.F("log_farm_result", L.Name(cs.Def), who,
                before, cs.Cultivation, harvest);
            AddLog(msg);
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, CityCommand.Cultivate, rng);
            return msg;
        }


        /// <summary>
        /// 도시개발 미니게임(색깔 주스 옮겨담기) 결과 적용.
        /// 완료 병 수만큼 개발도가 오르고, 전부 완료하면 보너스가
        /// 붙습니다. 비용·명령 턴·기력은 자동 개발과 같은 규칙이며
        /// 치수 복구도 성과에 비례해 함께 진행됩니다.
        /// </summary>
        public string ApplyJuiceSortResult(string factionId,
            string cityId, int completedBottles, int totalColors,
            float score01, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, CityCommand.Develop))
                return null;
            int cost = CommandCost(CityCommand.Develop);
            if (f.Gold < cost) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Develop);
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            f.Gold -= cost;
            MarkCityCommandDone(cs, CityCommand.Develop);
            int stat = CommandStat(executor, CityCommand.Develop) -
                (executor != null
                    ? EconomyUnits.StatPenaltyOf(this, executor.id) : 0) +
                (executor != null ? RankTierOf(executor.id) : 0);
            SkillEffects execEff = SkillEffectsOf(executor);
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }
            float score = Math.Max(0f, Math.Min(1f, score01));
            int done = Math.Max(0, Math.Min(totalColors,
                completedBottles));
            int before = cs.Development;
            int gain = 1 + done * 2 +
                (int)Math.Round(score * 4f) + stat / 25 +
                (execEff != null ? execEff.develop_bonus : 0);
            if (totalColors > 0 && done >= totalColors) gain += 3;
            cs.Development = Math.Min(100, cs.Development + gain);
            cs.Morale = Math.Min(100, cs.Morale +
                (done >= totalColors ? 3 : 1));
            int repair = (int)Math.Round(
                (10f + score * 25f) *
                (executor != null
                    ? 0.7f + EffectiveMight(executor) / 200f : 1f));
            bool hadDamage = cs.WaterDamage > 0;
            cs.WaterDamage = Math.Max(0, cs.WaterDamage - repair);
            if (executor != null)
            {
                MissionMerit(executor.id, CityCommand.Develop, (int)Math.Round(score * 30f));
                AddGradeExp(executor.id, "politics", score);
                if (hadDamage) AddExp(executor.id, "might", 2);
            }
            string msg = L.F("log_juice_result", L.Name(cs.Def), who,
                done, totalColors, before, cs.Development);
            AddLog(msg);
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, CityCommand.Develop, rng);
            return msg;
        }


        /// <summary>
        /// 징병 미니게임(보석 슈팅) 결과 적용. 떨어진 보석이
        /// 병사로 변한 수만큼 병력이 늘고, 통솔·매력이 높을수록
        /// 병사 1명당 징병량이 큽니다. 민심은 자동 징병과 같은
        /// -3이 기본이되 매력이 높거나 성과가 좋으면 덜 떨어집니다.
        /// 비용·명령 턴·기력은 자동 명령과 같은 규칙입니다.
        /// </summary>
        public string ApplyGemConscriptResult(string factionId,
            string cityId, int soldiers, float score01,
            System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, CityCommand.Conscript))
                return null;
            int cost = CommandCost(CityCommand.Conscript);
            if (f.Gold < cost) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Conscript);
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            f.Gold -= cost;
            MarkCityCommandDone(cs, CityCommand.Conscript);
            int stat = CommandStat(executor, CityCommand.Conscript) -
                (executor != null
                    ? EconomyUnits.StatPenaltyOf(this, executor.id) : 0) +
                (executor != null ? RankTierOf(executor.id) : 0);
            int charm = executor != null
                ? EffectiveStat(executor, "charm") : 40;
            SkillEffects execEff = SkillEffectsOf(executor);
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }
            float score = Math.Max(0f, Math.Min(1f, score01));
            int perSoldier = 22 + stat / 5 + charm / 8;
            int gain = Math.Max(0, soldiers) * perSoldier;
            if (execEff != null)
                gain = gain * (100 + execEff.conscript_pct) / 100;
            int before = cs.Troops;
            int cap = cs.TroopCap * 13 / 10;
            cs.Troops = Math.Min(cap, cs.Troops + gain);
            int moraleLoss = 3;
            if (charm >= 80) moraleLoss--;
            if (score >= 0.9f) moraleLoss--;
            cs.Morale = Math.Max(5, cs.Morale -
                Math.Max(1, moraleLoss));
            cs.Training = Math.Min(90f, cs.Training + 6f);
            if (executor != null)
            {
                MissionMerit(executor.id, CityCommand.Conscript, (int)Math.Round(score * 30f));
                AddGradeExp(executor.id, "leadership", score);
            }
            string msg = L.F("log_gem_result", L.Name(cs.Def), who,
                Math.Max(0, soldiers), before, cs.Troops);
            AddLog(msg);
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, CityCommand.Conscript, rng);
            return msg;
        }


        /// <summary>
        /// 상업 룰렛 미니게임 결과 적용. 상업 발달은 확실한 도박이라
        /// 룰렛으로 결정됩니다. 지력이 높을수록 유리한 칸이 많고
        /// 배당 배수가 크며 미리보기/추가 회전이 붙습니다(미니게임
        /// 화면에서 반영). score01은 순이익/베팅 기반 성과 0~1,
        /// factionNet/personalNet은 베팅 정산 순액(양수면 획득,
        /// 음수면 손실)입니다. 자동상업 구독/자동 명령과 달리
        /// 상한 95까지 오를 수 있지만 크게 잃으면 상업수치가
        /// 떨어집니다. 비용·명령 턴·기력은 자동 명령과 같은 규칙.
        /// </summary>
        public string ApplyCommerceRouletteResult(string factionId,
            string cityId, float score01, int factionNet,
            int personalNet, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, CityCommand.Commerce))
                return null;
            int cost = CommandCost(CityCommand.Commerce);
            if (f.Gold < cost + Math.Max(0, -factionNet)) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Commerce);
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            if (personalNet < 0 && (executor == null ||
                PersonalGoldOf(executor.id) < -personalNet)) return null;
            f.Gold -= cost;
            f.Gold += factionNet;
            if (executor != null && personalNet != 0)
                AddPersonalGold(executor.id, personalNet);
            MarkCityCommandDone(cs, CityCommand.Commerce);
            int stat = CommandStat(executor, CityCommand.Commerce) -
                (executor != null
                    ? EconomyUnits.StatPenaltyOf(this, executor.id) : 0) +
                (executor != null ? RankTierOf(executor.id) : 0);
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }
            float score = Math.Max(0f, Math.Min(1f, score01));
            int before = cs.Commerce;
            int gain = (int)Math.Round(-9f + score * 27f + stat / 25f);
            gain = Math.Max(-12, Math.Min(24, gain));
            cs.Commerce = Math.Max(5, Math.Min(
                EconomyUnits.CommerceManualCap, cs.Commerce + gain));
            cs.Morale = Math.Max(5, Math.Min(100, cs.Morale +
                (score >= 0.9f ? 3 : score < 0.3f ? -3 : 0)));
            if (executor != null)
            {
                MissionMerit(executor.id, CityCommand.Commerce, (int)Math.Round(score * 30f));
                AddGradeExp(executor.id, "intelligence", score);
            }
            string msg = L.F("log_roulette_result", L.Name(cs.Def), who,
                before, cs.Commerce, factionNet + personalNet);
            AddLog(msg);
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, CityCommand.Commerce, rng);
            return msg;
        }

        /// <summary>
        /// 치안 타워디펜스 결과 적용. score01은 방어 성과, damage01은
        /// 도시 피해 비율입니다. 피해 없이 막으면 치안이 크게 오르고
        /// 자동 상한(담당 능력 비례)과 민심 명령 상한(90)을 넘어 95까지 갑니다.
        /// 피해가 크면 상승폭이 줄거나 하락합니다. 성과는 공적으로
        /// 누적되어 진급으로 이어집니다. 비용·명령 턴·기력은 민심
        /// 명령과 같은 규칙입니다. 개인돈 지출은 미니게임 안에서
        /// 이미 차감된 금액(personalSpent)을 기록용으로 받습니다.
        /// </summary>
        public string ApplySecurityDefenseResult(string factionId,
            string cityId, float score01, float damage01,
            int personalSpent, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, CityCommand.Pacify))
                return null;
            int cost = CommandCost(CityCommand.Pacify);
            if (f.Gold < cost) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Pacify);
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            f.Gold -= cost;
            MarkCityCommandDone(cs, CityCommand.Pacify);
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }
            float score = Math.Max(0f, Math.Min(1f, score01));
            float damage = Math.Max(0f, Math.Min(1f, damage01));
            int before = cs.Security;
            int gain = (int)Math.Round(-6f + score * 34f - damage * 20f);
            gain = Math.Max(-8, Math.Min(34, gain));
            cs.Security = Math.Max(5, Math.Min(95, cs.Security + gain));
            cs.Morale = Math.Min(100, cs.Morale +
                (damage <= 0.01f ? 4 : damage > 0.5f ? -3 : 1));
            int meritGain = 0;
            if (executor != null)
            {
                meritGain = Math.Max(0,
                    (int)Math.Round(score * 40f - damage * 12f));
                MissionMerit(executor.id, CityCommand.Pacify, meritGain);
                // 치안 경험치: 통솔 + 무력 (퍼펙트급에서 크게)
                int gradeExp = AddGradeExp(executor.id, "leadership", score);
                AddExp(executor.id, "might", gradeExp / 2);
                if (damage <= 0.01f)
                    AddPersonalGold(executor.id, 50); // 무피해 방어 포상
            }
            string msg = L.F("log_td_result", L.Name(cs.Def), who,
                before, cs.Security, meritGain, personalSpent);
            AddLog(msg);
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, CityCommand.Pacify, rng);
            return msg;
        }

        /// <summary>
        /// 탐색 슬롯머신 결과 적용. 구경꾼이 많을수록, 연고지가 이
        /// 도시/지역에 가까운 재야 장수일수록 만남 확률이 높습니다.
        /// 자동탐색 구독은 수치로만 낮은 확률을 유지하고, 수동 슬롯은
        /// 개인돈 베팅으로 구경꾼을 모아 만남 확률을 더 높입니다.
        /// 성과 등급에 따라 공적과 지력 경험치가 쌓입니다.
        /// </summary>
        public string ApplySearchSlotResult(string factionId, string cityId,
            int crowd, float score01, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            CityState cs;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(cityId) ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (!Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return null;
            if (CityCommandDoneThisTurn(cs, CityCommand.Search))
                return null;
            int cost = CommandCost(CityCommand.Search);
            if (f.Gold < cost) return null;
            Officer executor = BestOfficerForCommand(cityId, factionId,
                CityCommand.Search);
            if (executor == null &&
                HasFactionOfficersIn(cityId, factionId)) return null;
            f.Gold -= cost;
            MarkCityCommandDone(cs, CityCommand.Search);
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                AddLoyalty(executor.id, 1);
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
                MissionMerit(executor.id, CityCommand.Search,
                    (int)Math.Round(Math.Max(0f, Math.Min(1f, score01)) *
                        30f));
                AddGradeExp(executor.id, "intelligence", score01);
            }
            // 만남 후보: 연고지 이 도시 > 같은 주 > 그 외
            var near = new List<Officer>();
            var region = new List<Officer>();
            var far = new List<Officer>();
            foreach (Officer o in FreeOfficers())
            {
                string home = OfficerLife.HomeCityOf(this, o);
                CityState homeState;
                if (home == cityId) near.Add(o);
                else if (home != null &&
                         Cities.TryGetValue(home, out homeState) &&
                         homeState.Def.province == cs.Def.province)
                    region.Add(o);
                else far.Add(o);
            }
            Officer found = null;
            int encounterChance = 15 + Math.Min(60, crowd / 2);
            if (rng.Next(100) < encounterChance)
            {
                if (near.Count > 0 && rng.Next(100) < 70)
                    found = near[rng.Next(near.Count)];
                else if (region.Count > 0 && rng.Next(100) < 70)
                    found = region[rng.Next(region.Count)];
                else if (far.Count > 0)
                    found = far[rng.Next(Math.Min(50, far.Count))];
                else if (near.Count > 0)
                    found = near[rng.Next(near.Count)];
                else if (region.Count > 0)
                    found = region[rng.Next(region.Count)];
            }
            string msg;
            if (found == null)
            {
                msg = L.F("log_slot_none", L.Name(cs.Def), who, crowd);
            }
            else
            {
                if (executor != null)
                    OfficerLife.AddAffinity(this, executor.id, found.id, 10);
                int chance = RecruitChance(factionId, found, 0) + 10 +
                    Math.Min(20, crowd / 5);
                if (rng.Next(100) < chance)
                {
                    JoinFaction(found.id, factionId, 55, true);
                    OfficerCity[found.id] = cityId;
                    msg = L.F("log_slot_recruited", L.Name(cs.Def), who,
                        L.Name(found), crowd);
                    if (factionId == PlayerFactionId) Alerts.Add(msg);
                }
                else
                {
                    // 만남은 했으니 주점에서 다시 볼 수 있게 방문 처리
                    OfficerVisits.RemoveAll(v => v.OfficerId == found.id);
                    OfficerVisits.Add(new OfficerVisit
                    {
                        OfficerId = found.id,
                        CityId = cityId,
                        Reason = "wander",
                        ExpireTurn = TurnCount + 1,
                    });
                    msg = L.F("log_slot_met", L.Name(cs.Def), who,
                        L.Name(found), crowd);
                    if (factionId == PlayerFactionId) Alerts.Add(msg);
                }
            }
            AddLog(msg);
            SpyStakeDuel.TryRollEncounter(this, factionId, cityId,
                executor, CityCommand.Search, rng);
            return msg;
        }


        // ---------- 정찰 / 첩자 정보 ----------

        public const int SpyMissionCost = 300;

        /// <summary>능력치 실효값 (성장·명품 보너스·영구 하락 반영).</summary>
        public int EffectiveStat(Officer o, string stat)
        {
            if (o == null || o.stats == null) return 40;
            int baseStat;
            switch (stat)
            {
                case "leadership": baseStat = o.stats.leadership; break;
                case "might": baseStat = o.stats.might; break;
                case "politics": baseStat = o.stats.politics; break;
                case "charm": baseStat = o.stats.charm; break;
                default: baseStat = o.stats.intelligence; break;
            }
            return Math.Max(1, Math.Min(120, baseStat +
                GrowthOf(o.id, stat) +
                OfficerLife.StatBonus(this, o.id, stat) -
                EconomyUnits.StatPenaltyOf(this, o.id)));
        }

        /// <summary>직접 미니게임 전용 실효 능력치: 실효값 + 책 보너스.
        /// 자동 처리(패스/구독/AI)는 EffectiveStat을 써서 책 효과가
        /// 없습니다.</summary>
        public int ManualStat(Officer o, string stat)
        {
            if (o == null) return 40;
            return Math.Max(1, Math.Min(120,
                EffectiveStat(o, stat) +
                OfficerLife.BookBonusOf(this, o.id)));
        }

        public int EffectiveIntelligence(Officer o)
        {
            return EffectiveStat(o, "intelligence");
        }

        public int EffectiveMight(Officer o)
        {
            return EffectiveStat(o, "might");
        }

        /// <summary>첩자 미션 실행 장수: 세력 내 지력 최고 장수.</summary>
        public Officer BestSpyOfficer(string factionId)
        {
            Officer best = null;
            int bestInt = -1;
            foreach (KeyValuePair<string, string> kv in OfficerFaction)
            {
                if (kv.Value != factionId) continue;
                // 첩자 미션도 주요 행동: 행동 완료·사망·포로 제외
                if (!ReadyForMission(kv.Key) ||
                    !OfficerCity.ContainsKey(kv.Key) || DeadOfficers.Contains(kv.Key) ||
                    PrisonerOf.ContainsKey(kv.Key)) continue;
                Officer o;
                if (Data == null ||
                    !Data.OfficerById.TryGetValue(kv.Key, out o)) continue;
                int intel = EffectiveIntelligence(o);
                if (intel > bestInt) { bestInt = intel; best = o; }
            }
            return best;
        }

        /// <summary>유효한 정보 보고서 중 가장 높은 단계 (없으면 null).</summary>
        public IntelReport BestIntel(string ownerId, string targetId)
        {
            IntelReport best = null;
            foreach (IntelReport r in IntelReports)
            {
                if (r.OwnerFactionId != ownerId ||
                    r.TargetFactionId != targetId ||
                    r.ExpireTurn < TurnCount) continue;
                if (best == null || r.Level > best.Level) best = r;
            }
            return best;
        }

        public int IntelLevelOf(string ownerId, string targetId)
        {
            IntelReport r = BestIntel(ownerId, targetId);
            return r != null ? r.Level : 0;
        }

        /// <summary>외교·교역에는 수도의 쌀만 사용한다.</summary>
        public int RiceStockOf(string factionId)
        {
            var capital=CityAccounts.Capital(this,factionId);
            return capital==null?0:Math.Max(0,capital.StoredRice+Factions[factionId].RiceDelta);
        }

        /// <summary>
        /// 정보 보고서 획득(스냅샷 저장). 같은 대상의 낮은 단계
        /// 보고서는 교체하고, 유효 기간은 단계에 비례합니다.
        /// </summary>
        public IntelReport GrantIntel(string ownerId, string targetId,
            string cityId, int level, bool districtOnly=false)
        {
            FactionState target;
            if (string.IsNullOrEmpty(ownerId) ||
                string.IsNullOrEmpty(targetId) || ownerId == targetId ||
                !Factions.TryGetValue(targetId, out target)) return null;
            level = Math.Max(1, Math.Min(4, level));
            CityState cs = null;
            if (!string.IsNullOrEmpty(cityId))
                Cities.TryGetValue(cityId, out cs);
            if (cs == null || cs.OwnerFactionId != targetId)
            {
                List<CityState> theirs = CitiesOf(targetId);
                cs = theirs.Count > 0 ? theirs[0] : null;
            }
            var report = new IntelReport
            {
                DistrictOnly = districtOnly,
                OwnerFactionId = ownerId,
                TargetFactionId = targetId,
                Level = level,
                CapturedTurn = TurnCount,
                ExpireTurn = TurnCount + 2 + level,
                CityId = cs != null ? cs.Id : "",
                CityTroopsApprox = cs != null
                    ? (cs.Troops + 250) / 500 * 500 : 0,
                CitySecurity = cs != null ? cs.Security : 0,
                CityTraining = cs != null ? (int)cs.Training : 0,
                CityWaterDamage = cs != null ? cs.WaterDamage : 0,
                Gold = target.Gold,
                Rice = RiceStockOf(targetId),
            };
            if (level >= 2)
            {
                var parts = new List<string>();
                foreach (KeyValuePair<string, string> kv in OfficerFaction)
                {
                    if (kv.Value != targetId) continue;
                    string at;
                    if (OfficerCity.TryGetValue(kv.Key, out at))
                        parts.Add(kv.Key + "@" + at);
                }
                report.OfficerLocations = string.Join(";", parts.ToArray());
            }
            if (level >= 3)
            {
                var allies = new List<string>();
                foreach (FactionState other in Factions.Values)
                    if (other.Id != targetId && other.Id != "Neutral" &&
                        AreAllied(targetId, other.Id))
                        allies.Add(other.Id);
                report.AllianceIds = string.Join(",", allies.ToArray());
            }
            IntelReports.RemoveAll(r => r.OwnerFactionId == ownerId &&
                r.TargetFactionId == targetId && r.Level <= level);
            IntelReports.Add(report);
            return report;
        }

        /// <summary>정보 단계 이름 키.</summary>
        public static string IntelLevelKey(int level)
        {
            return "intel_level_" + Math.Max(1, Math.Min(4, level));
        }

        /// <summary>
        /// 수동 첩자 미션(핀볼) 결과 적용. points가 클수록 높은 단계
        /// 정보를 얻습니다(도시→장수 위치→동맹→금/쌀). betTier:
        /// 0 안전 / 1 베팅 / 2 올인. 올인일수록 발각 확률이 크게
        /// 오르고, 발각되면 실행 장수가 포로가 됩니다(군주는 제외,
        /// 대신 충성·기력 패널티). 성과 등급에 따라 공적과 지력
        /// 경험치가 쌓입니다.
        /// </summary>
        public string ApplySpyPinballResult(string factionId,
            string targetFactionId, string cityId, int points,
            int betTier, System.Random rng)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(targetFactionId) ||
                factionId == targetFactionId ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (f.Gold < SpyMissionCost || SpyDispatch.Assigned(this, factionId, targetFactionId)) return null;
            Officer executor = BestSpyOfficer(factionId);
            if (executor == null) return null; // 전원 행동 완료
            if (!SpyDispatch.ManualReturn(this, executor, factionId, targetFactionId, cityId)) return null;
            f.Gold -= SpyMissionCost;
            string who = executor != null ? L.Name(executor)
                : L.Get("executor_official");
            int intel = executor != null
                ? EffectiveIntelligence(executor) : 40;
            if (executor != null)
            {
                OfficerLastActiveTurn[executor.id] = TurnCount;
                EconomyUnits.SpendStamina(this, executor,
                    EconomyUnits.CommandStaminaCost, rng);
            }
            float score = Math.Max(0f, Math.Min(1f, points / 3500f));
            int level = points >= 3000 ? 4
                : points >= 1800 ? 3
                : points >= 900 ? 2
                : points >= 300 ? 1 : 0;
            // 발각 판정: 올인일수록, 점수가 낮을수록 위험. 지력이 높으면 회피.
            int detectChance = SpyDetectChance(intel, betTier, level);
            string spyKey = SpyOutcomeKey(TurnCount, targetFactionId);
            bool caught;
            if (betTier == 0)
                caught = ConsumeOutcome(spyKey, detectChance, rng);
            else
            {
                // 베팅하면 자문 예측(안전 기준)은 무효
                DiscardPreRolled(spyKey);
                caught = rng.Next(100) < detectChance;
            }
            string msg;
            if (caught)
            {
                AddRelation(factionId, targetFactionId, -15);
                if (executor != null && f.RulerOfficerId != executor.id)
                {
                    SpyTrips.RemoveAll(t => t.OfficerId == executor.id);
                    OfficerFaction.Remove(executor.id);
                    OfficerCity.Remove(executor.id);
                    PrisonerOf[executor.id] = targetFactionId;
                    PrisonerOrigin[executor.id] = factionId;
                    PrisonerCity[executor.id] =
                        PrisonCityFor(targetFactionId);
                    PrisonerSinceTurn[executor.id] = TurnCount;
                    PrisonerReleaseTurn[executor.id] = -1;
                    MarriageSystem.TryQueueCaptureEvent(this,
                        targetFactionId, executor.id, factionId,
                        "prisoner", rng);
                    if (targetFactionId == PlayerFactionId)
                        PendingPrisoners.Add(executor.id);
                    else DecidePrisonerAi(executor.id, rng);
                    msg = L.F("log_spy_caught_prisoner", who,
                        FactionName(targetFactionId), points);
                }
                else
                {
                    if (executor != null)
                    {
                        AddLoyalty(executor.id, -8);
                        OfficerStamina[executor.id] = Math.Max(0,
                            EconomyUnits.StaminaOf(this, executor.id) - 30);
                    }
                    msg = L.F("log_spy_caught", who,
                        FactionName(targetFactionId), points);
                }
                // 발각돼도 낮은 단계 정보는 들고 돌아올 수 있습니다.
                if (level >= 2) level = 1;
                if (level >= 1)
                    GrantIntel(factionId, targetFactionId, cityId, level);
                AddLog(msg);
                if (factionId == PlayerFactionId ||
                    targetFactionId == PlayerFactionId)
                    Alerts.Add(msg);
                return msg;
            }
            if (level <= 0)
            {
                msg = L.F("log_spy_none", who,
                    FactionName(targetFactionId), points);
                AddLog(msg);
                return msg;
            }
            GrantIntel(factionId, targetFactionId, cityId, level);
            if (executor != null)
            {
                MissionMerit(executor.id, null, level * 12 +
                    (int)Math.Round(score * 20f));
                AddGradeExp(executor.id, "intelligence", score);
                AddLoyalty(executor.id, 1);
            }
            msg = L.F("log_spy_success", who,
                FactionName(targetFactionId), points,
                L.Get(IntelLevelKey(level)));
            AddLog(msg);
            if (factionId == PlayerFactionId) Alerts.Add(msg);
            return msg;
        }

        /// <summary>
        /// 수동 첩자 잠입 액션 결과 적용. 농지→상가→관청(궁전)
        /// 순차 조사 완료 여부로 정보 단계가 정해집니다
        /// (농지=1단계, +상가=2단계, +관청=3단계,
        /// 전부 완료+탈출=4단계 모든 정보). caught=true(그물에
        /// 잡힘)면 실행 장수가 포로가 됩니다(군주는 제외, 대신
        /// 충성·기력 패널티). autoPass면 자동 잠입 결과로,
        /// 상한 없이 순차 조사 완료분이 반영되고 발각 시
        /// 무력 기반 포로/도망 판정 결과가 caught로 넘어옵니다.
        /// </summary>
        public string ApplySpyInfiltrationResult(string factionId,
            string targetFactionId, string cityId, bool farmDone,
            bool marketDone, bool officeDone, bool caught,
            int kills, bool autoPass, System.Random rng, District? districts = null)
        {
            if (rng == null) rng = new System.Random();
            FactionState f;
            if (string.IsNullOrEmpty(factionId) ||
                string.IsNullOrEmpty(targetFactionId) ||
                factionId == targetFactionId ||
                !Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            if (f.Gold < SpyMissionCost || SpyDispatch.Assigned(this, factionId, targetFactionId)) return null;
            Officer executor = BestSpyOfficer(factionId);
            if (executor == null) return null; // 전원 행동 완료
            if (!SpyDispatch.ManualReturn(this, executor, factionId, targetFactionId, cityId)) return null;
            f.Gold -= SpyMissionCost;
            string who = L.Name(executor);
            // 명마 소지자는 자동·수동 모두 무조건 안 잡힙니다.
            if (caught && OfficerLife.HasHorse(this, executor.id))
                caught = false;
            OfficerLastActiveTurn[executor.id] = TurnCount;
            EconomyUnits.SpendStamina(this, executor,
                EconomyUnits.CommandStaminaCost, rng);
            int doneCount = (farmDone ? 1 : 0) +
                            (marketDone ? 1 : 0) +
                            (officeDone ? 1 : 0);
            // 순차 접두사만 인정: 농지 없이 상가/관청만으로는
            // 단계가 오르지 않습니다.
            int prefix = !farmDone ? 0
                : !marketDone ? 1
                : !officeDone ? 2 : 3;
            int level = prefix >= 3 && !caught ? 4 : prefix;
            District areas = districts ?? ((prefix>=1 ? District.Farm : 0) |
                (prefix>=2 ? District.Market : 0) | (prefix>=3 ? District.Office : 0));
            if (districts.HasValue)
            {
                doneCount = 0;
                for (int bit = 1; bit <= 8; bit <<= 1)
                    if (((int)areas & bit) != 0) doneCount++;
                level = doneCount;
            }
            if (caught) areas &= District.Farm;
            if (Cities.TryGetValue(cityId, out var surveyed))
                DistrictIntel.Record(this, surveyed, factionId, areas, caught ? 1 : level);
            string spyKey = SpyOutcomeKey(TurnCount, targetFactionId);
            if (!autoPass)
            {
                // 수동 잠입은 실제 플레이 결과로 결정되므로
                // 자문 예측(안전 기준)은 폐기합니다.
                DiscardPreRolled(spyKey);
            }
            if (kills > 0)
                AddRelation(factionId, targetFactionId, -2 * kills);
            string msg;
            if (caught)
            {
                AddRelation(factionId, targetFactionId, -15);
                if (f.RulerOfficerId != executor.id)
                {
                    SpyTrips.RemoveAll(t => t.OfficerId == executor.id);
                    OfficerFaction.Remove(executor.id);
                    OfficerCity.Remove(executor.id);
                    PrisonerOf[executor.id] = targetFactionId;
                    PrisonerOrigin[executor.id] = factionId;
                    PrisonerCity[executor.id] =
                        PrisonCityFor(targetFactionId);
                    PrisonerSinceTurn[executor.id] = TurnCount;
                    PrisonerReleaseTurn[executor.id] = -1;
                    MarriageSystem.TryQueueCaptureEvent(this,
                        targetFactionId, executor.id, factionId,
                        "prisoner", rng);
                    if (targetFactionId == PlayerFactionId)
                        PendingPrisoners.Add(executor.id);
                    else if (factionId==PlayerFactionId && !autoPass)
                    {
                        PrisonerCity[executor.id]=PrisonCityFor(targetFactionId,cityId);
                        BeginCustody(executor.id);
                    }
                    else DecidePrisonerAi(executor.id, rng);
                    msg = L.F("log_spy_inf_caught_prisoner", who,
                        FactionName(targetFactionId), doneCount);
                }
                else
                {
                    AddLoyalty(executor.id, -8);
                    OfficerStamina[executor.id] = Math.Max(0,
                        EconomyUnits.StaminaOf(this, executor.id) - 30);
                    msg = L.F("log_spy_inf_caught", who,
                        FactionName(targetFactionId), doneCount);
                }
                // 잡혀도 조사 완료한 정보는 남습니다. 수동은
                // 기존대로 1단계까지, 자동은 완료 건물분까지
                // (전부 완료해도 탈출 못 하면 4단계는 아님).
                if (!autoPass && level >= 2) level = 1;
                if (level > 3) level = 3;
                if (level >= 1)
                    GrantIntel(factionId, targetFactionId, cityId,
                        level,true);
                AddLog(msg);
                if (factionId == PlayerFactionId ||
                    targetFactionId == PlayerFactionId)
                    Alerts.Add(msg);
                return msg;
            }
            if (level <= 0)
            {
                msg = L.F("log_spy_inf_none", who,
                    FactionName(targetFactionId));
                AddLog(msg);
                return msg;
            }
            GrantIntel(factionId, targetFactionId, cityId, level,true);
            float score = Math.Max(0f, Math.Min(1f,
                level / 4f + kills * 0.03f));
            MissionMerit(executor.id, null, level * 14 +
                (int)Math.Round(score * 20f) + kills * 4);
            AddGradeExp(executor.id, "intelligence", score);
            AddLoyalty(executor.id, 1);
            msg = L.F(autoPass ? "log_spy_inf_auto"
                               : "log_spy_inf_success", who,
                FactionName(targetFactionId), doneCount,
                L.Get(IntelLevelKey(level)));
            AddLog(msg);
            if (factionId == PlayerFactionId) Alerts.Add(msg);
            return msg;
        }

        public void UpdateFactionAlive()
        {
            foreach (FactionState f in Factions.Values)
            {
                if (f.Id == "Neutral") continue;
                bool wasAlive = f.Alive;
                int heldCities=CitiesOf(f.Id).Count;
                f.PeakCities=Math.Max(f.PeakCities,heldCities);
                f.Alive = heldCities > 0;
                if (wasAlive && !f.Alive)
                {
                    AddLog(L.F("result_faction_destroyed", L.Name(f.Def)));
                    if (f.Id == PlayerFactionId)
                        Alerts.Add(L.F("result_faction_destroyed", L.Name(f.Def)));
                    // 멸망시킨 세력 귀속: 마지막 점령 세력의 군주가
                    // 멸망 세력 가문(군주 우선, 최대 2건)과 혼인관계
                    // 이벤트를 가질 수 있습니다.
                    string conqueror;
                    if (LastConquerorOf.TryGetValue(f.Id, out conqueror) &&
                        conqueror != f.Id)
                    {
                        var fallCandidates = new List<string>();
                        if (!string.IsNullOrEmpty(f.RulerOfficerId))
                            fallCandidates.Add(f.RulerOfficerId);
                        var ranked = new List<string>();
                        foreach (KeyValuePair<string, string> kv in
                                 OfficerFaction)
                            if (kv.Value == f.Id &&
                                kv.Key != f.RulerOfficerId)
                                ranked.Add(kv.Key);
                        ranked.Sort((a, b) =>
                        {
                            Officer oa, ob;
                            int sa = Data != null &&
                                Data.OfficerById.TryGetValue(a, out oa) &&
                                oa.stats != null
                                ? oa.stats.charm + oa.stats.leadership : 0;
                            int sb = Data != null &&
                                Data.OfficerById.TryGetValue(b, out ob) &&
                                ob.stats != null
                                ? ob.stats.charm + ob.stats.leadership : 0;
                            return sb.CompareTo(sa);
                        });
                        fallCandidates.AddRange(ranked);
                        int queued = 0;
                        var fallRng = new System.Random(
                            TurnCount * 31 + f.Id.GetHashCode());
                        foreach (string candidate in fallCandidates)
                        {
                            if (queued >= 2) break;
                            if (MarriageSystem.TryQueueCaptureEvent(this,
                                    conqueror, candidate, f.Id,
                                    "faction_fall", fallRng))
                                queued++;
                        }
                    }
                    // 멸망 세력의 장수는 재야로, 잡고 있던 포로는 석방
                    List<string> orphaned = new List<string>();
                    foreach (KeyValuePair<string, string> kv in OfficerFaction)
                        if (kv.Value == f.Id) orphaned.Add(kv.Key);
                    foreach (string id in orphaned)
                    {
                        OfficerFaction.Remove(id);
                        OfficerCity.Remove(id);
                        OfficerLoyalty.Remove(id);
                    }
                    List<string> held = new List<string>();
                    foreach (KeyValuePair<string, string> kv in PrisonerOf)
                        if (kv.Value == f.Id) held.Add(kv.Key);
                    foreach (string id in held)
                    {
                        ClearPrisoner(id);
                    }
                }
            }
        }
    }
}
