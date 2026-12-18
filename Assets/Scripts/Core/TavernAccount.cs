using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    [Serializable]
    public sealed class TavernBond
    {
        public string OfficerId;
        public int Affinity, DancerAffinity;
        public bool DancerNext;
        public int Score(TavernStaffMember m) => m.Role=="dancer" ? DancerAffinity : Affinity;
        public bool Invited;
        public long MachineNet;
    }

    [Serializable]
    public sealed class TavernAccount
    {
        public string CityId;
        public long Cash;
        public const int CoinsPerIngot = 100;
        public string ManagerRival;
        public int ManagerStake,ManagerRounds;
        public bool ManagerWheel;
        public bool Challenged=>!string.IsNullOrEmpty(ManagerRival);
        public string Address(string id,string line)=>Owned && Owner==id?"주인님, "+line:line;

        public bool Eligible(CityState city,string id)
        {
            return !Owned && !Pledged && !Challenged && Bond(id).MachineNet>=Price(city)/2;
        }

        public bool StartChallenge(CityState city,string id,bool wheel=false)
        {
            if(city.Id!=CityId || !Eligible(city,id))return false;
            ManagerRival=id;
            ManagerWheel=wheel;
            Cash=Price(city)/2;
            ManagerStake=Limit(city);
            ManagerRounds=0;
            return true;
        }

        public bool FinishChallenge(string id,int remaining)
        {
            if(!Challenged || ManagerRival!=id || (Cash>0 && remaining>0))return false;
            if(Cash==0)Owner=id;
            ManagerRival=null;
            ManagerWheel=false;
            ManagerStake=ManagerRounds=0;
            Bond(id).MachineNet=0;
            return true;
        }

        public int DeedPrice;
        public int DeedLeft;
        public string Challenger;
        public string Owner;
        public int FeastMonth = -1;
        public string Joined;
        public int HostessNumber, DancerNumber, HostessFace;
        public const int StaffSeed = 1910000000;
        public List<TavernBond> Bonds = new List<TavernBond>();

        public bool Owned { get { return !string.IsNullOrEmpty(Owner); } }
        public bool Pledged { get { return DeedLeft > 0; } }

        public TavernAccount Copy()
        {
            var result = (TavernAccount)MemberwiseClone();
            result.Bonds = new List<TavernBond>();
            if (Bonds != null)
                foreach (var b in Bonds)
                    if (b != null) result.Bonds.Add(new TavernBond {
                        OfficerId = b.OfficerId, Affinity = b.Affinity, DancerAffinity=b.DancerAffinity, DancerNext=b.DancerNext, Invited = b.Invited, MachineNet=b.MachineNet });
            return result;
        }

        public TavernBond Bond(string id)
        {
            var bond = Bonds.Find(x => x.OfficerId == id);
            if (bond != null) return bond;
            bond = new TavernBond { OfficerId = id };
            Bonds.Add(bond);
            return bond;
        }

        public static int Month(GameState s) { return s.Year * 12 + s.Month; }

        public static int Tier(CityState city)
        {
            return city.Development >= 65 ? 2 : city.Development >= 50 ? 1 : 0;
        }

        public static int Price(CityState city)
        {
            return Tier(city) == 2 ? 48000 : Tier(city) == 1 ? 24000 : 12000;
        }

        public static bool Capital(GameState s, CityState city)
        {
            return CityAccounts.Capital(s,city.OwnerFactionId)==city;
        }

        public static int Limit(CityState city)
        {
            return Tier(city) == 2 ? 500 : Tier(city) == 1 ? 200 : 50;
        }

        public static TavernAccount Get(GameState s, CityState city)
        {
            TavernAccount a;
            if (s.Taverns.TryGetValue(city.Id, out a)) return a;
            int tax = (int)(city.EffectiveIncome * s.CityIncomeMultiplier(city));
            a = new TavernAccount
            {
                CityId = city.Id,
                Cash = Math.Max(1,tax / 3) * (long)CoinsPerIngot
            };
            s.Taverns.Add(city.Id, a);
            return a;
        }

        public bool Buy(GameState s, string id)
        {
            if (Owned || Challenged || Pledged || string.IsNullOrEmpty(id) ||
                !s.Cities.TryGetValue(CityId,out CityState city) ||
                !s.SpendPersonalGold(id,Price(city))) return false;
            Owner = id;
            s.AddLog(L.Name(city.Def)+" 주점 매입 · "+Price(city)+"금화");
            return true;
        }

        public bool Pledge(string id, CityState city)
        {
            if (Owned || Challenged || Pledged || Cash != 0 || city.Id != CityId) return false;
            Challenger = id;
            DeedPrice = DeedLeft = Price(city);
            return true;
        }

        public bool CanPlay(string id)
        {
            return !Owned && !Challenged && (!Pledged || Challenger == id) && (Cash > 0 || Pledged);
        }

        // 현금 배당과 담보 지분은 서로 중복 지급하지 않는다.
        public int Settle(string id, int stake, long award)
        {
            if (!CanPlay(id) || stake <= 0 || award < 0)
                throw new InvalidOperationException("유효하지 않은 주점 정산");
            if (award <= stake)
            {
                Cash += stake - award;
                return (int)award;
            }
            long profit = award - stake;
            long paid = Math.Min(Cash, profit);
            Cash -= paid;
            if (Pledged)
            {
                DeedLeft -= (int)Math.Min(DeedLeft, profit - paid);
                if (DeedLeft == 0) Owner = id;
            }
            return stake + (int)paid;
        }

        public bool FreeFeast(GameState s, string id)
        {
            return Owner == id && FeastMonth != Month(s);
        }

        public static void Recover(GameState s, string id, int amount)
        {
            int cap = EconomyUnits.IllnessOf(s,id) >= 2 ? 60 : 100;
            int current = EconomyUnits.StaminaOf(s,id);
            s.OfficerStamina[id] = Math.Max(current, Math.Min(cap,current+amount));
        }

        public string Drink(GameState s, string id)
        {
            if (Owner != id && !s.SpendPersonalGold(id, 5)) return "술값 5금이 부족합니다.";
            if(Owner!=id)OfficerLife.RecordExpense(s,id,5);
            Recover(s,id,EconomyUnits.CommandStaminaCost);
            return "술 한 잔 · 현재 기력 " + EconomyUnits.StaminaOf(s,id);
        }

        public int RestCost(string id) { return Owner == id ? 0 : 20; }

        public string Rest(GameState s, string id)
        {
            var bond = Bond(id);
            if ((!string.IsNullOrEmpty(Joined) || !bond.Invited) && Owner != id)
                return "지금은 초대가 없습니다.";
            int cost = RestCost(id);
            if (cost > 0 && !s.SpendPersonalGold(id,cost)) return "휴식 비용이 부족합니다.";
            OfficerLife.RecordExpense(s,id,cost);
            if (s.OfficerIllness.ContainsKey(id))
                s.OfficerIllness[id] = Math.Max(0,EconomyUnits.IllnessOf(s,id)-1);
            Recover(s,id,30);
            bond.Invited = false;
            if (string.IsNullOrEmpty(Joined)) bond.Affinity = Math.Min(100,bond.Affinity+12);
            return "술과 안주를 함께했습니다. 기력 " + EconomyUnits.StaminaOf(s,id)
                + " · " + EconomyUnits.IllnessLabel(s,id) + " · 친밀도 " + bond.Affinity;
        }

        private int Seed
        {
            get
            {
                uint hash = 2166136261;
                foreach (char c in CityId) hash = unchecked((hash ^ c) * 16777619);
                return (int)(hash % 100000000);
            }
        }

        public CommonWomanProfile Profile(int variant = 0)
        {
            int seed = 1800000000 + Seed + variant * 1000000;
            var profile = CommonWomanProfile.Roll(new Random(seed));
            profile.FaceSeed = seed;
            return profile;
        }

        public string Hostess
        {
            get
            {
                const string first = "연소월설금옥유채혜미하향선진";
                const string last = "화란주희영향정린옥경연아진";
                return "" + first[Seed%first.Length] + last[Seed/first.Length%last.Length];
            }
        }

        public static int VisitPrice(TavernStaffMember m) => m.Role=="dancer" ? 20 : 10;
        public const int VisitGain = 12;

        bool Current(GameState s,TavernStaffMember m)
        {
            var active=OfficerLife.TavernStaffFor(s,CityId)[m.Role=="dancer" ? 1 : 0];
            return active.Role==m.Role && active.PortraitNumber==m.PortraitNumber;
        }

        public bool Visit(GameState s,string id,TavernStaffMember m)
        {
            if(!Current(s,m) || (Owner!=id && !s.SpendPersonalGold(id,VisitPrice(m))))return false;
            if(Owner!=id)OfficerLife.RecordExpense(s,id,VisitPrice(m));
            Recover(s,id,m.Role=="dancer"?100:EconomyUnits.CommandStaminaCost);
            var bond=Bond(id);
            int score=Math.Min(100,bond.Score(m)+VisitGain);
            if(m.Role=="dancer")bond.DancerAffinity=score;
            else bond.Affinity=score;
            return true;
        }

        public void ReplaceStaff(GameState s,bool dancer)
        {
            var pair=OfficerLife.TavernStaffFor(s,CityId);
            var used=new HashSet<int>{pair[0].PortraitNumber,pair[1].PortraitNumber};
            foreach(var sp in s.OfficerSpouses)used.Add(sp.FaceSeed-StaffSeed);
            foreach(var sv in s.OfficerServants)used.Add(sv.FaceSeed-StaffSeed);
            var choices=new List<int>();
            bool Eligible(int n) => dancer || OfficerLife.IsHostessFace(n);
            for(int n=1;n<=120;n++)if(Eligible(n) && !used.Contains(n))choices.Add(n);
            if(choices.Count==0)
                for(int n=1;n<=120;n++)
                    if(Eligible(n) && n!=pair[0].PortraitNumber && n!=pair[1].PortraitNumber)choices.Add(n);
            int next=choices[new Random(Guid.NewGuid().GetHashCode()).Next(choices.Count)];
            if(dancer)DancerNumber=next;
            else {HostessNumber=HostessFace=next;Joined=null;}
            foreach(var b in Bonds)
                if(dancer)b.DancerAffinity=0;
                else {b.Affinity=0;b.Invited=false;}
        }

        public string Invite(GameState s, string id, TavernStaffMember member,string rank)
        {
            if (!Current(s,member) || Bond(id).Score(member)<100)
                return "아직 함께하기로 뜻을 모으지 못했습니다.";
            if (rank == "primary" && MarriageSystem.HasPrimary(s,id)) return "이미 정실이 있습니다.";
            if (rank != "primary" && rank != "secondary" && rank != "servant") return "";
            if (rank == "servant" && !OfficerLife.HasRoom(s,id)) return "자택의 하인 정원이 찼습니다.";
            bool marriage = rank != "servant";
            var city = s.Cities[CityId].Def;
            int seed=StaffSeed+member.PortraitNumber;
            var profile=CommonWomanProfile.Roll(new Random(seed));
            profile.FaceSeed=seed;
            int count=s.OfficerSpouses.Count+s.OfficerServants.Count;
            if (marriage)
                MarriageSystem.MarryCommon(s,id,"hostess",rank,member.NameKo,member.NameEn,
                    city.name_ko,city.name_en,profile);
            else
                MarriageSystem.TakeCommonAsServant(s,id,"hostess",member.NameKo,member.NameEn,
                    city.name_ko,city.name_en,profile);
            if(count==s.OfficerSpouses.Count+s.OfficerServants.Count)return "지금은 함께할 수 없습니다.";
            ReplaceStaff(s,member.Role=="dancer");
            string msg = member.Name + (marriage ? " · "+MarriageSystem.RankName(rank)+"로 인연을 맺었습니다." : "가 하녀로 일하기로 했습니다.");
            s.AddLog(msg);
            return msg;
        }
    }
}
