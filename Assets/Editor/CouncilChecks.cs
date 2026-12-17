using System.Linq;
using ThreeDragons.Core;
using UnityEditor;
using UnityEngine;

public static class CouncilChecks
{
    static void Require(bool ok,string label)
    {
        if(!ok)throw new System.InvalidOperationException("Council: "+label);
    }

    [MenuItem("ThreeDragons/Check council")]
    public static void Run()
    {
        var s=DistrictChecks.Fixture();
        var f=s.PlayerFaction;
        var c=s.Cities[s.OfficerCity[f.RulerOfficerId]];
        var roster=CouncilBook.Roster(s,c);
        var ruler=roster[0].id;
        string first=roster[1].id,second=roster[2].id;
        f.StrategistOfficerId=first;
        f.AdvisorOfficerIds.Add(second);
        s.MissionMerit(first,GameState.CityCommand.Commerce,15);
        s.MissionMerit(first,GameState.CityCommand.Develop,17);
        s.MissionMerit(second,GameState.CityCommand.Train,31);
        s.AddMerit(second,200);
        s.TurnCount++;
        var b=s.Council;
        Require(b.Open(s,c,second)==null,"authority");
        var m=b.Open(s,c,ruler);
        var ps=CouncilBook.Proposals(s,m);
        Require(ps.Count==3 && ps[0].author.id==first && ps[1].author.id==second,"proposals");
        int before=s.MeritOf(first);
        Require(b.Seal(s,m,ps[0]) && !b.Seal(s,m,ps[0]) && b.Order(f.Id)==m,"seal once");
        Require(b.Best(s,m).points==32 && b.Review(s,m) && !b.Review(s,m) && m.honoree==first,"service");
        Require(s.MeritOf(first)==before+CouncilBook.AdviceBonus+CouncilBook.ServiceBonus,"bonus");
        var copy=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        var saved=copy.Council.Order(f.Id);
        Require(saved.reviewed && copy.Council.work.Count==3 && !copy.Council.Review(copy,saved),"save");
        bool poetry=CouncilBook.Entrants(s,m,true).Count>=2;
        var funds=roster.ToDictionary(o=>o.id,o=>s.PersonalGoldOf(o.id));
        int gold=f.Gold;
        Require(!b.Contest(s,m,poetry,gold+1,null) && b.Contest(s,m,poetry,50,null),"prize");
        Require(!b.Contest(s,m,poetry,50,null) && f.Gold==gold-50 &&
            s.PersonalGoldOf(m.winner)==funds[m.winner]+50 && b.Open(s,c,ruler)==null,"settled once");
        string item=OfficerLife.Catalog.First(i=>OfficerLife.OwnerOf(copy,i.Id)==null).Id;
        if(!copy.OfficerItems.ContainsKey(ruler))copy.OfficerItems[ruler]=new System.Collections.Generic.HashSet<string>();
        copy.OfficerItems[ruler].Add(item);
        Require(copy.Council.Contest(copy,saved,poetry,0,item) && OfficerLife.OwnerOf(copy,item)==saved.winner,"transfer");

        var local=s.CitiesOf(f.Id).First(x=>x!=c);
        var head=roster[3].id;
        s.OfficerCity[head]=s.OfficerCity[first]=s.OfficerCity[second]=local.Id;
        s.AddMerit(head,3000);
        s.MissionMerit(first,(GameState.CityCommand)m.field,7);
        s.MissionMerit(second,(GameState.CityCommand)((m.field+1)%7),49);
        s.TurnCount++;
        b.Prune(s.TurnCount);
        var provincial=b.Open(s,local,head);
        Require(provincial!=null && provincial.field==m.field && b.Review(s,provincial) &&
            provincial.honoree==first && provincial.points==7,"decree priority");
        Debug.Log("Council checks OK");
    }
}
