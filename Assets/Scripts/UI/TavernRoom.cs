using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

namespace ThreeDragons.UI
{
    // The room owns its camera and meshes. Only the game state owns money and relationships.
    public sealed class TavernRoom : MonoBehaviour
    {
        enum Phase { Waiting, Eating, Leaving, Playing, Returning }
        sealed class Actor
        {
            public Officer person;
            public Transform root,body,cup,food;
            public Transform[] arm=new Transform[2],leg=new Transform[2];
            public RectTransform hit;
            public Text label;
            public V table;
            public int slot=-1;
            public Phase phase;
            public float time,seat,stride;
            public Queue<V> path=new Queue<V>();
            public V Chair=>table+V.forward;
            public V Side=>table+V.right*1.22f;
        }

        const float Aisle=-.4f;
        readonly List<Actor> visitors=new List<Actor>();
        readonly Actor[] slots=new Actor[2];
        readonly RectTransform[] signs=new RectTransform[2];
        readonly Text[] captions=new Text[2];
        readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        readonly List<Officer> waiting=new List<Officer>();
        int nextGuest;
        float half,clock,nextFrame,toast;
        public void Toast(){toast=5f;}
        Transform stage;
        Camera eye;
        Material paint;
        RenderTexture output;
        RectTransform panel;
        Actor hostess,service;
        float serving;
        bool clearing;
        Func<bool> paused;
        public int TableCount {get;private set;}
        public int Served {get;private set;}
        public int Cleared {get;private set;}

        V Machine(int i)=>new V(half-3.89f+i*2.45f,0,2.66f);
        V Counter=>new V(half-2.63f,0,-1.92f);
        static V Lane(V p)=>new V(p.x,0,Aisle);
        static readonly int[] Coats={0x237c72,0x973c29,0x3d5981,0xad6b26,0x85416a,0x507442};

        Transform Part(string id,Transform parent,V pos,Func<LuoyangGeometry,Mesh> create)
        {
            if(!meshes.TryGetValue(id,out var mesh))meshes[id]=mesh=create(new LuoyangGeometry());
            var go=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=30;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=paint;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=pos;
            return go.transform;
        }

        Actor Person(int index,V position)
        {
            bool lady=index<0;
            var a=new Actor{root=new GameObject(lady?"Hostess":"Officer").transform};
            a.root.SetParent(stage,false);
            a.root.localPosition=position;
            int robe=lady?0x9b2035:Coats[index%Coats.Length];
            if(lady){
                a.body=Part("Coat",a.root,V.up,g=>g.InterludePart("Coat",true));
                Part("Face",a.body,V.up*.49f,g=>g.InterludePart("Face",true));
                Part("Skirt",a.body,V.zero,g=>g.InterludePart("Skirt",true));
                a.body.localScale=new V(1.23f,1.08f,1.23f);
            }else{
                a.body=Part("Robe"+index,a.root,V.up,g=>g.InnOfficer(robe,index));
                a.cup=Part("Cup",a.root,V.zero,g=>g.InterludePart("Cup",false));
            }
            for(int i=0;i<2;i++){
                a.arm[i]=Part("Sleeve"+robe,a.root,V.zero,g=>g.InnLimb(robe,false));
                if(!lady)a.leg[i]=Part("Boot"+robe,a.root,V.zero,g=>g.InnLimb(robe,true));
            }
            return a;
        }

        static void Limb(Transform t,V from,V to)
        {
            t.localPosition=from;
            t.localRotation=Quaternion.FromToRotation(V.up,to-from);
            t.localScale=new V(1,(to-from).magnitude,1);
        }

        void Pose(Actor a,float dt)
        {
            bool lady=a==hostess,walking=a.path.Count>0;
            bool sitting=!lady && (a.phase==Phase.Waiting || a.phase==Phase.Eating);
            a.seat=Mathf.MoveTowards(a.seat,sitting?1:0,dt*3);
            if(walking)a.stride+=dt*10;
            float step=walking?Mathf.Sin(a.stride):0;
            float lean=lady && serving>0?Mathf.Sin(serving*Mathf.PI/.65f):0;
            float y=(lady?1.08f:.86f)-a.seat*.34f+.045f*Mathf.Abs(step);
            a.body.localPosition=new V(0,y,0);
            a.body.localRotation=Quaternion.Euler(-lean*18,0,0);
            float sip=a.phase==Phase.Eating?Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Sin((toast>0?toast:a.time)*1.9f)*1.7f)):0;
            for(int i=0;i<2;i++){
                int side=i==0?-1:1;
                var shoulder=new V(.255f*side,y+(lady?.39f:.59f),-.02f);
                var hand=shoulder+new V(.08f*side,-.53f,-.115f+.22f*step*side);
                if(!lady){
                    var hip=new V(.132f*side,y,0);
                    var knee=new V(hip.x,.405f,-a.seat*.41f+side*step*.185f);
                    Limb(a.leg[i],hip,knee);
                    Limb(shins[a.leg[i]],knee,new V(hip.x,.09f,knee.z+step*side*.13f-.055f));
                    hand=V.Lerp(hand,new V(side*.29f,.94f,-.51f),a.seat);
                    if(a.phase==Phase.Playing)hand=shoulder+new V(.055f*side,-.11f,-.48f+.07f*Mathf.Sin(clock*7+side));
                    if(i==1){
                        hand=V.Lerp(hand,new V(.09f,1.36f,-.39f),sip);
                        a.cup.gameObject.SetActive(a.phase==Phase.Eating);
                        a.cup.localPosition=hand;
                        a.cup.localRotation=Quaternion.Euler(sip*38,0,0);
                    }
                }else hand+=new V(0,.13f*lean,-.5f*lean);
                Limb(a.arm[i],shoulder,hand);
            }
        }

        RectTransform Hit(string id,string caption,float width,float height,Action action,out Text label)
        {
            var r=UiFactory.CreatePanel(panel,id,Color.clear);
            r.sizeDelta=new Vector2(width,height);
            var button=r.gameObject.AddComponent<Button>();
            button.transition=Selectable.Transition.None;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>{if(!paused())action();});
            var bg=UiFactory.CreatePanel(r,"Tag",new Color(.09f,.037f,.026f,.9f));
            bg.anchorMin=bg.anchorMax=bg.pivot=new Vector2(.5f,1);
            bg.sizeDelta=new Vector2(width,31);
            label=UiFactory.CreateText(bg,"Name",caption,16,new Color(1,.87f,.58f),TextAnchor.MiddleCenter);
            UiFactory.Stretch(label.rectTransform);
            label.resizeTextForBestFit=true;label.resizeTextMinSize=11;label.resizeTextMaxSize=17;
            label.raycastTarget=false;
            return r;
        }

        public Officer Opponent(int i)=>slots[i]?.phase==Phase.Playing?slots[i].person:null;

        void Shell(int tier,int venue)
        {
            half=6.7f+tier*1.5f;
            stage=new GameObject("Wine hall").transform;
            stage.position=V.down*740;
            paint=new Material(Resources.Load<Shader>("TavernEvening"));
            Part("Room",stage,V.zero,g=>g.InnShell(half,tier,venue));
            eye=new GameObject("Hall camera",typeof(Camera)).GetComponent<Camera>();
            eye.transform.SetParent(stage,false);
            eye.enabled=false;eye.orthographic=true;eye.cullingMask=1<<30;
            eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.105f,.048f,.045f);
            eye.nearClipPlane=.1f;eye.farClipPlane=45;eye.allowHDR=false;
            eye.transform.localRotation=Quaternion.Euler(37,0,0);
            eye.transform.localPosition=new V(0,1.3f,0)-eye.transform.forward*22;
        }

        // A stationary room only needs a new frame after resizing.
        public static RectTransform Facility(RectTransform root,int venue,Action close)
        {
            var scene=new GameObject("Interior",typeof(RectTransform),typeof(RawImage));
            scene.transform.SetParent(root,false);
            var room=scene.AddComponent<TavernRoom>();
            room.panel=(RectTransform)scene.transform;
            UiFactory.Stretch(room.panel);
            room.Shell(1,venue);
            var keeper=room.Person(venue,new V(0,0,2.1f));
            for(int i=0;i<2;i++)room.shins.Add(keeper.leg[i],room.Part("Shin",keeper.root,V.zero,g=>g.InnLimb(0x372635,true)));
            room.Pose(keeper,0);
            var menu=UiFactory.CreateFullPanel(root,"Details",new Color(.055f,.03f,.025f,.88f));
            menu.gameObject.SetActive(false);
            string label=venue==2?"서원 · 서적과 문관":venue==3?"자택 · 가솔 관리":"시장 · 물품 구입";
            Button open=null;
            open=UiFactory.CreateButton(room.panel,"Counter",label,22,UiFactory.PanelLight,
                ()=>{open.gameObject.SetActive(false);menu.gameObject.SetActive(true);});
            ((RectTransform)open.transform).sizeDelta=new Vector2(268,60);
            UiFactory.CreateBackButton(root,()=>{
                if(menu.gameObject.activeSelf){menu.gameObject.SetActive(false);open.gameObject.SetActive(true);}
                else close();
            });
            return menu;
        }

        public void Build(CityState city,List<Officer> guests,string name,Func<bool> block,
            Action speak,Action<Officer> talk,Action<int> play)
        {
            paused=block;
            panel=(RectTransform)transform;
            int tier=TavernAccount.Tier(city);
            Shell(tier,1);
            for(int i=0;i<2;i++){
                int number=i;
                Part("Slot",stage,Machine(i),g=>g.InnSlot());
                signs[i]=Hit("Machine"+i,"",132,158,()=>play(number),out captions[i]);
            }
            TableCount=4+tier*2;
            for(int i=0;i<TableCount;i++){
                var table=new V(-half+1.65f+i/2*3.02f,0,i%2==0?1.19f:-3.03f);
                Part("Table",stage,table,g=>g.InnTable());
                if(i>=guests.Count)continue;
                var a=Person(i,table+V.forward);
                for(int j=0;j<2;j++){
                    var shin=Part("Shin",a.root,V.zero,g=>g.InnLimb(0x372635,true));
                    a.leg[j].gameObject.name="Thigh";
                    shins.Add(a.leg[j],shin);
                }
                a.table=table;a.person=guests[i];a.seat=1;
                a.food=Part("Food",stage,table+V.up*.83f,g=>g.InnFood());
                a.food.gameObject.SetActive(false);
                a.hit=Hit("Guest"+i,L.Name(a.person),94,116,()=>talk(a.person),out a.label);
                visitors.Add(a);
            }
            for(int i=TableCount;i<guests.Count;i++)waiting.Add(guests[i]);
            hostess=Person(-1,Counter);
            hostess.hit=Hit("Hostess","주모 · "+name,122,144,speak,out hostess.label);
            if(visitors.Count>1)StartPlaying(visitors[visitors.Count-1],0);
            Frame(0);
        }

        readonly Dictionary<Transform,Transform> shins=new Dictionary<Transform,Transform>();

        void StartPlaying(Actor a,int slot)
        {
            slots[slot]=a;a.slot=slot;a.phase=Phase.Playing;a.time=0;a.seat=0;
            a.root.localPosition=Machine(slot)-V.forward*1.06f;
            a.root.localRotation=Quaternion.Euler(0,180,0);
        }

        static bool Move(Actor a,float dt,float speed)
        {
            if(a.path.Count==0)return true;
            V dest=a.path.Peek(),p=a.root.localPosition;
            if((p-dest).sqrMagnitude>.001f)a.root.localRotation=Quaternion.LookRotation(p-dest);
            a.root.localPosition=V.MoveTowards(p,dest,dt*speed);
            if(a.root.localPosition==dest)a.path.Dequeue();
            return a.path.Count==0;
        }

        void Guest(Actor a,float dt)
        {
            a.time+=dt;
            if(a.phase==Phase.Eating && a.time>6){
                int slot=nextGuest%2;
                if(slots[slot]!=null)slot=1-slot;
                if(slots[slot]!=null)return;
                nextGuest++;
                a.phase=Phase.Leaving;a.slot=slot;slots[slot]=a;
                var side=a.Chair+V.right*1.22f;
                a.path.Enqueue(side);a.path.Enqueue(Lane(side));a.path.Enqueue(Lane(Machine(slot)));
                a.path.Enqueue(Machine(slot)-V.forward*1.06f);
            }
            if(a.phase==Phase.Leaving && a.seat==0 && Move(a,dt,2.25f))StartPlaying(a,a.slot);
            if(a.phase==Phase.Playing && a.time>7 && !a.food.gameObject.activeSelf){
                slots[a.slot]=null;a.slot=-1;a.phase=Phase.Returning;
                if(waiting.Count>0){
                    waiting.Add(a.person);a.person=waiting[0];waiting.RemoveAt(0);
                    a.label.text=L.Name(a.person);
                }
                var side=a.Chair+V.right*1.22f;
                a.path.Enqueue(Lane(a.root.localPosition));a.path.Enqueue(Lane(side));
                a.path.Enqueue(side);a.path.Enqueue(a.Chair);
            }
            if(a.phase==Phase.Returning && Move(a,dt,2.25f)){
                a.phase=Phase.Waiting;a.time=0;
                a.root.localRotation=Quaternion.identity;
            }
        }

        Actor LongestWait()
        {
            Actor first=null;
            foreach(var a in visitors)
                if(a.phase==Phase.Waiting && (first==null || first.time<a.time))first=a;
            return first;
        }

        void Serve(float dt)
        {
            if(service==null){
                if(!Move(hostess,dt,3.1f))return;
                service=visitors.Find(a=>a.food.gameObject.activeSelf && a.phase==Phase.Leaving && a.seat==0)
                    ??visitors.Find(a=>a.food.gameObject.activeSelf && a.phase==Phase.Playing)
                    ??LongestWait();
                if(service==null){
                    if(hostess.root.localPosition!=Counter){
                        hostess.path.Enqueue(Lane(Counter));hostess.path.Enqueue(Counter);
                    }else hostess.root.localRotation=Quaternion.identity;
                    return;
                }
                clearing=service.food.gameObject.activeSelf;
                hostess.path.Enqueue(Lane(hostess.root.localPosition));
                hostess.path.Enqueue(Lane(service.Side));hostess.path.Enqueue(service.Side);
            }
            if(!Move(hostess,dt,3.1f))return;
            hostess.root.localRotation=Quaternion.Euler(0,90,0);
            serving+=dt;
            if(serving<.65f)return;
            service.food.gameObject.SetActive(!clearing);
            if(clearing)Cleared++;
            else {service.phase=Phase.Eating;service.time=0;Served++;}
            hostess.path.Enqueue(Lane(service.Side));
            service=null;serving=0;
        }

        void Tag(RectTransform hit,V point)
        {
            var p=eye.WorldToViewportPoint(stage.position+point);
            hit.anchoredPosition=Vector2.Scale(new Vector2(p.x-.5f,p.y-.5f),panel.rect.size);
        }

        void Tick(float dt)
        {
            clock+=dt;
            toast=Mathf.Max(0,toast-dt);
            foreach(var a in visitors){
                if(toast<=0)Guest(a,dt);
                Pose(a,dt);
                a.hit.gameObject.SetActive(a.phase!=Phase.Playing);
            }
            if(toast<=0)Serve(dt);
            Pose(hostess,dt);
        }

        void Frame(float dt)
        {
            var size=panel.rect.size;
            if(size.x<1||size.y<1)return;
            float aspect=size.x/size.y;
            int width=Mathf.Clamp(Screen.width,960,1920),height=Mathf.RoundToInt(width/aspect);
            if(!output || output.width!=width || output.height!=height){
                if(output){eye.targetTexture=null;output.Release();Destroy(output);}
                eye.targetTexture=output=new RenderTexture(width,height,24);
                GetComponent<RawImage>().texture=output;
            }
            eye.aspect=aspect;eye.orthographicSize=Mathf.Max(4.76f,(half+.18f)/aspect);
            if(hostess==null){eye.Render();return;}
            Tick(dt);
            foreach(var actor in visitors)
                Tag(actor.hit,actor.root.localPosition+V.up*1.28f);

            Tag(hostess.hit,hostess.root.localPosition+V.up*1.38f);
            for(int i=0;i<2;i++){
                var rival=Opponent(i);
                captions[i].text=rival==null?"슬롯 "+(i+1)+" · 혼자":L.Name(rival)+" · 대결";
                Tag(signs[i],Machine(i)+V.up*1.38f);
            }
            eye.Render();
        }

        Vector2 lastSize;
        float last;
        void Update()
        {
            float now=Time.unscaledTime;
            if(eye && hostess==null){
                if(lastSize!=panel.rect.size){lastSize=panel.rect.size;Frame(0);}
                return;
            }
            if(!eye || paused()){last=now;return;}
            if(now<nextFrame)return;
            nextFrame=now+1f/30;
            Frame(Mathf.Min(.1f,now-last));last=now;
        }

        void OnDestroy()
        {
            if(eye)eye.targetTexture=null;
            if(stage){stage.gameObject.SetActive(false);Destroy(stage.gameObject);}
            if(output){output.Release();Destroy(output);}
            foreach(var mesh in meshes.Values)Destroy(mesh);
            if(paint)Destroy(paint);
        }
    }
}
