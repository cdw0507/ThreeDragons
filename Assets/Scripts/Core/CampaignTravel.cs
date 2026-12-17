using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    [Serializable]
    public sealed class Journey
    {
        public string Owner,From,To,Officer;
        public int Troops,Speed,Distance,Done,Departure;
        public bool Manual,Reinforcement,Coordinated;
        public int RallyDays;
        public string[] Route;
        public bool Riding => Troops==0;
        public int TotalDays,Elapsed,Grain;
        public int Days => TotalDays>0?TotalDays-Elapsed:(Distance-Done+Speed-1)/Speed;
        public static int Rations(int troops,int days)=>(int)(((long)troops*days+99)/100);

        // Old saves already on the road retain their original arrival date.
        public float Position(GameState s,float fraction,out CampaignRoad road,out float progress)
        {
            float time=Elapsed+fraction;
            if(Coordinated && Route.Length==2)
                time=Math.Max(0f,time-(TotalDays-CampaignRoad.Get(s.Cities[From].Def,s.Cities[To].Def).Days(Speed)));
            float covered=0;
            for(int i=1;i<Route.Length;i++){
                road=CampaignRoad.Get(s.Cities[Route[i-1]].Def,s.Cities[Route[i]].Def);
                if(TotalDays==0){
                    float leg=GameState.Kilometres(s.Cities[Route[i-1]].Def,s.Cities[Route[i]].Def);
                    float old=Done+fraction*Speed-covered;
                    if(old<=leg||i==Route.Length-1){
                        progress=Math.Min(1,old/leg);
                        return covered+leg*progress;
                    }
                    covered+=leg;
                    continue;
                }
                int days=road.Days(Speed);
                if(time<=days||i==Route.Length-1){
                    progress=road.Progress(time,Speed);
                    return covered+road.km*progress;
                }
                time-=days;
                covered+=road.km;
            }
            throw new InvalidOperationException("Empty route");
        }
        public Journey Copy() => (Journey)MemberwiseClone();
    }

    public partial class GameState
    {
        public const int ArmyKmPerDay=20;
        public int Day=1;
        public readonly List<Journey> Journeys=new List<Journey>();
        public bool Travelling(string id) => !string.IsNullOrEmpty(id) &&
            Journeys.Exists(j=>j.Officer==id);

        public static int Kilometres(City a,City b)
        {
            const double r=Math.PI/180;
            double x=Math.Sin((a.latitude-b.latitude)*r/2);
            double y=Math.Sin((a.longitude-b.longitude)*r/2);
            double h=x*x+Math.Cos(a.latitude*r)*Math.Cos(b.latitude*r)*y*y;
            return Math.Max(1,(int)Math.Round(12742*Math.Asin(Math.Sqrt(Math.Min(1,h)))));
        }

        public int Provisions(CityState origin)
        {
            CityAccounts.Sync(this,origin.OwnerFactionId);
            return origin.StoredRice;
        }

        public bool Supplied(CityState from,CityState to,int count)
        {
            int need=Journey.Rations(count,CampaignRoad.Get(from.Def,to.Def).ArmyDays);
            return Provisions(from)>=need;
        }

        public Journey PlanAttack(string owner,string from,string to,int count,bool manual)
        {
            if(!Cities.TryGetValue(from,out var origin)||!Cities.TryGetValue(to,out var dest)||
                origin.OwnerFactionId!=owner || dest.OwnerFactionId==owner || AreAllied(owner,dest.OwnerFactionId) ||
                !AreAdjacent(from,to) || count<=0 || origin.Troops<count ||
                Journeys.Exists(j=>!j.Riding && j.From==from && j.Owner==owner))return null;
            var road=CampaignRoad.Get(origin.Def,dest.Def);
            if(!Supplied(origin,dest,count))return null;
            var order=new Journey{Owner=owner,From=from,To=to,Route=new[]{from,to},
                Troops=count,Speed=ArmyKmPerDay,Distance=road.km,TotalDays=road.ArmyDays,
                Departure=TurnCount+1,Manual=manual};
            Journeys.Add(order);
            if(owner==PlayerFactionId)AddLog($"{L.Name(origin.Def)} → {L.Name(dest.Def)} · 다음 달 1일 출진 · {order.Distance}km / {order.Days}일");
            return order;
        }

        // Only friendly roads are available for ordinary officer transfers.
        public Journey RidePlan(string officer,string to)
        {
            if(string.IsNullOrEmpty(officer)||IsOfficerAway(officer)||PrisonerOf.ContainsKey(officer)||
                !OfficerCity.TryGetValue(officer,out var from)||from==to||
                !OfficerFaction.TryGetValue(officer,out var owner)||owner!=PlayerFactionId||
                !Cities.ContainsKey(from)||!Cities.ContainsKey(to)||Cities[to].OwnerFactionId!=owner)return null;
            int speed=OfficerLife.HasHorse(this,officer)?90:60;
            var costs=new Dictionary<string,int>{{from,0}};
            var via=new Dictionary<string,string>();
            var visited=new HashSet<string>();
            while(true){
                string at=null;
                foreach(var entry in costs)
                    if(!visited.Contains(entry.Key)&&(at==null||entry.Value<costs[at]))at=entry.Key;
                if(at==null)return null;
                if(at==to)break;
                visited.Add(at);
                var origin=Cities[at].Def;
                if(origin.connections==null)continue;
                foreach(var edge in origin.connections){
                    if(!Cities.TryGetValue(edge.to,out var dest)||dest.OwnerFactionId!=owner)continue;
                    int d=costs[at]+CampaignRoad.Get(origin,dest.Def).Days(speed);
                    if(costs.TryGetValue(edge.to,out int old)&&old<=d)continue;
                    costs[edge.to]=d;
                    via[edge.to]=at;
                }
            }
            var route=new List<string>{to};
            while(route[route.Count-1]!=from)route.Add(via[route[route.Count-1]]);
            route.Reverse();
            int distance=0;
            for(int i=1;i<route.Count;i++)distance+=CampaignRoad.Get(Cities[route[i-1]].Def,Cities[route[i]].Def).km;
            return new Journey{Owner=owner,Officer=officer,From=from,To=to,Route=route.ToArray(),
                Distance=distance,Speed=speed,TotalDays=costs[to],Departure=TurnCount};
        }

        // A campaign can purchase missing provisions at the source price.
        // Leave treasury reserves for the next payroll and charge only at departure.
        public bool SupplyColumn(CityState source,int troops,int days,bool purchase)
        {
            int lack=Journey.Rations(troops,days)-source.StoredRice;
            if(lack<=0)return true;
            var capital=CityAccounts.Capital(this,source.OwnerFactionId);
            if(capital==null)return false;
            int price=CityAccounts.GrainPrice(this,source);
            int cost=lack*price;
            int local=source==capital ? 0 : Math.Min(source.StoredGold,cost);
            int reserve=2000+OfficerCountOf(source.OwnerFactionId)*150;
            if(cost-local>Math.Max(0,capital.StoredGold-reserve))return false;
            if(purchase){
                source.StoredGold-=local;
                capital.StoredGold-=cost-local;
                source.StoredRice+=lack;
            }
            return true;
        }

        public bool QueueColumn(CityState from,CityState to,int troops,int days,bool reinforce)
        {
            if(troops<=0 || troops>from.Troops || !AreAdjacent(from.Id,to.Id) ||
                (from.OwnerFactionId==to.OwnerFactionId)!=reinforce ||
                (!reinforce && AreAllied(from.OwnerFactionId,to.OwnerFactionId)) ||
                Journeys.Exists(j=>!j.Riding && j.From==from.Id))return false;
            var road=CampaignRoad.Get(from.Def,to.Def);
            days=Math.Max(days,road.ArmyDays);
            if(!SupplyColumn(from,troops,days,false))return false;
            Journeys.Add(new Journey{Owner=from.OwnerFactionId,From=from.Id,To=to.Id,
                Route=new[]{from.Id,to.Id},Troops=troops,Speed=ArmyKmPerDay,
                Distance=road.km,TotalDays=days,RallyDays=days,Departure=TurnCount+1,
                Reinforcement=reinforce,Coordinated=!reinforce});
            return true;
        }

        public void LaunchMarches()
        {
            foreach(var j in Journeys.ToArray()){
                if(j.Riding||j.Departure!=TurnCount)continue;
                var source=Cities[j.From];
                string target=Cities[j.To].OwnerFactionId;
                if(source.OwnerFactionId!=j.Owner||source.Troops<=0 ||
                    (j.Reinforcement ? target!=j.Owner : target==j.Owner||AreAllied(j.Owner,target))){
                    Journeys.Remove(j);
                    continue;
                }
                j.Troops=Math.Min(j.Troops,source.Troops);
                var road=CampaignRoad.Get(source.Def,Cities[j.To].Def);
                j.Distance=road.km;
                j.TotalDays=Math.Max(road.ArmyDays,j.RallyDays);
                j.Grain=Journey.Rations(j.Troops,j.TotalDays);
                if(Provisions(source)<j.Grain &&
                    (!(j.Reinforcement||j.Coordinated) || !SupplyColumn(source,j.Troops,j.TotalDays,true))){
                    Journeys.Remove(j);
                    if(j.Owner==PlayerFactionId)Alerts.Add($"{L.Name(source.Def)} 군량 부족으로 출진 취소");
                    continue;
                }
                source.StoredRice-=j.Grain;
                source.Troops-=j.Troops;
                if(!j.Reinforcement || OfficersIn(j.From).Count>1)
                    j.Officer=SpyDispatch.Commander(this,j.From,j.Owner,true,null,TurnCount*30+1)?.id;
                if(j.Officer!=null)OfficerCity.Remove(j.Officer);
            }
        }

        public void TravelDay(Random rng)
        {
            Day++;
            SpyDispatch.Resolve(this,TurnCount*SpyDispatch.MonthDays+Day,rng);
            foreach(var j in Journeys)
            {
                if(j.Departure>TurnCount||j.Done>=j.Distance)continue;
                if(j.TotalDays==0){j.Done=Math.Min(j.Distance,j.Done+j.Speed);continue;}
                j.Elapsed++;
                j.Grain-=Journey.Rations(j.Troops,j.Elapsed)-Journey.Rations(j.Troops,j.Elapsed-1);
                j.Done=j.Elapsed>=j.TotalDays?j.Distance:
                    Math.Min(j.Distance-1,(int)j.Position(this,0,out _,out _));
            }
        }

        public bool StartRide(Journey j)
        {
            if(j==null || !j.Riding || string.IsNullOrEmpty(j.Officer) || !OfficerCity.TryGetValue(j.Officer,out var at) ||
                at!=j.From || IsOfficerAway(j.Officer) || Cities[j.To].OwnerFactionId!=j.Owner)return false;
            Journeys.Add(j);
            OfficerCity.Remove(j.Officer);
            return true;
        }

        public Journey Arrived => Journeys.Find(j=>j.Departure<=TurnCount && j.Done>=j.Distance);
        public bool OnRoad => Journeys.Exists(j=>j.Departure<=TurnCount);
        public Officer Traveller(Journey j)
        {
            if(string.IsNullOrEmpty(j.Officer)||DeadOfficers.Contains(j.Officer)||PrisonerOf.ContainsKey(j.Officer)||
                !OfficerFaction.TryGetValue(j.Officer,out var owner)||owner!=j.Owner)return null;
            return Data.OfficerById.TryGetValue(j.Officer,out var o)?o:null;
        }

        public bool CanFight(Journey j) => !j.Riding && !j.Reinforcement && Cities[j.From].OwnerFactionId==j.Owner &&
            Cities[j.To].OwnerFactionId!=j.Owner && !AreAllied(j.Owner,Cities[j.To].OwnerFactionId);

        public string Arrive(Journey j,Random rng,BattleResult? result=null)
        {
            if(j==null||j.Done<j.Distance||!Journeys.Remove(j))return null;
            var actor=Traveller(j);
            var home=Cities[j.From];
            var dest=Cities[j.To];
            if(CanFight(j)){
                // Columns that rallied on the same day resolve a single siege.
                // Only the lead commander enters the siege; escorts return home.
                if(j.Coordinated){
                    foreach(var support in Journeys.FindAll(a=>a.Coordinated && a.Owner==j.Owner &&
                        a.To==j.To && a.Departure==j.Departure && a.Done>=a.Distance && CanFight(a))){
                        Journeys.Remove(support);
                        j.Troops+=support.Troops;
                        var escort=Traveller(support);
                        if(escort!=null)OfficerCity[escort.id]=support.From;
                    }
                }
                if(actor!=null)OfficerCity[actor.id]=j.From;
                home.Troops+=j.Troops;
                return OrderMoveInternal(j.Owner,j.From,j.To,j.Troops,rng,result,j);
            }
            var town=dest.OwnerFactionId==j.Owner?dest:home.OwnerFactionId==j.Owner?home:
                CitiesOf(j.Owner).Find(c=>c.OwnerFactionId==j.Owner);
            if(town==null)return null;
            town.Troops+=j.Troops;
            if(actor!=null){
                OfficerCity[actor.id]=town.Id;
                OfficerLastActiveTurn[actor.id]=TurnCount;
                if(j.Riding){
                    TravelEvents.MaybeTrigger(this,actor.id,j.Owner,j.From,town.Id,rng);
                    AddLog(L.F("log_officer_moved",L.Name(actor),L.Name(town.Def)));
                }
            }
            return null;
        }
    }
}
