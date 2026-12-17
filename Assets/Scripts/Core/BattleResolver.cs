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
        public bool TimedOut;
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
        public bool IsNaval;         // 수전 여부
        public int BridgeRound;      // 다리 연결 라운드 (0이면 없음)
        public int NavalArcherLosses; // 궁병 고지 사격으로 잃은 병력 (양측 합)
        public int NavalCavalryWaiting; // 배 위에서 대기한 기마병 수 (양측 합)
        public bool AtkShipBurned;   // 화염화살로 공격측 배가 불탔는지
        public bool DefShipBurned;   // 화염화살로 수비측 배가 불탔는지
        public int ShipBurnRound;    // 처음 배가 불붙은 라운드 (0이면 없음)
        public int NavalFireAttempts; // 수전 화염화살 시도 횟수 (양측 합)
        public int FlagshipExposedRound; // 대장선까지 밀린 라운드 (0이면 없음)
        // 피해 원인 통계 (명중/접촉 기반)
        public int ArrowHits;        // 화살 명중 수 (병사)
        public int ArrowDeaths;      // 화살 명중 사망
        public int ArrowGrazes;      // 화살 스침/부상 생존
        public int MeleeDeaths;      // 육탄전 사망
        public int GeneralArrowHits; // 장수 화살 명중 횟수
        public float GeneralArrowDamage;
        public float GeneralMeleeDamage;
        public float GeneralDuelDamage;
        public int AttackerFormationRounds; // 초기 진형 완성까지 걸린 라운드
        public int DefenderFormationRounds;
        public float AttackerFormationSpeed; // 통솔 기반 진형 완성 속도 배율
        public float DefenderFormationSpeed;
        // 수동 전투(와룡전식 전투 화면) 기록
        public bool ManualBattle;    // 플레이어가 직접 지휘한 전투인지
        public bool DuelFought;      // 일기토가 실제로 벌어졌는지
        public bool DuelPlayerWon;   // 일기토에서 플레이어 장수가 우세했는지
        public bool RetreatBattle;   // 후퇴전까지 갔는지
        public bool RetreatEscaped;  // 후퇴 장수가 퇴각로 끝까지 도달했는지
        public bool GeneralCapturedOrKilled; // 후퇴/일기토에서 장수 체력 0
        public int ManualSoldiersDefeated; // 수동 전투에서 플레이어 장수가 쓰러뜨린 병졸 수 (1:100 연출)
        public int ManualMaxCombo;         // 수동 전투 최대 연속 타격
        public bool ManualCaptureBonus;    // 적 병사 신속 처리로 적 장수 포로 기회 상승
        // 정예 사병: 기본 편성 총원 안에서 일반 병사를 대체한 수와
        // 전투 후 살아남은 사병 수 (체력 2, 정타 두 대에 사망)
        public int AttackerPrivateInFormation;
        public int DefenderPrivateInFormation;
        public int AttackerPrivateRemaining;
        public int DefenderPrivateRemaining;
        public bool PrivateRemainingKnown;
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


        // ---------- 명중/접촉 기반 피해 ----------
        // 추상 라운드 피해가 아니라, 화살은 탄도가 정확히 맞아야 죽고
        // 빗나가거나 스치면 부상/무피해, 육탄전은 접촉해야 피해가 갑니다.
        // 기대값은 기존 DPS와 같게 맞춰 밸런스를 유지합니다.
        // 화살: 명중률 50%, 명중 시 사망 92%(드물게 생존), 스침 10% 전투불능
        // 육탄전: 접촉률 75%, 접촉 시 사망 80%
        // 장수: 화살 명중률 35%(호위/갑옷), 육탄전 접촉률 70%, 명중당 25 피해
        private static int BinomialApprox(float n, float p, Random rng)
        {
            if (n <= 0f || p <= 0f) return 0;
            int count = (int)Math.Floor(n);
            if (rng.NextDouble() < n - count) count++;
            if (count <= 0) return 0;
            if (count < 30)
            {
                int hits = 0;
                for (int i = 0; i < count; i++)
                    if (rng.NextDouble() < p) hits++;
                return hits;
            }
            double mean = count * p;
            double sd = Math.Sqrt(count * p * (1.0 - p));
            // Box-Muller 정규근사
            double u1 = Math.Max(1e-9, rng.NextDouble());
            double u2 = rng.NextDouble();
            double z = Math.Sqrt(-2.0 * Math.Log(u1)) *
                       Math.Cos(2.0 * Math.PI * u2);
            return Math.Max(0, Math.Min(count,
                (int)Math.Round(mean + sd * z)));
        }

        /// <summary>병사 피해: 기대 사망자 수를 명중/접촉 판정으로 변환.</summary>
        public static float TroopHitDamage(BattleResult r, float expected,
            bool arrow, Random rng)
        {
            if (expected <= 0f) return 0f;
            float pHit = arrow ? 0.5f : 0.75f;
            float pLethal = arrow ? 0.92f : 0.8f;
            float grazeIncap = arrow ? 0.1f : 0.2f;
            float perAttempt = pHit * (pLethal + (1f - pLethal) * grazeIncap);
            float attempts = expected / perAttempt;
            int hits = BinomialApprox(attempts, pHit, rng);
            int deaths = BinomialApprox(hits, pLethal, rng);
            int grazes = hits - deaths;
            {
                if (arrow)
                {
                    r.ArrowHits += hits;
                    r.ArrowDeaths += deaths;
                    r.ArrowGrazes += grazes;
                }
                else r.MeleeDeaths += deaths;
            }
            return deaths + grazes * grazeIncap;
        }

        /// <summary>장수 피해: 화살 명중/병사 육탄전 접촉으로만 소모.</summary>
        public static float GeneralHitDamage(BattleResult r, float expected,
            bool arrow, Random rng)
        {
            if (expected <= 0f) return 0f;
            const float damagePerHit = 25f;
            float pHit = arrow ? 0.35f : 0.7f;
            float attempts = expected / (pHit * damagePerHit);
            int hits = BinomialApprox(attempts, pHit, rng);
            float damage = hits * damagePerHit;
            {
                if (arrow)
                {
                    r.GeneralArrowHits += hits;
                    r.GeneralArrowDamage += damage;
                }
                else r.GeneralMeleeDamage += damage;
            }
            return damage;
        }

        private static float ArrowShare(float[] comp)
        {
            if (comp == null || comp.Length < 3) return 0.25f;
            float ranged = comp[1] + comp[2];
            float total = 0f;
            for (int i = 0; i < comp.Length; i++) total += comp[i];
            return total > 0f ? ranged / total : 0.25f;
        }

        /// <summary>혼합 피해(화살+육탄전)를 병종 구성 비율로 나눠 판정.</summary>
        public static float MixedTroopDamage(BattleResult r, float expected,
            float[] attackerComp, Random rng)
        {
            float share = ArrowShare(attackerComp);
            return TroopHitDamage(r, expected * share, true, rng) +
                   TroopHitDamage(r, expected * (1f - share), false, rng);
        }

        public static float MixedGeneralDamage(BattleResult r, float expected,
            float[] attackerComp, Random rng)
        {
            float share = ArrowShare(attackerComp);
            return GeneralHitDamage(r, expected * share, true, rng) +
                   GeneralHitDamage(r, expected * (1f - share), false, rng);
        }

        /// <summary>
        /// 병력 피해(정타 명중 수)를 일반 병사(체력 1)와 정예
        /// 사병(체력 2)에 현재 생존 비율대로 나눠 적용합니다.
        /// 사병은 정타 두 대를 맞아야 죽으므로 같은 명중 수라도
        /// 사망자는 절반만 나옵니다. 실제 사망자 수를 돌려줍니다.
        /// </summary>
        public static float ApplyTroopDamage(ref float regular,
            ref float elite, float hitPoints)
        {
            if (hitPoints <= 0f) return 0f;
            regular = Math.Max(0f, regular);
            elite = Math.Max(0f, elite);
            float total = regular + elite;
            if (total <= 0f) return 0f;
            float regularHits = hitPoints * regular / total;
            float eliteHits = hitPoints * elite / total;
            float regularDeaths = Math.Min(regular, regularHits);
            float eliteDeaths = Math.Min(elite,
                eliteHits / OfficerLife.PrivateTroopHp);
            regular -= regularDeaths;
            elite -= eliteDeaths;
            return regularDeaths + eliteDeaths;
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

        // 통솔 진형: 통솔이 높을수록 초기 진형·보충병 합류·진형 전환·
        // 붕괴 후 재편이 빠르고, 진형을 갖추기 전 취약 구간이 짧고 약합니다.
        // 통솔 50을 기존 기준(속도 1.0, 충원 중 취약 1.6배)으로 둡니다.
        public static int LeadershipOf(Officer o)
        {
            return o != null && o.stats != null
                ? Math.Max(0, Math.Min(100, o.stats.leadership)) : 50;
        }

        public static float FormationSpeedFactor(Officer o)
        {
            return 0.5f + LeadershipOf(o) / 100f; // 20→0.7, 50→1.0, 100→1.5
        }

        public static float FormationTransitionFactor(Officer o)
        {
            // 사다리·다리·돌입처럼 진형을 바꿔야 하는 구간의 진행 속도.
            return 0.85f + LeadershipOf(o) / 333f; // 20→0.91, 50→1.0, 100→1.15
        }

        public static float UnformedVulnerability(Officer o)
        {
            return Math.Max(1.45f, Math.Min(1.75f,
                1.75f - LeadershipOf(o) * 0.003f)); // 20→1.69, 50→1.6, 100→1.45
        }

        public static float InitialFormationReadiness(Officer o,
            bool defender)
        {
            float readiness = 0.72f + LeadershipOf(o) * 0.0028f;
            if (defender) readiness += 0.09f; // 수비측은 미리 자리 잡음
            return Math.Min(1f, readiness);
        }

        public static float AdvanceFormationReadiness(float readiness,
            Officer o)
        {
            float rate = Math.Min(0.45f,
                0.28f * FormationSpeedFactor(o));
            return Math.Min(1f, readiness + (1f - readiness) * rate);
        }

        public static float FormationTakenFactor(float readiness)
        {
            // 통솔 50 초기 완성도(공격 0.86)를 1.0 기준으로 정규화해
            // 전체 밸런스를 크게 흔들지 않으면서 초기/전환 구간만 차등.
            return 1f + (0.86f - readiness) * 0.35f;
        }

        public static float DisruptFormation(float readiness, Officer o)
        {
            float floor = 0.45f + LeadershipOf(o) * 0.003f;
            return Math.Min(readiness, floor);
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
            FireArrowTiming fireArrowTiming = null,
            int attackerPrivateTroops = 0,
            int defenderPrivateTroops = 0, int roundLimit = 45)
        {
            if (rng == null) rng = new Random();
            BattleResult r = new BattleResult();
            float atkHp = GeneralHp(state, attacker);
            float defHp = GeneralHp(state, defender);
            float atkHp0 = atkHp, defHp0 = defHp;
            float atkReadiness = InitialFormationReadiness(attacker, false);
            float defReadiness = InitialFormationReadiness(defender, true);
            r.AttackerFormationSpeed = FormationSpeedFactor(attacker);
            r.DefenderFormationSpeed = FormationSpeedFactor(defender);
            float gate = gateHp;
            float aTroops = attackerTroops, dTroops = defenderTroops;
            float a0 = Math.Max(1f, aTroops), d0 = Math.Max(1f, dTroops);
            // 정예 사병은 편성 총원 안에서 일반 병사를 대체합니다.
            float aElite = OfficerLife.PrivateTroopsInFormation(
                attackerPrivateTroops, attackerTroops);
            float dElite = OfficerLife.PrivateTroopsInFormation(
                defenderPrivateTroops, defenderTroops);
            float aRegular = Math.Max(0f, aTroops - aElite);
            float dRegular = Math.Max(0f, dTroops - dElite);
            r.AttackerPrivateInFormation = (int)aElite;
            r.DefenderPrivateInFormation = (int)dElite;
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
                    r.GeneralDuelDamage += dmg;
                    r.DuelLog = L.F("log_duel", L.Name(attacker),
                        L.Name(defender),
                        L.Name(diff >= 0 ? attacker : defender));
                }
            }

            bool? won = null;
            int rounds = 0;
            for (rounds = 1; rounds <= roundLimit; rounds++)
            {
                float jitter = 0.9f + (float)rng.NextDouble() * 0.2f;
                float atkFormTaken = FormationTakenFactor(atkReadiness);
                float defFormTaken = FormationTakenFactor(defReadiness);
                if (r.AttackerFormationRounds == 0 && atkReadiness >= 0.99f)
                    r.AttackerFormationRounds = rounds;
                if (r.DefenderFormationRounds == 0 && defReadiness >= 0.99f)
                    r.DefenderFormationRounds = rounds;
                if (gate > 0f && wall > 0f)
                {
                    if (r.LadderRound == 0)
                    {
                        ladderProgress += (3.5f + atkInfantry * 9f) *
                            FormationTransitionFactor(attacker);
                        if (ladderProgress >= EconomyUnits.LadderThreshold)
                        {
                            r.LadderRound = rounds;
                            atkReadiness = DisruptFormation(atkReadiness, attacker);
                        }
                    }
                    bool ladder = r.LadderRound > 0;
                    // 사각지대: 사다리 설치 전에는 장수와 근위 기마병이
                    // 성벽 아래 빈공간에 쏙 들어가 보호받습니다.
                    bool shelter = !ladder;
                    if (shelter) r.WallShelterUsed = true;
                    // 성문 앞 밀집 1.15배, 사다리 오르는 구간 1.6배 노출
                    float exposure = ladder
                        ? UnformedVulnerability(attacker)
                        : 1.15f * UnformedVulnerability(attacker) / 1.6f;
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
                    {
                        r.BreachRound = rounds;
                        atkReadiness = DisruptFormation(atkReadiness, attacker);
                        defReadiness = DisruptFormation(defReadiness, defender);
                    }
                    // 성벽 위 화살/연노/돌이 공격 장수를 깎음
                    // (사각지대에서는 거의 닿지 않음)
                    atkHp -= GeneralHitDamage(r, dTroops / 1000f *
                             wallGeneralDps *
                             (ladder ? 1.3f
                                     : EconomyUnits.WallShelterGeneralFactor) *
                             defFac * duelMoraleFactor * jitter *
                             FormationTaken(attacker) * atkFormTaken, true, rng);
                    float wallLoss = dTroops / 1000f * wallTroopDps *
                                     exposure * defFac * atkFormTaken *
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
                    wallLoss = TroopHitDamage(r, wallLoss, true, rng);
                    float wallDeaths = ApplyTroopDamage(
                        ref aRegular, ref aElite, wallLoss);
                    wallLosses += wallDeaths;
                    aTroops -= wallDeaths + ApplyTroopDamage(
                        ref aRegular, ref aElite,
                        MixedTroopDamage(r, (dTroops / 1000f *
                               EconomyUnits.CompDps(defComp, 1) * matchD *
                               0.9f * defFac * duelMoraleFactor * jitter) *
                               (1f - atkCavalry) * atkFormTaken, defComp, rng));
                    dTroops -= ApplyTroopDamage(ref dRegular, ref dElite,
                        TroopHitDamage(r, aTroops / 1000f *
                               atkRangedTroopDps * 0.5f * defFormTaken *
                               atkFac * jitter, true, rng));
                    if (ladder)
                    {
                        // 사다리로 성벽 위에 올라 수비 장수/병력 직접 공격
                        float ladderFactor = (0.18f + atkInfantry * 0.35f) *
                                             EconomyUnits.LadderStrength;
                        // 사다리를 오르는 것도 기마병은 못 합니다(대기 유지)
                        defHp -= GeneralHitDamage(r, aTroops / 1000f *
                                 EconomyUnits.CompDpsSiegeEngaged(atkComp, 0) *
                                 matchA * ladderFactor * atkFac * jitter *
                                 FormationDealt(attacker) * defFormTaken *
                                 FormationTaken(defender), false, rng);
                        dTroops -= ApplyTroopDamage(
                            ref dRegular, ref dElite,
                            TroopHitDamage(r, aTroops / 1000f *
                                   EconomyUnits.CompDpsSiegeEngaged(atkComp, 1) *
                                   matchA * ladderFactor * 1.2f * atkFac *
                                   defFormTaken * jitter, false, rng));
                    }
                }
                else
                {
                    defHp -= MixedGeneralDamage(r, aTroops / 1000f *
                             EconomyUnits.CompDps(atkComp, 0) * matchA *
                             atkFac * jitter * FormationDealt(attacker) * defFormTaken *
                             FormationTaken(defender), atkComp, rng);
                    atkHp -= MixedGeneralDamage(r, dTroops / 1000f *
                             EconomyUnits.CompDps(defComp, 0) * matchD *
                             defFac * duelMoraleFactor * 1.15f * jitter *
                             FormationDealt(defender) * atkFormTaken *
                             FormationTaken(attacker), defComp, rng);
                    aTroops -= ApplyTroopDamage(ref aRegular, ref aElite,
                        MixedTroopDamage(r, dTroops / 1000f *
                               EconomyUnits.CompDps(defComp, 1) * matchD *
                               1.7f * defFac * duelMoraleFactor * atkFormTaken * jitter,
                               defComp, rng));
                    dTroops -= ApplyTroopDamage(ref dRegular, ref dElite,
                        MixedTroopDamage(r, aTroops / 1000f *
                               EconomyUnits.CompDps(atkComp, 1) * matchA *
                               1.7f * atkFac * defFormTaken * jitter, atkComp, rng));
                }
                atkReadiness = AdvanceFormationReadiness(atkReadiness, attacker);
                defReadiness = AdvanceFormationReadiness(defReadiness, defender);
                if (defHp <= 0f || dTroops <= d0 * 0.1f) { won = true; break; }
                if (atkHp <= 0f || aTroops <= a0 * 0.15f) { won = false; break; }
            }
            if (r.AttackerFormationRounds == 0)
                r.AttackerFormationRounds = Math.Min(rounds, roundLimit);
            if (r.DefenderFormationRounds == 0)
                r.DefenderFormationRounds = Math.Min(rounds, roundLimit);
            r.TimedOut = !won.HasValue;
            if (r.TimedOut) won = false;
            r.AttackerWon = won.Value;
            r.Rounds = Math.Min(rounds, roundLimit);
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
            // 손실 감소 특기로 돌아온 병력도 일반/사병 비율 유지
            float atkEliteRemaining = aTroops > 0f
                ? aElite * atkRemaining / aTroops : 0f;
            if (r.AttackerWon)
            {
                r.AttackerRemaining = Math.Max(1, atkRemaining);
                r.DefenderRemaining = 0;
                r.DefenderPrivateRemaining = 0;
            }
            else
            {
                r.AttackerRemaining = Math.Max(0, atkRemaining);
                r.DefenderRemaining = Math.Max(1, (int)dTroops);
                r.DefenderPrivateRemaining = Math.Max(0, Math.Min(
                    r.DefenderPrivateInFormation,
                    Math.Min(r.DefenderRemaining, (int)Math.Round(dElite))));
            }
            r.AttackerPrivateRemaining = Math.Max(0, Math.Min(
                r.AttackerPrivateInFormation,
                Math.Min(r.AttackerRemaining,
                    (int)Math.Round(atkEliteRemaining))));
            r.PrivateRemainingKnown = true;
            r.AttackerLosses = attackerTroops - r.AttackerRemaining;
            r.DefenderLosses = defenderTroops - r.DefenderRemaining;
            return r;
        }


        /// <summary>
        /// 수전: 강·바다를 건너 공격하면 배 위에서 전투가 벌어집니다.
        /// 배는 고정 지형처럼 작용합니다. 돌격으로 배끝에 붙으면 다리가
        /// 자동으로 놓여(보병 비율·전투용 배 비율이 높을수록 빠름)
        /// 건너가 싸울 수 있고, 다리 연결 전에는 궁병·연노병 원거리
        /// 사격만 오갑니다. 전투용 배에서는 궁병이 올라갈 위치가 많아
        /// 자동으로 고지에 올라 쏘므로 궁병 DPS가 오릅니다.
        /// 기마병·중장기마병·공성 병기는 배 위에서 가치가 크게 떨어집니다.
        /// 장수 체력 0이면 패배·퇴각, 지력 진형 효과도 반영됩니다.
        /// </summary>
        public static BattleResult ResolveNaval(GameState state,
            Officer attacker, int attackerTroops, float[] atkComp,
            float atkTraining, float atkWarship,
            Officer defender, int defenderTroops, float[] defComp,
            float defTraining, float defWarship, Random rng,
            int attackerPrivateTroops = 0,
            int defenderPrivateTroops = 0)
        {
            if (rng == null) rng = new Random();
            BattleResult r = new BattleResult { IsNaval = true };
            float atkHp = GeneralHp(state, attacker);
            float defHp = GeneralHp(state, defender);
            float atkHp0 = atkHp, defHp0 = defHp;
            float atkReadiness = InitialFormationReadiness(attacker, false);
            float defReadiness = InitialFormationReadiness(defender, true);
            r.AttackerFormationSpeed = FormationSpeedFactor(attacker);
            r.DefenderFormationSpeed = FormationSpeedFactor(defender);
            float aTroops = attackerTroops, dTroops = defenderTroops;
            float a0 = Math.Max(1f, aTroops), d0 = Math.Max(1f, dTroops);
            float aElite = OfficerLife.PrivateTroopsInFormation(
                attackerPrivateTroops, attackerTroops);
            float dElite = OfficerLife.PrivateTroopsInFormation(
                defenderPrivateTroops, defenderTroops);
            float aRegular = Math.Max(0f, aTroops - aElite);
            float dRegular = Math.Max(0f, dTroops - dElite);
            r.AttackerPrivateInFormation = (int)aElite;
            r.DefenderPrivateInFormation = (int)dElite;
            float atkFac = OfficerFactor(attacker) *
                           EconomyUnits.TrainingFactor(atkTraining);
            float defFac = OfficerFactor(defender) *
                           EconomyUnits.TrainingFactor(defTraining) * 1.45f;
            // 수비측은 자기 수역·고정 지형(배) 보정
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
            // 배 위에서는 육상 상성이 절반만 적용됩니다(기병의 궁병 추격 불가)
            float matchA = 1f + (EconomyUnits.CompMatchup(atkComp, defComp) - 1f) * 0.5f;
            float matchD = 1f + (EconomyUnits.CompMatchup(defComp, atkComp) - 1f) * 0.5f;
            float atkInfantry = atkComp != null && atkComp.Length > 0
                ? atkComp[0] : 0.75f;
            float bridgeProgress = 0f;
            float archerLosses = 0f;
            // 대장선은 양측 맨 후방: 전방 배들이 먼저 맞붙고, 병력이
            // 40% 이하로 줄거나 다리 연결 후 오래 밀리면 대장선까지
            // 닿아 장수 체력이 직접 깎입니다. 그 전에는 장수 피해 25%.
            // 화염화살로 상대 배를 불태울 수 있고(지력·기력 규칙은
            // 공성과 동일), 불타는 배는 충원 인력이 늦게 배치되어
            // 병력 DPS가 20% 떨어집니다.
            int atkFireStamina = attacker != null
                ? EconomyUnits.StaminaOf(state, attacker.id) : 100;
            int defFireStamina = defender != null
                ? EconomyUnits.StaminaOf(state, defender.id) : 100;

            // 결투 요청/거절은 육상과 동일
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
                    r.GeneralDuelDamage += dmg;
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
                float atkFormTaken = FormationTakenFactor(atkReadiness);
                float defFormTaken = FormationTakenFactor(defReadiness);
                if (r.AttackerFormationRounds == 0 && atkReadiness >= 0.99f)
                    r.AttackerFormationRounds = rounds;
                if (r.DefenderFormationRounds == 0 && defReadiness >= 0.99f)
                    r.DefenderFormationRounds = rounds;
                if (r.BridgeRound == 0)
                {
                    bridgeProgress += (6f + atkInfantry * 10f +
                                      atkWarship * 4f) *
                                      FormationTransitionFactor(attacker) *
                                      (r.AtkShipBurned ? 0.7f : 1f);
                    if (bridgeProgress >= EconomyUnits.NavalBridgeThreshold)
                    {
                        r.BridgeRound = rounds;
                        atkReadiness = DisruptFormation(atkReadiness, attacker);
                        defReadiness = DisruptFormation(defReadiness, defender);
                    }
                }
                bool bridged = r.BridgeRound > 0;
                // 수전 화염화살 (오토): 양측 지력 높은 장수가 상대 배를 노림
                TryNavalFire(state, attacker, ref atkFireStamina,
                    r.DefShipBurned, rounds, rng, r,
                    burned => { r.DefShipBurned = burned; });
                TryNavalFire(state, defender, ref defFireStamina,
                    r.AtkShipBurned, rounds, rng, r,
                    burned => { r.AtkShipBurned = burned; });
                float atkBurnFactor = r.AtkShipBurned ? 0.8f : 1f;
                float defBurnFactor = r.DefShipBurned ? 0.8f : 1f;
                bool atkFlagshipExposed = aTroops <= a0 * 0.4f ||
                    (bridged && rounds - r.BridgeRound >= 20);
                bool defFlagshipExposed = dTroops <= d0 * 0.4f ||
                    (bridged && rounds - r.BridgeRound >= 20);
                if ((atkFlagshipExposed || defFlagshipExposed) &&
                    r.FlagshipExposedRound == 0)
                    r.FlagshipExposedRound = rounds;
                float atkGeneralFactor = atkFlagshipExposed ? 1f : 0.25f;
                float defGeneralFactor = defFlagshipExposed ? 1f : 0.25f;
                if (!bridged)
                {
                    // 다리 연결 전: 궁병 고지 사격 등 원거리만 오감
                    float aLoss = dTroops / 1000f *
                        EconomyUnits.CompDpsNaval(defComp, 1, defWarship, true) *
                        matchD * defFac * defBurnFactor * duelMoraleFactor * atkFormTaken * jitter;
                    float dLoss = aTroops / 1000f *
                        EconomyUnits.CompDpsNaval(atkComp, 1, atkWarship, true) *
                        matchA * atkFac * atkBurnFactor * defFormTaken * jitter;
                    aLoss = TroopHitDamage(r, aLoss, true, rng);
                    dLoss = TroopHitDamage(r, dLoss, true, rng);
                    float aDeaths = ApplyTroopDamage(
                        ref aRegular, ref aElite, aLoss);
                    float dDeaths = ApplyTroopDamage(
                        ref dRegular, ref dElite, dLoss);
                    archerLosses += aDeaths + dDeaths;
                    aTroops -= aDeaths;
                    dTroops -= dDeaths;
                    atkHp -= GeneralHitDamage(r, dTroops / 1000f *
                        EconomyUnits.CompDpsNaval(defComp, 0, defWarship, true) *
                        matchD * defFac * atkGeneralFactor *
                        duelMoraleFactor * atkFormTaken * jitter *
                        FormationDealt(defender) * FormationTaken(attacker),
                        true, rng);
                    defHp -= GeneralHitDamage(r, aTroops / 1000f *
                        EconomyUnits.CompDpsNaval(atkComp, 0, atkWarship, true) *
                        matchA * atkFac * defGeneralFactor * defFormTaken * jitter *
                        FormationDealt(attacker) * FormationTaken(defender),
                        true, rng);
                }
                else
                {
                    // 다리 연결 후 공선전: 보병 돌입이 핵심, 기마병은 제한적
                    defHp -= MixedGeneralDamage(r, aTroops / 1000f *
                        EconomyUnits.CompDpsNaval(atkComp, 0, atkWarship, false) *
                        matchA * atkFac * defGeneralFactor * defFormTaken * jitter *
                        FormationDealt(attacker) * FormationTaken(defender),
                        atkComp, rng);
                    atkHp -= MixedGeneralDamage(r, dTroops / 1000f *
                        EconomyUnits.CompDpsNaval(defComp, 0, defWarship, false) *
                        matchD * defFac * atkGeneralFactor *
                        duelMoraleFactor * 1.1f * atkFormTaken * jitter *
                        FormationDealt(defender) * FormationTaken(attacker),
                        defComp, rng);
                    float aLoss = dTroops / 1000f *
                        EconomyUnits.CompDpsNaval(defComp, 1, defWarship, false) *
                        matchD * 1.7f * defFac * defBurnFactor *
                        duelMoraleFactor * atkFormTaken * jitter;
                    float dLoss = aTroops / 1000f *
                        EconomyUnits.CompDpsNaval(atkComp, 1, atkWarship, false) *
                        matchA * 1.7f * atkFac * atkBurnFactor * defFormTaken * jitter;
                    aTroops -= ApplyTroopDamage(ref aRegular, ref aElite,
                        MixedTroopDamage(r, aLoss, defComp, rng));
                    dTroops -= ApplyTroopDamage(ref dRegular, ref dElite,
                        MixedTroopDamage(r, dLoss, atkComp, rng));
                }
                atkReadiness = AdvanceFormationReadiness(atkReadiness, attacker);
                defReadiness = AdvanceFormationReadiness(defReadiness, defender);
                if (defHp <= 0f || dTroops <= d0 * 0.1f) { won = true; break; }
                if (atkHp <= 0f || aTroops <= a0 * 0.15f) { won = false; break; }
            }
            if (r.AttackerFormationRounds == 0)
                r.AttackerFormationRounds = Math.Min(rounds, 45);
            if (r.DefenderFormationRounds == 0)
                r.DefenderFormationRounds = Math.Min(rounds, 45);
            if (won == null) won = false;
            r.AttackerWon = won.Value;
            r.Rounds = Math.Min(rounds, 45);
            r.NavalArcherLosses = (int)archerLosses;
            float atkCav = 0f, defCav = 0f;
            if (atkComp != null)
            {
                if (atkComp.Length > 3) atkCav += atkComp[3];
                if (atkComp.Length > 4) atkCav += atkComp[4];
            }
            if (defComp != null)
            {
                if (defComp.Length > 3) defCav += defComp[3];
                if (defComp.Length > 4) defCav += defComp[4];
            }
            r.NavalCavalryWaiting = (int)(attackerTroops * atkCav +
                                          defenderTroops * defCav);
            r.CavalryWaiting = r.NavalCavalryWaiting;
            r.AttackerHpRatio = Math.Max(0f, atkHp / atkHp0);
            r.DefenderHpRatio = Math.Max(0f, defHp / defHp0);
            int atkLossRed = state != null
                ? state.SkillLossReduction(attacker) : 0;
            int atkRemaining = (int)(Math.Max(0f, aTroops) +
                (a0 - Math.Max(0f, aTroops)) * atkLossRed / 100f);
            float atkEliteRemaining = aTroops > 0f
                ? aElite * atkRemaining / aTroops : 0f;
            if (r.AttackerWon)
            {
                r.AttackerRemaining = Math.Max(1, atkRemaining);
                r.DefenderRemaining = 0;
                r.DefenderPrivateRemaining = 0;
            }
            else
            {
                r.AttackerRemaining = Math.Max(0, atkRemaining);
                r.DefenderRemaining = Math.Max(1, (int)dTroops);
                r.DefenderPrivateRemaining = Math.Max(0, Math.Min(
                    r.DefenderPrivateInFormation,
                    Math.Min(r.DefenderRemaining, (int)Math.Round(dElite))));
            }
            r.AttackerPrivateRemaining = Math.Max(0, Math.Min(
                r.AttackerPrivateInFormation,
                Math.Min(r.AttackerRemaining,
                    (int)Math.Round(atkEliteRemaining))));
            r.PrivateRemainingKnown = true;
            r.AttackerLosses = attackerTroops - r.AttackerRemaining;
            r.DefenderLosses = defenderTroops - r.DefenderRemaining;
            return r;
        }

        /// <summary>수전 화염화살 1회 판정 (오토). 공성 화염화살과
        /// 같은 지력·기력 규칙을 씁니다.</summary>
        private static void TryNavalFire(GameState state, Officer shooter,
            ref int staminaPool, bool alreadyBurned, int round,
            Random rng, BattleResult r, Action<bool> setBurned)
        {
            if (alreadyBurned || shooter == null || shooter.stats == null)
                return;
            int intel = shooter.stats.intelligence;
            float chance = Math.Min(0.25f, Math.Max(0,
                intel - EconomyUnits.RamFireIntelThreshold) *
                EconomyUnits.RamFireChancePerIntel);
            int cost = Math.Max(1, (int)Math.Ceiling(
                intel * EconomyUnits.RamFireStaminaPerIntel));
            if (chance < EconomyUnits.RamFireAutoMinChance ||
                round % EconomyUnits.RamFireAutoIntervalRounds != 0 ||
                staminaPool <= cost) return;
            staminaPool -= cost;
            EconomyUnits.SpendStamina(state, shooter, cost, rng);
            r.NavalFireAttempts++;
            if (rng.NextDouble() < chance)
            {
                setBurned(true);
                if (r.ShipBurnRound == 0) r.ShipBurnRound = round;
            }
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
