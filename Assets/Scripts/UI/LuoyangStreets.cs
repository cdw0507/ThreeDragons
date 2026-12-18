using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using V = UnityEngine.Vector3;

namespace ThreeDragons.UI
{
    public enum CityFacility { Farm, Market, Office, Barracks, Tavern, Residence, Houses, Academy }

    // Both modes share these intersections and the same walkable street segments.
    public sealed partial class LuoyangView : IPointerClickHandler
    {
        const int Gate=0, Office=3, Farm=5, Barracks=7, Market=10, Inn=12, HomeLot=14, Homes=16, School=18;
        readonly GatePost?[] posts=new GatePost?[24];
        static V Street(float x,float z) => new V(x,.13f,z);
        static V Doorstep(CityFacility facility)=>CityPlan.Halls[(int)facility].Approach;
        static readonly V[] Roads={
            Street(0,-20),Street(0,-10),Street(0,0),Doorstep(CityFacility.Office),
            Street(-19,0),Doorstep(CityFacility.Farm),Street(19,0),Doorstep(CityFacility.Barracks),
            Street(10,0),Street(6,0),Doorstep(CityFacility.Market),
            Street(-11,-10),Doorstep(CityFacility.Tavern),Street(-11,-20),Doorstep(CityFacility.Residence),
            Street(11,-20),Doorstep(CityFacility.Houses),Street(-21,-10),Doorstep(CityFacility.Academy),
            Street(-21,0),Street(21,0),Street(21,-10),Street(21,-20),Street(-21,-20),
            Street(11,-10),Street(-10,0),Street(-44,0),Street(-21,-15),Street(-44,-6.6f)
        };
        static readonly int[,] Links={
            {0,1},{1,2},{2,3},{2,25},{25,4},{19,26},{26,5},{4,19},{2,9},{9,8},{24,10},{8,6},{6,7},{6,20},
            {1,11},{11,12},{11,17},{1,24},{24,21},{0,13},{13,14},{13,23},{0,15},{26,28},{28,16},
            {15,22},{19,17},{17,27},{27,23},{4,18},{20,21},{21,22}
        };
        static readonly int[] Stops={Farm,Market,Office,Barracks,Inn,HomeLot,Homes,School,Gate};
        static readonly District[] Bits={District.Farm,District.Market,District.Office,District.Barracks};
        readonly System.Random rng=new System.Random();
        readonly Queue<int> route=new Queue<int>();
        readonly Button[] markers=new Button[9];
        readonly Transform[] cones=new Transform[4];
        readonly string[] names=new string[24];
        readonly int[] origins=new int[24], ends=new int[24];
        readonly List<int>[] walks=new List<int>[24];
        GameState state;
        CityState city;
        Officer agent;
        RectTransform panel;
        Transform pawn;
        readonly TavernDancer[] marching=new TavernDancer[24];
        readonly Material[] streetCloth=new Material[6];
        TavernDancer playerModel;
        V lastPlayer;
        float march;

        TavernDancer Equip(Transform parent,int index,TavernDancer.Costume outfit)
        {
            parent.GetComponent<MeshRenderer>().enabled=false;
            var model=TavernDancer.Figure(parent,streetCloth,outfit,index,Layer);
            model.Root.localRotation=Quaternion.Euler(0,180,0);
            return model;
        }
        Text status;
        Button action;
        Action<string> complete;
        Action<CityFacility> visit;
        bool spectator,freeWalk;
        bool spy,finished,started,follow;
        float exposure,progress,clock;
        int here=Gate;
        int homeNode=Gate;
        void GrainPolicy()
        {
            int need=city.MonthlyRations;
            string info=T("쌀 ","Rice ")+city.StoredRice+T("  ·  월 소비 ","  ·  Use/mo ")+need+
                T("  ·  쌀 1당 금 ","  ·  Price ")+CityAccounts.GrainPrice(state,city)+
                T("\n3개월 미만 자동 구매  ·  목표 초과분 자동 판매","\nBuy below 3 months · Sell above target");
            var choices=new List<(string,Action)>();
            foreach(int months in new[]{3,6,12,24}){
                string label=months==3?T("재정 우선","Revenue"):months==6?T("균형","Balanced"):
                    months==12?T("전쟁 대비","War readiness"):T("장기전 대비","Long campaign");
                choices.Add(((months==city.ReserveMonths?"●  ":"")+label+"   "+months+
                    T("개월  ·  쌀 "," months  ·  Rice ")+(months*Math.Max(1,need)),()=>{
                        city.ReserveMonths=months;
                        notice=label+"  "+months+T("개월"," months");
                    }));
            }
            ChoiceSheet.Show(panel,T("군량 비축 방침","Grain reserves"),info,choices);
        }

        int StartingNode()
        {
            if(state==null || city==null || spy || spectator ||
                city.OwnerFactionId!=state.PlayerFactionId)return Gate;
            var player=state.PlayerOfficer??state.RulerOf(state.PlayerFactionId);
            if(player==null || !state.OfficerCity.TryGetValue(player.id,out var stationed) ||
                stationed!=city.Id || state.PrisonerOf.ContainsKey(player.id))return Gate;
            if(player.id==state.PlayerFaction?.RulerOfficerId ||
                player.id==EconomyUnits.DesignatedAutoOfficer(state,city)?.id ||
                CouncilBook.Roster(state,city).FindIndex(o=>o.id==player.id)==0)return Office;
            return HomeLot;
        }

        bool Palace=>homeNode==Office?agent?.id==state.PlayerFaction?.RulerOfficerId:Capital;

        bool fleeing;
        District found;
        bool Capital => city==null || DistrictIntel.IsCapital(state,city);
        static string T(string ko,string en) => L.IsEnglish?en:ko;
        string PlaceName(int i)
        {
            switch(i){
                case 0:return T("농지","Farm");
                case 1:return T("상점","Shop");
                case 2:return (Palace?T("궁전","Palace"):T("관청","Office"))+
                    (homeNode==Office?T(" · 자택"," · Home"):"");
                case 3:return T("병영","Barracks");
                case 4:return T("주점","Inn");
                case 5:return T("자택","Home");
                case 6:return T("민가","Houses");
                case 7:return T("서점","Bookshop");
                default:return T("남문","South gate");
            }
        }

        static List<int> Path(int start,int end)
        {
            int n=Roads.Length;
            var used=new bool[n];
            var prev=new int[n];
            var cost=new float[n];
            for(int i=0;i<n;i++) cost[i]=float.PositiveInfinity;
            cost[start]=0;
            for(int step=0;step<n;step++){
                int a=-1;
                for(int i=0;i<n;i++) if(!used[i] && (a<0 || cost[i]<cost[a])) a=i;
                if(a==end) break;
                used[a]=true;
                for(int j=0;j<Links.GetLength(0);j++){
                    int b=Links[j,0]==a?Links[j,1]:Links[j,1]==a?Links[j,0]:-1;
                    if(b<0 || used[b]) continue;
                    float next=cost[a]+V.Distance(Roads[a],Roads[b]);
                    if(next<cost[b]) {cost[b]=next;prev[b]=a;}
                }
            }
            var path=new List<int>();
            for(int node=end;node!=start;node=prev[node]) path.Add(node);
            path.Add(start);
            path.Reverse();
            return path;
        }

        void PreparePeople(Mesh[] meshes, Material costume)
        {
            var officers=state==null?new List<Officer>():state.OfficersIn(city.Id);
            var jobs=new Dictionary<string,FacilityShift>();
            if(state!=null && !spy && !spectator){
                foreach(var shift in state.FacilityShifts)
                    if(shift.city==city.Id)jobs[shift.officer]=shift;
                if(jobs.Count>0){
                    var working=officers.FindAll(o=>jobs.ContainsKey(o.id));
                    working.AddRange(officers.FindAll(o=>!jobs.ContainsKey(o.id)));
                    officers=working;
                }
            }
            var locals=state==null?new List<CityCommoner>():TaxCaravanSystem.CityCommoners(state,city.Id,20);
            int officerIndex=0, localIndex=0;
            var fan=Own(new Mesh());
            var v=new List<V>{V.zero};
            var triangles=new List<int>();
            for(int i=0;i<=12;i++){
                float angle=(i-6)*.09f;
                v.Add(new V(Mathf.Sin(angle),0,Mathf.Cos(angle))*4.6f);
                if(i>0) triangles.AddRange(new[]{0,i,i+1});
            }
            fan.SetVertices(v);fan.SetTriangles(triangles,0);
            var tint=Own(new Material(Resources.Load<Shader>("LuoyangSight")));
            for(int i=0;i<walkers.Length;i++){
                int kind;
                Officer walkerOfficer=null;
                TavernDancer.Costume? outfit=null;
                if(i<4){
                    origins[i]=new[]{19,20,17,0}[i]; ends[i]=new[]{2,9,21,3}[i];
                    outfit=TavernDancer.Costume.Patrol;
                    kind=0; names[i]=T("순찰병","Guard");
                    if(spy) cones[i]=Place("Sight",fan,tint);
                } else {
                    while(officerIndex<officers.Count && officers[officerIndex]==agent) officerIndex++;
                    if(i<4+Math.Max(5,jobs.Count) && officerIndex<officers.Count){
                        var o=officers[officerIndex++];
                        names[i]=L.Name(o); kind=1;
                        walkerOfficer=streetOfficers[i]=o;
                        outfit=TavernDancer.ForOfficer(state,o);
                        origins[i]=i%2==0?Barracks:Office;
                        ends[i]=i%3==0?HomeLot:Inn;
                        if(jobs.TryGetValue(o.id,out var shift)){
                            if(shift.site==ShiftSite.Wall){
                                posts[i]=shift.post;
                            }else{
                                origins[i]=HomeLot;
                                ends[i]=shift.site==ShiftSite.Farm?Farm:shift.site==ShiftSite.Barracks?Barracks:Market;
                            }
                            names[i]+=" · "+shift.Label+" 근무";
                        }
                    } else {
                        var person=localIndex<locals.Count?locals[localIndex++]:null;
                        residents[i]=person;
                        kind=(person!=null?person.IsMerchant:i%3==0)?3:i%2==0?4:2;
                        names[i]=person!=null?(L.IsEnglish?person.NameEn:person.NameKo):
                            kind==3?T("상인","Trader"):T("주민","Resident");
                        outfit=TavernDancer.ForLocal(kind==3,person?.Female??(i%2==0));
                        origins[i]=kind==3?Gate:i%2==0?Homes:HomeLot;
                        ends[i]=kind==3?Market:i%4<2?Farm:Inn;
                    }
                }
                walks[i]=Path(origins[i],ends[i]);
                walkers[i]=Place(names[i],meshes[kind],costume);
                if(outfit.HasValue)marching[i]=Equip(walkers[i],i,outfit.Value);
                if(walkerOfficer!=null)marching[i].CarryItem(state,walkerOfficer);
            }
            if(state!=null && !spectator) {
                pawn=Place("Player",meshes[0],costume);
                pawn.localPosition=lastPlayer=Roads[here];
                if(here!=Gate)pawn.localRotation=Quaternion.LookRotation(V.back);
                if(agent!=null)playerModel=Equip(pawn,0,TavernDancer.ForOfficer(state,agent));
                if(!spy)playerModel?.CarryItem(state,agent);
                pawn.localScale=V.one*1.12f;
            }
        }

        void DrawPeople(float time)
        {
            if(playerModel!=null){
                float distance=V.Distance(lastPlayer,pawn.localPosition);
                march+=distance*4;
                playerModel.OfficerPose(time,distance>.0001f?Mathf.Sin(march):0);
                lastPlayer=pawn.localPosition;
            }
            for(int i=0;i<walkers.Length;i++){
                if(posts[i].HasValue){
                    var post=posts[i].Value;
                    float distance=Mathf.PingPong(time*1.5f+i,8)-4;
                    var point=plan.PatrolPoint(post,distance);
                    var next=plan.PatrolPoint(post,Mathf.PingPong(time*1.5f+i+.05f,8)-4);
                    walkers[i].localPosition=point;
                    if((next-point).sqrMagnitude>.000001f)walkers[i].localRotation=Quaternion.LookRotation(next-point);
                    marching[i]?.OfficerPose(time,Mathf.Sin(time*8+i));
                    shadows[i].localPosition=point+new V(.49f,.015f,.34f);
                    continue;
                }
                var path=walks[i];
                float length=0;
                for(int j=1;j<path.Count;j++) length+=V.Distance(Roads[path[j]],Roads[path[j-1]]);
                float wait=i<4?0:4;
                float phase=(time*(i<4?1.8f:1.2f+.09f*(i%5))+i*11.3f+i*i*1.26f)%(2*(length+wait));
                bool back=phase>=length+wait;
                float d=phase%(length+wait);
                float pause=d-length;
                bool visible=pause<=1.2f || pause>=wait-1.2f;
                if(walkers[i].gameObject.activeSelf!=visible) {
                    walkers[i].gameObject.SetActive(visible);
                    shadows[i].gameObject.SetActive(visible);
                }
                if(!visible) continue;
                d=Mathf.Min(length,d);
                if(back) d=length-d;
                for(int j=1;j<path.Count;j++){
                    V a=Roads[path[j-1]],b=Roads[path[j]];
                    float span=V.Distance(a,b);
                    if(d>span && j+1<path.Count){d-=span;continue;}
                    V dir=(b-a).normalized*(back?-1:1);
                    V p=V.Lerp(a,b,d/span);
                    p+=V.Cross(V.up,dir)*Mathf.Min(1,Mathf.Min(d,span-d))*(i%3-1)*.65f;
                    if(pause>0){
                        int stop=back?origins[i]:ends[i];
                        int venue=Array.IndexOf(Stops,stop);
                        V door=stop==Gate?V.back:venue>=0?CityPlan.Halls[venue].inward:V.forward;
                        p+=door*(Mathf.Min(pause,wait-pause)*1.45f);
                        dir=pause<wait*.5f?door:-door;
                    }
                    walkers[i].localPosition=p;
                    marching[i]?.OfficerPose(time,Mathf.Sin(time*8+i));
                    walkers[i].localRotation=Quaternion.LookRotation(dir);
                    walkers[i].localScale=V.one*(i<4?1:.88f+.035f*(i%4));
                    shadows[i].localPosition=p+new V(.49f,.015f,.34f);
                    if(i<4 && cones[i]) cones[i].SetPositionAndRotation(walkers[i].position,walkers[i].rotation);
                    break;
                }
            }
        }

        Button Chip(string text, UnityEngine.Events.UnityAction click, float width)
        {
            var b=UiFactory.CreateButton(panel,"District",text,17,new Color(.07f,.17f,.18f,.94f),click);
            var t=(RectTransform)b.transform;
            t.anchorMin=t.anchorMax=new Vector2(.5f,.5f);
            t.sizeDelta=new Vector2(width,40);
            return b;
        }
        Text indicator;
        CityStick stick;
        Vector2 Movement()
        {
            if(stick && stick.Held)return stick.Axis;
            int Key(KeyCode a,KeyCode b)=>Input.GetKey(a)||Input.GetKey(b)?1:0;
            return new Vector2(Key(KeyCode.RightArrow,KeyCode.D)-Key(KeyCode.LeftArrow,KeyCode.A),
                Key(KeyCode.UpArrow,KeyCode.W)-Key(KeyCode.DownArrow,KeyCode.S)).normalized;
        }

        Text surveyTitle;
        Text[] surveyRows;
        void BuildSurvey()
        {
            var box=UiFactory.CreatePanel(panel,"SpyChecklist",new Color(.035f,.08f,.11f,.93f));
            box.anchorMin=box.anchorMax=box.pivot=Vector2.one;
            box.anchoredPosition=new Vector2(-14,-66);
            box.sizeDelta=new Vector2(194,266);
            surveyTitle=UiFactory.CreateText(box,"Completion","",18,UiFactory.Accent,TextAnchor.MiddleCenter);
            UiFactory.Stretch(surveyTitle.rectTransform);
            surveyTitle.rectTransform.offsetMin=new Vector2(0,226);
            surveyRows=new Text[Bits.Length];
            for(int i=0;i<=Bits.Length;i++){
                int node=i==Bits.Length?Gate:Stops[i];
                var b=UiFactory.CreateButton(box,"Survey"+i,i==Bits.Length?T("성문 귀환","Return to gate"):"",16,
                    i==Bits.Length?new Color(.36f,.23f,.1f):UiFactory.PanelLight,()=>Go(node));
                var t=(RectTransform)b.transform;
                t.anchorMin=t.anchorMax=t.pivot=new Vector2(.5f,1);
                t.sizeDelta=new Vector2(178,41);
                t.anchoredPosition=new Vector2(0,-40-i*45);
                if(i<Bits.Length)surveyRows[i]=b.GetComponentInChildren<Text>();
            }
        }

        void RefreshSurvey()
        {
            int done=Count(found);
            surveyTitle.text=T("완료율 ","Progress ")+done*100/Bits.Length+"%  ("+done+"/"+Bits.Length+")";
            for(int i=0;i<Bits.Length;i++){
                bool recorded=(found&Bits[i])!=0;
                var row=surveyRows[i];
                row.color=recorded?new Color(.49f,1,.73f):Color.white;
                row.text=PlaceName(i)+"   "+(recorded?T("완료","Done"):
                    surveying==i && progress>0?(int)(progress*100)+"%":T("미조사","Pending"));
            }
        }

        readonly Text[] gateSigns=new Text[4];
        static string GateLabel(int index)=>index==1?T("서문","West gate"):index==2?T("동문","East gate"):
            index==3?T("북문","North gate"):T("남문","South gate");

        void BuildControls()
        {
            for(int i=0;i<Stops.Length;i++){
                if(spy && i>=4 && i<8 || homeNode==Office && i==5) continue;
                int index=i;
                var sign=UiFactory.CreateText(panel,"BuildingSign",PlaceName(i),13,Color.white,TextAnchor.MiddleCenter);
                sign.rectTransform.anchorMin=sign.rectTransform.anchorMax=Vector2.one*.5f;
                sign.rectTransform.sizeDelta=new Vector2(84,40);
                sign.raycastTarget=!spectator;
                var marker=sign.gameObject.AddComponent<Button>();
                UiPolish.Attach(marker);
                markers[i]=marker;
                marker.transition=Selectable.Transition.None;
                marker.navigation=new Navigation {mode=Navigation.Mode.None};
                marker.targetGraphic=sign;
                marker.onClick.AddListener(()=>Go(Stops[index]));
                sign.fontStyle=FontStyle.Bold;
                sign.color=new Color(1,.91f,.67f);
                sign.gameObject.AddComponent<Outline>().effectColor=new Color(.1f,.06f,.02f,.95f);
            }
            for(int i=1;i<gateSigns.Length;i++){
                var sign=gateSigns[i]=UiFactory.CreateText(panel,"GateSign",GateLabel(i),14,UiFactory.Accent,TextAnchor.MiddleCenter);
                sign.rectTransform.sizeDelta=new Vector2(100,34);
                sign.raycastTarget=false;
                sign.gameObject.AddComponent<Outline>();
            }
            if(spectator){RefreshOverlay();return;}
            if(spy)BuildSurvey();
            stick=CityStick.Create(panel);
            indicator=UiFactory.CreateText(panel,"PlayerName","",17,UiFactory.Accent,TextAnchor.MiddleCenter);
            indicator.text="◆ "+(agent!=null?L.Name(agent):T("방문객","Visitor"));
            indicator.gameObject.AddComponent<Shadow>();
            indicator.raycastTarget=false;
            indicator.rectTransform.anchorMin=indicator.rectTransform.anchorMax=Vector2.one*.5f;
            indicator.rectTransform.sizeDelta=new Vector2(180,30);
            var bar=UiFactory.CreatePanel(panel,"Route",new Color(.045f,.10f,.14f,.95f));
            bar.anchorMin=new Vector2(0,0); bar.anchorMax=new Vector2(1,0);
            bar.pivot=new Vector2(.5f,0);bar.sizeDelta=new Vector2(0,56);bar.anchoredPosition=Vector2.zero;
            status=UiFactory.CreateText(bar,"Status","",17,Color.white,TextAnchor.MiddleLeft);
            UiFactory.Stretch(status.rectTransform);
            status.rectTransform.offsetMin=new Vector2(18,0);
            status.rectTransform.offsetMax=new Vector2(-290,0);
            action=Chip(T("입장","Enter"),Act,126);
            var t=(RectTransform)action.transform;
            t.anchorMin=t.anchorMax=Vector2.right;t.anchoredPosition=new Vector2(-80,28);
            var track=(RectTransform)Chip(T("내 위치","Locate"),()=>{center=pawn.localPosition+V.up;follow=true;dirty=true;},124).transform;
            track.anchorMin=track.anchorMax=Vector2.right;track.anchoredPosition=new Vector2(-217,28);
            RefreshOverlay();
        }

        Vector2 ScreenPoint(V p)
        {
            V v=eye.WorldToViewportPoint(Origin+p);
            if(overscan){
                v.x=.5f+((v.x-.5f)*overscan.width-crop.x)/target.width;
                v.y=.5f+((v.y-.5f)*overscan.height-crop.y)/target.height;
            }
            return new Vector2((v.x-.5f)*panel.rect.width,(v.y-.5f)*panel.rect.height);
        }

        // Project the sign from each roof or gate, independent of camera rotation.
        static readonly V[] Signs=BuildSigns();
        static V[] BuildSigns()
        {
            var signs=new V[Stops.Length];
            for(int i=0;i<CityPlan.Halls.Length;i++){
                var hall=CityPlan.Halls[i];
                signs[i]=hall.Front+V.up*4.1f;
            }
            signs[8]=new V(0,6,-23);
            return signs;
        }

        void RefreshOverlay()
        {
            for(int i=0;i<Stops.Length;i++){
                if(!markers[i]) continue;
                var t=(RectTransform)markers[i].transform;
                Vector2 p=ScreenPoint(Signs[i]);
                bool shown=Mathf.Abs(p.x)<panel.rect.width*.5f-45 && p.y>60-panel.rect.height*.5f &&
                    p.y<panel.rect.height*.5f-82;
                if(t.gameObject.activeSelf!=shown) t.gameObject.SetActive(shown);
                t.anchoredPosition=p;
            }
            for(int i=1;i<gateSigns.Length;i++){
                Vector2 point=ScreenPoint(plan.GateCenter((GatePost)i)+V.up*6);
                gateSigns[i].rectTransform.anchoredPosition=point;
                gateSigns[i].enabled=Mathf.Abs(point.x)<panel.rect.width*.5f-50 &&
                    Mathf.Abs(point.y)<panel.rect.height*.5f-78;
            }
            if(spectator)return;
            indicator.rectTransform.anchoredPosition=ScreenPoint(pawn.localPosition)+Vector2.down*19;
            int place=Nearby();
            bool arrived=route.Count==0 && place>=0;
            string info=route.Count>0?T("이동 중","Walking"):arrived?PlaceName(place):T("거리","Street");
            if(arrived && place==8)
                for(int i=1;i<4;i++)
                    if((plan.GateCenter((GatePost)i)-pawn.localPosition).sqrMagnitude<4)info=GateLabel(i);
            if(spy) {
                RefreshSurvey();
                info+="   "+T("노출 ","Exposure ")+(int)(exposure*100)+"%";
            } else {
                for(int i=0;i<walkers.Length;i++)
                    if(walkers[i].gameObject.activeSelf && V.Distance(walkers[i].localPosition,pawn.localPosition)<1.5f){
                        info+="   ·   "+names[i];break;
                    }
            }
            status.text=info+"   "+(spy && notice==""?T("정문에서 자동 조사 · 성문 밖으로 귀환해야 자료 확보","Survey at doors · Exit via gate to keep intel"):notice);
            action.gameObject.SetActive(!spy || place==8);
            action.interactable=arrived && (!spy || (place==8 && started) ||
                (place<4 && (found&Bits[place])==0 && progress<=0));
            action.GetComponentInChildren<Text>().text=place==8?T("나가기","Exit"):T("입장","Enter");
        }

        static int Count(District d){int n=0;foreach(var bit in Bits) if((d&bit)!=0)n++;return n;}
        string notice="";
        void Go(int node)
        {
            if(finished || fleeing || spectator || summoned) return;
            if(spy && !started && node==Gate)return;
            progress=0;notice="";follow=true;started=true;
            int first=freeWalk?ClosestRoad():here;
            freeWalk=false;
            if(route.Count>0 && V.Distance(pawn.localPosition,Roads[route.Peek()])<
                V.Distance(pawn.localPosition,Roads[here])) first=route.Peek();
            route.Clear();

            foreach(int step in Path(first,node)) route.Enqueue(step);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if(inCell){CellTap(e);return;}
            if(raidOpen || e.dragging || Input.touchCount>1 || (e.position-e.pressPosition).sqrMagnitude>100) return;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,e.position,e.pressEventCamera,out var local))return;
            if(!spy && state!=null && TryResident(local))return;
            if(!pawn)return;
            float best=float.MaxValue;int node=0;
            for(int i=0;i<Roads.Length;i++){
                float d=Vector2.Distance(ScreenPoint(Roads[i]),local);
                if(d<best){best=d;node=i;}
            }
            Go(node);
        }

        readonly Officer[] streetOfficers=new Officer[24];
        readonly CityCommoner[] residents=new CityCommoner[24];
        public Action RaidResolved,ManageOffice,OfficeDetails;
        bool raidOpen;

        bool TryResident(Vector2 point)
        {
            int index=-1;
            float best=24;
            for(int i=4;i<residents.Length;i++)
            {
                if((residents[i]==null && streetOfficers[i]==null) || !walkers[i].gameObject.activeSelf)continue;
                var foot=ScreenPoint(walkers[i].localPosition);
                var head=ScreenPoint(walkers[i].localPosition+V.up*1.7f);
                float d=Vector2.Distance(point,new Vector2(foot.x,Mathf.Clamp(point.y,foot.y,head.y)));
                if(d<best){index=i;best=d;}
            }
            if(index<0)return false;
            if(streetOfficers[index]!=null){
                ResidenceView.ShowProfile(panel,state,streetOfficers[index]);
                return true;
            }
            var person=residents[index];
            var actor=TaxCaravanSystem.RaidActor(state);
            if(actor==null || state.PrisonerOf.ContainsKey(actor.id) || state.DeadOfficers.Contains(actor.id))return false;
            int patrol=0;
            for(int i=0;i<4;i++)
                if(walkers[i].gameObject.activeSelf &&
                    V.Distance(walkers[i].localPosition,walkers[index].localPosition)<4)patrol++;
            bool own=city.OwnerFactionId==state.PlayerFactionId;
            string warning=own?"자국 · 신뢰도와 민심이 내려갑니다.":patrol>0?"발각 시 신뢰도가 내려가며 패배하면 소지금을 잃습니다.":"발각되지 않아 신뢰도가 유지됩니다.";
            var choices=new List<(string,Action)>();
            if(state.RaidedTaxCaravans.Contains(person.Id))warning="이번 달에는 이미 약탈한 대상입니다.";
            else if(patrol>=2)warning="경비가 삼엄합니다. 순찰병이 지나간 뒤 다시 시도하세요.";
            else choices.Add(("약탈 · 일기토",()=>StreetDuel(actor,person,patrol)));
            raidOpen=true;
            ChoiceSheet.Show(panel,(person.IsMerchant?"상인":"시민")+" · "+names[index],
                L.Name(actor)+"   /   대상 소지금 "+person.Gold+"   /   주변 순찰병 "+patrol+"명\n"+warning,choices,0,()=>raidOpen=false);
            return true;
        }

        void StreetDuel(Officer actor,CityCommoner person,int patrol)
        {
            int troops=Math.Min(100,OfficerLife.PrivateTroopsOf(state,actor.id)/100);
            var opponent=new Officer{id="tax_merchant_"+person.Id,name_ko=person.NameKo,name_en=person.NameEn,
                stats=new OfficerStats{might=30+city.Security/4,leadership=35+city.Security/3,intelligence=55,politics=60,charm=50}};
            BattleScreenView.Show(panel,new ManualBattleSetup{
                State=state,CityName=L.Name(city.Def),Attacker=actor,Defender=opponent,DuelOnly=true,
                AttackerTroops=1+troops,DefenderTroops=1+patrol,
                DuelAttackerSoldiers=troops,DuelDefenderSoldiers=patrol,StreetRaid=true,StreetPerson=person,
                OnComplete=battle=>{
                    int before=city.Morale;
                    var result=TaxCaravanSystem.RaidCommonerManual(state,person,patrol,battle,troops,rng);
                    if(result==null){raidOpen=false;return;}
                    RaidResolved?.Invoke();
                    ChoiceSheet.Show(panel,result.Won?"약탈 성공":"약탈 실패",
                        result.Message+"\n신뢰도 "+result.TrustDelta+"   ·   민심 "+(city.Morale-before),
                        new List<(string,Action)>(),0,()=>raidOpen=false);
                }
            });
        }

        void Act()
        {
            if(finished || summoned || route.Count>0) return;
            int i=Nearby();
            if(i<0) return;
            if(i==8){Finish(false);return;}
            if(spy) return;
            CityFacility kind=new[]{CityFacility.Farm,CityFacility.Market,CityFacility.Office,
                CityFacility.Barracks,CityFacility.Tavern,CityFacility.Residence,CityFacility.Houses,CityFacility.Academy}[i];
            if(city!=null && city.OwnerFactionId!=state.PlayerFactionId){
                if(i==0 || i==2 || i==3 || i==5){
                    notice=T("방문객은 출입할 수 없습니다.","Restricted to residents.");
                    return;
                }
                if(i==1){
                    ChoiceSheet.Show(panel,L.Name(city.Def)+" 상점","원정 구매는 한 달에 한 도시만 가능합니다.",
                        new List<(string,Action)>{("상점 방문",()=>{
                            if(OfficerLife.VisitMarket(state,city.Id))visit?.Invoke(CityFacility.Market);
                            else ChoiceSheet.Show(panel,"방문 불가","이미 다른 도시를 방문했거나 이동 중입니다.",new List<(string,Action)>());
                        })});
                    return;
                }
            }
            if(i==2 && city!=null && city.OwnerFactionId==state.PlayerFactionId){
                var options=new List<(string,Action)>();
                if(homeNode==Office && visit!=null)
                    options.Add((T("자택으로","Enter home"),()=>visit(CityFacility.Residence)));
                options.Add((T("행정 보고서","Administration"),()=>DistrictPanel.Show(panel,city,
                    DistrictIntel.Capture(state,city,state.PlayerFactionId,District.Office,0))));
                if(OfficeDetails!=null)options.Add((T("장수·감옥 관리","Officers and prison"),OfficeDetails));
                if(ManageOffice!=null)options.Add((T("담당자 배치","Assignments"),ManageOffice));
                var roster=CouncilBook.Roster(state,city);
                var current=state.Council.Current(state,city);
                if(roster.Count>0 && agent!=null && agent.id==roster[0].id && current?.closed!=true)
                    options.Add((T("회의 소집","Convene council"),()=>Convene(false)));
                if(!spy && !spectator && agent!=null &&
                    (agent.id==state.PlayerFaction.RulerOfficerId || homeNode==Office))
                    options.Add((T("군량 비축 방침","Grain reserves")+" · "+city.ReserveMonths+T("개월"," months"),GrainPolicy));
                var order=state.Council.Order(city.OwnerFactionId);
                string info=T("군주 지시사항","Royal order")+"   "+CouncilBook.Topic(order?.field??-1);
                if(current?.closed==true)info+=T("  ·  이달 회의 종료","  ·  Adjourned");
                ChoiceSheet.Show(panel,PlaceName(2),info,options);
            }else if(i==5 && homeNode==Office){
                notice=T("자택은 "+PlaceName(2)+"에 있습니다.","Your home is at the "+PlaceName(2));
            }else if(i==0 || i==2 || i==3){
                DistrictPanel.Show(panel,city,DistrictIntel.Capture(state,city,state.PlayerFactionId,Bits[i],0));
            } else if(i==6){
                notice=string.Join(" · ",names,9,5);
            } else if(visit!=null){
                visit(kind);
            }
        }

        void Finish(bool caught)
        {
            if(finished) return;
            finished=true;
            if(!spy){CloseView();return;}
            bool escape=Nearby()==8 && route.Count==0;
            District secured=caught?found&District.Farm:escape?found:District.None;
            string msg=T("이동 전 취소 · 비용 없음","Cancelled before moving · No charge");
            if(started){
                var submitted=caught?found:secured;
                msg=state.ApplySpyInfiltrationResult(state.PlayerFactionId,city.OwnerFactionId,city.Id,
                    (submitted&District.Farm)!=0,(submitted&District.Market)!=0,(submitted&District.Office)!=0,
                    caught,0,false,rng,submitted);
                if(msg==null){
                    secured=District.None;
                    msg=T("첩보를 수행할 수 없습니다.","Mission unavailable.");
                }else if(!caught && !escape)
                    msg=T("중도 이탈 · 성문으로 귀환하지 않아 자료를 잃었습니다.","Left before reaching the gate · Intel lost.");
            }
            int n=Count(found), kept=Count(secured);
            string result=T("조사 성공률 ","Survey success ")+n*100/Bits.Length+"% ("+n+"/"+Bits.Length+")"+
                T("   ·   정보 확보율 ","   ·   Intel retained ")+kept*100/Bits.Length+"%";
            Destroy(panel.gameObject);
            complete?.Invoke(result+"\n"+msg);
        }

        int ClosestRoad()
        {
            int best=0;
            for(int j=1;j<Roads.Length;j++)
                if((pawn.localPosition-Roads[j]).sqrMagnitude<(pawn.localPosition-Roads[best]).sqrMagnitude)best=j;
            return best;
        }

        int Nearby()
        {
            V p=pawn.localPosition;
            if(plan!=null)
                for(int i=0;i<4;i++)
                    if((plan.GateCenter((GatePost)i)-p).sqrMagnitude<4)return 8;
            int door=Entrance(p);
            if(door>=0)return door;
            for(int j=0;j<Stops.Length;j++){
                if((p-Roads[Stops[j]]).sqrMagnitude<4)return j;
                if(spy && j<4 && (p-Roads[Stops[j]]).sqrMagnitude<9)return j;
            }
            return -1;
        }

        CityPlan plan;
        V approach;
        bool Clear(V p)=>plan.Clear(p);

        void Walk(Vector2 input,float dt)
        {
            if(fleeing || input.sqrMagnitude==0)return;
            started=follow=freeWalk=true;
            route.Clear();
            notice="";
            V dir=Quaternion.Euler(0,yaw,0)*V.ClampMagnitude(new V(input.x,0,input.y),1);
            V p=pawn.localPosition;
            V dx=V.right*(dir.x*dt*5.8f),dz=V.forward*(dir.z*dt*5.8f);
            if(Clear(p+dx))p+=dx;
            if(Clear(p+dz))p+=dz;
            pawn.localPosition=p;
            pawn.localRotation=Quaternion.LookRotation(dir);
            approach=dir.normalized;
        }

        int Entrance(V p,float margin=0f)
        {
            for(int i=0;i<CityPlan.Halls.Length;i++)
                if(CityPlan.Halls[i].InDoor(p,margin))return i;
            return -1;
        }

        int entered=-1;
        void CheckEntrance()
        {
            V direction=approach;
            approach=V.zero;
            if(spy || spectator || !started)return;
            V position=pawn.localPosition;
            if(entered>=0 && !CityPlan.Halls[entered].InDoor(position,.35f))entered=-1;
            if(route.Count!=0 || entered>=0)return;
            int place=Entrance(position);
            if(place<0 || V.Dot(direction,CityPlan.Halls[place].inward)<.6f)return;
            entered=place;
            Act();
        }

        bool summoned;
        RectTransform escort;
        public void Summon()
        {
            Go(Office);
            summoned=true;
            escort=UiFactory.CreateFullPanel(panel,"Summons",Color.clear);
            escort.GetComponent<Image>().raycastTarget=true;
            notice=T("회의 소집 · 관청으로 이동","Council called");
        }

        void Convene(bool ai)
        {
            var roster=CouncilBook.Roster(state,city);
            if(roster.Count==0)return;
            var meeting=state.Council.Open(state,city,ai?roster[0].id:agent.id);
            if(meeting==null)return;
            entered=2;
            approach=V.zero;
            CouncilHall.Show(panel,state,meeting,ai,()=>{dirty=true;RaidResolved?.Invoke();});
        }

        int surveying=-1;
        void Tick(float dt)
        {
            if(!pawn || finished) return;
            string top=panel.GetChild(panel.childCount-1).name;
            if(top=="Council" || top=="DistrictReport" || top=="Choices")return;
            if(EventSystem.current && EventSystem.current.currentSelectedGameObject &&
                EventSystem.current.currentSelectedGameObject.GetComponent<InputField>())return;
            if(!summoned)Walk(Movement(),dt);
            if(route.Count>0){
                V next=Roads[route.Peek()];
                V dir=next-pawn.localPosition;
                if(dir.sqrMagnitude>.0001f) pawn.localRotation=Quaternion.LookRotation(dir);
                pawn.localPosition=V.MoveTowards(pawn.localPosition,next,dt*5.8f);
                if(pawn.localPosition==next){
                    here=route.Dequeue();
                    int destination=Array.IndexOf(Stops,here);
                    if(route.Count==0 && destination>=0 && destination<CityPlan.Halls.Length){
                        approach=CityPlan.Halls[destination].inward;
                        pawn.localRotation=Quaternion.LookRotation(approach);
                    }
                }
            }
            if(follow){
                var rot=Quaternion.Euler(39,yaw,0);
                V offset=Quaternion.Inverse(rot)*(pawn.localPosition+V.up-center);
                offset.x-=Mathf.Clamp(offset.x,-size*.32f,size*.32f);
                offset.y-=Mathf.Clamp(offset.y,-size*.23f,size*.23f);
                offset.z=0;
                center+=rot*offset*(1-Mathf.Exp(-9*dt));
            }
            if(summoned && route.Count==0){
                summoned=false;
                Destroy(escort.gameObject);
                notice="";
                Convene(true);
                return;
            }
            if(!spy){CheckEntrance();return;}
            if(!started)return;
            if(fleeing){if(route.Count==0) Finish(false);return;}
            bool seen=false;
            foreach(var guard in cones){
                V delta=pawn.position-guard.position;
                if(delta.sqrMagnitude<4.6f*4.6f && V.Dot(delta.normalized,guard.forward)>.858f) seen=true;
            }
            exposure=Mathf.Clamp01(exposure+dt*(seen?1.05f-state.ManualStat(agent,"intelligence")*.006f:-.36f));
            if(exposure>=1){
                bool caught=GameState.RollAutoInfiltrationCapture(state.ManualStat(agent,"might"),
                    city.Security,Capital,rng,OfficerLife.HasHorse(state,agent.id));
                if(caught) {Finish(true);return;}
                exposure=0;Go(Gate);fleeing=true;notice=T("발각 · 성문으로 퇴각","Detected · retreat");
            }
            int area=Nearby();
            if(area!=surveying || route.Count!=0 || fleeing){progress=0;if(!fleeing)notice="";}
            surveying=area;
            if(fleeing || route.Count!=0 || area<0 || area>=4 || (found&Bits[area])!=0)return;
            progress+=dt/1.8f;
            if(progress>=1){
                int i=area;
                found|=Bits[i];progress=0;
                markers[i].GetComponentInChildren<Text>().text="✓ "+PlaceName(i);
                notice=T("조사 완료","Recorded");
            }
        }
    }
}
