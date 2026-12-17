using System;
using System.Collections.Generic;
using System.Text;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    [Flags]
    public enum District { None=0, Farm=1, Market=2, Office=4, Barracks=8, All=15 }

    // The national treasury remains authoritative for purchases. Distribute external
    // changes by cumulative shares, so rounding never creates or destroys currency.
    public static class CityAccounts
    {
        public static int GoldIncome(GameState s, CityState c) =>
            c.OwnerFactionId=="Neutral" ? 0 : (int)(c.EffectiveIncome*s.CityIncomeMultiplier(c));

        public static int RiceIncome(CityState c) => c.OwnerFactionId=="Neutral" ? 0 :
            Math.Max(0,c.Cultivation*c.Def.importance*(200-c.WaterDamage)/200);

        static void Balance(List<CityState> cities,int total,bool grain)
        {
            long sum=0,weights=0;
            foreach(var c in cities)
            {
                sum+=grain?c.StoredRice:c.StoredGold;
                weights+=Math.Max(1,c.Def.importance);
            }
            if(sum==total) return;
            long cumulative=0,assigned=0;
            foreach(var c in cities)
            {
                int amount=grain?c.StoredRice:c.StoredGold;
                cumulative+=sum>total?amount:Math.Max(1,c.Def.importance);
                long next=sum>total?total*cumulative/sum:(total-sum)*cumulative/weights;
                int value=(int)(next-assigned)+(sum>total?0:amount);
                if(grain) c.StoredRice=value; else c.StoredGold=value;
                assigned=next;
            }
        }

        public static void Sync(GameState s,string owner)
        {
            if(owner=="Neutral" || !s.Factions.TryGetValue(owner,out var faction)) return;
            var cities=s.CitiesOf(owner);
            cities.Sort((a,b)=>string.CompareOrdinal(a.Id,b.Id));
            int rice=s.RiceStockOf(owner);
            foreach(var c in cities)
            {
                if(c.AccountOwner==owner) continue;
                c.StoredGold=0;
                if(c.AccountOwner==null) c.StoredRice=c.Cultivation*c.Def.importance*12+c.Troops/10;
                c.AccountOwner=owner;
            }
            Balance(cities,Math.Max(0,faction.Gold),false);
            Balance(cities,rice,true);
            faction.RiceDelta=0;
        }

        public static void SyncAll(GameState s)
        {
            foreach(var id in s.Factions.Keys) Sync(s,id);
        }
    }

    [Serializable]
    public class DistrictIntel
    {
        public string Owner,Target,CityId,Text;
        public int Turn,Expires,Month,Year;
        public District Areas;

        // Snapshots must never consult current enemy finances or personnel on replay.
        [Serializable]
        public class Entry
        {
            public string Name,Portrait,Family;
            public int Loyalty,Spouses,Children;
            public Entry(Officer o){
                Name=L.Name(o);
                Portrait=string.IsNullOrEmpty(o.portrait_id)?"Commercial/Portraits/"+o.id:
                    "Commercial/VirtualPortraits/"+o.portrait_id;
            }
        }
        public int Format,Gold,Rice,GoldFlow,RiceFlow,Cultivation,Commerce,Development,Morale,Security,Troops;
        public bool Palace;
        public float Training;
        public int[] Units;
        public List<Entry> Officers=new List<Entry>(),Free=new List<Entry>(),Prisoners=new List<Entry>();

        public static bool IsCapital(GameState s,CityState c) =>
            s.Factions.TryGetValue(c.OwnerFactionId,out var f) && f.Def!=null &&
            f.Def.capital_city_id==c.Id;

        public static int[] Formation(GameState s,CityState c)
        {
            var f=s.Factions[c.OwnerFactionId];
            var ratios=f.EffectiveUnitRatios??f.UnitRatios;
            var result=new int[EconomyUnits.UnitCount];
            double sum=0,partial=0;
            if(ratios!=null)
                for(int i=0;i<Math.Min(result.Length,ratios.Length);i++) sum+=Math.Max(0,ratios[i]);
            if(sum<=0){result[0]=c.Troops;return result;}
            int used=0;
            for(int i=0;i<result.Length;i++)
            {
                if(i<ratios.Length) partial+=Math.Max(0,ratios[i]);
                int next=(int)Math.Round(c.Troops*partial/sum);
                result[i]=next-used;
                used=next;
            }
            return result;
        }

        public static DistrictIntel Capture(GameState s,CityState c,string owner,District areas,int lifetime)
        {
            var report=new DistrictIntel {Format=1,Owner=owner,Target=c.OwnerFactionId,CityId=c.Id,
                Areas=areas,Turn=s.TurnCount,Expires=s.TurnCount+lifetime,Year=s.Year,Month=s.Month};
            if((areas&District.Farm)!=0)report.Cultivation=c.Cultivation;
            if((areas&District.Market)!=0)report.Commerce=c.Commerce;
            if((areas&(District.Farm|District.Office))!=0)report.RiceFlow=CityAccounts.RiceIncome(c);
            if((areas&(District.Market|District.Office))!=0)report.GoldFlow=CityAccounts.GoldIncome(s,c);
            var b=new StringBuilder();
            bool en=L.IsEnglish;
            if((areas&District.Farm)!=0)
                b.AppendLine((en?"Farms · cultivation ":"농업 · 개간도 ")+c.Cultivation+
                    (en?"   Monthly rice +":"   월 쌀 생산 +")+CityAccounts.RiceIncome(c));
            if((areas&District.Market)!=0)
                b.AppendLine((en?"Market · commerce ":"상가 · 상업도 ")+c.Commerce+
                    (en?"   Monthly gold +":"   월 금 수입 +")+CityAccounts.GoldIncome(s,c));
            if((areas&District.Office)!=0)
            {
                CityAccounts.Sync(s,c.OwnerFactionId);
                report.Palace=IsCapital(s,c);
                report.Gold=c.StoredGold;report.Rice=c.StoredRice;report.Security=c.Security;
                report.Development=c.Development;report.Morale=c.Morale;
                b.AppendLine(IsCapital(s,c)?(en?"Palace":"궁전 장부"):(en?"Office":"관청 장부"));
                b.AppendLine((en?"Gold ":"금 ")+c.StoredGold+" (+"+CityAccounts.GoldIncome(s,c)+
                    (en?"/mo)    Rice ":"/월)    쌀 ")+c.StoredRice+" (+"+CityAccounts.RiceIncome(c)+(en?"/mo)":"/월)"));
                b.AppendLine(en?"Officers · loyalty · family":"소속 장수 · 충성심 · 가족관계");
                int count=0;
                foreach(var o in s.OfficersIn(c.Id))
                {
                    if(!s.OfficerFaction.TryGetValue(o.id,out var side) || side!=c.OwnerFactionId ||
                        s.PrisonerOf.ContainsKey(o.id) || s.DeadOfficers.Contains(o.id)) continue;
                    string family=MarriageSystem.SummaryFor(s,o.id);
                    report.Officers.Add(new Entry(o){Loyalty=s.LoyaltyOf(o.id),Family=family,
                        Spouses=MarriageSystem.SpousesOf(s,o.id).Count,Children=MarriageSystem.ChildrenOf(s,o.id)});
                    b.AppendLine(L.Name(o)+" · "+s.LoyaltyOf(o.id)+" · "+
                        (string.IsNullOrEmpty(family)?(en?"No family record":"가족 기록 없음"):family));
                    count++;
                }
                if(count==0) b.AppendLine("—");
                var free=new List<string>();
                var prisoners=new List<string>();
                foreach(var o in s.Data.Officers)
                {
                    if(s.DeadOfficers.Contains(o.id)) continue;
                    if(s.PrisonerOf.ContainsKey(o.id))
                    {
                        if(s.PrisonerCity.TryGetValue(o.id,out var jail) && jail==c.Id){ prisoners.Add(L.Name(o));report.Prisoners.Add(new Entry(o)); }
                        continue;
                    }
                    if(!OfficerLife.IsFreeOfficer(s,o.id) || o.birth>s.Year ||
                        (o.death>0 && o.death<s.Year) || (o.birth>0 && s.Year-o.birth<15)) continue;
                    if(OfficerLife.HomeCityOf(s,o)==c.Id){ free.Add(L.Name(o));report.Free.Add(new Entry(o)); }
                }
                b.AppendLine((en?"Free officers · ":"재야 인물 · ")+(free.Count==0?"—":string.Join(", ",free)));
                b.AppendLine((en?"Prisoners · ":"수감 장수 · ")+(prisoners.Count==0?"—":string.Join(", ",prisoners)));
            }
            if((areas&District.Barracks)!=0)
            {
                b.AppendLine((en?"Barracks · troops ":"병영 · 주둔 병력 ")+c.Troops+
                    (en?"   Training ":"   훈련도 ")+Math.Round(c.Training,1));
                report.Troops=c.Troops;report.Training=c.Training;
                var counts=report.Units=Formation(s,c);
                for(int i=0;i<counts.Length;i++)
                    b.AppendLine(L.Get(EconomyUnits.UnitKeys[i])+"   "+counts[i]+
                        " ("+Math.Round(counts[i]*100.0/Math.Max(1,c.Troops),1)+"%)");
            }
            report.Text=b.ToString();
            return report;
        }

        public static void Record(GameState s,CityState c,string owner,District areas,int level)
        {
            if(areas==District.None || level<=0) return;
            var report=Capture(s,c,owner,areas,level+2);
            s.DistrictReports.RemoveAll(r=>r.Expires<=s.TurnCount ||
                (r.Owner==owner && r.CityId==c.Id && (r.Areas & areas)==r.Areas));
            s.DistrictReports.Add(report);
        }
    }
}
