using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 최소 AI: 매 턴 각 AI 세력이
    /// 1) 자금으로 개발도가 낮은 도시를 개발하고,
    /// 2) 병력이 충분한 국경 도시에서 인접한 가장 약한 적/중립 도시를 공격합니다.
    /// 세력당 턴에 최대 1회 공격으로 제한해 급격한 팽창을 막습니다.
    /// </summary>
    public static class FactionAi
    {
        public const int DevelopCost = 300;

        public static void TakeTurn(GameState state, FactionState faction, Random rng)
        {
            if (!faction.Alive || faction.Id == "Neutral") return;
            List<CityState> mine = state.CitiesOf(faction.Id);
            if (mine.Count == 0) return;

            // 내정: 자금이 남으면 개발도 낮은 도시부터 개발
            mine.Sort((a, b) => a.Development.CompareTo(b.Development));
            foreach (CityState cs in mine)
            {
                if (faction.Gold < DevelopCost + 500) break;
                if (cs.Development >= 90) continue;
                faction.Gold -= DevelopCost;
                cs.Development = Math.Min(100, cs.Development + 5);
            }

            // 등용: 자금이 넉넉하면 가끔 재야 장수 등용 시도
            if (faction.Gold > 1500 && rng.Next(100) < 30)
            {
                List<Officer> free = state.FreeOfficers();
                if (free.Count > 0)
                {
                    int pick = rng.Next(Math.Min(30, free.Count));
                    state.TryRecruit(faction.Id, free[pick].id, rng);
                }
            }

            // 외교: 우호도가 높은 세력과 가끔 동맹 시도, 적대 세력과는 관계 악화 방지용 선물
            if (rng.Next(100) < 15)
            {
                foreach (FactionState other in state.Factions.Values)
                {
                    if (other.Id == faction.Id || other.Id == "Neutral" || !other.Alive)
                        continue;
                    if (state.GetRelation(faction.Id, other.Id) >= 50 &&
                        !state.AreAllied(faction.Id, other.Id))
                    {
                        state.ProposeAlliance(faction.Id, other.Id, rng);
                        break;
                    }
                }
            }

            // 확장: 가장 유리한 공격 한 번 (동맹 세력은 공격하지 않음)
            string bestFrom = null, bestTo = null;
            float bestRatio = 1.35f; // 이 비율 이상 유리할 때만 공격
            foreach (CityState from in state.CitiesOf(faction.Id))
            {
                if (from.Troops < 2500) continue;
                Officer atkOfficer = state.BestOfficerIn(from.Id, faction.Id);
                if (atkOfficer == null) continue;
                int send = from.Troops * 2 / 3;
                float atkPower = BattleResolver.EffectivePower(atkOfficer, send, false);

                City def = from.Def;
                if (def.connections == null) continue;
                foreach (CityConnection conn in def.connections)
                {
                    CityState to;
                    if (!state.Cities.TryGetValue(conn.to, out to)) continue;
                    if (to.OwnerFactionId == faction.Id) continue;
                    if (state.AreAllied(faction.Id, to.OwnerFactionId)) continue;
                    // 우호 세력 공격은 꺼림 (필요 전력 비율 상승)
                    float relationPenalty =
                        state.GetRelation(faction.Id, to.OwnerFactionId) >= 40 ? 1.3f : 1f;
                    Officer defOfficer =
                        state.BestOfficerIn(to.Id, to.OwnerFactionId);
                    float defPower =
                        BattleResolver.EffectivePower(defOfficer, to.Troops, true);
                    float ratio = atkPower / Math.Max(1f, defPower);
                    // 중립 도시를 약간 선호
                    if (to.OwnerFactionId == "Neutral") ratio *= 1.1f;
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
            }
        }
    }
}
