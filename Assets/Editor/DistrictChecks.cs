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
        var cities=s.CitiesOf(owner);
        Check(cities.Sum(x=>x.StoredGold)==s.Factions[owner].Gold,"gold");
        Check(cities.Sum(x=>x.StoredRice)==s.RiceStockOf(owner),"rice");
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
            Walk(11,0,Vector2.down);
            Check(count==3 && last==CityFacility.Market,"market");
            Walk(-12,-20,Vector2.up);
            Check(count==4 && last==CityFacility.Residence,"home");
            Walk(-21,-16,Vector2.up);
            Check(count==4,"pass academy on street");
            Walk(-20,-14,Vector2.left);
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
            visit.transform.parent.Find("CityCommands").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check(panel.Find("CityDetail").gameObject.activeInHierarchy,"city commands");
            var commands=panel.Find("CityDetail").GetComponentsInChildren<UnityEngine.UI.Button>()
                .Select(button=>button.name).ToArray();
            Check(!commands.Intersect(new[]{"Cmd_Quarter","Cmd_Market","Cmd_Tavern","Cmd_Academy","Cmd_Residence"}).Any(),"no venue shortcuts");
            Check(typeof(LuoyangView).GetField("pawn",flags).GetValue(visit)!=null,"visitor");
            visit.CloseView();
            Click(c.Id);
            var foreign=map.GetComponentInChildren<LuoyangView>();
            Check(foreign && typeof(LuoyangView).GetField("pawn",flags).GetValue(foreign)==null,"foreign preview");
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
            foreach(var city in dry.Cities.Values)city.StoredRice=0;
            foreach(var faction in dry.Factions.Values.Where(f=>f.Alive && !f.IsPlayer && f.Id!="Neutral"))
                Check(!(bool)aiAttack.Invoke(null,new object[]{dry,faction,new System.Random(7)}),"AI no grain");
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
            for(int step=0;step<8 && map.InTransit;step++)Tick(20);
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
