using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 군주 목표 AI: 장수가 적으면 장수 늘리기(수색·등용·포로
    /// 회유·포상 유지)가 우선이고, 도시 대비 장수가 포화되면
    /// 빈땅·타국 도시를 빼앗는 확장이 목표이며, 칭왕 이후에는
    /// 황제가 목표라 주변국가 도시를 빼앗는 데 집중합니다.
    /// 공격 횟수는 규모로 제한해 급격한 팽창과 교착을 함께 막습니다.
    /// </summary>
    public static class FactionAi
    {
        public const int DevelopCost = 300;

        public static void TakeTurn(GameState state, FactionState faction, Random rng)
        {
            if (state == null || faction == null || faction.Def == null) return;
            if (rng == null) rng = new Random();
            if (!faction.Alive || faction.Id == "Neutral") return;
            List<CityState> mine = state.CitiesOf(faction.Id);
            if (mine.Count == 0) return;

            // 내정: 도시 명령 (민심/징병/개간/상업/개발/수색). 명령 수는 세력 규모에 비례해 제한
            // AI는 미니게임 없이 자동개간/자동상업 구독+자동 명령으로 수치만 관리합니다.
            int maxCommands = Math.Max(2, mine.Count / 4);
            int officerCount = state.OfficerCountOf(faction.Id);
            GameState.RulerGoal goal = state.RulerGoalOf(faction.Id);
            bool recruitGoal =
                goal == GameState.RulerGoal.RecruitOfficers;
            mine.Sort((a, b) => a.Development.CompareTo(b.Development));
            int commands = 0;
            foreach (CityState cs in mine)
            {
                if (commands >= maxCommands) break;
                GameState.CityCommand command;
                if (cs.Morale < 45 &&
                    !(cs.AutoSecurityPaid && cs.Morale >= 35))
                    command = GameState.CityCommand.Pacify;
                else if (IsBorderCity(state, cs, faction.Id) &&
                         cs.Troops < cs.TroopCap * 55 / 100)
                    command = GameState.CityCommand.Conscript;
                else if (recruitGoal &&
                         officerCount < state.OfficerTargetCount(
                             faction.Id))
                    // 장수 부족이면 개간·상업·개발보다 수색 우선
                    command = GameState.CityCommand.Search;
                else if (cs.Cultivation < 30)
                    command = GameState.CityCommand.Cultivate;
                else if (cs.Commerce < 35)
                    command = GameState.CityCommand.Commerce;
                else if (IsBorderCity(state, cs, faction.Id) &&
                         cs.Training < EconomyUnits.TrainingAutoCapFor(
                             state, cs) - 10f)
                    command = GameState.CityCommand.Train;
                else if (cs.Development < 85)
                    command = GameState.CityCommand.Develop;
                else if (officerCount < mine.Count * 3 &&
                         rng.Next(100) < (recruitGoal ? 60 : 25))
                    command = GameState.CityCommand.Search;
                else
                    continue;
                // 구독료+병종 프리미엄을 예비비로 남기고 명령
                float reserve = (recruitGoal ? 700f : 1500f) +
                    EconomyUnits.EstimatedAutoDue(state, faction) +
                    Math.Max(0f,
                        EconomyUnits.EstimatedUnitDue(state, faction)) +
                    EconomyUnits.EstimatedWarshipDue(state, faction);
                if (faction.Gold <
                    GameState.CommandCost(command) + reserve) break;
                if (state.ExecuteCityCommand(faction.Id, cs.Id, command, rng)
                    != null)
                    commands++;
            }

            float autoReserve = EconomyUnits.EstimatedAutoDue(state, faction) +
                Math.Max(0f, EconomyUnits.EstimatedUnitDue(state, faction)) +
                EconomyUnits.EstimatedWarshipDue(state, faction);
            // 포상 유지: 장수 확보가 목표인 소국 군주는 포로
            // 회유 장수와 충성 낮은 장수에게 포상을 자주 해
            // 어렵게 얻은 장수를 놓치지 않으려 합니다.
            // 회유 장수(합류 24개월 이내)는 충성 75 미만이면
            // 우선 포상하고, 일반 장수는 목표별 문턱을 씁니다.
            {
                // 일반 장수는 55 미만만, 회유 장수는 75 미만까지
                // 자주 포상해 자금 낭비 없이 유지에 집중합니다.
                int loyaltyThreshold = recruitGoal ? 55
                    : goal == GameState.RulerGoal.ImperialAmbition
                        ? 55 : 45;
                int maxRewards = recruitGoal ? 4
                    : goal == GameState.RulerGoal.ImperialAmbition
                        ? 3 : 2;
                float rewardReserve = recruitGoal ? 400f : 1000f;
                List<string> candidates = new List<string>();
                foreach (KeyValuePair<string, string> kv in
                         state.OfficerFaction)
                {
                    if (kv.Value != faction.Id) continue;
                    if (faction.RulerOfficerId == kv.Key) continue;
                    int loyalty = state.LoyaltyOf(kv.Key);
                    if (loyalty < loyaltyThreshold ||
                        (state.IsRecentPrisonerRecruit(kv.Key) &&
                         loyalty < 75))
                        candidates.Add(kv.Key);
                }
                // 회유 장수 먼저, 그다음 충성 낮은 순
                candidates.Sort((a, b) =>
                {
                    bool pa = state.IsRecentPrisonerRecruit(a);
                    bool pb = state.IsRecentPrisonerRecruit(b);
                    if (pa != pb) return pa ? -1 : 1;
                    return state.LoyaltyOf(a).CompareTo(
                        state.LoyaltyOf(b));
                });
                int rewarded = 0;
                foreach (string id in candidates)
                {
                    if (rewarded >= maxRewards) break;
                    if (faction.Gold <= rewardReserve + autoReserve)
                        break;
                    if (state.RewardOfficer(faction.Id, id) != null)
                        rewarded++;
                }
            }

            // 등용: 장수 확보가 목표면 자주, 여러 번, 성공률이
            // 좋은 후보를 골라 시도합니다. 확장·황제 목표에서도
            // 점령지를 맡길 장수는 필요하므로 가끔 시도합니다.
            {
                int recruitChance = recruitGoal ? 80
                    : goal == GameState.RulerGoal.ImperialAmbition
                        ? 40 : 15;
                int maxRecruits = recruitGoal ? 2 : 1;
                float recruitReserve = recruitGoal ? 500f : 1500f;
                for (int attempt = 0; attempt < maxRecruits; attempt++)
                {
                    if (faction.Gold <= recruitReserve + autoReserve)
                        break;
                    if (rng.Next(100) >= recruitChance) break;
                    List<Officer> free = state.FreeOfficers();
                    if (free.Count == 0) break;
                    // 상위 후보 중 등용 성공률·능력 대비 비용이
                    // 좋은 장수를 고릅니다(무작위 픽보다 목표 지향).
                    Officer best = null;
                    float bestScore = -1f;
                    int scan = Math.Min(30, free.Count);
                    for (int i = 0; i < scan; i++)
                    {
                        Officer cand = free[i];
                        int cost = state.RecruitCostFor(
                            faction.Id, cand);
                        if (cost <= 0 || faction.Gold < cost)
                            continue;
                        int chance = state.RecruitChance(
                            faction.Id, cand, cost);
                        float score = chance *
                            (1f + GameState.TotalStats(cand) / 400f) /
                            Math.Max(1f, cost / 100f);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = cand;
                        }
                    }
                    if (best == null) break;
                    state.TryRecruit(faction.Id, best.id, rng);
                }
            }

            // 외교 상황 관리: 적을 많이 만들지 않고 하나의 전쟁만
            // 하도록, 군사의 제안을 따릅니다. 군사 지력이 높을수록
            // 제안 실행 확률과 선택 품질이 오릅니다.
            DiplomacyAdvisor.EnsureAiAppointments(state, faction);
            float advisorScore = DiplomacyAdvisor.AdvisorScore(state,
                faction);
            int diplomacyChance = advisorScore >= 85f ? 45 :
                                  advisorScore >= 65f ? 30 : 15;
            if (rng.Next(100) < diplomacyChance)
            {
                List<DiplomacyRecommendation> recs =
                    DiplomacyAdvisor.Recommendations(state, faction.Id);
                foreach (DiplomacyRecommendation rec in recs)
                {
                    if (rec.IsGift)
                    {
                        if (faction.Gold > GameState.GiftCost + 1000 +
                                autoReserve &&
                            state.SendGift(faction.Id,
                                rec.TargetFactionId) != null)
                            break;
                        continue;
                    }
                    // 지력 낮은 군사는 성공률 낮은 제안도 무리하게 시도
                    if (advisorScore < 65f || rec.Chance >= 35)
                    {
                        state.ProposeDiplomacy(faction.Id,
                            rec.TargetFactionId, rec.Kind, rng);
                        break;
                    }
                }
            }

            // 확장: 가장 유리한 공격을 세력 규모만큼 반복 (동맹 세력은 공격하지 않음)
            // 큰 세력이 턴당 1회 공격 제한에 묶여 교착되는 것을 막기 위해
            // 도시 20개당 1회씩 공격합니다 (tools/simulate.py와 동일 규칙).
            int cityCount = state.CitiesOf(faction.Id).Count;
            int maxAttacks = goal == GameState.RulerGoal.ImperialAmbition
                ? Math.Max(1, cityCount / 15)
                : Math.Max(1, cityCount / 20);
            for (int i = 0; i < maxAttacks; i++)
                if (!AttackOnce(state, faction, rng)) break;
        }

        private static bool IsBorderCity(GameState state, CityState cs,
            string factionId)
        {
            if (cs == null || cs.Def == null || cs.Def.connections == null) return false;
            foreach (CityConnection conn in cs.Def.connections)
            {
                CityState other;
                if (state.Cities.TryGetValue(conn.to, out other) &&
                    other.OwnerFactionId != factionId)
                    return true;
            }
            return false;
        }

        private static bool AttackOnce(GameState state, FactionState faction, Random rng)
        {
            string bestFrom = null, bestTo = null;
            // 신뢰도 낮은 군주의 AI는 약탈·확장 욕심이 커서
            // 더 불리한 싸움도 걸고, 신뢰도 높으면 신중합니다.
            int nationalTrust = state.NationalTrustOf(faction.Id);
            GameState.RulerGoal goal = state.RulerGoalOf(faction.Id);
            // 장수 확보가 목표면 무리한 확장을 피하고(빈땅 위주),
            // 포화돼 확장이 목표면 조금 불리해도 나가며, 칭왕
            // 이후 황제 목표면 주변국 정복에 더 적극적입니다.
            float goalThreshold = goal ==
                    GameState.RulerGoal.RecruitOfficers ? 0.35f
                : goal == GameState.RulerGoal.ImperialAmbition
                    ? -0.18f : -0.08f;
            float bestRatio = 1.2f + (nationalTrust - 60) * 0.004f +
                              goalThreshold;
            foreach (CityState from in state.CitiesOf(faction.Id))
            {
                if (from.Troops < 2500) continue;
                Officer atkOfficer = SpyDispatch.Commander(state, from.Id, faction.Id, true);
                if (atkOfficer == null) continue;
                int send = from.Troops * 2 / 3;
                float atkPower = BattleResolver.EffectivePower(atkOfficer, send, false,
                    state.SkillPowerMultiplier(atkOfficer, false)) *
                    EconomyUnits.TrainingFactor(from.Training) *
                    EconomyUnits.UnitPowerFactor(faction, true) *
                    (from.AutoScoutPaid
                        ? 1f + 0.04f * EconomyUnits.AutoScoreFor(state,
                              from, EconomyUnits.AutoScoutKind) / 100f
                        : 1f); // 정탐 보정: 담당 지력 비례 (최대 +4%)

                City def = from.Def;
                if (def.connections == null) continue;
                foreach (CityConnection conn in def.connections)
                {
                    CityState to;
                    if (!state.Cities.TryGetValue(conn.to, out to)) continue;
                    if (to.OwnerFactionId == faction.Id) continue;
                    if (state.AreAllied(faction.Id, to.OwnerFactionId)) continue;
                    if (!state.Supplied(from,to,send))continue;
                    if (state.Journeys.Exists(j=>!j.Riding && j.Owner==faction.Id && j.From==from.Id))continue;
                    // 불가침 세력은 보통 공격하지 않지만, 신뢰도
                    // 낮은 군주는 약속을 깨고 칠 때가 있습니다.
                    // 동맹/불가침 유지 성향: 매력 높은 군주는
                    // 약속을 깨는 결정을 거의 하지 않고, 저매력
                    // 군주는 더 쉽게 파기·공격합니다.
                    Officer ruler = state.RulerOf(faction.Id);
                    int breakChance = Math.Max(0,
                        40 - nationalTrust -
                        GameState.CharmVirtueBias(ruler));
                    if (DiplomacyAdvisor.HasNonAggression(state, faction.Id,
                            to.OwnerFactionId) &&
                        !(nationalTrust < 40 &&
                          rng.Next(100) < breakChance))
                        continue;
                    // 우호 세력 공격은 꺼림 (필요 전력 비율 상승)
                    float relationPenalty =
                        state.GetRelation(faction.Id, to.OwnerFactionId) >= 40
                            ? (nationalTrust < 40 ? 1.05f
                               : goal == GameState.RulerGoal
                                     .ImperialAmbition ? 1.12f : 1.3f)
                            : 1f;
                    // 장수 부족 세력은 타국 도시보다 빈땅(중립)을
                    // 먼저 흡수해 장수 희석과 다면전을 피합니다.
                    if (goal == GameState.RulerGoal.RecruitOfficers &&
                        to.OwnerFactionId != "Neutral" &&
                        !DiplomacyAdvisor.AtWar(state, faction.Id,
                            to.OwnerFactionId))
                        relationPenalty *= 1.25f;
                    // 다면전 회피: 이미 다른 전쟁 중이면 새 전쟁 개시는
                    // 훨씬 유리할 때만. 군사 지력이 높을수록 더 신중하고,
                    // 현재 전쟁 상대에게 집중하면 보정.
                    bool currentWar = DiplomacyAdvisor.AtWar(state,
                        faction.Id, to.OwnerFactionId);
                    int otherWars = DiplomacyAdvisor.WarCount(state,
                        faction.Id) - (currentWar ? 1 : 0);
                    if (!currentWar && otherWars > 0)
                    {
                        float advisorScore =
                            DiplomacyAdvisor.AdvisorScore(state, faction);
                        float caution = advisorScore >= 85f ? 0.45f :
                                        advisorScore >= 65f ? 0.3f : 0.15f;
                        if (goal == GameState.RulerGoal
                                .ImperialAmbition)
                            caution *= 0.6f; // 황제 목표는 다면전도 감수
                        relationPenalty *= 1f + caution * otherWars;
                    }
                    Officer defOfficer =
                        SpyDispatch.Commander(state, to.Id, to.OwnerFactionId, false, from.Id);
                    FactionState defFaction;
                    state.Factions.TryGetValue(to.OwnerFactionId,
                        out defFaction);
                    float defPower =
                        BattleResolver.EffectivePower(defOfficer, to.Troops, true,
                            state.SkillPowerMultiplier(defOfficer, true)) *
                        EconomyUnits.TrainingFactor(to.Training) *
                        EconomyUnits.UnitPowerFactor(defFaction, false);
                    float ratio = atkPower / Math.Max(1f, defPower);
                    // 수전이면 전투용 배 비율이 높은 쪽이 유리
                    if (EconomyUnits.IsNavalCrossing(conn.crossing))
                    {
                        float atkShip = faction.EffectiveWarshipRatio;
                        float defShip = defFaction != null
                            ? defFaction.EffectiveWarshipRatio : 0.2f;
                        ratio *= (1f + (atkShip - 0.3f) * 0.3f) /
                                 (1f + (defShip - 0.3f) * 0.3f);
                    }
                    // 빈땅(중립) 선호는 확장 목표에서 강하고,
                    // 황제 목표에서는 주변국가 도시를 더 노립니다.
                    if (to.OwnerFactionId == "Neutral")
                        ratio *= goal == GameState.RulerGoal
                                .ExpandTerritory ? 1.18f
                            : goal == GameState.RulerGoal
                                .RecruitOfficers ? 1.15f : 1.05f;
                    else if (goal == GameState.RulerGoal
                                 .ImperialAmbition)
                        ratio *= 1.12f;
                    // 현재 전쟁 상대에게 집중 (하나의 전쟁만)
                    if (currentWar) ratio *= 1.1f;
                    // Prefer shorter commitments when the expected outcomes are similar.
                    int travel=CampaignRoad.Get(from.Def,to.Def).ArmyDays;
                    ratio/=1f+Math.Min(.20f,travel*.004f);
                    if (ratio > bestRatio * relationPenalty)
                    {
                        bestRatio = ratio;
                        bestFrom = from.Id;
                        bestTo = to.Id;
                    }
                }
            }

            if (bestFrom != null)
            {
                CityState from = state.Cities[bestFrom];
                return state.PlanAttack(faction.Id,bestFrom,bestTo,from.Troops*2/3,false)!=null;
            }
            return false;
        }
    }
}
