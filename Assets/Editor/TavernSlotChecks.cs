using System.Linq;
using System;
using System.Reflection;
using ThreeDragons.Core;
using ThreeDragons.UI;
using UnityEngine;
using UnityEngine.UI;

public static class TavernSlotChecks
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool pass,string name){
        if(!pass)throw new InvalidOperationException("Tavern: "+name);
    }

    [UnityEditor.MenuItem("ThreeDragons/Check tavern slots",true)]
    static bool CanRun()=>Application.isPlaying;

    [UnityEditor.MenuItem("ThreeDragons/Check tavern slots")]
    static void Run()=>Play(DistrictChecks.Fixture());

    static void Fund(TavernGamblingView game,int value)
    {
        for(int k=2;k>=0;k--)
            while(value>=MoneyArt.Units[k]){
                game.transform.Find("Felt/Chip"+k).GetComponent<Button>().onClick.Invoke();
                value-=MoneyArt.Units[k];
            }
    }

    static void CheckRoom(GameState state)
    {
        var host=new GameObject("Room test",typeof(RectTransform)).GetComponent<RectTransform>();
        host.sizeDelta=new Vector2(1280,720);
        try{
            var officer=state.RulerOf(state.PlayerFactionId);
            var town=state.Cities[state.OfficerCity[officer.id]];
            var view=CityLifeView.ShowVenue(host,state,town.Def,1,null);
            var room=host.GetComponentInChildren<TavernRoom>();
            Check(room && room.TableCount==4+2*TavernAccount.Tier(town),"room size");
            Check(room.Opponent(2)!=null && room.Opponent(3)==null && room.Opponent(0)!=null && room.Opponent(1)==null,"fixture seats");
            foreach(string role in new[]{"Dancer","Hostess"}){
                room.transform.Find(role).GetComponent<Button>().onClick.Invoke();
                var labels=view.GetComponentsInChildren<Text>();
                bool Has(string part)=>Array.Exists(labels,t=>t.text.Contains(part));
                Check(Has("무희 공연")== (role=="Dancer") && Has("주모와 한잔")== (role=="Hostess"),"staff menu "+role);
                Check(Array.Exists(labels,t=>t.name=="Title" && t.text.StartsWith(role=="Dancer"?"무희":"주모")),"staff title");
                typeof(CityLifeView).GetMethod("Dismiss",Private).Invoke(view,null);
            }
            foreach(int index in new[]{3,2,1,0}){
                var rival=room.Opponent(index);
                room.transform.Find("Machine"+index).GetComponent<Button>().onClick.Invoke();
                if(rival!=null){
                    Check(!host.GetComponentInChildren<TavernGamblingView>(),"wait for challenge");
                    Array.Find(view.GetComponentsInChildren<Button>(),b=>b.name==(index>=2?"Action_42":"Action_94")).onClick.Invoke();
                }
                var game=host.GetComponentInChildren<TavernGamblingView>();
                Check((bool)typeof(TavernGamblingView).GetField("_roulette",Private).GetValue(game)==(index>=2),"machine type");
                Check(game && (game.transform.Find("GuestSeat")!=null)==(rival!=null),"match seats");
                var scroll=host.GetComponentInChildren<DialogueScroll>();
                if(scroll)UnityEngine.Object.DestroyImmediate(scroll.gameObject);
                if(index==2){
                    game.transform.Find("Felt/Wager12").GetComponent<Button>().onClick.Invoke();
                    Fund(game,1);
                    game.transform.Find("Play").GetComponent<Button>().onClick.Invoke();
                    var wheel=game.GetComponentInChildren<TavernMachine>();
                    Check(wheel.Busy,"roulette duel starts");
                    typeof(TavernMachine).GetField("_time",Private).SetValue(wheel,5f);
                    typeof(TavernMachine).GetMethod("LateUpdate",Private).Invoke(wheel,null);
                    Check(!wheel.Busy,"roulette duel resolves");
                }
                if(rival!=null && index<2){
                    var who=(ThreeDragons.Data.Officer)typeof(TavernGamblingView).GetField("_gambler",Private).GetValue(game);
                    state.OfficerPersonalGold[who.id]=100;
                    state.OfficerPersonalGold[rival.id]=100;
                    var machine=game.GetComponentInChildren<TavernMachine>();
                    int Bet()=>(int)typeof(TavernGamblingView).GetField("_bet",Private).GetValue(game);
                    void Round(){
                        Fund(game,Bet());
                        game.transform.Find("Play").GetComponent<Button>().onClick.Invoke();
                        Check(machine.Busy,"paired spin");
                        var symbols=(int[,])typeof(TavernMachine).GetField("_grid",Private).GetValue(machine);
                        for(int col=0;col<3;col++){
                            int shift=HoldPad(machine,col,1.76f+col*1.2f,.40f);
                            var strip=(int[,])typeof(TavernMachine).GetField("strip",Private).GetValue(machine);
                            for(int row=0;row<3;row++)
                                Check(symbols[row,col]==strip[col,(13-row+shift)%12],"predicted reel");
                        }
                        Check(symbols[1,0]==symbols[1,1] && symbols[1,1]==symbols[1,2],"three precise parries");
                        typeof(TavernMachine).GetField("_time",Private).SetValue(machine,8f);
                        typeof(TavernMachine).GetMethod("LateUpdate",Private).Invoke(machine,null);
                        Check(state.PersonalGoldOf(who.id)+state.PersonalGoldOf(rival.id)==200,"conserved pot");
                        Check(game.transform.Find("Title").GetComponent<Text>().text.EndsWith(state.PersonalGoldOf(who.id).ToString()),"settled header");
                    }
                    Round();Round();
                    Check(Bet()==20,"AI raises");
                    void Raise(int amount)=>typeof(TavernGamblingView).GetMethod("MatchStake",Private).Invoke(game,new object[]{amount});
                    Raise(50);Raise(5);
                    Check(Bet()==50,"cannot lower");
                    Raise(500);
                    Check(Bet()==Math.Min(state.PersonalGoldOf(who.id),state.PersonalGoldOf(rival.id)),"matched all-in");
                    for(int n=0;n<32 && Bet()>0;n++)Round();
                    Check(Bet()==0 && !game.transform.Find("Play").GetComponent<Button>().interactable,"bust ends game");
                }
                UnityEngine.Object.DestroyImmediate(game.gameObject);
                typeof(CityLifeView).GetMethod("ResumeInn",Private).Invoke(view,null);
            }
            var tick=typeof(TavernRoom).GetMethod("Tick",Private);
            for(int i=0;i<1800;i++)tick.Invoke(room,new object[]{.05f});
            Check(room.Served>0 && room.Cleared>0,"table service");
        }finally{UnityEngine.Object.DestroyImmediate(host.gameObject);}
    }

    sealed class AlwaysVisit:System.Random
    {
        public override int Next(int maxValue)=>0;
    }

    static void CheckBanner()
    {
        var s=DistrictChecks.Fixture();
        string id="lu_bu";
        s.OfficerFaction.Remove(id);
        s.OfficerCity.Remove(id);
        s.OfficerPrivateTroops[id]=10000;
        var town=s.BestRaiseBannerCity(id);
        Check(town!=null && town.AccountOwner=="Neutral" && town.StoredRice>0,"neutral grain");
        town.StoredRice=2379;
        town.Troops=1;
        s.RaiseBanner(id,town.Id,new System.Random(1));
        Check(town.OwnerFactionId!="Neutral" && s.RiceStockOf(town.OwnerFactionId)==2379,"take exact grain");
        CityAccounts.SyncAll(s);
        var loaded=SaveGame.Restore(s.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(s))));
        Check(loaded.Cities[town.Id].StoredRice==2379 && loaded.RiceStockOf(town.OwnerFactionId)==2379,"saved grain");
        var siege=BattleResolver.ResolveSiege(s,null,100,EconomyUnits.PresetRatios("balanced"),50,
            null,100,EconomyUnits.PresetRatios("balanced"),50,100000,5,100,new System.Random(4),roundLimit:1);
        Check(siege.TimedOut && siege.Rounds==1 && !siege.AttackerWon,"siege cutoff");
        Debug.Log("Banner checks OK");
    }

    static void CheckOrdersAndRaids()
    {
        GameState Reload(GameState source)=>SaveGame.Restore(source.Data,
            JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(source))));
        var s=DistrictChecks.Fixture();
        string ruler=s.RulerOf(s.PlayerFactionId).id;
        string city=s.OfficerCity[ruler];
        const string v="lu_bu", item="fangtian";
        s.OfficerFaction[v]=s.PlayerFactionId;
        s.PlayerOfficerId=v;
        Check(!MarriageSystem.Confiscate(s,v,item),"non ruler");
        s.PlayerOfficerId=ruler;
        OfficerLife.AddAffinity(s,ruler,v,150);
        Check(MarriageSystem.Confiscate(s,v,item) && OfficerLife.Owns(s,ruler,item),"confiscate");
        int gold=s.PersonalGoldOf(ruler);
        Check(OfficerLife.SellItem(s,ruler,city,item) && !OfficerLife.SellItem(s,ruler,city,item)
            && s.PersonalGoldOf(ruler)==gold+OfficerLife.ItemById(item).Price/2,"sale once");
        s=Reload(s);
        Check(s.PairGrudgeOf(v,ruler)>=35 && OfficerLife.Affinity(s,ruler,v)==0,"saved resentment");
        foreach(var c in s.Cities.Values)
            Check(OfficerLife.MarketStock(s,c).Exists(i=>i.Id==item)==(city==c.Id),"local resale");
        var route=Reload(s);
        var seen=new System.Collections.Generic.HashSet<string>{city};
        Check(route.MarketHubs.Count==5,"five hubs");
        var owners=new System.Collections.Generic.HashSet<string>();
        foreach(string hub in route.MarketHubs)owners.Add(route.Cities[hub].OwnerFactionId);
        Check(owners.Count==5,"distinct trading factions");
        var promoted=new System.Collections.Generic.List<CityState>(route.Cities.Values).Find(c=>!route.MarketHubs.Contains(c.Id) && c.Id!=city);
        foreach(var c in route.Cities.Values)c.Commerce=20;
        promoted.Commerce=100;
        string expected=promoted.Id;
        for(int month=1;month<=6;month++)
        {
            route.TurnCount++;
            OfficerLife.RotateMarkets(route);
            route=Reload(route);
            string at=null;
            var stock=new System.Collections.Generic.HashSet<string>();
            foreach(var c in route.Cities.Values)
                foreach(var listed in OfficerLife.MarketStock(route,c))
                {
                    Check(stock.Add(listed.Id),"no duplicate listing");
                    if(listed.Id==item)at=c.Id;
                }
            Check(at!=null && at!=city && (month!=1 || at==expected),"monthly sale and changed rank");
            if(month<=4)Check(seen.Add(at),"no repeat in first circuit");
            if(month==1){
                var trip=Reload(route);
                trip.AddPersonalGold(ruler,5000);
                Check(!OfficerLife.BuyItem(trip,ruler,item) && OfficerLife.VisitMarket(trip,at),"must visit");
                trip=Reload(trip);
                Check(OfficerLife.MarketLocation(trip,ruler)==at && !OfficerLife.VisitMarket(trip,city)
                    && OfficerLife.BuyGift(trip,ruler,v,item) && !trip.MarketSales.ContainsKey(item),"trip and gift");
            }
            city=at;
        }
        s.AddPersonalGold(ruler,5000);
        Check(OfficerLife.BuyItem(s,ruler,item) && !s.MarketSales.ContainsKey(item) &&
            OfficerLife.Owns(Reload(s),ruler,item),"buy back");
        foreach(var role in new[]{"primary","secondary","servant"})
        {
            s=DistrictChecks.Fixture();
            s.OfficerFaction[v]=s.PlayerFactionId;
            var sp=new SpouseRecord{HolderOfficerId=v,Kind="wife",Rank="primary",SpouseNameKo="초선"};
            s.OfficerSpouses.Add(sp);
            Check(MarriageSystem.CommandFamily(s,sp,role,false,new System.Random(2))!="","family command");
            s=Reload(s);
            Check(s.PairGrudgeOf(v,ruler)>=35 && (role=="servant"?
                s.OfficerServants.Exists(a=>a.HolderOfficerId==ruler && a.NameKo=="초선"):
                s.OfficerSpouses.Exists(a=>a.HolderOfficerId==ruler && a.Rank==role && a.SpouseNameKo=="초선")),"saved "+role);
        }
        s=DistrictChecks.Fixture();
        s.OfficerFaction[v]=s.PlayerFactionId;
        var daughter=new ChildRecord{FatherOfficerId=v,NameKo="테스트",Gender="female",BirthTurn=s.TurnCount-215};
        s.OfficerChildren.Add(daughter);
        Check(MarriageSystem.CommandDaughter(s,v)==null,"age below eighteen");
        daughter.BirthTurn--;
        var adult=MarriageSystem.CommandDaughter(s,v);
        Check(adult!=null && MarriageSystem.CommandFamily(s,adult,"secondary",true,new System.Random(1))!="" &&
            MarriageSystem.CommandFamily(s,adult,"primary",true,null)=="","adult daughter only once");
        foreach(string owner in new[]{s.PlayerFactionId,"Neutral","CaoCao"})
        foreach(bool won in new[]{true,false})
        foreach(int guards in new[]{0,1})
        {
            s=DistrictChecks.Fixture();
            var town=s.Cities[city];
            town.OwnerFactionId=owner;
            town.Morale=80;
            int trust=s.TrustOf(ruler);
            s.AddPersonalGold(ruler,100);
            int purse=s.PersonalGoldOf(ruler);
            var person=TaxCaravanSystem.CityCommoners(s,city)[0];
            var result=TaxCaravanSystem.RaidCommonerManual(s,person,guards,
                new BattleResult{AttackerWon=won,AttackerHpRatio=1},0,new System.Random(1));
            if(!won)Check(s.PersonalGoldOf(ruler)==(guards==0?purse:0),"patrol confiscation");
            bool own=owner==s.PlayerFactionId;
            Check(result!=null && (s.TrustOf(ruler)<trust)==(own||guards>0) && (!own || town.Morale<80),
                "raid "+owner+" "+won+" "+guards);
        }
    }

    static void CheckLowArms()
    {
        var stage=new GameObject("Dance pose test");
        var silk=new Material(Resources.Load<Shader>("SilkDance/Silk"));
        try{
            foreach(bool close in new[]{true,false}){
                var dancer=new TavernDancer(stage.transform,close,silk);
                var bones=dancer.Root.GetComponentsInChildren<Transform>();
                foreach(string side in new[]{"A","B"}){
                    var arm=Array.Find(bones,b=>b.name=="Arm"+side);
                    var elbow=Array.Find(bones,b=>b.name=="Elbow"+side);
                    var hand=Array.Find(bones,b=>b.name=="Wrist"+side);
                    for(int frame=0;frame<=192;frame++){
                        float t=frame/30f;
                        dancer.Pose(t,close?Mathf.SmoothStep(0,1,(t-5.12f)/1.12f):0,1);
                        Check(elbow.position.y<arm.position.y-.06f,"low elbow "+side+" at "+frame);
                        Check(hand.position.y<arm.position.y+.06f,"low wrist "+side+" at "+frame);
                    }
                }
                UnityEngine.Object.DestroyImmediate(dancer.Root.gameObject);
            }
        }finally{
            UnityEngine.Object.DestroyImmediate(stage);
            UnityEngine.Object.DestroyImmediate(silk);
        }
    }

    static void CheckSignatureItems()
    {
        var state=DistrictChecks.Fixture();
        foreach(var scenario in state.Data.Scenarios){
            var branch=GameState.Create(state.Data,scenario,scenario.factions[0].id);
            for(int month=0;month<12;month++){
                branch.TurnCount=month;
                foreach(var city in branch.Cities.Values)
                    foreach(var item in OfficerLife.MarketStock(branch,city))
                        Check(item.OriginalOwner==null && item.Id!="chuanguo_yuxi" &&
                            OfficerLife.OwnerOf(branch,item.Id)==null,"reserved stock "+item.Id);
            }
        }
        const string buyer="dong_zhuo";
        state.OfficerPersonalGold[buyer]=200000;
        Check(OfficerLife.Owns(state,"lu_bu","fangtian") &&
            OfficerLife.Owns(state,"zhang_fei","zhangba") &&
            OfficerLife.Owns(state,"guan_yu","qinglong"),"original weapons");
        Check(OfficerLife.TransferItem(state,"lu_bu",buyer,"fangtian"),"legitimate transfer");
        state.OfficerItems["zhang_fei"].Remove("zhangba");
        state.OfficerItems["guan_yu"].Remove("qinglong");
        state.DeadOfficers.Add("guan_yu");
        var loaded=SaveGame.Restore(state.Data,JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveGame.Capture(state))));
        Check(OfficerLife.Owns(loaded,buyer,"fangtian") && !OfficerLife.Owns(loaded,"lu_bu","fangtian"),"keep saved owner");
        Check(OfficerLife.Owns(loaded,"zhang_fei","zhangba"),"repair legacy inventory");
        Check(OfficerLife.OwnerOf(loaded,"qinglong")==null,"no automatic estate transfer");
        int gold=loaded.PersonalGoldOf(buyer);
        foreach(string id in new[]{"fangtian","zhangba","qinglong","chuanguo_yuxi"}){
            Check(!OfficerLife.BuyItem(loaded,buyer,id) && !OfficerLife.BuyGift(loaded,buyer,"lu_bu",id),"purchase blocked "+id);
        }
        string shop=loaded.MarketHubs[loaded.TurnCount%loaded.MarketHubs.Count];
        Check(loaded.PersonalGoldOf(buyer)==gold && OfficerLife.VisitMarket(loaded,shop) &&
            OfficerLife.BuyItem(loaded,buyer,"baoyu"),"ordinary sale at current shop");
        Debug.Log("Signature item checks OK");
    }

    static void CheckReading()
    {
        var s=DistrictChecks.Fixture();
        var player=s.RulerOf(s.PlayerFactionId);
        string here=s.OfficerCity[player.id];
        var reader=s.OfficersIn(here).Find(o=>o!=player);
        string id=reader.id;
        s.OfficerStamina[id]=0;
        s.OfficerPersonalGold[id]=100;
        OfficerLife.RemoteReading(s,new AlwaysVisit());
        Check(EconomyUnits.StaminaOf(s,id)==0,"local reading requires seat");
        foreach(var city in s.Cities.Keys)if(city!=here){s.OfficerCity[id]=city;break;}
        OfficerLife.RemoteReading(s,new AlwaysVisit());
        Check(EconomyUnits.StaminaOf(s,id)==50 && s.PersonalGoldOf(id)==75,"remote reading");
        OfficerLife.RemoteReading(s,new AlwaysVisit());
        Check(EconomyUnits.StaminaOf(s,id)==50 && s.PersonalGoldOf(id)==75,"no duplicate visit");
        s.TurnCount++;
        s.OfficerPersonalGold[id]=0;
        OfficerLife.RemoteReading(s,new AlwaysVisit());
        Check(EconomyUnits.StaminaOf(s,id)==100 && OfficerLife.BooksOf(s,id)==1,"reread without funds");
        Debug.Log("Remote reading checks OK");
    }

    static void CheckManager()
    {
        var s=DistrictChecks.Fixture();
        var player=s.RulerOf(s.PlayerFactionId);
        string id=player.id;
        var town=s.Cities[s.OfficerCity[id]];
        var ledger=TavernAccount.Get(s,town);
        int price=TavernAccount.Price(town);
        ledger.Bond(id).MachineNet=price/2-1;
        Check(!ledger.Eligible(town,id),"threshold");
        ledger.Bond(id).MachineNet++;
        s.OfficerPersonalGold[id]=price;
        Check(ledger.StartChallenge(town,id)&&ledger.Cash==price/2,"manager bankroll");
        var copy=SaveGame.Restore(s.Data,SaveGame.Capture(s)).Taverns[town.Id];
        Check(copy.ManagerRival==id && copy.Cash==price/2 && copy.Bond(id).MachineNet==price/2,"challenge saved");
        var host=new GameObject("Manager",typeof(RectTransform)).GetComponent<RectTransform>();
        host.sizeDelta=new Vector2(1280,720);
        try{
            var game=TavernGamblingView.Show(host,s,town.Def,player,null,false,true);
            var intro=host.GetComponentInChildren<DialogueScroll>();
            if(intro)UnityEngine.Object.DestroyImmediate(intro.gameObject);
            Check(game.transform.Find("GuestSeat") && !game.transform.Find("RouletteTab").GetComponent<Button>().interactable,"owner challenge UI");
            Fund(game,ledger.ManagerStake);
            game.transform.Find("Play").GetComponent<Button>().onClick.Invoke();
            Check(ledger.Cash==price/2-ledger.ManagerStake && s.PersonalGoldOf(id)==price-ledger.ManagerStake,"matched debit at spin");
            var machine=game.GetComponentInChildren<TavernMachine>();
            typeof(TavernMachine).GetField("_time",Private).SetValue(machine,8f);
            typeof(TavernMachine).GetMethod("LateUpdate",Private).Invoke(machine,null);
            Check(ledger.ManagerRounds==1 && ledger.Cash+s.PersonalGoldOf(id)==price*3/2,"manager pot");
            UnityEngine.Object.DestroyImmediate(game.gameObject);
            ledger.ManagerWheel=true;
            game=TavernGamblingView.Show(host,s,town.Def,player,null,false,true);
            intro=host.GetComponentInChildren<DialogueScroll>();
            if(intro)UnityEngine.Object.DestroyImmediate(intro.gameObject);
            Check(game.transform.Find("Felt").gameObject.activeSelf,"resume owner roulette");
            game.transform.Find("Felt/Wager12").GetComponent<Button>().onClick.Invoke();
            Fund(game,1);
            long prior=ledger.Cash;
            game.transform.Find("Play").GetComponent<Button>().onClick.Invoke();
            Check(ledger.Cash==prior-1,"manager wheel stake");
            machine=game.GetComponentInChildren<TavernMachine>();
            typeof(TavernMachine).GetField("_time",Private).SetValue(machine,4f);
            typeof(TavernMachine).GetMethod("LateUpdate",Private).Invoke(machine,null);
            Check(ledger.ManagerRounds==2 && ledger.Cash+s.PersonalGoldOf(id)==price*3/2,"manager wheel pot");
            ledger.Cash=0;
            typeof(TavernGamblingView).GetMethod("EndOwnerMatch",Private).Invoke(game,null);
            Check(ledger.Owner==id && ledger.Address(id,"환영합니다").StartsWith("주인님"),"manager address");
            s.OfficerPersonalGold[id]=0;s.OfficerStamina[id]=0;
            ledger.Drink(s,id);
            Check(EconomyUnits.StaminaOf(s,id)==50 && s.ReadyForMission(id),"free drink");
            var staff=OfficerLife.TavernStaffFor(s,town.Id);
            s.OfficerStamina[id]=0;
            Check(ledger.Visit(s,id,staff[1]) && EconomyUnits.StaminaOf(s,id)==100,"free show");
            for(int i=0;i<2;i++){
                Check(s.EligibleCommandOfficers(town.Id,s.PlayerFactionId).Contains(player),"second mission");
                EconomyUnits.SpendStamina(s,player,EconomyUnits.CommandStaminaCost,new System.Random(1));
            }
            Check(!s.ReadyForMission(id) && EconomyUnits.IllnessOf(s,id)==0,"two missions");
            Debug.Log("Manager checks OK");
        }finally{UnityEngine.Object.DestroyImmediate(host.gameObject);}
    }

    static void CheckPledge()
    {
        foreach(var mode in new[]{"item","redeem","daughter"}){
            var s=DistrictChecks.Fixture();
            var player=s.RulerOf(s.PlayerFactionId);
            var town=s.Cities[s.OfficerCity[player.id]];
            var rival=s.OfficersIn(town.Id).Find(o=>o!=player);
            var host=new GameObject("Security",typeof(RectTransform)).GetComponent<RectTransform>();
            host.sizeDelta=new Vector2(1280,720);
            try{
                s.OfficerPersonalGold[rival.id]=0;
                s.OfficerPersonalGold[player.id]=2000;
                s.OfficerItems[rival.id]=new System.Collections.Generic.HashSet<string>();
                if(mode=="daughter")s.OfficerChildren.Add(new ChildRecord{FatherOfficerId=rival.id,Gender="female",
                    BirthTurn=s.TurnCount-240,NameKo="검증"});
                else s.OfficerItems[rival.id].Add("sunzi");
                var game=TavernGamblingView.Show(host,s,town.Def,player,null,false,true,rival);
                var intro=host.GetComponentInChildren<DialogueScroll>();
                if(intro)UnityEngine.Object.DestroyImmediate(intro.gameObject);
                object Call(string name)=>typeof(TavernGamblingView).GetMethod(name,Private).Invoke(game,null);
                Call("OnBust");
                var row=Array.Find(game.GetComponentsInChildren<Button>(),b=>b.name=="Offer" &&
                    b.GetComponentInChildren<Text>().text.Contains(mode=="daughter"?"성인 딸":"손자"));
                Check(row!=null && s.PersonalGoldOf(rival.id)==0,"offer before funds");
                row.onClick.Invoke();
                int advance=mode=="daughter"?300:900;
                Check(s.PersonalGoldOf(rival.id)==advance && s.PersonalGoldOf(player.id)==2000-advance,"funded");
                Check(!s.OfficerFamilyHeldBy.ContainsKey(rival.id) &&
                    (mode=="daughter"||OfficerLife.Owns(s,rival.id,"sunzi")),"no immediate transfer");
                if(mode=="redeem"){
                    Check((bool)Call("Redeem")&&s.PersonalGoldOf(player.id)==2000&&OfficerLife.Owns(s,rival.id,"sunzi"),"redeem");
                    continue;
                }
                s.SpendPersonalGold(rival.id,advance);s.AddPersonalGold(player.id,advance);
                Call("OnBust");
                var restored=SaveGame.Restore(s.Data,SaveGame.Capture(s));
                Check(mode=="daughter"?restored.OfficerFamilyHostageKind[rival.id]=="daughter":
                    OfficerLife.Owns(restored,player.id,"sunzi")&&!OfficerLife.Owns(restored,rival.id,"sunzi"),"second bust transfer");
            }finally{UnityEngine.Object.DestroyImmediate(host.gameObject);}
        }
        Debug.Log("Pledge checks OK");
    }

    static int HoldPad(TavernMachine machine,int col,float end,float seconds)
    {
        var advance=typeof(TavernMachine).GetMethod("Advance",Private);
        var time=typeof(TavernMachine).GetField("_time",Private);
        bool wheel=(bool)typeof(TavernMachine).GetField("_roulette",Private).GetValue(machine);
        float t=end-(wheel?.79f:.49f);
        if(col==0 && !machine.transform.Find("SpinControl")){
            var aim=typeof(TavernMachine).GetProperty("AimSkill",Private);
            int prior=(int)aim.GetValue(machine);
            var perfect=typeof(TavernMachine).GetField("perfect",Private);
            foreach(int skill in new[]{0,50,100,120}){
                aim.SetValue(machine,skill);
                float half=wheel?.19f:.145f;
                float gold=0;
                for(float now=t-half+.00001f;now<t+half;){
                    time.SetValue(machine,now);
                    now+=(float)advance.Invoke(machine,new object[]{.01f});
                    if((bool)perfect.GetValue(machine))gold+=.01f;
                }
                Check(Mathf.Abs(gold-(.4f+.006f*Math.Min(100,skill)))<.016f,"gold band seconds "+gold);
            }
            aim.SetValue(machine,prior);
        }
        void Step(){
            time.SetValue(machine,t);
            t+=(float)advance.Invoke(machine,new object[]{.01f});
        }
        machine.OnPointerDown(new UnityEngine.EventSystems.PointerEventData(null));
        Step();
        Check(!machine.transform.Find("SpinControl/Fast"),"brake only");
        var button=machine.transform.Find("SpinControl/Slow").gameObject;
        var pointer=new UnityEngine.EventSystems.PointerEventData(null);
        UnityEngine.EventSystems.ExecuteEvents.Execute(button,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
        for(int i=0;i<Mathf.RoundToInt(seconds*100);i++)Step();
        UnityEngine.EventSystems.ExecuteEvents.Execute(button,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
        var fields=typeof(TavernMachine);
        int Shift()=>((int[])fields.GetField("shifts",Private).GetValue(machine))[col];
        int expected=Shift();
        var pad=fields.GetField("control",Private).GetValue(machine);
        float Left()=>(float)pad.GetType().GetProperty("Remaining").GetValue(pad);
        float released=Left(),previous=released,speed=float.MaxValue;
        if(seconds>0)Check(expected<0 && released+expected<1.001f,"short coast");
        else Check(expected==0,"unbraked");
        for(int i=0;i<480 && button.activeInHierarchy;i++){
            Step();
            if(seconds<=0 || !button.activeInHierarchy)continue;
            float distance=previous-Left();
            Check(distance>=-.0001f && distance<=speed+.0001f,"no reacceleration");
            speed=distance;previous=Left();
        }
        Check(Shift()==expected,"preview retained");
        Check(!button.activeInHierarchy,"control ends "+t+" / "+end);
        return expected;
    }

    static void CheckChips()
    {
        var s=DistrictChecks.Fixture();
        var player=s.RulerOf(s.PlayerFactionId);
        var city=s.Cities[s.OfficerCity[player.id]];
        var host=new GameObject("Chips",typeof(RectTransform)).GetComponent<RectTransform>();
        host.sizeDelta=new Vector2(1280,720);
        try{
            s.OfficerPersonalGold[player.id]=100;
            var game=TavernGamblingView.Show(host,s,city.Def,player,null,false,true);
            var intro=host.GetComponentInChildren<DialogueScroll>();
            if(intro)UnityEngine.Object.DestroyImmediate(intro.gameObject);
            void Tap(string path)=>game.transform.Find(path).GetComponent<Button>().onClick.Invoke();
            Tap("Felt/Chip2");
            Check(s.PersonalGoldOf(player.id)==0,"bar debited immediately");
            Tap("Felt/Chip0");
            Tap("Felt/Undo");
            Check(s.PersonalGoldOf(player.id)==100,"all-in refund");
            for(int i=0;i<10;i++)Tap("Felt/Chip0");
            var pot=game.transform.Find("Felt/SlotPot");
            Check(s.PersonalGoldOf(player.id)==90 && pot.GetComponentsInChildren<Image>().Count(x=>x.name=="Falling")==10,"ten silver drops");
            Tap("Felt/Chip1");
            Check(s.PersonalGoldOf(player.id)==80,"mixed cash");
            Check(pot.GetComponentInChildren<Text>().text=="합계 20","mixed stake");
            Tap("Felt/Undo");
            Check(pot.GetComponentInChildren<Text>().text=="합계 10","remove latest chip");
            Tap("Felt/Clear");
            Tap("Felt/Chip0");
            Tap("RouletteTab");
            Check((int)typeof(TavernGamblingView).GetField("_placed",Private).GetValue(game)==0,"reset on table change");
            Tap("Felt/Chip0");
            var token=game.transform.Find("Felt/Chip0").gameObject;
            var target=game.transform.Find("Felt/Wager3");
            var drag=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
                position=RectTransformUtility.WorldToScreenPoint(null,target.position)
            };
            UnityEngine.EventSystems.ExecuteEvents.Execute(token,drag,UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(token,drag,UnityEngine.EventSystems.ExecuteEvents.dragHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(token,drag,UnityEngine.EventSystems.ExecuteEvents.endDragHandler);
            Check(game.transform.Find("Felt/Wager3/Amount").GetComponent<Text>().text=="1","chip drop");
            Tap("Felt/Undo");
            var type=typeof(TavernGamblingView);
            long Award(int pocket)=>(long)type.GetMethod("ChipPayout",Private).Invoke(game,new object[]{pocket});
            Check(Award(3)==0 && s.PersonalGoldOf(player.id)==100,"uncommitted chips");
            Tap("Felt/Wager3");Fund(game,1);
            Tap("Felt/Wager13");Fund(game,1);
            Check(Award(3)==14 && Award(1)==2 && Award(0)==0,"split payout");
            Tap("Felt/Clear");
            for(int i=0;i<14;i++){Tap("Felt/Wager"+i);Fund(game,1);}
            Check(s.PersonalGoldOf(player.id)==86,"debit on placement");
            Tap("Play");
            var machine=game.GetComponentInChildren<TavernMachine>();
            Check(machine.Busy && s.PersonalGoldOf(player.id)==86,"debit before result");
            int initial=(int)type.GetField("_pocket",Private).GetValue(game);
            float StepAt(float time){
                typeof(TavernMachine).GetField("_time",Private).SetValue(machine,time);
                return (float)typeof(TavernMachine).GetMethod("Advance",Private).Invoke(machine,new object[]{.01f});
            }
            machine.OnPointerDown(new UnityEngine.EventSystems.PointerEventData(null));
            Check(StepAt(.5f)==.01f && StepAt(1.52f)==.01f,"early input not buffered");
            Check(!machine.transform.Find("SpinControl"),"no automatic parry");
            int shift=HoldPad(machine,0,3.2f,.85f);
            typeof(TavernMachine).GetField("_time",Private).SetValue(machine,4f);
            typeof(TavernMachine).GetMethod("LateUpdate",Private).Invoke(machine,null);
            int result=(int)type.GetField("_pocket",Private).GetValue(game);
            Check(result==(initial-shift)%12 && s.PersonalGoldOf(player.id)==100,"long brake and payout");
            Check(!machine.Busy && result==(int)typeof(TavernMachine).GetField("_selected",Private).GetValue(machine),"wheel result");
            Check(game.transform.Find("Title").GetComponent<Text>().text.EndsWith("100"),"updated balance");
            foreach(float hold in new[]{.4f,0f}){
                for(int i=0;i<14;i++){Tap("Felt/Wager"+i);Fund(game,1);}
                Tap("Play");
                int pocket=(int)type.GetField("_pocket",Private).GetValue(game);
                shift=HoldPad(machine,0,3.2f,hold);
                typeof(TavernMachine).GetField("_time",Private).SetValue(machine,4f);
                typeof(TavernMachine).GetMethod("LateUpdate",Private).Invoke(machine,null);
                int landed=(int)typeof(TavernMachine).GetField("_selected",Private).GetValue(machine);
                Check(landed==(pocket-shift)%12,"slow or coast unchanged");
            }
            Check(MoneyArt.Count(237,0)==7 && MoneyArt.Count(237,1)==3 && MoneyArt.Count(237,2)==2,"denominations");
        }finally{UnityEngine.Object.DestroyImmediate(host.gameObject);}
    }

    static void CheckBooks()
    {
        var s=DistrictChecks.Fixture();
        var owner=s.RulerOf(s.PlayerFactionId);
        string id=owner.id;
        var city=s.Cities[s.OfficerCity[id]];
        var host=new GameObject("Study",typeof(RectTransform)).GetComponent<RectTransform>();
        host.sizeDelta=new Vector2(1280,720);
        try{
            var view=CityLifeView.ShowVenue(host,s,city.Def,2,null);
            var room=view.GetComponentInChildren<TavernRoom>();
            Check(room && room.GetComponentInChildren<CityStick>(),"academy stick");
            var type=typeof(TavernRoom);
            void Call(string name,params object[] args)=>type.GetMethod(name,Private).Invoke(room,args);
            id=(string)typeof(CityLifeView).GetField("_buyerId",Private).GetValue(view);
            s.OfficerPersonalGold[id]=500;
            int exp=s.ExpOf(id,"intelligence");
            var stick=room.GetComponentInChildren<CityStick>();
            void Hold(Vector2 dir,int steps){
                var touch=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){
                    position=RectTransformUtility.WorldToScreenPoint(null,stick.transform.position)+dir*56
                };
                stick.OnPointerDown(touch);
                for(int step=0;step<steps;step++)Call("Tick",.05f);
                stick.OnPointerUp(touch);
            }
            Hold(Vector2.right,Mathf.RoundToInt((room.TableCount-2)*3.75f+10));
            Hold(Vector2.up,9);
            Check(room.transform.Find("Volumes"),"walk to shelf");
            var shelf=room.transform.Find("Volumes");
            shelf.Find("Volume17").GetComponent<Button>().onClick.Invoke();
            Call("Browse",.5f);
            shelf.Find("Shelf menu/Buy").GetComponent<Button>().onClick.Invoke();
            Check(s.PersonalGoldOf(id)==475 && s.ExpOf(id,"intelligence")==exp+2,"book purchase "+id+" "+s.PersonalGoldOf(id)+" "+s.ExpOf(id,"intelligence"));
            Check(OfficerLife.BuyBook(s,id,17)==null && s.PersonalGoldOf(id)==475,"duplicate");
            Check(!room.CloseShelf(),"reading closed shelf");
            s.OfficerStamina[id]=0;
            for(int i=0;i<24;i++)Call("Tick",.05f);
            Check(EconomyUnits.StaminaOf(s,id)==50 && OfficerLife.ReadBook(s,id)==0,"reading once");
            Check(OfficerLife.ReadBook(SaveGame.Restore(s.Data,SaveGame.Capture(s)),id)==0,"reading save");
            var customers=(System.Collections.Generic.List<ThreeDragons.Data.Officer>)
                typeof(CityLifeView).GetField("guests",Private).GetValue(view);
            Check(customers.Count>0,"readers");
            var reader=customers[0];
            var hearts=room.transform.Find("Guest0/Affinity").GetComponent<CanvasGroup>();
            Check(hearts.alpha==0,"hide initial");
            s.OfficerAffinity[string.CompareOrdinal(id,reader.id)<0?id+"|"+reader.id:reader.id+"|"+id]=70;
            for(int i=0;i<16;i++)Call("Tick",.05f);
            var half=hearts.transform.GetChild(3).Find("Fill").GetComponent<Image>();
            Check(hearts.alpha==1 && Mathf.Abs(half.fillAmount-.5f)<.01f,"70 affinity");
            OfficerLife.AddAffinity(s,id,reader.id,-20);
            for(int i=0;i<16;i++)Call("Tick",.05f);
            Check(half.fillAmount==0 && hearts.alpha==1,"decrease");
            for(int i=0;i<40;i++)Call("Tick",.05f);
            Check(hearts.alpha==0,"hide hearts");
            Check(OfficerLife.GiveBook(s,id,reader.id,17),"transfer");
            Check(!OfficerLife.Library(s,id).ContainsKey(17),"remove");
            var saved=SaveGame.Restore(s.Data,SaveGame.Capture(s));
            Check(OfficerLife.Library(saved,reader.id)[17]==25,"save price and title");
            int wallet=s.PersonalGoldOf(reader.id);
            for(int i=0;i<400;i++)Call("Tick",.05f);
            Check(s.PersonalGoldOf(reader.id)<wallet,"reader spent gold");
            Debug.Log("Study checks OK");
        }finally{UnityEngine.Object.DestroyImmediate(host.gameObject);}
    }

    public static void CheckRelics()
    {
        var host=new GameObject("Relic checks",typeof(RectTransform));
        try{
            var art=new System.Collections.Generic.HashSet<(Texture,Rect)>();
            foreach(var item in OfficerLife.Catalog){
                var pic=RelicArt.Picture(host.transform,item.Id);
                Check(pic.texture && art.Add((pic.texture,pic.uvRect)),"unique art "+item.Id);
                if(item.Kind!="weapon")continue;
                var model=RelicArt.Weapon(host.transform,item.Id);
                var size=model.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
                Check(size.z>.005f && size.x>.025f && size.y>.85f,"solid weapon "+item.Id);
            }
            var s=DistrictChecks.Fixture();
            string first="guan_yu",second=s.PlayerFaction.RulerOfficerId;
            int before=host.GetComponentsInChildren<MeshRenderer>().Length;
            var mount=host.AddComponent<CarriedWeapon>();
            mount.Watch(s,first);
            Check(host.GetComponentsInChildren<MeshRenderer>().Length==before+1,"carried weapon");
            Check(OfficerLife.TransferItem(s,first,second,"qinglong"),"transfer blade");
            Check(OfficerLife.WeaponOf(s,first)==null && OfficerLife.WeaponOf(s,second)?.Id=="qinglong","weapon owner");
            Debug.Log("Relic checks OK");
        }finally{UnityEngine.Object.DestroyImmediate(host);}
    }

    public static void Play(GameState state)
    {
        CheckRelics();
        float Window(string type,string method,int stat)=>(float)typeof(TavernMachine).Assembly
            .GetType("ThreeDragons.UI."+type).GetMethod(method,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)
            .Invoke(null,new object[]{stat});
        foreach(int stat in new[]{0,50,100,120}){
            Check(Mathf.Approximately(Window("SpinControl","Duration",stat),.9f+.012f*stat),"intelligence window");
            Check(Mathf.Approximately(Window("BattleScreenView","DuelWindow",stat),.2f+.002f*stat),"might window");
        }
        CheckLowArms();
        CheckSignatureItems();
        CheckOrdersAndRaids();
        CheckBanner();
        CheckReading();
        CheckManager();
        CheckPledge();
        CheckChips();
        CheckBooks();
        CheckRoom(state);
        var host=new GameObject("Slot test",typeof(RectTransform)).GetComponent<RectTransform>();
        host.sizeDelta=new Vector2(1280,720);
        try{
            var officer=state.RulerOf(state.PlayerFactionId);
            var town=state.Cities[state.OfficerCity[officer.id]];
            state.OfficerPersonalGold[officer.id]=1;
            var view=TavernGamblingView.Show(host,state,town.Def,officer,null,true);
            var intro=host.GetComponentInChildren<DialogueScroll>();
            if(intro){
                typeof(DialogueScroll).GetMethod("SkipAll",Private).Invoke(intro,null);
                intro.gameObject.SetActive(false);
            }
            var machine=view.GetComponentInChildren<TavernMachine>();
            var type=typeof(TavernMachine);
            T Field<T>(string name)=>(T)type.GetField(name,Private).GetValue(machine);
            void Frame(float seconds){
                type.GetField("_time",Private).SetValue(machine,seconds);
                type.GetMethod("LateUpdate",Private).Invoke(machine,null);
            }
            void Pull(float length,int turns){
                var arm=Field<Transform>("_arm");
                var pos=Field<Camera>("_camera").WorldToViewportPoint(arm.TransformPoint(0,219,0));
                var origin=machine.transform.TransformPoint(new Vector3((pos.x-.5f)*720,(pos.y-.5f)*660,0));
                var pointer=new UnityEngine.EventSystems.PointerEventData(null){
                    pressPosition=origin,position=origin-Vector3.up*(310*length)
                };
                machine.OnBeginDrag(pointer);
                machine.OnDrag(pointer);
                machine.OnEndDrag(pointer);
                Check(machine.Busy==(turns!=0),"lever threshold "+length);
                if(turns!=0){
                    Check(Field<int>("firstTurns")==turns,"lever turns "+length);
                    float Stop(int col)=>(float)type.GetMethod("Stop",Private).Invoke(machine,new object[]{col});
                    Check(Stop(1)-Stop(0)>1 && Stop(2)-Stop(1)>1,"separate stops");
                    Frame(8);
                }
            }
            var playAction=Field<Action>("_play");
            type.GetField("_play",Private).SetValue(machine,(Action)(()=>machine.Spin(
                new int[3,3],new int[3],0,10,0,0,1000,()=>{})));
            Pull(.05f,0);Pull(.2f,1);Pull(.5f,3);Pull(1,6);
            type.GetField("_play",Private).SetValue(machine,playAction);
            int callbacks=0;
            void Spin(int payout,bool triple=false,int repayment=0){
                var symbols=new int[,]{{3,4,5},{0,0,triple?0:1},{1,2,4}};
                machine.Spin(symbols,new[]{0,triple?10:payout>0?2:0,0},0,10,payout,repayment,1000,()=>callbacks++);
                Frame(4.17f);
            }
            Spin(7);
            Frame(8);
            int first=Field<int>("_visible");
            Check(first>0 && machine.TrayGold==7,"first");
            Spin(20,false,5);
            Frame(8);
            int second=Field<int>("_visible");
            Check(second>first && machine.TrayGold==22,"accumulate");
            Spin(0);
            Frame(8);
            machine.SetWheel(true);
            machine.SetWheel(false);
            Check(Field<int>("_visible")==second,"preserve");
            Spin(33,true);
            Frame(5.36f);
            Debug.Log("Tavern jackpot frame");
            Frame(8);
            Check(Field<int>("_visible")>=100 && callbacks==4,"jackpot");
            for(int i=0;i<12;i++){Spin(33,true);Frame(8);}
            Check(callbacks==16 && machine.TrayGold==451,"repeated payouts");
            Check(Field<Transform>("_slot").GetComponentsInChildren<MeshFilter>().Length<250,"bounded meshes");
            void Debit(int wallet,int bet,int payout){
                int balance=wallet+(int)machine.TrayGold-bet;
                machine.Spin(new int[3,3],new[]{0,0,0},0,bet,payout,0,balance,()=>callbacks++);
                Frame(.42f);
                Debug.Log("Tray transfer frame");
                Frame(8);
            }
            int full=Field<int>("_visible");
            Debit(100,50,0);
            Check(machine.TrayGold==451 && Field<int>("_visible")==full,"wallet first");
            Debit(20,300,0);
            Check(machine.TrayGold==171 && Field<int>("_visible")<full,"partial tray");
            Debit(0,171,7);
            Check(machine.TrayGold==7 && Field<int>("_visible")==first,"pay after withdrawal");
            Debit(0,7,0);
            Check(machine.TrayGold==0 && Field<int>("_visible")==0,"empty tray");
            var play=typeof(TavernGamblingView).GetMethod("Play",Private);
            // A real 10-gold play on 3 wallet + 22 tray must take only 7 from the tray.
            Spin(22);
            Frame(8);
            state.OfficerPersonalGold[officer.id]=25;
            Fund(view,10);
            Check(state.PersonalGoldOf(officer.id)==15,"reserve mixed funds");
            view.transform.Find("Felt/Clear").GetComponent<Button>().onClick.Invoke();
            Check(state.PersonalGoldOf(officer.id)==25 && machine.TrayGold==22,"refund mixed funds");
            Fund(view,10);
            play.Invoke(view,null);
            Check(machine.Busy && machine.TrayGold==15,"real split tender");
            Frame(8);
            Check(machine.TrayGold==state.PersonalGoldOf(officer.id),"no double credit");
            state.OfficerPersonalGold[officer.id]=1;
            machine.SyncBalance(1);
            Fund(view,1);
            int before=state.GamblingPlaysOf(officer.id);
            play.Invoke(view,null);
            Check(machine.Busy && state.GamblingPlaysOf(officer.id)==before,"one coin pending");
            play.Invoke(view,null);
            Check(state.GamblingPlaysOf(officer.id)==before,"double tap");
            Frame(8);
            state.OfficerPersonalGold[officer.id]=0;
            play.Invoke(view,null);
            Check(!machine.Busy && state.GamblingPlaysOf(officer.id)==before+1,"empty");
            state.OfficerPersonalGold[officer.id]=100;
            for(int n=0;n<12;n++){
                Fund(view,1);
                play.Invoke(view,null);
                Check(machine.Busy,"continue "+n);
                Frame(8);
            }
            Check(state.GamblingPlaysOf(officer.id)==before+13,"beyond ten plays");
            var typeView=typeof(TavernGamblingView);
            void Set(string key,object value)=>typeView.GetField(key,Private).SetValue(view,value);
            void Invite()=>typeView.GetMethod("InviteStaff",Private).Invoke(view,null);
            TavernInterlude Popup()=>view.GetComponentInChildren<TavernInterlude>();
            Invite();
            Check(!Popup(),"owner excluded");
            Set("_house",null);
            Set("_duelActive",true);
            Invite();
            Check(!Popup(),"duel excluded");
            Set("_duelActive",false);
            Set("_roulette",true);
            Invite();
            Check(!Popup(),"roulette excluded");
            Set("_roulette",false);
            Set("_guestPurse",2000);
            Spin(33,true);
            Frame(8);
            void Finish(bool casual)=>typeView.GetMethod("FinishRound",Private).Invoke(view,
                new object[]{23,10,33,null,"",casual});
            Finish(false);
            Check(!Popup(),"final duel round excluded");
            state.OfficerPersonalGold[officer.id]=300;
            Finish(true);
            Check(Popup() && Popup().transform.Find("Invitation/Arrow").GetComponent<RectTransform>().anchoredPosition.x>0,"No selected by default");
            var select=typeof(TavernInterlude).GetMethod("Select",Private);
            void CheckFocus(bool yes){
                var card=Popup().transform.Find("Invitation");
                Check((bool)typeof(TavernInterlude).GetField("accept",Private).GetValue(Popup())==yes,"confirm target");
                foreach(string choice in new[]{"Yes","No"}){
                    var button=card.Find(choice);
                    var label=button.GetComponentInChildren<Text>();
                    Check(label.color.grayscale>.7f && button.GetComponent<Image>().color.grayscale<.25f,"contrast");
                    Check(label.GetComponent<Outline>().enabled==(yes==(choice=="Yes")),"choice highlight");
                }
            }
            CheckFocus(false);
            select.Invoke(Popup(),new object[]{true});
            CheckFocus(true);
            select.Invoke(Popup(),new object[]{false});
            CheckFocus(false);
            Debug.Log("Invitation preview");
            int gold=state.PersonalGoldOf(officer.id);
            long pile=machine.TrayGold;
            for(int n=0;n<2;n++){
                var popup=Popup();
                var invitation=typeof(TavernInterlude).GetMethod("Invitation",Private);
                string Line(int score)=>(string)invitation.Invoke(popup,new object[]{score});
                Check(Line(29)!=Line(30) && Line(69)!=Line(70),"staff rapport stages");
                popup.transform.Find("Invitation/Yes").GetComponent<Button>().onClick.Invoke();
                var scene=popup.GetComponentInChildren<TavernPerformance>();
                Check(scene && (scene.Duration>5)==(n==1),"matching performance");
                if(n==1)
                {
                    var model=Resources.Load<GameObject>("SilkDance/Close");
                    var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
                    Check(skin && skin.bones.Length==18 && Resources.Load<Texture2D>("SilkDance/Close"),"solo costume");
                    var troupe=Resources.Load<GameObject>("SilkDance/Room").GetComponentInChildren<SkinnedMeshRenderer>();
                    Check(troupe && troupe.bones.Length==18 && troupe.sharedMesh.vertexCount<skin.sharedMesh.vertexCount,"banquet LOD");
                }
                scene.Sample(n==0?1.55f:1.28f);
                var hearts=scene.transform.Find("Affinity");
                Check(hearts && hearts.GetComponent<CanvasGroup>().alpha==1,"staff hearts visible");
                Check(Mathf.Approximately(hearts.GetChild(0).Find("Fill").GetComponent<Image>().fillAmount,.6f),"staff 12 affinity");
                scene.Sample(2.6f);
                Check(hearts.GetComponent<CanvasGroup>().alpha==0,"staff hearts hidden");
                Debug.Log("Performance preview");
                scene.Sample(scene.Duration-.1f);
                if(n==0)scene.transform.parent.Find("Title/Return").GetComponent<Button>().onClick.Invoke();
                else typeof(TavernInterlude).GetMethod("Advance",Private).Invoke(popup,new object[]{7f});
                Check(!Popup(),"return");
                Invite();
            }
            Popup().transform.Find("Invitation/No").GetComponent<Button>().onClick.Invoke();
            Check(!Popup() && state.PersonalGoldOf(officer.id)==gold-30 && machine.TrayGold==pile,"visit fees and decline");
            var account=TavernAccount.Get(state,town);
            var pair=OfficerLife.TavernStaffFor(state,town.Id);
            var bond=account.Bond(officer.id);
            Check(bond.Affinity==12 && bond.DancerAffinity==12,"independent bonds");
            state.OfficerPersonalGold[officer.id]=9;
            Check(!account.Visit(state,officer.id,pair[0]) && bond.Affinity==12,"insufficient");
            bond.DancerAffinity=99;
            int spouses=state.OfficerSpouses.Count;
            account.Invite(state,officer.id,pair[1],"secondary");
            Check(state.OfficerSpouses.Count==spouses,"locked");
            state.OfficerPersonalGold[officer.id]=100;
            Check(account.Visit(state,officer.id,pair[1]) && bond.DancerAffinity==100,"cap");
            TavernHall.Show(host,state,officer,account,new System.Collections.Generic.List<ThreeDragons.Data.Officer>(),null);
            Debug.Log("Staff preview");
            account.Invite(state,officer.id,pair[1],"secondary");
            var next=OfficerLife.TavernStaffFor(state,town.Id);
            Check(state.OfficerSpouses.Count==spouses+1 && state.OfficerSpouses[spouses].FaceSeed==TavernAccount.StaffSeed+pair[1].PortraitNumber,"family");
            Check(next[1].PortraitId!=pair[1].PortraitId && next[1].PortraitId!=pair[0].PortraitId && bond.DancerAffinity==0 && bond.Affinity==12,"replacement");
            account.HostessNumber=5;
            account.HostessFace=0;
            var young=OfficerLife.TavernStaffFor(state,town.Id);
            Check(young[0].PortraitNumber!=5 && young[0].PortraitId!=young[1].PortraitId && bond.Affinity==12,"hostess portrait");
            account.ReplaceStaff(state,true);
            Check(OfficerLife.TavernStaffFor(state,town.Id)[0].PortraitId==young[0].PortraitId,"stable hostess");
            Debug.Log("Tavern checks OK");
        }finally{UnityEngine.Object.Destroy(host.gameObject);}
    }
}