using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 유지보수 자동화 구독 + 장수 기력/병 + 병종 비율/유지비.
    /// 수치는 tools/simulate.py --economy --units 검증값(표준 수준)과 동일합니다.
    /// docs/ECONOMY_SIM.md, docs/UNIT_SIM.md 참고.
    /// </summary>
    public static class EconomyUnits
    {
        // ---------- 병종 ----------
        // 순서: 보병/궁병/연노병/기마병/중장기마병/투석거/충차
        public const int UnitCount = 7;
        public static readonly string[] UnitKeys =
        {
            "unit_infantry", "unit_archer", "unit_repeater", "unit_cavalry",
            "unit_heavy_cav", "unit_catapult", "unit_ram",
        };
        // 병력 1000당 월 유지비 (기본 유지비 25와의 차액이 프리미엄/환급)
        public static readonly float[] UnitUpkeep =
            { 23f, 26f, 30f, 32f, 45f, 28f, 26f };
        // 병력 1000당 라운드당 장수/병력/성문 DPS
        public static readonly float[] UnitGeneralDps =
            { 7f, 13f, 19f, 15f, 21f, 6f, 4f };
        public static readonly float[] UnitTroopDps =
            { 10f, 9f, 12f, 13f, 16f, 8f, 6f };
        public static readonly float[] UnitGateDps =
            { 7f, 3f, 5f, 2f, 3f, 55f, 85f };
        // 상성: 공격 병종 -> 방어 병종 배율
        private static readonly float[,] Matchup =
        {
            { 1f, 0.9f, 1f, 1.25f, 1.15f, 1f, 1f },        // 보병
            { 1.15f, 1f, 1f, 0.7f, 0.75f, 1.2f, 1.2f },    // 궁병
            { 1.25f, 1f, 1f, 0.65f, 0.7f, 1.2f, 1.2f },    // 연노병
            { 0.8f, 1.4f, 1.4f, 1f, 1f, 1.3f, 1.3f },      // 기마병
            { 0.95f, 1.3f, 1.3f, 1.1f, 1f, 1.3f, 1.3f },   // 중장기마병
            { 0.6f, 0.6f, 0.6f, 0.6f, 0.6f, 1f, 1f },      // 투석거
            { 0.6f, 0.6f, 0.6f, 0.6f, 0.6f, 1f, 1f },      // 충차
        };

        public static readonly string[] PresetKeys =
        {
            "preset_balanced", "preset_infantry", "preset_archer",
            "preset_cavalry", "preset_siege",
        };
        public static readonly string[] PresetIds =
            { "balanced", "infantry", "archer", "cavalry", "siege" };
        private static readonly float[][] Presets =
        {
            new[] { .45f, .15f, .05f, .15f, .05f, .08f, .07f },
            new[] { .75f, .10f, 0f, .05f, 0f, .05f, .05f },
            new[] { .35f, .35f, .15f, .05f, 0f, .05f, .05f },
            new[] { .30f, .10f, 0f, .35f, .15f, .05f, .05f },
            new[] { .35f, .15f, 0f, .05f, 0f, .25f, .20f },
        };

        public const float UnitCostScale = 0.5f;      // 표준 배율
        public const float CavalryDiscount = 0.7f;    // 서량/북방 기병 할인
        public const float GateScale = 1f;            // 성문 내구도 배율 (충차 중심+성벽 붕괴 분리 후 돌입률 약 80%)
        public const float WallFireScale = 1.7f;      // 성벽 사격 배율 (장수 사각지대 보호 상쇄, 병력 희생 큼)
        public const float LadderThreshold = 115f;    // 사다리 설치 누적 진척도
        public const float LadderStrength = 0.9f;     // 사다리 설치 후 성벽 위 공격 강도
        // 성벽 아래 사각지대: 성문 파괴 전·사다리 설치 전에는 공격 장수가
        // 성벽 바로 아래 빈공간에 들어가 화살·돌 피해를 거의 받지 않고,
        // 장수 주변 근위 기마병(기마병+중장기마병 비율 중 최대 10%)도
        // 함께 보호되어 성벽 사격 희생 계산에서 제외됩니다.
        public const float WallShelterGeneralFactor = 0.08f; // 사각지대 장수 피해 배율
        public const float GuardCavalryMaxRatio = 0.10f;     // 근위 기마병 최대 비율
        // 투석거/충차 역할 분리: 투석거는 성벽 내구도를 허물고(허물어진
        // 구간으로 돌입), 충차는 성문을 부숩니다. 투석거는 사정거리가
        // 성벽 근처까지라 운용 병력이 성벽 사격에 노출되고, 지력 높은
        // 수비 장수는 화염화살로 충차에 불을 붙여 무력화할 수 있습니다.
        public const float WallHpScale = 0.8f;       // 성벽 내구도 = 성문 내구도 × 이 값
        public const float CatapultWallDps = 80f;     // 투석거 비율 100% 기준 성벽 DPS
        public const float CatapultCrewExposure = 1.3f; // 투석거 운용 병력 사격 노출 배율
        public const int RamFireIntelThreshold = 55;  // 화염화살이 의미 있어지는 지력
        public const float RamFireChancePerIntel = 0.0045f; // 지력 1당 시도 1회 발화 확률
        public const int RamFireAutoIntervalRounds = 3;     // 오토 시도 간격(라운드)
        public const float RamFireAutoMinChance = 0.045f;    // 오토가 쏘는 최소 발화 확률
        public const float RamFireStaminaPerIntel = 0.06f;  // 시도 1회 기력 = 지력 × 이 값(올림)

        // ---------- 수전 / 전투용 배 ----------
        // 강·바다를 건너는 연결로 공격하면 배 위 전투(수전)가 됩니다.
        // 배는 고정 지형처럼 작용하고, 돌격으로 배끝에 붙으면 다리가
        // 자동으로 놓여 건너가 싸울 수 있습니다(공선전). 비싼 전투용
        // 배 비율을 높이면 유지비 프리미엄이 나가지만 궁병이 올라갈
        // 위치가 많아져 궁병·연노병이 자동으로 고지에 올라 쏩니다.
        public const float WarshipPremiumPer1000 = 1.5f; // 전투용 배 100% 기준 병력 1000당 월 프리미엄
        public const float NavalDiscountFactor = 0.6f; // 강동/수군 세력 배 유지비 할인
        public const float NavalBridgeThreshold = 120f; // 다리 연결 누적 진척도
        public const float NavalArcherHighGround = 0.6f; // 전투용 배 100%에서 궁병 DPS +60%
        public const float NavalCavalryFactor = 0.2f;  // 수전에서 기마병 전투력 배율
        public const float NavalHeavyCavFactor = 0.15f;
        public const float NavalSiegeFactor = 0.1f;    // 투석거/충차는 배 위에서 거의 무용

        public static bool IsNavalCrossing(string crossing)
        {
            return crossing == "yangtze" || crossing == "yellow_river" ||
                   crossing == "huai_river" || crossing == "sea";
        }

        /// <summary>수전 병종 DPS: 기마병·공성 병기는 가치가 크게 떨어지고,
        /// 궁병/연노병은 전투용 배 비율만큼 고지 사격 보너스를 받습니다.
        /// rangedOnly면 다리 연결 전 원거리 병종만 계산합니다.</summary>
        public static float CompDpsNaval(float[] comp, int kind,
            float warshipRatio, bool rangedOnly)
        {
            if (comp == null) comp = PresetRatios("infantry");
            float[] table = kind == 0 ? UnitGeneralDps : UnitTroopDps;
            float highGround = 1f + Math.Max(0f, Math.Min(1f, warshipRatio)) *
                               NavalArcherHighGround;
            float[] factor =
            {
                1.05f, highGround, highGround, NavalCavalryFactor,
                NavalHeavyCavFactor, NavalSiegeFactor * 3f, NavalSiegeFactor,
            };
            float total = 0f;
            for (int i = 0; i < UnitCount && i < comp.Length; i++)
            {
                if (rangedOnly && i != 1 && i != 2 && i != 5) continue;
                total += comp[i] * table[i] * factor[i];
            }
            return total;
        }

        /// <summary>이번 달 전투용 배 유지비 프리미엄 예상액.</summary>
        public static float EstimatedWarshipDue(GameState state,
            FactionState faction)
        {
            if (state == null || faction == null) return 0f;
            float due = state.TotalTroopsOf(faction.Id) / 1000f *
                        Math.Max(0f, Math.Min(1f, faction.WarshipRatio)) *
                        WarshipPremiumPer1000;
            return faction.NavalDiscount ? due * NavalDiscountFactor : due;
        }

        // ---------- 유지보수 자동화 ----------
        public const float ScoutCost = 2f;            // 국경 도시 정탐
        public const float SecurityBase = 2f;
        public const float SecurityDevFactor = 0.03f;
        public const float WaterBase = 2f;
        public const float WaterImportanceFactor = 0.7f;
        public const float TrainingPer1000 = 0.3f;
        // 자동개간 구독: 켜면 미니게임 없이 개간수치가 자동 상한까지
        // 매월 유지/상승합니다. 비용은 기존 구독 표준 수준(도시당 월
        // 약 12) 안에서 도시당 월 1 안팎으로 잡았습니다.
        public const float CultivationBase = 0.5f;
        public const float CultivationImportanceFactor = 0.1f;
        // 자동탐색 구독: 수치로만 재야 장수 목격/발견 확률을 유지합니다.
        // 수동 탐색(슬롯머신 미니게임)보다 만남 확률이 낮습니다.
        public const float SearchBase = 0.6f;
        public const float SearchImportanceFactor = 0.1f;
        // 자동 첩자 구독: 성과 제한. 국경 도시에서만 비용이 나가고
        // 가끔 기본 정보(1단계 도시 정보)만 얻습니다. 장수 위치·동맹·
        // 금/쌀 총량은 수동 첩자 미션(핀볼)으로만 얻을 수 있습니다.
        public const float SpyCost = 1.5f; // 국경 도시당 월
        // 자동상업 구독: 성과 제한. 미니게임 없이 상업수치가 자동
        // 상한까지만 유지/상승합니다. 직접 룰렛(지력 계열 도박)은
        // 상한 95와 큰 자금 득실을 노릴 수 있습니다.
        public const float CommerceBase = 0.6f;
        public const float CommerceImportanceFactor = 0.12f;
        // 자동 성과 상한은 담당 장수의 관련 능력치에 비례합니다.
        // 예: 개간/상업 상한 = 30 + 0.7×능력치라 정치·지력 100이면
        // 100, 제갈량(정치 95/지력 100)은 96/100, 여포(정치 18/
        // 지력 32)는 34/46입니다. 수동 미니게임 상한은 그대로 높게
        // 유지하고, 경험치는 자동 처리로 거의 오르지 않습니다.
        public const int CultivationManualCap = 95;
        public const int CommerceManualCap = 95;
        public const int TrainingManualCap = 95;
        public const int AutoOfficialScore = 35; // 담당 장수 없을 때 관청 수준

        // 자동 항목 종류 (구독 토글 순서와 동일)
        public const int AutoScoutKind = 0;
        public const int AutoSecurityKind = 1;
        public const int AutoWaterKind = 2;
        public const int AutoTrainingKind = 3;
        public const int AutoCultivationKind = 4;
        public const int AutoSearchKind = 5;
        public const int AutoSpyKind = 6;
        public const int AutoCommerceKind = 7;

        /// <summary>자동 항목별 담당 능력 점수(0~100 안팎).
        /// 치안=매력/무력/통솔, 치수=무력/정치, 훈련=통솔,
        /// 개간=정치, 상업/정탐/첩자=지력, 탐색=지력/매력.</summary>
        public static float AutoRelevantScore(GameState state, Officer o,
            int kind)
        {
            if (state == null || o == null || o.stats == null)
                return AutoOfficialScore;
            float score;
            switch (kind)
            {
                case AutoSecurityKind:
                    score = state.EffectiveStat(o, "charm") * 0.45f +
                            state.EffectiveMight(o) * 0.35f +
                            state.EffectiveStat(o, "leadership") * 0.20f;
                    break;
                case AutoWaterKind:
                    score = state.EffectiveMight(o) * 0.7f +
                            state.EffectiveStat(o, "politics") * 0.3f;
                    break;
                case AutoTrainingKind:
                    score = state.EffectiveStat(o, "leadership");
                    break;
                case AutoCultivationKind:
                    score = state.EffectiveStat(o, "politics");
                    break;
                case AutoSearchKind:
                    score = state.EffectiveIntelligence(o) * 0.7f +
                            state.EffectiveStat(o, "charm") * 0.3f;
                    break;
                default: // 정탐/첩자/상업: 지력 계열
                    score = state.EffectiveIntelligence(o);
                    break;
            }
            return Math.Max(0f, Math.Min(110f, score));
        }

        /// <summary>플레이어가 지정한 도시 담당관. 그 도시에 실제로
        /// 배치된 소유 세력 장수일 때만 유효합니다.</summary>
        public static Officer DesignatedAutoOfficer(GameState state,
            CityState cs)
        {
            if (state == null || cs == null ||
                string.IsNullOrEmpty(cs.AutoOfficerId)) return null;
            string faction, city;
            Officer o;
            if (!state.OfficerFaction.TryGetValue(cs.AutoOfficerId,
                    out faction) || faction != cs.OwnerFactionId ||
                !state.OfficerCity.TryGetValue(cs.AutoOfficerId, out city) ||
                city != cs.Id || state.Data == null ||
                !state.Data.OfficerById.TryGetValue(cs.AutoOfficerId, out o))
                return null;
            return o;
        }

        /// <summary>자동 항목 담당 장수: 지정 담당관이 있으면 그 장수,
        /// 없으면 도시 내 관련 능력치 최고 장수 자동 선정.</summary>
        public static Officer AutoOfficerFor(GameState state, CityState cs,
            int kind)
        {
            Officer designated = DesignatedAutoOfficer(state, cs);
            if (designated != null) return designated;
            if (state == null || cs == null) return null;
            Officer best = null;
            float bestScore = -1f;
            foreach (Officer o in state.OfficersIn(cs.Id))
            {
                string f;
                if (!state.OfficerFaction.TryGetValue(o.id, out f) ||
                    f != cs.OwnerFactionId) continue;
                float score = AutoRelevantScore(state, o, kind);
                if (score > bestScore) { bestScore = score; best = o; }
            }
            return best;
        }

        public static float AutoScoreFor(GameState state, CityState cs,
            int kind)
        {
            Officer o = AutoOfficerFor(state, cs, kind);
            float score = o != null ? AutoRelevantScore(state, o, kind)
                                    : AutoOfficialScore;
            // 군사/모사 등록 보정: 지력 높은 군사가 있으면 자동 운영
            // 상한이 소폭 오릅니다 (군주가 편해지는 표현).
            if (cs != null)
                score += DiplomacyAdvisor.AdvisorAutoBonus(state,
                    cs.OwnerFactionId);
            return Math.Min(110f, score);
        }

        /// <summary>담당 능력 점수에 비례한 자동 성과 상한.
        /// 치안 20+0.75×점수(100→95), 훈련 30+0.6×통솔(100→90),
        /// 개간/상업 30+0.7×능력치(100→100). 치수/탐색/첩자/정탐은
        /// 복구 속도·확률·정보 정밀도로 따로 환산합니다.</summary>
        public static float AutoCapForScore(float score, int kind)
        {
            score = Math.Max(0f, Math.Min(110f, score));
            switch (kind)
            {
                case AutoSecurityKind:
                    return Math.Min(95f, 20f + score * 0.75f);
                case AutoTrainingKind:
                    return Math.Min(90f, 30f + score * 0.6f);
                case AutoCultivationKind:
                case AutoCommerceKind:
                    return Math.Min(100f, 30f + score * 0.7f);
                default:
                    return score;
            }
        }

        public static float AutoCapFor(GameState state, CityState cs,
            int kind)
        {
            return AutoCapForScore(AutoScoreFor(state, cs, kind), kind);
        }

        public static int SecurityAutoCapFor(GameState state, CityState cs)
        {
            return (int)Math.Round(AutoCapFor(state, cs, AutoSecurityKind));
        }

        public static int CultivationAutoCapFor(GameState state,
            CityState cs)
        {
            return (int)Math.Round(AutoCapFor(state, cs,
                AutoCultivationKind));
        }

        public static int CommerceAutoCapFor(GameState state, CityState cs)
        {
            return (int)Math.Round(AutoCapFor(state, cs, AutoCommerceKind));
        }

        public static float TrainingAutoCapFor(GameState state,
            CityState cs)
        {
            return AutoCapFor(state, cs, AutoTrainingKind);
        }

        /// <summary>자동 치수 월 복구량 상한: 담당 점수 비례
        /// (구독 시 12+0.33×점수, 100이면 45). 미구독은 기존 소량.</summary>
        public static int WaterRepairFor(GameState state, CityState cs,
            bool paid)
        {
            float score = AutoScoreFor(state, cs, AutoWaterKind);
            return paid ? (int)Math.Round(12f + score * 0.33f)
                        : 6 + (int)(score / 20f);
        }

        /// <summary>세력 내 결제된 도시들 중 자동 항목 최고 담당 점수
        /// (탐색/첩자처럼 세력 단위 자동 성과에 사용).</summary>
        public static float BestAutoScoreInFaction(GameState state,
            FactionState faction, int kind)
        {
            if (state == null || faction == null) return AutoOfficialScore;
            float best = AutoOfficialScore;
            bool anyPaid = false;
            foreach (CityState cs in state.CitiesOf(faction.Id))
            {
                bool paid = kind == AutoSearchKind ? cs.AutoSearchPaid
                    : kind == AutoSpyKind ? cs.AutoSpyPaid
                    : kind == AutoScoutKind ? cs.AutoScoutPaid : true;
                if (!paid) continue;
                anyPaid = true;
                best = Math.Max(best, AutoScoreFor(state, cs, kind));
            }
            return anyPaid ? best : AutoOfficialScore;
        }

        /// <summary>자동탐색 월 목격 확률(%): 담당 지력/매력 비례
        /// (100이면 36%, 81이면 기존 30%, 50이면 20%).</summary>
        public static float AutoSearchChancePct(GameState state,
            FactionState faction)
        {
            float score = BestAutoScoreInFaction(state, faction,
                AutoSearchKind);
            return Math.Min(36f, 4f + score * 0.32f);
        }

        /// <summary>자동 첩자 월 성공 확률(%): 담당 지력 비례
        /// (100이면 30%, 81이면 기존 25%, 50이면 17%).</summary>
        public static float AutoSpyChancePct(GameState state,
            FactionState faction)
        {
            float score = BestAutoScoreInFaction(state, faction,
                AutoSpyKind);
            return Math.Min(30f, 4f + score * 0.26f);
        }

        /// <summary>자동 첩자 정보 단계 상한: 지력 85 이상 담당관만
        /// 드물게 2단계(장수 위치)까지, 그 외에는 1단계 기본 정보.</summary>
        public static int AutoSpyLevelCap(GameState state,
            FactionState faction)
        {
            return BestAutoScoreInFaction(state, faction, AutoSpyKind) >= 85f
                ? 2 : 1;
        }

        /// <summary>정탐 병력 표시 단위: 담당 지력이 높을수록 정확
        /// (85+ 100단위, 65+ 500단위, 그 외 1000단위).</summary>
        public static int ScoutTroopRounding(GameState state, CityState cs)
        {
            float score = AutoScoreFor(state, cs, AutoScoutKind);
            return score >= 85f ? 100 : score >= 65f ? 500 : 1000;
        }
        public const int BanditThreshold = 30;
        public const float DisasterChancePct = 0.8f;  // 도시당 월 %
        public const int CommandStaminaCost = 25;
        public const int BattleStaminaCost = 15;
        public const int StaminaRegen = 10;

        /// <summary>도시 초기 개간수치(비옥도): 중요도와 지형으로 결정.
        /// 평야·강·호수가 비옥하고 산지·사막·변경은 척박합니다.
        /// 비옥한 도시는 미니게임 땅 고르기 작업이 적고, 척박하거나
        /// 방치해 수치가 낮아진 도시는 잡초가 무성합니다.</summary>
        public static int InitialCultivation(City c)
        {
            if (c == null) return 55;
            int v = 34 + c.importance * 6;
            if (c.terrain != null)
                foreach (string t in c.terrain)
                {
                    switch (t)
                    {
                        case "plain": v += 8; break;
                        case "river": v += 6; break;
                        case "lake": v += 5; break;
                        case "basin": v += 4; break;
                        case "coast": v += 3; break;
                        case "oasis": v += 2; break;
                        case "steppe": v -= 2; break;
                        case "plateau": v -= 3; break;
                        case "frontier": v -= 4; break;
                        case "mountain": v -= 8; break;
                        case "desert": v -= 10; break;
                    }
                }
            return Math.Max(20, Math.Min(78, v));
        }

        /// <summary>도시 초기 상업수치: 중요도와 지형으로 결정.
        /// 해안·강·호수·평야는 교역에 유리하고 산지·사막·변경은
        /// 불리합니다.</summary>
        public static int InitialCommerce(City c)
        {
            if (c == null) return 50;
            int v = 32 + c.importance * 6;
            if (c.terrain != null)
                foreach (string t in c.terrain)
                {
                    switch (t)
                    {
                        case "coast": v += 9; break;
                        case "river": v += 7; break;
                        case "lake": v += 5; break;
                        case "plain": v += 4; break;
                        case "basin": v += 3; break;
                        case "oasis": v += 3; break;
                        case "steppe": v -= 2; break;
                        case "plateau": v -= 3; break;
                        case "frontier": v -= 4; break;
                        case "mountain": v -= 6; break;
                        case "desert": v -= 5; break;
                    }
                }
            return Math.Max(20, Math.Min(78, v));
        }

        public static float[] PresetRatios(string presetId)
        {
            for (int i = 0; i < PresetIds.Length; i++)
                if (PresetIds[i] == presetId)
                    return (float[])Presets[i].Clone();
            return (float[])Presets[0].Clone();
        }

        public static void NormalizeRatios(float[] ratios)
        {
            if (ratios == null) return;
            float sum = 0f;
            for (int i = 0; i < ratios.Length; i++)
            {
                ratios[i] = Math.Max(0f, ratios[i]);
                sum += ratios[i];
            }
            if (sum <= 0f)
            {
                float[] balanced = PresetRatios("balanced");
                Array.Copy(balanced, ratios,
                    Math.Min(ratios.Length, balanced.Length));
                return;
            }
            for (int i = 0; i < ratios.Length; i++) ratios[i] /= sum;
        }

        /// <summary>구성 비율의 가중 DPS (kind: 0 장수, 1 병력, 2 성문).</summary>
        public static float CompDps(float[] comp, int kind)
        {
            if (comp == null) comp = PresetRatios("infantry");
            float[] table = kind == 0 ? UnitGeneralDps
                : kind == 1 ? UnitTroopDps : UnitGateDps;
            float total = 0f;
            for (int i = 0; i < UnitCount && i < comp.Length; i++)
                total += comp[i] * table[i];
            return total;
        }

        /// <summary>
        /// 공성 성문 단계 DPS: 근위 외 기마병·중장기마병은 성벽에
        /// 닥돌하지 않고 후방에서 대기하므로 기여하지 않습니다.
        /// 성문이 깨진 뒤 돌입/야전에서는 CompDps 전체를 씁니다.
        /// </summary>
        public static float CompDpsSiegeEngaged(float[] comp, int kind)
        {
            if (comp == null) comp = PresetRatios("infantry");
            float[] table = kind == 0 ? UnitGeneralDps
                : kind == 1 ? UnitTroopDps : UnitGateDps;
            float total = 0f;
            for (int i = 0; i < UnitCount && i < comp.Length; i++)
            {
                if (i == 3 || i == 4) continue; // 기마병/중장기마병 대기
                total += comp[i] * table[i];
            }
            return total;
        }

        public static float CompMatchup(float[] atk, float[] def)
        {
            if (atk == null) atk = PresetRatios("infantry");
            if (def == null) def = PresetRatios("infantry");
            float total = 0f;
            for (int a = 0; a < UnitCount; a++)
            {
                if (a >= atk.Length || atk[a] <= 0f) continue;
                for (int d = 0; d < UnitCount; d++)
                    if (d < def.Length && def[d] > 0f)
                        total += atk[a] * def[d] * Matchup[a, d];
            }
            return total;
        }

        /// <summary>병력 1000당 월 유지비 (기병 할인 반영).</summary>
        public static float CompUpkeep(FactionState faction, float[] comp)
        {
            if (comp == null) comp = PresetRatios("infantry");
            float total = 0f;
            for (int i = 0; i < UnitCount && i < comp.Length; i++)
            {
                float cost = UnitUpkeep[i];
                if ((i == 3 || i == 4) && faction != null &&
                    faction.CavalryDiscount)
                    cost *= CavalryDiscount;
                total += comp[i] * cost;
            }
            return total;
        }

        /// <summary>
        /// 목표 구성: 플레이어는 설정 비율 그대로, AI는 프리셋에 상황 조정
        /// (소세력 궁병/연노 +5%, 대세력 공성 +5%)을 적용합니다.
        /// </summary>
        public static float[] TargetComp(GameState state, FactionState faction)
        {
            if (faction == null) return PresetRatios("infantry");
            float[] comp = faction.UnitRatios != null &&
                           faction.UnitRatios.Length == UnitCount
                ? (float[])faction.UnitRatios.Clone()
                : PresetRatios(faction.UnitPreset);
            if (!faction.IsPlayer && state != null)
            {
                int n = state.CitiesOf(faction.Id).Count;
                if (n <= 3)
                {
                    float shift = Math.Min(0.05f, comp[0]);
                    comp[0] -= shift; comp[1] += shift / 2f;
                    comp[2] += shift / 2f;
                }
                else if (n >= 30)
                {
                    float shift = Math.Min(0.05f, comp[0]);
                    comp[0] -= shift; comp[5] += shift / 2f;
                    comp[6] += shift / 2f;
                }
            }
            NormalizeRatios(comp);
            return comp;
        }

        /// <summary>이번 달 병종 유지비 프리미엄 예상액 (음수면 환급).</summary>
        public static float EstimatedUnitDue(GameState state,
            FactionState faction)
        {
            if (state == null || faction == null) return 0f;
            float premium = (CompUpkeep(faction,
                                 TargetComp(state, faction)) - 25f) *
                            UnitCostScale;
            return state.TotalTroopsOf(faction.Id) / 1000f * premium;
        }

        /// <summary>AI 공격 판단용 병종 전력 보정 (균형형 약 1.0).</summary>
        public static float UnitPowerFactor(FactionState faction,
            bool attacker)
        {
            if (faction == null) return 1f;
            float[] comp = faction.EffectiveUnitRatios ??
                           PresetRatios(faction.UnitPreset);
            float factor = (float)Math.Sqrt(CompDps(comp, 0) / 10.5f);
            if (attacker)
                factor *= (float)Math.Pow(CompDps(comp, 2) / 14f, 0.25);
            return factor;
        }

        public static float TrainingFactor(float training)
        {
            return 0.8f + training / 250f; // 훈련 50=1.0, 70=1.08
        }

        // ---------- 구독 비용 ----------

        public static bool IsBorderCity(GameState state, CityState cs)
        {
            if (state == null || cs == null || cs.Def == null ||
                cs.Def.connections == null) return false;
            foreach (CityConnection conn in cs.Def.connections)
            {
                CityState other;
                if (conn != null &&
                    state.Cities.TryGetValue(conn.to, out other) &&
                    other.OwnerFactionId != cs.OwnerFactionId)
                    return true;
            }
            return false;
        }

        /// <summary>도시 1개의 항목별 월 구독료 [정탐, 치안, 치수, 훈련, 자동개간, 자동탐색, 자동첩자, 자동상업].</summary>
        public static float[] CityAutoCosts(GameState state, CityState cs)
        {
            return new[]
            {
                IsBorderCity(state, cs) ? ScoutCost : 0f,
                SecurityBase + cs.Development * SecurityDevFactor,
                WaterBase + cs.Def.importance * WaterImportanceFactor,
                cs.Troops / 1000f * TrainingPer1000,
                CultivationBase +
                    cs.Def.importance * CultivationImportanceFactor,
                SearchBase + cs.Def.importance * SearchImportanceFactor,
                IsBorderCity(state, cs) ? SpyCost : 0f,
                CommerceBase +
                    cs.Def.importance * CommerceImportanceFactor,
            };
        }

        /// <summary>세력 전체 월 구독료 예상액 (켜진 항목만).</summary>
        public static float EstimatedAutoDue(GameState state,
            FactionState faction)
        {
            if (state == null || faction == null) return 0f;
            bool[] on = { faction.AutoScout, faction.AutoSecurity,
                          faction.AutoWater, faction.AutoTraining,
                          faction.AutoCultivation, faction.AutoSearch,
                          faction.AutoSpy, faction.AutoCommerce };
            float total = 0f;
            foreach (CityState cs in state.CitiesOf(faction.Id))
            {
                float[] costs = CityAutoCosts(state, cs);
                for (int i = 0; i < 8; i++)
                    if (on[i]) total += costs[i];
            }
            return total;
        }

        // ---------- 기력 / 병 ----------

        public static int StaminaOf(GameState state, string officerId)
        {
            int v;
            return state != null && !string.IsNullOrEmpty(officerId) &&
                   state.OfficerStamina.TryGetValue(officerId, out v)
                ? v : 100;
        }

        public static int IllnessOf(GameState state, string officerId)
        {
            int v;
            return state != null && !string.IsNullOrEmpty(officerId) &&
                   state.OfficerIllness.TryGetValue(officerId, out v)
                ? v : 0;
        }

        public static int StatPenaltyOf(GameState state, string officerId)
        {
            int v;
            return state != null && !string.IsNullOrEmpty(officerId) &&
                   state.OfficerStatPenalty.TryGetValue(officerId, out v)
                ? v : 0;
        }

        public static string IllnessLabel(GameState state, string officerId)
        {
            int ill = IllnessOf(state, officerId);
            return ill >= 2 ? L.Get("illness_severe")
                : ill == 1 ? L.Get("illness_light") : L.Get("illness_healthy");
        }

        /// <summary>
        /// 기력 소모. 기력 0에서 무리하면 가벼운 병(50%) → 심한 병(40%) →
        /// 영구 능력치 하락(50%, 누적 -2) 확률 판정.
        /// </summary>
        public static void SpendStamina(GameState state, Officer officer,
            int amount, Random rng)
        {
            if (state == null || officer == null ||
                string.IsNullOrEmpty(officer.id)) return;
            if (rng == null) rng = new Random();
            state.OfficerLastCommandTurn[officer.id] = state.TurnCount;
            int st = StaminaOf(state, officer.id) - amount;
            if (st > 0)
            {
                state.OfficerStamina[officer.id] = st;
                return;
            }
            state.OfficerStamina[officer.id] = 0;
            int ill = IllnessOf(state, officer.id);
            string factionId;
            bool isPlayer = state.OfficerFaction.TryGetValue(officer.id,
                                out factionId) &&
                            factionId == state.PlayerFactionId;
            if (ill == 0 && rng.NextDouble() < 0.5)
            {
                state.OfficerIllness[officer.id] = 1;
                if (isPlayer)
                    state.Alerts.Add(L.F("alert_illness_light",
                        L.Name(officer)));
            }
            else if (ill == 1 && rng.NextDouble() < 0.4)
            {
                state.OfficerIllness[officer.id] = 2;
                if (isPlayer)
                    state.Alerts.Add(L.F("alert_illness_severe",
                        L.Name(officer)));
            }
            else if (ill >= 2 && rng.NextDouble() < 0.5)
            {
                state.OfficerStatPenalty[officer.id] =
                    StatPenaltyOf(state, officer.id) + 2;
                if (isPlayer)
                    state.Alerts.Add(L.F("alert_stat_loss", L.Name(officer)));
            }
        }

        /// <summary>
        /// 전투 후 기력 소모. 심한 병 상태에서 패전하면 10% 확률로 사망.
        /// 사망했으면 true.
        /// </summary>
        public static bool BattleStamina(GameState state, Officer officer,
            bool won, Random rng)
        {
            if (state == null || officer == null ||
                string.IsNullOrEmpty(officer.id)) return false;
            if (rng == null) rng = new Random();
            string factionId;
            if (!state.OfficerFaction.TryGetValue(officer.id, out factionId))
                return false;
            SpendStamina(state, officer, BattleStaminaCost, rng);
            if (won || IllnessOf(state, officer.id) < 2 ||
                rng.NextDouble() >= 0.10) return false;
            state.OfficerFaction.Remove(officer.id);
            state.OfficerCity.Remove(officer.id);
            state.OfficerLoyalty.Remove(officer.id);
            state.DeadOfficers.Add(officer.id);
            string msg = L.F("log_illness_death", L.Name(officer));
            state.AddLog(msg);
            if (factionId == state.PlayerFactionId) state.Alerts.Add(msg);
            FactionState f;
            if (state.Factions.TryGetValue(factionId, out f) &&
                f.RulerOfficerId == officer.id)
                state.ChooseSuccessor(factionId,
                    L.F("reason_death", L.Name(officer)));
            // 전쟁 중 사망한 장수의 과부 혼인관계 이벤트
            MarriageSystem.OnOfficerDeath(state, officer.id,
                factionId, "war", rng);
            return true;
        }

        // ---------- 월말 처리 ----------

        /// <summary>
        /// 월말: 구독 결제와 유지보수 효과, 도적/재해, 기력 회복,
        /// 병종 유지비 프리미엄 결제와 다운그레이드.
        /// TurnEngine의 수입 정산 뒤에 호출합니다.
        /// </summary>
        public static void ProcessMonthly(GameState state, Random rng)
        {
            if (state == null) return;
            if (rng == null) rng = new Random();
            ProcessSubscriptions(state);
            ProcessCityUpkeep(state, rng);
            ProcessStaminaRecovery(state, rng);
            ProcessOfficerPay(state);
            OfficerLife.ProcessVisits(state, rng);
            OfficerLife.ProcessAutoSearch(state, rng);
            ProcessAutoSpy(state, rng);
            ProcessUnitUpkeep(state);
        }

        private static void ProcessSubscriptions(GameState state)
        {
            foreach (FactionState faction in state.Factions.Values)
            {
                if (faction.Id == "Neutral" || !faction.Alive) continue;
                bool[] on = { faction.AutoScout, faction.AutoSecurity,
                              faction.AutoWater, faction.AutoTraining,
                              faction.AutoCultivation, faction.AutoSearch,
                              faction.AutoSpy, faction.AutoCommerce };
                // AI는 예비금 1,500을 남기고, 플레이어는 자금 범위에서
                // 중요도 높은 도시부터 부분 구독합니다.
                float budget = faction.IsPlayer
                    ? faction.Gold
                    : Math.Max(0, faction.Gold - 1500);
                float paid = 0f;
                foreach (CityState cs in state.CitiesOf(faction.Id))
                {
                    float[] costs = CityAutoCosts(state, cs);
                    float cityCost = 0f;
                    for (int i = 0; i < 8; i++)
                        if (on[i]) cityCost += costs[i];
                    bool active = cityCost <= 0f || budget >= cityCost;
                    if (active && cityCost > 0f)
                    {
                        budget -= cityCost;
                        paid += cityCost;
                    }
                    cs.AutoScoutPaid = active && on[0] && costs[0] > 0f;
                    cs.AutoSecurityPaid = active && on[1];
                    cs.AutoWaterPaid = active && on[2];
                    cs.AutoTrainingPaid = active && on[3];
                    cs.AutoCultivationPaid = active && on[4];
                    cs.AutoSearchPaid = active && on[5];
                    cs.AutoSpyPaid = active && on[6] && costs[6] > 0f;
                    cs.AutoCommercePaid = active && on[7];
                }
                faction.Gold = Math.Max(0, faction.Gold - (int)paid);
            }
        }

        /// <summary>도시 내 소유 세력 장수 중 최고 무력 (없으면 0).</summary>
        public static int BestMightInCity(GameState state, CityState cs)
        {
            if (state == null || cs == null) return 0;
            int best = 0;
            foreach (Officer o in state.OfficersIn(cs.Id))
            {
                string f;
                if (!state.OfficerFaction.TryGetValue(o.id, out f) ||
                    f != cs.OwnerFactionId) continue;
                best = Math.Max(best, state.EffectiveMight(o));
            }
            return best;
        }

        private static void ProcessCityUpkeep(GameState state, Random rng)
        {
            foreach (CityState cs in state.Cities.Values)
            {
                if (cs.OwnerFactionId == "Neutral") continue;
                FactionState owner;
                if (!state.Factions.TryGetValue(cs.OwnerFactionId, out owner))
                    continue;
                bool isPlayer = cs.OwnerFactionId == state.PlayerFactionId;

                int cityMight = BestMightInCity(state, cs);
                // 배치 장수들의 사병은 치안 순찰/도적 방어에 보태집니다.
                int privateTroops =
                    OfficerLife.PrivateTroopsInCity(state, cs);
                // 자동 상한은 담당 장수 관련 능력치에 비례합니다.
                // 담당관이 바뀌면 상한도 바뀌고, 상한 초과분은 월 -1씩
                // 서서히 내려갑니다(수동 성과가 즉시 사라지지 않음).
                int securityCap = SecurityAutoCapFor(state, cs);
                if (cs.AutoSecurityPaid)
                {
                    if (cs.Security < securityCap)
                        cs.Security = Math.Min(securityCap,
                            cs.Security + 4 + cityMight / 34 +
                            Math.Min(2, privateTroops / 500));
                    else if (cs.Security > securityCap)
                        cs.Security--;
                }
                else cs.Security = Math.Max(25, cs.Security - 1);

                // 치수 복구 속도 상한도 담당 무력/정치에 비례합니다
                cs.WaterDamage = Math.Max(0, cs.WaterDamage -
                    WaterRepairFor(state, cs, cs.AutoWaterPaid));

                // 자동개간 구독: 켜져 있으면 미니게임 없이 자동 상한까지
                // 매월 +4 유지/상승. 수동 미니게임으로 올린 상한 초과분은
                // 월 -1씩 서서히 내려갑니다. 구독을 꺼두면 방치로 두 달에
                // -1 하락해 쌀수입이 줄고 미니게임 잡초가 무성해집니다.
                // 구독이 켜져 있는데 자금 부족으로 미납이면 상승만 없고
                // 수치는 유지됩니다(악순환 방지).
                int cultivationCap = CultivationAutoCapFor(state, cs);
                if (cs.AutoCultivationPaid)
                {
                    if (cs.Cultivation < cultivationCap)
                        cs.Cultivation = Math.Min(cultivationCap,
                            cs.Cultivation + 4);
                    else if (cs.Cultivation > cultivationCap)
                        cs.Cultivation--;
                }
                else if (!owner.AutoCultivation &&
                         state.TurnCount % 2 == 0)
                    cs.Cultivation = Math.Max(10, cs.Cultivation - 1);

                // 자동상업 구독: 성과 제한. 켜져 있으면 룰렛 없이
                // 자동 상한까지 매월 +3 유지/상승합니다. 수동 룰렛으로
                // 올린 상한 초과분은 월 -1씩 내려갑니다. 구독을 끄면
                // 두 달에 -1 하락, 미납이면 수치만 유지됩니다.
                int commerceCap = CommerceAutoCapFor(state, cs);
                if (cs.AutoCommercePaid)
                {
                    if (cs.Commerce < commerceCap)
                        cs.Commerce = Math.Min(commerceCap,
                            cs.Commerce + 3);
                    else if (cs.Commerce > commerceCap)
                        cs.Commerce--;
                }
                else if (!owner.AutoCommerce &&
                         state.TurnCount % 2 == 0)
                    cs.Commerce = Math.Max(10, cs.Commerce - 1);

                float trainingCap = TrainingAutoCapFor(state, cs);
                if (cs.AutoTrainingPaid && cs.Training < trainingCap)
                    cs.Training = Math.Min(trainingCap, cs.Training + 4f);
                // 훈련 자연로그 감쇠 (하한 35)
                cs.Training = Math.Max(35f, cs.Training -
                    1.2f * (float)Math.Log10(cs.Training / 10f + 1f));

                // 도적 침입: 치안 30 미만
                if (cs.Security < BanditThreshold &&
                    rng.NextDouble() * 100 <
                        (BanditThreshold - cs.Security) * 1.0)
                {
                    float defend = 0.35f +
                        cs.Troops / (float)Math.Max(1, cs.TroopCap) * 0.5f +
                        cs.Security / 200f + cityMight / 500f +
                        Math.Min(0.15f, privateTroops / 10000f);
                    if (rng.NextDouble() > defend)
                    {
                        int goldLoss = Math.Min(owner.Gold,
                            100 + cs.Development * 3);
                        int troopLoss = (int)(cs.Troops *
                            (0.03 + rng.NextDouble() * 0.05));
                        owner.Gold -= goldLoss;
                        cs.Troops -= troopLoss;
                        cs.Morale = Math.Max(5, cs.Morale - 3);
                        cs.Development = Math.Max(10, cs.Development - 2);
                        cs.Cultivation = Math.Max(10, cs.Cultivation - 3);
                        cs.Commerce = Math.Max(10, cs.Commerce - 4);
                        if (isPlayer)
                        {
                            string msg = L.F("log_bandits",
                                L.Name(cs.Def), goldLoss, troopLoss);
                            state.AddLog(msg);
                            state.Alerts.Add(msg);
                        }
                    }
                }

                // 재해 (홍수/지진)
                if (rng.NextDouble() * 100 < DisasterChancePct)
                {
                    cs.WaterDamage = Math.Min(100,
                        cs.WaterDamage + 25 + rng.Next(26));
                    cs.Development = Math.Max(10, cs.Development - 2);
                    cs.Morale = Math.Max(5, cs.Morale - 3);
                    cs.Cultivation = Math.Max(10, cs.Cultivation - 6);
                    cs.Commerce = Math.Max(10, cs.Commerce - 3);
                    if (isPlayer)
                    {
                        string msg = L.F("log_disaster", L.Name(cs.Def),
                            cs.WaterDamage);
                        state.AddLog(msg);
                        state.Alerts.Add(msg);
                    }
                }
            }
        }

        private static void ProcessStaminaRecovery(GameState state,
            Random rng)
        {
            foreach (string id in
                     new List<string>(state.OfficerFaction.Keys))
            {
                int ill = IllnessOf(state, id);
                int lastCommand;
                bool actedThisTurn =
                    state.OfficerLastCommandTurn.TryGetValue(id,
                        out lastCommand) && lastCommand == state.TurnCount;
                int regen = actedThisTurn ? 0
                    : ill > 0 ? StaminaRegen / 2 : StaminaRegen;
                int cap = ill >= 2 ? 60 : 100;
                int st = Math.Min(cap, StaminaOf(state, id) + regen);
                state.OfficerStamina[id] = st;
                if (ill == 1 && st > 60 && rng.NextDouble() < 0.3)
                    state.OfficerIllness[id] = 0;
                else if (ill >= 2 && rng.NextDouble() < 0.1)
                    state.OfficerIllness[id] = 1;
            }
        }

        /// <summary>장수 녹봉: 직급(계급 단계)과 직책(군주/군사/
        /// 모사)에 따라 매월 개인돈으로 지급됩니다. 봉록은 세력
        /// 수입에 포함된 것으로 보고 세력 자금에서 따로 차감하지
        /// 않습니다. 자산 인플레이션 방지를 위해 지급 후 개인돈
        /// 초과분을 무관은 사병, 문관은 책에 자동 지출합니다.</summary>
        public static int SalaryOf(GameState state, string officerId)
        {
            // 구품관인법: 칭왕 이상 품계 안(1품 88~9품 24)은
            // 녹봉이 많고 무품은 월 8로 적습니다. 칭왕 이하는
            // 기존 계급 비례(12~62)입니다.
            int grade = state.GradeOf(officerId);
            string gradeFactionId;
            FactionState gradeFaction;
            bool kingCourt =
                state.OfficerFaction.TryGetValue(officerId,
                    out gradeFactionId) &&
                state.Factions.TryGetValue(gradeFactionId,
                    out gradeFaction) &&
                gradeFaction.TitleRank >= 1;
            int pay = grade > 0 ? 96 - grade * 8
                : kingCourt ? 8
                : 12 + state.RankTierOf(officerId) * 10;
            string factionId;
            FactionState f;
            if (state.OfficerFaction.TryGetValue(officerId,
                    out factionId) &&
                state.Factions.TryGetValue(factionId, out f))
            {
                if (officerId == f.RulerOfficerId) pay += 30;
                else if (officerId == f.StrategistOfficerId)
                    pay += 20;
                else if (f.AdvisorOfficerIds != null &&
                         f.AdvisorOfficerIds.Contains(officerId))
                    pay += 12;
            }
            return pay;
        }

        private static void ProcessOfficerPay(GameState state)
        {
            foreach (string id in
                     new List<string>(state.OfficerFaction.Keys))
            {
                if (state.DeadOfficers.Contains(id) ||
                    state.PrisonerOf.ContainsKey(id))
                    continue;
                int pay = SalaryOf(state, id);
                // 도박 빚은 녹봉에서 먼저 상환됩니다.
                int repay = Math.Min(state.GamblingDebtOf(id), pay);
                if (repay > 0)
                    state.OfficerGamblingDebt[id] =
                        state.GamblingDebtOf(id) - repay;
                state.AddPersonalGold(id, pay - repay);
                OfficerLife.AutoSpendPersonalGold(state, id);
            }
        }


        /// <summary>
        /// 자동 첩자 구독(성과 제한): 매월 담당 지력에 비례한 확률로
        /// 국경 인접 적 세력의 기본 정보를 얻습니다. 지력 85 이상
        /// 담당관만 드물게 2단계(장수 위치)까지 파고듭니다.
        /// 발각 위험은 낮지만(3%) 발각되면 관계가 나빠집니다.
        /// AI 세력도 같은 규칙으로 활동해 플레이어 정보가 샐 수
        /// 있고, 드물게 2단계(장수 위치)까지 파고듭니다.
        /// 경험치는 오르지 않습니다.
        /// </summary>
        private static void ProcessAutoSpy(GameState state, Random rng)
        {
            state.IntelReports.RemoveAll(
                r => r.ExpireTurn < state.TurnCount - 12);
            foreach (FactionState f in state.Factions.Values)
            {
                if (!f.Alive || f.Id == "Neutral" || !f.AutoSpy) continue;
                var targets = new List<CityState>();
                foreach (CityState cs in state.CitiesOf(f.Id))
                {
                    if (!cs.AutoSpyPaid || cs.Def.connections == null)
                        continue;
                    foreach (CityConnection conn in cs.Def.connections)
                    {
                        CityState other;
                        if (state.Cities.TryGetValue(conn.to, out other) &&
                            other.OwnerFactionId != f.Id &&
                            other.OwnerFactionId != "Neutral")
                            targets.Add(other);
                    }
                }
                if (targets.Count == 0 ||
                    rng.NextDouble() * 100 >= AutoSpyChancePct(state, f))
                    continue;
                CityState targetCity = targets[rng.Next(targets.Count)];
                string targetId = targetCity.OwnerFactionId;
                if (rng.NextDouble() < 0.03)
                {
                    state.AddRelation(f.Id, targetId, -8);
                    string caught = L.F("log_auto_spy_caught",
                        state.FactionName(f.Id),
                        state.FactionName(targetId));
                    state.AddLog(caught);
                    if (f.Id == state.PlayerFactionId ||
                        targetId == state.PlayerFactionId)
                        state.Alerts.Add(caught);
                    continue;
                }
                int level = 1;
                // 담당 지력이 높을 때만 드물게 장수 위치까지
                if (AutoSpyLevelCap(state, f) >= 2 &&
                    rng.NextDouble() < 0.20) level = 2;
                state.GrantIntel(f.Id, targetId, targetCity.Id, level);
                if (f.Id == state.PlayerFactionId)
                {
                    string msg = L.F("log_auto_spy",
                        state.FactionName(targetId),
                        L.Name(targetCity.Def));
                    state.AddLog(msg);
                    state.Alerts.Add(msg);
                }
                else if (targetId == state.PlayerFactionId &&
                         rng.NextDouble() < 0.5)
                {
                    string msg = L.F("log_spy_leak",
                        state.FactionName(f.Id));
                    state.AddLog(msg);
                    state.Alerts.Add(msg);
                }
            }
        }

        private static void ProcessUnitUpkeep(GameState state)
        {
            foreach (FactionState faction in state.Factions.Values)
            {
                if (faction.Id == "Neutral" || !faction.Alive) continue;
                float[] target = TargetComp(state, faction);
                float due = EstimatedUnitDue(state, faction);
                if (due <= 0f)
                {
                    // 보병형 등 기본보다 싸면 차액 환급
                    faction.Gold -= (int)due;
                    faction.EffectiveUnitRatios = target;
                    ProcessWarshipUpkeep(state, faction);
                    continue;
                }
                float budget = Math.Max(0, faction.Gold - 500);
                float paid = Math.Min(due, budget);
                faction.Gold = Math.Max(0, faction.Gold - (int)paid);
                if (paid >= due - 1f)
                {
                    faction.EffectiveUnitRatios = target;
                }
                else
                {
                    // 유지 불가분만큼 고급 병종 비율이 보병으로 다운그레이드
                    float factor = due > 0f ? paid / due : 1f;
                    float[] comp = new float[UnitCount];
                    float sum = 0f;
                    for (int i = 0; i < UnitCount; i++)
                    {
                        comp[i] = target[i] * factor;
                        sum += comp[i];
                    }
                    comp[0] += 1f - sum;
                    faction.EffectiveUnitRatios = comp;
                }
                ProcessWarshipUpkeep(state, faction);
            }
        }

        /// <summary>전투용 배 유지비 프리미엄 결제. 돈이 부족하면
        /// 실제 전투용 배 비율이 납부 비율만큼 줄어듭니다.</summary>
        private static void ProcessWarshipUpkeep(GameState state,
            FactionState faction)
        {
            float target = Math.Max(0f, Math.Min(1f, faction.WarshipRatio));
            float due = EstimatedWarshipDue(state, faction);
            if (due <= 0f)
            {
                faction.EffectiveWarshipRatio = target;
                return;
            }
            float budget = Math.Max(0, faction.Gold - 500);
            float paid = Math.Min(due, budget);
            faction.Gold = Math.Max(0, faction.Gold - (int)paid);
            faction.EffectiveWarshipRatio = target * paid / due;
        }
    }
}
