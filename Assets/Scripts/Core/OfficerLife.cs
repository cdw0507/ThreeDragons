using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    // Keep the original saved site values independent of the four spy objectives.
    [Flags]
    public enum ShiftSite { None=0, Farm=1, Market=2, Barracks=8, Wall=16 }

    public enum GatePost { South, West, East, North }

    [Serializable]
    public sealed class FacilityShift
    {
        public string officer, city;
        public ShiftSite site;
        public GatePost post;
        public string GateName => post==GatePost.South?"남문":post==GatePost.West?"서문":post==GatePost.East?"동문":"북문";
        public float gain;
        public string Label => site==ShiftSite.Wall?GateName+" 치안":site==ShiftSite.Farm?"농장 개간":site==ShiftSite.Barracks?"병영 훈련":"상점 영업";
    }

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
        public string OriginalOwner; // 고유 장비는 미등장·사망 상태라도 일반 재고가 아니다.
        public string Kind; // weapon / horse / treasure / book(명품 서적)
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
        public string Reason; // scout(첩자/정찰) / market / errand(용무) / messenger(전령) / passby(지나가던 길) / wander
        public int ExpireTurn;
    }

    /// <summary>도시 주점의 주모/무희. 게임 시작 시 도시마다
    /// 다른 사람이 배정되며(도시 순서 기준 결정적 배정, 저장 불필요),
    /// 여자 가상 초상화 120종 풀을 도시 120곳이 나눠 씁니다.
    /// 주모와 무희는 같은 도시에서 서로 다른 사람입니다.</summary>
    public class TavernStaffMember
    {
        public int PortraitNumber;
        public string PortraitId; // female_01 ~ female_120
        public string NameKo;
        public string NameEn;
        public string Role; // hostess / dancer
        public string Name
        {
            get { return L.IsEnglish ? NameEn : NameKo; }
        }
        public string RoleName
        {
            get
            {
                return L.Get(Role == "dancer"
                    ? "life_tavern_dancer" : "life_tavern_hostess");
            }
        }
    }

    public static class OfficerLife
    {
        private static readonly string[] StaffSurnamesKo =
        {
            "왕", "이", "장", "유", "진", "양",
            "황", "주", "오", "서", "손", "호",
        };
        private static readonly string[] StaffSurnamesEn =
        {
            "Wang", "Li", "Zhang", "Liu", "Chen", "Yang",
            "Huang", "Zhou", "Wu", "Xu", "Sun", "Hu",
        };
        private static readonly string[] StaffGivenKo =
        {
            "란", "연", "옥", "향", "월",
            "화", "설", "매", "금", "은",
        };
        private static readonly string[] StaffGivenEn =
        {
            "Lan", "Yan", "Yu", "Xiang", "Yue",
            "Hua", "Xue", "Mei", "Jin", "Yin",
        };

        private static TavernStaffMember MakeStaffMember(
            int portraitNumber, string role)
        {
            int idx = ((portraitNumber - 1) % 120 + 120) % 120;
            int surname = idx % StaffSurnamesKo.Length;
            int given = idx / StaffSurnamesKo.Length;
            return new TavernStaffMember
            {
                PortraitNumber = idx + 1,
                PortraitId = "female_" +
                    (idx + 1).ToString("00"),
                NameKo = StaffSurnamesKo[surname] +
                    StaffGivenKo[given],
                NameEn = StaffSurnamesEn[surname] + " " +
                    StaffGivenEn[given],
                Role = role,
            };
        }

        // 여성 신무장 초상화 중 평상복 차림의 젊은 성인 여성.
        static readonly int[] HostessFaces = {
            1,2,6,7,8,10,11,12,15,17,19,61,64,66,67,68,69,70,72,
            73,74,76,79,82,85,86,88,89,94,96,98,100,103,104,106,110,112,114,119
        };

        internal static bool IsHostessFace(int n) => Array.IndexOf(HostessFaces,n)>=0;

        public static TavernStaffMember[] TavernStaffFor(
            GameState state, string cityId)
        {
            int idx = -1;
            if (state != null && state.Data != null &&
                state.Data.Cities != null)
                idx = state.Data.Cities.FindIndex(
                    c => c.id == cityId);
            if (idx < 0)
            {
                idx = 0;
                if (!string.IsNullOrEmpty(cityId))
                    foreach (char ch in cityId)
                        idx = (idx * 31 + ch) % 120;
            }
            idx = ((idx % 120) + 120) % 120;
            TavernAccount account = null;
            if (state != null && cityId != null) state.Taverns.TryGetValue(cityId,out account);
            int dancer=account?.DancerNumber > 0 ? account.DancerNumber : (idx+60)%120+1;
            int id=account?.HostessNumber > 0 ? account.HostessNumber : idx+1;
            var hostess=MakeStaffMember(id,"hostess");
            // 기존 이름과 인연은 유지하고 그림만 교체한다.
            int face=account?.HostessFace > 0 ? account.HostessFace : id;
            if(!IsHostessFace(face) || face==dancer)
            {
                int slot=(id*17)%HostessFaces.Length;
                face=HostessFaces[slot];
                if(face==dancer)face=HostessFaces[(slot+1)%HostessFaces.Length];
                if(account!=null)account.HostessFace=face;
            }
            hostess.PortraitNumber=face;
            hostess.PortraitId="female_"+face.ToString("00");
            return new[]
            {
                hostess,
                MakeStaffMember(dancer,"dancer"),
            };
        }

        public static readonly ItemDef[] Catalog =
        {
            new ItemDef { Id="qinglong", OriginalOwner="guan_yu", NameKo="청룡언월도", NameEn="Green Dragon Crescent Blade", Kind="weapon", Price=900, Stat="might", Bonus=6 },
            new ItemDef { Id="zhangba", OriginalOwner="zhang_fei", NameKo="장팔사모", NameEn="Serpent Spear", Kind="weapon", Price=850, Stat="might", Bonus=5 },
            new ItemDef { Id="fangtian", OriginalOwner="lu_bu", NameKo="방천화극", NameEn="Sky Piercer", Kind="weapon", Price=950, Stat="might", Bonus=7 },
            new ItemDef { Id="shuanggu", OriginalOwner="liu_bei", NameKo="쌍고검", NameEn="Twin Swords", Kind="weapon", Price=700, Stat="might", Bonus=4 },
            new ItemDef { Id="yitian", OriginalOwner="cao_cao", NameKo="의천검", NameEn="Sword of Heaven", Kind="weapon", Price=800, Stat="might", Bonus=5 },
            new ItemDef { Id="qinggang", OriginalOwner="cao_cao", NameKo="청강검", NameEn="Qinggang Sword", Kind="weapon", Price=750, Stat="might", Bonus=5 },
            new ItemDef { Id="longdan", OriginalOwner="zhao_yun", NameKo="용담창", NameEn="Dragon Spear", Kind="weapon", Price=820, Stat="might", Bonus=5 },
            new ItemDef { Id="tietai", OriginalOwner="huang_zhong", NameKo="철태궁", NameEn="Iron Bow", Kind="weapon", Price=780, Stat="might", Bonus=5 },
            new ItemDef { Id="hudou", OriginalOwner="ma_chao", NameKo="호두창", NameEn="Tiger Spear", Kind="weapon", Price=800, Stat="might", Bonus=5 },
            new ItemDef { Id="chitu", OriginalOwner="lu_bu", NameKo="적토마", NameEn="Red Hare", Kind="horse", Price=1200, Stat="", Bonus=0 },
            new ItemDef { Id="jueying", OriginalOwner="cao_cao", NameKo="절영", NameEn="Shadowless", Kind="horse", Price=900, Stat="", Bonus=0 },
            new ItemDef { Id="dilu", OriginalOwner="liu_bei", NameKo="적로", NameEn="Dilu", Kind="horse", Price=850, Stat="", Bonus=0 },
            new ItemDef { Id="zhaohuang", OriginalOwner="cao_cao", NameKo="조황비전", NameEn="Zhaohuang Feidian", Kind="horse", Price=880, Stat="", Bonus=0 },
            new ItemDef { Id="sunzi", NameKo="손자병법 진본", NameEn="Art of War (Authentic Manuscript)", Kind="book", Price=1800, Stat="intelligence", Bonus=5 },
            new ItemDef { Id="gushu", NameKo="춘추좌전 진본", NameEn="Zuo Tradition (Authentic Manuscript)", Kind="book", Price=1500, Stat="politics", Bonus=5 },
            new ItemDef { Id="baoyu", NameKo="보옥", NameEn="Precious Jade", Kind="treasure", Price=500, Stat="charm", Bonus=5 },
            new ItemDef { Id="mingjia", NameKo="명갑", NameEn="Famous Armor", Kind="treasure", Price=550, Stat="leadership", Bonus=5 },
            new ItemDef { Id="guding", OriginalOwner="sun_jian", NameKo="고정도", NameEn="Guding Blade", Kind="weapon", Price=720, Stat="might", Bonus=5 },
            new ItemDef { Id="sanjian", OriginalOwner="ji_ling", NameKo="삼첨양인창", NameEn="Three-Pointed Spear", Kind="weapon", Price=760, Stat="might", Bonus=5 },
            new ItemDef { Id="wancheng", OriginalOwner="zhang_xiu", NameKo="완성마", NameEn="Wancheng Horse", Kind="horse", Price=820, Stat="", Bonus=0 },
            new ItemDef { Id="baima", OriginalOwner="gongsun_zan", NameKo="백마", NameEn="White Horse", Kind="horse", Price=760, Stat="", Bonus=0 },
            new ItemDef { Id="chuanguo_yuxi", NameKo="전구옥새", NameEn="Imperial Seal of Transmission", Kind="treasure", Price=99999, Stat="charm", Bonus=10 },
            new ItemDef { Id="yuxi", NameKo="옥새 모조품", NameEn="Imperial Seal Replica", Kind="treasure", Price=650, Stat="charm", Bonus=6 },
            new ItemDef { Id="bingfa", NameKo="육도삼략 진본", NameEn="Six Secret Teachings (Authentic Manuscript)", Kind="book", Price=1700, Stat="leadership", Bonus=6 },
            new ItemDef { Id="nongshu", NameKo="범승지서 진본", NameEn="Fan Shengzhi Shu (Authentic Manuscript)", Kind="book", Price=1400, Stat="politics", Bonus=4 },
            new ItemDef { Id="yinyang", NameKo="음양서 진본", NameEn="Book of Yin and Yang (Authentic Manuscript)", Kind="book", Price=1600, Stat="intelligence", Bonus=6 },
        };

        // Run after scenario setup or after all saved inventories have loaded.
        // A transfer, gift or collateral payment in an existing save takes priority.
        internal static void AssignSignatureItems(GameState s)
        {
            if(s.MarketHubs.Count==0)RankMarkets(s);
            foreach(var item in Catalog)
            {
                string owner=item.OriginalOwner;
                if(owner==null || s.MarketSales.ContainsKey(item.Id) || OwnerOf(s,item.Id)!=null)continue;
                int start=s.Scenario.year;
                if(item.Id=="chitu" && start>=200)owner="guan_yu";
                if(item.Id=="qinggang" && start>=208)owner="zhao_yun";
                if(item.Id=="guding" && start>=200)owner=start==200?"sun_ce":"sun_quan";
                if(!s.Data.OfficerById.TryGetValue(owner,out var officer) ||
                    !GameState.IsAliveIn(officer,start) || s.DeadOfficers.Contains(owner))continue;
                if(!s.OfficerItems.TryGetValue(owner,out var items))
                    s.OfficerItems[owner]=items=new HashSet<string>();
                items.Add(item.Id);
            }
        }

        // The imperial seal is already tracked by the faction. No estate sale
        // exists yet, so a missing owner is never evidence of a consignment.
        internal static bool AvailableForTrade(GameState s,ItemDef item,string city=null)
        {
            if(item==null || item.Id=="chuanguo_yuxi" || OwnerOf(s,item.Id)!=null)return false;
            if(s.MarketSales.TryGetValue(item.Id,out var route))return route[route.Count-1]==city;
            if(item.OriginalOwner!=null)return false;
            // Travel rewards draw from unassigned items. Shops must match this month's listing.
            return city==null || ListingCity(s,item)==city;
        }

        public static bool SellItem(GameState s,string id,string city,string item)
        {
            if(string.IsNullOrEmpty(id) || id!=(s.IsOfficerMode?s.PlayerOfficerId:s.RulerOf(s.PlayerFactionId)?.id)
                || MarketLocation(s,id)!=city || !s.Cities.ContainsKey(city)
                || s.DeadOfficers.Contains(id) || s.PrisonerOf.ContainsKey(id) || item=="chuanguo_yuxi"
                || ItemById(item)==null || !Owns(s,id,item) || s.MarketSales.ContainsKey(item))return false;
            s.OfficerItems[id].Remove(item);
            s.MarketSales[item]=new List<string>{city};
            s.AddPersonalGold(id,ItemById(item).Price/2);
            return true;
        }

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
            if(s==null || string.IsNullOrEmpty(officerId) ||
                !s.OfficerItems.TryGetValue(officerId,out var items))return null;
            foreach(string id in items){
                var d=ItemById(id);
                if(d?.Kind=="weapon")return d;
            }
            return null;
        }

        public static bool HasHorse(GameState s, string officerId)
        {
            return HorseOf(s, officerId) != null;
        }

        public static ItemDef HorseOf(GameState s, string officerId)
        {
            foreach (ItemDef d in ItemsOf(s, officerId))
                if (d.Kind == "horse") return d;
            return null;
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
            var here=MarketLocation(s,officerId);
            if (here==null || !AvailableForTrade(s,d,here)) return false;
            if (!s.SpendPersonalGold(officerId, d.Price)) return false;
            HashSet<string> set;
            if (!s.OfficerItems.TryGetValue(officerId, out set))
            {
                set = new HashSet<string>();
                s.OfficerItems[officerId] = set;
            }
            s.MarketSales.Remove(itemId);
            set.Add(itemId);
            return true;
        }

        /// <summary>
        /// 개인돈으로 명품을 사서 다른 장수에게 선물합니다. 받는 장수가
        /// 소유자가 되고, 가격에 비례해 친밀도가 오르며 같은 세력이면
        /// 충성도도 소폭 오릅니다(호감작).
        /// </summary>
        public static bool BuyGift(GameState s, string buyerId,
            string recipientId, string itemId)
        {
            ItemDef d = ItemById(itemId);
            if (d == null || string.IsNullOrEmpty(buyerId) ||
                string.IsNullOrEmpty(recipientId) ||
                buyerId == recipientId || MarketLocation(s,buyerId)==null || !AvailableForTrade(s,d,MarketLocation(s,buyerId)))
                return false;
            if (!s.SpendPersonalGold(buyerId, d.Price)) return false;
            HashSet<string> set;
            if (!s.OfficerItems.TryGetValue(recipientId, out set))
            {
                set = new HashSet<string>();
                s.OfficerItems[recipientId] = set;
            }
            s.MarketSales.Remove(itemId);
            set.Add(itemId);
            AddAffinity(s, buyerId, recipientId, 5 + d.Price / 150);
            string buyerFaction, recipientFaction;
            if (s.OfficerFaction.TryGetValue(buyerId, out buyerFaction) &&
                s.OfficerFaction.TryGetValue(recipientId,
                    out recipientFaction) &&
                buyerFaction == recipientFaction)
                s.AddLoyalty(recipientId, 2);
            s.OfficerLastActiveTurn[buyerId] = s.TurnCount;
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

        // Freeze the trade centres for a month. Give each faction one place
        // before filling any vacancies in descending commerce order.
        static void RankMarkets(GameState s)
        {
            var cities=new List<CityState>(s.Cities.Values);
            cities.Sort((a,b)=>{
                int diff=b.Commerce.CompareTo(a.Commerce);
                if(diff==0)diff=b.Def.importance.CompareTo(a.Def.importance);
                return diff!=0?diff:string.CompareOrdinal(a.Id,b.Id);
            });
            s.MarketHubs.Clear();
            var owners=new HashSet<string>();
            foreach(var c in cities)
                if(s.MarketHubs.Count<5 && owners.Add(c.OwnerFactionId))s.MarketHubs.Add(c.Id);
            foreach(var c in cities)
                if(s.MarketHubs.Count<5 && !s.MarketHubs.Contains(c.Id))s.MarketHubs.Add(c.Id);
            s.MarketHubs.Sort((a,b)=>cities.IndexOf(s.Cities[a]).CompareTo(cities.IndexOf(s.Cities[b])));
        }

        public static void RotateMarkets(GameState s)
        {
            RankMarkets(s);
            foreach(var path in s.MarketSales.Values)
            {
                string current=path[path.Count-1];
                // A sale outside the circuit does not consume one of its five stops.
                if(path.Count>=6 || (path.Count==5 && s.MarketHubs.Contains(path[0])))path.Clear();
                string next=s.MarketHubs.Find(id=>id!=current && !path.Contains(id));
                if(next==null)
                {
                    path.Clear();
                    next=s.MarketHubs.Find(id=>id!=current);
                }
                path.Add(next??current);
            }
        }

        static string ListingCity(GameState s,ItemDef item)
        {
            if(s.MarketHubs.Count==0)return null;
            int offset=0;
            foreach(var other in Catalog)
            {
                if(other==item)break;
                if(other.Kind==item.Kind && other.Id!="chuanguo_yuxi")offset++;
            }
            // Rotate the five manuscripts, offering two per month nationally.
            if(item.Kind=="book")
            {
                offset=(offset+2*s.TurnCount)%5;
                if(offset>1)return null;
                offset+=3;
            }
            return s.MarketHubs[(offset+s.TurnCount)%s.MarketHubs.Count];
        }

        public static string MarketLocation(GameState s,string id)
        {
            if(string.IsNullOrEmpty(id) || s.DeadOfficers.Contains(id) || s.PrisonerOf.ContainsKey(id))return null;
            if(!s.OfficerCity.TryGetValue(id,out var home))
            {
                if(!IsFreeOfficer(s,id) || s.Travelling(id) || !s.Data.OfficerById.TryGetValue(id,out var officer))return null;
                home=HomeCityOf(s,officer);
            }
            var trip=s.OfficerVisits.Find(v=>v.OfficerId==id && v.Reason=="marketTrip" && v.ExpireTurn==s.TurnCount);
            return trip?.CityId??home;
        }

        public static bool VisitMarket(GameState s,string city)
        {
            var actor=TaxCaravanSystem.RaidActor(s);
            if(actor==null || !s.Cities.ContainsKey(city) || s.InCustody || s.DeadOfficers.Contains(actor.id) ||
                s.PrisonerOf.ContainsKey(actor.id) || MarketLocation(s,actor.id)==null)return false;
            if(MarketLocation(s,actor.id)==city)return true;
            if(s.OfficerVisits.Exists(v=>v.OfficerId==actor.id && v.Reason=="marketTrip" && v.ExpireTurn==s.TurnCount))return false;
            s.OfficerVisits.Add(new OfficerVisit{OfficerId=actor.id,CityId=city,Reason="marketTrip",ExpireTurn=s.TurnCount});
            return true;
        }

        public static List<ItemDef> MarketStock(GameState s,CityState city)
        {
            var list=new List<ItemDef>();
            if(city==null)return list;
            foreach(var item in Catalog)
                if(AvailableForTrade(s,item,city.Id))list.Add(item);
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
            // 신뢰도 낮은 장수와는 호감도가 잘 오르지 않고,
            // 신뢰도 높은 장수와는 더 빨리 친해집니다.
            if (amount > 0 && s != null)
            {
                int trust = (s.TrustOf(a) + s.TrustOf(b)) / 2;
                amount = Math.Max(1,
                    amount * (50 + trust) / 110);
            }
            string k = PairKey(a, b);
            s.OfficerAffinity[k] = Math.Max(0, Affinity(s, a, b) + amount);
        }

        // 호감도 100으로 원한 한 단계 낮추기
        public const int GrudgeReconcileAffinityCost = 100;

        /// <summary>호감도 100 이상이고 어느 쪽이든 원한이 있으면
        /// 화해 선택지가 열립니다.</summary>
        public static bool CanReconcileGrudge(GameState s,
            string aId, string bId)
        {
            return s != null && aId != bId &&
                Affinity(s, aId, bId) >=
                    GrudgeReconcileAffinityCost &&
                (s.PairGrudgeOf(aId, bId) > 0 ||
                 s.PairGrudgeOf(bId, aId) > 0);
        }

        /// <summary>호감도 100을 써서 양방향 원한을 각각 한 단계
        /// 낮춥니다(악연→깊은 원한→원한→없음). 성공하면 true.</summary>
        public static bool TryReconcileGrudge(GameState s,
            string aId, string bId)
        {
            if (!CanReconcileGrudge(s, aId, bId)) return false;
            AddAffinity(s, aId, bId,
                -GrudgeReconcileAffinityCost);
            s.LowerPairGrudgeOneLevel(aId, bId);
            s.LowerPairGrudgeOneLevel(bId, aId);
            return true;
        }

        // ---------- 개인돈 사용처: 사병/단체 술/연회 ----------
        // 명품 구입·선물은 위 BuyItem/BuyGift, 사병은 지휘 장수를 따라
        // 정예병(체력 2)으로 기본 편성에서 일반 병사를 대체하고
        // 배치 도시 치안 방어에도 기여합니다.
        // 단체 술 대접은 주점에 있는 복수 장수, 연회는 같은 세력
        // 장수들의 친밀도/충성도를 한 번에 올리는 호감작입니다.
        // 친밀도는 등용 성공률과 혼인 제안(100 이상)에, 충성도는
        // 이반 판정에 기존 구조 그대로 반영됩니다.

        // 사병은 정예병: 체력 2라 정타 두 대를 맞아야 죽습니다.
        // 기본 부대 편성 총원 안에서 사병 수만큼 일반 병사를
        // 대체하므로, 편성 총원이 사병만큼 늘어나지는 않습니다.
        public const int PrivateTroopHp = 2;
        // 한 부대 규모 상한 10,000명. 일반병 체력의 두 배(HP 2).
        public const int PrivateTroopMaxCap = 10000;

        public static readonly int[] PrivateTroopCosts = { 150, 450, 1200 };
        public static readonly int[] PrivateTroopGains = { 500, 1500, 4000 };
        public static readonly int[] BanquetBaseCosts = { 60, 150, 350 };
        public static readonly int[] BanquetGuestCosts = { 10, 20, 40 };

        public static int PrivateTroopsOf(GameState s, string officerId)
        {
            int v;
            return s != null && !string.IsNullOrEmpty(officerId) &&
                   s.OfficerPrivateTroops.TryGetValue(officerId, out v)
                ? Math.Max(0, v) : 0;
        }

        /// <summary>사병 상한: 계급과 통솔이 높을수록 많이 거느리며,
        /// 최고 계급·통솔 100이면 한 부대 규모 10,000명까지 채웁니다.</summary>
        public static int PrivateTroopCap(GameState s, Officer officer)
        {
            if (s == null || officer == null) return 0;
            return Math.Min(PrivateTroopMaxCap,
                1000 + s.RankTierOf(officer.id) * 1200 +
                s.EffectiveStat(officer, "leadership") * 40);
        }

        // 금화 1개보다 작은 비용은 장수별로 식비 단위로 이월한다.
        public const int RationsPerCoin = 40;
        // 공적 계급과 보직 중 높은 쪽을 자택에 반영한다.
        public static int HouseTier(GameState s, string id)
        {
            int rank = s.RankTierOf(id);
            int tier = rank >= 5 ? 3 : rank >= 4 ? 2 : rank >= 2 ? 1 : 0;
            if (s.OfficerFaction.TryGetValue(id, out string faction) &&
                s.Factions.TryGetValue(faction, out FactionState f))
            {
                if (id == f.RulerOfficerId || id == f.StrategistOfficerId) return 3;
                if (f.AdvisorOfficerIds != null && f.AdvisorOfficerIds.Contains(id))
                    tier = Math.Max(tier, 2);
            }
            return tier;
        }

        private static readonly int[] HouseLimits = { 10, 30, 60, 100 };

        public static int ServantLimit(GameState s, string id)
        {
            return HouseLimits[HouseTier(s, id)];
        }

        public static int ServantCount(GameState s, string id)
        {
            int count = 0;
            foreach (var servant in s.OfficerServants)
                if (servant != null && servant.HolderOfficerId == id) count++;
            return count;
        }

        public static bool HasRoom(GameState s, string id, int requested = 1)
        {
            return !string.IsNullOrEmpty(id) &&
                ServantCount(s,id) + requested <= ServantLimit(s,id);
        }

        public static int FedTroops(GameState s,string id)
        {
            int helpers = Math.Min(ServantCount(s,id), ServantLimit(s,id));
            return Math.Min(PrivateTroopsOf(s,id),helpers*10);
        }

        public static decimal MonthlyPrivateCost(GameState s,string id)
        {
            return (2*PrivateTroopsOf(s,id)-FedTroops(s,id))/(decimal)RationsPerCoin;
        }

        public static int PrivateTroopUpkeep(GameState s,string id,bool settle=false)
        {
            s.TroopMealRemainders.TryGetValue(id,out int previous);
            int units = previous + 2*PrivateTroopsOf(s,id) - FedTroops(s,id);
            if (settle) s.TroopMealRemainders[id] = units % RationsPerCoin;
            return units / RationsPerCoin;
        }

        /// <summary>녹봉의 70% 이내 유지비로 오래 유지 가능한 규모.</summary>
        public static int SustainablePrivateTroops(int monthlySalary)
        {
            int budget = Math.Max(0, monthlySalary * 70 / 100);
            return Math.Min(PrivateTroopMaxCap, budget * RationsPerCoin / 2);
        }

        /// <summary>
        /// 기본 부대 편성에서 사병이 대체하는 일반 병사 수.
        /// 편성 총원(도시에서 출정한 병력/도시 수비 병력) 안에서
        /// 보유 사병 수만큼만 정예 사병으로 대체되고, 편성을 넘는
        /// 사병은 출전하지 않아 그대로 남습니다.
        /// </summary>
        public static int PrivateTroopsInFormation(int privateTroops,
            int formationTroops)
        {
            return Math.Max(0, Math.Min(Math.Max(0, privateTroops),
                Math.Max(0, formationTroops)));
        }

        /// <summary>도시 병력/사병 합산 잔존에서 도시 병력 몫을 비율로 나눕니다.</summary>
        public static int CitySurvivors(int cityTroops, int privateTroops,
            int remaining)
        {
            int total = Math.Max(0, cityTroops) +
                        Math.Max(0, privateTroops);
            if (total <= 0 || remaining <= 0) return 0;
            remaining = Math.Min(total, remaining);
            return (int)Math.Round(remaining *
                (double)Math.Max(0, cityTroops) / total);
        }

        /// <summary>배치 도시에서 소유 세력 장수들이 거느린 사병 합계.</summary>
        public static int PrivateTroopsInCity(GameState s, CityState cs)
        {
            if (s == null || cs == null) return 0;
            int total = 0;
            foreach (Officer o in s.OfficersIn(cs.Id))
            {
                string f;
                if (s.OfficerFaction.TryGetValue(o.id, out f) &&
                    f == cs.OwnerFactionId)
                    total += PrivateTroopsOf(s, o.id);
            }
            return total;
        }

        /// <summary>
        /// 개인돈으로 사병 모집(규모 0~2). 상한을 넘으면 넘친 만큼은
        /// 모집되지 않고, 비용은 규모 기준으로 나갑니다.
        /// </summary>
        public static string RecruitPrivateTroops(GameState s,
            string officerId, int tier)
        {
            Officer o;
            if (s == null || tier < 0 || tier >= PrivateTroopCosts.Length ||
                string.IsNullOrEmpty(officerId) || s.Data == null ||
                !s.Data.OfficerById.TryGetValue(officerId, out o) ||
                s.DeadOfficers.Contains(officerId) ||
                s.PrisonerOf.ContainsKey(officerId))
                return null;
            // 재야 장수도 개인돈으로 사병을 모아 거병을 준비할 수 있음
            int cap = PrivateTroopCap(s, o);
            int current = PrivateTroopsOf(s, officerId);
            int gain = Math.Min(PrivateTroopGains[tier], cap - current);
            if (gain <= 0) return null;
            if (!s.SpendPersonalGold(officerId, PrivateTroopCosts[tier]))
                return null;
            s.OfficerPrivateTroops[officerId] = current + gain;
            s.OfficerLastActiveTurn[officerId] = s.TurnCount;
            string msg = L.F("log_private_troops", L.Name(o), gain,
                current + gain, PrivateTroopCosts[tier]);
            s.AddLog(msg);
            return msg;
        }

        // ---------- 녹봉 자동 지출: 사병 / 책 ----------
        // 자산 인플레이션 방지: 녹봉과 포상 등으로 개인돈이
        // 예비금을 넘으면 매월 초과분을 무관은 사병, 문관은 책에
        // 자동으로 씁니다 (플레이어 장수 포함, 예비금은 더 크게).
        public const int BookCap = 40;
        public const int RetryTroopCost = 100;

        public static int BooksOf(GameState s, string officerId)
        {
            int v;
            return s != null && !string.IsNullOrEmpty(officerId) &&
                   s.OfficerBooks.TryGetValue(officerId, out v)
                ? Math.Max(0, v) : 0;
        }

        /// <summary>책 보너스: 권수 제곱근 비례, 최대 +10.
        /// 직접 미니게임에서만 적용됩니다.</summary>
        public static int BookBonusOf(GameState s, string officerId)
        {
            int books = BooksOf(s, officerId);
            if (books <= 0) return 0;
            return Math.Min(10,
                (int)Math.Round(Math.Sqrt(books) * 1.5));
        }

        public static int BookCost(int currentBooks)
        {
            return 25 + Math.Max(0, currentBooks) * 10;
        }

        // 일반 책: 당시 유행한 책의 초록본·주석 사본·강독본.
        // 명품 서적(진본, 고유능력치 상승)과 이름이 겹치지 않으며
        // 직접 미니게임 보너스만 줍니다. 장수마다 순서가 달라
        // 권수만으로 소지 목록을 복원할 수 있습니다(저장 불필요).
        public static readonly string[,] GeneralBookTitles =
        {
            { "논어 초록본", "Analects (Excerpts)" },
            { "맹자 주석 사본", "Mencius (Commentary Copy)" },
            { "시경 강독본", "Book of Songs (Lecture Copy)" },
            { "서경 초록본", "Book of Documents (Excerpts)" },
            { "역경 주석 사본", "Book of Changes (Commentary Copy)" },
            { "예기 강독본", "Book of Rites (Lecture Copy)" },
            { "춘추공양전 초록본", "Gongyang Tradition (Excerpts)" },
            { "국어 초록본", "Discourses of the States (Excerpts)" },
            { "사기 열전 초록본", "Records of the Grand Historian (Excerpts)" },
            { "한서 지리지 사본", "Book of Han, Geography (Copy)" },
            { "노자 주석 사본", "Laozi (Commentary Copy)" },
            { "장자 우언 초록본", "Zhuangzi Fables (Excerpts)" },
            { "오자병법 강독본", "Wuzi (Lecture Copy)" },
            { "사마법 초록본", "Methods of the Sima (Excerpts)" },
            { "울료자 주석 사본", "Wei Liaozi (Commentary Copy)" },
            { "관자 목민편 사본", "Guanzi, Shepherding the People (Copy)" },
            { "한비자 초록본", "Han Feizi (Excerpts)" },
            { "묵자 강독본", "Mozi (Lecture Copy)" },
            { "순자 주석 사본", "Xunzi (Commentary Copy)" },
            { "여씨춘추 초록본", "Lüshi Chunqiu (Excerpts)" },
            { "회남자 강독본", "Huainanzi (Lecture Copy)" },
            { "설원 초록본", "Garden of Stories (Excerpts)" },
            { "신서 주석 사본", "New Writings (Commentary Copy)" },
            { "염철론 사본", "Discourses on Salt and Iron (Copy)" },
            { "백호통 강독본", "Baihu Tong (Lecture Copy)" },
            { "풍속통의 초록본", "Fengsu Tongyi (Excerpts)" },
            { "논형 주석 사본", "Lunheng (Commentary Copy)" },
            { "잠부론 사본", "Qianfu Lun (Copy)" },
            { "신감 강독본", "Shenjian (Lecture Copy)" },
            { "중론 초록본", "Zhonglun (Excerpts)" },
            { "인물지 주석 사본", "Renwuzhi (Commentary Copy)" },
            { "효경 강독본", "Classic of Filial Piety (Lecture Copy)" },
            { "대학 초록본", "Great Learning (Excerpts)" },
            { "중용 주석 사본", "Doctrine of the Mean (Commentary Copy)" },
            { "이아 초록본", "Erya (Excerpts)" },
            { "방언 사본", "Fangyan (Copy)" },
            { "설문해자 초록본", "Shuowen Jiezi (Excerpts)" },
            { "급취편 사본", "Jijiu Pian (Copy)" },
            { "황제내경 강독본", "Huangdi Neijing (Lecture Copy)" },
            { "신농본초경 초록본", "Shennong Bencao Jing (Excerpts)" }
        };

        private static uint BookTitleHash(string officerId, int index)
        {
            uint h = 2166136261u;
            string key = (officerId ?? "") + "|" + index;
            foreach (char c in key)
            {
                h ^= c;
                h *= 16777619u;
            }
            return h;
        }

        /// <summary>장수가 소지한 일반 책 이름 목록(구입 순서).</summary>
        // Older saves contain counts only. Reconstruct their original title order once.
        public static Dictionary<int,int> Library(GameState s,string id)
        {
            if(s.BookPrices.TryGetValue(id,out var shelf))return shelf;
            shelf=new Dictionary<int,int>();
            var order=new List<int>();
            for(int i=0;i<BookCap;i++)order.Add(i);
            order.Sort((a,b)=>BookTitleHash(id,a).CompareTo(BookTitleHash(id,b)));
            for(int i=0;i<Math.Min(BookCap,BooksOf(s,id));i++)shelf.Add(order[i],BookCost(i));
            return s.BookPrices[id]=shelf;
        }

        public static string Title(int index)=>GeneralBookTitles[index,L.IsEnglish?1:0];

        public static List<string> BookTitlesOf(GameState s,string officerId)
        {
            var list=new List<string>();
            foreach(int i in Library(s,officerId).Keys)list.Add(Title(i));
            return list;
        }

        public static bool ReadThisMonth(GameState s,string id)=>
            s.LastReading.TryGetValue(id,out int last) && last==s.TurnCount;

        public static int ReadBook(GameState s,string id)
        {
            if(BooksOf(s,id)==0 || ReadThisMonth(s,id) || s.DeadOfficers.Contains(id) ||
                s.PrisonerOf.ContainsKey(id))return 0;
            int before=EconomyUnits.StaminaOf(s,id);
            TavernAccount.Recover(s,id,EconomyUnits.CommandStaminaCost);
            int gain=EconomyUnits.StaminaOf(s,id)-before;
            if(gain>0)s.LastReading[id]=s.TurnCount;
            return gain;
        }

        // Resolve offscreen visits before AI orders, while the recovered stamina can still be used.
        public static void RemoteReading(GameState s,Random rng)
        {
            var player=s.PlayerOfficer??s.RulerOf(s.PlayerFactionId);
            string here=null;
            if(player!=null)s.OfficerCity.TryGetValue(player.id,out here);
            foreach(var entry in s.OfficerCity){
                string id=entry.Key;
                if(entry.Value==here || id==player?.id || s.DeadOfficers.Contains(id) ||
                    s.PrisonerOf.ContainsKey(id)||s.IsOfficerAway(id)||ReadThisMonth(s,id) ||
                    EconomyUnits.StaminaOf(s,id)>=100 || !s.Data.OfficerById.TryGetValue(id,out var o))continue;
                if(rng.Next(100)>=VenueAppearanceChance(s,o,"academy"))continue;
                int count=BooksOf(s,id);
                if(count<BookCap && s.PersonalGoldOf(id)>=BookCost(count)+50)BuyBook(s,id);
                ReadBook(s,id);
            }
        }

        public const int ShiftPay=15;

        // Track settled losses rather than stakes. A win offsets other expenses this month.
        public static void RecordExpense(GameState s,string id,int net)
        {
            if(net==0 || string.IsNullOrEmpty(id) || id==(s.PlayerOfficer??s.RulerOf(s.PlayerFactionId))?.id)return;
            s.VenueSpending.TryGetValue(id,out int old);
            s.VenueSpending[id]=(int)Math.Max(int.MinValue,Math.Min(int.MaxValue,(long)old+net));
        }

        // Take the low-cash snapshot before payroll. Purchasing books during payroll
        // counts towards the next month, never twice towards this one.
        public static List<string> ShiftApplicants(GameState s)
        {
            var ids=new List<string>();
            foreach(var pair in s.VenueSpending)
                if(pair.Value>=25 || (pair.Value>=10 && s.PersonalGoldOf(pair.Key)<=30))
                    ids.Add(pair.Key);
            s.VenueSpending.Clear();
            ids.Sort((a,b)=>{
                int balance=s.PersonalGoldOf(a).CompareTo(s.PersonalGoldOf(b));
                return balance!=0?balance:string.CompareOrdinal(a,b);
            });
            return ids;
        }

        public static void WorkShifts(GameState s,List<string> applicants)
        {
            s.FacilityShifts.Clear();
            var filled=new Dictionary<(string city,ShiftSite site),int>();
            var player=s.PlayerOfficer??s.RulerOf(s.PlayerFactionId);
            foreach(string id in applicants){
                if(id==player?.id || s.DeadOfficers.Contains(id) || s.PrisonerOf.ContainsKey(id) ||
                    s.IsOfficerAway(id) || s.Travelling(id) || EconomyUnits.IllnessOf(s,id)>0 ||
                    EconomyUnits.StaminaOf(s,id)<EconomyUnits.CommandStaminaCost ||
                    !s.Data.OfficerById.TryGetValue(id,out var o) ||
                    !s.OfficerCity.TryGetValue(id,out var location) || !s.Cities.TryGetValue(location,out var city) ||
                    city.OwnerFactionId=="Neutral" || city.StoredGold<ShiftPay || s.PersonalGoldOf(id)>int.MaxValue-ShiftPay ||
                    (!IsFreeOfficer(s,id) && s.OfficerFaction[id]!=city.OwnerFactionId))continue;

                ShiftSite job=ShiftSite.None;
                float best=float.MinValue,gain=0;
                void Offer(ShiftSite site,int skill,float value,int cap){
                    if(value>=cap)return;
                    filled.TryGetValue((location,site),out int workers);
                    if(workers>=(site==ShiftSite.Wall?4:1))return;
                    float score=skill+(cap-value)*.6f;
                    if(score<=best)return;
                    best=score;
                    job=site;
                    gain=Math.Min(cap-value,skill>=85?3:2);
                }
                Offer(ShiftSite.Farm,s.EffectiveStat(o,"politics"),city.Cultivation,EconomyUnits.CultivationManualCap);
                Offer(ShiftSite.Barracks,s.EffectiveMight(o),city.Training,EconomyUnits.TrainingManualCap);
                Offer(ShiftSite.Market,s.EffectiveIntelligence(o),city.Commerce,EconomyUnits.CommerceManualCap);
                int guard=(s.EffectiveStat(o,"leadership")+s.EffectiveMight(o))/2;
                Offer(ShiftSite.Wall,guard,city.Security,EconomyUnits.SecurityManualCap);
                if(job==ShiftSite.None)continue;
                filled.TryGetValue((location,job),out int count);
                filled[(location,job)]=count+1;
                if(job==ShiftSite.Farm)city.Cultivation+=(int)gain;
                else if(job==ShiftSite.Market)city.Commerce+=(int)gain;
                else if(job==ShiftSite.Wall)city.Security+=(int)gain;
                else city.Training+=gain;
                city.StoredGold-=ShiftPay;
                s.AddPersonalGold(id,ShiftPay);
                // A paid shift costs energy but leaves the normal order slot available.
                s.OfficerStamina[id]=EconomyUnits.StaminaOf(s,id)-EconomyUnits.CommandStaminaCost;
                var shift=new FacilityShift{officer=id,city=location,site=job,post=(GatePost)count,gain=gain};
                s.FacilityShifts.Add(shift);
                if(city.OwnerFactionId==s.PlayerFactionId)
                    s.AddLog($"{L.Name(city.Def)} · {L.Name(o)} {shift.Label} +{gain:0.##} · 일당 {ShiftPay}금 · 기력 -{EconomyUnits.CommandStaminaCost}");
            }
        }

        public static int GiftGain(int price)=>5+price/45;

        public static bool GiveBook(GameState s,string from,string to,int index,string rare=null)
        {
            if(string.IsNullOrEmpty(from)||string.IsNullOrEmpty(to)||from==to)return false;
            int price;
            if(rare!=null){
                var item=ItemById(rare);
                if(item==null || item.Kind!="book" || !Owns(s,from,rare) || Owns(s,to,rare))return false;
                if(!s.OfficerItems.TryGetValue(to,out var items))s.OfficerItems[to]=items=new HashSet<string>();
                s.OfficerItems[from].Remove(rare);
                items.Add(rare);
                price=item.Price;
            }else{
                var source=Library(s,from);
                var dest=Library(s,to);
                if(!source.TryGetValue(index,out price)||dest.ContainsKey(index))return false;
                source.Remove(index);
                dest.Add(index,price);
                s.OfficerBooks[from]=source.Count;
                s.OfficerBooks[to]=dest.Count;
            }
            AddAffinity(s,from,to,GiftGain(price));
            return true;
        }

        /// <summary>같은 일반 책을 보유한 문관끼리 만날 때의
        /// 기본 호감도 상승효과. 공통 책이 하나라도 있으면 +30이며,
        /// 여러 권 겹쳐도 중복 적용되지 않습니다.</summary>
        public const int SharedBookAffinityBonus = 30;

        /// <summary>두 장수가 공통으로 보유한 일반 책 이름 목록.
        /// 40종 전부 보유하면 상대의 모든 일반 책과 겹칩니다.</summary>
        public static List<string> SharedBookTitles(GameState s,
            string aId, string bId)
        {
            var shared = new List<string>();
            if (s == null || string.IsNullOrEmpty(aId) ||
                string.IsNullOrEmpty(bId) || aId == bId)
                return shared;
            Officer a, b;
            if (s.Data == null ||
                !s.Data.OfficerById.TryGetValue(aId, out a) ||
                !s.Data.OfficerById.TryGetValue(bId, out b))
                return shared;
            // 문관 성향(지력/정치 우세 또는 문무겸비)끼리만 적용
            if (MartialLean(s, a) > 5 || MartialLean(s, b) > 5)
                return shared;
            var bTitles = new HashSet<string>(
                BookTitlesOf(s, bId));
            foreach (string title in BookTitlesOf(s, aId))
                if (bTitles.Contains(title)) shared.Add(title);
            return shared;
        }

        public static int SharedBookBonus(GameState s,
            string aId, string bId)
        {
            return SharedBookTitles(s, aId, bId).Count > 0
                ? SharedBookAffinityBonus : 0;
        }

        /// <summary>공통 책 보너스를 포함한 실효 호감도.
        /// 서원 만남·대화·등용 판정에 사용합니다.</summary>
        public static int EffectiveAffinity(GameState s,
            string aId, string bId)
        {
            return Affinity(s, aId, bId) +
                SharedBookBonus(s, aId, bId);
        }

        /// <summary>다음에 서원에서 살 일반 책 이름. 상한이면 빈 문자열.</summary>
        public static string NextBookTitle(GameState s,
            string officerId)
        {
            int i=NextVolume(s,officerId);
            return i<0?"":Title(i);
        }

        static int NextVolume(GameState s,string id)
        {
            var shelf=Library(s,id);
            int best=-1;
            for(int i=0;i<BookCap;i++)
                if(!shelf.ContainsKey(i)&&(best<0||BookTitleHash(id,i)<BookTitleHash(id,best)))best=i;
            return best;
        }

        static void Acquire(GameState s,string id,int index,int cost)
        {
            var shelf=Library(s,id);
            shelf.Add(index,cost);
            s.OfficerBooks[id]=shelf.Count;
            s.AddExp(id,"intelligence",Math.Max(1,cost/10));
        }

        public static int MartialLean(GameState s, Officer o)
        {
            if (o == null) return 0;
            int martial = Math.Max(s.EffectiveStat(o, "might"),
                s.EffectiveStat(o, "leadership"));
            int civil = Math.Max(s.EffectiveStat(o, "intelligence"),
                s.EffectiveStat(o, "politics"));
            return martial - civil;
        }

        /// <summary>출몰 장소 성향: 무장(무력 우세)은 술집,
        /// 문관(지력 우세)은 서원에 자주 나타납니다.</summary>
        public static string PreferredVenue(GameState s, Officer o)
        {
            int lean = s.EffectiveStat(o,"might")-s.EffectiveStat(o,"intelligence");
            return lean > 0 ? "tavern" : lean < 0 ? "academy" : "both";
        }

        /// <summary>해당 장소에 나타날 확률(%). 선호 장소 85,
        /// 반대 장소 25, 문무겸비는 양쪽 60입니다.</summary>
        public static int VenueAppearanceChance(GameState s,
            Officer o, string venue)
        {
            string pref = PreferredVenue(s, o);
            if (pref == "both") return 60;
            return pref == venue ? 85 : 25;
        }

        public static bool AppearsAtVenue(GameState s, Officer o,
            string venue)
        {
            if (o == null) return false;
            int h = Math.Abs((o.id + "|" + venue + "|" +
                s.TurnCount).GetHashCode()) % 100;
            return h < VenueAppearanceChance(s, o, venue);
        }

        /// <summary>서원에서 책 1권 구입(개인돈, 상한 40권).
        /// 가격은 권수가 오를수록 비싸지는 기존 규칙을 씁니다.</summary>
        public static string BuyBook(GameState s, string officerId,int index=-1)
        {
            Officer o;
            if (s == null || string.IsNullOrEmpty(officerId) ||
                s.Data == null ||
                !s.Data.OfficerById.TryGetValue(officerId, out o) ||
                s.DeadOfficers.Contains(officerId) ||
                s.PrisonerOf.ContainsKey(officerId) ||
                BooksOf(s, officerId) >= BookCap)
                return null;
            int cost = BookCost(BooksOf(s, officerId));
            if(index==-1)index=NextVolume(s,officerId);
            if(index<0||index>=BookCap||Library(s,officerId).ContainsKey(index))return null;
            string title=Title(index);
            if (!s.SpendPersonalGold(officerId, cost)) return null;
            RecordExpense(s,officerId,cost);
            Acquire(s,officerId,index,cost);
            s.OfficerLastActiveTurn[officerId] = s.TurnCount;
            string msg = L.F("log_buy_book", L.Name(o), title,
                BooksOf(s, officerId), cost);
            s.AddLog(msg);
            return msg;
        }

        /// <summary>개인돈 초과분을 사병/책에 자동 지출합니다.</summary>
        public static void AutoSpendPersonalGold(GameState s,
            string officerId)
        {
            Officer o;
            if (s == null || string.IsNullOrEmpty(officerId) ||
                s.Data == null ||
                !s.Data.OfficerById.TryGetValue(officerId, out o) ||
                s.DeadOfficers.Contains(officerId) ||
                s.PrisonerOf.ContainsKey(officerId))
                return;
            bool isPlayer = officerId == s.PlayerOfficerId ||
                (s.PlayerFaction != null &&
                 officerId == s.PlayerFaction.RulerOfficerId);
            int reserve = isPlayer ? 200 : 80;
            int excess = s.PersonalGoldOf(officerId) - reserve;
            if (excess <= 0) return;
            int budget = excess * (isPlayer ? 60 : 80) / 100;
            if (budget <= 0) return;
            int lean = MartialLean(s, o);
            int troopBudget = lean > 5 ? budget
                : lean < -5 ? 0 : budget / 2;
            int bookBudget = budget - troopBudget;
            // 무관: 사병 모집 (개인돈 1당 3명). 자동 모집은
            // 녹봉으로 유지 가능한 규모까지만 채웁니다. 그 이상은
            // 수동 모집으로만 가능하고 급여와 식비가 늘어납니다.
            if (troopBudget > 0)
            {
                int autoTarget = Math.Min(PrivateTroopCap(s, o),
                    SustainablePrivateTroops(
                        EconomyUnits.SalaryOf(s, officerId)));
                int room = autoTarget -
                    PrivateTroopsOf(s, officerId);
                int gain = Math.Min(room, troopBudget * 3);
                if (gain > 0)
                {
                    int cost = (gain + 2) / 3;
                    if (s.SpendPersonalGold(officerId, cost))
                        s.OfficerPrivateTroops[officerId] =
                            PrivateTroopsOf(s, officerId) + gain;
                    else
                        bookBudget += troopBudget;
                }
                else bookBudget += troopBudget;
            }
            // 문관: 책 구입 (권수 오를수록 비싸짐, 상한 40권)
            while (bookBudget > 0 && BooksOf(s, officerId) < BookCap)
            {
                int cost = BookCost(BooksOf(s, officerId));
                if (cost > bookBudget) break;
                if (!s.SpendPersonalGold(officerId, cost)) break;
                RecordExpense(s,officerId,cost);
                Acquire(s,officerId,NextVolume(s,officerId),cost);
                bookBudget -= cost;
            }
        }

        /// <summary>사병 재도전 가능 여부 (직접 플레이 보너스 기회).</summary>
        public static bool CanRetryWithPrivateTroops(GameState s,
            string officerId)
        {
            return PrivateTroopsOf(s, officerId) >= RetryTroopCost;
        }

        /// <summary>사병 100명을 소모해 재도전 기회를 씁니다.</summary>
        public static bool ConsumeRetryTroops(GameState s,
            string officerId)
        {
            if (!CanRetryWithPrivateTroops(s, officerId))
                return false;
            s.OfficerPrivateTroops[officerId] =
                PrivateTroopsOf(s, officerId) - RetryTroopCost;
            return true;
        }

        private static List<Officer> OfficersPresent(GameState s,
            string cityId, string factionId, string excludeId)
        {
            var list = new List<Officer>();
            if (s == null || string.IsNullOrEmpty(cityId)) return list;
            foreach (Officer o in s.OfficersIn(cityId))
            {
                if (o.id == excludeId) continue;
                string f;
                bool hasFaction = s.OfficerFaction.TryGetValue(o.id,
                    out f) && !string.IsNullOrEmpty(f);
                if (!string.IsNullOrEmpty(factionId) &&
                    (!hasFaction || f != factionId)) continue;
                list.Add(o);
            }
            return list;
        }

        /// <summary>현재 취기 단계 0~3 (턴이 지나면 1씩 감소).</summary>
        public static int DrunkLevel(GameState s, string officerId)
        {
            int encoded;
            if (s == null || string.IsNullOrEmpty(officerId) ||
                !s.OfficerDrunk.TryGetValue(officerId, out encoded))
                return 0;
            int level = encoded % 10;
            int turn = encoded / 10;
            return Math.Max(0, Math.Min(3,
                level - Math.Max(0, s.TurnCount - turn)));
        }

        public static int AddDrunk(GameState s, string officerId,
            int amount)
        {
            if (s == null || string.IsNullOrEmpty(officerId))
                return 0;
            int level = Math.Max(0, Math.Min(3,
                DrunkLevel(s, officerId) + amount));
            s.OfficerDrunk[officerId] = level + s.TurnCount * 10;
            return level;
        }

        /// <summary>취기 판단력 하락분 (단계당 지력 -12 상당).</summary>
        public static int DrunkIntelPenalty(GameState s,
            string officerId)
        {
            return DrunkLevel(s, officerId) * 12;
        }

        // 무장은 술을 자기가 사든 상대가 사든 함께 마시면
        // 호감도 +10. 같은 장수 쌍은 한 달에 한 번만 반영합니다.
        public const int MartialDrinkAffinityBonus = 10;
        public static int LastDrinkAffinityGain;

        public static bool IsMartialOfficer(GameState s, Officer o)
        {
            return o != null && MartialLean(s, o) > 5;
        }

        /// <summary>함께 술 마신 호감도 반영. 무장이 한쪽이라도
        /// 있으면 +10, 아니면 기본값. 같은 쌍은 월 1회만 오르고
        /// 그 달 반복 구매는 취기만 오릅니다.</summary>
        public static int AddDrinkAffinity(GameState s,
            string hostId, string targetId, int baseGain)
        {
            LastDrinkAffinityGain = 0;
            if (s == null || string.IsNullOrEmpty(hostId) ||
                string.IsNullOrEmpty(targetId) || hostId == targetId)
                return 0;
            string key = PairKey(hostId, targetId);
            int last;
            if (s.PairDrinkAffinityLastTurn.TryGetValue(key, out last) &&
                last >= s.TurnCount)
                return 0;
            Officer host, target;
            bool martial = s.Data != null &&
                ((s.Data.OfficerById.TryGetValue(hostId, out host) &&
                  IsMartialOfficer(s, host)) ||
                 (s.Data.OfficerById.TryGetValue(targetId, out target) &&
                  IsMartialOfficer(s, target)));
            int gain = martial ? MartialDrinkAffinityBonus : baseGain;
            AddAffinity(s, hostId, targetId, gain);
            s.PairDrinkAffinityLastTurn[key] = s.TurnCount;
            LastDrinkAffinityGain = gain;
            return gain;
        }

        /// <summary>
        /// 방문 중인 장수에게 술 한 잔 사기(개인돈 10, 취기 +1).
        /// 무장과 함께 마시면 호감도 +10(쌍별 월 1회), 아니면 +6.
        /// 취기 2단계부터 판단력이 떨어져 도박 대결·담보 같은
        /// 무리한 단계에 들어갈 수 있습니다.
        /// </summary>
        public static int BuyDrinkFor(GameState s, string hostId,
            string targetId)
        {
            LastDrinkAffinityGain = 0;
            if (s == null || string.IsNullOrEmpty(hostId) ||
                string.IsNullOrEmpty(targetId) ||
                !s.SpendPersonalGold(hostId, 10)) return -1;
            RecordExpense(s,hostId,10);
            AddDrinkAffinity(s, hostId, targetId, 6);
            return AddDrunk(s, targetId, 1);
        }

        /// <summary>연회 비용(규모 0~2, 손님 수 비례).</summary>
        public static int BanquetCost(int tier, int guestCount)
        {
            if (tier < 0 || tier >= BanquetBaseCosts.Length) return 0;
            return BanquetBaseCosts[tier] +
                   Math.Max(0, guestCount) * BanquetGuestCosts[tier];
        }

        public static int BanquetCooldownLeft(GameState s, string hostId)
        {
            int last;
            if (s == null || string.IsNullOrEmpty(hostId) ||
                !s.OfficerLastBanquetTurn.TryGetValue(hostId, out last))
                return 0;
            return Math.Max(0, last + 3 - s.TurnCount);
        }

        /// <summary>연회 손님 후보: 같은 도시 같은 세력 장수(충성 낮은 순, 최대 12명).</summary>
        public static List<Officer> BanquetGuests(GameState s,
            string hostId, string cityId)
        {
            string factionId;
            if (s == null || string.IsNullOrEmpty(hostId) ||
                !s.OfficerFaction.TryGetValue(hostId, out factionId))
                return new List<Officer>();
            var guests = OfficersPresent(s, cityId, factionId, hostId);
            guests.Sort((a, b) =>
                s.LoyaltyOf(a.id).CompareTo(s.LoyaltyOf(b.id)));
            if (guests.Count > 12)
                guests.RemoveRange(12, guests.Count - 12);
            return guests;
        }

        /// <summary>
        /// 연회 개최(규모 0~2): 같은 세력 장수들의 친밀도/충성도를
        /// 한 번에 올립니다. 규모가 클수록 비용과 효과가 크고, 군주가
        /// 주최하면 충성도가 1 더 오릅니다. 도시 민심과 주최자 공적·
        /// 매력 경험치도 소폭 오릅니다. 주최 쿨다운 3개월.
        /// </summary>
        public static string HoldBanquet(GameState s, string hostId,
            string cityId, int tier, List<Officer> attendees = null)
        {
            Officer host;
            CityState cs;
            string factionId;
            if (s == null || tier < 0 || tier >= BanquetBaseCosts.Length ||
                string.IsNullOrEmpty(hostId) || s.Data == null ||
                !s.Data.OfficerById.TryGetValue(hostId, out host) ||
                (!s.OfficerFaction.TryGetValue(hostId, out factionId) && attendees == null) ||
                !s.Cities.TryGetValue(cityId ?? "", out cs))
                return null;
            TavernAccount account = attendees == null ? null : TavernAccount.Get(s,cs);
            bool free = account != null && account.FreeFeast(s,hostId);
            if (!free && BanquetCooldownLeft(s,hostId) > 0) return null;
            var guests = attendees ?? BanquetGuests(s, hostId, cityId);
            if (guests.Count == 0) return null;
            int cost = free ? 0 : BanquetCost(tier, guests.Count);
            if (cost > 0 && !s.SpendPersonalGold(hostId, cost)) return null;
            RecordExpense(s,hostId,cost);
            if (free) account.FeastMonth = TavernAccount.Month(s);
            if (attendees != null) TavernAccount.Recover(s,hostId,20);
            int affinityGain = tier == 0 ? 6 : tier == 1 ? 10 : 16;
            int loyaltyGain = tier == 0 ? 2 : tier == 1 ? 4 : 7;
            FactionState faction;
            if (factionId != null && s.Factions.TryGetValue(factionId, out faction) &&
                faction.RulerOfficerId == hostId)
                loyaltyGain += 1;
            foreach (Officer guest in guests)
            {
                AddAffinity(s, hostId, guest.id, affinityGain);
                if (attendees != null) TavernAccount.Recover(s,guest.id,20);
                if (s.OfficerFaction.TryGetValue(guest.id, out string guestFaction) &&
                    guestFaction == factionId) s.AddLoyalty(guest.id, loyaltyGain);
            }
            cs.Morale = Math.Min(100, cs.Morale + tier + 1);
            s.AddMerit(hostId, tier == 0 ? 2 : tier == 1 ? 5 : 10);
            s.AddExp(hostId, "charm", tier == 0 ? 2 : tier == 1 ? 5 : 10);
            s.OfficerLastBanquetTurn[hostId] = s.TurnCount;
            s.OfficerLastActiveTurn[hostId] = s.TurnCount;
            string msg = L.F("log_banquet", L.Name(host),
                L.Name(cs.Def), guests.Count, cost, loyaltyGain);
            s.AddLog(msg);
            return msg;
        }

        /// <summary>
        /// 월말 개인돈 지출 수치 처리: 사병 유지비(인원 비례,
        /// 못 내면 부족분 비례 이탈)와 AI 장수의 사병 모집/연회.
        /// 명품 구입은 ProcessVisits의 기존 수치 처리를 따릅니다.
        /// </summary>
        public static void ProcessPersonalSpending(GameState s, Random rng)
        {
            if (s == null) return;
            if (rng == null) rng = new Random();
            foreach (string officerId in
                     new List<string>(s.OfficerPrivateTroops.Keys))
            {
                int troops = PrivateTroopsOf(s, officerId);
                if (troops <= 0) continue;
                int upkeep = PrivateTroopUpkeep(s,officerId,true);
                if (s.SpendPersonalGold(officerId, upkeep)) continue;
                int paid = s.PersonalGoldOf(officerId);
                if (paid > 0) s.SpendPersonalGold(officerId, paid);
                // 못 낸 비율만큼 이탈이 커집니다(최소 15%, 최대 50%).
                double shortfall = upkeep > 0
                    ? (double)(upkeep - paid) / upkeep : 0;
                double desertRate = Math.Min(0.50,
                    0.15 + shortfall * 0.35);
                int deserted = Math.Max(10,
                    (int)Math.Ceiling(troops * desertRate));
                s.OfficerPrivateTroops[officerId] =
                    Math.Max(0, troops - deserted);
            }
            foreach (KeyValuePair<string, string> kv in
                     new List<KeyValuePair<string, string>>(
                         s.OfficerFaction))
            {
                FactionState f;
                Officer o;
                string cityId;
                if (!s.Factions.TryGetValue(kv.Value, out f) ||
                    f.IsPlayer || !f.Alive ||
                    !s.Data.OfficerById.TryGetValue(kv.Key, out o) ||
                    !s.OfficerCity.TryGetValue(kv.Key, out cityId))
                    continue;
                int gold = s.PersonalGoldOf(kv.Key);
                double roll = rng.NextDouble();
                if (gold >= 250 && roll < 0.02 &&
                    PrivateTroopsOf(s, kv.Key) <
                        PrivateTroopCap(s, o) / 2)
                {
                    RecruitPrivateTroops(s, kv.Key,
                        gold >= 450 ? 1 : 0);
                }
                else if (gold >= 180 && roll < 0.035)
                {
                    // 연회로 같은 세력 장수 호감작 (손님 없으면 무효)
                    HoldBanquet(s, kv.Key, cityId, gold >= 500 ? 1 : 0);
                }
            }
        }

        /// <summary>
        /// 재야 장수 월말 수치 처리: 개인돈이 쌓이면 사병을 모집하고,
        /// 사병이 충분하면 빈도시를 거점으로 거병할 수 있습니다.
        /// 거병은 민병대와 전투를 거쳐야 하며 실패하면 사병을 잃습니다.
        /// </summary>
        public static void ProcessFreeOfficerBanners(GameState s,
            Random rng)
        {
            if (s == null || rng == null) return;
            foreach (Officer o in s.FreeOfficers())
            {
                if (o == null) continue;
                int gold = s.PersonalGoldOf(o.id);
                int privates = PrivateTroopsOf(s, o.id);
                // 재야 생활로 개인돈이 조금씩 쌓입니다.
                if (rng.NextDouble() < 0.25)
                    s.AddPersonalGold(o.id, 10 + rng.Next(21));
                if (gold >= 100 && rng.NextDouble() < 0.10 &&
                    privates < PrivateTroopCap(s, o))
                {
                    RecruitPrivateTroops(s, o.id,
                        gold >= 250 ? 2 : gold >= 100 ? 1 : 0);
                    privates = PrivateTroopsOf(s, o.id);
                }
                CityState target = s.BestRaiseBannerCity(o.id);
                if (target != null && rng.NextDouble() < 0.08)
                    s.RaiseBanner(o.id, target.Id, rng);
            }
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
            if (!string.IsNullOrEmpty(officer.free_home) && s.Cities.ContainsKey(officer.free_home))
                return officer.free_home;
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
            ProcessPersonalSpending(s, rng);
            ProcessFreeOfficerBanners(s, rng);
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
                var shop=MarketLocation(s,officerId);
                if(shop==null || !s.Cities.TryGetValue(shop,out var market))continue;
                foreach (ItemDef d in MarketStock(s,market))
                    // 명품 서적은 비싸고 희귀해 AI도 여유 자금이
                    // 크게 남을 때만 드물게 노립니다.
                    if (d.Price <= gold &&
                        (d.Kind != "book" ||
                         (gold >= d.Price + 500 &&
                          rng.NextDouble() < 0.1)))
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
                // 임무를 마친 뒤 주점에 한 번 들르는 것으로 표현합니다.
                double rr = rng.NextDouble();
                // 무장은 술집, 문관은 서원에 들르는 일이 잦습니다.
                string pref = PreferredVenue(s, o);
                string reason = pref == "tavern" && rr < 0.55
                    ? "tavern"
                    : pref == "academy" && rr < 0.55 ? "academy"
                    : rr < 0.30 ? "scout"
                    : rr < 0.55 ? "market"
                    : rr < 0.75 ? "errand"
                    : rr < 0.90 ? "messenger" : "passby";
                s.OfficerVisits.RemoveAll(v => v.OfficerId == o.id);
                s.OfficerVisits.Add(new OfficerVisit
                {
                    OfficerId = o.id,
                    CityId = target.Id,
                    Reason = reason,
                    // 체류 시간: 보통 다음 달까지, 가끔 한 달 더
                    ExpireTurn = s.TurnCount +
                        (rng.NextDouble() < 0.35 ? 2 : 1),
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
                    Reason = PreferredVenue(s, o) == "both"
                        ? "wander" : PreferredVenue(s, o),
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
                ? EffectiveAffinity(s, talkerId, officerId) : 0;
            int chance = s.RecruitChance(factionId, o, cost) + affinity;
            if (hasFaction)
                chance -= s.LoyaltyOf(officerId) / 2 + 20;
            chance = Math.Max(3, Math.Min(90, chance));
            f.Gold -= cost;
            if (rng.Next(100) < chance)
            {
                s.JoinFaction(officerId, factionId, 55, true);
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
                    Reason = PreferredVenue(s, found) == "both"
                        ? "wander" : PreferredVenue(s, found),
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