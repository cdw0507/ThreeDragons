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
            Check(room.Opponent(0)!=null && room.Opponent(1)==null,"fixture seats");
            foreach(int index in new[]{1,0}){
                var rival=room.Opponent(index);
                room.transform.Find("Machine"+index).GetComponent<Button>().onClick.Invoke();
                var game=host.GetComponentInChildren<TavernGamblingView>();
                Check(game && (game.transform.Find("GuestSeat")!=null)==(rival!=null),"match seats");
                var scroll=host.GetComponentInChildren<DialogueScroll>();
                if(scroll)UnityEngine.Object.DestroyImmediate(scroll.gameObject);
                typeof(TavernGamblingView).GetMethod("FinishRound",Private).Invoke(game,
                    new object[]{0,10,10,null,null,false});
                UnityEngine.Object.DestroyImmediate(game.gameObject);
                typeof(CityLifeView).GetMethod("ResumeInn",Private).Invoke(view,null);
            }
            var tick=typeof(TavernRoom).GetMethod("Tick",Private);
            for(int i=0;i<1800;i++)tick.Invoke(room,new object[]{.05f});
            Check(room.Served>0 && room.Cleared>0,"table service");
        }finally{UnityEngine.Object.DestroyImmediate(host.gameObject);}
    }

    public static void Play(GameState state)
    {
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
            int callbacks=0;
            void Spin(int payout,bool triple=false,int repayment=0){
                var symbols=new int[,]{{3,4,5},{0,0,triple?0:1},{1,2,4}};
                machine.Spin(symbols,new[]{0,triple?10:payout>0?2:0,0},0,10,payout,repayment,1000,()=>callbacks++);
                Frame(2.35f);
            }
            Spin(7);
            Frame(6);
            int first=Field<int>("_visible");
            Check(first>0 && machine.TrayGold==7,"first");
            Spin(20,false,5);
            Frame(6);
            int second=Field<int>("_visible");
            Check(second>first && machine.TrayGold==22,"accumulate");
            Spin(0);
            Frame(6);
            machine.SetWheel(true);
            machine.SetWheel(false);
            Check(Field<int>("_visible")==second,"preserve");
            Spin(33,true);
            Frame(3.54f);
            Debug.Log("Tavern jackpot frame");
            Frame(6);
            Check(Field<int>("_visible")>=100 && callbacks==4,"jackpot");
            for(int i=0;i<12;i++){Spin(33,true);Frame(6);}
            Check(callbacks==16 && machine.TrayGold==451,"repeated payouts");
            Check(Field<Transform>("_slot").GetComponentsInChildren<MeshFilter>().Length<250,"bounded meshes");
            void Debit(int wallet,int bet,int payout){
                int balance=wallet+(int)machine.TrayGold-bet;
                machine.Spin(new int[3,3],new[]{0,0,0},0,bet,payout,0,balance,()=>callbacks++);
                Frame(.42f);
                Debug.Log("Tray transfer frame");
                Frame(6);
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
            Frame(6);
            state.OfficerPersonalGold[officer.id]=25;
            var field=view.GetComponentInChildren<InputField>();
            field.text="10";
            play.Invoke(view,null);
            Check(machine.Busy && machine.TrayGold==15,"real split tender");
            Frame(6);
            Check(machine.TrayGold==state.PersonalGoldOf(officer.id),"no double credit");
            state.OfficerPersonalGold[officer.id]=1;
            machine.SyncBalance(1);
            field.text="1";
            int before=state.GamblingPlaysOf(officer.id);
            play.Invoke(view,null);
            Check(machine.Busy && state.GamblingPlaysOf(officer.id)==before+1,"one coin");
            play.Invoke(view,null);
            Check(state.GamblingPlaysOf(officer.id)==before+1,"double tap");
            Frame(6);
            state.OfficerPersonalGold[officer.id]=0;
            play.Invoke(view,null);
            Check(!machine.Busy && state.GamblingPlaysOf(officer.id)==before+1,"empty");
            state.OfficerPersonalGold[officer.id]=100;
            for(int n=0;n<12;n++){
                play.Invoke(view,null);
                Check(machine.Busy,"continue "+n);
                Frame(6);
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
            Frame(6);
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
                popup.transform.Find("Invitation/Yes").GetComponent<Button>().onClick.Invoke();
                var scene=popup.GetComponentInChildren<TavernPerformance>();
                Check(scene && (scene.Duration>5)==(n==1),"matching performance");
                scene.Sample(n==0?1.55f:1.28f);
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