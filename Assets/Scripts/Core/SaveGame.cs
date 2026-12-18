using System;
using System.Collections.Generic;
using System.IO;
using ThreeDragons.Data;
using UnityEngine;

namespace ThreeDragons.Core
{
    // 저장 파일 DTO. JsonUtility로 직렬화하므로 Dictionary 대신 리스트를 씁니다.

    [Serializable]
    public class SaveFaction
    {
        public string id; public int gold; public bool alive;
        public string ruler_officer_id;
        // v3: 유지보수 구독 / 병종 구성 (구버전 저장은 기본값 보정)
        public bool auto_scout; public bool auto_security;
        public bool auto_water; public bool auto_training;
        // v5: 자동개간 구독 (구버전 저장은 켬 기본값)
        public bool auto_cultivation;
        // v8: 자동탐색 구독 (구버전 저장은 켬 기본값)
        public bool auto_search;
        // v9: 자동 첩자 구독 (구버전 저장은 켬 기본값)
        public bool auto_spy;
        // v10: 자동상업 구독 (구버전 저장은 켬 기본값)
        public bool auto_commerce;
        public string unit_preset;
        public List<float> unit_ratios = new List<float>();
        public List<float> effective_unit_ratios = new List<float>();
        // v4: 전투용 배 투자 비율 (구버전 저장은 세력 기본값 유지)
        public float warship_ratio;
        public float effective_warship_ratio;
        // v12: 군사/모사 등록 (구버전은 미등록/AI 자동 등록)
        public string strategist_officer_id;
        public List<string> advisor_officer_ids = new List<string>();
        // v29: 거병으로 생긴 동적 세력 정의 (구버전은 빈 값)
        public string name_ko; public string name_en;
        public string color; public string capital_city_id;
        // v30: 칭왕/칭제, 옥새/선양, 외교 신뢰도
        public int peak_cities; public int title_rank; public bool has_imperial_seal;
        public bool abdication_granted; public int diplomatic_trust;
        // v34: 외교 쌀 조건 비축 증감
        public int rice_delta;
        // v45: 처형 악명
        public int execution_infamy;
    }

    [Serializable]
    public class SaveCity
    {
        public int stored_gold, stored_rice, reserve_months, grain_trade, grain_gold, grain_tax, grain_shortage, grain_aid;
        public string id; public string owner; public int troops; public int development;
        public int morale; public int last_command_turn;
        // v3: 치안/훈련/재해 피해
        public int security; public float training; public int water_damage;
        // v5: 개간수치 (구버전 저장은 초기 비옥도 기본값)
        public int cultivation;
        // v10: 상업수치 (구버전 저장은 초기 상업 기본값)
        public int commerce;
        // v11: 지정 자동 담당관 id (구버전은 항목별 자동 선정)
        public string auto_officer;
        // v32: 명령 종류별 실행 턴 / 명령별 수동 담당 장수 id
        public List<int> command_done_turns = new List<int>();
        public List<string> command_officers = new List<string>();
    }

    [Serializable]
    public class SaveOfficer
    {
        public string id; public string faction; public string city;
        public int loyalty, unpaid_months; public int last_active_turn;
        // v3: 기력/병/영구 능력치 하락
        public int stamina; public int illness; public int stat_penalty;
        public int last_command_turn;
        // v6: 개인돈/공적 (구버전 저장은 개인돈 100·공적 0 기본값)
        public int personal_gold; public int merit;
        // v7: 보유 명품 id 목록(쉼표 구분)
        public string items;
        // v13: 직무 불가(전투 출정 등) 마지막 턴과 사유 키
        public int away_until_turn; public string away_reason;
        // v42: 세력 합류 턴 / 포로 회유 합류 턴(-1=아님)
        public int joined_turn; public int prisoner_recruit_turn;
        // v44: 공적이 쌓인 세력 (타국 임관 시 공적 초기화 판정)
        public string merit_faction;
    }

    [Serializable]
    public class SaveVisit
    {
        public string officer; public string city;
        public string reason; public int expire_turn;
    }

    [Serializable]
    public class SaveIntel
    {
        public string owner; public string target; public int level;
        public bool district_only; public int captured_turn; public int expire_turn;
        public string city; public int city_troops;
        public int city_security; public int city_training;
        public int city_water_damage;
        public string officer_locations; public string alliance_ids;
        public int gold; public int rice;
    }

    [Serializable]
    public class SavePrisoner
    {
        public string id; public string captor; public string origin;
        // v43: 감옥 수감 도시/시작 턴/형기 만료(-1 무기한)/
        // 마지막 등용 요청 턴 (구버전은 수도 감옥·무기한 기본)
        public string city; public int since_turn;
        public int release_turn; public int last_recruit_turn;
    }

    [Serializable]
    public class SaveRelation { public string pair; public int value; }

    [Serializable]
    public class SaveBook { public string owner; public int volume; public int price; }

    [Serializable]
    public class SaveTravelEvent
    {
        public string officer; public string faction;
        public string from_city; public string to_city;
        public string kind; public string target_officer;
        public int route_security;
    }

    [Serializable]
    public class SaveSpyEncounter
    {
        public string city; public string executor;
        public string spy; public string spy_faction;
        public string command; public int turn;
    }

    [Serializable]
    public class SaveFamilyHostage
    {
        public string officer; public string holder;
        public string kind; public int since_turn; public int bond;
    }

    [Serializable]
    public class SaveSpouse
    {
        public string holder; public string origin_officer;
        public string origin_faction; public string kind;
        public string rank; public int since_turn; public int children;
        // v19: 배우자 본인 여성 장수 id(없으면 빈 값, 구버전은 유도)
        public string spouse_officer;
        // v20: 일반 여성 배우자/원래 집안 이름(주점 도박 일반 손님)
        public string spouse_name_ko; public string spouse_name_en;
        public string origin_name_ko; public string origin_name_en;
        // v21: 일반 여성 랜덤 얼굴 시드/능력치(0이면 미정)
        public int face_seed; public int charm; public int intelligence;
        public int politics; public int housekeeping;
        // v22: 가문 자손 잇기 선택/쿨다운/결과 대기 상태
        public int last_heir_attempt_turn; public int heir_due_turn;
        public bool heir_will_succeed;
        public string heir_gender;
        // v24: 하녀 혼인 제안으로 맺어진 경우 제안한 장수 id
        public string arranged_by;
    }

    [Serializable]
    public class SaveInLaw
    {
        public string officer_a; public string officer_b;
        public string woman_name_ko; public string woman_name_en;
        public string rank; public int since_turn;
    }

    [Serializable]
    public class SaveServant
    {
        public string officer, origin, faction, arranged;
        public int children;
        public string holder; public string name_ko; public string name_en;
        public string origin_name_ko; public string origin_name_en;
        public string kind; public string duty; public int since_turn;
        public int face_seed; public int charm; public int intelligence;
        public int politics; public int housekeeping;
        // v22: 가문 자손 잇기 선택/쿨다운/결과 대기 상태
        public int last_heir_attempt_turn; public int heir_due_turn;
        public bool heir_will_succeed;
        public string heir_gender;
    }

    [Serializable]
    public class SaveMarriageScene
    {
        public string spouse_officer; public string spouse_name_key;
        public string line_key; public string holder;
        public string origin_officer; public string kind;
        public string rank; public int turn;
    }

    [Serializable]
    public class SaveCaptureMarriage
    {
        public string captor; public string holder;
        public string origin_officer; public string origin_faction;
        public string kind; public string source; public int turn;
    }

    [Serializable]
    public class SaveWidowMarriage
    {
        public string faction; public string holder;
        public string dead_officer; public string spouse_officer;
        public string spouse_name_ko; public string spouse_name_en;
        public string record_kind; public string previous_rank;
        public string cause; public int turn;
        public int face_seed; public int charm; public int intelligence;
        public int politics; public int housekeeping;
    }

    [Serializable]
    public class SaveChild
    {
        public string father; public string mother_officer;
        public string mother_name_ko; public string mother_name_en;
        public string mother_rank; public int birth_turn;
        public int birth_year; public int leadership; public int might;
        public int intelligence; public int politics; public int charm;
        public int potential; public string talent_stat;
        public bool matured;
        public string name_ko; public string name_en;
        public string default_name_ko; public string default_name_en;
        public bool is_historical; public bool naming_pending;
        public string historical_child_officer;
        public string gender; public string officer_id;
        public string portrait_id;
    }

    [Serializable]
    public class SaveCustomOfficer
    {
        public int household_seed;
        public int housekeeping;
        public string free_home;

        public string id; public string name_ko; public string name_en;
        public string gender; public int birth;
        public int leadership; public int might; public int intelligence;
        public int politics; public int charm;
        public string portrait_id;
    }

    [Serializable]
    public class SaveOfficerAsset
    {
        public string id; public int personal_gold; public int merit;
        public bool bannerAway;
        public string items;
        // v44: 공적이 쌓인 세력
        public string merit_faction;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 56;
        public List<string> marketSales = new List<string>();
        public List<string> marketHubs = new List<string>();
        public int day=1;
        public List<Journey> journeys=new List<Journey>();
        public string captive;
        public bool offer;
        public List<string> prison_talks;
        public CouncilBook council;
        public List<DistrictIntel> district_reports = new List<DistrictIntel>();
        public List<SpyTrip> spy_trips = new List<SpyTrip>();
        public List<SaveRelation> troop_meals = new List<SaveRelation>();
        public List<TavernAccount> taverns = new List<TavernAccount>();
        public string saved_at;        // 표시용 저장 시각
        public string scenario_id;
        public string scenario_name;
        public string player_faction_id;
        public string player_faction_name;
        // v31: 플레이어 장수(장수제 시작). 구버전/군주 모드는 빈 값
        public string player_officer_id;
        public string player_officer_name;
        public int year;
        public int month;
        public int turn_count;
        public List<SaveFaction> factions = new List<SaveFaction>();
        public List<SaveCity> cities = new List<SaveCity>();
        public List<SaveOfficer> officers = new List<SaveOfficer>();
        public List<SaveRelation> relations = new List<SaveRelation>();
        public List<string> alliances = new List<string>();
        // v30: 혼인동맹 / 동맹 파기 기록 (구버전은 빈 값)
        public List<string> marriage_alliances = new List<string>();
        // v40: 동맹 체결/만료 턴 (구버전은 로드 후 기간 부여)
        public List<SaveRelation> alliance_start =
            new List<SaveRelation>();
        public List<SaveRelation> alliance_until =
            new List<SaveRelation>();
        public List<SaveRelation> broken_alliances =
            new List<SaveRelation>();
        public List<string> log = new List<string>();
        public List<string> dead_officers = new List<string>();
        public List<SavePrisoner> prisoners = new List<SavePrisoner>();
        public List<string> pending_prisoners = new List<string>();
        public List<string> fired_events = new List<string>();
        public List<string> pending_event_ids = new List<string>();
        // v7: 친밀도/경험치/성장/방문 (구버전은 빈 값 기본)
        public List<SaveRelation> affinity = new List<SaveRelation>();
        public List<SaveRelation> exp = new List<SaveRelation>();
        public List<SaveRelation> growth = new List<SaveRelation>();
        public List<SaveVisit> visits = new List<SaveVisit>();
        // v9: 첩자 정보 보고서 (구버전은 빈 값 기본)
        public List<SaveIntel> intel = new List<SaveIntel>();
        // v12: 외교 상황 (전쟁/불가침 만료, 호의 누적, 제안 쿨다운)
        public List<SaveRelation> war_until = new List<SaveRelation>();
        public List<SaveRelation> nonaggression_until =
            new List<SaveRelation>();
        public List<SaveRelation> diplomatic_goodwill =
            new List<SaveRelation>();
        public List<SaveRelation> last_diplomacy =
            new List<SaveRelation>();
        // v13: 방출 원한 (pair="장수id|원한대상세력id", value=강도)
        public List<SaveRelation> grudges = new List<SaveRelation>();
        // v13: FA 시장 (pair=장수id, value=방출 턴)
        public List<SaveRelation> free_agents = new List<SaveRelation>();
        // v14: 이동 이벤트 대기열 / 상인 호의 / 화타 수명 보너스
        public List<SaveTravelEvent> pending_travel_events =
            new List<SaveTravelEvent>();
        public List<SaveRelation> merchant_goodwill =
            new List<SaveRelation>();
        public List<SaveRelation> life_bonus_years =
            new List<SaveRelation>();
        // v15: 주점 도박 빚 / 누적 횟수
        public List<SaveRelation> gambling_debt =
            new List<SaveRelation>();
        public List<SaveRelation> gambling_plays =
            new List<SaveRelation>();
        // v16: 적국 첩자 조우 대기열 / 가족 인질·의탁·가문 관계 /
        // 소속 없는 장수(포로 등)의 개인돈·공적·명품
        public List<SaveSpyEncounter> pending_spy_encounters =
            new List<SaveSpyEncounter>();
        public List<SaveFamilyHostage> family_hostages =
            new List<SaveFamilyHostage>();
        public List<SaveOfficerAsset> officer_assets =
            new List<SaveOfficerAsset>();
        // v17: 혼인관계 (정실/측실, 자식 수)
        public List<SaveSpouse> spouses = new List<SaveSpouse>();
        // v18: 포로/세력 멸망 혼인관계 선택 대기열
        public List<SaveCaptureMarriage> pending_capture_marriages =
            new List<SaveCaptureMarriage>();
        // v25: 과부 혼인관계 선택 대기열 (구버전은 빈 값 기본)
        public List<SaveWidowMarriage> pending_widow_marriages =
            new List<SaveWidowMarriage>();
        // v20: 일반 여성 배우자 이름은 spouses 항목에 포함(구버전 빈 값)
        // v19: 유명 여성 혼인 특별 연출 발생 기록/대기열
        public List<string> shown_marriage_scenes =
            new List<string>();
        public List<SaveMarriageScene> pending_marriage_scenes =
            new List<SaveMarriageScene>();
        // v21: 하녀(가사 담당) 기록 (구버전은 빈 값 기본)
        public List<SaveServant> servants = new List<SaveServant>();
        // v22: 배우자/하녀 항목의 자손 잇기 상태 (구버전은 미선택 기본)
        // v23: 친밀도 혼인 제안 쿨다운 (pair="청혼|아버지", value=가능 턴)
        public List<SaveRelation> marriage_proposal_cooldown =
            new List<SaveRelation>();
        // v24: 하녀 혼인 제안으로 생긴 인척 관계 (구버전은 빈 값 기본)
        public List<SaveInLaw> inlaw_relations =
            new List<SaveInLaw>();
        // v26: 자식 유전 능력치 기록 (구버전은 빈 값 기본)
        public List<SaveChild> children_records =
            new List<SaveChild>();
        // v27: 유저 등록 신무장 정의 (구버전은 빈 값 기본)
        public List<SaveCustomOfficer> custom_officers =
            new List<SaveCustomOfficer>();
        // v28: 사병 / 단체 술 대접·연회 쿨다운 (구버전은 빈 값 기본)
        public List<SaveRelation> private_troops =
            new List<SaveRelation>();
        // v36: 장수 쌍 원한/악연 (pair="품은장수>대상장수")
        public List<SaveRelation> pair_grudges =
            new List<SaveRelation>();
        public List<SaveRelation> pair_grudge_last_encounter =
            new List<SaveRelation>();
        // v37: 소장 책 권수 (구버전은 빈 값 기본)
        public List<SaveRelation> venue_spending = new List<SaveRelation>();
        public List<FacilityShift> facility_shifts = new List<FacilityShift>();
        public List<SaveRelation> last_reading = new List<SaveRelation>();
        public List<SaveBook> book_prices = new List<SaveBook>();
        public List<SaveRelation> officer_books =
            new List<SaveRelation>();
        // v38: 함께 술 마신 쌍 호감도 쿨다운 (구버전은 빈 값 기본)
        public List<SaveRelation> pair_drink_affinity_last_turn =
            new List<SaveRelation>();
        // v39: 장수 신뢰도/배신 횟수/마지막 배신 턴
        // (구버전은 역사 초기값에서 시작)
        public List<SaveRelation> officer_trust =
            new List<SaveRelation>();
        public List<SaveRelation> officer_betrayals =
            new List<SaveRelation>();
        public List<SaveRelation> officer_last_betrayal_turn =
            new List<SaveRelation>();
        // v41: 이번 달 약탈한 조세 행렬 id
        public List<string> raided_tax_caravans =
            new List<string>();
        // v35: 취기 단계+턴 인코딩
        public List<SaveRelation> officer_drunk =
            new List<SaveRelation>();
        public List<SaveRelation> last_group_drink_turn =
            new List<SaveRelation>();
        public List<SaveRelation> last_banquet_turn =
            new List<SaveRelation>();
        // v33: 개인 자택 호감도/상호작용 쿨다운/담당 일
        // (pair="주인장수id|구성원키", 구버전은 빈 값 기본)
        public List<SaveRelation> residence_affinity =
            new List<SaveRelation>();
        public List<SaveRelation> residence_last_interaction_turn =
            new List<SaveRelation>();
        public List<SaveRelation> residence_duty =
            new List<SaveRelation>();
    }

    /// <summary>
    /// 슬롯 3개 저장/불러오기. 파일은 Application.persistentDataPath 아래
    /// threedragons_save_{슬롯}.json 으로 저장됩니다.
    /// </summary>
    public static class SaveGame
    {
        public const int SlotCount = 3;

        private static string PathFor(int slot)
        {
            return Path.Combine(Application.persistentDataPath,
                "threedragons_save_" + slot + ".json");
        }

        public static SaveData Capture(GameState state)
        {
            if (state == null || state.Scenario == null) return new SaveData();
            CityAccounts.SyncAll(state);
            SaveData d = new SaveData
            {
                saved_at = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                scenario_id = state.Scenario.id,
                scenario_name = L.YearText(state.Scenario.year) + " " +
                    L.Name(state.Scenario),
                player_faction_id = state.PlayerFactionId,
                player_faction_name = state.FactionName(state.PlayerFactionId),
                player_officer_id = state.PlayerOfficerId ?? "",
                captive = state.CustodyId, offer = state.CustodyOffer,
                prison_talks = new List<string>(state.CustodyTalks),
                player_officer_name = state.PlayerOfficer != null
                    ? L.Name(state.PlayerOfficer) : "",
                year = state.Year,
                month = state.Month,
                turn_count = state.TurnCount,
            };
            foreach (FactionState f in state.Factions.Values)
            {
                SaveFaction sf = new SaveFaction
                {
                    id = f.Id, gold = f.Gold, alive = f.Alive,
                    ruler_officer_id = f.RulerOfficerId ?? "",
                    auto_scout = f.AutoScout,
                    auto_security = f.AutoSecurity,
                    auto_water = f.AutoWater,
                    auto_training = f.AutoTraining,
                    auto_cultivation = f.AutoCultivation,
                    auto_search = f.AutoSearch,
                    auto_spy = f.AutoSpy,
                    auto_commerce = f.AutoCommerce,
                    unit_preset = f.UnitPreset ?? "balanced",
                    warship_ratio = f.WarshipRatio,
                    effective_warship_ratio = f.EffectiveWarshipRatio,
                    strategist_officer_id = f.StrategistOfficerId ?? "",
                    name_ko = f.Def != null ? f.Def.name_ko ?? "" : "",
                    name_en = f.Def != null ? f.Def.name_en ?? "" : "",
                    color = f.Def != null ? f.Def.color ?? "" : "",
                    capital_city_id = f.Def != null
                        ? f.Def.capital_city_id ?? "" : "",
                    peak_cities = f.PeakCities, title_rank = f.TitleRank,
                    has_imperial_seal = f.HasImperialSeal,
                    abdication_granted = f.AbdicationGranted,
                    diplomatic_trust = f.DiplomaticTrust,
                    rice_delta = f.RiceDelta,
                    execution_infamy = f.ExecutionInfamy,
                };
                if (f.AdvisorOfficerIds != null)
                    sf.advisor_officer_ids.AddRange(f.AdvisorOfficerIds);
                if (f.UnitRatios != null)
                    sf.unit_ratios.AddRange(f.UnitRatios);
                if (f.EffectiveUnitRatios != null)
                    sf.effective_unit_ratios.AddRange(f.EffectiveUnitRatios);
                d.factions.Add(sf);
            }
            foreach (CityState cs in state.Cities.Values)
                d.cities.Add(new SaveCity
                {
                    id = cs.Id, owner = cs.OwnerFactionId,
                    stored_gold = cs.StoredGold, stored_rice = cs.StoredRice,
                    reserve_months=cs.ReserveMonths, grain_trade=cs.GrainTrade,
                    grain_gold=cs.GrainGold, grain_tax=cs.GrainTax, grain_shortage=cs.GrainShortage, grain_aid=cs.GrainAid,
                    troops = cs.Troops, development = cs.Development,
                    morale = cs.Morale, last_command_turn = cs.LastCommandTurn,
                    security = cs.Security, training = cs.Training,
                    water_damage = cs.WaterDamage,
                    cultivation = cs.Cultivation,
                    commerce = cs.Commerce,
                    auto_officer = cs.AutoOfficerId ?? "",
                    command_done_turns = cs.CommandDoneTurns != null
                        ? new List<int>(cs.CommandDoneTurns)
                        : new List<int>(),
                    command_officers = cs.CommandOfficerIds != null
                        ? new List<string>(cs.CommandOfficerIds)
                        : new List<string>(),
                });
            foreach (KeyValuePair<string, string> kv in state.OfficerFaction)
            {
                string city;
                state.OfficerCity.TryGetValue(kv.Key, out city);
                int lastActive;
                state.OfficerLastActiveTurn.TryGetValue(kv.Key, out lastActive);
                int lastCommand;
                if (!state.OfficerLastCommandTurn.TryGetValue(kv.Key,
                        out lastCommand))
                    lastCommand = -1; // 미행동 (0턴 행동과 구분)
                int awayUntil;
                state.OfficerAwayUntilTurn.TryGetValue(kv.Key,
                    out awayUntil);
                string awayReason;
                state.OfficerAwayReason.TryGetValue(kv.Key,
                    out awayReason);
                int joinedTurn, prisonerRecruitTurn;
                if (!state.OfficerJoinedTurn.TryGetValue(kv.Key,
                        out joinedTurn))
                    joinedTurn = -1;
                if (!state.OfficerPrisonerRecruitTurn.TryGetValue(
                        kv.Key, out prisonerRecruitTurn))
                    prisonerRecruitTurn = -1;
                d.officers.Add(new SaveOfficer
                {
                    id = kv.Key, faction = kv.Value, city = city ?? "",
                    loyalty = state.LoyaltyOf(kv.Key),
                    unpaid_months = state.UnpaidMonths.TryGetValue(kv.Key,out int unpaid)?unpaid:0,
                    last_active_turn = lastActive,
                    stamina = EconomyUnits.StaminaOf(state, kv.Key),
                    illness = EconomyUnits.IllnessOf(state, kv.Key),
                    stat_penalty =
                        EconomyUnits.StatPenaltyOf(state, kv.Key),
                    last_command_turn = lastCommand,
                    personal_gold = state.PersonalGoldOf(kv.Key),
                    merit = state.MeritOf(kv.Key),
                    merit_faction = state.MeritFactionOf(kv.Key),
                    items = string.Join(",", OfficerLife.ItemsOf(state,
                        kv.Key).ConvertAll(i => i.Id).ToArray()),
                    away_until_turn = awayUntil,
                    away_reason = awayReason ?? "",
                    joined_turn = joinedTurn,
                    prisoner_recruit_turn = prisonerRecruitTurn,
                });
            }
            d.dead_officers.AddRange(state.DeadOfficers);
            foreach (KeyValuePair<string, string> kv in state.PrisonerOf)
            {
                string origin, prisonCity;
                int since, release, lastRecruit;
                state.PrisonerOrigin.TryGetValue(kv.Key, out origin);
                state.PrisonerCity.TryGetValue(kv.Key, out prisonCity);
                state.PrisonerSinceTurn.TryGetValue(kv.Key, out since);
                if (!state.PrisonerReleaseTurn.TryGetValue(kv.Key,
                        out release)) release = -1;
                if (!state.PrisonerLastRecruitTurn.TryGetValue(kv.Key,
                        out lastRecruit)) lastRecruit = -1;
                d.prisoners.Add(new SavePrisoner
                {
                    id = kv.Key, captor = kv.Value, origin = origin ?? "",
                    city = prisonCity ?? "", since_turn = since,
                    release_turn = release,
                    last_recruit_turn = lastRecruit,
                });
            }
            d.pending_prisoners.AddRange(state.PendingPrisoners);
            d.fired_events.AddRange(state.FiredEvents);
            d.pending_event_ids.AddRange(state.PendingEventIds);
            foreach (KeyValuePair<string, int> kv in state.Relations)
                d.relations.Add(new SaveRelation { pair = kv.Key, value = kv.Value });
            d.alliances.AddRange(state.Alliances);
            d.marriage_alliances.AddRange(state.MarriageAlliances);
            foreach (KeyValuePair<string, int> kv in
                     state.AllianceStartTurn)
                d.alliance_start.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.AllianceUntilTurn)
                d.alliance_until.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, string> kv in
                     state.BrokenAllianceRecord)
            {
                int turn = 0;
                string[] parts = (kv.Value ?? "").Split('|');
                if (parts.Length > 1) int.TryParse(parts[1], out turn);
                d.broken_alliances.Add(new SaveRelation
                    { pair = kv.Key + "#" + kv.Value, value = turn });
            }
            foreach (KeyValuePair<string, int> kv in state.WarUntilTurn)
                d.war_until.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.NonAggressionUntilTurn)
                d.nonaggression_until.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.DiplomaticGoodwill)
                d.diplomatic_goodwill.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.LastDiplomacyTurn)
                d.last_diplomacy.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerGrudgeFaction)
                d.grudges.Add(new SaveRelation
                {
                    pair = kv.Key + "|" + kv.Value,
                    value = state.GrudgeOf(kv.Key),
                });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerFreeAgentSinceTurn)
                d.free_agents.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (PendingTravelEvent e in state.PendingTravelEvents)
                d.pending_travel_events.Add(new SaveTravelEvent
                {
                    officer = e.OfficerId, faction = e.FactionId ?? "",
                    from_city = e.FromCityId ?? "",
                    to_city = e.ToCityId, kind = e.Kind,
                    target_officer = e.TargetOfficerId ?? "",
                    route_security = e.RouteSecurity,
                });
            foreach (KeyValuePair<string, int> kv in
                     state.MerchantGoodwill)
                d.merchant_goodwill.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerLifeBonusYears)
                d.life_bonus_years.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (var pair in state.TroopMealRemainders)
                d.troop_meals.Add(new SaveRelation { pair = pair.Key, value = pair.Value });
            foreach (var account in state.Taverns.Values)
                d.taverns.Add(account.Copy());
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerGamblingDebt)
                d.gambling_debt.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerGamblingPlays)
                d.gambling_plays.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (PendingSpyEncounter e in
                     state.PendingSpyEncounters)
                d.pending_spy_encounters.Add(new SaveSpyEncounter
                {
                    city = e.CityId ?? "",
                    executor = e.ExecutorOfficerId ?? "",
                    spy = e.SpyOfficerId ?? "",
                    spy_faction = e.SpyFactionId ?? "",
                    command = e.Command ?? "",
                    turn = e.Turn,
                });
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFamilyHeldBy)
            {
                string kind;
                state.OfficerFamilyHostageKind.TryGetValue(kv.Key,
                    out kind);
                int since;
                state.OfficerFamilyHostageSinceTurn.TryGetValue(kv.Key,
                    out since);
                d.family_hostages.Add(new SaveFamilyHostage
                {
                    officer = kv.Key,
                    holder = kv.Value ?? "",
                    kind = kind ?? "",
                    since_turn = since,
                    bond = SpyStakeDuel.FamilyBondOf(state, kv.Key),
                });
            }
            // 가문 관계 수치는 인질 해제 후에도 남을 수 있어 따로 저장
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerFamilyBond)
                if (!state.OfficerFamilyHeldBy.ContainsKey(kv.Key))
                    d.family_hostages.Add(new SaveFamilyHostage
                    {
                        officer = kv.Key,
                        holder = "",
                        kind = "",
                        since_turn = 0,
                        bond = kv.Value,
                    });
            d.marketHubs.AddRange(state.MarketHubs);
            foreach(var sale in state.MarketSales) d.marketSales.Add(sale.Key+"|"+string.Join("|",sale.Value));
            var assetIds = new HashSet<string>();
            foreach (string id in state.OfficerPersonalGold.Keys)
                assetIds.Add(id);
            foreach (string id in state.OfficerMerit.Keys)
                assetIds.Add(id);
            foreach (string id in state.OfficerMeritFaction.Keys)
                assetIds.Add(id);
            foreach(string id in state.OfficerAwayUntilTurn.Keys)
                if(!state.OfficerFaction.ContainsKey(id))assetIds.Add(id);
            foreach (string id in state.OfficerItems.Keys)
                assetIds.Add(id);
            foreach (string id in assetIds)
                d.officer_assets.Add(new SaveOfficerAsset
                {
                    id = id,
                    personal_gold = state.PersonalGoldOf(id),
                    bannerAway = !state.OfficerFaction.ContainsKey(id) && state.IsOfficerAway(id),
                    merit = state.MeritOf(id),
                    merit_faction = state.MeritFactionOf(id),
                    items = string.Join(",",
                        OfficerLife.ItemsOf(state, id)
                            .ConvertAll(i => i.Id).ToArray()),
                });
            foreach (SpouseRecord spouse in state.OfficerSpouses)
                if (spouse != null)
                    d.spouses.Add(new SaveSpouse
                    {
                        holder = spouse.HolderOfficerId ?? "",
                        origin_officer = spouse.OriginOfficerId ?? "",
                        origin_faction = spouse.OriginFactionId ?? "",
                        kind = spouse.Kind ?? "",
                        rank = spouse.Rank ?? "secondary",
                        since_turn = spouse.SinceTurn,
                        children = Math.Max(0, spouse.Children),
                        spouse_officer =
                            spouse.SpouseOfficerId ?? "",
                        spouse_name_ko = spouse.SpouseNameKo ?? "",
                        spouse_name_en = spouse.SpouseNameEn ?? "",
                        origin_name_ko = spouse.OriginNameKo ?? "",
                        origin_name_en = spouse.OriginNameEn ?? "",
                        face_seed = spouse.FaceSeed,
                        charm = spouse.Charm,
                        intelligence = spouse.Intelligence,
                        politics = spouse.Politics,
                        housekeeping = spouse.Housekeeping,
                        last_heir_attempt_turn =
                            spouse.LastHeirAttemptTurn,
                        heir_due_turn = spouse.HeirDueTurn,
                        heir_will_succeed = spouse.HeirWillSucceed,
                        heir_gender = spouse.HeirGender ?? "",
                        arranged_by =
                            spouse.ArrangedByOfficerId ?? "",
                    });
            foreach (HouseholdServantRecord sv in state.OfficerServants)
                if (sv != null)
                    d.servants.Add(new SaveServant
                    {
                        holder = sv.HolderOfficerId ?? "",
                        officer=sv.OfficerId, origin=sv.OriginId, faction=sv.OriginFaction,
                        arranged=sv.Arranged, children=sv.Children,
                        name_ko = sv.NameKo ?? "",
                        name_en = sv.NameEn ?? "",
                        origin_name_ko = sv.OriginNameKo ?? "",
                        origin_name_en = sv.OriginNameEn ?? "",
                        kind = sv.Kind ?? "",
                        duty = sv.Duty ?? "yard",
                        since_turn = sv.SinceTurn,
                        face_seed = sv.FaceSeed,
                        charm = sv.Charm,
                        intelligence = sv.Intelligence,
                        politics = sv.Politics,
                        housekeeping = sv.Housekeeping,
                        last_heir_attempt_turn =
                            sv.LastHeirAttemptTurn,
                        heir_due_turn = sv.HeirDueTurn,
                        heir_will_succeed = sv.HeirWillSucceed,
                        heir_gender = sv.HeirGender ?? "",
                    });
            foreach (InLawRelationRecord rel in
                     state.OfficerInLawRelations)
                if (rel != null)
                    d.inlaw_relations.Add(new SaveInLaw
                    {
                        officer_a = rel.OfficerAId ?? "",
                        officer_b = rel.OfficerBId ?? "",
                        woman_name_ko = rel.WomanNameKo ?? "",
                        woman_name_en = rel.WomanNameEn ?? "",
                        rank = rel.Rank ?? "secondary",
                        since_turn = rel.SinceTurn,
                    });
            if (state.Data != null && state.Data.Officers != null)
                foreach (Officer o in state.Data.Officers)
                    if (o != null && !string.IsNullOrEmpty(o.id) &&
                        o.id.StartsWith("custom_"))
                        d.custom_officers.Add(new SaveCustomOfficer
                        {
                            id = o.id,
                            name_ko = o.name_ko ?? "",
                            name_en = o.name_en ?? "",
                            gender = MarriageSystem.IsFemaleOfficer(
                                o.id) ? "female" : "male",
                            birth = o.birth,
                            leadership = o.stats != null
                                ? o.stats.leadership : 50,
                            might = o.stats != null
                                ? o.stats.might : 50,
                            intelligence = o.stats != null
                                ? o.stats.intelligence : 50,
                            politics = o.stats != null
                                ? o.stats.politics : 50,
                            charm = o.stats != null
                                ? o.stats.charm : 50,
                            household_seed=o.household_seed, housekeeping=o.housekeeping,
                            free_home=o.free_home,
                            portrait_id = o.portrait_id ?? "",
                        });
            foreach (ChildRecord child in state.OfficerChildren)
                if (child != null)
                    d.children_records.Add(new SaveChild
                    {
                        father = child.FatherOfficerId ?? "",
                        mother_officer =
                            child.MotherOfficerId ?? "",
                        mother_name_ko = child.MotherNameKo ?? "",
                        mother_name_en = child.MotherNameEn ?? "",
                        mother_rank = child.MotherRank ?? "secondary",
                        birth_turn = child.BirthTurn,
                        birth_year = child.BirthYear,
                        leadership = child.Leadership,
                        might = child.Might,
                        intelligence = child.Intelligence,
                        politics = child.Politics,
                        charm = child.Charm,
                        potential = child.Potential,
                        talent_stat = child.TalentStat ?? "",
                        matured = child.Matured,
                        name_ko = child.NameKo ?? "",
                        name_en = child.NameEn ?? "",
                        default_name_ko =
                            child.DefaultNameKo ?? "",
                        default_name_en =
                            child.DefaultNameEn ?? "",
                        is_historical = child.IsHistorical,
                        naming_pending = child.NamingPending,
                        historical_child_officer =
                            child.HistoricalChildOfficerId ?? "",
                        gender = child.Gender ?? "male",
                        officer_id = child.OfficerId ?? "",
                        portrait_id = child.PortraitId ?? "",
                    });
            foreach (PendingCaptureMarriage ev in
                     state.PendingCaptureMarriages)
                if (ev != null)
                    d.pending_capture_marriages.Add(
                        new SaveCaptureMarriage
                        {
                            captor = ev.CaptorFactionId ?? "",
                            holder = ev.HolderOfficerId ?? "",
                            origin_officer = ev.OriginOfficerId ?? "",
                            origin_faction = ev.OriginFactionId ?? "",
                            kind = ev.Kind ?? "",
                            source = ev.Source ?? "",
                            turn = ev.Turn,
                        });
            foreach (PendingWidowMarriage ev in
                     state.PendingWidowMarriages)
                if (ev != null)
                    d.pending_widow_marriages.Add(
                        new SaveWidowMarriage
                        {
                            faction = ev.FactionId ?? "",
                            holder = ev.HolderOfficerId ?? "",
                            dead_officer = ev.DeadOfficerId ?? "",
                            spouse_officer =
                                ev.SpouseOfficerId ?? "",
                            spouse_name_ko = ev.SpouseNameKo ?? "",
                            spouse_name_en = ev.SpouseNameEn ?? "",
                            record_kind = ev.RecordKind ?? "",
                            previous_rank =
                                ev.PreviousRank ?? "secondary",
                            cause = ev.Cause ?? "natural",
                            turn = ev.Turn,
                            face_seed = ev.FaceSeed,
                            charm = ev.Charm,
                            intelligence = ev.Intelligence,
                            politics = ev.Politics,
                            housekeeping = ev.Housekeeping,
                        });
            foreach (string key in state.ShownMarriageScenes)
                if (!string.IsNullOrEmpty(key))
                    d.shown_marriage_scenes.Add(key);
            foreach (PendingMarriageScene scene in
                     state.PendingMarriageScenes)
                if (scene != null)
                    d.pending_marriage_scenes.Add(
                        new SaveMarriageScene
                        {
                            spouse_officer =
                                scene.SpouseOfficerId ?? "",
                            spouse_name_key =
                                scene.SpouseNameKey ?? "",
                            line_key = scene.LineKey ?? "",
                            holder = scene.HolderOfficerId ?? "",
                            origin_officer =
                                scene.OriginOfficerId ?? "",
                            kind = scene.Kind ?? "",
                            rank = scene.Rank ?? "secondary",
                            turn = scene.Turn,
                        });
            d.log.AddRange(state.Log);
            foreach (KeyValuePair<string, int> kv in state.OfficerAffinity)
                d.affinity.Add(new SaveRelation { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerPrivateTroops)
                if (kv.Value > 0)
                    d.private_troops.Add(new SaveRelation
                        { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.PairGrudge)
                d.pair_grudges.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.PairGrudgeLastEncounterTurn)
                d.pair_grudge_last_encounter.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach(var entry in state.VenueSpending)
                d.venue_spending.Add(new SaveRelation{pair=entry.Key,value=entry.Value});
            d.facility_shifts.AddRange(state.FacilityShifts);
            foreach(var entry in state.LastReading)
                if(entry.Value==state.TurnCount)d.last_reading.Add(new SaveRelation{pair=entry.Key,value=entry.Value});
            foreach(var owner in state.BookPrices)
                foreach(var book in owner.Value)
                    d.book_prices.Add(new SaveBook { owner=owner.Key, volume=book.Key, price=book.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerBooks)
                if (kv.Value > 0)
                    d.officer_books.Add(new SaveRelation
                        { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerDrunk)
                d.officer_drunk.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.PairDrinkAffinityLastTurn)
                d.pair_drink_affinity_last_turn.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerTrust)
                d.officer_trust.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerBetrayals)
                if (kv.Value > 0)
                    d.officer_betrayals.Add(new SaveRelation
                        { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerLastBetrayalTurn)
                d.officer_last_betrayal_turn.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (string caravanId in state.RaidedTaxCaravans)
                d.raided_tax_caravans.Add(caravanId);
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerLastGroupDrinkTurn)
                d.last_group_drink_turn.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.OfficerLastBanquetTurn)
                d.last_banquet_turn.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.ResidenceAffinity)
                d.residence_affinity.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.ResidenceLastInteractionTurn)
                d.residence_last_interaction_turn.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.ResidenceDuty)
                d.residence_duty.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in
                     state.MarriageProposalCooldownUntil)
                d.marriage_proposal_cooldown.Add(new SaveRelation
                    { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in state.OfficerExp)
                d.exp.Add(new SaveRelation { pair = kv.Key, value = kv.Value });
            foreach (KeyValuePair<string, int> kv in state.OfficerStatGrowth)
                d.growth.Add(new SaveRelation { pair = kv.Key, value = kv.Value });
            foreach (IntelReport r in state.IntelReports)
                d.intel.Add(new SaveIntel
                {
                    owner = r.OwnerFactionId, target = r.TargetFactionId,
                    level = r.Level, captured_turn = r.CapturedTurn, district_only = r.DistrictOnly,
                    expire_turn = r.ExpireTurn, city = r.CityId ?? "",
                    city_troops = r.CityTroopsApprox,
                    city_security = r.CitySecurity,
                    city_training = r.CityTraining,
                    city_water_damage = r.CityWaterDamage,
                    officer_locations = r.OfficerLocations ?? "",
                    alliance_ids = r.AllianceIds ?? "",
                    gold = r.Gold, rice = r.Rice,
                });
            foreach (OfficerVisit v in state.OfficerVisits)
                d.visits.Add(new SaveVisit
                {
                    officer = v.OfficerId, city = v.CityId,
                    reason = v.Reason, expire_turn = v.ExpireTurn,
                });
            d.council = state.Council.Copy();
            d.district_reports.AddRange(state.DistrictReports);
            d.day=state.Day;
            foreach(var j in state.Journeys)d.journeys.Add(j.Copy());
            foreach (var trip in state.SpyTrips) d.spy_trips.Add(trip.Copy());
            return d;
        }

        public static bool Save(GameState state, int slot)
        {
            if (state == null) return false;
            try
            {
                File.WriteAllText(PathFor(slot),
                    JsonUtility.ToJson(Capture(state), true));
                state.AddLog(L.F("log_saved", slot + 1));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[ThreeDragons] 저장 실패: " + e.Message);
                return false;
            }
        }

        /// <summary>슬롯 메타데이터만 읽습니다. 비어 있으면 null.</summary>
        public static SaveData Peek(int slot)
        {
            try
            {
                string path = PathFor(slot);
                if (!File.Exists(path)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogError("[ThreeDragons] 저장 파일 읽기 실패: " + e.Message);
                return null;
            }
        }

        public static string SlotLabel(int slot)
        {
            SaveData d = Peek(slot);
            if (d == null) return L.F("slot_empty", slot + 1);
            string label = L.F("slot_label", slot + 1, d.scenario_name,
                d.player_faction_name, L.YearMonthText(d.year, d.month),
                d.saved_at);
            if (d.version >= 31 &&
                !string.IsNullOrEmpty(d.player_officer_name))
                label += " · " + L.F("status_player_officer",
                    d.player_officer_name);
            return label;
        }

        /// <summary>저장 데이터를 GameState로 복원합니다. 실패하면 null.</summary>
        public static GameState Load(GameData data, int slot)
        {
            if (data == null || data.Scenarios == null) return null;
            return Restore(data, Peek(slot));
        }

        public static GameState Restore(GameData data, SaveData d)
        {
            if (data == null || data.Scenarios == null || d == null) return null;
            Scenario scenario = null;
            foreach (Scenario s in data.Scenarios)
                if (s != null && s.id == d.scenario_id) scenario = s;
            if (scenario == null) return null;
            // 플레이어 세력이 시나리오에 없으면 손상된 저장으로 취급
            bool playerKnown = false;
            if (scenario.factions != null)
                foreach (ScenarioFaction f in scenario.factions)
                    if (f != null && f.id == d.player_faction_id)
                        playerKnown = true;
            if (!playerKnown) return null;

            GameState state = GameState.Create(data, scenario, d.player_faction_id);
            // 유저 등록 신무장(남성/여성 모두)을 장수 상태 복원
            // 전에 데이터에 다시 등록합니다.
            if (d.version >= 27 && d.custom_officers != null)
                foreach (SaveCustomOfficer co in d.custom_officers)
                {
                    if (co == null || string.IsNullOrEmpty(co.id) ||
                        data.OfficerById.ContainsKey(co.id))
                        continue;
                    var officer = new Officer
                    {
                        id = co.id,
                        name_ko = co.name_ko ?? "",
                        name_en = co.name_en ?? "",
                        name_hanja = "",
                        courtesy_ko = "",
                        courtesy_en = "",
                        faction = "",
                        birth = co.birth,
                        death = 0,
                        household_seed=co.household_seed, housekeeping=co.housekeeping,
                        free_home=co.free_home,
                        portrait_id = co.portrait_id ?? "",
                        stats = new OfficerStats
                        {
                            leadership = Math.Max(1,
                                Math.Min(100, co.leadership)),
                            might = Math.Max(1,
                                Math.Min(100, co.might)),
                            intelligence = Math.Max(1,
                                Math.Min(100, co.intelligence)),
                            politics = Math.Max(1,
                                Math.Min(100, co.politics)),
                            charm = Math.Max(1,
                                Math.Min(100, co.charm)),
                        },
                    };
                    data.Officers.Add(officer);
                    data.OfficerById[officer.id] = officer;
                    if (co.gender == "female")
                        MarriageSystem.RegisterFemaleOfficer(
                            officer.id);
                }
            // 성장한 자식 신무장(남성/여성 모두)을 장수 상태 복원
            // 전에 데이터에 다시 등록합니다.
            if (d.version >= 26 && d.children_records != null)
                foreach (SaveChild sc in d.children_records)
                {
                    if (sc == null || !sc.matured ||
                        string.IsNullOrEmpty(sc.officer_id) ||
                        data.OfficerById.ContainsKey(sc.officer_id))
                        continue;
                    MarriageSystem.EnsureChildOfficer(state,
                        new ChildRecord
                        {
                            FatherOfficerId = sc.father ?? "",
                            MotherOfficerId =
                                sc.mother_officer ?? "",
                            MotherNameKo = sc.mother_name_ko ?? "",
                            MotherNameEn = sc.mother_name_en ?? "",
                            MotherRank = sc.mother_rank ?? "secondary",
                            BirthTurn = sc.birth_turn,
                            BirthYear = sc.birth_year,
                            Leadership = sc.leadership,
                            Might = sc.might,
                            Intelligence = sc.intelligence,
                            Politics = sc.politics,
                            Charm = sc.charm,
                            Potential = sc.potential,
                            TalentStat = sc.talent_stat ?? "",
                            Matured = true,
                            NameKo = sc.name_ko ?? "",
                            NameEn = sc.name_en ?? "",
                            DefaultNameKo =
                                sc.default_name_ko ?? "",
                            DefaultNameEn =
                                sc.default_name_en ?? "",
                            IsHistorical = sc.is_historical,
                            HistoricalChildOfficerId =
                                sc.historical_child_officer ?? "",
                            Gender = sc.gender == "female"
                                ? "female" : "male",
                            OfficerId = sc.officer_id,
                            PortraitId = sc.portrait_id ?? "",
                        });
                }
            state.Year = d.year > 0 ? d.year : scenario.year;
            state.Month = Math.Max(1, Math.Min(12, d.month));
            state.TurnCount = d.turn_count;
            state.Council = d.council?.Copy() ?? new CouncilBook();

            if (d.factions != null)
            foreach (SaveFaction sf in d.factions)
            {
                FactionState f;
                if (sf != null && !string.IsNullOrEmpty(sf.id) &&
                    d.version >= 29 &&
                    !state.Factions.ContainsKey(sf.id) &&
                    !string.IsNullOrEmpty(sf.name_ko))
                {
                    // 거병으로 생긴 세력은 시나리오에 없으므로 복원 생성
                    state.Factions[sf.id] = new FactionState
                    {
                        Def = new ScenarioFaction
                        {
                            id = sf.id,
                            name_ko = sf.name_ko,
                            name_en = sf.name_en ?? sf.name_ko,
                            ruler_officer_id =
                                sf.ruler_officer_id ?? "",
                            color = string.IsNullOrEmpty(sf.color)
                                ? "#888888" : sf.color,
                            capital_city_id =
                                sf.capital_city_id ?? "",
                            playable = false,
                            officer_source_factions =
                                new List<string>(),
                        },
                        Gold = sf.gold,
                        IsPlayer = sf.id == d.player_faction_id,
                        Alive = sf.alive,
                        RulerOfficerId = sf.ruler_officer_id ?? "",
                        UnitPreset = "balanced",
                        UnitRatios =
                            EconomyUnits.PresetRatios("balanced"),
                        EffectiveUnitRatios =
                            EconomyUnits.PresetRatios("balanced"),
                        WarshipRatio = 0.2f,
                        EffectiveWarshipRatio = 0.2f,
                    };
                }
                if (sf != null && !string.IsNullOrEmpty(sf.id) &&
                    state.Factions.TryGetValue(sf.id, out f))
                {
                    // Restore the actual city balances below before reconnecting the ledger.
                    f.Ledger=null;
                    if(!string.IsNullOrEmpty(sf.capital_city_id))f.Def=f.Def.WithCapital(sf.capital_city_id);
                    f.Gold = sf.gold;
                    f.Alive = sf.alive;
                    if (!string.IsNullOrEmpty(sf.ruler_officer_id))
                        f.RulerOfficerId = sf.ruler_officer_id;
                    if (d.version >= 3)
                    {
                        f.AutoScout = sf.auto_scout;
                        f.AutoSecurity = sf.auto_security;
                        f.AutoWater = sf.auto_water;
                        f.AutoTraining = sf.auto_training;
                        if (!string.IsNullOrEmpty(sf.unit_preset))
                            f.UnitPreset = sf.unit_preset;
                        if (sf.unit_ratios != null &&
                            sf.unit_ratios.Count == EconomyUnits.UnitCount)
                        {
                            f.UnitRatios = sf.unit_ratios.ToArray();
                            EconomyUnits.NormalizeRatios(f.UnitRatios);
                        }
                        if (sf.effective_unit_ratios != null &&
                            sf.effective_unit_ratios.Count ==
                                EconomyUnits.UnitCount)
                        {
                            f.EffectiveUnitRatios =
                                sf.effective_unit_ratios.ToArray();
                            EconomyUnits.NormalizeRatios(
                                f.EffectiveUnitRatios);
                        }
                    }
                    if (d.version >= 4)
                    {
                        f.WarshipRatio = Math.Max(0f,
                            Math.Min(1f, sf.warship_ratio));
                        f.EffectiveWarshipRatio = Math.Max(0f,
                            Math.Min(1f, sf.effective_warship_ratio));
                    }
                    if (d.version >= 5)
                        f.AutoCultivation = sf.auto_cultivation;
                    if (d.version >= 8)
                        f.AutoSearch = sf.auto_search;
                    if (d.version >= 9)
                        f.AutoSpy = sf.auto_spy;
                    if (d.version >= 10)
                        f.AutoCommerce = sf.auto_commerce;
                    if (d.version >= 12)
                    {
                        f.StrategistOfficerId =
                            sf.strategist_officer_id ?? "";
                        f.AdvisorOfficerIds = sf.advisor_officer_ids != null
                            ? new List<string>(sf.advisor_officer_ids)
                            : new List<string>();
                    }
                    if (d.version >= 30)
                    {
                        if(d.version>=56)f.PeakCities=Math.Max(0,sf.peak_cities);
                        f.TitleRank = Math.Max(0,
                            Math.Min(2, sf.title_rank));
                        f.HasImperialSeal = sf.has_imperial_seal;
                        f.AbdicationGranted = sf.abdication_granted;
                        f.DiplomaticTrust = Math.Max(-100,
                            Math.Min(100, sf.diplomatic_trust));
                        if (d.version >= 34)
                            f.RiceDelta = sf.rice_delta;
                        if (d.version >= 45)
                            f.ExecutionInfamy = Math.Max(0,
                                Math.Min(100, sf.execution_infamy));
                    }
                    // 구버전: 구독 전부 켬, 프리셋/배 비율 기본값 유지
                }
            }
            if (d.cities != null)
            foreach (SaveCity sc in d.cities)
            {
                CityState cs;
                if (sc != null && !string.IsNullOrEmpty(sc.id) &&
                    state.Cities.TryGetValue(sc.id, out cs))
                {
                    cs.OwnerFactionId =
                        !string.IsNullOrEmpty(sc.owner) &&
                        state.Factions.ContainsKey(sc.owner)
                            ? sc.owner : "Neutral";
                    cs.AccountOwner = d.version >= 48 ? cs.OwnerFactionId : null;
                    cs.StoredGold = Math.Max(0, sc.stored_gold);
                    cs.StoredRice = Math.Max(0, sc.stored_rice);
                    cs.ReserveMonths=CityAccounts.Reserve(sc.reserve_months);
                    cs.GrainTrade=sc.grain_trade;
                    cs.GrainGold=sc.grain_gold;
                    cs.GrainTax=sc.grain_tax;
                    cs.GrainShortage=sc.grain_shortage;
                    cs.GrainAid=sc.grain_aid;
                    cs.Troops = sc.troops;
                    cs.Development = sc.development;
                    cs.Morale = sc.morale > 0 ? sc.morale : 65; // 구버전 저장 호환
                    cs.LastCommandTurn = sc.last_command_turn;
                    if (d.version >= 3)
                    {
                        cs.Security = Math.Max(0, Math.Min(100, sc.security));
                        cs.Training = sc.training > 0f
                            ? Math.Max(35f, Math.Min(EconomyUnits.TrainingManualCap, sc.training))
                            : 50f;
                        cs.WaterDamage =
                            Math.Max(0, Math.Min(100, sc.water_damage));
                    }
                    if (d.version >= 5)
                        cs.Cultivation = Math.Max(0,
                            Math.Min(100, sc.cultivation));
                    if (d.version >= 10)
                        cs.Commerce = Math.Max(0,
                            Math.Min(100, sc.commerce));
                    if (d.version >= 11)
                        cs.AutoOfficerId = sc.auto_officer ?? "";
                    if (d.version >= 32)
                    {
                        if (sc.command_done_turns != null &&
                            sc.command_done_turns.Count >= 7)
                            cs.CommandDoneTurns =
                                sc.command_done_turns.GetRange(0, 7)
                                    .ToArray();
                        if (sc.command_officers != null &&
                            sc.command_officers.Count >= 7)
                            cs.CommandOfficerIds =
                                sc.command_officers.GetRange(0, 7)
                                    .ToArray();
                    }
                    if(cs.OwnerFactionId=="Neutral" && d.version<53 && cs.StoredRice==0)
                    {
                        cs.StoredRice=cs.Cultivation*cs.Def.importance*12+cs.Troops/10;
                        cs.AccountOwner="Neutral";
                    }
                    // 구버전: Create 시점 초기 비옥도/상업 유지
                }
            }
            state.OfficerFaction.Clear();
            state.OfficerCity.Clear();
            state.OfficerLoyalty.Clear();
            state.OfficerLastActiveTurn.Clear();
            state.OfficerStamina.Clear();
            state.OfficerIllness.Clear();
            state.OfficerStatPenalty.Clear();
            state.OfficerLastCommandTurn.Clear();
            state.OfficerPersonalGold.Clear();
            state.OfficerMerit.Clear();
            state.OfficerMeritFaction.Clear();
            state.OfficerItems.Clear();
            state.OfficerAffinity.Clear();
            state.OfficerPrivateTroops.Clear();
            state.OfficerDrunk.Clear();
            state.PairDrinkAffinityLastTurn.Clear();
            state.OfficerLastGroupDrinkTurn.Clear();
            state.OfficerLastBanquetTurn.Clear();
            state.ResidenceAffinity.Clear();
            state.ResidenceLastInteractionTurn.Clear();
            state.ResidenceDuty.Clear();
            state.OfficerExp.Clear();
            state.OfficerStatGrowth.Clear();
            state.OfficerVisits.Clear();
            state.OfficerAwayUntilTurn.Clear();
            state.OfficerAwayReason.Clear();
            state.OfficerJoinedTurn.Clear();
            state.OfficerPrisonerRecruitTurn.Clear();
            state.OfficerGrudgeFaction.Clear();
            state.OfficerGrudge.Clear();
            state.OfficerFreeAgentSinceTurn.Clear();
            if (d.officers != null)
            foreach (SaveOfficer so in d.officers)
            {
                if (so == null || string.IsNullOrEmpty(so.id) ||
                    string.IsNullOrEmpty(so.faction) ||
                    !state.Factions.ContainsKey(so.faction) ||
                    !data.OfficerById.ContainsKey(so.id)) continue;
                state.OfficerFaction[so.id] = so.faction;
                if (!string.IsNullOrEmpty(so.city) && state.Cities.ContainsKey(so.city))
                    state.OfficerCity[so.id] = so.city;
                state.OfficerLoyalty[so.id] = d.version>=55 || so.loyalty>0 ? so.loyalty : 70;
                if(so.unpaid_months>0)state.UnpaidMonths[so.id]=Math.Min(12,so.unpaid_months);
                state.OfficerLastActiveTurn[so.id] = so.last_active_turn;
                if (d.version >= 3)
                {
                    state.OfficerStamina[so.id] =
                        Math.Max(0, Math.Min(100, so.stamina));
                    state.OfficerIllness[so.id] =
                        Math.Max(0, Math.Min(2, so.illness));
                    state.OfficerStatPenalty[so.id] =
                        Math.Max(0, so.stat_penalty);
                    // 구버전 저장은 미행동도 0으로 기록돼 0턴에서
                    // 전원 행동 완료로 오인되므로 -1로 보정합니다.
                    state.OfficerLastCommandTurn[so.id] =
                        d.version < 32 && d.turn_count == 0 &&
                        so.last_command_turn == 0
                            ? -1 : so.last_command_turn;
                }
                if (d.version >= 6)
                {
                    state.OfficerPersonalGold[so.id] =
                        Math.Max(0, so.personal_gold);
                    state.OfficerMerit[so.id] = Math.Max(0, so.merit);
                    // v44 미만은 현재 소속 세력 공적으로 간주합니다.
                    state.OfficerMeritFaction[so.id] =
                        d.version >= 44 &&
                        !string.IsNullOrEmpty(so.merit_faction)
                        ? so.merit_faction : so.faction;
                }
                if (d.version >= 7 && !string.IsNullOrEmpty(so.items))
                {
                    var set = new HashSet<string>();
                    foreach (string itemId in so.items.Split(','))
                        if (OfficerLife.ItemById(itemId) != null)
                            set.Add(itemId);
                    if (set.Count > 0) state.OfficerItems[so.id] = set;
                }
                if (d.version >= 42)
                {
                    if (so.joined_turn >= 0)
                        state.OfficerJoinedTurn[so.id] =
                            so.joined_turn;
                    if (so.prisoner_recruit_turn >= 0)
                        state.OfficerPrisonerRecruitTurn[so.id] =
                            so.prisoner_recruit_turn;
                }
                if (d.version >= 13 && so.away_until_turn > 0)
                {
                    state.OfficerAwayUntilTurn[so.id] =
                        so.away_until_turn;
                    state.OfficerAwayReason[so.id] =
                        so.away_reason ?? "";
                }
                // 구버전: 기력 100/건강, 개인돈 100/공적 0 기본값
            }
            state.DeadOfficers.Clear();
            if (d.dead_officers != null)
                foreach (string id in d.dead_officers) state.DeadOfficers.Add(id);
            state.PrisonerOf.Clear();
            state.PrisonerOrigin.Clear();
            state.PrisonerCity.Clear();
            state.PrisonerSinceTurn.Clear();
            state.PrisonerReleaseTurn.Clear();
            state.PrisonerLastRecruitTurn.Clear();
            if (d.prisoners != null)
                foreach (SavePrisoner sp in d.prisoners)
                {
                    if (sp == null || string.IsNullOrEmpty(sp.id) ||
                        !data.OfficerById.ContainsKey(sp.id)) continue;
                    state.PrisonerOf[sp.id] = sp.captor;
                    state.PrisonerOrigin[sp.id] = sp.origin;
                    state.PrisonerCity[sp.id] =
                        d.version >= 43 && !string.IsNullOrEmpty(sp.city)
                        ? sp.city
                        : state.PrisonCityFor(sp.captor);
                    state.PrisonerSinceTurn[sp.id] =
                        d.version >= 43 ? sp.since_turn
                        : state.TurnCount;
                    state.PrisonerReleaseTurn[sp.id] =
                        d.version >= 43 ? sp.release_turn : -1;
                    if (d.version >= 43 && sp.last_recruit_turn >= 0)
                        state.PrisonerLastRecruitTurn[sp.id] =
                            sp.last_recruit_turn;
                }
            state.PendingPrisoners.Clear();
            if (d.pending_prisoners != null)
                foreach (string id in d.pending_prisoners)
                    if (state.PrisonerOf.ContainsKey(id))
                        state.PendingPrisoners.Add(id);
            // 역사 이벤트 발생 기록 복원. 구버전 저장은 기록이 없으므로
            // 현재 날짜까지의 이벤트를 발생 처리해 한꺼번에 터지지 않게 합니다.
            state.FiredEvents.Clear();
            state.PendingEventIds.Clear();
            if (d.fired_events != null && d.fired_events.Count > 0)
            {
                foreach (string id in d.fired_events) state.FiredEvents.Add(id);
                if (d.pending_event_ids != null)
                    foreach (string id in d.pending_event_ids)
                        if (EventEngine.Find(state, id) != null)
                            state.PendingEventIds.Add(id);
            }
            else
            {
                foreach (HistoricalEvent e in data.Events)
                    if (e.year * 12 + e.month <= state.Year * 12 + state.Month)
                        state.FiredEvents.Add(e.id);
            }
            if (d.version >= 7)
            {
                if (d.affinity != null)
                    foreach (SaveRelation sr in d.affinity)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.OfficerAffinity[sr.pair] = sr.value;
                if (d.version >= 28)
                {
                    if (d.private_troops != null)
                        foreach (SaveRelation sr in d.private_troops)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.OfficerPrivateTroops[sr.pair] =
                                    Math.Max(0, sr.value);
                    if (d.last_group_drink_turn != null)
                        foreach (SaveRelation sr in
                                 d.last_group_drink_turn)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.OfficerLastGroupDrinkTurn[
                                    sr.pair] = sr.value;
                    if (d.last_banquet_turn != null)
                        foreach (SaveRelation sr in d.last_banquet_turn)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.OfficerLastBanquetTurn[sr.pair] =
                                    sr.value;
                }
                state.PairGrudge.Clear();
                state.PairGrudgeLastEncounterTurn.Clear();
                if (d.version >= 36 && d.pair_grudges != null)
                    foreach (SaveRelation sr in d.pair_grudges)
                        if (sr != null &&
                            !string.IsNullOrEmpty(sr.pair))
                            state.PairGrudge[sr.pair] =
                                Math.Max(0, Math.Min(100, sr.value));
                if (d.version >= 36 &&
                    d.pair_grudge_last_encounter != null)
                    foreach (SaveRelation sr in
                             d.pair_grudge_last_encounter)
                        if (sr != null &&
                            !string.IsNullOrEmpty(sr.pair))
                            state.PairGrudgeLastEncounterTurn[sr.pair] =
                                sr.value;
                state.VenueSpending.Clear();
                if(d.venue_spending!=null)foreach(var entry in d.venue_spending)
                    if(entry!=null && !string.IsNullOrEmpty(entry.pair))state.VenueSpending[entry.pair]=entry.value;
                state.FacilityShifts.Clear();
                if(d.facility_shifts!=null)foreach(var shift in d.facility_shifts)
                    if(shift!=null && !string.IsNullOrEmpty(shift.officer))state.FacilityShifts.Add(shift);
                state.LastReading.Clear();
                if(d.last_reading!=null)foreach(var entry in d.last_reading)
                    if(entry!=null && !string.IsNullOrEmpty(entry.pair))state.LastReading[entry.pair]=entry.value;
                state.BookPrices.Clear();
                if(d.book_prices!=null)foreach(var b in d.book_prices){
                    if(b==null || string.IsNullOrEmpty(b.owner) || b.price<=0 || b.volume<0 || b.volume>=OfficerLife.BookCap)continue;
                    if(!state.BookPrices.TryGetValue(b.owner,out var shelf))
                        state.BookPrices[b.owner]=shelf=new Dictionary<int,int>();
                    shelf[b.volume]=b.price;
                }
                state.OfficerBooks.Clear();
                if (d.version >= 37 && d.officer_books != null)
                    foreach (SaveRelation sr in d.officer_books)
                        if (sr != null &&
                            !string.IsNullOrEmpty(sr.pair))
                            state.OfficerBooks[sr.pair] =
                                Math.Max(0, Math.Min(
                                    OfficerLife.BookCap, sr.value));
                if (d.version >= 35 && d.officer_drunk != null)
                    foreach (SaveRelation sr in d.officer_drunk)
                        if (sr != null &&
                            !string.IsNullOrEmpty(sr.pair))
                            state.OfficerDrunk[sr.pair] = sr.value;
                if (d.version >= 38 &&
                    d.pair_drink_affinity_last_turn != null)
                    foreach (SaveRelation sr in
                             d.pair_drink_affinity_last_turn)
                        if (sr != null &&
                            !string.IsNullOrEmpty(sr.pair))
                            state.PairDrinkAffinityLastTurn[sr.pair] =
                                sr.value;
                state.OfficerTrust.Clear();
                state.OfficerBetrayals.Clear();
                state.OfficerLastBetrayalTurn.Clear();
                if (d.version >= 39)
                {
                    if (d.officer_trust != null)
                        foreach (SaveRelation sr in d.officer_trust)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.OfficerTrust[sr.pair] =
                                    Math.Max(0, Math.Min(100,
                                        sr.value));
                    if (d.officer_betrayals != null)
                        foreach (SaveRelation sr in
                                 d.officer_betrayals)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.OfficerBetrayals[sr.pair] =
                                    Math.Max(0, sr.value);
                    if (d.officer_last_betrayal_turn != null)
                        foreach (SaveRelation sr in
                                 d.officer_last_betrayal_turn)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.OfficerLastBetrayalTurn[
                                    sr.pair] = sr.value;
                }
                state.RaidedTaxCaravans.Clear();
                if (d.version >= 41 && d.raided_tax_caravans != null)
                    foreach (string caravanId in d.raided_tax_caravans)
                        if (!string.IsNullOrEmpty(caravanId))
                            state.RaidedTaxCaravans.Add(caravanId);
                if (d.version >= 33)
                {
                    if (d.residence_affinity != null)
                        foreach (SaveRelation sr in d.residence_affinity)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.ResidenceAffinity[sr.pair] =
                                    Math.Max(0, Math.Min(100, sr.value));
                    if (d.residence_last_interaction_turn != null)
                        foreach (SaveRelation sr in
                                 d.residence_last_interaction_turn)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.ResidenceLastInteractionTurn[
                                    sr.pair] = sr.value;
                    if (d.residence_duty != null)
                        foreach (SaveRelation sr in d.residence_duty)
                            if (sr != null &&
                                !string.IsNullOrEmpty(sr.pair))
                                state.ResidenceDuty[sr.pair] =
                                    Math.Max(0, sr.value);
                }
                if (d.version >= 23 &&
                    d.marriage_proposal_cooldown != null)
                    foreach (SaveRelation sr in
                             d.marriage_proposal_cooldown)
                        if (sr != null &&
                            !string.IsNullOrEmpty(sr.pair))
                            state.MarriageProposalCooldownUntil[
                                sr.pair] = sr.value;
                if (d.exp != null)
                    foreach (SaveRelation sr in d.exp)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.OfficerExp[sr.pair] = sr.value;
                if (d.growth != null)
                    foreach (SaveRelation sr in d.growth)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.OfficerStatGrowth[sr.pair] = sr.value;
                if (d.visits != null)
                    foreach (SaveVisit sv in d.visits)
                        if (sv != null && !string.IsNullOrEmpty(sv.officer) &&
                            state.Cities.ContainsKey(sv.city ?? ""))
                            state.OfficerVisits.Add(new OfficerVisit
                            {
                                OfficerId = sv.officer, CityId = sv.city,
                                Reason = sv.reason,
                                ExpireTurn = sv.expire_turn,
                            });
            }
            state.IntelReports.Clear();
            if (d.version >= 9 && d.intel != null)
                foreach (SaveIntel si in d.intel)
                    if (si != null && !string.IsNullOrEmpty(si.owner) &&
                        !string.IsNullOrEmpty(si.target) &&
                        state.Factions.ContainsKey(si.owner) &&
                        state.Factions.ContainsKey(si.target))
                        state.IntelReports.Add(new IntelReport
                        {
                            OwnerFactionId = si.owner,
                            TargetFactionId = si.target,
                            Level = Math.Max(1, Math.Min(4, si.level)),
                            CapturedTurn = si.captured_turn, DistrictOnly = si.district_only,
                            ExpireTurn = si.expire_turn,
                            CityId = si.city ?? "",
                            CityTroopsApprox = si.city_troops,
                            CitySecurity = si.city_security,
                            CityTraining = si.city_training,
                            CityWaterDamage = si.city_water_damage,
                            OfficerLocations = si.officer_locations ?? "",
                            AllianceIds = si.alliance_ids ?? "",
                            Gold = si.gold, Rice = si.rice,
                        });
            state.PendingTravelEvents.Clear();
            state.MerchantGoodwill.Clear();
            state.OfficerLifeBonusYears.Clear();
            if (d.version >= 14)
            {
                if (d.pending_travel_events != null)
                    foreach (SaveTravelEvent se in
                             d.pending_travel_events)
                        if (se != null &&
                            data.OfficerById.ContainsKey(se.officer ?? "") &&
                            state.Cities.ContainsKey(se.to_city ?? ""))
                            state.PendingTravelEvents.Add(
                                new PendingTravelEvent
                                {
                                    OfficerId = se.officer,
                                    FactionId = se.faction ?? "",
                                    FromCityId = se.from_city ?? "",
                                    ToCityId = se.to_city,
                                    Kind = se.kind ?? "merchant",
                                    TargetOfficerId =
                                        se.target_officer ?? "",
                                    RouteSecurity = se.route_security,
                                });
                if (d.merchant_goodwill != null)
                    foreach (SaveRelation sr in d.merchant_goodwill)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.MerchantGoodwill[sr.pair] = sr.value;
                if (d.life_bonus_years != null)
                    foreach (SaveRelation sr in d.life_bonus_years)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.OfficerLifeBonusYears[sr.pair] =
                                Math.Max(0, Math.Min(3, sr.value));
            }
            if (d.version >= 43 && d.troop_meals != null)
                foreach (var pair in d.troop_meals)
                    if (pair != null && data.OfficerById.ContainsKey(pair.pair ?? "") &&
                        pair.value >= 0 && pair.value < OfficerLife.RationsPerCoin)
                        state.TroopMealRemainders[pair.pair] = pair.value;
            if (d.version >= 43 && d.taverns != null)
                foreach (var account in d.taverns)
                    if (account != null && state.Cities.ContainsKey(account.CityId ?? ""))
                    {
                        var copy=account.Copy();
                        state.Taverns[account.CityId]=copy;
                        if(d.version<52 && !string.IsNullOrEmpty(copy.Joined))copy.ReplaceStaff(state,false);
                    }
            state.OfficerGamblingDebt.Clear();
            state.OfficerGamblingPlays.Clear();
            if (d.version >= 15)
            {
                if (d.gambling_debt != null)
                    foreach (SaveRelation sr in d.gambling_debt)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.OfficerGamblingDebt[sr.pair] =
                                Math.Max(0, Math.Min(200, sr.value));
                if (d.gambling_plays != null)
                    foreach (SaveRelation sr in d.gambling_plays)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.OfficerGamblingPlays[sr.pair] =
                                Math.Max(0, sr.value);
            }
            state.Relations.Clear();
            if (d.relations != null)
                foreach (SaveRelation sr in d.relations)
                    if (sr != null && !string.IsNullOrEmpty(sr.pair))
                        state.Relations[sr.pair] = sr.value;
            state.Alliances.Clear();
            if (d.alliances != null)
                foreach (string pair in d.alliances)
                    if (!string.IsNullOrEmpty(pair)) state.Alliances.Add(pair);
            state.MarriageAlliances.Clear();
            state.AllianceStartTurn.Clear();
            state.AllianceUntilTurn.Clear();
            if (d.version >= 40)
            {
                if (d.alliance_start != null)
                    foreach (SaveRelation sr in d.alliance_start)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.AllianceStartTurn[sr.pair] = sr.value;
                if (d.alliance_until != null)
                    foreach (SaveRelation sr in d.alliance_until)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.AllianceUntilTurn[sr.pair] = sr.value;
            }
            state.BrokenAllianceRecord.Clear();
            if (d.version >= 30)
            {
                if (d.marriage_alliances != null)
                    foreach (string pair in d.marriage_alliances)
                        if (!string.IsNullOrEmpty(pair))
                            state.MarriageAlliances.Add(pair);
                if (d.broken_alliances != null)
                    foreach (SaveRelation sr in d.broken_alliances)
                    {
                        if (sr == null || string.IsNullOrEmpty(sr.pair))
                            continue;
                        int hash = sr.pair.IndexOf('#');
                        if (hash > 0)
                            state.BrokenAllianceRecord[
                                sr.pair.Substring(0, hash)] =
                                sr.pair.Substring(hash + 1);
                    }
            }
            state.WarUntilTurn.Clear();
            state.NonAggressionUntilTurn.Clear();
            state.DiplomaticGoodwill.Clear();
            state.LastDiplomacyTurn.Clear();
            if (d.version >= 12)
            {
                if (d.war_until != null)
                    foreach (SaveRelation sr in d.war_until)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.WarUntilTurn[sr.pair] = sr.value;
                if (d.nonaggression_until != null)
                    foreach (SaveRelation sr in d.nonaggression_until)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.NonAggressionUntilTurn[sr.pair] = sr.value;
                if (d.diplomatic_goodwill != null)
                    foreach (SaveRelation sr in d.diplomatic_goodwill)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.DiplomaticGoodwill[sr.pair] = sr.value;
                if (d.last_diplomacy != null)
                    foreach (SaveRelation sr in d.last_diplomacy)
                        if (sr != null && !string.IsNullOrEmpty(sr.pair))
                            state.LastDiplomacyTurn[sr.pair] = sr.value;
            }
            if (d.version >= 13 && d.grudges != null)
                foreach (SaveRelation sr in d.grudges)
                {
                    if (sr == null || string.IsNullOrEmpty(sr.pair))
                        continue;
                    string[] parts = sr.pair.Split('|');
                    if (parts.Length != 2 ||
                        !data.OfficerById.ContainsKey(parts[0]) ||
                        !state.Factions.ContainsKey(parts[1])) continue;
                    state.OfficerGrudgeFaction[parts[0]] = parts[1];
                    state.OfficerGrudge[parts[0]] =
                        Math.Max(0, sr.value);
                }
            if (d.version >= 13 && d.free_agents != null)
                foreach (SaveRelation sr in d.free_agents)
                    if (sr != null && !string.IsNullOrEmpty(sr.pair) &&
                        data.OfficerById.ContainsKey(sr.pair))
                        state.OfficerFreeAgentSinceTurn[sr.pair] =
                            sr.value;
            state.PendingSpyEncounters.Clear();
            state.OfficerFamilyHeldBy.Clear();
            state.OfficerFamilyHostageKind.Clear();
            state.OfficerFamilyHostageSinceTurn.Clear();
            state.OfficerFamilyBond.Clear();
            if (d.version >= 16)
            {
                if (d.pending_spy_encounters != null)
                    foreach (SaveSpyEncounter se in
                             d.pending_spy_encounters)
                        if (se != null &&
                            state.Cities.ContainsKey(se.city ?? "") &&
                            data.OfficerById.ContainsKey(
                                se.executor ?? "") &&
                            data.OfficerById.ContainsKey(se.spy ?? "") &&
                            state.Factions.ContainsKey(
                                se.spy_faction ?? ""))
                            state.PendingSpyEncounters.Add(
                                new PendingSpyEncounter
                                {
                                    CityId = se.city,
                                    ExecutorOfficerId = se.executor,
                                    SpyOfficerId = se.spy,
                                    SpyFactionId = se.spy_faction,
                                    Command = se.command ?? "",
                                    Turn = se.turn,
                                });
                if (d.family_hostages != null)
                    foreach (SaveFamilyHostage fh in d.family_hostages)
                    {
                        if (fh == null ||
                            !data.OfficerById.ContainsKey(
                                fh.officer ?? ""))
                            continue;
                        state.OfficerFamilyBond[fh.officer] =
                            Math.Max(-100, Math.Min(100, fh.bond));
                        if (!string.IsNullOrEmpty(fh.holder) &&
                            state.Factions.ContainsKey(fh.holder) &&
                            (fh.kind == "daughter" ||
                             fh.kind == "wife" ||
                             fh.kind == "daughter_wife"))
                        {
                            state.OfficerFamilyHeldBy[fh.officer] =
                                fh.holder;
                            state.OfficerFamilyHostageKind[fh.officer] =
                                fh.kind;
                            state.OfficerFamilyHostageSinceTurn[
                                fh.officer] = fh.since_turn;
                        }
                    }
                if (d.officer_assets != null)
                    foreach (SaveOfficerAsset asset in d.officer_assets)
                    {
                        if (asset == null ||
                            !data.OfficerById.ContainsKey(asset.id ?? ""))
                            continue;
                        if(asset.bannerAway && !state.OfficerFaction.ContainsKey(asset.id))
                            state.MarkOfficerAway(data.OfficerById[asset.id],"absence_battle");
                        state.OfficerPersonalGold[asset.id] =
                            Math.Max(0, asset.personal_gold);
                        state.OfficerMerit[asset.id] =
                            Math.Max(0, asset.merit);
                        if (d.version >= 44)
                            state.OfficerMeritFaction[asset.id] =
                                asset.merit_faction ?? "";
                        var items = new HashSet<string>();
                        if (!string.IsNullOrEmpty(asset.items))
                            foreach (string itemId in
                                     asset.items.Split(','))
                                if (OfficerLife.ItemById(itemId) != null)
                                    items.Add(itemId);
                        state.OfficerItems[asset.id] = items;
                    }
            }
            state.OfficerSpouses.Clear();
            if (d.version >= 17 && d.spouses != null)
                foreach (SaveSpouse ss in d.spouses)
                {
                    bool commonSpouse = d.version >= 20 &&
                        (!string.IsNullOrEmpty(ss.spouse_name_ko) ||
                         !string.IsNullOrEmpty(ss.spouse_name_en));
                    if (ss == null ||
                        !data.OfficerById.ContainsKey(ss.holder ?? "") ||
                        (!commonSpouse &&
                         !data.OfficerById.ContainsKey(
                             ss.origin_officer ?? "")) ||
                        (ss.kind != "wife" && ss.kind != "daughter" && ss.kind != "hostess"))
                        continue;
                    string rank = ss.rank == "primary" &&
                        !MarriageSystem.HasPrimary(state, ss.holder)
                        ? "primary" : "secondary";
                    FamousSpouseDef famous =
                        MarriageSystem.FamousSpouseFor(
                            ss.origin_officer, ss.kind);
                    state.OfficerSpouses.Add(new SpouseRecord
                    {
                        HolderOfficerId = ss.holder,
                        OriginOfficerId = ss.origin_officer,
                        SpouseOfficerId =
                            !string.IsNullOrEmpty(ss.spouse_officer)
                                ? ss.spouse_officer
                                : famous != null
                                    ? famous.SpouseOfficerId ?? ""
                                    : "",
                        SpouseNameKo = d.version >= 20
                            ? ss.spouse_name_ko ?? "" : "",
                        SpouseNameEn = d.version >= 20
                            ? ss.spouse_name_en ?? "" : "",
                        OriginNameKo = d.version >= 20
                            ? ss.origin_name_ko ?? "" : "",
                        OriginNameEn = d.version >= 20
                            ? ss.origin_name_en ?? "" : "",
                        OriginFactionId =
                            state.Factions.ContainsKey(
                                ss.origin_faction ?? "")
                                ? ss.origin_faction : "",
                        Kind = ss.kind,
                        Rank = rank,
                        SinceTurn = ss.since_turn,
                        Children = Math.Max(0, ss.children),
                        FaceSeed = d.version >= 21 ? ss.face_seed : 0,
                        Charm = d.version >= 21 ? ss.charm : 0,
                        Intelligence = d.version >= 21
                            ? ss.intelligence : 0,
                        Politics = d.version >= 21 ? ss.politics : 0,
                        Housekeeping = d.version >= 21
                            ? ss.housekeeping : 0,
                        LastHeirAttemptTurn = d.version >= 22
                            ? ss.last_heir_attempt_turn : -999,
                        HeirDueTurn = d.version >= 22
                            ? ss.heir_due_turn : -1,
                        HeirWillSucceed = d.version >= 22 &&
                            ss.heir_will_succeed,
                        HeirGender = ss.heir_gender == "female" ||
                            ss.heir_gender == "male"
                            ? ss.heir_gender : "",
                        ArrangedByOfficerId = d.version >= 24
                            ? ss.arranged_by ?? "" : "",
                    });
                }
            state.OfficerServants.Clear();
            if (d.version >= 21 && d.servants != null)
                foreach (SaveServant sv in d.servants)
                {
                    if (sv == null ||
                        !data.OfficerById.ContainsKey(sv.holder ?? "") ||
                        (sv.kind != "wife" && sv.kind != "daughter" && sv.kind != "hostess"))
                        continue;
                    state.OfficerServants.Add(
                        new HouseholdServantRecord
                        {
                            HolderOfficerId = sv.holder,
                            OfficerId=sv.officer, OriginId=sv.origin, OriginFaction=sv.faction,
                            Arranged=sv.arranged, Children=sv.children,
                            NameKo = sv.name_ko ?? "",
                            NameEn = sv.name_en ?? "",
                            OriginNameKo = sv.origin_name_ko ?? "",
                            OriginNameEn = sv.origin_name_en ?? "",
                            Kind = sv.kind,
                            Duty = sv.duty == "kitchen"
                                ? "kitchen" : "yard",
                            SinceTurn = sv.since_turn,
                            FaceSeed = sv.face_seed,
                            Charm = sv.charm,
                            Intelligence = sv.intelligence,
                            Politics = sv.politics,
                            Housekeeping = sv.housekeeping,
                            LastHeirAttemptTurn = d.version >= 22
                                ? sv.last_heir_attempt_turn : -999,
                            HeirDueTurn = d.version >= 22
                                ? sv.heir_due_turn : -1,
                            HeirWillSucceed = d.version >= 22 &&
                                sv.heir_will_succeed,
                            HeirGender = sv.heir_gender == "female" ||
                                sv.heir_gender == "male"
                                ? sv.heir_gender : "",
                        });
                }
            state.OfficerInLawRelations.Clear();
            if (d.version >= 24 && d.inlaw_relations != null)
                foreach (SaveInLaw rel in d.inlaw_relations)
                {
                    if (rel == null ||
                        !data.OfficerById.ContainsKey(
                            rel.officer_a ?? "") ||
                        !data.OfficerById.ContainsKey(
                            rel.officer_b ?? "") ||
                        rel.officer_a == rel.officer_b)
                        continue;
                    state.OfficerInLawRelations.Add(
                        new InLawRelationRecord
                        {
                            OfficerAId = rel.officer_a,
                            OfficerBId = rel.officer_b,
                            WomanNameKo = rel.woman_name_ko ?? "",
                            WomanNameEn = rel.woman_name_en ?? "",
                            Rank = rel.rank == "primary"
                                ? "primary" : "secondary",
                            SinceTurn = rel.since_turn,
                        });
                }
            state.OfficerChildren.Clear();
            if (d.version >= 26 && d.children_records != null)
                foreach (SaveChild sc in d.children_records)
                {
                    if (sc == null ||
                        !data.OfficerById.ContainsKey(
                            sc.father ?? ""))
                        continue;
                    string talent = sc.talent_stat == "leadership" ||
                        sc.talent_stat == "might" ||
                        sc.talent_stat == "intelligence" ||
                        sc.talent_stat == "politics" ||
                        sc.talent_stat == "charm"
                        ? sc.talent_stat : "";
                    state.OfficerChildren.Add(new ChildRecord
                    {
                        FatherOfficerId = sc.father,
                        MotherOfficerId =
                            data.OfficerById.ContainsKey(
                                sc.mother_officer ?? "")
                                ? sc.mother_officer : "",
                        MotherNameKo = sc.mother_name_ko ?? "",
                        MotherNameEn = sc.mother_name_en ?? "",
                        MotherRank = sc.mother_rank == "primary" ||
                            sc.mother_rank == "servant"
                            ? sc.mother_rank : "secondary",
                        BirthTurn = sc.birth_turn,
                        BirthYear = sc.birth_year,
                        Leadership = Math.Max(5,
                            Math.Min(100, sc.leadership)),
                        Might = Math.Max(5,
                            Math.Min(100, sc.might)),
                        Intelligence = Math.Max(5,
                            Math.Min(100, sc.intelligence)),
                        Politics = Math.Max(5,
                            Math.Min(100, sc.politics)),
                        Charm = Math.Max(5,
                            Math.Min(100, sc.charm)),
                        Potential = Math.Max(5,
                            Math.Min(100, sc.potential)),
                        TalentStat = talent,
                        Matured = sc.matured,
                        NameKo = sc.name_ko ?? "",
                        NameEn = sc.name_en ?? "",
                        DefaultNameKo = sc.default_name_ko ?? "",
                        DefaultNameEn = sc.default_name_en ?? "",
                        IsHistorical = sc.is_historical,
                        HistoricalChildOfficerId =
                            sc.historical_child_officer ?? "",
                        Gender = sc.gender == "female"
                            ? "female" : "male",
                        OfficerId = sc.officer_id ?? "",
                        PortraitId = sc.portrait_id ?? "",
                        NamingPending = sc.naming_pending &&
                            !sc.is_historical,
                    });
                }
            state.PendingCaptureMarriages.Clear();
            if (d.version >= 18 && d.pending_capture_marriages != null)
                foreach (SaveCaptureMarriage ev in
                         d.pending_capture_marriages)
                {
                    if (ev == null ||
                        !state.Factions.ContainsKey(ev.captor ?? "") ||
                        !data.OfficerById.ContainsKey(ev.holder ?? "") ||
                        !data.OfficerById.ContainsKey(
                            ev.origin_officer ?? "") ||
                        (ev.kind != "wife" && ev.kind != "daughter"))
                        continue;
                    state.PendingCaptureMarriages.Add(
                        new PendingCaptureMarriage
                        {
                            CaptorFactionId = ev.captor,
                            HolderOfficerId = ev.holder,
                            OriginOfficerId = ev.origin_officer,
                            OriginFactionId =
                                state.Factions.ContainsKey(
                                    ev.origin_faction ?? "")
                                    ? ev.origin_faction : "",
                            Kind = ev.kind,
                            Source = ev.source == "faction_fall"
                                ? "faction_fall" : "prisoner",
                            Turn = ev.turn,
                        });
                }
            state.PendingWidowMarriages.Clear();
            if (d.version >= 25 && d.pending_widow_marriages != null)
                foreach (SaveWidowMarriage ev in
                         d.pending_widow_marriages)
                {
                    if (ev == null ||
                        !state.Factions.ContainsKey(ev.faction ?? "") ||
                        !data.OfficerById.ContainsKey(ev.holder ?? "") ||
                        !data.OfficerById.ContainsKey(
                            ev.dead_officer ?? ""))
                        continue;
                    state.PendingWidowMarriages.Add(
                        new PendingWidowMarriage
                        {
                            FactionId = ev.faction,
                            HolderOfficerId = ev.holder,
                            DeadOfficerId = ev.dead_officer,
                            SpouseOfficerId =
                                data.OfficerById.ContainsKey(
                                    ev.spouse_officer ?? "")
                                    ? ev.spouse_officer : "",
                            SpouseNameKo = ev.spouse_name_ko ?? "",
                            SpouseNameEn = ev.spouse_name_en ?? "",
                            RecordKind = ev.record_kind ?? "",
                            PreviousRank =
                                ev.previous_rank == "primary"
                                    ? "primary" : "secondary",
                            Cause = ev.cause == "war" ||
                                    ev.cause == "illness"
                                ? ev.cause : "natural",
                            Turn = ev.turn,
                            FaceSeed = ev.face_seed,
                            Charm = ev.charm,
                            Intelligence = ev.intelligence,
                            Politics = ev.politics,
                            Housekeeping = ev.housekeeping,
                        });
                }
            state.ShownMarriageScenes.Clear();
            state.PendingMarriageScenes.Clear();
            if (d.version >= 19)
            {
                if (d.shown_marriage_scenes != null)
                    foreach (string key in d.shown_marriage_scenes)
                        if (!string.IsNullOrEmpty(key))
                            state.ShownMarriageScenes.Add(key);
                if (d.pending_marriage_scenes != null)
                    foreach (SaveMarriageScene ss in
                             d.pending_marriage_scenes)
                    {
                        if (ss == null ||
                            (string.IsNullOrEmpty(ss.spouse_officer) &&
                             string.IsNullOrEmpty(
                                 ss.spouse_name_key)))
                            continue;
                        var scene = new PendingMarriageScene
                        {
                            SpouseOfficerId =
                                ss.spouse_officer ?? "",
                            SpouseNameKey =
                                ss.spouse_name_key ?? "",
                            LineKey = !string.IsNullOrEmpty(
                                    ss.line_key)
                                ? ss.line_key
                                : "marriage_scene_line_generic",
                            HolderOfficerId = ss.holder ?? "",
                            OriginOfficerId =
                                ss.origin_officer ?? "",
                            Kind = ss.kind ?? "",
                            Rank = ss.rank == "primary"
                                ? "primary" : "secondary",
                            Turn = ss.turn,
                        };
                        state.PendingMarriageScenes.Add(scene);
                        if (!string.IsNullOrEmpty(scene.SceneKey))
                            state.ShownMarriageScenes.Add(
                                scene.SceneKey);
                    }
            }
            // v31: 플레이어 장수 복원 (구버전/빈 값이면 군주 모드).
            // 신무장·자식 장수는 위에서 이미 데이터에 재등록됐습니다.
            if (d.version>=49 && !string.IsNullOrEmpty(d.captive) && state.PrisonerOf.ContainsKey(d.captive))
            {
                state.BeginCustody(d.captive);
                state.CustodyOffer=d.offer;
                if(d.prison_talks!=null) state.CustodyTalks.AddRange(d.prison_talks);
            }
            state.PlayerOfficerId = "";
            if (d.version >= 31 &&
                !string.IsNullOrEmpty(d.player_officer_id) &&
                data.OfficerById.ContainsKey(d.player_officer_id) &&
                !state.DeadOfficers.Contains(d.player_officer_id))
            {
                state.PlayerOfficerId = d.player_officer_id;
                if (state.OfficerFaction.ContainsKey(
                        d.player_officer_id))
                    state.OfficerLoyalty[d.player_officer_id] = 100;
            }
            // 구버전: 외교 상황 없음, AI 군사/모사는 다음 월말 자동 등록
            state.Log.Clear();
            if (d.log != null) state.Log.AddRange(d.log);
            state.AddLog(L.F("log_loaded", d.saved_at));
            if (d.version >= 47 && d.spy_trips != null)
                foreach (var trip in d.spy_trips)
                {
                    if (trip == null || string.IsNullOrEmpty(trip.OfficerId) ||
                        string.IsNullOrEmpty(trip.Home) || string.IsNullOrEmpty(trip.Destination) ||
                        !state.Cities.ContainsKey(trip.Home) || !state.Cities.ContainsKey(trip.Destination) ||
                        !state.OfficerFaction.TryGetValue(trip.OfficerId, out var owner) ||
                        owner != trip.Owner || state.SpyTrips.Exists(t => t.OfficerId == trip.OfficerId)) continue;
                    state.SpyTrips.Add(trip.Copy());
                    if (!trip.Returned) state.OfficerCity.Remove(trip.OfficerId);
                }
            if (d.version >= 48 && d.district_reports != null)
                foreach (var r in d.district_reports)
                    if (r != null && !string.IsNullOrEmpty(r.CityId) &&
                        state.Cities.ContainsKey(r.CityId) && r.Expires > state.TurnCount)
                        state.DistrictReports.Add(r);
            CityAccounts.SyncAll(state);
            if(d.version>=50){
                state.Day=Math.Max(1,Math.Min(30,d.day));
                if(d.journeys!=null)foreach(var j in d.journeys){
                    if(j==null||j.From==null||j.To==null||j.Owner==null||j.Route==null||j.Route.Length<2||
                        !state.Factions.ContainsKey(j.Owner)||j.Route[0]!=j.From||j.Route[j.Route.Length-1]!=j.To||
                        Array.Exists(j.Route,id=>id==null||!state.Cities.ContainsKey(id))||
                        j.Troops<0||j.Speed<=0||j.Distance<=0||j.Done<0||j.Done>j.Distance)continue;
                    state.Journeys.Add(j.Copy());
                    if(!string.IsNullOrEmpty(j.Officer))state.OfficerCity.Remove(j.Officer);
                }
            }
            state.MarketHubs.Clear();
            if(d.marketHubs!=null)foreach(var id in d.marketHubs)
                if(!string.IsNullOrEmpty(id) && state.Cities.ContainsKey(id) && !state.MarketHubs.Contains(id) && state.MarketHubs.Count<5)
                    state.MarketHubs.Add(id);
            if(d.marketSales!=null) foreach(string entry in d.marketSales)
            {
                var pair=(entry??"").Split('|');
                if(pair.Length>=2 && pair[0]!="chuanguo_yuxi" && OfficerLife.ItemById(pair[0])!=null &&
                    state.Cities.ContainsKey(pair[1]) && OfficerLife.OwnerOf(state,pair[0])==null)
                {
                    var path=new List<string>();
                    for(int i=1;i<pair.Length && path.Count<6;i++)
                        if(state.Cities.ContainsKey(pair[i]) && !path.Contains(pair[i]))path.Add(pair[i]);
                    state.MarketSales[pair[0]]=path;
                }
            }
            OfficerLife.AssignSignatureItems(state);
            return state;
        }
    }
}
