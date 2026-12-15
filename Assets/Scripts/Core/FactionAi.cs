using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 최소 AI: 매 턴 각 AI 세력이
    /// 1) 도시 명령(개발/징병/수색/민심)으로 내정을 하고,
    /// 2) 병력이 충분한 국경 도시에서 인접한 가장 약한 적/중립 도시를 공격합니다.
    /// 공격 횟수는 도시 20개당 1회로 제한해 급격한 팽창과 교착을 함께 막습니다.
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
                else if (officerCount < mine.Count * 3 && rng.Next(100) < 25)
                    command = GameState.CityCommand.Search;
                else
                    continue;
                // 구독료+병종 프리미엄을 예비비로 남기고 명령
                float reserve = 1500f +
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
            // 충성도 낮은 장수 포상 (최대 2명)
            if (faction.Gold > 1000 + autoReserve)
            {
                int rewarded = 0;
                List<string> ids = new List<string>(state.OfficerFaction.Keys);
                foreach (string id in ids)
                {
                    if (rewarded >= 2) break;
                    if (state.OfficerFaction[id] != faction.Id) continue;
                    if (faction.RulerOfficerId == id) continue;
                    if (state.LoyaltyOf(id) < 45 &&
                        state.RewardOfficer(faction.Id, id) != null)
                        rewarded++;
                }
            }

            // 등용: 자금이 넉넉하면 가끔 재야 장수 등용 시도
            if (faction.Gold > 1500 + autoReserve && rng.Next(100) < 30)
            {
                List<Officer> free = state.FreeOfficers();
                if (free.Count > 0)
                {
                    int pick = rng.Next(Math.Min(30, free.Count));
                    state.TryRecruit(faction.Id, free[pick].id, rng);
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
            int maxAttacks = Math.Max(1, state.CitiesOf(faction.Id).Count / 20);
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
            float bestRatio = 1.2f + (nationalTrust - 60) * 0.004f;
            foreach (CityState from in state.CitiesOf(faction.Id))
            {
                if (from.Troops < 2500) continue;
                Officer atkOfficer = state.BestOfficerIn(from.Id, faction.Id, true);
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
                            ? (nationalTrust < 40 ? 1.05f : 1.3f) : 1f;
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
                        relationPenalty *= 1f + caution * otherWars;
                    }
                    Officer defOfficer =
                        state.BestOfficerIn(to.Id, to.OwnerFactionId);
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
                    // 중립 도시를 약간 선호
                    if (to.OwnerFactionId == "Neutral") ratio *= 1.1f;
                    // 현재 전쟁 상대에게 집중 (하나의 전쟁만)
                    if (currentWar) ratio *= 1.1f;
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
                state.OrderMove(faction.Id, bestFrom, bestTo,
                    from.Troops * 2 / 3, rng);
                return true;
            }
            return false;
        }
    }
}
