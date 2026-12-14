using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 장수 생활 시스템: 시장 명품(유명 무기/명마/보물), 주점 만남,
    /// 다른 세력 장수의 실제 방문(정찰/명품 구입), 재야 장수 연고지.
    /// 개인돈으로 명품을 사면 결투 무기 화면 반영, 명마 퇴각 보장,
    /// 보물 능력 보너스로 연결됩니다.
    /// </summary>
    public class ItemDef
    {
        public string Id;
        public string NameKo;
        public string NameEn;
        public string Kind; // weapon / horse / treasure
        public int Price;
        public string Stat; // might/intelligence/politics/charm/leadership or ""
        public int Bonus;
        public string Name
        {
            get { return L.IsEnglish ? NameEn : NameKo; }
        }
    }

    /// <summary>다른 세력/재야 장수가 실제로 도시에 와 있는 상태.</summary>
    public class OfficerVisit
    {
        public string OfficerId;
        public string CityId;
        public string Reason; // scout / market / wander
        public int ExpireTurn;
    }

    public static class OfficerLife
    {
        public static readonly ItemDef[] Catalog =
        {
            new ItemDef { Id="qinglong", NameKo="청룡언월도", NameEn="Green Dragon Crescent Blade", Kind="weapon", Price=900, Stat="might", Bonus=6 },
            new ItemDef { Id="zhangba", NameKo="장팔사모", NameEn="Serpent Spear", Kind="weapon", Price=850, Stat="might", Bonus=5 },
            new ItemDef { Id="fangtian", NameKo="방천화극", NameEn="Sky Piercer", Kind="weapon", Price=950, Stat="might", Bonus=7 },
            new ItemDef { Id="shuanggu", NameKo="쌍고검", NameEn="Twin Swords", Kind="weapon", Price=700, Stat="might", Bonus=4 },
            new ItemDef { Id="yitian", NameKo="의천검", NameEn="Sword of Heaven", Kind="weapon", Price=800, Stat="might", Bonus=5 },
            new ItemDef { Id="qinggang", NameKo="청강검", NameEn="Qinggang Sword", Kind="weapon", Price=750, Stat="might", Bonus=5 },
            new ItemDef { Id="longdan", NameKo="용담창", NameEn="Dragon Spear", Kind="weapon", Price=820, Stat="might", Bonus=5 },
            new ItemDef { Id="tietai", NameKo="철태궁", NameEn="Iron Bow", Kind="weapon", Price=780, Stat="might", Bonus=5 },
            new ItemDef { Id="hudou", NameKo="호두창", NameEn="Tiger Spear", Kind="weapon", Price=800, Stat="might", Bonus=5 },
            new ItemDef { Id="chitu", NameKo="적토마", NameEn="Red Hare", Kind="horse", Price=1200, Stat="", Bonus=0 },
            new ItemDef { Id="jueying", NameKo="절영", NameEn="Shadowless", Kind="horse", Price=900, Stat="", Bonus=0 },
            new ItemDef { Id="dilu", NameKo="적로", NameEn="Dilu", Kind="horse", Price=850, Stat="", Bonus=0 },
            new ItemDef { Id="zhaohuang", NameKo="조황비전", NameEn="Zhaohuang Feidian", Kind="horse", Price=880, Stat="", Bonus=0 },
            new ItemDef { Id="sunzi", NameKo="손자병법서", NameEn="Art of War", Kind="treasure", Price=600, Stat="intelligence", Bonus=5 },
            new ItemDef { Id="gushu", NameKo="고서", NameEn="Ancient Tome", Kind="treasure", Price=450, Stat="politics", Bonus=5 },
            new ItemDef { Id="baoyu", NameKo="보옥", NameEn="Precious Jade", Kind="treasure", Price=500, Stat="charm", Bonus=5 },
            new ItemDef { Id="mingjia", NameKo="명갑", NameEn="Famous Armor", Kind="treasure", Price=550, Stat="leadership", Bonus=5 },
        };

        public static ItemDef ItemById(string id)
        {
            foreach (ItemDef d in Catalog)
                if (d.Id == id) return d;
            return null;
        }

        public static bool Owns(GameState s, string officerId, string itemId)
        {
            HashSet<string> set;
            return s.OfficerItems.TryGetValue(officerId, out set) &&
                   set.Contains(itemId);
        }

        public static string OwnerOf(GameState s, string itemId)
        {
            foreach (KeyValuePair<string, HashSet<string>> kv in s.OfficerItems)
                if (kv.Value.Contains(itemId)) return kv.Key;
            return null;
        }

        public static List<ItemDef> ItemsOf(GameState s, string officerId)
        {
            var list = new List<ItemDef>();
            HashSet<string> set;
            if (s.OfficerItems.TryGetValue(officerId, out set))
                foreach (string id in set)
                {
                    ItemDef d = ItemById(id);
                    if (d != null) list.Add(d);
                }
            return list;
        }

        public static ItemDef WeaponOf(GameState s, string officerId)
        {
            foreach (ItemDef d in ItemsOf(s, officerId))
                if (d.Kind == "weapon") return d;
            return null;
        }

        public static bool HasHorse(GameState s, string officerId)
        {
            foreach (ItemDef d in ItemsOf(s, officerId))
                if (d.Kind == "horse") return true;
            return false;
        }

        public static int StatBonus(GameState s, string officerId, string stat)
        {
            int sum = 0;
            foreach (ItemDef d in ItemsOf(s, officerId))
                if (d.Stat == stat) sum += d.Bonus;
            return sum;
        }

        /// <summary>개인돈으로 명품 구입. 이미 누군가 소유한 명품은 불가.</summary>
        public static bool BuyItem(GameState s, string officerId, string itemId)
        {
            ItemDef d = ItemById(itemId);
            if (d == null || OwnerOf(s, itemId) != null) return false;
            if (!s.SpendPersonalGold(officerId, d.Price)) return false;
            HashSet<string> set;
            if (!s.OfficerItems.TryGetValue(officerId, out set))
            {
                set = new HashSet<string>();
                s.OfficerItems[officerId] = set;
            }
            set.Add(itemId);
            return true;
        }

        /// <summary>
        /// 명품 소유권 이전(판돈 대결 담보 몰수 등). 원래 소유자가
        /// 실제로 보유한 경우에만 이전해 유일 소유를 유지합니다.
        /// </summary>
        public static bool TransferItem(GameState s, string fromOfficerId,
            string toOfficerId, string itemId)
        {
            if (s == null || string.IsNullOrEmpty(fromOfficerId) ||
                string.IsNullOrEmpty(toOfficerId) ||
                fromOfficerId == toOfficerId ||
                ItemById(itemId) == null ||
                !Owns(s, fromOfficerId, itemId))
                return false;
            HashSet<string> fromSet;
            if (s.OfficerItems.TryGetValue(fromOfficerId, out fromSet))
                fromSet.Remove(itemId);
            HashSet<string> toSet;
            if (!s.OfficerItems.TryGetValue(toOfficerId, out toSet))
            {
                toSet = new HashSet<string>();
                s.OfficerItems[toOfficerId] = toSet;
            }
            toSet.Add(itemId);
            return true;
        }

        /// <summary>
        /// 도시 시장 진열품: 미소유 명품 중 도시 중요도와 턴으로
        /// 결정적으로 일부만 진열됩니다(큰 도시일수록 많음).
        /// </summary>
        public static List<ItemDef> MarketStock(GameState s, CityState city)
        {
            var list = new List<ItemDef>();
            int slots = 2 + (city != null ? city.Def.importance : 1);
            int seed = (city != null ? city.Id.GetHashCode() : 0) +
                       s.TurnCount * 31;
            var rng = new Random(seed);
            var pool = new List<ItemDef>();
            foreach (ItemDef d in Catalog)
                if (OwnerOf(s, d.Id) == null) pool.Add(d);
            while (list.Count < slots && pool.Count > 0)
            {
                int i = rng.Next(pool.Count);
                list.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return list;
        }

        // ---------- 친밀도 ----------
        private static string PairKey(string a, string b)
        {
            return string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;
        }

        public static int Affinity(GameState s, string a, string b)
        {
            int v;
            return s.OfficerAffinity.TryGetValue(PairKey(a, b), out v) ? v : 0;
        }

        public static void AddAffinity(GameState s, string a, string b, int amount)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b)
                return;
            string k = PairKey(a, b);
            s.OfficerAffinity[k] = Math.Max(0, Affinity(s, a, b) + amount);
        }

        // ---------- 재야 장수 연고지 ----------
        // 출생지 데이터가 없어 소속 표기(faction)로 활동 지역을 근사하고,
        // 그 지역(주) 도시 중 하나로 연고 도시를 결정적으로 정합니다.
        private static readonly Dictionary<string, string[]> FactionProvinces =
            new Dictionary<string, string[]>
            {
                { "Shu", new[] { "yizhou" } },
                { "Wei", new[] { "sili", "yuzhou", "yanzhou", "jizhou" } },
                { "Jin", new[] { "sili", "yuzhou", "bingzhou" } },
                { "Wu", new[] { "yangzhou", "jingzhou" } },
                { "Han", new[] { "sili", "yuzhou" } },
                { "YuanShao", new[] { "jizhou", "youzhou", "bingzhou" } },
                { "DongZhuo", new[] { "liangzhou", "sili" } },
                { "YuanShu", new[] { "yuzhou", "yangzhou" } },
                { "LiuBiao", new[] { "jingzhou" } },
                { "GongsunZan", new[] { "youzhou" } },
                { "GongsunDu", new[] { "youzhou" } },
                { "ZhangLu", new[] { "yizhou" } },
                { "LiuZhang", new[] { "yizhou" } },
                { "ShiXie", new[] { "jiaozhou" } },
                { "Nanman", new[] { "yizhou" } },
                { "HanSui", new[] { "liangzhou" } },
                { "MaChao", new[] { "liangzhou" } },
            };

        public static string HomeCityOf(GameState s, Officer officer)
        {
            if (officer == null) return null;
            string[] provinces;
            if (officer.faction == null ||
                !FactionProvinces.TryGetValue(officer.faction, out provinces))
                provinces = null;
            var candidates = new List<string>();
            foreach (CityState cs in s.Cities.Values)
            {
                if (provinces == null ||
                    Array.IndexOf(provinces, cs.Def.province) >= 0)
                    candidates.Add(cs.Id);
            }
            if (candidates.Count == 0) return null;
            candidates.Sort(StringComparer.Ordinal);
            int h = Math.Abs(officer.id.GetHashCode());
            return candidates[h % candidates.Count];
        }

        public static bool IsFreeOfficer(GameState s, string officerId)
        {
            string f;
            return !s.OfficerFaction.TryGetValue(officerId, out f) ||
                   string.IsNullOrEmpty(f) || f == "Free";
        }

        // ---------- 방문 이벤트 ----------
        /// <summary>
        /// 월말 방문 발생: 다른 세력 장수가 정찰/명품 구입으로 이웃 도시를
        /// 방문하거나 재야 장수가 연고지 근처를 떠돌 수 있습니다.
        /// 방문 중인 장수만 주점에서 만날 수 있습니다.
        /// </summary>
        public static void ProcessVisits(GameState s, Random rng)
        {
            s.OfficerVisits.RemoveAll(v => v.ExpireTurn < s.TurnCount);
            // AI 장수 명품 구입(수치): 개인돈이 충분하면 가끔 구입
            foreach (KeyValuePair<string, string> kv in s.OfficerFaction)
            {
                string officerId = kv.Key;
                FactionState f;
                if (!s.Factions.TryGetValue(kv.Value, out f) || f.IsPlayer ||
                    !f.Alive) continue;
                if (rng.NextDouble() > 0.01) continue;
                int gold = s.PersonalGoldOf(officerId);
                var affordable = new List<ItemDef>();
                foreach (ItemDef d in Catalog)
                    if (OwnerOf(s, d.Id) == null && d.Price <= gold)
                        affordable.Add(d);
                if (affordable.Count > 0)
                    BuyItem(s, officerId,
                        affordable[rng.Next(affordable.Count)].Id);
            }
            // 방문 발생: 세력당 최대 1명꼴, 확률 낮게
            foreach (FactionState f in s.Factions.Values)
            {
                if (!f.Alive || f.Id == "Neutral") continue;
                if (rng.NextDouble() > 0.35) continue;
                var officers = new List<Officer>();
                foreach (KeyValuePair<string, string> kv2 in s.OfficerFaction)
                {
                    Officer oo;
                    if (kv2.Value == f.Id &&
                        s.Data.OfficerById.TryGetValue(kv2.Key, out oo))
                        officers.Add(oo);
                }
                if (officers.Count == 0) continue;
                Officer o = officers[rng.Next(officers.Count)];
                string homeCity;
                if (!s.OfficerCity.TryGetValue(o.id, out homeCity)) continue;
                CityState from;
                if (!s.Cities.TryGetValue(homeCity, out from)) continue;
                var targets = new List<CityState>();
                foreach (CityConnection conn in from.Def.connections)
                {
                    CityState cs;
                    if (s.Cities.TryGetValue(conn.to, out cs) &&
                        cs.OwnerFactionId != f.Id)
                        targets.Add(cs);
                }
                if (targets.Count == 0) continue;
                CityState target = targets[rng.Next(targets.Count)];
                string reason = rng.NextDouble() < 0.5 ? "scout" : "market";
                s.OfficerVisits.RemoveAll(v => v.OfficerId == o.id);
                s.OfficerVisits.Add(new OfficerVisit
                {
                    OfficerId = o.id,
                    CityId = target.Id,
                    Reason = reason,
                    ExpireTurn = s.TurnCount + 1,
                });
                // 방문 이동 중에도 경로 치안에 따라 이동 이벤트 발생
                TravelEvents.MaybeTrigger(s, o.id, f.Id, homeCity,
                    target.Id, rng);
            }
            // 재야 장수 방랑: 연고지 근처 도시로 이동하며 이벤트 가능
            var free = s.FreeOfficers();
            int wanderers = Math.Min(3, free.Count);
            for (int i = 0; i < wanderers; i++)
            {
                if (rng.NextDouble() > 0.45) continue;
                Officer o = free[rng.Next(Math.Min(80, free.Count))];
                string home = HomeCityOf(s, o);
                CityState homeState;
                if (home == null ||
                    !s.Cities.TryGetValue(home, out homeState) ||
                    homeState.Def.connections == null ||
                    homeState.Def.connections.Count == 0) continue;
                CityConnection conn = homeState.Def.connections[
                    rng.Next(homeState.Def.connections.Count)];
                s.OfficerVisits.RemoveAll(v => v.OfficerId == o.id);
                s.OfficerVisits.Add(new OfficerVisit
                {
                    OfficerId = o.id,
                    CityId = conn.to,
                    Reason = "wander",
                    ExpireTurn = s.TurnCount + 1,
                });
                TravelEvents.MaybeTrigger(s, o.id, "", home, conn.to,
                    rng);
            }
        }

        /// <summary>주점에서 실제로 만날 수 있는 장수 목록.</summary>
        public static List<OfficerVisit> VisitorsAt(GameState s, string cityId)
        {
            var list = new List<OfficerVisit>();
            foreach (OfficerVisit v in s.OfficerVisits)
                if (v.CityId == cityId && v.ExpireTurn >= s.TurnCount)
                    list.Add(v);
            return list;
        }
        /// <summary>
        /// 주점에서 만난 재야/타세력 장수 등용 시도. 친밀도가 높을수록
        /// 성공률이 오릅니다. 타세력 장수는 충성도가 높으면 어렵습니다.
        /// </summary>
        public static string TryTavernRecruit(GameState s, string factionId,
            string officerId, string cityId, string talkerId, Random rng)
        {
            if (rng == null) rng = new Random();
            Officer o;
            FactionState f;
            if (!s.Data.OfficerById.TryGetValue(officerId, out o) ||
                !s.Factions.TryGetValue(factionId, out f) || !f.Alive)
                return null;
            string current;
            bool hasFaction = s.OfficerFaction.TryGetValue(officerId,
                out current) && !string.IsNullOrEmpty(current);
            if (hasFaction && current == factionId) return null;
            int cost = s.RecruitCost(o);
            if (f.Gold < cost) return null;
            int affinity = talkerId != null
                ? Affinity(s, talkerId, officerId) : 0;
            int chance = s.RecruitChance(factionId, o, cost) + affinity;
            if (hasFaction)
                chance -= s.LoyaltyOf(officerId) / 2 + 20;
            chance = Math.Max(3, Math.Min(90, chance));
            f.Gold -= cost;
            if (rng.Next(100) < chance)
            {
                s.JoinFaction(officerId, factionId, 55);
                s.OfficerCity[officerId] = cityId;
                s.OfficerVisits.RemoveAll(v => v.OfficerId == officerId);
                string msg = L.F("log_recruited",
                    L.Name(o), s.FactionName(factionId),
                    L.Name(s.Cities[cityId].Def));
                s.AddLog(msg);
                return msg;
            }
            string fail = L.F("log_recruit_fail",
                L.Name(o), cost);
            s.AddLog(fail);
            return fail;
        }

        /// <summary>
        /// 자동탐색 구독(수치만): 매월 담당 지력/매력에 비례한
        /// 확률로, 연고지가
        /// 그 세력 도시이거나 인접한 재야 장수를 목격/발견합니다.
        /// 발견된 장수는 그 도시 주점에 나타나 만남/등용 기회가 됩니다.
        /// 수동 탐색(슬롯머신)보다 확률이 낮습니다.
        /// </summary>
        public static void ProcessAutoSearch(GameState s, Random rng)
        {
            foreach (FactionState f in s.Factions.Values)
            {
                if (!f.Alive || f.Id == "Neutral" || !f.AutoSearch)
                    continue;
                bool paid = false;
                foreach (CityState cs in s.CitiesOf(f.Id))
                    if (cs.AutoSearchPaid) { paid = true; break; }
                if (!paid || rng.NextDouble() * 100 >=
                    EconomyUnits.AutoSearchChancePct(s, f)) continue;
                var candidates = new List<Officer>();
                var candidateCity = new List<string>();
                foreach (Officer o in s.FreeOfficers())
                {
                    string home = HomeCityOf(s, o);
                    if (home == null) continue;
                    CityState homeState;
                    if (!s.Cities.TryGetValue(home, out homeState))
                        continue;
                    if (homeState.OwnerFactionId == f.Id)
                    {
                        candidates.Add(o); candidateCity.Add(home);
                        continue;
                    }
                    foreach (CityConnection conn in homeState.Def.connections)
                    {
                        CityState adj;
                        if (s.Cities.TryGetValue(conn.to, out adj) &&
                            adj.OwnerFactionId == f.Id)
                        {
                            candidates.Add(o);
                            candidateCity.Add(adj.Id);
                            break;
                        }
                    }
                }
                if (candidates.Count == 0) continue;
                int pick = rng.Next(candidates.Count);
                Officer found = candidates[pick];
                string cityId = candidateCity[pick];
                s.OfficerVisits.RemoveAll(v => v.OfficerId == found.id);
                s.OfficerVisits.Add(new OfficerVisit
                {
                    OfficerId = found.id,
                    CityId = cityId,
                    Reason = "wander",
                    ExpireTurn = s.TurnCount + 1,
                });
                string msg = L.F("log_auto_search_found",
                    s.FactionName(f.Id), L.Name(found),
                    L.Name(s.Cities[cityId].Def));
                s.AddLog(msg);
                if (f.Id == s.PlayerFactionId) s.Alerts.Add(msg);
            }
        }

    }
}