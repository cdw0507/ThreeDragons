using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 혼인관계 기록. 가족 담보 이행 후 부인/성인 딸을 혼인관계로
    /// 맞이한 경우에만 생깁니다. 정실(primary)은 장수당 한 명,
    /// 측실(secondary)은 여럿 가능합니다. 성적 묘사나 미니게임 없이
    /// 가문 관계·세력 관계·충성/원한·자식(후계 후보) 수치로만
    /// 표현합니다. 자식은 화면 밖 이벤트로만 태어납니다.
    /// </summary>
    public class SpouseRecord
    {
        public string HolderOfficerId = "";   // 맞이한 장수
        public string OriginOfficerId = "";   // 원래 가문의 장수
        public string OriginFactionId = "";
        public string Kind = "";              // wife / daughter
        public string Rank = "secondary";     // primary(정실) / secondary(측실)
        public int SinceTurn;
        public int Children;                  // 화면 밖 자식 이벤트 수
    }

    public static class MarriageSystem
    {
        public static List<SpouseRecord> SpousesOf(GameState state,
            string holderOfficerId)
        {
            var result = new List<SpouseRecord>();
            if (state == null || string.IsNullOrEmpty(holderOfficerId))
                return result;
            foreach (SpouseRecord r in state.OfficerSpouses)
                if (r != null && r.HolderOfficerId == holderOfficerId)
                    result.Add(r);
            result.Sort((a, b) =>
                (a.Rank == "primary" ? 0 : 1).CompareTo(
                    b.Rank == "primary" ? 0 : 1));
            return result;
        }

        public static SpouseRecord PrimaryOf(GameState state,
            string holderOfficerId)
        {
            foreach (SpouseRecord r in SpousesOf(state, holderOfficerId))
                if (r.Rank == "primary") return r;
            return null;
        }

        public static bool HasPrimary(GameState state,
            string holderOfficerId)
        {
            return PrimaryOf(state, holderOfficerId) != null;
        }

        public static string RankName(string rank)
        {
            return L.Get(rank == "primary"
                ? "marriage_primary" : "marriage_secondary");
        }

        public static int ChildrenOf(GameState state,
            string holderOfficerId)
        {
            int total = 0;
            foreach (SpouseRecord r in SpousesOf(state, holderOfficerId))
                total += Math.Max(0, r.Children);
            return total;
        }

        private static string OriginName(GameState state,
            SpouseRecord r)
        {
            Officer o;
            return state != null && state.Data != null &&
                   state.Data.OfficerById.TryGetValue(
                       r.OriginOfficerId ?? "", out o)
                ? L.Name(o) : "";
        }

        /// <summary>장수 상세에 표시할 배우자 상태 한 줄(없으면 빈 문자열).</summary>
        public static string SummaryFor(GameState state, string officerId)
        {
            if (state == null || string.IsNullOrEmpty(officerId))
                return "";
            var parts = new List<string>();
            foreach (SpouseRecord r in SpousesOf(state, officerId))
                parts.Add(L.F("marriage_spouse_status",
                    OriginName(state, r),
                    SpyStakeDuel.FamilyKindName(r.Kind),
                    RankName(r.Rank), Math.Max(0, r.Children)));
            // 원래 가문 쪽 장수에게는 가족이 누구와 혼인관계인지 표시
            foreach (SpouseRecord r in state.OfficerSpouses)
            {
                if (r == null || r.OriginOfficerId != officerId ||
                    r.HolderOfficerId == officerId) continue;
                Officer holder;
                string holderName = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        r.HolderOfficerId ?? "", out holder)
                    ? L.Name(holder) : "";
                parts.Add(L.F("marriage_family_married_status",
                    SpyStakeDuel.FamilyKindName(r.Kind), holderName,
                    RankName(r.Rank)));
            }
            return string.Join(" / ", parts.ToArray());
        }

        /// <summary>
        /// 부인/성인 딸(kind)을 holder 장수의 혼인관계로 맞이합니다.
        /// rank가 primary인데 기존 정실이 있으면 기존 정실은 측실로
        /// 내려가고 그 가문 관계와 세력 관계에 페널티가 붙습니다.
        /// 반환값은 결과 문장에 붙일 설명입니다.
        /// </summary>
        public static string Marry(GameState state, string holderOfficerId,
            string originOfficerId, string originFactionId, string kind,
            string rank)
        {
            if (state == null ||
                string.IsNullOrEmpty(holderOfficerId) ||
                string.IsNullOrEmpty(originOfficerId) ||
                (kind != "wife" && kind != "daughter"))
                return "";
            foreach (SpouseRecord existing in state.OfficerSpouses)
                if (existing != null &&
                    existing.HolderOfficerId == holderOfficerId &&
                    existing.OriginOfficerId == originOfficerId &&
                    existing.Kind == kind)
                    return ""; // 이미 혼인관계

            string note = "";
            if (rank == "primary")
            {
                SpouseRecord old = PrimaryOf(state, holderOfficerId);
                if (old != null)
                {
                    old.Rank = "secondary";
                    // 정실 교체 페널티: 기존 가문 관계와 세력 관계 악화
                    state.OfficerFamilyBond[old.OriginOfficerId] =
                        Math.Max(-100, Math.Min(100,
                            SpyStakeDuel.FamilyBondOf(state,
                                old.OriginOfficerId) - 15));
                    string holderFaction;
                    if (state.OfficerFaction.TryGetValue(
                            holderOfficerId, out holderFaction) &&
                        !string.IsNullOrEmpty(old.OriginFactionId))
                        state.AddRelation(holderFaction,
                            old.OriginFactionId, -10);
                    note = "\n" + L.F("marriage_primary_replaced",
                        OriginName(state, old),
                        SpyStakeDuel.FamilyKindName(old.Kind));
                }
            }
            else rank = "secondary";

            state.OfficerSpouses.Add(new SpouseRecord
            {
                HolderOfficerId = holderOfficerId,
                OriginOfficerId = originOfficerId,
                OriginFactionId = originFactionId ?? "",
                Kind = kind,
                Rank = rank,
                SinceTurn = state.TurnCount,
                Children = 0,
            });
            return note;
        }

        /// <summary>
        /// 월말 자식 이벤트(화면 밖 처리). 혼인 후 9개월이 지나면
        /// 드물게 자식이 태어나 후계 후보 수가 늘고, 가문 관계와
        /// 맞이한 장수의 충성도가 조금 오릅니다.
        /// </summary>
        public static void ProcessMonthly(GameState state, Random rng)
        {
            if (state == null || rng == null) return;
            foreach (SpouseRecord r in
                     new List<SpouseRecord>(state.OfficerSpouses))
            {
                if (r == null || r.Children >= 4) continue;
                if (state.TurnCount - r.SinceTurn < 9) continue;
                if (state.DeadOfficers.Contains(r.HolderOfficerId) ||
                    state.PrisonerOf.ContainsKey(r.HolderOfficerId))
                    continue;
                int chance = r.Rank == "primary" ? 3 : 2;
                if (rng.Next(100) >= chance) continue;
                r.Children++;
                Officer holder;
                string holderName = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        r.HolderOfficerId ?? "", out holder)
                    ? L.Name(holder) : "";
                string msg = L.F("marriage_child_born", holderName,
                    RankName(r.Rank), r.Children);
                state.AddLog(msg);
                string holderFaction;
                if (state.OfficerFaction.TryGetValue(
                        r.HolderOfficerId, out holderFaction))
                {
                    state.AddLoyalty(r.HolderOfficerId, 1);
                    if (holderFaction == state.PlayerFactionId)
                        state.Alerts.Add(msg);
                }
                state.OfficerFamilyBond[r.OriginOfficerId] =
                    Math.Max(-100, Math.Min(100,
                        SpyStakeDuel.FamilyBondOf(state,
                            r.OriginOfficerId) + 5));
            }
        }
    }
}
