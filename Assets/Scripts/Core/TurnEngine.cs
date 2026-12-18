using System;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 월 단위 턴 진행.
    /// 순서: AI 세력 행동 → 전 세력 수입/병력 회복 → 날짜 진행.
    /// 플레이어와 AI의 공격은 다음 달 첫날 출발하며 도착일 순서로 처리합니다.
    /// </summary>
    public static class TurnEngine
    {
        public static void EndTurn(GameState state, Random rng)
        {
            if(state==null || state.GameOver)return;
            if(rng==null)rng=new Random();
            BeginMonth(state,rng);
            while(state.OnRoad && state.Day<30 && !state.GameOver){
                state.TravelDay(rng);
                while(state.Arrived!=null)state.Arrive(state.Arrived,rng);
            }
            state.Day=Math.Max(1,state.Day);
        }

        public static void BeginMonth(GameState state, Random rng)
        {
            if (rng == null) rng = new Random();
            if (state == null || state.GameOver) return;

            // Resolve the player's unplayed assignment before AI movement or stamina recovery.
            string mission=state.AutoAssignment(rng);
            if(mission!=null && !state.Alerts.Contains(mission))state.Alerts.Add(mission);
            OfficerLife.RemoteReading(state,rng);
            foreach (FactionState faction in
                     new System.Collections.Generic.List<FactionState>(
                         state.Factions.Values))
            {
                if (faction.IsPlayer || faction.Id == "Neutral") continue;
                FactionAi.TakeTurn(state, faction, rng);
            }

            // AI 장수 약탈 행위(소국일수록 자주): 신뢰도를 깎고
            // 금·쌀·사병과 때로 배우자를 얻는 보상작용입니다.
            TaxCaravanSystem.ProcessMonthlyRaids(state, rng);
            SpyDispatch.EndMonth(state, rng);
            state.MonthlyOfficerDuties(rng);
            ApplyMonthlyEconomy(state);
            state.ProcessMonthlyLoyalty(rng);
            state.ProcessMonthlyTrust();
            // 유지보수 구독/도적/재해/기력/병종 유지비 월말 정산
            var applicants=OfficerLife.ShiftApplicants(state);
            EconomyUnits.ProcessMonthly(state, rng);
            // 외교 상황: 호의 감쇠, AI 군사/모사 등록, 다면전 압박
            DiplomacyAdvisor.ProcessMonthly(state, rng);
            state.ProcessAiTitles(rng);
            // 혼인관계 자식 이벤트 (화면 밖 처리, 후계 후보)
            MarriageSystem.ProcessMonthly(state, rng);
            // 감옥: 원한 하락·형기 만료·탈옥·AI 등용/해방
            state.ProcessMonthlyPrisoners(rng);

            state.Month++;
            if (state.Month > 12)
            {
                state.Month = 1;
                state.Year++;
                state.ProcessDeaths(rng); // 연초 사망/후계 처리
            }

            CityAccounts.SyncAll(state);
            state.DistrictReports.RemoveAll(r => r.Expires <= state.TurnCount);
            state.Day=0;
            state.TurnCount++;
            state.Council.Prune(state.TurnCount);
            SpyDispatch.Resolve(state,state.TurnCount*SpyDispatch.MonthDays+1,rng);
            state.LaunchMarches();
            SpyDispatch.Schedule(state,rng,true);
            EventEngine.Check(state, rng); // 새 연월의 역사 이벤트
            state.UpdateFactionAlive();
            OfficerLife.WorkShifts(state,applicants);
            OfficerLife.RotateMarkets(state);
            state.AddLog(L.F("log_turn_end",
                L.YearMonthText(state.Year, state.Month)));
            state.CheckGameEnd();
        }

        /// <summary>도시 수입에서 병력 유지비를 빼 자금에 반영하고, 병력을 상한까지 점진 회복.</summary>
        public static void ApplyMonthlyEconomy(GameState state)
        {
            if (state == null) return;
            CityAccounts.SyncAll(state);
            foreach (CityState cs in state.Cities.Values)
            {
                if (cs == null || cs.Def == null) continue;
                FactionState owner;
                // 빈도시 민병대는 방어 전용이라 세력 수입/유지비가 없음
                if (cs.OwnerFactionId != "Neutral" &&
                    !string.IsNullOrEmpty(cs.OwnerFactionId) &&
                    state.Factions.TryGetValue(cs.OwnerFactionId, out owner))
                {
                    CityAccounts.Collect(state,cs);
                }

            }
            // Feed the same garrison that paid upkeep, before replenishing troops.
            foreach(var cs in state.Cities.Values)
                if(cs?.Def!=null && cs.OwnerFactionId!="Neutral")
                    CityAccounts.TradeGrain(state,cs);
            foreach(var cs in state.Cities.Values)
            {
                if(cs?.Def==null)continue;
                if(cs.OwnerFactionId!="Neutral" && cs.GrainShortage>0){
                    CityAccounts.RelieveShortage(state,cs);
                    if(cs.GrainShortage>0)continue;
                }
                // 민심은 국가 신뢰도에 따라 정해지는 목표치를 향해
                // 월 1씩 수렴합니다. 신뢰 높은 군주 아래서는
                // 민심이 안정되고, 낮으면 상인·백성이 불안해합니다.
                int moraleTarget = 60 +
                    (state.NationalTrustOf(cs.OwnerFactionId) - 60) / 5;
                if (cs.Morale < moraleTarget) cs.Morale++;
                else if (cs.Morale > moraleTarget) cs.Morale--;

                int cap = cs.OwnerFactionId == "Neutral"
                    ? GameState.MilitiaCap(cs) : cs.TroopCap;
                if (cs.Troops < cap)
                {
                    int recover = cs.OwnerFactionId == "Neutral"
                        ? Math.Max(40, cap / 40)
                        : Math.Max(100, cap / 30); // 월 약 3.3% 회복
                    if (cs.Morale < 30) recover /= 2; // 민심 낮으면 회복 둔화
                    cs.Troops = Math.Min(cap, cs.Troops + recover);
                }
                else if (cs.Troops > cap)
                {
                    cs.Troops = Math.Max(cap, cs.Troops - cs.Troops / 20);
                }
            }
            CityAccounts.SyncAll(state);
        }
    }
}
