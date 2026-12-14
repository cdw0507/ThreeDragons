using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>외교 제안 종류.</summary>
    public enum DiplomacyKind { Alliance, NonAggression, Peace }

    /// <summary>
    /// 외교 성공률 요인 분해. 사신 능력뿐 아니라 상황 관리
    /// (관계·공통의 적·다면전·호의 누적·불가침 신뢰)가 성공
    /// 가능성 자체를 높이도록 설계했습니다. UI가 요인별로 표시합니다.
    /// </summary>
    public class DiplomacyFactors
    {
        public DiplomacyKind Kind;
        public int Base;
        public int Relation;
        public int Envoy;
        public int Advisor;
        public int CommonEnemy;
        public int TheirMultiFront;
        public int OurMultiFront;
        public int Goodwill;
        public int PowerBalance;
        public int Border;
        public int Trust;        // 불가침 유지/동맹 관계 등 신뢰 요인
        public int Conflict;     // 상대 동맹이 내 적, 내 동맹이 상대와 전쟁 등
        public int RequiredRelation;
        public int Chance;
        public bool Eligible;
        public string BlockedKey; // 제안 불가 사유 로컬라이제이션 키
        public Officer EnvoyOfficer;
    }

    /// <summary>군사의 외교 상황 관리 제안 한 건.</summary>
    public class DiplomacyRecommendation
    {
        public string TargetFactionId;
        public DiplomacyKind Kind;
        public bool IsGift;
        public int Score;
        public int Chance;
        public string ReasonKey;
    }

    /// <summary>
    /// 군사/모사 등록과 외교 상황 관리.
    ///
    /// 설계 원칙:
    /// - 지력 높은 장수를 군사(1명)/모사(최대 3명)로 등록하면 군주가
    ///   편해집니다. 자동구독 성과 상한 소폭 보정, 담당관 배치 제안
    ///   적용, 정탐/첩자 성과, 외교 성공률과 상황 관리 제안 품질이
    ///   군사 지력에 비례해 좋아집니다.
    /// - 적을 많이 만들지 않고 하나의 전쟁만 하도록, 전쟁 상태와
    ///   다면전 위험을 추적해 경고하고 동맹/불가침/호감 관리 제안을
    ///   냅니다. AI도 다면전을 피하고 현재 전쟁에 집중합니다.
    /// - 외교 성공률은 사신 능력뿐 아니라 상황 요인으로 결정됩니다.
    ///   선물 호의 누적, 공통의 적, 상대의 다면전, 불가침 신뢰를
    ///   쌓으면 성공 가능성 자체와 제안 가능 관계 문턱이 좋아집니다.
    /// </summary>
    public static class DiplomacyAdvisor
    {
        public const int MaxAdvisors = 3;
        public const int WarDurationMonths = 6;      // 마지막 전투 후 전쟁 상태 유지
        public const int NonAggressionMonths = 12;   // 불가침 기간
        public const int PeaceNonAggressionMonths = 6;
        public const int DiplomacyCooldownMonths = 3;

        // ---------- 군사/모사 등록 ----------

        public static bool IsValidOfficer(GameState state, FactionState faction,
            string officerId)
        {
            if (state == null || faction == null ||
                string.IsNullOrEmpty(officerId)) return false;
            string owner;
            return state.OfficerFaction.TryGetValue(officerId, out owner) &&
                   owner == faction.Id &&
                   !state.DeadOfficers.Contains(officerId) &&
                   !state.PrisonerOf.ContainsKey(officerId) &&
                   state.Data != null &&
                   state.Data.OfficerById.ContainsKey(officerId);
        }

        public static Officer OfficerById(GameState state, string officerId)
        {
            Officer o;
            if (state == null || state.Data == null ||
                string.IsNullOrEmpty(officerId) ||
                !state.Data.OfficerById.TryGetValue(officerId, out o))
                return null;
            return o;
        }

        public static Officer Strategist(GameState state, FactionState faction)
        {
            if (faction == null ||
                !IsValidOfficer(state, faction, faction.StrategistOfficerId))
                return null;
            return OfficerById(state, faction.StrategistOfficerId);
        }

        public static List<Officer> Advisors(GameState state,
            FactionState faction)
        {
            List<Officer> result = new List<Officer>();
            if (faction == null || faction.AdvisorOfficerIds == null)
                return result;
            foreach (string id in faction.AdvisorOfficerIds)
            {
                if (result.Count >= MaxAdvisors) break;
                if (id == faction.StrategistOfficerId) continue;
                if (IsValidOfficer(state, faction, id))
                    result.Add(OfficerById(state, id));
            }
            return result;
        }

        /// <summary>지력 순 후보 (군주 제외). 군사/모사 추천과 등록 UI용.</summary>
        public static List<Officer> Candidates(GameState state,
            FactionState faction, int limit)
        {
            List<Officer> result = new List<Officer>();
            if (state == null || faction == null) return result;
            foreach (KeyValuePair<string, string> kv in state.OfficerFaction)
            {
                if (kv.Value != faction.Id) continue;
                if (kv.Key == faction.RulerOfficerId) continue;
                if (!IsValidOfficer(state, faction, kv.Key)) continue;
                result.Add(OfficerById(state, kv.Key));
            }
            result.Sort((a, b) =>
            {
                int d = state.EffectiveIntelligence(b)
                    .CompareTo(state.EffectiveIntelligence(a));
                if (d != 0) return d;
                d = state.EffectiveStat(b, "politics")
                    .CompareTo(state.EffectiveStat(a, "politics"));
                if (d != 0) return d;
                return state.EffectiveStat(b, "charm")
                    .CompareTo(state.EffectiveStat(a, "charm"));
            });
            if (limit > 0 && result.Count > limit)
                result.RemoveRange(limit, result.Count - limit);
            return result;
        }

        public static Officer RecommendedStrategist(GameState state,
            FactionState faction)
        {
            List<Officer> c = Candidates(state, faction, 1);
            return c.Count > 0 ? c[0] : null;
        }

        /// <summary>AI 세력은 지력 최고 장수를 군사, 다음 지력 60+ 장수를
        /// 모사로 자동 등록합니다. 플레이어는 직접 등록해야 보너스가 붙습니다.</summary>
        public static void EnsureAiAppointments(GameState state,
            FactionState faction)
        {
            if (state == null || faction == null || faction.IsPlayer ||
                faction.Id == "Neutral" || !faction.Alive) return;
            List<Officer> candidates = Candidates(state, faction, 8);
            if (candidates.Count == 0) return;
            if (!IsValidOfficer(state, faction, faction.StrategistOfficerId))
                faction.StrategistOfficerId = candidates[0].id;
            if (faction.AdvisorOfficerIds == null)
                faction.AdvisorOfficerIds = new List<string>();
            faction.AdvisorOfficerIds.RemoveAll(id =>
                !IsValidOfficer(state, faction, id) ||
                id == faction.StrategistOfficerId);
            foreach (Officer o in candidates)
            {
                if (faction.AdvisorOfficerIds.Count >= MaxAdvisors) break;
                if (o.id == faction.StrategistOfficerId) continue;
                if (state.EffectiveIntelligence(o) < 60) continue;
                if (!faction.AdvisorOfficerIds.Contains(o.id))
                    faction.AdvisorOfficerIds.Add(o.id);
            }
        }

        /// <summary>
        /// 군사/모사 종합 점수. 군사 지력이 중심이고 모사는 지력 60
        /// 초과분만 소폭 보탭니다. 군사 없이 모사만 있으면 절반만 인정.
        /// 등록이 없으면 0 (보너스 없음).
        /// </summary>
        public static float AdvisorScore(GameState state, FactionState faction)
        {
            if (state == null || faction == null) return 0f;
            Officer strategist = Strategist(state, faction);
            float advisorBonus = 0f;
            foreach (Officer o in Advisors(state, faction))
                advisorBonus += Math.Max(0,
                    state.EffectiveIntelligence(o) - 60) * 0.15f;
            advisorBonus = Math.Min(8f, advisorBonus);
            if (strategist != null)
                return Math.Min(110f,
                    state.EffectiveIntelligence(strategist) + advisorBonus);
            if (advisorBonus > 0f) return 50f + advisorBonus * 0.5f;
            return 0f;
        }

        public static float AdvisorScore(GameState state, string factionId)
        {
            FactionState f;
            if (state == null || string.IsNullOrEmpty(factionId) ||
                !state.Factions.TryGetValue(factionId, out f)) return 0f;
            return AdvisorScore(state, f);
        }

        /// <summary>자동 성과 점수 보정 (군사 지력 100이면 약 +3.2,
        /// 모사까지 갖추면 최대 +4). 담당관 상한이 소폭 오릅니다.</summary>
        public static float AdvisorAutoBonus(GameState state, string factionId)
        {
            float score = AdvisorScore(state, factionId);
            if (score <= 60f) return 0f;
            return Math.Min(4f, (score - 60f) * 0.08f);
        }

        /// <summary>
        /// 군사의 담당관 배치 제안 적용: 항목별 자동 선정보다 불리한
        /// 지정 담당관을 해제하고, 장수 없는 도시에 여유 도시 장수를
        /// 옮깁니다. 군사 지력이 높을수록 한 번에 더 많이 정리합니다.
        /// 적용 건수를 반환합니다.
        /// </summary>
        public static int ApplyPlacementSuggestions(GameState state,
            FactionState faction)
        {
            if (state == null || faction == null) return 0;
            float score = AdvisorScore(state, faction);
            int budget = score >= 90f ? 8 : score >= 75f ? 5 :
                         score >= 60f ? 3 : 1;
            int applied = 0;
            int[] kinds = { EconomyUnits.AutoSecurityKind,
                            EconomyUnits.AutoTrainingKind,
                            EconomyUnits.AutoCultivationKind,
                            EconomyUnits.AutoCommerceKind };
            foreach (CityState cs in state.CitiesOf(faction.Id))
            {
                if (applied >= budget) break;
                Officer designated =
                    EconomyUnits.DesignatedAutoOfficer(state, cs);
                if (designated == null) continue;
                float designatedSum = 0f, bestSum = 0f;
                foreach (int kind in kinds)
                {
                    designatedSum += EconomyUnits.AutoCapForScore(
                        EconomyUnits.AutoRelevantScore(state, designated, kind),
                        kind);
                    // 지정 해제 시 항목별 최고 장수 점수
                    float best = EconomyUnits.AutoOfficialScore;
                    foreach (Officer o in state.OfficersIn(cs.Id))
                    {
                        string owner;
                        if (!state.OfficerFaction.TryGetValue(o.id, out owner) ||
                            owner != faction.Id) continue;
                        best = Math.Max(best,
                            EconomyUnits.AutoRelevantScore(state, o, kind));
                    }
                    bestSum += EconomyUnits.AutoCapForScore(best, kind);
                }
                if (bestSum > designatedSum + 4f)
                {
                    cs.AutoOfficerId = "";
                    applied++;
                }
            }
            // 장수 없는 도시에 여유 장수 재배치
            foreach (CityState cs in state.CitiesOf(faction.Id))
            {
                if (applied >= budget) break;
                bool hasOfficer = false;
                foreach (Officer o in state.OfficersIn(cs.Id))
                {
                    string owner;
                    if (state.OfficerFaction.TryGetValue(o.id, out owner) &&
                        owner == faction.Id) { hasOfficer = true; break; }
                }
                if (hasOfficer) continue;
                Officer mover = null;
                foreach (CityState donor in state.CitiesOf(faction.Id))
                {
                    if (donor.Id == cs.Id) continue;
                    List<Officer> officers = new List<Officer>();
                    foreach (Officer o in state.OfficersIn(donor.Id))
                    {
                        string owner;
                        if (state.OfficerFaction.TryGetValue(o.id, out owner) &&
                            owner == faction.Id &&
                            o.id != faction.RulerOfficerId &&
                            o.id != faction.StrategistOfficerId)
                            officers.Add(o);
                    }
                    if (officers.Count < 3) continue;
                    officers.Sort((a, b) => GameState.TotalStats(a)
                        .CompareTo(GameState.TotalStats(b)));
                    mover = officers[0];
                    break;
                }
                if (mover != null &&
                    state.MoveOfficer(faction.Id, mover.id, cs.Id) != null)
                    applied++;
            }
            if (applied > 0)
                state.AddLog(L.F("log_advisor_placement",
                    state.FactionName(faction.Id), applied));
            return applied;
        }

        // ---------- 전쟁 / 불가침 / 호의 상태 ----------

        public static bool AtWar(GameState state, string a, string b)
        {
            if (state == null || a == b || a == "Neutral" || b == "Neutral")
                return false;
            int until;
            return state.WarUntilTurn.TryGetValue(
                       GameState.PairKey(a, b), out until) &&
                   until >= state.TurnCount;
        }

        public static bool HasNonAggression(GameState state, string a,
            string b)
        {
            if (state == null || a == b || a == "Neutral" || b == "Neutral")
                return false;
            int until;
            return state.NonAggressionUntilTurn.TryGetValue(
                       GameState.PairKey(a, b), out until) &&
                   until >= state.TurnCount;
        }

        public static int NonAggressionMonthsLeft(GameState state, string a,
            string b)
        {
            int until;
            if (state == null ||
                !state.NonAggressionUntilTurn.TryGetValue(
                    GameState.PairKey(a, b), out until)) return 0;
            return Math.Max(0, until - state.TurnCount);
        }

        public static int Goodwill(GameState state, string a, string b)
        {
            int v;
            if (state == null ||
                !state.DiplomaticGoodwill.TryGetValue(
                    GameState.PairKey(a, b), out v)) return 0;
            return Math.Max(0, v);
        }

        public static List<string> WarEnemies(GameState state, string factionId)
        {
            List<string> result = new List<string>();
            if (state == null) return result;
            foreach (FactionState other in state.Factions.Values)
            {
                if (other.Id == factionId || other.Id == "Neutral" ||
                    !other.Alive) continue;
                if (AtWar(state, factionId, other.Id)) result.Add(other.Id);
            }
            return result;
        }

        public static int WarCount(GameState state, string factionId)
        {
            return WarEnemies(state, factionId).Count;
        }

        /// <summary>국경을 맞댄 세력 id 집합.</summary>
        public static HashSet<string> NeighborFactions(GameState state,
            string factionId)
        {
            HashSet<string> result = new HashSet<string>();
            if (state == null) return result;
            foreach (CityState cs in state.CitiesOf(factionId))
            {
                if (cs.Def == null || cs.Def.connections == null) continue;
                foreach (CityConnection conn in cs.Def.connections)
                {
                    CityState other;
                    if (state.Cities.TryGetValue(conn.to, out other) &&
                        other.OwnerFactionId != factionId &&
                        other.OwnerFactionId != "Neutral")
                        result.Add(other.OwnerFactionId);
                }
            }
            return result;
        }

        /// <summary>적대 국경 세력 수 (전쟁 중이거나 관계 -40 이하).</summary>
        public static int HostileNeighborCount(GameState state,
            string factionId)
        {
            int n = 0;
            foreach (string other in NeighborFactions(state, factionId))
                if (AtWar(state, factionId, other) ||
                    state.GetRelation(factionId, other) <= -40) n++;
            return n;
        }

        /// <summary>다면전 위험도: 동시 전쟁 수와 적대 국경을 합산.</summary>
        public static int MultiFrontRisk(GameState state, string factionId)
        {
            return WarCount(state, factionId) * 2 +
                   HostileNeighborCount(state, factionId);
        }

        /// <summary>상대 세력 위협도 (도시/병력/국경/관계/전쟁 종합).</summary>
        public static int ThreatScore(GameState state, string factionId,
            string otherId)
        {
            if (state == null) return 0;
            int myCities = Math.Max(1, state.CitiesOf(factionId).Count);
            int theirCities = state.CitiesOf(otherId).Count;
            int myTroops = Math.Max(1, state.TotalTroopsOf(factionId));
            int theirTroops = state.TotalTroopsOf(otherId);
            int score = theirCities * 100 / (myCities + theirCities) / 2 +
                        theirTroops * 100 / (myTroops + theirTroops) / 2;
            if (NeighborFactions(state, factionId).Contains(otherId))
                score += 20;
            if (AtWar(state, factionId, otherId)) score += 30;
            int relation = state.GetRelation(factionId, otherId);
            if (relation <= -40) score += 15;
            else if (relation >= 40) score -= 15;
            if (state.AreAllied(factionId, otherId)) score -= 40;
            if (HasNonAggression(state, factionId, otherId)) score -= 20;
            return Math.Max(0, Math.Min(150, score));
        }

        // ---------- 외교 성공률 요인 ----------

        /// <summary>사신 장수: 지력/매력 종합 최고 (군사 포함).</summary>
        public static Officer BestEnvoy(GameState state, string factionId)
        {
            Officer best = null;
            float bestScore = -1f;
            if (state == null) return null;
            foreach (KeyValuePair<string, string> kv in state.OfficerFaction)
            {
                if (kv.Value != factionId) continue;
                Officer o = OfficerById(state, kv.Key);
                if (o == null) continue;
                float score = state.EffectiveIntelligence(o) * 0.6f +
                              state.EffectiveStat(o, "charm") * 0.4f;
                if (score > bestScore) { bestScore = score; best = o; }
            }
            return best;
        }

        private static int ClampFactor(float v, int min, int max)
        {
            return Math.Max(min, Math.Min(max, (int)Math.Round(v)));
        }

        /// <summary>
        /// 외교 제안 성공률 요인 분해. 상황 관리(호의 누적, 공통의 적,
        /// 상대 다면전, 불가침 신뢰)가 성공 가능성과 제안 가능 관계
        /// 문턱을 함께 개선합니다.
        /// </summary>
        public static DiplomacyFactors Evaluate(GameState state, string fromId,
            string toId, DiplomacyKind kind)
        {
            DiplomacyFactors f = new DiplomacyFactors { Kind = kind };
            if (state == null || string.IsNullOrEmpty(fromId) ||
                string.IsNullOrEmpty(toId) || fromId == toId)
            {
                f.BlockedKey = "diplomacy_blocked_invalid";
                return f;
            }
            FactionState to;
            if (!state.Factions.TryGetValue(toId, out to) || !to.Alive ||
                toId == "Neutral")
            {
                f.BlockedKey = "diplomacy_blocked_invalid";
                return f;
            }
            int relation = state.GetRelation(fromId, toId);
            bool atWar = AtWar(state, fromId, toId);
            bool allied = state.AreAllied(fromId, toId);
            bool nonAgg = HasNonAggression(state, fromId, toId);
            int goodwill = Goodwill(state, fromId, toId);

            // 공통의 적 / 다면전 상황
            HashSet<string> myWars = new HashSet<string>(
                WarEnemies(state, fromId));
            HashSet<string> theirWars = new HashSet<string>(
                WarEnemies(state, toId));
            int commonEnemies = 0;
            foreach (string e in myWars)
                if (e != toId && theirWars.Contains(e)) commonEnemies++;
            int theirOtherWars = 0;
            foreach (string e in theirWars)
                if (e != fromId) theirOtherWars++;
            int myOtherWars = 0;
            foreach (string e in myWars)
                if (e != toId) myOtherWars++;

            // 신뢰/갈등 요인
            int trust = 0;
            if (nonAgg && kind == DiplomacyKind.Alliance) trust += 10;
            if (allied && kind != DiplomacyKind.Alliance) trust += 5;
            int conflict = 0;
            foreach (FactionState other in state.Factions.Values)
            {
                if (other.Id == fromId || other.Id == toId ||
                    other.Id == "Neutral" || !other.Alive) continue;
                // 상대의 동맹이 내 전쟁 상대면 동맹/불가침이 어려움
                if (state.AreAllied(toId, other.Id) &&
                    AtWar(state, fromId, other.Id)) conflict -= 12;
                // 내 동맹이 상대와 전쟁 중이면 마찬가지
                if (state.AreAllied(fromId, other.Id) &&
                    AtWar(state, toId, other.Id)) conflict -= 12;
            }
            conflict = Math.Max(-24, conflict);

            f.EnvoyOfficer = BestEnvoy(state, fromId);
            float envoyScore = f.EnvoyOfficer != null
                ? state.EffectiveIntelligence(f.EnvoyOfficer) * 0.6f +
                  state.EffectiveStat(f.EnvoyOfficer, "charm") * 0.4f
                : 40f;
            f.Envoy = ClampFactor((envoyScore - 60f) * 0.25f, -8, 10);
            float advisorScore = AdvisorScore(state, fromId);
            f.Advisor = advisorScore > 0f
                ? ClampFactor((advisorScore - 60f) * 0.15f, -3, 7) : 0;
            f.Goodwill = Math.Min(12, goodwill / 2);
            int cityDiff = state.CitiesOf(fromId).Count -
                           state.CitiesOf(toId).Count;
            f.PowerBalance = ClampFactor(cityDiff * 1.5f, -10, 10);
            f.Border = NeighborFactions(state, fromId).Contains(toId)
                ? (kind == DiplomacyKind.NonAggression ? 8 : 5) : 0;
            f.Trust = trust;
            f.Conflict = conflict;

            switch (kind)
            {
                case DiplomacyKind.Alliance:
                    f.Base = 15;
                    f.Relation = ClampFactor(relation * 0.35f, -35, 35);
                    f.CommonEnemy = Math.Min(16, commonEnemies * 8);
                    f.TheirMultiFront = Math.Min(14, theirOtherWars * 7);
                    f.OurMultiFront = -Math.Min(9, myOtherWars * 3);
                    // 상황 관리를 잘하면 제안 가능 관계 문턱이 낮아짐
                    f.RequiredRelation = Math.Max(10,
                        40 - commonEnemies * 8 - theirOtherWars * 5 -
                        Math.Min(10, goodwill / 2) - (nonAgg ? 10 : 0));
                    if (allied) f.BlockedKey = "diplomacy_blocked_allied";
                    else if (atWar) f.BlockedKey = "diplomacy_blocked_war";
                    else if (relation < f.RequiredRelation)
                        f.BlockedKey = "diplomacy_blocked_relation";
                    break;
                case DiplomacyKind.NonAggression:
                    f.Base = 35;
                    f.Relation = ClampFactor(relation * 0.25f, -25, 25);
                    f.CommonEnemy = Math.Min(8, commonEnemies * 4);
                    f.TheirMultiFront = Math.Min(10, theirOtherWars * 5);
                    f.OurMultiFront = -Math.Min(6, myOtherWars * 2);
                    f.RequiredRelation = Math.Max(-30,
                        -10 - commonEnemies * 5 - theirOtherWars * 4 -
                        Math.Min(8, goodwill / 2));
                    if (allied || nonAgg)
                        f.BlockedKey = "diplomacy_blocked_covered";
                    else if (atWar) f.BlockedKey = "diplomacy_blocked_war_peace";
                    else if (relation < f.RequiredRelation)
                        f.BlockedKey = "diplomacy_blocked_relation";
                    break;
                default: // Peace
                    f.Base = 30;
                    f.Relation = ClampFactor(relation * 0.15f, -15, 15);
                    f.CommonEnemy = Math.Min(8, commonEnemies * 4);
                    f.TheirMultiFront = Math.Min(16, theirOtherWars * 8);
                    f.OurMultiFront = -Math.Min(10, myOtherWars * 5);
                    f.RequiredRelation = -100;
                    if (!atWar) f.BlockedKey = "diplomacy_blocked_no_war";
                    break;
            }

            int lastTurn;
            string cooldownKey = GameState.PairKey(fromId, toId) + "|" +
                                 (int)kind;
            if (f.BlockedKey == null &&
                state.LastDiplomacyTurn.TryGetValue(cooldownKey,
                    out lastTurn) &&
                state.TurnCount - lastTurn < DiplomacyCooldownMonths)
                f.BlockedKey = "diplomacy_blocked_cooldown";

            f.Chance = Math.Max(5, Math.Min(95,
                f.Base + f.Relation + f.Envoy + f.Advisor + f.CommonEnemy +
                f.TheirMultiFront + f.OurMultiFront + f.Goodwill +
                f.PowerBalance + f.Border + f.Trust + f.Conflict));
            f.Eligible = f.BlockedKey == null;
            return f;
        }

        // ---------- 외교 상황 관리 제안 ----------

        /// <summary>
        /// 군사의 외교 상황 관리 제안. 하나의 전쟁만 하도록, 전쟁 중이면
        /// 다른 국경을 먼저 안정시키고(불가침/선물), 다면전이면 약한
        /// 상대와 강화를, 공통의 적이 있으면 동맹을 제안합니다.
        /// 군사 지력이 높을수록 제안 수와 정확도(성공률 표시)가 오릅니다.
        /// </summary>
        public static List<DiplomacyRecommendation> Recommendations(
            GameState state, string factionId)
        {
            List<DiplomacyRecommendation> result =
                new List<DiplomacyRecommendation>();
            if (state == null) return result;
            float advisorScore = AdvisorScore(state, factionId);
            int maxCount = advisorScore >= 85f ? 3 :
                           advisorScore >= 65f ? 2 : 1;
            int myWars = WarCount(state, factionId);
            HashSet<string> neighbors = NeighborFactions(state, factionId);

            foreach (FactionState other in state.Factions.Values)
            {
                if (other.Id == factionId || other.Id == "Neutral" ||
                    !other.Alive) continue;
                bool neighbor = neighbors.Contains(other.Id);
                bool atWar = AtWar(state, factionId, other.Id);
                int relation = state.GetRelation(factionId, other.Id);
                int threat = ThreatScore(state, factionId, other.Id);

                if (atWar && myWars >= 2)
                {
                    // 다면전: 약한 전쟁 상대와 강화해 전선을 줄임
                    DiplomacyFactors f = Evaluate(state, factionId, other.Id,
                        DiplomacyKind.Peace);
                    if (f.Eligible)
                        result.Add(new DiplomacyRecommendation
                        {
                            TargetFactionId = other.Id,
                            Kind = DiplomacyKind.Peace,
                            Chance = f.Chance,
                            Score = 100 + f.Chance - threat / 2,
                            ReasonKey = "advisor_reason_peace_multifront",
                        });
                    continue;
                }
                if (atWar) continue;
                if (state.AreAllied(factionId, other.Id)) continue;

                // 공통의 적 동맹 기회
                DiplomacyFactors alliance = Evaluate(state, factionId,
                    other.Id, DiplomacyKind.Alliance);
                if (alliance.Eligible && alliance.CommonEnemy > 0)
                {
                    result.Add(new DiplomacyRecommendation
                    {
                        TargetFactionId = other.Id,
                        Kind = DiplomacyKind.Alliance,
                        Chance = alliance.Chance,
                        Score = 70 + alliance.Chance,
                        ReasonKey = "advisor_reason_common_enemy",
                    });
                    continue;
                }
                // 전쟁 중일 때 다른 국경 안정 (불가침)
                if (neighbor && myWars >= 1 &&
                    !HasNonAggression(state, factionId, other.Id))
                {
                    DiplomacyFactors na = Evaluate(state, factionId, other.Id,
                        DiplomacyKind.NonAggression);
                    if (na.Eligible)
                    {
                        result.Add(new DiplomacyRecommendation
                        {
                            TargetFactionId = other.Id,
                            Kind = DiplomacyKind.NonAggression,
                            Chance = na.Chance,
                            Score = 60 + threat / 2 + na.Chance / 2,
                            ReasonKey = "advisor_reason_secure_border",
                        });
                        continue;
                    }
                }
                // 적대 국경 호감 관리 (선물로 상황 자체를 개선)
                if (neighbor && relation < 20)
                {
                    result.Add(new DiplomacyRecommendation
                    {
                        TargetFactionId = other.Id,
                        IsGift = true,
                        Chance = 100,
                        Score = 40 + threat / 2 + (20 - relation) / 2,
                        ReasonKey = "advisor_reason_gift_hostile",
                    });
                    continue;
                }
                // 우호 세력 동맹으로 적 수 줄이기
                if (alliance.Eligible && relation >= 40)
                {
                    result.Add(new DiplomacyRecommendation
                    {
                        TargetFactionId = other.Id,
                        Kind = DiplomacyKind.Alliance,
                        Chance = alliance.Chance,
                        Score = 50 + alliance.Chance / 2,
                        ReasonKey = "advisor_reason_alliance_friendly",
                    });
                }
            }
            result.Sort((a, b) => b.Score.CompareTo(a.Score));
            if (result.Count > maxCount)
                result.RemoveRange(maxCount, result.Count - maxCount);
            return result;
        }

        /// <summary>
        /// 월말 외교 상황 정리: 호의 누적 감쇠, AI 군사/모사 자동 등록,
        /// 플레이어 다면전 경고. 전쟁/불가침 만료는 턴 비교로 처리합니다.
        /// </summary>
        public static void ProcessMonthly(GameState state)
        {
            if (state == null) return;
            List<string> keys = new List<string>(
                state.DiplomaticGoodwill.Keys);
            foreach (string key in keys)
            {
                int v = state.DiplomaticGoodwill[key] - 1;
                if (v <= 0) state.DiplomaticGoodwill.Remove(key);
                else state.DiplomaticGoodwill[key] = v;
            }
            foreach (FactionState faction in state.Factions.Values)
                EnsureAiAppointments(state, faction);

            // 다면전 불이익: 동시 전쟁 2개 이상이면 민심 압박.
            // 군사 지력이 높으면 상황 관리로 압박을 막아줍니다.
            foreach (FactionState faction in state.Factions.Values)
            {
                if (faction.Id == "Neutral" || !faction.Alive) continue;
                int wars = WarCount(state, faction.Id);
                if (wars < 2) continue;
                if (AdvisorScore(state, faction) >= 85f) continue;
                foreach (CityState cs in state.CitiesOf(faction.Id))
                    cs.Morale = Math.Max(0, cs.Morale - (wars - 1));
                if (faction.IsPlayer)
                    state.Alerts.Add(L.F("alert_multifront", wars));
            }
        }
    }
}
