using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

public static class SpyDispatchChecks
{
    static void Check(bool ok,string name)
    {
        if(!ok) throw new InvalidOperationException("SpyDispatch: "+name);
    }

    static GameState Fixture()
    {
        var state=new GameState {Data=new GameData(),PlayerFactionId="A"};
        foreach(string id in new[]{"A","B","C","D"})
            state.Factions[id]=new FactionState {
                Def=new ScenarioFaction {id=id,name_ko=id,name_en=id},
                AutoSpy=id=="A",Gold=9000,IsPlayer=id=="A"};
        foreach(string id in new[]{"A1","A2","B1","B2","C1","D1"})
        {
            var city=new City { id=id, name_ko=id,name_en=id,connections=new List<CityConnection>() };
            state.Data.CityById[id]=city;
            state.Cities[id]=new CityState {Def=city,OwnerFactionId=id.Substring(0,1),
                AutoSpyPaid=true,Troops=3000};
        }
        void Road(string a,string b,string crossing=null)
        {
            state.Cities[a].Def.connections.Add(new CityConnection {to=b,crossing=crossing});
            state.Cities[b].Def.connections.Add(new CityConnection {to=a,crossing=crossing});
        }
        Road("A1","B1","mountain"); Road("A1","B2");
        Road("A1","A2"); Road("A2","C1"); Road("A1","D1");
        state.Alliances.Add(GameState.PairKey("A","D"));
        for(int i=0;i<3;i++)
        {
            string id="agent"+i;
            state.Data.OfficerById[id]=new Officer {id=id,name_ko=id,name_en=id,
                stats=new OfficerStats {leadership=100-20*i,intelligence=95-10*i}};
            state.OfficerCity[id]="A1";
            state.OfficerFaction[id]="A";
        }
        return state;
    }

    [MenuItem("ThreeDragons/Check spy dispatch")]
    public static void Run()
    {
        var rng=new Random(47);
        var s=Fixture();
        SpyDispatch.Schedule(s,rng);
        s.TurnCount++;
        Check(s.SpyTrips.Count==2 && s.OfficersIn("A1").Count==1,"two missions, one garrison");
        var b=s.SpyTrips.Single(t=>t.Target=="B");
        Check(b.Destination=="B2" && !SpyDispatch.Assigned(s,"A","D"),"closest city and alliance");
        Check(s.MoveOfficer("A",b.OfficerId,"A2")==null && s.OfficerActedThisTurn(b.OfficerId),"busy");
        Check(s.SpyTrips.Single(t=>t.Target=="C").ReturnDay==48,"multi-road route");
        s.Data.OfficerById[b.OfficerId].stats.leadership=130;
        Check(SpyDispatch.Commander(s,"A1","A",true).id==b.OfficerId,"exact departure");
        Check(SpyDispatch.Commander(s,"A2","A",true)==null,"wrong city");
        b.ReturnDay++;
        Check(SpyDispatch.Commander(s,"A1","A",true).id!=b.OfficerId,"late attack");
        Check(SpyDispatch.Commander(s,"A1","A",false,"B2").id==b.OfficerId,"defence");
        b.ReturnDay=45;
        Check(SpyDispatch.Commander(s,"A1","A",false,"B2").id!=b.OfficerId,"late defence");
        Check(SpyDispatch.Commander(s,"A1","A",false,"B1").id==b.OfficerId,"mountain");
        Check(!s.OfficerCity.ContainsKey(b.OfficerId),"preview does not move");
        SpyDispatch.Resolve(s,48,rng,"A1");
        Check(s.OfficerCity[b.OfficerId]=="A1" &&
            SpyDispatch.Commander(s,"A1","A",true).id!=b.OfficerId,"no retroactive attack");
        SpyDispatch.EndMonth(s,rng);
        Check(s.SpyTrips.Count==0,"end month");
        s=Fixture();
        s.OfficerLastCommandTurn["agent1"]=s.TurnCount;
        SpyDispatch.Schedule(s,rng);
        Check(s.SpyTrips.Count==1 && s.SpyTrips[0].OfficerId=="agent2","busy and reserve");
        s.Cities["A1"].OwnerFactionId="B";
        SpyDispatch.Resolve(s,40,rng);
        Check(!s.OfficerCity.ContainsKey("agent2"),"reroute needs time");
        SpyDispatch.Resolve(s,44,rng);
        Check(s.OfficerCity["agent2"]=="A2","fallback");
        Check(SpyDispatch.DetectionPercent(30)>SpyDispatch.DetectionPercent(90),"detection risk");
        s=Fixture();
        s.OfficerLastCommandTurn["agent1"]=s.TurnCount;
        s.OfficerLastCommandTurn["agent2"]=s.TurnCount;
        SpyDispatch.Schedule(s,rng);
        Check(s.SpyTrips.Count==0,"last defender stays");
        s=Fixture();
        s.OfficerLastCommandTurn["agent1"]=s.TurnCount;
        s.AddRelation("A","C",-100);
        SpyDispatch.Schedule(s,rng);
        Check(s.SpyTrips.Single().Target=="C","hostile first");
        var unavailable=s.SpyTrips.Single().OfficerId;
        s.PrisonerOf[unavailable]="C";
        SpyDispatch.EndMonth(s,rng);
        Check(!s.OfficerCity.ContainsKey(unavailable) && s.SpyTrips.Count==0,"no captive recall");
        s=Fixture();
        s.Factions["A"].Gold=9000;
        var manual=s.BestSpyOfficer("A");
        Check(s.ApplySpyInfiltrationResult("A","B","B2",true,true,true,false,0,false,rng)!=null,
            "manual mission");
        Check(s.ApplySpyInfiltrationResult("A","B","B1",true,false,false,false,0,false,rng,District.Farm)==null &&
            s.Factions["A"].Gold==9000-GameState.SpyMissionCost,"duplicate mission blocked before charge");
        Check(SpyDispatch.Commander(s,"A1","A",true)==manual,"manual return at muster");
        // Run the real order resolution, including the manual result path.
        foreach(bool attack in new[]{true,false})
        {
            s=Fixture();
            SpyDispatch.Schedule(s,rng);
            s.TurnCount++;
            var returning=s.SpyTrips.Single(t=>t.Target=="B");
            s.Data.OfficerById[returning.OfficerId].stats.leadership=130;
            if(!attack) returning.ReturnDay=44;
            string source=attack?"A1":"B2", dest=attack?"B2":"A1";
            var result=s.OrderMoveWithResult(attack?"A":"B",source,dest,500,rng,
                new BattleResult {AttackerRemaining=400,DefenderRemaining=2900});
            Check(result!=null && s.OfficerAwayReason[returning.OfficerId]=="absence_battle","battle commander");
            Check(s.Cities[source].Troops==2900 && s.Cities[dest].Troops==2900,"no extra troops");
        }
        var data=new GameData {
            Cities=JsonUtility.FromJson<CityFile>(File.ReadAllText("Assets/Data/cities.json")).cities,
            Officers=JsonUtility.FromJson<OfficerFile>(File.ReadAllText("Assets/Data/officers.json")).officers,
            Scenarios=JsonUtility.FromJson<ScenarioFile>(File.ReadAllText("Assets/Data/scenarios.json")).scenarios};
        data.BuildIndexes();
        var campaign=GameState.Create(data,data.Scenarios[0],"DongZhuo");
        var legacy=SaveGame.Capture(campaign);
        legacy.version=46;
        legacy.spy_trips=null;
        Check(SaveGame.Restore(data,legacy).SpyTrips.Count==0,"legacy save");
        var agent=campaign.BestSpyOfficer("DongZhuo");
        string home=campaign.OfficerCity[agent.id];
        var target=campaign.Cities.Values.First(c=>c.OwnerFactionId!="DongZhuo" && c.OwnerFactionId!="Neutral");
        SpyDispatch.ManualReturn(campaign,agent,"DongZhuo",target.OwnerFactionId,target.Id);
        var snapshot=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(campaign)));
        var restored=SaveGame.Restore(data,snapshot);
        Check(restored.SpyTrips.Count==1 && restored.SpyTrips[0].Home==home &&
            !restored.OfficerCity.ContainsKey(agent.id),"save round trip");
        for(int i=0;i<4;i++) TurnEngine.EndTurn(restored,rng);
        Check(restored.SpyTrips.GroupBy(t=>t.OfficerId).All(g=>g.Count()==1),"unique agents");
        Debug.Log("SPY_CHECKS_OK active="+restored.SpyTrips.Count);
    }
}
