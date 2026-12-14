using System;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 월 단위 턴 진행.
    /// 순서: AI 세력 행동 → 전 세력 수입/병력 회복 → 날짜 진행.
    /// 플레이어 행동(이동/공격)은 턴 종료 전에 지도 화면에서 직접 합니다.
    /// </summary>
    public static class TurnEngine
    {
        public static void EndTurn(GameState state, Random rng)
        {
            if (rng == null) rng = new Random();
            if (state.GameOver) return;

            foreach (FactionState faction in state.Factions.Values)
            {
                if (faction.IsPlayer || faction.Id == "Neutral") continue;
                FactionAi.TakeTurn(state, faction, rng);
            }

            ApplyMonthlyEconomy(state);

            state.Month++;
            if (state.Month > 12)
            {
                state.Month = 1;
                state.Year++;
            }
            state.TurnCount++;
            state.UpdateFactionAlive();
            state.AddLog("턴 종료, " + state.Year + "년 " + state.Month + "월 시작");
            state.CheckGameEnd();
        }

        /// <summary>도시 수입을 세력 자금으로, 병력을 상한까지 점진 회복.</summary>
        public static void ApplyMonthlyEconomy(GameState state)
        {
            foreach (CityState cs in state.Cities.Values)
            {
                FactionState owner;
                if (state.Factions.TryGetValue(cs.OwnerFactionId, out owner))
                    owner.Gold += cs.MonthlyIncome;

                int cap = cs.TroopCap;
                if (cs.Troops < cap)
                {
                    int recover = Math.Max(100, cap / 20); // 월 5% 회복
                    cs.Troops = Math.Min(cap, cs.Troops + recover);
                }
                else if (cs.Troops > cap)
                {
                    cs.Troops = Math.Max(cap, cs.Troops - cs.Troops / 20);
                }
            }
        }
    }
}
