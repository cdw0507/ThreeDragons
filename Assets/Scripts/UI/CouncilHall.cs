using System;
using System.Collections.Generic;
using System.Linq;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

namespace ThreeDragons.UI
{
    internal sealed partial class LuoyangGeometry
    {
        public Mesh Chamber(bool palace,int rows)
        {
            int trim=palace?Wine:Jade;
            Box(0,-.3f,0,60,.18f,60,Slate);
            for(int row=0;row<12;row++)
                for(int col=-8;col<=8;col++)
                    Box(col*1.55f+(row%2)*.775f,-.125f,-rows*1.85f-2.42f-row*.78f,
                        1.535f,.115f,.766f,0x646b74,R(.78f,1));
            for(int j=-4*rows-7;j<10;j++)
                if(j*.48f>=-rows*1.85f-2.13f)
                    Box(0,-.06f,j*.48f,19,.06f,.47f,Oak,R(.72f,1));
            Box(0,0,4.35f,20,5,.25f,Ink);
            for(int i=-8;i<=8;i++){
                Box(i,.3f,4.16f,.94f,4,.12f,trim);
                for(int k=-2;k<=2;k++)Box(i+k*.18f,.3f,4.08f,.024f,4,.05f,Oak);
            }
            foreach(int side in new[]{-1,1}){
                for(int i=1;i<=4;i++){
                    float x=side*i*2;
                    Round(x,0,3.86f,.17f,.17f,5,Red);
                    for(int k=0;k<4;k++)Round(x,k*.85f+.3f,3.86f,.19f,.19f,.065f,Brass);
                    Pearl(x,2.65f,3.48f,.26f,.4f,0xff4e23);
                    Round(x,2.05f,3.48f,.045f,.03f,.32f,Gold);
                }
                Box(side*1.21f,.02f,1-.925f*rows,.06f,.012f,1.85f*rows+6,Brass);
                float end=-rows*1.85f-2;
                Box(side*5,0,end,6,.84f,.22f,trim);
                Round(side*2,0,end,.16f,.14f,2.8f,Red);
                Round(side*2,2.65f,end,.2f,.2f,.15f,Brass);
            }
            Box(0,.002f,1-.925f*rows,2.5f,.018f,1.85f*rows+6,trim);
            Box(0,0,2.53f,4,.18f,2.84f,Oak);
            Box(0,.18f,2.73f,3.5f,.16f,2.4f,trim);
            Box(0,.34f,2.92f,1.15f,.49f,.78f,Ink);
            Box(0,.84f,3.28f,1.35f,1.27f,.13f,trim);
            Box(0,2.11f,3.28f,1.55f,.08f,.19f,Brass);
            Box(0,.34f,2,1.73f,.58f,.54f,Ink);
            Box(0,.92f,2,1.94f,.08f,.65f,Brass);
            Box(0,1,2,.77f,.01f,.36f,0xffdfad);
            return Finish();
        }
    }

    public sealed class CouncilHall:MonoBehaviour
    {
        class Attendee
        {
            public Transform root;
            public TavernDancer model;
            public RectTransform tag;
            public V start;
            public float delay;
        }
        readonly List<Attendee> people=new List<Attendee>();
        readonly Material[] cloth=new Material[5];
        Material paint;
        Mesh chamber,figure;
        Transform stage;
        Camera eye;
        RenderTexture target;
        RectTransform room,desk,bubble;
        GameState s;
        CouncilBook.Session m;
        Action done;
        bool ai;
        float elapsed,exitTime=-1,next;
        int rows;
        readonly Color gold=new Color(1,.83f,.49f);
        readonly Color ink=new Color(.065f,.083f,.11f);
        static string T(string a,string b)=>L.IsEnglish?b:a;

        static void Fit(Transform obj,float x,float y,float w,float h)
        {
            var r=(RectTransform)obj;
            r.anchorMin=new Vector2(x,y);
            r.anchorMax=new Vector2(x+w,y+h);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }
        static Text Label(Transform parent,string text,int size,Color color,float x,float y,float w,float h)
        {
            var t=UiFactory.CreateText(parent,"Caption",text,size,color,TextAnchor.MiddleCenter);
            t.resizeTextForBestFit=true;
            t.resizeTextMinSize=10;
            t.resizeTextMaxSize=size;
            t.raycastTarget=false;
            Fit(t.transform,x,y,w,h);
            return t;
        }
        public static CouncilHall Show(RectTransform parent,GameState state,CouncilBook.Session session,bool automatic,Action onDone)
        {
            var panel=UiFactory.CreateFullPanel(parent,"Council",Color.black);
            panel.GetComponent<Image>().raycastTarget=true;
            var hall=panel.gameObject.AddComponent<CouncilHall>();
            hall.s=state;hall.m=session;hall.ai=automatic;hall.done=onDone;
            hall.Assemble();
            hall.Agenda();
            return hall;
        }
        Transform MeshObject(string title,Mesh mesh)
        {
            var go=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=30;
            go.transform.SetParent(stage,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=paint;
            return go.transform;
        }
        void Place(Officer o,V position,float angle,int uniform,string role)
        {
            var a=new Attendee{start=position};
            if(MarriageSystem.IsFemaleOfficer(o.id)){
                if(!figure)figure=new LuoyangGeometry().Person(4);
                a.root=MeshObject(o.id,figure);
            }else{
                if(!cloth[uniform])cloth[uniform]=TavernDancer.Uniform(uniform);
                a.model=new TavernDancer(stage,false,cloth[uniform],true);
                a.root=a.model.Root;
            }
            a.root.localPosition=position;
            a.root.localRotation=Quaternion.Euler(0,angle,0);
            a.tag=UiFactory.CreatePanel(room,"Name",new Color(.055f,.035f,.035f,.86f));
            Label(a.tag,role+"  "+L.Name(o),17,uniform==4?gold:Color.white,0,0,1,1);
            people.Add(a);
        }
        void Assemble()
        {
            stage=new GameObject("Audience").transform;
            stage.position=V.down*1360;
            paint=new Material(Resources.Load<Shader>("TavernEvening"));
            var screen=new GameObject("Court",typeof(RectTransform),typeof(RawImage));
            room=(RectTransform)screen.transform;
            room.SetParent(transform,false);
            Fit(room,0,.32f,1,.68f);
            Canvas.ForceUpdateCanvases();
            float ratio=Mathf.Max(1,room.rect.width/Mathf.Max(1,room.rect.height));
            target=new RenderTexture(1280,Mathf.RoundToInt(1280/ratio),24);
            screen.GetComponent<RawImage>().texture=target;
            eye=new GameObject("Court camera",typeof(Camera)).GetComponent<Camera>();
            eye.enabled=false;
            eye.transform.SetParent(stage,false);
            eye.orthographic=true;
            eye.cullingMask=1<<30;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=ink;
            eye.targetTexture=target;
            eye.aspect=ratio;
            eye.farClipPlane=100;
            var city=s.Cities[m.city];
            var f=s.Factions[m.faction];
            var list=CouncilBook.Roster(s,city);
            var chair=s.Data.OfficerById[m.chair];
            Place(chair,new V(0,.34f,2.82f),0,4,m.royal?T("군주","Ruler"):T("태수","Governor"));
            list.Remove(chair);
            if(m.royal){
                int i=0;
                foreach(var p in CouncilBook.Proposals(s,m)){
                    int side=i%2==0?-1:1;
                    Place(p.author,new V(side*(2.5f+i/2*1.85f),0,2.84f),side*28,3,
                        p.author.id==f.StrategistOfficerId?T("군사","Strategist"):
                        f.AdvisorOfficerIds.Contains(p.author.id)?T("모사","Adviser"):T("대리","Deputy"));
                    list.Remove(p.author);
                    i++;
                }
            }
            rows=1;
            foreach(int side in new[]{-1,1}){
                int n=0;
                foreach(var o in list.Where(o=>CouncilBook.Civil(s,o)==(side<0))){
                    int row=n/3;
                    Place(o,new V(side*(2.15f+n%3*1.9f),0,.28f-row*1.85f),side*116,
                        side<0?2:1,s.RankNameOf(o.id));
                    rows=Math.Max(rows,row+1);
                    n++;
                }
            }
            MeshObject("Hall",chamber=new LuoyangGeometry().Chamber(m.royal,rows));
            eye.transform.rotation=Quaternion.Euler(29,0,0);
            eye.orthographicSize=Mathf.Max(7.5f/ratio,2.6f+.48f*rows);
            eye.transform.localPosition=new V(0,1.12f,1.54f-.93f*rows)-eye.transform.forward*35;
            var banner=UiFactory.CreatePanel(room,"Venue",ink);
            Fit(banner,0,.89f,.175f,.11f);
            Label(banner,L.Name(city.Def)+(m.royal?T("  궁전","  Palace"):T("  관청","  Hall")),21,gold,0,0,1,1);
            Label(room,T("문관","Civil"),20,gold,.01f,.015f,.10f,.09f);
            Label(room,T("무관","Military"),20,gold,.89f,.015f,.10f,.09f);
            Draw();
        }

        void Sheet(string title)
        {
            if(desk){desk.gameObject.SetActive(false);Destroy(desk.gameObject);}
            desk=UiFactory.CreatePanel(transform,"Reports",ink);
            Fit(desk,0,0,1,.32f);
            Label(desk,title,24,gold,.025f,.7f,.95f,.28f);
        }
        void Card(string caption,int index,int count,Action click,Officer portrait=null,bool enabled=true)
        {
            float w=.96f/count;
            var b=UiFactory.CreateButton(desk,"Report",caption,22,new Color(.16f,.22f,.25f),()=>click());
            Fit(b.transform,.027f+w*index,.08f,w-.014f,.57f);
            b.interactable=enabled;
            var label=b.GetComponentInChildren<Text>();
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=11;
            if(portrait!=null){
                var pic=OfficerPortraits.Create(b.transform,portrait,76);
                Fit(pic.transform,count==1?.18f:.025f,.06f,count==1?.074f:.23f,.88f);
                Fit(label.transform,.255f,.04f,.73f,.92f);
            }
        }
        void Agenda()
        {
            if(m.royal && m.field<0){
                var proposals=CouncilBook.Proposals(s,m);
                if(proposals.Count>0){
                    Sheet(T("군주 지시사항   ·   건의 채택","Royal order   ·   Select a proposal"));
                    foreach(var p in proposals){
                        string text=L.Name(p.author)+"   "+CouncilBook.Topic(p.field)+"\n"+L.Name(p.city.Def)+"   "+p.value+" / 100";
                        Card(text,proposals.IndexOf(p),proposals.Count,()=>Seal(p),p.author,!ai);
                    }
                    if(ai)StartCoroutine(After(2,()=>Seal(proposals[0])));
                    return;
                }
            }
            Report();
        }
        System.Collections.IEnumerator After(float seconds,Action act)
        {
            yield return new WaitForSecondsRealtime(seconds);
            act();
        }
        void Seal(CouncilBook.Proposal p)
        {
            if(!s.Council.Seal(s,m,p))return;
            Stamp(L.Name(p.author)+"  +"+CouncilBook.AdviceBonus,Report);
        }
        void Stamp(string text,Action then)
        {
            SoundManager.Ensure().PlaySfx("seal");
            var seal=UiFactory.CreatePanel(desk,"Seal",new Color(.66f,.069f,.045f,.98f));
            Fit(seal,.37f,.12f,.26f,.5f);
            seal.localEulerAngles=V.forward*5;
            Label(seal,T("재가","Approved")+"   "+text,25,Color.white,0,0,1,1);
            StartCoroutine(After(1.35f,then));
        }
        void Report()
        {
            if(m.reviewed){Festival();return;}
            var w=s.Council.Best(s,m);
            Sheet((m.royal?T("세력 전월 실적","Realm · Last month"):
                T("군주 지시사항   ","Royal order   ")+CouncilBook.Topic(m.field)+T("   ·   전월 실적","   ·   Last month")));
            var o=w==null?null:s.Data.OfficerById[w.officer];
            string text=w==null?T("포상 대상 없음   ·   다음","No awards   ·   Next"):
                L.Name(o)+"   "+CouncilBook.Topic(w.field)+"   "+w.points+T("   ·   공적 +","   ·   Merit +")+CouncilBook.ServiceBonus;
            void Award(){
                if(!s.Council.Review(s,m))return;
                if(o==null)Festival();
                else Stamp(L.Name(o)+"  +"+CouncilBook.ServiceBonus,Festival);
            }
            Card(text,0,1,Award,o,!ai);
            if(ai)StartCoroutine(After(2.4f,Award));
        }
        void Festival()
        {
            if(!m.royal || ai){Dismiss();return;}
            Sheet(T("대회 개최   ·   국고  ","Tournament   ·   Treasury  ")+s.PlayerFaction.Gold);
            foreach(bool poetry in new[]{true,false}){
                int n=CouncilBook.Entrants(s,m,poetry).Count;
                Card((poetry?T("문관 시짓기","Poetry"):T("무관 일기토","Duel"))+"   "+n+T("명"," entrants"),
                    poetry?0:1,3,()=>Prize(poetry),null,n>=2);
            }
            Card(T("개최하지 않음","Skip"),2,3,Dismiss);
        }
        void Prize(bool poetry)
        {
            var choices=new List<(string,Action)>();
            void Run(int amount,string item){
                if(!s.Council.Contest(s,m,poetry,amount,item)){Festival();return;}
                var o=s.Data.OfficerById[m.winner];
                Sheet(poetry?T("시짓기 우승","Poetry winner"):T("일기토 우승","Duel winner"));
                Card(L.Name(o)+"   + "+m.prize,0,1,Dismiss,o);
            }
            foreach(int value in new[]{50,100,300})
                if(s.PlayerFaction.Gold>=value)choices.Add((T("국고  ","Treasury  ")+value,()=>Run(value,null)));
            foreach(var item in OfficerLife.ItemsOf(s,m.chair))
                choices.Add((item.Name,()=>Run(0,item.Id)));
            choices.Add((T("대회 생략","Skip"),Dismiss));
            ChoiceSheet.Show(transform,T("우승 상품","Prize"),T("국고   ","Treasury   ")+s.PlayerFaction.Gold,choices);
        }
        void Dismiss()
        {
            if(exitTime>=0)return;
            m.closed=true;
            desk.gameObject.SetActive(false);
            Fit(room,0,0,1,1);
            eye.orthographicSize/=.68f;
            eye.aspect*=.68f;
            eye.targetTexture=null;
            target.Release();
            target.height=Mathf.RoundToInt(1280/eye.aspect);
            target.Create();
            eye.targetTexture=target;
            bubble=UiFactory.CreatePanel(room,"Speech",new Color(1,.91f,.73f));
            Label(bubble,T("이만 회의를 마치겠다.","This council is adjourned."),23,ink,0,0,1,1);
            var pointer=UiFactory.CreatePanel(bubble,"Tail",new Color(1,.91f,.73f));
            Fit(pointer,.484f,-.09f,.032f,.2f);
            pointer.localEulerAngles=V.forward*45;
            float head=eye.WorldToViewportPoint(people[0].root.position+V.up*1.72f).y;
            Fit(bubble,.36f,Mathf.Min(.87f,head+.035f),.28f,.12f);
            int index=0;
            foreach(var a in people.Skip(1).OrderBy(a=>a.start.z).ThenBy(a=>Mathf.Abs(a.start.x)))
                a.delay=index++*.19f;
            exitTime=0;
        }
        void Update()
        {
            elapsed+=Time.unscaledDeltaTime;
            if(exitTime>=0)exitTime+=Time.unscaledDeltaTime;
            if(elapsed<next)return;
            next=elapsed+.033f;
            Draw();
        }
        void Draw()
        {
            bool leaving=exitTime>2;
            if(leaving){
                bubble.gameObject.SetActive(false);
                float pan=Mathf.SmoothStep(0,1,(exitTime-2)/2.3f);
                eye.transform.localPosition=new V(0,1.12f,1.54f-.93f*rows-pan*(3.4f+rows))-eye.transform.forward*35;
            }
            bool finished=leaving;
            for(int i=0;i<people.Count;i++){
                var a=people[i];
                float step=0;
                if(leaving && i>0){
                    float t=exitTime-2-a.delay;
                    int side=a.start.x<0?-1:1;
                    var lane=new V(side*.68f,0,a.start.z-.75f);
                    var gate=new V(side*.68f,0,-rows*1.85f-2.4f);
                    var outside=gate+new V(side*(3+i%4*2),0,-3-i%3);
                    float distance=Mathf.Max(0,t)*4;
                    V pos=a.start;
                    foreach(var dst in new[]{lane,gate,outside}){
                        float len=V.Distance(pos,dst);
                        var p=V.MoveTowards(pos,dst,distance);
                        if(distance>0)a.root.forward=pos-dst;
                        pos=p;
                        if(distance<len)break;
                        distance-=len;
                    }
                    a.root.localPosition=pos;
                    if(pos!=outside){
                        finished=false;
                        if(t>0)step=Mathf.Sin(t*11);
                    }else a.root.gameObject.SetActive(false);
                }
                a.model?.OfficerPose(elapsed+i,step,i==0?1:0);
                a.tag.gameObject.SetActive(!leaving && (exitTime<0 || i!=0));
                if(!leaving){
                    var p=eye.WorldToViewportPoint(a.root.position+V.up*1.91f);
                    float width=Mathf.Min(.125f,.88f/(eye.orthographicSize*eye.aspect));
                    Fit(a.tag,p.x-width/2,Mathf.Min(.92f,p.y),width,.072f);
                }
            }
            eye.Render();
            if(finished){
                enabled=false;
                Destroy(gameObject);
                done?.Invoke();
            }
        }
        void OnDestroy()
        {
            if(eye)eye.targetTexture=null;
            if(stage)Destroy(stage.gameObject);
            if(target){target.Release();Destroy(target);}
            if(chamber)Destroy(chamber);
            if(figure)Destroy(figure);
            if(paint)Destroy(paint);
            foreach(var mat in cloth)if(mat)Destroy(mat);
        }
    }
}
