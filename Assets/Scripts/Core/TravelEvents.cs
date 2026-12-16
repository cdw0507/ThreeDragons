using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>플레이어 선택을 기다리는 이동 이벤트.</summary>
    public class PendingTravelEvent
    {
        public string OfficerId;
        public string FactionId; // 비어 있으면 재야 장수
        public string FromCityId;
        public string ToCityId;
        public string Kind; // bandit/huatuo/treasure/free_officer/merchant
        public string TargetOfficerId;
        public int RouteSecurity;
    }

    /// <summary>
    /// 이동 중 이벤트 시스템.
    /// 장수가 도시와 도시 사이를 이동할 때(재배치, 타세력 방문,
    /// 재야 장수 방랑 포함) 경로 도시와 인접 지역의 치안에 비례해
    /// 이벤트가 발생합니다. 치안이 나쁠수록 도적이 상인행렬을
    /// 급습하는 이벤트 확률이 오릅니다. 그 밖에 화타 만남, 보물
    /// 발견, 재야 인물 조우, 상인행렬 동행이 있습니다.
    /// 플레이어 장수는 선택지 UI로 결정하고, AI/재야 장수는
    /// 수치로 자동 처리합니다. 결과는 로그에 남습니다.
    /// </summary>
    public static class TravelEvents
    {
        public static float EventChancePct(int routeSecurity)
        {
            float chance = 6f + Math.Max(0, 60 - routeSecurity) * 0.35f;
            return Math.Min(28f, chance);
        }

        public static int RouteSecurity(GameState s, string fromCityId,
            string toCityId)
        {
            var values = new List<int>();
            AddSecurity(s, fromCityId, values, true);
            AddSecurity(s, toCityId, values, true);
            if (values.Count == 0) return 50;
            int sum = 0;
            int min = 100;
            foreach (int v in values)
            {
                sum += v;
                min = Math.Min(min, v);
            }
            // 평균과 최악 구간을 함께 반영: 한 구간만 위험해도 체감됩니다.
            return (int)Math.Round(sum / (float)values.Count * 0.6f +
                                   min * 0.4f);
        }

        private static void AddSecurity(GameState s, string cityId,
            List<int> values, bool includeAdjacent)
        {
            CityState cs;
            if (s == null || string.IsNullOrEmpty(cityId) ||
                !s.Cities.TryGetValue(cityId, out cs)) return;
            values.Add(cs.Security);
            if (!includeAdjacent || cs.Def.connections == null) return;
            foreach (CityConnection conn in cs.Def.connections)
            {
                CityState adj;
                if (s.Cities.TryGetValue(conn.to, out adj))
                    values.Add(adj.Security);
            }
        }

        /// <summary>
        /// 이동 발생 시 호출합니다. 이벤트가 생기면 true.
        /// 플레이어 소속이면 선택 대기열에 넣고, 아니면 즉시 수치 처리.
        /// </summary>
        public static bool MaybeTrigger(GameState s, string officerId,
            string factionId, string fromCityId, string toCityId,
            Random rng)
        {
            if (rng == null) rng = new Random();
            if (s == null || string.IsNullOrEmpty(officerId) ||
                string.IsNullOrEmpty(toCityId) ||
                fromCityId == toCityId) return false;
            Officer officer;
            if (s.Data == null ||
                !s.Data.OfficerById.TryGetValue(officerId, out officer) ||
                s.DeadOfficers.Contains(officerId) ||
                s.PrisonerOf.ContainsKey(officerId)) return false;
            int security = RouteSecurity(s, fromCityId, toCityId);
            if (rng.NextDouble() * 100.0 >= EventChancePct(security))
                return false;

            string kind = PickKind(s, officer, security, rng);
            string targetId = null;
            if (kind == "free_officer")
            {
                Officer found = PickFreeOfficer(s, officerId, toCityId, rng);
                if (found == null) kind = "merchant";
                else targetId = found.id;
            }
            var pending = new PendingTravelEvent
            {
                OfficerId = officerId,
                FactionId = factionId ?? "",
                FromCityId = fromCityId ?? "",
                ToCityId = toCityId,
                Kind = kind,
                TargetOfficerId = targetId ?? "",
                RouteSecurity = security,
            };
            if (!string.IsNullOrEmpty(factionId) &&
                factionId == s.PlayerFactionId)
            {
                s.PendingTravelEvents.Add(pending);
                return true;
            }
            Resolve(s, pending, AiChoice(s, pending), rng);
            return true;
        }

        private static string PickKind(GameState s, Officer officer,
            int security, Random rng)
        {
            // 치안이 나쁠수록 도적 급습 비중이 커집니다.
            int bandit = 18 + Math.Max(0, 60 - security);
            int huatuo = EconomyUnits.IllnessOf(s, officer.id) > 0 ||
                         EconomyUnits.StaminaOf(s, officer.id) < 55
                ? 22 : 10;
            int treasure = 16;
            int freeOfficer = 18;
            int merchant = 18;
            int total = bandit + huatuo + treasure + freeOfficer + merchant;
            int roll = rng.Next(total);
            if (roll < bandit) return "bandit";
            roll -= bandit;
            if (roll < huatuo) return "huatuo";
            roll -= huatuo;
            if (roll < treasure) return "treasure";
            roll -= treasure;
            if (roll < freeOfficer) return "free_officer";
            return "merchant";
        }

        private static Officer PickFreeOfficer(GameState s,
            string travelerId, string toCityId, Random rng)
        {
            var near = new List<Officer>();
            var others = new List<Officer>();
            CityState dest;
            s.Cities.TryGetValue(toCityId, out dest);
            foreach (Officer o in s.FreeOfficers())
            {
                if (o.id == travelerId) continue;
                string home = OfficerLife.HomeCityOf(s, o);
                CityState homeState;
                if (home == toCityId ||
                    (dest != null && home != null &&
                     s.Cities.TryGetValue(home, out homeState) &&
                     homeState.Def.province == dest.Def.province))
                    near.Add(o);
                else others.Add(o);
            }
            if (near.Count > 0 && rng.NextDouble() < 0.75)
                return near[rng.Next(near.Count)];
            if (others.Count > 0)
                return others[rng.Next(Math.Min(60, others.Count))];
            return near.Count > 0 ? near[rng.Next(near.Count)] : null;
        }

        public static string TitleKey(PendingTravelEvent e)
        {
            return "travel_title_" + e.Kind;
        }

        public static string Description(GameState s,
            PendingTravelEvent e)
        {
            Officer o = OfficerOf(s, e.OfficerId);
            Officer target = OfficerOf(s, e.TargetOfficerId);
            return L.F("travel_desc_" + e.Kind,
                o != null ? L.Name(o) : "-",
                CityName(s, e.FromCityId), CityName(s, e.ToCityId),
                e.RouteSecurity,
                target != null ? L.Name(target) : "-");
        }

        public static string[] ChoiceKeys(PendingTravelEvent e)
        {
            switch (e.Kind)
            {
                case "bandit":
                    return new[] { "travel_choice_help",
                        "travel_choice_pass_by" };
                case "huatuo":
                    return new[] { "travel_choice_treatment",
                        "travel_choice_decline" };
                case "treasure":
                    return new[] { "travel_choice_take",
                        "travel_choice_leave" };
                case "free_officer":
                    return new[] { "travel_choice_talk",
                        "travel_choice_pass_by" };
                default:
                    return new[] { "travel_choice_escort",
                        "travel_choice_pass_by" };
            }
        }

        private static int AiChoice(GameState s, PendingTravelEvent e)
        {
            Officer o = OfficerOf(s, e.OfficerId);
            if (o == null) return 1;
            switch (e.Kind)
            {
                case "bandit":
                    // 무력이 낮거나 심하게 아프면 지나칩니다.
                    return s.EffectiveMight(o) >= 55 &&
                           EconomyUnits.IllnessOf(s, o.id) < 2 ? 0 : 1;
                case "huatuo":
                case "treasure":
                case "free_officer":
                    return 0;
                default:
                    return s.PersonalGoldOf(o.id) >= 50 ? 0 : 1;
            }
        }

        /// <summary>선택 적용. choice 0=개입, 1=지나치기/거절.</summary>
        public static string Resolve(GameState s,
            PendingTravelEvent e, int choice, Random rng)
        {
            if (rng == null) rng = new Random();
            if (s == null || e == null) return null;
            s.PendingTravelEvents.Remove(e);
            Officer o = OfficerOf(s, e.OfficerId);
            if (o == null) return null;
            string msg;
            switch (e.Kind)
            {
                case "bandit": msg = ResolveBandit(s, e, o, choice, rng); break;
                case "huatuo": msg = ResolveHuatuo(s, e, o, choice, rng); break;
                case "treasure": msg = ResolveTreasure(s, e, o, choice, rng); break;
                case "free_officer":
                    msg = ResolveFreeOfficer(s, e, o, choice, rng); break;
                default: msg = ResolveMerchant(s, e, o, choice, rng); break;
            }
            if (!string.IsNullOrEmpty(msg))
            {
                s.AddLog(msg);
                if (e.FactionId == s.PlayerFactionId) s.Alerts.Add(msg);
            }
            return msg;
        }

        private static string ResolveBandit(GameState s,
            PendingTravelEvent e, Officer o, int choice, Random rng)
        {
            if (choice != 0)
            {
                SpendStamina(s, o, 5, rng);
                return L.F("travel_log_bandit_pass", L.Name(o),
                    CityName(s, e.ToCityId));
            }
            int power = s.EffectiveMight(o) +
                s.EffectiveStat(o, "leadership") / 3 +
                (OfficerLife.HasHorse(s, o.id) ? 8 : 0);
            int difficulty = 78 + Math.Max(0, 55 - e.RouteSecurity) / 2;
            int chance = Math.Max(15, Math.Min(92,
                45 + (power - difficulty)));
            SpendStamina(s, o, 18, rng);
            if (rng.Next(100) < chance)
            {
                int reward = 80 + rng.Next(121);
                s.AddPersonalGold(o.id, reward);
                int merit = 12 + rng.Next(13);
                s.AddMerit(o.id, merit);
                AddMerchantGoodwill(s, e.FactionId, 8);
                string itemText = "";
                if (rng.NextDouble() < 0.18)
                {
                    ItemDef item = GrantRandomItem(s, o.id, rng);
                    if (item != null)
                        itemText = L.F("travel_log_item_gain", item.Name);
                }
                return L.F("travel_log_bandit_win", L.Name(o), reward,
                    merit) + itemText;
            }
            int injury = rng.NextDouble() < 0.45 ? 1 : 0;
            if (injury > 0)
                s.OfficerIllness[o.id] = Math.Max(
                    EconomyUnits.IllnessOf(s, o.id), injury);
            int loss = Math.Min(s.PersonalGoldOf(o.id), 20 + rng.Next(41));
            if (loss > 0) s.AddPersonalGold(o.id, -loss);
            return L.F("travel_log_bandit_lose", L.Name(o), loss,
                injury > 0 ? L.Get("travel_injured")
                           : L.Get("travel_unhurt"));
        }

        private static string ResolveHuatuo(GameState s,
            PendingTravelEvent e, Officer o, int choice, Random rng)
        {
            if (choice != 0)
                return L.F("travel_log_huatuo_decline", L.Name(o));
            int fee = Math.Min(30, s.PersonalGoldOf(o.id));
            if (fee > 0) s.AddPersonalGold(o.id, -fee);
            int illnessBefore = EconomyUnits.IllnessOf(s, o.id);
            s.OfficerIllness[o.id] = 0;
            int stamina = Math.Min(100,
                EconomyUnits.StaminaOf(s, o.id) + 45);
            s.OfficerStamina[o.id] = stamina;
            string bonus = "";
            double roll = rng.NextDouble();
            if (roll < 0.12)
            {
                int years = LifeBonusOf(s, o.id);
                if (years < 3)
                {
                    s.OfficerLifeBonusYears[o.id] = years + 1;
                    bonus = L.F("travel_log_life_bonus", years + 1);
                }
            }
            else if (roll < 0.30)
            {
                s.AddExp(o.id, "might", 25);
                bonus = L.Get("travel_log_health_exp");
            }
            return L.F("travel_log_huatuo", L.Name(o), fee,
                illnessBefore > 0 ? L.Get("travel_cured")
                                  : L.Get("travel_refreshed"),
                stamina) + bonus;
        }

        private static string ResolveTreasure(GameState s,
            PendingTravelEvent e, Officer o, int choice, Random rng)
        {
            if (choice != 0)
            {
                s.AddMerit(o.id, 4);
                s.AddExp(o.id, "charm", 8);
                return L.F("travel_log_treasure_leave", L.Name(o));
            }
            if (rng.NextDouble() < 0.30)
            {
                ItemDef item = GrantRandomItem(s, o.id, rng);
                if (item != null)
                    return L.F("travel_log_treasure_item", L.Name(o),
                        item.Name);
            }
            int gold = 60 + rng.Next(161);
            s.AddPersonalGold(o.id, gold);
            s.AddMerit(o.id, 6);
            return L.F("travel_log_treasure_gold", L.Name(o), gold);
        }

        private static string ResolveFreeOfficer(GameState s,
            PendingTravelEvent e, Officer o, int choice, Random rng)
        {
            Officer target = OfficerOf(s, e.TargetOfficerId);
            if (target == null || choice != 0)
                return L.F("travel_log_free_pass", L.Name(o),
                    target != null ? L.Name(target) : "-");
            OfficerLife.AddAffinity(s, o.id, target.id, 18);
            s.OfficerVisits.RemoveAll(v => v.OfficerId == target.id);
            s.OfficerVisits.Add(new OfficerVisit
            {
                OfficerId = target.id,
                CityId = e.ToCityId,
                Reason = "wander",
                ExpireTurn = s.TurnCount + 1,
            });
            FactionState f;
            if (!string.IsNullOrEmpty(e.FactionId) &&
                s.Factions.TryGetValue(e.FactionId, out f) && f.Alive &&
                !s.OfficerFaction.ContainsKey(target.id))
            {
                int chance = s.RecruitChance(e.FactionId, target, 0) / 3 +
                    s.EffectiveStat(o, "charm") / 5;
                if (rng.Next(100) < Math.Max(3, Math.Min(45, chance)))
                {
                    s.JoinFaction(target.id, e.FactionId, 58, true);
                    s.OfficerCity[target.id] = e.ToCityId;
                    s.OfficerVisits.RemoveAll(v => v.OfficerId == target.id);
                    return L.F("travel_log_free_joined", L.Name(o),
                        L.Name(target), s.FactionName(e.FactionId));
                }
            }
            return L.F("travel_log_free_met", L.Name(o), L.Name(target),
                CityName(s, e.ToCityId));
        }

        private static string ResolveMerchant(GameState s,
            PendingTravelEvent e, Officer o, int choice, Random rng)
        {
            if (choice != 0)
                return L.F("travel_log_merchant_pass", L.Name(o));
            int stake = Math.Min(50, s.PersonalGoldOf(o.id));
            if (stake <= 0)
            {
                AddMerchantGoodwill(s, e.FactionId, 3);
                return L.F("travel_log_merchant_help", L.Name(o));
            }
            s.AddPersonalGold(o.id, -stake);
            int intelligence = s.EffectiveIntelligence(o);
            int chance = Math.Max(25, Math.Min(85,
                38 + intelligence / 2));
            if (rng.Next(100) < chance)
            {
                int payout = stake + 30 + rng.Next(91) +
                    intelligence / 2;
                s.AddPersonalGold(o.id, payout);
                AddMerchantGoodwill(s, e.FactionId, 6);
                s.AddMerit(o.id, 5);
                return L.F("travel_log_merchant_win", L.Name(o), stake,
                    payout - stake);
            }
            AddMerchantGoodwill(s, e.FactionId, 2);
            return L.F("travel_log_merchant_lose", L.Name(o), stake);
        }

        private static ItemDef GrantRandomItem(GameState s,
            string officerId, Random rng)
        {
            var available = new List<ItemDef>();
            foreach (ItemDef d in OfficerLife.Catalog)
                if (OfficerLife.OwnerOf(s, d.Id) == null)
                    available.Add(d);
            if (available.Count == 0) return null;
            ItemDef item = available[rng.Next(available.Count)];
            HashSet<string> set;
            if (!s.OfficerItems.TryGetValue(officerId, out set))
            {
                set = new HashSet<string>();
                s.OfficerItems[officerId] = set;
            }
            set.Add(item.Id);
            return item;
        }

        private static void SpendStamina(GameState s, Officer o,
            int amount, Random rng)
        {
            EconomyUnits.SpendStamina(s, o, amount, rng);
        }

        public static int MerchantGoodwillOf(GameState s, string factionId)
        {
            int v;
            return s != null && !string.IsNullOrEmpty(factionId) &&
                   s.MerchantGoodwill.TryGetValue(factionId, out v) ? v : 0;
        }

        private static void AddMerchantGoodwill(GameState s,
            string factionId, int amount)
        {
            if (string.IsNullOrEmpty(factionId)) return;
            s.MerchantGoodwill[factionId] = Math.Max(0, Math.Min(100,
                MerchantGoodwillOf(s, factionId) + amount));
        }

        public static int LifeBonusOf(GameState s, string officerId)
        {
            int v;
            return s != null && !string.IsNullOrEmpty(officerId) &&
                   s.OfficerLifeBonusYears.TryGetValue(officerId, out v)
                ? v : 0;
        }

        private static Officer OfficerOf(GameState s, string officerId)
        {
            Officer o;
            return s != null && s.Data != null &&
                   !string.IsNullOrEmpty(officerId) &&
                   s.Data.OfficerById.TryGetValue(officerId, out o)
                ? o : null;
        }

        private static string CityName(GameState s, string cityId)
        {
            CityState cs;
            return s != null && !string.IsNullOrEmpty(cityId) &&
                   s.Cities.TryGetValue(cityId, out cs)
                ? L.Name(cs.Def) : "-";
        }
    }
}
