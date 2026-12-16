using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    [Serializable]
    public sealed class SpyTrip
    {
        public string OfficerId, Owner, Target, Home, Destination;
        // Absolute days. Manual missions have already played their investigation.
        public int StartDay, SurveyDay, ReturnDay, Score;
        public bool Automatic, Surveyed, Returned;
        public SpyTrip Copy() { return (SpyTrip)MemberwiseClone(); }
    }

    public static class SpyDispatch
    {
        public const int MonthDays = 30;
        public const int MusterDay = 10;
        const int InvestigationDays = 2;
        public static int RoadDays(string crossing)
        {
            if (string.IsNullOrEmpty(crossing)) return 4;
            if (crossing == "mountain" || crossing == "sea") return 8;
            return 6;
        }

        public static int Deadline(GameState s, string from, string to, bool attack)
        {
            return s.TurnCount * MonthDays + MusterDay +
                (attack ? 0 : RoadDays(s.ConnectionCrossing(from, to)));
        }

        public static bool Busy(GameState s, string officer)
        {
            if(s.Travelling(officer))return true;
            foreach (var trip in s.SpyTrips)
                if (!trip.Returned && trip.OfficerId == officer && Active(s,trip)) return true;
            return false;
        }

        public static bool Assigned(GameState s, string owner, string target)
        {
            foreach (var trip in s.SpyTrips)
                if (!trip.Returned && trip.Owner == owner && trip.Target == target && Active(s,trip)) return true;
            return false;
        }

        static bool Active(GameState s, SpyTrip trip)
        {
            return s.OfficerFaction.TryGetValue(trip.OfficerId, out var faction) &&
                faction == trip.Owner && s.Data.OfficerById.ContainsKey(trip.OfficerId) &&
                !s.PrisonerOf.ContainsKey(trip.OfficerId) && !s.DeadOfficers.Contains(trip.OfficerId);
        }

        // Travel is weighted by the same terrain for both deployment and battle.
        static Dictionary<string,int> Distances(GameState s, string start)
        {
            var distance = new Dictionary<string,int> { [start] = 0 };
            var open = new List<string> { start };
            while (open.Count != 0)
            {
                int k = 0;
                for (int i = 1; i < open.Count; i++)
                    if (distance[open[i]] < distance[open[k]]) k = i;
                string at = open[k];
                open.RemoveAt(k);
                if (!s.Cities.TryGetValue(at, out var city) || city.Def.connections == null) continue;
                foreach (var edge in city.Def.connections)
                {
                    if (edge == null || string.IsNullOrEmpty(edge.to) || !s.Cities.ContainsKey(edge.to)) continue;
                    int cost = distance[at] + RoadDays(edge.crossing);
                    if (distance.TryGetValue(edge.to, out int old) && old <= cost) continue;
                    distance[edge.to] = cost;
                    if (!open.Contains(edge.to)) open.Add(edge.to);
                }
            }
            return distance;
        }

        static string Closest(GameState s, Dictionary<string,int> distances, string owner)
        {
            string best = null;
            foreach (var pair in distances)
                if (s.Cities.TryGetValue(pair.Key, out var city) && city.OwnerFactionId == owner &&
                    (best == null || pair.Value < distances[best] ||
                    (pair.Value == distances[best] && string.CompareOrdinal(pair.Key,best) < 0)))
                    best = pair.Key;
            return best;
        }

        static void Depart(GameState s, SpyTrip trip)
        {
            s.SpyTrips.Add(trip);
            s.OfficerCity.Remove(trip.OfficerId);
            s.OfficerVisits.RemoveAll(v => v.OfficerId == trip.OfficerId);
            s.OfficerLastActiveTurn[trip.OfficerId] = s.TurnCount;
            if (trip.Owner == s.PlayerFactionId)
                s.AddLog(L.F("spy_route", L.Name(s.Data.OfficerById[trip.OfficerId]),
                    L.Name(s.Cities[trip.Home].Def), L.Name(s.Cities[trip.Destination].Def),
                    trip.ReturnDay - trip.StartDay));
        }

        public static bool ManualReturn(GameState s, Officer o, string owner, string target, string city)
        {
            if (!s.OfficerCity.TryGetValue(o.id,out var home) || string.IsNullOrEmpty(city) ||
                !s.Cities.TryGetValue(city,out var destination) || destination.OwnerFactionId!=target ||
                Assigned(s,owner,target) || Busy(s,o.id) || !Distances(s,home).TryGetValue(city,out int days))
                return false;
            int start = s.TurnCount * MonthDays;
            Depart(s,new SpyTrip { OfficerId=o.id,Owner=owner,Target=target,Home=home,
                Destination=city,StartDay=start,SurveyDay=start+days+InvestigationDays,
                ReturnDay=start+2*days+InvestigationDays,Surveyed=true });
            return true;
        }

        sealed class Candidate
        {
            public Officer Agent;
            public string Home;
            public int Score;
            public Dictionary<string,int> Distances;
        }

        // Each city keeps at least one ready officer. Never take the player,
        // ruler, advisers, a designated administrator or someone on assignment.
        static List<Candidate> Available(GameState s, FactionState f)
        {
            var pool = new List<Candidate>();
            foreach (var city in s.CitiesOf(f.Id))
            {
                if (city.Def == null) continue;
                bool reserved = false;
                int first = pool.Count;
                Dictionary<string,int> distances = null;
                foreach (var o in s.OfficersIn(city.Id))
                {
                    if (!s.OfficerFaction.TryGetValue(o.id,out var owner) || owner != f.Id ||
                        s.DeadOfficers.Contains(o.id) || s.PrisonerOf.ContainsKey(o.id) ||
                        s.OfficerActedThisTurn(o.id) || s.IsOfficerAway(o.id) ||
                        EconomyUnits.IllnessOf(s,o.id)>0 ||
                        EconomyUnits.StaminaOf(s,o.id)<=EconomyUnits.CommandStaminaCost ||
                        s.OfficerVisits.Exists(v=>v.OfficerId==o.id && v.ExpireTurn>=s.TurnCount)) continue;
                    if (o.id==s.PlayerOfficerId || o.id==f.RulerOfficerId || o.id==city.AutoOfficerId ||
                        o.id==f.StrategistOfficerId || f.AdvisorOfficerIds.Contains(o.id) ||
                        Array.IndexOf(city.CommandOfficerIds,o.id)>=0)
                    {
                        reserved=true;
                        continue;
                    }
                    if (distances==null) distances=Distances(s,city.Id);
                    pool.Add(new Candidate {Agent=o,Home=city.Id,
                        Score=s.EffectiveIntelligence(o),Distances=distances});
                }
                // OfficersIn is sorted by combat power. Keep the strongest when
                // no commander or administrator already remains in the city.
                if (!reserved && pool.Count>first) pool.RemoveAt(first);
            }
            return pool;
        }

        public static void Schedule(GameState s, Random rng, bool firstDay=false)
        {
            s.IntelReports.RemoveAll(r=>r.ExpireTurn<s.TurnCount-12);
            foreach (var f in s.Factions.Values)
            {
                if (!f.Alive || !f.AutoSpy || f.Id=="Neutral") continue;
                // Payment is collected at border posts. Agents can travel from inland cities.
                if (!s.CitiesOf(f.Id).Exists(city => city.AutoSpyPaid)) continue;
                var pool=Available(s,f);
                var targets=new List<string>();
                foreach (var t in s.Factions.Values)
                {
                    if (t.Id==f.Id || t.Id=="Neutral" || !t.Alive || s.AreAllied(f.Id,t.Id) ||
                        Assigned(s,f.Id,t.Id) || s.BestIntel(f.Id,t.Id)!=null) continue;
                    if (s.GetRelation(f.Id,t.Id)<40 || DiplomacyAdvisor.AtWar(s,f.Id,t.Id))
                        targets.Add(t.Id);
                }
                while (pool.Count>0 && targets.Count>0)
                {
                    Candidate chosen=null;
                    string target=null, destination=null;
                    int priority=int.MaxValue, distance=int.MaxValue;
                    foreach (string t in targets)
                    {
                        int rank=DiplomacyAdvisor.AtWar(s,f.Id,t)?0:s.GetRelation(f.Id,t)<=-40?1:2;
                        if (rank>priority) continue;
                        foreach (var c in pool)
                        {
                            string city=Closest(s,c.Distances,t);
                            if (city==null) continue;
                            int days=c.Distances[city];
                            if (rank==priority && (days>distance ||
                                (days==distance && c.Score<=chosen.Score))) continue;
                            chosen=c; target=t; destination=city; distance=days; priority=rank;
                        }
                    }
                    if (chosen==null) break;
                    int start=(s.TurnCount+(firstDay?0:1))*MonthDays;
                    var trip=new SpyTrip {OfficerId=chosen.Agent.id, Owner=f.Id, Target=target,
                        Home=chosen.Home,Destination=destination,StartDay=start,
                        SurveyDay=start+distance+InvestigationDays,ReturnDay=start+2*distance+InvestigationDays,
                        Automatic=true,Score=chosen.Score};
                    EconomyUnits.SpendStamina(s,chosen.Agent,EconomyUnits.CommandStaminaCost,rng);
                    Depart(s,trip);
                    pool.Remove(chosen);
                    targets.Remove(target);
                }
            }
        }

        static void Survey(GameState s, SpyTrip trip, Random rng)
        {
            trip.Surveyed=true;
            if (!trip.Automatic || s.AreAllied(trip.Owner,trip.Target) ||
                !s.Cities.TryGetValue(trip.Destination,out var city) ||
                city.OwnerFactionId!=trip.Target) return;
            int intel=Math.Max(0,Math.Min(100,trip.Score));

            if (rng.NextDouble()*100 < DetectionPercent(intel))
            {
                s.AddRelation(trip.Owner,trip.Target,-8);
                string msg=L.F("log_auto_spy_caught",s.FactionName(trip.Owner),s.FactionName(trip.Target));
                s.AddLog(msg);
                if (trip.Owner==s.PlayerFactionId || trip.Target==s.PlayerFactionId) s.Alerts.Add(msg);
                return;
            }
            if (rng.NextDouble()*100 >= SuccessPercent(intel)) return;
            int level=intel>=85 && rng.NextDouble()<.2 ? 2 : 1;
            s.GrantIntel(trip.Owner,trip.Target,city.Id,level,true);
            DistrictIntel.Record(s,city,trip.Owner,level==1?District.Farm:District.Farm|District.Market,level);
            if (trip.Owner==s.PlayerFactionId)
            {
                var msg=L.F("log_auto_spy",s.FactionName(trip.Target),L.Name(city.Def));
                s.AddLog(msg);
                s.Alerts.Add(msg);
            }
            else if (trip.Target==s.PlayerFactionId && rng.NextDouble()<.5)
            {
                var msg=L.F("log_spy_leak",s.FactionName(trip.Owner));
                s.AddLog(msg);
                s.Alerts.Add(msg);
            }
        }

        public static float SuccessPercent(int score) => Math.Min(30f,4f+score*.26f);
        public static float DetectionPercent(int score) => Math.Max(1f, 11f-score*.1f);

        // A preview never mutates state. Only arrivals at the exact assembly city
        // count. The single-commander battle system keeps the original troop count.
        public static Officer Commander(GameState s,string city,string faction,bool attack,
            string from=null,int? arrivalDay=null)
        {
            Officer best=null;
            int deadline=arrivalDay??Deadline(s,from??city,city,attack);
            foreach(var local in s.OfficersIn(city))
            {
                if(!s.OfficerFaction.TryGetValue(local.id,out var side) || side!=faction ||
                    s.PrisonerOf.ContainsKey(local.id) || s.DeadOfficers.Contains(local.id) ||
                    (attack && s.OfficerActedThisTurn(local.id))) continue;
                if(s.SpyTrips.Exists(t=>t.OfficerId==local.id && t.ReturnDay>deadline)) continue;
                best=local;
                break;
            }
            foreach(var trip in s.SpyTrips)
            {
                if(trip.Returned || trip.Owner!=faction || trip.Home!=city || trip.ReturnDay>deadline ||
                    !Active(s,trip) || s.Cities[city].OwnerFactionId!=faction) continue;
                var o=s.Data.OfficerById[trip.OfficerId];
                if(best==null || GameState.BattlePower(o)>GameState.BattlePower(best)) best=o;
            }
            return best;
        }

        public static void EndMonth(GameState s,Random rng)
        {
            Resolve(s,(s.TurnCount+1)*MonthDays,rng);
            s.SpyTrips.RemoveAll(t=>t.Returned);
        }

        public static void Resolve(GameState s,int day,Random rng,string city=null)
        {
            for(int i=s.SpyTrips.Count-1;i>=0;i--)
            {
                var trip=s.SpyTrips[i];
                if(trip.Returned) continue;
                if(!Active(s,trip)) { s.SpyTrips.RemoveAt(i); continue; }
                if(!trip.Surveyed && (s.AreAllied(trip.Owner,trip.Target) ||
                    s.Cities[trip.Destination].OwnerFactionId!=trip.Target))
                    trip.Surveyed=true; // Abort the investigation, keep travel time.
                if(city!=null && trip.Home!=city) continue;
                if(!trip.Surveyed && day>=trip.SurveyDay) Survey(s,trip,rng);
                if(day<trip.ReturnDay) continue;
                if(!s.Cities.TryGetValue(trip.Home,out var home) || home.OwnerFactionId!=trip.Owner)
                {
                    var distances=Distances(s,trip.Home);
                    var fallback=Closest(s,distances,trip.Owner);
                    if(fallback==null) { if(s.CitiesOf(trip.Owner).Count==0) s.SpyTrips.RemoveAt(i); continue; }
                    trip.Home=fallback;
                    trip.ReturnDay+=distances[fallback];
                    if(day<trip.ReturnDay) continue;
                }
                if(city!=null && trip.Home!=city) continue;
                trip.Returned=true;
                s.OfficerCity[trip.OfficerId]=trip.Home;
                if (city!=null && trip.ReturnDay>s.TurnCount*MonthDays+MusterDay)
                    s.OfficerLastCommandTurn[trip.OfficerId]=s.TurnCount;
                if(trip.Owner==s.PlayerFactionId)
                    s.AddLog(L.F(city==null?"spy_return":"spy_join",L.Name(s.Data.OfficerById[trip.OfficerId]),
                        L.Name(s.Cities[trip.Home].Def), (trip.ReturnDay-1)%MonthDays+1));
            }
        }
    }
}
