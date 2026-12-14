using System;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    public struct BattleResult
    {
        public bool AttackerWon;
        public int AttackerRemaining;
        public int DefenderRemaining;
        public int AttackerLosses;
        public int DefenderLosses;
        public bool GateBroken;      // 공성전 성문 파괴 여부
        public int Rounds;           // 전투 라운드 수
        public float AttackerHpRatio; // 공격 장수 체력 잔존 비율
        public float DefenderHpRatio;
        public string DuelLog;       // 결투 요청/거절 기록 (없으면 null)
        public bool LadderInstalled; // 공성 중 사다리 설치 여부
        public int LadderRound;      // 사다리 설치 라운드 (0이면 없음)
        public int WallLosses;       // 성벽 사격(화살/연노/돌)으로 잃은 공격 병력
    }

    /// <summary>
    /// 전투 판정. Unity에 의존하지 않는 순수 계산이라 테스트하기 쉽습니다.
    ///
    /// 전력 = 병력 × 장수 보정
    ///   장수 보정 = 0.6 + (통솔×2 + 무력 + 지력/2) / 250  (장수 없으면 0.6)
    /// 수비측은 성벽 보정 ×1.25.
    /// 양쪽 전력에 0.85~1.15 난수를 곱해 비교하고,
    /// 패배측은 전멸(도시 상실/귀환 병력만 잔존), 승리측은 전력비에 따라 손실.
    /// </summary>
    public static class BattleResolver
    {
        public const float DefenderBonus = 1.25f;

        public static float OfficerFactor(Officer o)
        {
            if (o == null || o.stats == null) return 0.6f;
            return 0.6f + GameState.BattlePower(o) / 250f;
        }

        public static float EffectivePower(Officer officer, int troops, bool defender)
        {
            return EffectivePower(officer, troops, defender, 1f);
        }

        /// <summary>skillMultiplier는 장수 특기의 공격/수비 전력 보정입니다.</summary>
        public static float EffectivePower(Officer officer, int troops,
            bool defender, float skillMultiplier)
        {
            float p = troops * OfficerFactor(officer) * skillMultiplier;
            return defender ? p * DefenderBonus : p;
        }

        public static BattleResult Resolve(Officer attacker, int attackerTroops,
            Officer defender, int defenderTroops, Random rng)
        {
            return Resolve(attacker, attackerTroops, defender, defenderTroops,
                rng, 1f, 1f, 0, 0);
        }

        /// <summary>
        /// 특기 보정을 받는 전투 판정. atk/defSkillMultiplier는 전력 배율,
        /// atk/defLossReductionPct는 승리·패배 시 손실 감소율(%)입니다.
        /// </summary>
        public static BattleResult Resolve(Officer attacker, int attackerTroops,
            Officer defender, int defenderTroops, Random rng,
            float atkSkillMultiplier, float defSkillMultiplier,
            int atkLossReductionPct, int defLossReductionPct)
        {
            if (rng == null) rng = new Random();
            float atk = EffectivePower(attacker, attackerTroops, false,
                            atkSkillMultiplier) *
                        (0.85f + (float)rng.NextDouble() * 0.3f);
            float def = EffectivePower(defender, defenderTroops, true,
                            defSkillMultiplier) *
                        (0.85f + (float)rng.NextDouble() * 0.3f);

            BattleResult r = new BattleResult();
            if (atk > def)
            {
                r.AttackerWon = true;
                float lossRate = Math.Min(0.7f, def / Math.Max(1f, atk) * 0.6f) *
                                 (1f - Math.Max(0, Math.Min(90, atkLossReductionPct)) / 100f);
                r.AttackerLosses = (int)(attackerTroops * lossRate);
                r.AttackerRemaining = Math.Max(1, attackerTroops - r.AttackerLosses);
                r.DefenderLosses = defenderTroops;
                r.DefenderRemaining = 0;
            }
            else
            {
                r.AttackerWon = false;
                float lossRate = Math.Min(0.8f, atk / Math.Max(1f, def) * 0.7f) *
                                 (1f - Math.Max(0, Math.Min(90, atkLossReductionPct)) / 100f);
                r.AttackerLosses = (int)(attackerTroops * lossRate);
                r.AttackerRemaining = Math.Max(0, attackerTroops - r.AttackerLosses);
                r.DefenderLosses = (int)(defenderTroops *
                    Math.Min(0.6f, atk / Math.Max(1f, def) * 0.5f) *
                    (1f - Math.Max(0, Math.Min(90, defLossReductionPct)) / 100f));
                r.DefenderRemaining = Math.Max(1, defenderTroops - r.DefenderLosses);
            }
            return r;
        }

        /// <summary>장수 체력: 600 + 통솔×4 + 무력×3 (병/능력치 하락 반영).</summary>
        public static float GeneralHp(GameState state, Officer o)
        {
            if (o == null || o.stats == null) return 700f;
            float hp = 600f + o.stats.leadership * 4 + o.stats.might * 3;
            if (state != null)
            {
                hp -= EconomyUnits.StatPenaltyOf(state, o.id) * 5;
                if (EconomyUnits.IllnessOf(state, o.id) >= 2) hp *= 0.8f;
            }
            return Math.Max(100f, hp);
        }

        // 지력 진형: 지력이 높을수록 장수 피해 감소 + 적 체력 소모 가속.
        // 자동전투에서 지력 우세가 드러나는 와룡전식 규칙입니다.
        private static float FormationTaken(Officer o)
        {
            int intel = o != null && o.stats != null ? o.stats.intelligence : 50;
            return Math.Max(0.8f, Math.Min(1.2f, 1f - (intel - 50) / 250f));
        }

        private static float FormationDealt(Officer o)
        {
            int intel = o != null && o.stats != null ? o.stats.intelligence : 50;
            return Math.Max(0.8f, Math.Min(1.2f, 1f + (intel - 50) / 250f));
        }

        /// <summary>
        /// 와룡전 모티브 전투: 공성전은 성문 내구도를 깨야 수비 장수를
        /// 공격할 수 있고, 적 장수 체력이 0이 되면 패배해 퇴각합니다.
        /// 병종 구성 상성, 훈련치, 지력 진형, 결투 요청/거절(사기)을 반영합니다.
        /// 성벽에 붙은 라운드가 누적되면 사다리가 생겨 성문 파괴 전에도
        /// 수비 장수/병력을 직접 공격할 수 있고, 수비측은 성벽 위에서
        /// 화살/연노/돌로 공격측을 깎습니다 (사다리 구간 희생이 큼).
        /// gateHp가 0이면 야전(성문 없음)입니다.
        /// </summary>
        public static BattleResult ResolveSiege(GameState state,
            Officer attacker, int attackerTroops, float[] atkComp,
            float atkTraining, Officer defender, int defenderTroops,
            float[] defComp, float defTraining, float gateHp,
            int cityImportance, int cityDevelopment, Random rng)
        {
            if (rng == null) rng = new Random();
            BattleResult r = new BattleResult();
            float atkHp = GeneralHp(state, attacker);
            float defHp = GeneralHp(state, defender);
            float atkHp0 = atkHp, defHp0 = defHp;
            float gate = gateHp;
            float aTroops = attackerTroops, dTroops = defenderTroops;
            float a0 = Math.Max(1f, aTroops), d0 = Math.Max(1f, dTroops);
            float atkFac = OfficerFactor(attacker) *
                           EconomyUnits.TrainingFactor(atkTraining);
            float defFac = OfficerFactor(defender) *
                           EconomyUnits.TrainingFactor(defTraining);
            if (state != null)
            {
                atkFac *= state.SkillPowerMultiplier(attacker, false);
                defFac *= state.SkillPowerMultiplier(defender, true);
                if (attacker != null)
                {
                    atkFac *= 1f - EconomyUnits.StatPenaltyOf(
                        state, attacker.id) / 200f;
                    if (EconomyUnits.IllnessOf(state, attacker.id) >= 2)
                        atkFac *= 0.85f;
                }
                if (defender != null)
                {
                    defFac *= 1f - EconomyUnits.StatPenaltyOf(
                        state, defender.id) / 200f;
                    if (EconomyUnits.IllnessOf(state, defender.id) >= 2)
                        defFac *= 0.85f;
                }
            }
            float matchA = EconomyUnits.CompMatchup(atkComp, defComp);
            float matchD = EconomyUnits.CompMatchup(defComp, atkComp);
            // 원거리 병종(궁병/연노병/투석거)만 성문 너머로 쏠 수 있음
            float defRangedDps = RangedDps(defComp, true);
            float atkRangedTroopDps = RangedDps(atkComp, false);
            // 성벽 사격: 궁병/연노병 비율 + 돌 던지기(병종 무관 기본 방어).
            // 도시 중요도/개발도가 높을수록 성벽 방어가 강합니다.
            float wallFactor = 0.75f + cityImportance * 0.08f +
                               cityDevelopment / 400f;
            float wallTroopDps = (WallArcherDps(defComp) + 3f) *
                                 wallFactor * EconomyUnits.WallFireScale;
            float wallGeneralDps = (defRangedDps * 0.7f + 1.2f) *
                                   wallFactor * EconomyUnits.WallFireScale;
            // 사다리: 보병 비율이 높을수록 빨리 설치됩니다.
            float atkInfantry = atkComp != null && atkComp.Length > 0
                ? atkComp[0] : 0.75f;
            float ladderProgress = 0f;
            float wallLosses = 0f;

            // 결투 요청: 무력 높은 장수끼리 붙고, 지력 높은 장수는 거절
            // (거절하면 사기 하락으로 수비 전력 -5%).
            float duelMoraleFactor = 1f;
            if (attacker != null && defender != null &&
                attacker.stats != null && defender.stats != null &&
                attacker.stats.might >= 70 && defender.stats.might >= 60 &&
                rng.NextDouble() < 0.5)
            {
                if (defender.stats.intelligence >= 85)
                {
                    duelMoraleFactor = 0.95f;
                    r.DuelLog = L.F("log_duel_refused", L.Name(attacker),
                        L.Name(defender));
                }
                else
                {
                    int diff = attacker.stats.might - defender.stats.might;
                    float dmg = 60f + Math.Abs(diff) * 4f;
                    if (diff >= 0) defHp -= dmg; else atkHp -= dmg;
                    r.DuelLog = L.F("log_duel", L.Name(attacker),
                        L.Name(defender),
                        L.Name(diff >= 0 ? attacker : defender));
                }
            }

            bool? won = null;
            int rounds = 0;
            for (rounds = 1; rounds <= 45; rounds++)
            {
                float jitter = 0.9f + (float)rng.NextDouble() * 0.2f;
                if (gate > 0f)
                {
                    if (r.LadderRound == 0)
                    {
                        ladderProgress += 3.5f + atkInfantry * 9f;
                        if (ladderProgress >= EconomyUnits.LadderThreshold)
                            r.LadderRound = rounds;
                    }
                    bool ladder = r.LadderRound > 0;
                    // 성문 앞 밀집 1.15배, 사다리 오르는 구간 1.6배 노출
                    float exposure = ladder ? 1.6f : 1.15f;
                    gate -= aTroops / 1000f *
                            EconomyUnits.CompDps(atkComp, 2) * atkFac * jitter;
                    // 성벽 위 화살/연노/돌이 공격 장수를 깎음
                    atkHp -= dTroops / 1000f * wallGeneralDps *
                             (ladder ? 1.3f : 1f) *
                             defFac * duelMoraleFactor * jitter *
                             FormationTaken(attacker);
                    float wallLoss = dTroops / 1000f * wallTroopDps *
                                     exposure * defFac *
                                     duelMoraleFactor * jitter;
                    wallLosses += wallLoss;
                    aTroops -= dTroops / 1000f *
                               EconomyUnits.CompDps(defComp, 1) * matchD *
                               0.9f * defFac * duelMoraleFactor * jitter +
                               wallLoss;
                    dTroops -= aTroops / 1000f * atkRangedTroopDps * 0.5f *
                               atkFac * jitter;
                    if (ladder)
                    {
                        // 사다리로 성벽 위에 올라 수비 장수/병력 직접 공격
                        float ladderFactor = (0.18f + atkInfantry * 0.35f) *
                                             EconomyUnits.LadderStrength;
                        defHp -= aTroops / 1000f *
                                 EconomyUnits.CompDps(atkComp, 0) * matchA *
                                 ladderFactor * atkFac * jitter *
                                 FormationDealt(attacker) *
                                 FormationTaken(defender);
                        dTroops -= aTroops / 1000f *
                                   EconomyUnits.CompDps(atkComp, 1) * matchA *
                                   ladderFactor * 1.2f * atkFac * jitter;
                    }
                }
                else
                {
                    defHp -= aTroops / 1000f *
                             EconomyUnits.CompDps(atkComp, 0) * matchA *
                             atkFac * jitter * FormationDealt(attacker) *
                             FormationTaken(defender);
                    atkHp -= dTroops / 1000f *
                             EconomyUnits.CompDps(defComp, 0) * matchD *
                             defFac * duelMoraleFactor * 1.15f * jitter *
                             FormationDealt(defender) *
                             FormationTaken(attacker);
                    aTroops -= dTroops / 1000f *
                               EconomyUnits.CompDps(defComp, 1) * matchD *
                               1.7f * defFac * duelMoraleFactor * jitter;
                    dTroops -= aTroops / 1000f *
                               EconomyUnits.CompDps(atkComp, 1) * matchA *
                               1.7f * atkFac * jitter;
                }
                if (defHp <= 0f || dTroops <= d0 * 0.1f) { won = true; break; }
                if (atkHp <= 0f || aTroops <= a0 * 0.15f) { won = false; break; }
            }
            if (won == null) won = false; // 45라운드 내 못 깨면 공격측 퇴각
            r.AttackerWon = won.Value;
            r.Rounds = Math.Min(rounds, 45);
            r.GateBroken = gateHp > 0f && gate <= 0f;
            r.LadderInstalled = r.LadderRound > 0;
            r.WallLosses = (int)Math.Min(attackerTroops, wallLosses);
            r.AttackerHpRatio = Math.Max(0f, atkHp / atkHp0);
            r.DefenderHpRatio = Math.Max(0f, defHp / defHp0);
            int atkLossRed = state != null
                ? state.SkillLossReduction(attacker) : 0;
            int atkRemaining = (int)(Math.Max(0f, aTroops) +
                (a0 - Math.Max(0f, aTroops)) * atkLossRed / 100f);
            if (r.AttackerWon)
            {
                r.AttackerRemaining = Math.Max(1, atkRemaining);
                r.DefenderRemaining = 0;
            }
            else
            {
                r.AttackerRemaining = Math.Max(0, atkRemaining);
                r.DefenderRemaining = Math.Max(1, (int)dTroops);
            }
            r.AttackerLosses = attackerTroops - r.AttackerRemaining;
            r.DefenderLosses = defenderTroops - r.DefenderRemaining;
            return r;
        }

        /// <summary>성벽 위 궁병/연노병 병력 DPS (돌 던지기는 별도 기본값).</summary>
        private static float WallArcherDps(float[] comp)
        {
            if (comp == null) comp = EconomyUnits.PresetRatios("infantry");
            float total = 0f;
            for (int i = 1; i <= 2; i++)
                if (i < comp.Length)
                    total += comp[i] * EconomyUnits.UnitTroopDps[i];
            return total;
        }

        private static float RangedDps(float[] comp, bool general)
        {
            if (comp == null) comp = EconomyUnits.PresetRatios("infantry");
            int[] ranged = { 1, 2, 5 }; // 궁병/연노병/투석거
            float total = 0f;
            foreach (int i in ranged)
                if (i < comp.Length)
                    total += comp[i] * (general
                        ? EconomyUnits.UnitGeneralDps[i]
                        : EconomyUnits.UnitTroopDps[i]);
            return total;
        }
    }
}
