using System.Linq;
using System.IO;
using System.Reflection;
using ThreeDragons.Core;
using ThreeDragons.Data;
using ThreeDragons.UI;
using UnityEditor;
using UnityEngine;

public static class DistrictChecks
{
    internal static GameState Fixture()
    {
        var data=new GameData {
            Cities=JsonUtility.FromJson<CityFile>(File.ReadAllText("Assets/Data/cities.json")).cities,
            Officers=JsonUtility.FromJson<OfficerFile>(File.ReadAllText("Assets/Data/officers.json")).officers,
            Scenarios=JsonUtility.FromJson<ScenarioFile>(File.ReadAllText("Assets/Data/scenarios.json")).scenarios};
        data.BuildIndexes();
        return GameState.Create(data,data.Scenarios[0],"DongZhuo");
    }

    static void Check(bool ok,string key)
    {
        if(!ok) throw new System.InvalidOperationException("District "+key);
    }

    [MenuItem("ThreeDragons/Check district reports")]
    public static void Run()
    {
        var s=Fixture();
        string owner=s.PlayerFactionId;
        s.Factions[owner].Gold-=123;
        CityAccounts.Sync(s,owner);
        CheckFacilityShifts();
        CheckTreasury();
        CheckGrain();
        CheckCampaigns();
        CheckTitlesAndHardship();
        CheckAssignments();
        CheckScenarioService();
        Check(CityAccounts.Capital(s,owner).StoredGold==s.Factions[owner].Gold,"gold");
        Check(CityAccounts.Capital(s,owner).StoredRice==s.RiceStockOf(owner),"rice");
        var c=s.Cities.Values.First(x=>x.OwnerFactionId!=owner && x.OwnerFactionId!="Neutral");
        Check(DistrictIntel.Formation(s,c).Sum()==c.Troops,"formation");
        s.ApplySpyInfiltrationResult(owner,c.OwnerFactionId,c.Id,false,false,false,false,0,false,new System.Random(3),District.Barracks);
        var report=s.DistrictReports.Single();
        Check(report.Areas==District.Barracks && report.Text.Length>0,"barracks");
        string snapshot=report.Text;
        c.Troops+=300;
        var restored=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        Check(restored.DistrictReports.Single().Text==snapshot,"snapshot");
        Check(restored.BestIntel(owner,c.OwnerFactionId).DistrictOnly,"visibility");
        Debug.Log("District reports OK");
        var data=s.Data;
        data.Events=JsonUtility.FromJson<EventFile>(File.ReadAllText("Assets/Data/events.json")).events;
        var ev=data.Events.First(e=>e.id=="anti_dong_zhuo_coalition");
        foreach(var side in new[]{"DongZhuo","CaoCao"}){
            foreach(bool subordinate in new[]{true,false}){
                foreach(int choice in new[]{0,1}){
                    var campaign=GameState.Create(data,data.Scenarios[0],side);
                    if(subordinate)Check(campaign.SetPlayerOfficer(campaign.OfficerFaction.First(k=>k.Value==side &&
                        k.Key!=campaign.PlayerFaction.RulerOfficerId).Key),"officer selection");
                    bool canChoose=side!="DongZhuo" && !subordinate;
                    Check(EventEngine.CanChoose(campaign,ev)==canChoose,"coalition authority");
                    int start=campaign.PlayerFaction.Gold;
                    campaign.AddRelation("CaoCao","DongZhuo",37-campaign.GetRelation("CaoCao","DongZhuo"));
                    EventEngine.Apply(campaign,ev,choice,new System.Random(7));
                    if(!canChoose)Check(campaign.PlayerFaction.Gold==start,"unauthorized spending");
                    Check(!campaign.AreAllied("DongZhuo","YuanShao"),"target excluded");
                    Check(campaign.GetRelation("CaoCao","DongZhuo")==((canChoose && choice==1)?37:0),"coalition relations");
                }
            }
        }
        Debug.Log("Coalition checks OK");
    }

    sealed class MissionRoll:System.Random
    {
        readonly int roll;
        public MissionRoll(int value):base(12){roll=value;}
        public override int Next(int maxValue)=>maxValue==100?roll:base.Next(maxValue);
    }

    public static void CheckFacilityShifts()
    {
        var s=Fixture();
        var city=CityAccounts.Capital(s,s.PlayerFactionId);
        var ruler=s.PlayerFaction.RulerOfficerId;
        var staff=s.OfficersIn(city.Id).Where(o=>o.id!=ruler && s.OfficerFaction.TryGetValue(o.id,out var f) &&
            f==s.PlayerFactionId).Take(5).Select(o=>o.id).ToArray();
        Check(staff.Length==5,"shift staff");
        foreach(var id in staff){
            s.OfficerPersonalGold[id]=100;
            s.OfficerStamina[id]=100;
        }
        OfficerLife.RecordExpense(s,ruler,30);
        Check(!s.VenueSpending.ContainsKey(ruler),"player controls spending");
        Check(OfficerLife.BuyBook(s,staff[0])!=null && s.VenueSpending[staff[0]]>=25,"book spending");
        OfficerLife.RecordExpense(s,staff[1],30);
        OfficerLife.RecordExpense(s,staff[1],-20);
        OfficerLife.RecordExpense(s,staff[2],10);
        s.OfficerPersonalGold[staff[2]]=30;
        OfficerLife.RecordExpense(s,staff[3],25);
        OfficerLife.RecordExpense(s,staff[4],50);
        s.OfficerStamina[staff[4]]=49;
        s=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        city=s.Cities[city.Id];
        var applicants=OfficerLife.ShiftApplicants(s);
        Check(applicants.Count==4 && !applicants.Contains(staff[1]) && applicants[0]==staff[2],"shift threshold");
        Check(OfficerLife.ShiftApplicants(s).Count==0,"spending consumed");
        city.Cultivation=city.Commerce=50;city.Training=50;city.Security=100;
        city.StoredGold=300;
        int gold=staff.Sum(id=>s.PersonalGoldOf(id));
        OfficerLife.WorkShifts(s,applicants);
        Check(city.Cultivation>=52 && city.Commerce>=52 && city.Training>=52 && s.FacilityShifts.All(x=>x.gain<=3),"three shifts");
        Check(staff.Sum(id=>s.PersonalGoldOf(id))-gold==45 && city.StoredGold==255 && s.PlayerFaction.Gold==255,"paid from city");
        Check(s.FacilityShifts.Count==3 && s.FacilityShifts.All(x=>EconomyUnits.StaminaOf(s,x.officer)==50) &&
            EconomyUnits.StaminaOf(s,staff[4])==49,"stamina");
        s=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        Check(s.FacilityShifts.Count==3 && s.VenueSpending.Count==0,"save shifts");
        city=s.Cities[city.Id];
        city.StoredGold=14;
        OfficerLife.WorkShifts(s,applicants);
        Check(s.FacilityShifts.Count==0 && city.StoredGold==14,"empty treasury");
        city.StoredGold=100;city.Training=city.Commerce=city.Cultivation=100;
        OfficerLife.WorkShifts(s,applicants);
        Check(s.FacilityShifts.Count==0 && city.StoredGold==100,"max facilities");
        city.Security=99;
        OfficerLife.WorkShifts(s,applicants);
        Check(city.Security==100 && city.StoredGold==85 && s.FacilityShifts.Single().site==ShiftSite.Wall,
            "one wall patrol and capped security");
        s=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        Check(s.FacilityShifts.Single().site==ShiftSite.Wall && s.Cities[city.Id].Security==100,"saved patrol");
        city=s.Cities[city.Id];
        Check(city.Training==100 && city.Commerce==100 && city.Cultivation==100,"saved full facilities");
        city.Security=50;city.StoredGold=100;
        foreach(var id in staff)s.OfficerStamina[id]=100;
        OfficerLife.WorkShifts(s,staff.ToList());
        Check(s.FacilityShifts.Count==4 && s.FacilityShifts.Select(x=>x.post).Distinct().Count()==4 && city.StoredGold==40 && city.Security>=58 && city.Security<=62,
            "wall staffing limit and wages");
        foreach(var shift in s.FacilityShifts){
            var o=s.Data.OfficerById[shift.officer];
            int score=(s.EffectiveStat(o,"leadership")+s.EffectiveMight(o))/2;
            Check(shift.site==ShiftSite.Wall && shift.gain==(score>=85?3:2),"wall skill bonus");
        }
        Check(staff.Count(id=>EconomyUnits.StaminaOf(s,id)==100)==1,"extra applicants remain idle");
        Debug.Log("Facility shifts OK");
    }

    static void CheckScenarioService()
    {
        var data=Fixture().Data;
        for(int i=0;i<4;i++){
            var scenario=data.Scenarios[i];
            var s=GameState.Create(data,scenario,scenario.factions.First(f=>f.playable).id);
            int count=0,slots=0;
            foreach(var f in s.Factions.Values.Where(f=>f.Id!="Neutral" && f.Alive)){
                bool kingdom=i==3 && (f.Id=="Wei" || f.Id=="Shu" || f.Id=="Wu");
                Check(f.TitleRank==(kingdom?1:0),"starting title");
                // Inspect the promotion results without changing merit, trust or diplomacy.
                f.TitleRank=1;
                slots+=s.RankSlotsOf(f.Id,1);
                count+=s.OfficerFaction.Count(p=>p.Value==f.Id && p.Key!=f.RulerOfficerId && s.GradeOf(p.Key)>0);
            }
            int target=25+i*20;
            Check(System.Math.Abs(100.0*count/slots-target)<=5,"starting ranks "+i);
            if(i==2)
                foreach(string id in new[]{"guan_yu","zhang_fei","cao_ren","xiahou_dun"})
                    Check(s.MeritOf(id)>=50,"veteran "+id);
        }
        var game=Fixture();
        var owner=game.PlayerFaction;
        owner.TitleRank=1;
        var candidates=game.OfficerFaction.Where(p=>p.Value==owner.Id && p.Key!=owner.RulerOfficerId)
            .Select(p=>p.Key).ToList();
        foreach(string candidate in candidates){
            game.OfficerMerit[candidate]=100;
            game.OfficerTrust[candidate]=100;
        }
        game.OfficerMerit[candidates[0]]=120;
        game.OfficerTrust[candidates[0]]=0;
        Check(candidates.Count(id=>game.GradeOf(id)>0)==game.RankSlotsOf(owner.Id,1)
            && game.GradeOf(candidates[0])==0,"cumulative quota");
        game=Fixture();
        var ids=game.EligibleCommandOfficers(game.OfficerCity[game.PlayerFaction.RulerOfficerId],
            game.PlayerFactionId).Select(o=>o.id).Where(id=>id!=game.PlayerFaction.RulerOfficerId).Take(5).ToArray();
        Check(game.SetPlayerOfficer(ids[0]),"choose officer");
        game.OfficerStamina[ids[1]]=49;
        game.OfficerLastCommandTurn[ids[2]]=game.TurnCount;
        game.OfficerIllness[ids[3]]=1;
        var aide=ids[4];
        int before=game.MeritOf(aide);
        game.MonthlyOfficerDuties(new MissionRoll(0));
        game.MonthlyOfficerDuties(new MissionRoll(0));
        Check(ids.Take(4).All(id=>!game.Council.work.Any(w=>w.officer==id)),"duty exclusions");
        Check(game.Council.work.Count(w=>w.officer==aide)==1 && game.MeritOf(aide)>before &&
            EconomyUnits.StaminaOf(game,aide)==50,"one support duty");
        game.OfficerMerit[aide]=0;
        var restored=SaveGame.Restore(data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(game))));
        Check(restored.MeritOf(aide)==0 && restored.MeritOf(ids[0])==game.MeritOf(ids[0]),"saved merit");
        Debug.Log("Scenario service OK");
    }

    static void CheckAssignments()
    {
        foreach(int roll in new[]{0,99}){
            var s=Fixture();
            var city=s.Cities[s.OfficerCity[s.PlayerFaction.RulerOfficerId]];
            var actor=s.EligibleCommandOfficers(city.Id,s.PlayerFactionId).First(o=>o.id!=s.PlayerFaction.RulerOfficerId);
            var task=GameState.CityCommand.Develop;
            Check(s.SetPlayerOfficer(actor.id) && s.SetCommandOfficer(city.Id,task,actor.id),"assign officer");
            Check(s.PlayerAssignment(out var post,out var job) && post==city && job==task,"my task");
            int gold=s.PlayerFaction.Gold,energy=EconomyUnits.StaminaOf(s,actor.id);
            Check(s.AutoAssignment(new MissionRoll(roll))!=null && s.CityCommandDoneThisTurn(city,task),"resolve job");
            Check(s.PlayerFaction.Gold==gold-GameState.CommandCost(task) &&
                EconomyUnits.StaminaOf(s,actor.id)==energy-EconomyUnits.CommandStaminaCost,"mission cost");
            Check(s.Council.work.Where(w=>w.officer==actor.id).Sum(w=>w.points)==(roll==0?4:0),"mission reward");
            Check(s.AutoAssignment(new MissionRoll(roll))==null,"no second auto assignment");
            Check(s.SetCommandOfficer(city.Id,GameState.CityCommand.Train,actor.id) &&
                s.PlayerAssignment(out _,out job) && job==GameState.CityCommand.Train,"explicit second duty");
        }
        Debug.Log("Assignment checks OK");
    }

    sealed class DepartureRoll:System.Random
    {
        readonly int outcome;
        public DepartureRoll(int value){outcome=value;}
        public override int Next(int maxValue)=>maxValue==2?outcome:0;
    }

    static void CheckTitlesAndHardship()
    {
        var s=Fixture();
        const string yuan="YuanShu";
        var f=s.Factions[yuan];
        Check(f.TitleRank==0 && s.CanClaimKing(yuan) && s.CanClaimEmperor(yuan),"Yuan Shu start");
        f.HasImperialSeal=false;
        Check(!s.CanClaimEmperor(yuan),"no mandate");
        f.HasImperialSeal=true;
        var province=s.CitiesOf(yuan).First(c=>c.Id!=f.Def.capital_city_id);
        province.OwnerFactionId="Neutral";
        Check(!s.CanClaimKing(yuan) && !s.CanClaimEmperor(yuan),"single city");
        var same=s.Cities.Values.Where(c=>c.OwnerFactionId!=yuan &&
            c.Def.province==s.CitiesOf(yuan)[0].Def.province).Take(2).ToArray();
        var owners=same.Select(c=>c.OwnerFactionId).ToArray();
        same[0].OwnerFactionId=yuan;
        Check(!s.CanClaimKing(yuan) && s.CanClaimEmperor(yuan),"two cities in one province");
        same[1].OwnerFactionId=yuan;
        Check(s.CanClaimKing(yuan),"three cities in one province");
        for(int i=0;i<2;i++)same[i].OwnerFactionId=owners[i];
        province.OwnerFactionId=yuan;
        s.ClaimEmperor(yuan);
        Check(f.TitleRank==2 && EconomyUnits.SalaryOf(s,f.RulerOfficerId)==1500,"direct emperor");

        var cap=CityAccounts.Capital(s,yuan);
        province.Troops=6000;
        province.StoredRice=0;
        province.StoredGold=1;
        int price=CityAccounts.GrainPrice(s,province);
        cap.StoredGold=price*100;
        CityAccounts.TradeGrain(s,province);
        CityAccounts.RelieveShortage(s,province);
        Check(cap.StoredGold==1 && province.GrainAid==price*100-1 &&
            province.GrainShortage==0 && province.StoredGold==0,"emergency purchase");
        int morale=province.Morale;
        CityAccounts.TradeGrain(s,province);
        CityAccounts.RelieveShortage(s,province);
        Check(province.Troops==5400 && province.Morale==morale-10,"starvation");

        string id=s.OfficerFaction.First(x=>x.Value==yuan && x.Key!=f.RulerOfficerId).Key;
        s.OfficerLoyalty[id]=55;
        s.RecordPay(id,60,30);
        Check(s.LoyaltyOf(id)==50,"partial pay");
        s.RecordPay(id,60,60);
        Check(!s.UnpaidMonths.ContainsKey(id),"arrears reset");
        s.RecordPay(id,60,0);
        s.RecordPay(id,60,0);
        s.ResolveUnpaidOfficers(new DepartureRoll(0));
        Check(s.OfficerFaction[id]==yuan,"two months grace");
        var save=JsonUtility.ToJson(SaveGame.Capture(s));
        for(int roll=0;roll<=1;roll++){
            var restored=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(save));
            Check(restored.UnpaidMonths[id]==2,"arrears save");
            restored.Cities[province.Id].AutoOfficerId=id;
            restored.RecordPay(id,60,0);
            restored.ResolveUnpaidOfficers(new DepartureRoll(roll));
            Check(restored.Cities[province.Id].AutoOfficerId=="" && !restored.UnpaidMonths.ContainsKey(id) &&
                (roll==0 ? restored.OfficerFaction[id]!=yuan : !restored.OfficerFaction.ContainsKey(id)),"arrears outcome");
        }
        Debug.Log("Hardship OK");
    }

    static void CheckCampaigns()
    {
        var s=Fixture();
        var f=s.PlayerFaction;
        var target=s.Cities.Values.First(c=>c.OwnerFactionId=="Neutral" && c.Def.connections.Count>=2);
        var bases=target.Def.connections.Take(2).Select(e=>s.Cities[e.to]).ToArray();
        int days=bases.Max(c=>CampaignRoad.Get(c.Def,target.Def).ArmyDays);
        foreach(var c in bases){
            c.OwnerFactionId=f.Id;
            c.Troops=6000;
            c.StoredRice=0;
            c.StoredGold=100000;
            Check(s.QueueColumn(c,target,3000,days,false),"joint attack order");
            Check(!s.QueueColumn(c,target,3000,days,false),"duplicate source");
        }
        s.TurnCount++;
        s.LaunchMarches();
        foreach(var c in bases)
            Check(c.Troops==3000 && c.StoredGold==100000-Journey.Rations(3000,days)*CityAccounts.GrainPrice(s,c),
                "real troop and gold cost");
        s=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        var rng=new System.Random(7);
        for(int day=0;day<days;day++){
            Check(s.Arrived==null,"rally timing");
            s.TravelDay(rng);
        }
        var lead=s.Arrived;
        Check(lead!=null && s.Journeys.All(j=>j.Coordinated && j.Grain==0),"saved rally");
        s.Arrive(lead,rng);
        Check(lead.Troops==6000 && s.Journeys.Count==0,"one joint siege");

        s=Fixture();
        var cap=CityAccounts.Capital(s,s.PlayerFactionId);
        var ally=cap.Def.connections.Select(e=>s.Cities[e.to]).First(c=>c.OwnerFactionId==s.PlayerFactionId);
        cap.StoredRice=50000;
        int sum=cap.Troops+ally.Troops;
        Check(s.QueueColumn(cap,ally,1000,0,true),"reinforcement");
        s.TurnCount++;
        s.LaunchMarches();
        while(s.Arrived==null && s.Day<200)s.TravelDay(rng);
        Check(s.Arrived!=null && !s.CanFight(s.Arrived),"friendly arrival");
        s.Arrive(s.Arrived,rng);
        Check(cap.Troops+ally.Troops==sum,"reinforcement conservation");

        s=Fixture();
        var victor=s.Factions["DongZhuo"];
        var weak=s.Factions["CaoCao"];
        s.TurnCount=36;
        foreach(var c in s.Cities.Values)c.OwnerFactionId=victor.Id;
        var last=s.Cities["chenliu"];
        last.OwnerFactionId=weak.Id;
        weak.IsPlayer=true;
        Check(!FactionAi.OfferTerms(s,victor,new MissionRoll(0)),"player protected");
        weak.IsPlayer=false;
        Check(FactionAi.OfferTerms(s,victor,new MissionRoll(0)) && last.OwnerFactionId==victor.Id &&
            !weak.Alive && s.OfficerFaction[weak.RulerOfficerId]==victor.Id,"capitulation");
        Debug.Log("Campaign checks OK");
    }

    static void CheckGrain()
    {
        var s=Fixture();
        var cap=CityAccounts.Capital(s,s.PlayerFactionId);
        var c=s.CitiesOf(s.PlayerFactionId).First(x=>x!=cap);
        c.Troops=6000;
        c.StoredRice=1600;
        c.StoredGold=0;
        int before=cap.StoredGold;
        int price=CityAccounts.GrainPrice(s,c);
        CityAccounts.TradeGrain(s,c);
        Check(c.StoredRice==1110 && c.GrainTrade==-390 && c.StoredGold==351*price &&
            cap.StoredGold==before+39*price,"tiered sale");
        c.StoredRice=0;
        c.StoredGold=price*401;
        CityAccounts.TradeGrain(s,c);
        Check(c.StoredRice==300 && c.StoredGold==price && c.GrainTrade==400,"buy floor");
        c.StoredRice=0;
        CityAccounts.TradeGrain(s,c);
        Check(c.StoredGold==0 && c.StoredRice==0 && c.GrainShortage==99,"limited funds");
        c.StoredRice=2000;
        int levy=CityAccounts.ProvincialSaleTax(s,c);
        s.RaidedTaxCaravans.Add("lost|"+TaxCaravanSystem.TaxId(s,c));
        before=cap.StoredGold;
        CityAccounts.Collect(s,c);
        CityAccounts.TradeGrain(s,c);
        Check(levy>0 && levy==c.GrainTax && cap.StoredGold==before,"intercepted sales tax");
        c.ReserveMonths=24;
        c.StoredRice=2400;
        CityAccounts.TradeGrain(s,c);
        Check(c.StoredRice==2300 && c.GrainTrade==0,"long reserve");
        var saved=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        Check(saved.Cities[c.Id].ReserveMonths==24 && CityAccounts.Reserve(0)==6,"reserve persistence");
    }

    static void CheckTreasury()
    {
        var s=Fixture();
        var f=s.PlayerFaction;
        var cap=CityAccounts.Capital(s,f.Id);
        var city=s.CitiesOf(f.Id).First(x=>x!=cap);
        city.StoredGold=4000;
        city.StoredRice=2100;
        int initial=f.Gold;
        int rice=s.RiceStockOf(f.Id);
        int goldFlow=CityAccounts.GoldIncome(s,city),riceFlow=CityAccounts.RiceIncome(city);
        CityAccounts.Collect(s,city);
        Check(f.Gold==initial+goldFlow/10 && s.RiceStockOf(f.Id)==rice+riceFlow/10,"capital tax");
        Check(city.StoredGold==4000+goldFlow-goldFlow/10-city.MonthlyUpkeep &&
            city.StoredRice==2100+riceFlow-riceFlow/10,"local accumulation");
        f.Gold-=20;
        f.RiceDelta=-10;
        var saved=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        Check(saved.PlayerFaction.Gold==initial+goldFlow/10-20 &&
            saved.RiceStockOf(f.Id)==rice+riceFlow/10-10 && saved.Cities[city.Id].StoredGold==city.StoredGold &&
            saved.Cities[city.Id].StoredRice==city.StoredRice,"capital restore");
        foreach(var other in s.CitiesOf(f.Id))if(other!=city)other.OwnerFactionId="Neutral";
        CityAccounts.SyncAll(s);
        int before=city.StoredGold;
        CityAccounts.Collect(s,city);
        Check(city==CityAccounts.Capital(s,f.Id) && f.Gold==before+goldFlow-city.MonthlyUpkeep,"single city capital");
        f.TitleRank=1;
        var staff=s.OfficerFaction.Where(pair=>pair.Value==f.Id && !s.DeadOfficers.Contains(pair.Key) &&
            !s.PrisonerOf.ContainsKey(pair.Key)).Select(pair=>pair.Key).ToList();
        int bill=staff.Sum(id=>EconomyUnits.SalaryOf(s,id));
        f.Gold=bill+11;
        // Isolate the salary credit from automatic book purchases and recruiting.
        s.OfficerBooks[f.RulerOfficerId]=OfficerLife.BookCap;
        s.OfficerPrivateTroops[f.RulerOfficerId]=OfficerLife.PrivateTroopCap(s,s.Data.OfficerById[f.RulerOfficerId]);
        s.OfficerPersonalGold[f.RulerOfficerId]=0;
        typeof(EconomyUnits).GetMethod("ProcessOfficerPay",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s});
        Check(s.PersonalGoldOf(f.RulerOfficerId)==1000 && f.Gold==11,"royal pay");
        foreach(string id in staff)s.OfficerPersonalGold[id]=0;
        typeof(EconomyUnits).GetMethod("ProcessOfficerPay",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s});
        Check(f.Gold==0 && staff.Sum(id=>s.PersonalGoldOf(id))==11,"payroll conservation");
    }

    public static void CheckEntrances()
    {
        var s=Fixture();
        var host=new GameObject("Entry test",typeof(RectTransform));
        var panel=(RectTransform)host.transform;
        panel.sizeDelta=new Vector2(1280,720);
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        try {
            int count=0;
            CityFacility last=default;
            var city=s.Cities[s.OfficerCity[s.PlayerFaction.RulerOfficerId]];
            var resident=s.OfficersIn(city.Id).First(o=>o.id!=s.PlayerFaction.RulerOfficerId);
            Check(s.SetPlayerOfficer(resident.id),"select private resident");
            var view=LuoyangView.Open(panel,s,city,resident,k=>{count++;last=k;});
            var type=typeof(LuoyangView);
            var localModels=(TavernDancer[])type.GetField("marching",flags).GetValue(view);
            Mesh patrolMesh=null;
            for(int g=0;g<4;g++){
                Check(localModels[g]?.Outfit==TavernDancer.Costume.Patrol,"patrol uniform");
                var skin=localModels[g].Root.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Check(skin && skin.sharedMesh && skin.sharedMaterial.mainTexture,"patrol skin");
                if(g==0)patrolMesh=skin.sharedMesh;
                Check(skin.sharedMesh==patrolMesh,"shared patrol mesh");
            }
            var people=(CityCommoner[])type.GetField("residents",flags).GetValue(view);
            var costumes=new System.Collections.Generic.HashSet<TavernDancer.Costume>();
            for(int i=0;i<people.Length;i++){
                var person=people[i];
                if(person==null)continue;
                var model=localModels[i];
                string expected=(person.IsMerchant?"Merchant":"Citizen")+(person.Female?"F":"");
                Check(model!=null && model.Outfit.ToString()==expected,"street costume "+expected);
                Check(model.Root.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial.mainTexture,"street atlas");
                costumes.Add(model.Outfit);
            }
            Check(costumes.Count==4,"both merchant and citizen genders");
            var playerModel=(TavernDancer)type.GetField("playerModel",flags).GetValue(view);
            Check(playerModel.Outfit==TavernDancer.ForOfficer(s,resident),"player costume");
            foreach(var officer in s.OfficersIn(city.Id)){
                bool civil=s.EffectiveIntelligence(officer)>=s.EffectiveMight(officer);
                var costume=TavernDancer.ForOfficer(s,officer);
                Check(civil==(costume==TavernDancer.Costume.Scholar || costume==TavernDancer.Costume.ScholarF),"stat costume");
            }
            var pawn=(Transform)type.GetField("pawn",flags).GetValue(view);
            void Call(string name,params object[] args)=>type.GetMethod(name,flags).Invoke(view,args);
            void Walk(float x,float z,Vector2 direction)
            {
                pawn.localPosition=new Vector3(x,.13f,z);
                for(int i=0;i<12;i++){
                    Call("Walk",direction,.05f);
                    Call("Tick",.05f);
                }
            }
            type.GetField("yaw",flags).SetValue(view,0f);
            Walk(-40,0,Vector2.right);
            Check(!view.transform.parent.Find("DistrictReport"),"walk past field without entering");
            Walk(-12,-8.3f,Vector2.right);
            Check(count==0,"walk across tavern threshold");
            Walk(-12,-10,Vector2.right);
            Check(count==0,"pass inn on street");
            pawn.localPosition=new Vector3(-10,.13f,-10);
            var stick=view.transform.parent.GetComponentInChildren<CityStick>();
            if(!stick){
                stick=CityStick.Create((RectTransform)view.transform.parent);
                type.GetField("stick",flags).SetValue(view,stick);
            }
            var touch=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
                position=RectTransformUtility.WorldToScreenPoint(null,stick.transform.position)+Vector2.up*56
            };
            stick.OnPointerDown(touch);
            for(int i=0;i<12;i++)Call("Tick",.05f);
            stick.OnPointerUp(touch);
            Check(count==1 && last==CityFacility.Tavern,"offset inn approach and hold");
            Walk(-10,-7.6f,Vector2.down);
            Walk(-11,-10,Vector2.up);
            Check(count==2,"inn re-entry");
            Walk(10,-2,Vector2.down);
            Check(count==2,"shop rear wall faces palace");
            Walk(10,-10,Vector2.up);
            Check(count==3 && last==CityFacility.Market,"market");
            Walk(-12,-20,Vector2.up);
            Check(count==4 && last==CityFacility.Residence,"home");
            Walk(-21,-16,Vector2.up);
            Check(count==4,"pass academy on street");
            Walk(-19,6.6f,Vector2.up);
            Check(count==5 && last==CityFacility.Academy,"academy");
            Call("Go",12);
            for(int i=0;i<150;i++)Call("Tick",.05f);
            Check(count==6 && last==CityFacility.Tavern,"route to inn");
            Walk(-44,6.4f,Vector2.up);
            Check(view.transform.parent.Find("DistrictReport"),"enter farm at granary door");
            Object.DestroyImmediate(view.transform.parent.Find("DistrictReport").gameObject);
            Walk(19,6.4f,Vector2.up);
            Check(view.transform.parent.Find("DistrictReport"),"enter barracks at main hall");
            Object.DestroyImmediate(view.transform.parent.Find("DistrictReport").gameObject);
            view.CloseView();
            s=Fixture();
            var ruler=s.RulerOf(s.PlayerFactionId);
            var local=s.Cities[s.OfficerCity[ruler.id]];
            var other=s.OfficersIn(local.Id).First(o=>o.id!=ruler.id);
            void Location(CityState target,Officer who,int expected,string label){
                var scene=LuoyangView.Open(panel,s,target,who,k=>{count++;last=k;});
                int node=(int)type.GetField("here",flags).GetValue(scene);
                var body=(Transform)type.GetField("pawn",flags).GetValue(scene);
                var roads=(Vector3[])type.GetField("Roads",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                Check(node==expected && body.localPosition==roads[node],label);
                if(node==3){
                    type.GetMethod("Act",flags).Invoke(scene,null);
                    var go=scene.transform.parent.GetComponentsInChildren<UnityEngine.UI.Button>()
                        .FirstOrDefault(b=>b.name=="자택으로" || b.name=="Enter home");
                    Check(go,label+" home choice");
                    go.onClick.Invoke();
                    Check(last==CityFacility.Residence,label+" residence");
                }
                scene.CloseView();
            }
            Location(local,ruler,3,"ruler office");
            Check(s.SetPlayerOfficer(other.id),"select local");
            local.AutoOfficerId="";
            Location(local,other,14,"officer home");
            local.AutoOfficerId=other.id;
            Location(local,other,3,"designated city officer");
            Location(s.Cities.Values.First(c=>c.Id!=local.Id),null,0,"visitor gate");
            Location(s.Cities.Values.First(c=>c.OwnerFactionId=="Neutral"),null,0,"neutral gate");
            var screen=host.AddComponent<MainScreen>();
            var title=UiFactory.CreateFullPanel(panel,"TitleScreen",Color.black);
            foreach(string field in new[]{"_titleRoot","_selectRoot"})
                typeof(MainScreen).GetField(field,flags).SetValue(screen,title);
            void Back()=>typeof(MainScreen).GetMethod("HandleBack",flags).Invoke(screen,null);
            var overlay=typeof(MainScreen).GetField("_overlayRoot",flags);
            Back();
            var prompt=(RectTransform)overlay.GetValue(screen);
            Check(prompt && prompt.Find("Dialog/Yes"),"exit confirmation");
            prompt.Find("Dialog/No").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(overlay.GetValue(screen)==null,"cancel exit");
            Back();Back();
            Check(overlay.GetValue(screen)==null,"back cancels exit");
            foreach(int sites in new[]{0,2,4}){
                var game=Fixture();
                var target=game.Cities.Values.First(c=>c.OwnerFactionId!=game.PlayerFactionId && c.OwnerFactionId!="Neutral");
                var spy=game.BestSpyOfficer(game.PlayerFactionId);
                int gold=game.PlayerFaction.Gold;
                string result=null;
                var mission=LuoyangView.Open(panel,game,target,spy,null,msg=>result=msg);
                var model=(TavernDancer)type.GetField("playerModel",flags).GetValue(mission);
                Check(model!=null && model.Outfit==TavernDancer.ForOfficer(game,spy),"spy skin");
                var root=mission.transform.parent;
                var list=root.Find("SpyChecklist");
                Check(list && list.GetComponentsInChildren<UnityEngine.UI.Button>().Length==5,"spy list");
                foreach(var cone in (Transform[])type.GetField("cones",flags).GetValue(mission))
                    cone.position+=Vector3.up*100;
                void Travel(int i){
                    list.Find("Survey"+i).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    for(int j=0;j<500;j++)type.GetMethod("Tick",flags).Invoke(mission,new object[]{.05f});
                    type.GetMethod("RefreshOverlay",flags).Invoke(mission,null);
                }
                for(int k=0;k<sites;k++)Travel(k);
                string pct=(sites*25)+"%";
                Check(list.Find("Completion").GetComponent<UnityEngine.UI.Text>().text.Contains(pct),"spy completion "+pct);
                if(sites==4)Travel(4);
                root.Find("BackButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                Check(result!=null && result.Contains(pct) && result.Contains(sites==4?"100%":" 0%"),"spy outcome "+result);
                Check(game.PlayerFaction.Gold==gold-(sites==0?0:GameState.SpyMissionCost),"spy charge");
                Check(game.DistrictReports.Count==(sites==4?1:0),"spy retained reports");
            }
            Debug.Log("Entrance and exit checks OK");
        } finally { Object.DestroyImmediate(host); }
    }

    public static void Play()
    {
        var s=Fixture();
        string id=s.PlayerFactionId;
        int gold=s.Factions[id].Gold;
        var c=s.Cities.Values.First(x=>x.OwnerFactionId!=id && x.OwnerFactionId!="Neutral");
        var host=new GameObject("District test",typeof(RectTransform));
        try {
            var panel=host.GetComponent<RectTransform>();
            panel.sizeDelta=new Vector2(1280,720);
            int returned=0;
            LuoyangView.Open(panel,s,c,s.BestSpyOfficer(id),null,msg=>returned++);
            var view=host.GetComponentInChildren<LuoyangView>();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            void Call(string name,params object[] args)=>typeof(LuoyangView).GetMethod(name,flags).Invoke(view,args);
            var cones=(Transform[])typeof(LuoyangView).GetField("cones",flags).GetValue(view);
            foreach(var cone in cones) cone.position=Vector3.one*10000;
            Call("Go",7);
            var progress=typeof(LuoyangView).GetField("progress",flags);
            for(int i=0;i<150 && (float)progress.GetValue(view)==0;i++)Call("Tick",.1f);
            Check((float)progress.GetValue(view)>0 && (float)progress.GetValue(view)<1,"survey in progress");
            Call("Go",3);
            Check((float)progress.GetValue(view)==0,"interrupted survey");
            foreach(int stop in new[]{7,3,10,5,0}){
                Call("Go",stop);
                for(int i=0;i<150;i++) Call("Tick",.1f);
                if(stop==0) Call("Act");
                for(int i=0;i<20;i++) Call("Tick",.1f);
            }
            Call("Act");
            Check(returned==1 && gold-s.Factions[id].Gold==300,"return");
            Check(s.DistrictReports.Single().Areas==District.All,"route");
            // A second mission tests visibility and leaving the map without returning.
            s=Fixture();
            c=s.Cities[c.Id];
            LuoyangView.Open(panel,s,c,s.BestSpyOfficer(id),null,msg=>returned++);
            view=panel.GetChild(panel.childCount-1).GetComponentInChildren<LuoyangView>();
            Call("Go",7);
            cones=(Transform[])typeof(LuoyangView).GetField("cones",flags).GetValue(view);
            var pawn=(Transform)typeof(LuoyangView).GetField("pawn",flags).GetValue(view);
            cones[0].SetPositionAndRotation(pawn.position-Vector3.forward*2,Quaternion.identity);
            Call("Tick",.1f);
            Check((float)typeof(LuoyangView).GetField("exposure",flags).GetValue(view)>0,"patrol");
            foreach(var cone in cones) cone.position=Vector3.one*10000;
            for(int i=0;i<150;i++) Call("Tick",.1f);
            Check((District)typeof(LuoyangView).GetField("found",flags).GetValue(view)==District.Barracks,"automatic survey");
            var before=pawn.localPosition;
            Call("Walk",Vector2.right,.1f);
            Check(Mathf.Abs(pawn.localPosition.x-before.x)>.1f && Mathf.Abs(pawn.localPosition.z-before.z)>.1f,"free movement");
            Call("Finish",false);
            Check(returned==2 && s.DistrictReports.Count==0,"abort");
            Debug.Log("District play OK");
            view.CloseView();
            s=Fixture();
            c=s.Cities[c.Id];
            var map=host.AddComponent<MapView>().Build(panel,s.Data);
            map.SetGameState(s,null);
            var forts=map.GetComponentsInChildren<MapFort>(true);
            Check(forts.Length==s.Cities.Count && forts.Select(f=>f.color).Distinct().Count()>3,"map forts and faction colours");
            var home=s.CitiesOf(id).First();
            void Click(string key)=>map.transform.Find("MapRoot/City_"+key).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            var plane=(RectTransform)map.transform.Find("MapRoot");
            var projection=plane.Find("World").GetComponent<CampaignProjection>();
            var centroid=new Vector2(s.Data.Cities.Average(x=>x.longitude),s.Data.Cities.Average(x=>x.latitude));
            bool Centered(City city)=>projection.Position(city.longitude,city.latitude).magnitude<.1f;
            var rulerCity=s.Data.CityById[s.OfficerCity[s.PlayerFaction.RulerOfficerId]];
            Check(projection && Centered(rulerCity),"ruler focus");
            var selected=s.OfficerFaction.First(pair=>pair.Value==id && pair.Key!=s.PlayerFaction.RulerOfficerId).Key;
            var posting=s.CitiesOf(id).First(x=>x.Id!=rulerCity.id).Def;
            Check(s.SetPlayerOfficer(selected),"select officer");
            s.OfficerCity[selected]=posting.id;
            map.RefreshColors();
            Check(Centered(posting),"officer focus");
            var mini=map.transform.Find("Globe");
            var miniView=mini.Find("Earth/CityArea").GetComponent<UnityEngine.UI.RawImage>();
            Check(miniView.texture is RenderTexture && mini.gameObject.activeInHierarchy,"main locator");
            var turn=typeof(MapView).GetMethod("RotateGlobe",flags);
            foreach(var focus in new[]{new Vector2(106,23),new Vector2(120,38),centroid}){
                turn.Invoke(map,new object[]{focus});
                foreach(var city in s.Data.Cities){
                    var pos=projection.Position(city.longitude,city.latitude);
                    Check(Vector2.Distance(pos,((RectTransform)plane.Find("City_"+city.id)).anchoredPosition)<.01f,"map city "+city.id);
                }
            }
            foreach(var city in s.Data.Cities){
                var pt=CampaignProjection.Surface(city.longitude,city.latitude);
                Check(Mathf.Abs(pt.magnitude-100)<.001f,"surface");
            }
            mini.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(Centered(posting),"locator recenter");
            Debug.Log("Projection OK "+s.Data.Cities.Count);
            var zoom=typeof(MapView).GetField("_zoom",flags);
            var originalZoom=(float)zoom.GetValue(map);
            void SetZoom(float value){
                zoom.SetValue(map,value);
                map.transform.Find("MapRoot").localScale=Vector3.one*value;
                typeof(MapView).GetMethod("ApplyZoomScale",flags).Invoke(map,null);
                typeof(MapView).GetMethod("Update",flags).Invoke(map,null);
            }
            panel.Find("Overview").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            foreach(var city in s.Data.Cities)
                Check(plane.rect.Contains(projection.Position(city.longitude,city.latitude)),"overview "+city.id);
            Check(projection.Position(112,40).y>projection.Position(112,20).y &&
                projection.Position(120,30).x>projection.Position(100,30).x,"north up");
            Debug.Log("Overview OK");
            panel.Find("Recenter").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(Centered(posting),"return to officer");
            s.OfficerCity[selected]=home.Id;
            map.RefreshColors();
            Check(Centered(home.Def),"follow relocation");
            Debug.Log("Officer focus OK");
            SetZoom(1.65f);
            var cart=map.GetComponentsInChildren<UnityEngine.UI.RawImage>().First(x=>x.name=="OxCart");
            Check(cart.texture && cart.rectTransform.rect.width<=44,"small 3D wagon");
            Check(cart.transform.parent.GetComponentInChildren<UnityEngine.UI.Text>()==null,"no caravan label");
            cart.transform.parent.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(panel.Find("CityDetail").gameObject.activeSelf,"caravan click");
            SetZoom(originalZoom);
            Click(home.Id);
            var visit=map.GetComponentInChildren<LuoyangView>();
            Check(visit && !panel.Find("CityDetail").gameObject.activeInHierarchy,"full city");
            var globe=visit.transform.parent.Find("Globe");
            var area=globe.Find("Earth/CityArea").GetComponent<UnityEngine.UI.RawImage>();
            Check(area.texture is RenderTexture && area.texture.width==512 &&
                area.texture!=miniView.texture && !mini.gameObject.activeSelf,"globe render");
            var mask=(Texture2D)typeof(MapView).GetField("_districtTexture",flags).GetValue(map);
            var pixels=mask.GetPixels32();
            int tinted=pixels.Count(p=>p.a>0);
            Check(tinted>0 && tinted<pixels.Length/4 && !globe.Find("Earth/Here"),"single city territory");
            Debug.Log("Caravan and city area OK "+tinted);
            Check(!visit.transform.parent.Find("CityCommands"),"no street commands");
            Check(visit.ManageOffice!=null,"office assignments");
            Check(s.SetCommandOfficer(home.Id,GameState.CityCommand.Develop,selected),"assign local post");
            map.RefreshColors();
            visit.transform.parent.Find("MyMission").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            var sheet=panel.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="직접 수행");
            sheet.onClick.Invoke();
            var manual=panel.GetComponentInChildren<JuiceSortView>();
            Check(manual,"start manual assignment");
            var opening=panel.GetComponentInChildren<DialogueScroll>();
            if(opening)Object.DestroyImmediate(opening.gameObject);
            Object.DestroyImmediate(manual.gameObject);
            s.ClearCommandOfficers(home.Id);
            Check(typeof(LuoyangView).GetField("pawn",flags).GetValue(visit)!=null,"visitor");
            visit.CloseView();
            Click(c.Id);
            var foreign=map.GetComponentInChildren<LuoyangView>();
            var visitorPawn=(Transform)typeof(LuoyangView).GetField("pawn",flags).GetValue(foreign);
            Check(visitorPawn && typeof(LuoyangView).GetField("stick",flags).GetValue(foreign)!=null,"foreign controls");
            var start=visitorPawn.localPosition;
            typeof(LuoyangView).GetMethod("Walk",flags).Invoke(foreign,new object[]{Vector2.up,.1f});
            Check(start.z==-20 && visitorPawn.localPosition!=start && s.OfficerCity[selected]==home.Id,"walk without relocation");
            Debug.Log("Map city OK");
            map.LeaveCity();
            Check(Centered(home.Def) && mini.gameObject.activeSelf,"leave foreign city");
            zoom.SetValue(map,3.12f);
            map.OnScroll(new UnityEngine.EventSystems.PointerEventData(null){scrollDelta=Vector2.up});
            Check(Mathf.Abs((float)zoom.GetValue(map)-3.125f)<.001f,"zoom cap");
            SetZoom(originalZoom);
            var pair=(from origin in s.CitiesOf(id)
                      from dest in s.Cities.Values
                      where origin.Troops>0 && dest.OwnerFactionId!=id &&
                          !s.AreAllied(id,dest.OwnerFactionId) && s.AreAdjacent(origin.Id,dest.Id)
                      select new {origin,dest}).First();
            CityAccounts.Sync(s,id);
            int originalRice=pair.origin.StoredRice;
            pair.origin.StoredRice=0;
            var strategist=s.OfficersOf(id).First(o=>o.id!=s.PlayerFaction.RulerOfficerId);
            string beforeStrategist=s.PlayerFaction.StrategistOfficerId;
            s.PlayerFaction.StrategistOfficerId=strategist.id;
            typeof(MapView).GetMethod("ShowBattleChoice",flags).Invoke(map,new object[]{pair.origin.Def,pair.dest.Def});
            Check(!map.transform.Find("BattleChoiceDim") && s.Journeys.Count==0,"rice block");
            var counsel=map.GetComponentInChildren<DialogueScroll>();
            if(GameSettings.AdvisorEnabled && GameSettings.DialogueEnabled){
                Check(counsel,"rice advisor");
                typeof(DialogueScroll).GetMethod("Advance",flags).Invoke(counsel,null);
                Debug.Log("Rice advice OK");
                typeof(DialogueScroll).GetMethod("SkipAll",flags).Invoke(counsel,null);
                counsel.gameObject.SetActive(false);
            }
            pair.origin.StoredRice=originalRice;
            s.PlayerFaction.StrategistOfficerId=beforeStrategist;
            var tick=typeof(MapView).GetMethod("TickTravel",flags);
            void Tick(float seconds)=>tick.Invoke(map,new object[]{seconds});
            void Review(){
                Tick(1);
                Check(map.GetComponentInChildren<MarchingColumn>(),"review advance");
                Tick(1.1f);
                Check(map.GetComponentsInChildren<BattleMapOverlay>().Any(x=>x.name=="Swords"),"clash before banner");
                Tick(1.6f);
                Check(map.GetComponentInChildren<VictoryBanner>(),"victor flag");
                Tick(2.5f);
                Check(map.GetComponentInChildren<VictoryBanner>(),"hold result");
                Tick(1);
                if(map.InTransit)Tick(1.3f);
            }
            int reports=0,months=0;
            map.OnBattleReport=(report,resume)=>{reports++;resume();};
            typeof(MapView).GetMethod("StartMarch",flags).Invoke(map,new object[]{pair.origin.Def,pair.dest.Def,true});
            Check(s.Journeys.Count==1 && !s.OnRoad && !map.InTransit,"queued");
            s.TurnCount++;
            s.Day=0;
            s.LaunchMarches();
            map.PlayMonth(()=>months++);
            Tick(s.Journeys[0].Distance/40f*.38f);
            Check(map.InTransit && map.GetComponentInChildren<MarchingColumn>() && !map.GetComponentInChildren<BattleScreenView>(),"march");
            Debug.Log("March OK");
            Tick(14);
            var combat=map.GetComponentInChildren<BattleScreenView>();
            var intro=map.GetComponentInChildren<DialogueScroll>();
            if(intro){
                typeof(DialogueScroll).GetMethod("SkipAll",flags).Invoke(intro,null);
                intro.gameObject.SetActive(false);
            }
            combat.transform.Find("BattleMap").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(BattleMapOverlay.Showing && !combat.enabled && Centered(pair.dest.Def),"live battle");
            var active=map.GetComponentsInChildren<RectTransform>().First(rt=>rt.name=="ActiveBattleMap" && rt.Find("Resume").gameObject.activeSelf);
            Check(active.Find("Clash").GetComponent<UnityEngine.UI.RawImage>().texture is RenderTexture,"emblem");
            active.Find("Resume").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(!BattleMapOverlay.Showing && combat.enabled,"resume");
            var setup=(ManualBattleSetup)typeof(BattleScreenView).GetField("_setup",flags).GetValue(combat);
            setup.OnComplete(default);
            combat.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(combat.gameObject);
            Tick(1);
            Review();
            Check(!map.InTransit && reports==1 && months==1,"manual arrival");
            Debug.Log("Battle map OK");
            s=Fixture();
            map.SetGameState(s,null);
            typeof(MapView).GetMethod("StartMarch",flags).Invoke(map,new object[]{pair.origin.Def,pair.dest.Def,false});
            s.TurnCount++;
            s.Day=0;
            s.LaunchMarches();
            map.PlayMonth(()=>months++);
            Check(reports==1 && map.InTransit,"auto deferred");
            Tick(16);
            Tick(1);
            Review();
            Check(reports==2 && !map.InTransit && months==2,"auto arrival once");
            s=Fixture();
            var officer=s.RulerOf(id).id;
            s.Cities["jianan"].OwnerFactionId=id;
            s.Cities["panyu"].OwnerFactionId=id;
            s.OfficerCity[officer]="jianan";
            s.OfficerItems[officer]=new System.Collections.Generic.HashSet<string>();
            Check(s.RidePlan(officer,"panyu").Days==17,"60 km mountain");
            s.OfficerItems[officer].Add("baima");
            var mounted=s.RidePlan(officer,"panyu");
            Check(mounted.Speed==90 && mounted.Days==11,"90 km");
            map.SetGameState(s,null);
            Click("panyu");
            var rideButton=map.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="Ride");
            rideButton.onClick.Invoke();
            Check(map.InTransit && !s.OfficerCity.ContainsKey(officer),"start ride");
            Tick(1.5f);
            Debug.Log("Horse OK");
            Tick(10);
            Check(s.Day==12 && s.OfficerCity[officer]=="panyu","ride arrival");
            map.LeaveCity();
            s.Cities["panyu"].OwnerFactionId="Neutral";
            s.Cities["jianan"].Troops=1000;
            CityAccounts.Sync(s,id);
            var supply=s.Cities["jianan"];
            supply.StoredRice=293;
            Check(s.PlanAttack(id,"jianan","panyu",600,false)==null && !s.OnRoad,"insufficient rice");
            supply.StoredRice=294;
            var march=s.PlanAttack(id,"jianan","panyu",600,false);
            Check(march!=null && march.Days==49,"49 days");
            s=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
            s.TurnCount++;
            s.LaunchMarches();
            s.Day=0;
            Check(s.Cities["jianan"].StoredRice==0 && s.Journeys.Single().Grain==294,"load rice");
            for(int d=0;d<30;d++)s.TravelDay(new System.Random(31));
            s.Day=30;
            s=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
            Check(s.Day==30 && s.Journeys.Single().Done==422 && s.Journeys.Single().Grain==114 && s.Cities["jianan"].Troops==400,"carry");
            s.TurnCount++;
            s.LaunchMarches();
            s.Day=0;
            for(int d=0;d<19;d++)s.TravelDay(new System.Random(31));
            Check(s.Arrived!=null && s.Arrived.Grain==0 && s.Cities["jianan"].Troops==400,"no double debit");
            var river=CampaignRoad.Get(s.Cities["changan"].Def,s.Cities["hedong"].Def);
            float ferry=river.MovingDays(20)*river.cross;
            Check(river.Delay==2 && Mathf.Abs(river.Progress(ferry+1,20)-river.cross)<.0001f,"ferry");
            foreach(var city in s.Data.Cities)foreach(var edge in city.connections){
                var dest=s.Cities[edge.to].Def;
                var road=CampaignRoad.Get(city,dest);
                var reverse=CampaignRoad.Get(dest,city);
                Check(road.km==reverse.km && road.ArmyDays==reverse.ArmyDays && road.Points.Length>=2,"roads");
                Check(Vector2.Distance(road.Points[0],new Vector2(city.longitude,city.latitude))<.001f,"road endpoint");
            }
            Debug.Log("Carry OK");
            var dry=Fixture();
            CityAccounts.SyncAll(dry);
            var aiAttack=typeof(FactionAi).GetMethod("AttackOnce",BindingFlags.Static|BindingFlags.NonPublic);
            foreach(var city in dry.Cities.Values){city.StoredRice=0;city.StoredGold=0;}
            foreach(var faction in dry.Factions.Values.Where(f=>f.Alive && !f.IsPlayer && f.Id!="Neutral"))
                Check(!(bool)aiAttack.Invoke(null,new object[]{dry,faction,new System.Random(7)}),"AI no grain or purchase funds");
            var baseCity=dry.Cities[pair.origin.Id];
            baseCity.StoredRice=1000;
            int beforeLaunch=baseCity.Troops;
            Check(dry.PlanAttack(id,baseCity.Id,pair.dest.Id,100,false)!=null,"order supplied");
            baseCity.StoredRice=0;
            dry.TurnCount++;
            dry.LaunchMarches();
            Check(dry.Journeys.Count==0 && baseCity.Troops==beforeLaunch,"launch recheck");
            Debug.Log("AI provisions OK");
            s=Fixture();
            int turnBefore=s.TurnCount;
            var queued=s.PlanAttack(id,pair.origin.Id,pair.dest.Id,100,false);
            Check(queued!=null && !s.OnRoad,"next turn");
            TurnEngine.BeginMonth(s,new System.Random(41));
            Check(s.TurnCount==turnBefore+1 && s.OnRoad && s.Day==0 && queued.Done==0,"month launch");
            map.SetGameState(s,null);
            map.PlayMonth(()=>months++);
            Tick(Mathf.Max(.38f,1.8f/queued.Days)+.01f);
            Check(queued.Done>0 && queued.Done<=20 && s.Day==1,"20 km first day");
            Debug.Log("Concurrent march OK "+s.Journeys.Count);
            for(int step=0;step<100 && map.InTransit;step++)Tick(20);
            Check(!map.InTransit && !s.Journeys.Contains(queued),"month completion");
            map.OnBattleReport=null;
            map.LeaveCity();
            Debug.Log("Auto march OK");
            s=Fixture();
            c=s.Cities[c.Id];
            map.SetGameState(s,null);
            var spy=s.BestSpyOfficer(id);
            Check(spy!=null && spy.id!=s.PlayerFaction.RulerOfficerId,"spy fixture");
            s.ApplySpyInfiltrationResult(id,c.OwnerFactionId,c.Id,false,false,false,true,0,false,new System.Random(5),District.None);
            Check(s.InCustody && s.CustodyId==spy.id,"captive");
            Click(home.Id);
            Check(!map.GetComponentInChildren<LuoyangView>(),"map locked");
            string peer=s.OfficerFaction.First(k=>k.Value==id && k.Key!=s.PlayerFaction.RulerOfficerId).Key;
            s.OfficerFaction.Remove(peer);
            s.OfficerCity.Remove(peer);
            s.PrisonerOf[peer]=c.OwnerFactionId;
            s.PrisonerOrigin[peer]=id;
            s.PrisonerCity[peer]=s.PrisonerCity[spy.id];
            s.PrisonerSinceTurn[peer]=s.TurnCount;
            s.PrisonerReleaseTurn[peer]=-1;
            var cell=LuoyangView.OpenCell(panel,s,()=>{},()=>{});
            Check(cell.GetComponent<UnityEngine.UI.RawImage>().texture,"cell camera");
            int affinity=OfficerLife.Affinity(s,spy.id,peer);
            var talk=cell.transform.parent.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.transform.Find("Talk"));
            talk.onClick.Invoke(); talk.onClick.Invoke();
            Check(OfficerLife.Affinity(s,spy.id,peer)==affinity+1,"conversation");
            cell.CloseView();
            var loaded=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
            Check(loaded.InCustody && !loaded.TalkInCustody(peer),"save custody");
            var rng=new System.Random(17);
            for(int m=0;m<2;m++) TurnEngine.EndTurn(loaded,rng);
            Check(loaded.CustodyOffer,"offer");
            var branch=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(loaded))));
            branch.AnswerCustodyOffer(true);
            Check(!branch.InCustody && branch.OfficerFaction[spy.id]==c.OwnerFactionId,"accept");
            loaded.AnswerCustodyOffer(false);
            for(int m=0;m<2;m++) TurnEngine.EndTurn(loaded,rng);
            Check(!loaded.InCustody && loaded.OfficerFaction[spy.id]==id,"release");
            Debug.Log("Custody OK");
        } finally { Object.Destroy(host); }
    }
}
