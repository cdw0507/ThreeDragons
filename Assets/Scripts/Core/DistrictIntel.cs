using System;
using System.Collections.Generic;
using System.Text;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    [Flags]
    public enum District { None=0, Farm=1, Market=2, Office=4, Barracks=8, All=15 }

    // National spending draws on the capital alone. Other warehouses stay local.
    public static class CityAccounts
    {
        public const int GoldScale = 50;
        public static int GoldIncome(GameState s, CityState c) =>
            c.OwnerFactionId=="Neutral" ? 0 : (int)(c.EffectiveIncome*s.CityIncomeMultiplier(c))*GoldScale;

        public static int RiceIncome(CityState c) => c.OwnerFactionId=="Neutral" ? 0 :
            Math.Max(0,c.Cultivation*c.Def.importance*(200-c.WaterDamage)/200);

        public static CityState Capital(GameState s,string owner)
        {
            if(string.IsNullOrEmpty(owner) || owner=="Neutral" ||
                !s.Factions.TryGetValue(owner,out var f) || f.Def==null)return null;
            if(s.Cities.TryGetValue(f.Def.capital_city_id??"",out var city) &&
                city.OwnerFactionId==owner)return city;
            // After a conquest, use the most important surviving city.
            CityState best=null;
            foreach(var c in s.Cities.Values)
                if(c.OwnerFactionId==owner && (best==null || c.Def.importance>best.Def.importance ||
                    (c.Def.importance==best.Def.importance && string.CompareOrdinal(c.Id,best.Id)<0)))best=c;
            return best;
        }

        public static int Tax(int income)=>Math.Max(0,income)/10;

        public static void Collect(GameState s,CityState c)
        {
            var capital=Capital(s,c.OwnerFactionId);
            if(capital==null)return;
            int gold=GoldIncome(s,c),rice=RiceIncome(c);
            if(c!=capital){
                int g=Tax(gold),r=Tax(rice);
                gold-=g;
                rice-=r;
                if(!s.RaidedTaxCaravans.Contains("lost|"+TaxCaravanSystem.TaxId(s,c))){
                    capital.StoredGold+=g;
                    capital.StoredRice+=r;
                }
            }
            c.StoredGold=Math.Max(0,c.StoredGold+gold-c.MonthlyUpkeep);
            c.StoredRice+=rice;
        }

        public static int Reserve(int months) =>
            months==3 || months==12 || months==24 ? months : 6;

        public static int GrainPrice(GameState s,CityState c)
        {
            int yield = RiceIncome(c)/Math.Max(1,c.Def.importance);
            int war = DiplomacyAdvisor.WarCount(s,c.OwnerFactionId)>0 ? 3 : 0;
            return Math.Max(5,Math.Min(20,10+(65-yield)/8+war));
        }

        static int SaleVolume(CityState c,int after)
        {
            int target=Reserve(c.ReserveMonths)*Math.Max(1,c.MonthlyRations);
            int extra=Math.Max(0,after-target);
            return (int)((Math.Min(extra,target)*3L+Math.Max(0,extra-target)*7L)/10);
        }

        // Provincial sales tax travels with the regular gold levy.
        public static int ProvincialSaleTax(GameState s,CityState c)
        {
            int harvest=RiceIncome(c);
            int sold=SaleVolume(c,c.StoredRice+harvest-Tax(harvest)-c.MonthlyRations);
            return sold==0 ? 0 : Tax(sold*GrainPrice(s,c));
        }

        // All provincial remittances must arrive before the capital trades.
        public static void TradeGrain(GameState s,CityState c)
        {
            c.GrainTrade=c.GrainGold=c.GrainTax=c.GrainShortage=c.GrainAid=0;
            var capital=Capital(s,c.OwnerFactionId);
            if(capital==null)return;
            int need=c.MonthlyRations;
            int price=GrainPrice(s,c);
            int after=c.StoredRice-need;
            if(after<3*need){
                int buy=Math.Min(3*need-after,c.StoredGold/price);
                c.GrainTrade=buy;
                c.GrainGold=-buy*price;
                after+=buy;
            }else{
                int sold=SaleVolume(c,after);
                after-=sold;
                c.GrainTrade=-sold;
                c.GrainGold=sold*price;
                if(c!=capital){
                    c.GrainTax=Tax(c.GrainGold);
                    if(!s.RaidedTaxCaravans.Contains("lost|"+TaxCaravanSystem.TaxId(s,c)))
                        capital.StoredGold+=c.GrainTax;
                }
            }
            c.StoredGold+=c.GrainGold-c.GrainTax;
            c.GrainShortage=Math.Max(0,-after);
            c.StoredRice=Math.Max(0,after);
        }

        // Fund missing meals only, after all cities have traded and remitted sales tax.
        public static void RelieveShortage(GameState s,CityState c)
        {
            if(c.GrainShortage<=0)return;
            var cap=Capital(s,c.OwnerFactionId);
            if(cap==null)return;
            if(cap!=c){
                int price=GrainPrice(s,c);
                int buy=Math.Min(c.GrainShortage,(cap.StoredGold+c.StoredGold)/price);
                int cost=buy*price;
                c.GrainAid=Math.Max(0,cost-c.StoredGold);
                cap.StoredGold-=c.GrainAid;
                c.StoredGold+=c.GrainAid-cost;
                c.GrainTrade+=buy;
                c.GrainGold-=cost;
                c.GrainShortage-=buy;
            }
            if(c.GrainShortage==0)return;
            int need=Math.Max(1,c.MonthlyRations);
            int lost=Math.Min(c.Troops,c.GrainShortage*6);
            c.Troops-=lost;
            c.Morale=Math.Max(0,c.Morale-(10*c.GrainShortage+need-1)/need);
            if(c.OwnerFactionId==s.PlayerFactionId)
                s.AddLog(L.Name(c.Def)+(L.IsEnglish?" · Grain shortage ":" · 군량 부족 ")+
                    c.GrainShortage+(L.IsEnglish?" · Troops -":" · 병력 -")+lost);
        }

        public static void Sync(GameState s,string owner)
        {
            var capital=Capital(s,owner);
            if(capital==null)return;
            var f=s.Factions[owner];
            if(f.Def.capital_city_id!=capital.Id)f.Def=f.Def.WithCapital(capital.Id);
            foreach(var c in s.CitiesOf(owner)){
                if(c.AccountOwner==null){
                    c.StoredRice=c.Cultivation*c.Def.importance*12+c.Troops/10;
                    if(c==capital)c.StoredGold=Math.Max(0,f.Gold);
                }
                c.AccountOwner=owner;
            }
            f.Ledger=s;
            capital.StoredRice=Math.Max(0,capital.StoredRice+f.RiceDelta);
            f.RiceDelta=0;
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
        public int ReserveMonths,Rations,GrainTrade,GrainGold,GrainTax,GrainShortage,GrainAid;
        public int Format,Gold,Rice,GoldFlow,RiceFlow,Cultivation,Commerce,Development,Morale,Security,Troops;
        public bool Palace;
        public float Training;
        public int[] Units;
        public List<Entry> Officers=new List<Entry>(),Free=new List<Entry>(),Prisoners=new List<Entry>();

        public static bool IsCapital(GameState s,CityState c) =>
            CityAccounts.Capital(s,c.OwnerFactionId)==c;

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
                report.ReserveMonths=c.ReserveMonths;
                report.Rations=c.MonthlyRations;
                report.GrainTrade=c.GrainTrade;
                report.GrainGold=c.GrainGold;
                report.GrainTax=c.GrainTax;
                report.GrainShortage=c.GrainShortage;
                report.GrainAid=c.GrainAid;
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
