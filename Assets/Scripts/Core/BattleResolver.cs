using System;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>화염화살 운용 방식. 기본은 오토(알아서 판단),
    /// 수동이면 플레이어가 원하는 타이밍에만 쏩니다.</summary>
    public enum FireArrowMode
    {
        Auto,   // 발화 확률이 기준 이상일 때 일정 간격으로 자동 시도
        Manual, // 타이밍 콜백이 true를 돌려줄 때만 시도
    }

    /// <summary>
    /// 수동 전투 화면에서 화염화살 타이밍 입력을 연결할 인터페이스.
    /// 매 공성 라운드 호출되며, true면 그 라운드에 화염화살을 쏩니다.
    /// (전투 화면 프로토타입 단계에서 버튼 입력으로 연결 예정)
    /// </summary>
    public delegate bool FireArrowTiming(int round, float burnChance,
        int staminaCost, int staminaRemaining);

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
        public bool WallShelterUsed; // 성벽 아래 사각지대 보호 적용 여부
        public int GuardCavalryProtected; // 사각지대에서 보호된 근위 기마병 수
        public int CavalryWaiting;   // 후방 대기한 근위 외 기마병 수
        public bool WallBreached;    // 투석거로 성벽이 허물어져 돌입했는지
        public int BreachRound;      // 성벽 붕괴 라운드 (0이면 없음)
        public bool RamBurned;       // 화염화살로 충차가 불탔는지
        public int RamBurnRound;     // 충차 발화 라운드 (0이면 없음)
        public int CatapultCrewLosses; // 성벽 사격으로 잃은 투석거 운용 병력
        public int RamFireAttempts;    // 화염화살 시도 횟수
        public int RamFireStaminaSpent; // 화염화살에 쓴 수비 장수 기력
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
        /// 단 성문 파괴 전·사다리 설치 전에는 공격 장수가 성벽 아래
        /// 사각지대에 들어가 장수 피해가 거의 없고(8%), 근위 기마병도
        /// 함께 보호됩니다. 사다리로 오르거나 성문이 깨져 성안으로
        /// 들어가면 장수도 정상적으로 피해를 받습니다.
        /// gateHp가 0이면 야전(성문 없음)입니다.
        /// </summary>
        public static BattleResult ResolveSiege(GameState state,
            Officer attacker, int attackerTroops, float[] atkComp,
            float atkTraining, Officer defender, int defenderTroops,
            float[] defComp, float defTraining, float gateHp,
            int cityImportance, int cityDevelopment, Random rng,
            FireArrowMode fireArrowMode = FireArrowMode.Auto,
            FireArrowTiming fireArrowTiming = null)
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
            // 근위 기마병: 기마병+중장기마병 비율 중 최대 10%까지
            // 장수 주변에서 사각지대 보호를 받습니다.
            float atkCavalry = 0f;
            if (atkComp != null)
            {
                if (atkComp.Length > 3) atkCavalry += atkComp[3];
                if (atkComp.Length > 4) atkCavalry += atkComp[4];
            }
            float guardRatio = Math.Min(
                EconomyUnits.GuardCavalryMaxRatio, atkCavalry);
            float atkCatapult = atkComp != null && atkComp.Length > 5
                ? atkComp[5] : 0f;
            float atkRam = atkComp != null && atkComp.Length > 6
                ? atkComp[6] : 0f;
            // 성벽 내구도는 성문과 별도. 투석거만 허물 수 있고,
            // 허물어지면 그 구간으로 돌입합니다(성문 파괴와 같은 효과).
            float wall = gateHp > 0f
                ? gateHp * EconomyUnits.WallHpScale : 0f;
            float catapultCrewLosses = 0f;
            // 화염화살 기력 풀: 수비 장수 현재 기력에서 시도마다 차감
            int fireStaminaPool = defender != null
                ? EconomyUnits.StaminaOf(state, defender.id) : 100;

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
                if (gate > 0f && wall > 0f)
                {
                    if (r.LadderRound == 0)
                    {
                        ladderProgress += 3.5f + atkInfantry * 9f;
                        if (ladderProgress >= EconomyUnits.LadderThreshold)
                            r.LadderRound = rounds;
                    }
                    bool ladder = r.LadderRound > 0;
                    // 사각지대: 사다리 설치 전에는 장수와 근위 기마병이
                    // 성벽 아래 빈공간에 쏙 들어가 보호받습니다.
                    bool shelter = !ladder;
                    if (shelter) r.WallShelterUsed = true;
                    // 성문 앞 밀집 1.15배, 사다리 오르는 구간 1.6배 노출
                    float exposure = ladder ? 1.6f : 1.15f;
                    // 화염화살: 지력 높은 수비 장수가 충차에 불을 붙임.
                    // 시도마다 지력 비례 기력을 쓰고, 기력이 부족하면
                    // 쏠 수 없습니다. 오토는 발화 확률이 기준 이상일 때만
                    // 일정 간격으로 쏘고, 수동은 타이밍 입력이 있을 때만.
                    if (atkRam > 0f && !r.RamBurned && defender != null &&
                        defender.stats != null)
                    {
                        int intel = defender.stats.intelligence;
                        float fireChance = Math.Min(0.25f, Math.Max(0,
                            intel - EconomyUnits.RamFireIntelThreshold) *
                            EconomyUnits.RamFireChancePerIntel);
                        int fireCost = Math.Max(1, (int)Math.Ceiling(
                            intel * EconomyUnits.RamFireStaminaPerIntel));
                        int staminaNow = fireStaminaPool;
                        bool wantFire;
                        if (fireArrowMode == FireArrowMode.Manual)
                        {
                            wantFire = fireArrowTiming != null &&
                                fireArrowTiming(rounds, fireChance,
                                    fireCost, staminaNow);
                        }
                        else
                        {
                            wantFire = fireChance >=
                                EconomyUnits.RamFireAutoMinChance &&
                                rounds % EconomyUnits
                                    .RamFireAutoIntervalRounds == 0;
                        }
                        if (wantFire && staminaNow > fireCost)
                        {
                            fireStaminaPool -= fireCost;
                            EconomyUnits.SpendStamina(state, defender,
                                fireCost, rng);
                            r.RamFireAttempts++;
                            r.RamFireStaminaSpent += fireCost;
                            if (rng.NextDouble() < fireChance)
                            {
                                r.RamBurned = true;
                                r.RamBurnRound = rounds;
                            }
                        }
                    }
                    // 성문은 충차 중심(투석거는 성문을 치지 않음),
                    // 근위 외 기마병은 후방 대기라 기여 없음.
                    // 충차가 불타면 그 몫만큼 성문 파괴 속도가 떨어짐.
                    float gateDps = EconomyUnits.CompDpsSiegeEngaged(
                        atkComp, 2)
                        - atkCatapult * EconomyUnits.UnitGateDps[5]
                        - (r.RamBurned
                            ? atkRam * EconomyUnits.UnitGateDps[6] : 0f);
                    gate -= aTroops / 1000f * Math.Max(0f, gateDps) *
                            atkFac * jitter;
                    // 투석거는 성벽만 허뭅니다.
                    wall -= aTroops / 1000f * atkCatapult *
                            EconomyUnits.CatapultWallDps * atkFac * jitter;
                    if (wall <= 0f && r.BreachRound == 0)
                        r.BreachRound = rounds;
                    // 성벽 위 화살/연노/돌이 공격 장수를 깎음
                    // (사각지대에서는 거의 닿지 않음)
                    atkHp -= dTroops / 1000f * wallGeneralDps *
                             (ladder ? 1.3f
                                     : EconomyUnits.WallShelterGeneralFactor) *
                             defFac * duelMoraleFactor * jitter *
                             FormationTaken(attacker);
                    float wallLoss = dTroops / 1000f * wallTroopDps *
                                     exposure * defFac *
                                     duelMoraleFactor * jitter;
                    // 기마병 전체가 성벽 사격 희생에서 제외됩니다:
                    // 근위는 사각지대 보호, 나머지는 후방 대기(피해 없음).
                    // 투석거 운용 병력은 사정거리 때문에 성벽 근처까지
                    // 들어와 있어 노출이 더 큽니다.
                    float wallLossBase = wallLoss;
                    wallLoss = wallLossBase * ((1f - atkCavalry) +
                        atkCatapult *
                        (EconomyUnits.CatapultCrewExposure - 1f));
                    catapultCrewLosses += wallLossBase * atkCatapult *
                        EconomyUnits.CatapultCrewExposure;
                    wallLosses += wallLoss;
                    aTroops -= (dTroops / 1000f *
                               EconomyUnits.CompDps(defComp, 1) * matchD *
                               0.9f * defFac * duelMoraleFactor * jitter) *
                               (1f - atkCavalry) + wallLoss;
                    dTroops -= aTroops / 1000f * atkRangedTroopDps * 0.5f *
                               atkFac * jitter;
                    if (ladder)
                    {
                        // 사다리로 성벽 위에 올라 수비 장수/병력 직접 공격
                        float ladderFactor = (0.18f + atkInfantry * 0.35f) *
                                             EconomyUnits.LadderStrength;
                        // 사다리를 오르는 것도 기마병은 못 합니다(대기 유지)
                        defHp -= aTroops / 1000f *
                                 EconomyUnits.CompDpsSiegeEngaged(atkComp, 0) *
                                 matchA * ladderFactor * atkFac * jitter *
                                 FormationDealt(attacker) *
                                 FormationTaken(defender);
                        dTroops -= aTroops / 1000f *
                                   EconomyUnits.CompDpsSiegeEngaged(atkComp, 1) *
                                   matchA * ladderFactor * 1.2f * atkFac *
                                   jitter;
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
            r.GuardCavalryProtected = r.WallShelterUsed
                ? (int)(attackerTroops * guardRatio) : 0;
            r.CavalryWaiting = gateHp > 0f
                ? (int)(attackerTroops *
                        Math.Max(0f, atkCavalry - guardRatio)) : 0;
            r.WallBreached = gateHp > 0f && wall <= 0f;
            r.CatapultCrewLosses = (int)Math.Min(attackerTroops,
                catapultCrewLosses);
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
