using System;
using System.Collections.Generic;
using System.Linq;
using ThreeDragons.Data;
using UnityEngine;

namespace ThreeDragons.Core
{
    public partial class GameState
    {
        public CouncilBook Council = new CouncilBook();

        public void MissionMerit(string id, CityCommand? task, int points)
        {
            if(points>0 && OfficerFaction.TryGetValue(id,out var faction) &&
                OfficerCity.TryGetValue(id,out var city))
                Council.work.Add(new CouncilBook.Work{turn=TurnCount,city=city,faction=faction,
                    officer=id,field=task.HasValue?(int)task.Value:7,points=points});
            AddMerit(id,points);
        }
    }

    [Serializable]
    public class CouncilBook
    {
        [Serializable] public class Work
        {
            public int turn,field,points;
            public string officer,city,faction;
        }
        [Serializable] public class Session
        {
            public string city,faction,chair,author,honoree,winner,prize;
            public int turn,field=-1,points;
            public bool royal,reviewed,closed,poetry;
        }
        public List<Work> work=new List<Work>();
        public List<Session> sessions=new List<Session>();
        public CouncilBook Copy()=>JsonUtility.FromJson<CouncilBook>(JsonUtility.ToJson(this));

        public Session Order(string faction)=>sessions.LastOrDefault(m=>m.faction==faction && m.royal && m.field>=0);
        public void Prune(int turn)
        {
            work.RemoveAll(w=>w.turn<turn-1);
            var latest=new HashSet<Session>(sessions.Where(m=>m.royal && m.field>=0)
                .GroupBy(m=>m.faction).Select(g=>g.Last()));
            sessions.RemoveAll(m=>m.turn<turn-1 && !latest.Contains(m));
        }
        public static string Topic(int field)
        {
            string[] names=L.IsEnglish?
                new[]{"Development","Recruitment","Talent","Security","Farming","Trade","Training","Espionage"}:
                new[]{"도시 개발","병력 충원","인재 수색","치안 강화","농지 개간","상업 진흥","군사 훈련","첩보"};
            return field<0?"—":names[field];
        }
        public static bool Eligible(GameState s,string faction,string id)=>
            !string.IsNullOrEmpty(id) && s.OfficerFaction.TryGetValue(id,out var f) && f==faction &&
            !s.DeadOfficers.Contains(id) && !s.PrisonerOf.ContainsKey(id);

        public static List<Officer> Roster(GameState s,CityState city)=>
            s.OfficersIn(city.Id).Where(o=>Eligible(s,city.OwnerFactionId,o.id))
                .OrderByDescending(o=>o.id==s.Factions[city.OwnerFactionId].RulerOfficerId)
                .ThenByDescending(o=>s.RankTierOf(o.id)).ThenByDescending(o=>s.MeritOf(o.id))
                .ThenByDescending(o=>o.id==city.AutoOfficerId).ThenBy(o=>o.id,StringComparer.Ordinal).ToList();

        public Session Current(GameState s,CityState c)=>sessions.LastOrDefault(m=>m.turn==s.TurnCount &&
            m.city==c.Id && m.faction==c.OwnerFactionId);

        public Session Open(GameState s,CityState c,string caller)
        {
            if(c.OwnerFactionId!=s.PlayerFactionId || string.IsNullOrEmpty(caller) ||
                Roster(s,c).FirstOrDefault()?.id!=caller)return null;
            var previous=Current(s,c);
            if(previous!=null)return previous.chair==caller && !previous.closed?previous:null;
            bool royal=caller==s.PlayerFaction.RulerOfficerId;
            if(royal && sessions.Any(m=>m.faction==c.OwnerFactionId && m.royal && m.turn==s.TurnCount))return null;
            var meeting=new Session{chair=caller,city=c.Id,faction=c.OwnerFactionId,turn=s.TurnCount,
                royal=royal,field=royal?-1:Order(c.OwnerFactionId)?.field??-1};
            sessions.Add(meeting);
            return meeting;
        }

        public class Proposal
        {
            public Officer author;
            public int field,value;
            public CityState city;
        }
        public static List<Proposal> Proposals(GameState s,Session m)
        {
            var f=s.Factions[m.faction];
            var local=Roster(s,s.Cities[m.city]).Where(o=>o.id!=m.chair);
            var authors=new[]{f.StrategistOfficerId}.Concat(f.AdvisorOfficerIds)
                .Where(id=>id!=m.chair && Eligible(s,m.faction,id) && s.Data.OfficerById.ContainsKey(id))
                .Select(id=>s.Data.OfficerById[id]).Concat(local.OrderByDescending(s.EffectiveIntelligence))
                .Distinct().Take(3).ToList();
            var needs=s.CitiesOf(m.faction).SelectMany(c=>new[]{
                c.Development,Math.Min(100,100*c.Troops/Math.Max(1,c.TroopCap)),Math.Min(100,20*s.OfficersIn(c.Id).Count),
                c.Security,c.Cultivation,c.Commerce,(int)c.Training
            }.Select((v,i)=>new Proposal{field=i,value=v,city=c}))
                .OrderBy(p=>p.value).ThenBy(p=>p.city.Id,StringComparer.Ordinal)
                .GroupBy(p=>p.field).Select(g=>g.First()).Take(authors.Count).ToList();
            for(int i=0;i<needs.Count;i++)needs[i].author=authors[i];
            return needs;
        }
        public const int AdviceBonus=20, ServiceBonus=30;
        public bool Seal(GameState s,Session m,Proposal p)
        {
            if(!m.royal || m.closed || m.reviewed || m.field>=0 || m.turn!=s.TurnCount ||
                !Proposals(s,m).Any(a=>a.author.id==p.author.id && a.field==p.field))return false;
            m.field=p.field;
            m.author=p.author.id;
            s.AddMerit(m.author,AdviceBonus);
            s.AddLog((L.IsEnglish?"Royal order · ":"군주 지시사항 · ")+Topic(m.field)+" · "+L.Name(p.author)+" +"+AdviceBonus);
            return true;
        }

        public Work Best(GameState s,Session m)
        {
            return work.Where(w=>w.turn==m.turn-1 && w.faction==m.faction && w.officer!=m.chair &&
                Eligible(s,m.faction,w.officer) && (m.royal || w.city==m.city &&
                s.OfficerCity.TryGetValue(w.officer,out var city) && city==m.city && (m.field<0 || w.field==m.field)))
                .GroupBy(w=>w.officer).Select(g=>new Work{officer=g.Key,points=g.Sum(w=>w.points),
                    field=g.OrderByDescending(w=>w.points).First().field})
                .OrderByDescending(w=>w.points).ThenBy(w=>w.officer,StringComparer.Ordinal).FirstOrDefault();
        }
        public bool Review(GameState s,Session m)
        {
            if(m.closed || m.reviewed || m.turn!=s.TurnCount ||
                m.royal && m.field<0 && Proposals(s,m).Count>0)return false;
            var w=Best(s,m);
            m.reviewed=true;
            if(w!=null){
                m.honoree=w.officer;
                m.points=w.points;
                s.AddMerit(w.officer,ServiceBonus);
                s.AddLog((L.IsEnglish?"Merit · ":"전월 포상 · ")+L.Name(s.Data.OfficerById[w.officer])+" +"+ServiceBonus);
            }
            return true;
        }

        public static bool Civil(GameState s,Officer o)=>s.EffectiveIntelligence(o)>=s.EffectiveMight(o);
        public static List<Officer> Entrants(GameState s,Session m,bool poetry)=>
            Roster(s,s.Cities[m.city]).Where(o=>o.id!=m.chair && Civil(s,o)==poetry).ToList();

        public bool Contest(GameState s,Session m,bool poetry,int gold,string item)
        {
            if(!m.royal || !m.reviewed || m.closed || m.turn!=s.TurnCount || m.chair!=s.PlayerFaction.RulerOfficerId ||
                gold<0 || (gold>0)==(item!=null) || gold>s.PlayerFaction.Gold)return false;
            var pool=Entrants(s,m,poetry);
            if(pool.Count<2)return false;
            var rng=new System.Random();
            var winner=pool.OrderByDescending(o=>(poetry?s.EffectiveIntelligence(o):s.EffectiveMight(o))+rng.Next(31)).First();
            if(item!=null){
                if(!OfficerLife.TransferItem(s,m.chair,winner.id,item))return false;
                m.prize=OfficerLife.ItemById(item).Name;
            }else{
                s.PlayerFaction.Gold-=gold;
                CityAccounts.Sync(s,m.faction);
                s.AddPersonalGold(winner.id,gold);
                m.prize=gold.ToString();
            }
            m.winner=winner.id;
            m.poetry=poetry;
            m.closed=true;
            s.AddLog((poetry?(L.IsEnglish?"Poetry":"시짓기"):(L.IsEnglish?"Duel":"일기토"))+" · "+L.Name(winner)+" · "+m.prize);
            return true;
        }
    }
}
