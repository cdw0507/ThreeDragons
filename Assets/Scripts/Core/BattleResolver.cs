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
            float p = troops * OfficerFactor(officer);
            return defender ? p * DefenderBonus : p;
        }

        public static BattleResult Resolve(Officer attacker, int attackerTroops,
            Officer defender, int defenderTroops, Random rng)
        {
            if (rng == null) rng = new Random();
            float atk = EffectivePower(attacker, attackerTroops, false) *
                        (0.85f + (float)rng.NextDouble() * 0.3f);
            float def = EffectivePower(defender, defenderTroops, true) *
                        (0.85f + (float)rng.NextDouble() * 0.3f);

            BattleResult r = new BattleResult();
            if (atk > def)
            {
                r.AttackerWon = true;
                float lossRate = Math.Min(0.7f, def / Math.Max(1f, atk) * 0.6f);
                r.AttackerLosses = (int)(attackerTroops * lossRate);
                r.AttackerRemaining = Math.Max(1, attackerTroops - r.AttackerLosses);
                r.DefenderLosses = defenderTroops;
                r.DefenderRemaining = 0;
            }
            else
            {
                r.AttackerWon = false;
                float lossRate = Math.Min(0.8f, atk / Math.Max(1f, def) * 0.7f);
                r.AttackerLosses = (int)(attackerTroops * lossRate);
                r.AttackerRemaining = Math.Max(0, attackerTroops - r.AttackerLosses);
                r.DefenderLosses = (int)(defenderTroops *
                    Math.Min(0.6f, atk / Math.Max(1f, def) * 0.5f));
                r.DefenderRemaining = Math.Max(1, defenderTroops - r.DefenderLosses);
            }
            return r;
        }
    }
}
