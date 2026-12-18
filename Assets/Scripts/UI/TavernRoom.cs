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
            public TavernDancer server,officer;
            public Actor order;
            public float serving;
            public bool clearing;
            public V home;
            public Transform root,cup,food,book;
            public AffinityHearts meter;
            public Payment payment;
            public float bond,spin,initial,goal,elapsed=3;
            public CanvasGroup bubble;
            public Text reaction;
            public int phrase;
            public bool purchased,rested;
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
        readonly Actor[] slots=new Actor[4];
        readonly RectTransform[] signs=new RectTransform[4];
        readonly Text[] captions=new Text[4];
        readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        readonly List<Officer> waiting=new List<Officer>();
        int nextGuest;
        float half,clock,nextFrame,toast;
        public void ManagerLabel(bool owned,string name){if(hostess!=null)hostess.label.text=(owned?"지점장 · ":"주모 · ")+name;}
        public void Toast(){toast=5f;}
        Transform stage;
        Camera eye;
        Material paint;
        RenderTexture output;
        RectTransform panel;
        Actor hostess,attendant;
        Material jade,crimson;
        readonly Material[] uniforms=new Material[6];
        Func<bool> paused;
        public int TableCount {get;private set;}
        public int Served {get;private set;}
        public int Cleared {get;private set;}

        V Machine(int i)=>new V(half-8.79f+i*2.45f,0,2.66f);
        V Counter=>new V(half-2.63f,0,-1.92f);
        static V Lane(V p)=>new V(p.x,0,Aisle);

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

        Actor Person(int index,V position,Officer person=null)
        {
            var a=new Actor{root=new GameObject("Officer").transform,person=person};
            a.root.SetParent(stage,false);
            a.root.localPosition=position;
            a.cup=Part("Cup",a.root,V.zero,g=>g.InterludePart("Cup",false));
            Dress(a,index);
            return a;
        }

        void Dress(Actor a,int index)
        {
            var outfit=a.person!=null?TavernDancer.ForOfficer(state,a.person):
                index==3?TavernDancer.Costume.Citizen:index==2?TavernDancer.Costume.Scholar:TavernDancer.Costume.Merchant;
            if(a.officer!=null){
                if(a.officer.Outfit==outfit){
                    if(a.person!=null)a.officer.CarryItem(state,a.person);
                    return;
                }
                a.officer.Root.gameObject.SetActive(false);
                Destroy(a.officer.Root.gameObject);
            }
            a.officer=TavernDancer.Figure(a.root,uniforms,outfit,index);
            if(a.person!=null)a.officer.CarryItem(state,a.person);
        }

        void Pose(Actor a,float dt)
        {
            bool walking=a==hero?moving:a.path.Count>0;
            bool sitting=a.phase==Phase.Waiting || a.phase==Phase.Eating;
            a.seat=Mathf.MoveTowards(a.seat,sitting?1:0,dt*3);
            if(walking)a.stride+=dt*10;
            float step=walking?Mathf.Sin(a.stride):0;
            float sip=!school && a.phase==Phase.Eating?Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Sin((toast>0?toast:a.time)*1.9f)*1.7f)):0;
            a.cup.gameObject.SetActive(!school && a.phase==Phase.Eating);
            a.officer.OfficerPose(clock,step,a.seat,sip,a.phase==Phase.Playing,
                a.book && a.book.gameObject.activeSelf,a.cup);
        }

        RectTransform Hit(string id,string caption,float width,float height,Action action,out Text label)
        {
            var r=UiFactory.CreatePanel(panel,id,Color.clear);
            r.sizeDelta=new Vector2(width,height);
            var button=r.gameObject.AddComponent<Button>();
            UiPolish.Attach(button);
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
            half=6.7f+tier*1.5f+(venue==1?2.45f:0);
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
        public static RectTransform Facility(RectTransform root,int venue,Action close,Officer owner,GameState game)
        {
            var scene=new GameObject("Interior",typeof(RectTransform),typeof(RawImage));
            scene.transform.SetParent(root,false);
            var room=scene.AddComponent<TavernRoom>();
            room.state=game;
            room.panel=(RectTransform)scene.transform;
            UiFactory.Stretch(room.panel);
            room.Shell(1,venue);
            var keeper=room.Person(venue,new V(0,0,2.1f));
            room.Pose(keeper,0);
            var menu=UiFactory.CreateFullPanel(root,"Details",new Color(.055f,.03f,.025f,.88f));
            menu.gameObject.SetActive(false);
            string label=venue==2?"서점 · 서적과 문관":venue==3?"자택 · 가솔 관리":"상점 · 물품 구입";
            Button open=null;
            open=UiFactory.CreateButton(room.panel,"Counter",label,22,UiFactory.PanelLight,
                ()=>{open.gameObject.SetActive(false);menu.gameObject.SetActive(true);});
            var counter=(RectTransform)open.transform;
            counter.anchorMin=counter.anchorMax=new Vector2(.5f,0);
            counter.anchoredPosition=new Vector2(0,68);
            counter.sizeDelta=new Vector2(268,60);
            UiFactory.CreateBackButton(root,()=>{
                if(menu.gameObject.activeSelf){menu.gameObject.SetActive(false);open.gameObject.SetActive(true);}
                else close();
            });
            room.paused=()=>menu.gameObject.activeSelf||DialogueScroll.IsOpen;
            room.Spawn(owner);
            return menu;
        }

        public void Build(GameState game,Officer owner,CityState city,List<Officer> guests,string name,Func<bool> block,
            Action speak,Action dance,Action<Officer> talk,Action<int> play,Action<int> purchase)
        {
            paused=block;
            panel=(RectTransform)transform;
            int tier=TavernAccount.Tier(city);
            state=game;
            school=name==null;
            buy=purchase;
            Shell(tier,school?2:1);
            if(school)BuildShelf();
            else
            for(int i=0;i<slots.Length;i++){
                int number=i;
                if(i<2)Part("Slot",stage,Machine(i),g=>g.InnSlot());
                else Part("Roulette",stage,Machine(i),g=>g.InnRoulette());
                signs[i]=Hit("Machine"+i,"",132,158,()=>play(number),out captions[i]);
            }
            TableCount=4+tier*2;
            Spawn(owner);
            if(hero!=null){
                hero.hit.GetComponent<CanvasGroup>().blocksRaycasts=true;
                hero.hit.GetComponent<Button>().onClick.AddListener(()=>{if(!paused())talk(owner);});
            }
            for(int i=0;i<TableCount;i++){
                var table=new V(-half+1.65f+i/2*3.02f,0,i%2==0?1.19f:-3.03f);
                Part("Table",stage,table,g=>g.InnTable());
                tables.Add(table);
                if(school)Part("Inkstone",stage,table+V.up*.83f,g=>g.Writing());
                if(i>=guests.Count)continue;
                var a=Person(i,table+V.forward,guests[i]);
                a.table=table;a.seat=1;
                if(school){
                    a.book=Part("Reading",a.root,V.zero,g=>g.Volume(0,true));
                    a.book.gameObject.SetActive(false);
                    a.phase=Phase.Eating;
                    a.time=-i*2f;
                }else{
                a.food=Part("Food",stage,table+V.up*.83f,g=>g.InnFood());
                a.food.gameObject.SetActive(false);
                }
                a.hit=Hit("Guest"+i,L.Name(a.person),94,116,()=>talk(a.person),out a.label);
                Decorate(a);
                visitors.Add(a);
            }
            for(int i=TableCount;i<guests.Count;i++)waiting.Add(guests[i]);
            if(!school){
            Actor Server(string title,V home,Material cloth){
                var a=new Actor{home=home,root=new GameObject(title).transform};
                a.root.SetParent(stage,false);
                a.root.localPosition=home;
                a.server=new TavernDancer(a.root,false,cloth);
                a.cup=Part("Tray",a.server.Root,V.zero,g=>g.InnFood());
                a.cup.localScale=V.one*.46f;
                return a;
            }
            jade=new Material(Resources.Load<Shader>("SilkDance/Silk"));
            jade.SetFloat("_Jade",1);
            jade.SetFloat("_Collar",stage.position.y+1.39f);
            crimson=new Material(jade);
            crimson.SetFloat("_Jade",0);
            hostess=Server("Hostess",Counter,jade);
            attendant=Server("Dancer",Counter+V.left*1.62f,crimson);
            staffBond=owner==null?null:TavernAccount.Get(state,city).Bond(owner.id);
            hostess.hit=Hit("Hostess","주모 · "+name,122,144,speak,out hostess.label);
            Decorate(hostess);
            var dancer=OfficerLife.TavernStaffFor(state,city.Id)[1];
            attendant.hit=Hit("Dancer","무희 · "+dancer.Name,119,144,dance,out attendant.label);
            Decorate(attendant);
            var gambler=visitors.FindLast(a=>state.PersonalGoldOf(a.person.id)>=5);
            if(visitors.Count>1 && gambler!=null)StartPlaying(gambler,0);
            var spinner=visitors.FindLast(a=>a!=gambler && state.PersonalGoldOf(a.person.id)>=5);
            if(visitors.Count>2 && spinner!=null)StartPlaying(spinner,2);
            }
            Frame(0);
        }


        void StartPlaying(Actor a,int slot)
        {
            slots[slot]=a;a.slot=slot;a.spin=0;a.phase=Phase.Playing;a.time=0;a.seat=0;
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
                if(state.PersonalGoldOf(a.person.id)<5)return;
                int slot=nextGuest%slots.Length;
                for(int n=0;n<slots.Length && slots[slot]!=null;n++)slot=(slot+1)%slots.Length;
                if(slots[slot]!=null)return;
                nextGuest=slot+1;
                a.phase=Phase.Leaving;a.slot=slot;slots[slot]=a;
                var side=a.Chair+V.right*1.22f;
                a.path.Enqueue(side);a.path.Enqueue(Lane(side));a.path.Enqueue(Lane(Machine(slot)));
                a.path.Enqueue(Machine(slot)-V.forward*1.06f);
            }
            if(a.phase==Phase.Leaving && a.seat==0 && Move(a,dt,2.25f))StartPlaying(a,a.slot);
            if(a.phase==Phase.Playing && a.time>=a.spin+3 && a.time<=7){
                a.spin=a.time;
                if(state.SpendPersonalGold(a.person.id,5)){
                    Paid(a,5);
                    int award=a.slot>=2?(random.Next(2)==0?10:0):(int)TavernGamblingView.Roll(random,5,state.ManualStat(a.person,"intelligence"),grid,rates);
                    int paid=Math.Min(award,int.MaxValue-state.PersonalGoldOf(a.person.id));
                    state.AddPersonalGold(a.person.id,paid);
                    OfficerLife.RecordExpense(state,a.person.id,5-paid);
                }
            }
            if(a.phase==Phase.Playing && a.time>7 && !a.food.gameObject.activeSelf){
                slots[a.slot]=null;a.slot=-1;a.phase=Phase.Returning;
                if(waiting.Count>0){
                    a.payment?.Hide();
                    waiting.Add(a.person);a.person=waiting[0];waiting.RemoveAt(0);Dress(a,visitors.IndexOf(a));
                    a.label.text=L.Name(a.person);a.bond=a.goal=Bond(a);a.elapsed=3;a.meter.Show(a.bond,3);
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

        // Separate lanes and reservations keep the two servers off each other's orders.
        void Serve(Actor a,Actor other,float dt)
        {
            V AislePoint(V p)=>Lane(p)+V.forward*(a==hostess?.31f:-.31f);
            if(a.order==null){
                if(!Move(a,dt,2.9f))return;
                Actor next=null;
                foreach(var guest in visitors){
                    if(guest==other.order)continue;
                    if(guest.food.gameObject.activeSelf && (guest.phase==Phase.Playing ||
                        guest.phase==Phase.Leaving && guest.seat==0)){next=guest;break;}
                    if(guest.phase==Phase.Waiting && (next==null || next.time<guest.time))next=guest;
                }
                if(next==null){
                    if(a.root.localPosition!=a.home){
                        a.path.Enqueue(AislePoint(a.home));
                        a.path.Enqueue(a.home);
                    }else a.root.localRotation=Quaternion.identity;
                    return;
                }
                a.order=next;
                a.clearing=next.food.gameObject.activeSelf;
                a.path.Enqueue(AislePoint(a.root.localPosition));
                a.path.Enqueue(AislePoint(next.Side));
                a.path.Enqueue(next.Side);
            }
            if(!Move(a,dt,2.9f))return;
            a.root.localRotation=Quaternion.Euler(0,90,0);
            a.serving+=dt;
            if(a.serving<.65f)return;
            a.order.food.gameObject.SetActive(!a.clearing);
            if(a.clearing)Cleared++;
            else {a.order.phase=Phase.Eating;a.order.time=0;Served++;}
            a.path.Enqueue(AislePoint(a.order.Side));
            a.order=null;a.serving=0;
        }

        void ServerFrame(Actor a,Actor other,float dt)
        {
            if(toast<=0)Serve(a,other,dt);
            if(a.path.Count>0)a.stride+=dt*9;
            a.server.Carry(a.path.Count>0?a.stride:0,Mathf.Sin(a.serving*Mathf.PI/.65f),a.cup);
            a.cup.gameObject.SetActive(a.order!=null && !a.clearing);
            Hearts(a,dt);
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
            Walk(dt);
            foreach(var a in visitors){
                if(school)Read(a,dt);
                else if(toast<=0)Guest(a,dt);
                Hearts(a,dt);
                Pose(a,dt);
                a.hit.gameObject.SetActive(school || a.phase!=Phase.Playing);
            }
            if(hostess==null)return;
            ServerFrame(attendant,hostess,dt);
            ServerFrame(hostess,attendant,dt);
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
            if(browsing){Browse(dt);eye.Render();return;}
            Tick(dt);
            foreach(var actor in visitors){
                Tag(actor.hit,actor.root.localPosition+V.up*1.28f);
                actor.payment?.Draw(actor.hit.anchoredPosition,panel.rect,actor.elapsed<2.45f,!school && actor.phase==Phase.Playing);
            }

            if(hero!=null)Tag(hero.hit,hero.root.localPosition+V.up*2.54f);
            if(school)Tag(shelfSign,Shelf+V.up*1.5f);
            if(hostess==null){eye.Render();return;}
            Tag(hostess.hit,hostess.root.localPosition+V.up*1.38f);
            Tag(attendant.hit,attendant.root.localPosition+V.up*1.38f);
            for(int i=0;i<slots.Length;i++){
                var rival=Opponent(i);
                captions[i].text=(i<2?"슬롯 ":"룰렛 ")+(i%2+1)+" · "+(rival==null?"혼자":L.Name(rival));
                float spacing=2.45f*panel.rect.height/(2*eye.orthographicSize);
                signs[i].localScale=new V(Mathf.Min(1,(spacing-3)/132),1,1);
                Tag(signs[i],Machine(i)+V.up*1.38f);
            }
            eye.Render();
        }

        Vector2 lastSize;
        float last;
        void Update()
        {
            float now=Time.unscaledTime;
            if(eye && hostess==null && hero==null && !school){
                if(lastSize!=panel.rect.size){lastSize=panel.rect.size;Frame(0);}
                return;
            }
            if(!eye || paused()){
                // The performance and rest panels show their own hearts while the room is covered.
                if(hostess!=null && staffBond!=null && hostess.goal!=staffBond.Affinity){
                    hostess.goal=hostess.bond=staffBond.Affinity;
                    hostess.elapsed=3;
                    hostess.meter.Show(hostess.goal,3);
                }
                if(eye)foreach(var a in visitors){
                    if(a.elapsed<2.45f)Hearts(a,Mathf.Min(.1f,now-last));
                    if(a.bubble)a.bubble.alpha=0;
                }
                last=now;return;
            }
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
            foreach(var uniform in uniforms)if(uniform)Destroy(uniform);
            if(jade)Destroy(jade);
            if(crimson)Destroy(crimson);
        }

        GameState state;
        Actor hero;
        bool moving,school;
        CityStick stick;
        readonly List<V> tables=new List<V>();
        readonly System.Random random=new System.Random();
        readonly int[,] grid=new int[3,3];
        readonly int[] rates=new int[3];

        void Spawn(Officer owner)
        {
            if(owner==null)return;
            hero=Person(0,new V(.35f,0,Aisle),owner);
            hero.phase=Phase.Returning;
            hero.hit=Hit("Player","◆ "+L.Name(owner),98,31,()=>{},out hero.label);
            hero.hit.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            if(school){
                Thought(hero);
                hero.bubble.transform.localPosition=V.up*40;
                hero.book=Part("Reading",hero.root,new V(0,1.11f,-.46f),g=>g.Volume(0,true));
                hero.book.localRotation=Quaternion.Euler(-24,0,0);
                hero.book.gameObject.SetActive(false);
            }
            hero.label.color=new Color(.49f,1,.87f);
            stick=CityStick.Create(panel);
            stick.transform.localScale=V.one*.83f;
            ((RectTransform)stick.transform).anchoredPosition=new Vector2(90,124);
        }

        bool Clear(V p)
        {
            if(Mathf.Abs(p.x)>half-.44f||p.z>3.35f||p.z< -4.26f)return false;
            if(tables.Count==0)
                return !(Mathf.Abs(p.x)<2.7f&&p.z>-.04f&&p.z<2.6f)
                    && !(Mathf.Abs(p.x)>3.27f&&(p.z<-1||p.z>1.55f));
            foreach(var t in tables){
                if(Mathf.Abs(p.x-t.x)<1.12f&&Mathf.Abs(p.z-t.z)<.88f)return false;
                if(Mathf.Abs(p.x-t.x)<.64f&&Mathf.Abs(p.z-t.z-1)<.53f)return false;
            }
            if(p.z>1.85f && p.x>half-(school?5.15f:10.05f) || !school && p.z< -2.32f && p.x>half-5.15f)return false;
            return true;
        }

        void Walk(float dt)
        {
            if(hero==null)return;
            if(school && hero.book.gameObject.activeSelf){
                moving=false;
                hero.time+=dt;
                if(hero.time>=1 && !hero.rested){
                    hero.rested=true;
                    int gain=OfficerLife.ReadBook(state,hero.person.id);
                    hero.reaction.text=gain>0?"독서 · 기력 +"+gain:"좋은 내용이네.";
                    onRead(gain);
                }
                hero.bubble.alpha=hero.rested?AffinityHearts.Opacity(hero.time-1):0;
                if(hero.time>=3.45f)hero.book.gameObject.SetActive(false);
                Pose(hero,dt);
                if(hero.time<1)return;
            }
            Vector2 d=stick.Held?stick.Axis:Vector2.ClampMagnitude(new Vector2(
                (Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.A)?1:0),
                (Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.DownArrow)||Input.GetKey(KeyCode.S)?1:0)),1);
            V p=hero.root.localPosition;
            V x=p+V.right*(d.x*dt*4);
            if(Clear(x))p=x;
            V z=p+V.forward*(d.y*dt*4);
            if(Clear(z))p=z;
            moving=p!=hero.root.localPosition;
            if(moving)hero.root.localRotation=Quaternion.LookRotation(hero.root.localPosition-p);
            hero.root.localPosition=p;
            Pose(hero,dt);
            if(school){
                bool near=Mathf.Abs(p.x-Shelf.x)<2.55f&&p.z>1.04f;
                if(!near)steppedAway=true;
                if(near&&steppedAway)OpenShelf();
            }
        }

        TavernBond staffBond;
        float Bond(Actor a)=>a==attendant?(staffBond?.DancerAffinity??0):a==hostess?(staffBond?.Affinity??0):hero==null?0:Mathf.Clamp(OfficerLife.Affinity(state,hero.person.id,a.person.id),0,100);

        void Decorate(Actor a)
        {
            a.bond=a.goal=Bond(a);
            a.meter=new AffinityHearts(a.hit,a.server!=null?88:66);
            if(!school)return;
            Thought(a);
        }

        void Thought(Actor a)
        {
            var b=UiFactory.CreatePanel(a.hit,"Thought",new Color(1,.93f,.76f,.97f));
            b.sizeDelta=new Vector2(145,34);b.anchoredPosition=V.up*95;
            a.bubble=b.gameObject.AddComponent<CanvasGroup>();
            a.bubble.blocksRaycasts=false;a.bubble.alpha=0;
            a.reaction=UiFactory.CreateText(b,"Line","",15,new Color(.2f,.1f,.08f),TextAnchor.MiddleCenter);
            UiFactory.Stretch(a.reaction.rectTransform);
        }


        // Payments stay visible even while the machine owns the guest's hit area.
        void Paid(Actor actor,int amount)
        {
            if(amount<=0)return;
            if(actor.payment==null)actor.payment=new Payment(panel);
            actor.payment.Start(amount);
        }

        sealed class Payment
        {
            readonly RectTransform row;
            readonly CanvasGroup group;
            readonly Text amount;
            readonly Image[] coins=new Image[3];
            float start;
            public Payment(RectTransform parent)
            {
                row=UiFactory.CreatePanel(parent,"Payment",Color.clear);
                row.sizeDelta=new Vector2(106,32);
                group=row.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts=false;
                foreach(var i in new[]{0,1,2}){
                    var coin=UiFactory.CreatePanel(row,"Coin",Color.white);
                    coin.sizeDelta=Vector2.one*29;
                    coins[i]=coin.GetComponent<Image>();
                }
                var badge=UiFactory.CreateFullPanel(row,"Backing",new Color(.11f,.045f,.02f,.92f));
                badge.SetAsFirstSibling();
                amount=UiFactory.CreateText(row,"Debit","",19,new Color(1,.83f,.4f),TextAnchor.MiddleCenter);
                amount.gameObject.AddComponent<Outline>().effectColor=Color.black;
                UiFactory.Stretch(amount.rectTransform);
                amount.rectTransform.offsetMin=new Vector2(29,0);
            }
            public void Start(int value)
            {
                row.gameObject.SetActive(true);
                amount.text="-"+value+" 금";
                int kind=value>=100?2:value>=10?1:0;
                for(int i=0;i<coins.Length;i++){
                    coins[i].sprite=MoneyArt.Stack(kind,1);
                    coins[i].enabled=i<MoneyArt.Count(value,kind);
                }
                start=Time.unscaledTime;
            }
            public void Hide()=>row.gameObject.SetActive(false);
            public void Draw(Vector2 origin,Rect bounds,bool hearts,bool machine)
            {
                if(!row.gameObject.activeSelf)return;
                float t=Time.unscaledTime-start;
                if(t>=2.45f){Hide();return;}
                group.alpha=AffinityHearts.Opacity(t);
                float side=origin.x>0?-1:1;
                float x=Mathf.Clamp(origin.x+side*(hearts?109:machine?0:54),bounds.xMin+55,bounds.xMax-55);
                float y=Mathf.Clamp(origin.y+(machine?127:91),bounds.yMin+64,bounds.yMax-91);
                row.anchoredPosition=new Vector2(x,y);
                for(int i=0;i<coins.Length;i++){
                    float k=Mathf.SmoothStep(0,1,(t-i*.1f)/.68f);
                    var coin=coins[i].rectTransform;
                    coin.anchoredPosition=Vector2.Lerp(origin-row.anchoredPosition,new Vector2(-33,i*5-5),k)
                        +Vector2.up*(40*k*(1-k)*4);
                    coin.localScale=new Vector3(k*(.3f+.7f*Mathf.Abs(Mathf.Cos(3*Mathf.PI*k))),k,1);
                }
            }
        }

        void Hearts(Actor a,float dt)
        {
            float goal=Bond(a);
            if(goal!=a.goal){
                a.initial=a.bond;
                a.goal=goal;
                a.elapsed=0;
            }
            if(a.elapsed>=2.45f)return;
            var pos=a.hit.anchoredPosition;
            var bounds=panel.rect;
            a.meter.Row.anchoredPosition=new Vector2(
                Mathf.Clamp(pos.x,bounds.xMin+56,bounds.xMax-56)-pos.x,
                Mathf.Min(a.server!=null?88:66,bounds.yMax-84-pos.y));
            a.elapsed+=dt;
            a.bond=Mathf.SmoothStep(a.initial,goal,a.elapsed/.62f);
            a.meter.Show(a.bond,a.elapsed);
        }

        V Shelf=>new V(half-2.9f,0,3.14f);
        RectTransform shelfSign,detail;
        readonly List<Transform> volumes=new List<Transform>();
        Action<int> buy;
        bool browsing,steppedAway=true;
        int selected=-1;
        float pull;
        Text title;
        Button confirm;
        Actor shopper;
        Action<int> onRead;

        public void Study(Action<int> result)
        {
            CloseShelf();
            onRead=result;
            hero.rested=false;hero.time=0;
            hero.root.localRotation=Quaternion.identity;
            hero.book.gameObject.SetActive(true);
        }

        void BuildShelf()
        {
            Part("Shelves",stage,Shelf,g=>g.Bookcase());
            for(int i=0;i<OfficerLife.BookCap;i++){
                int group=i/5;
                volumes.Add(Part("Volume"+group,stage,Spine(i),g=>g.Volume(group)));
            }
            shelfSign=Hit("Shelf","서책 · 살펴보기",230,171,OpenShelf,out _);
        }

        V Spine(int i)=>Shelf+new V((i%10-4.5f)*.464f,.13f+(3-i/10)*.91f,-.14f);

        void OpenShelf()
        {
            if(hero==null||browsing||hero.book.gameObject.activeSelf)return;
            browsing=true;steppedAway=false;
            hero.root.gameObject.SetActive(false);
            foreach(var a in visitors)a.root.gameObject.SetActive(false);
            foreach(Transform child in panel)child.gameObject.SetActive(false);
            detail=UiFactory.CreateFullPanel(panel,"Volumes",Color.clear);
            for(int i=0;i<volumes.Count;i++){
                int n=i;
                string titleText=OfficerLife.Title(i).Split(' ')[0];
                string spine=L.IsEnglish?(i+1).ToString():string.Join("\n",titleText.ToCharArray());
                var button=UiFactory.CreateButton(detail,"Volume"+i,spine,titleText.Length>4?12:15,Color.clear,()=>{
                    if(selected>=0)volumes[selected].localPosition=Spine(selected);
                    selected=n;pull=0;Describe();
                });
                var label=button.GetComponentInChildren<Text>();
                label.color=OfficerLife.Library(state,hero.person.id).ContainsKey(i)?new Color(.08f,.45f,.32f):new Color(.14f,.07f,.05f);
                label.fontStyle=FontStyle.Bold;
                button.navigation=new Navigation{mode=Navigation.Mode.None};
            }
            var strip=UiFactory.CreatePanel(detail,"Shelf menu",new Color(.08f,.04f,.02f,.96f));
            strip.anchorMin=strip.anchorMax=new Vector2(.5f,0);
            strip.anchoredPosition=V.up*93;strip.sizeDelta=new Vector2(760,74);
            strip.localScale=V.one*Mathf.Min(1,panel.rect.width/770);
            title=UiFactory.CreateText(strip,"Title","책등을 눌러 한 권을 꺼내 보세요.",19,UiFactory.TextMain,TextAnchor.MiddleCenter);
            title.rectTransform.sizeDelta=new Vector2(556,62);title.rectTransform.anchoredPosition=V.left*86;
            confirm=UiFactory.CreateButton(strip,"Buy","구입",19,UiFactory.PanelLight,()=>{
                if(selected>=0)buy(selected);
            });
            confirm.interactable=false;
            ((RectTransform)confirm.transform).sizeDelta=new Vector2(140,52);
            ((RectTransform)confirm.transform).anchoredPosition=V.right*290;
            Browse(0);
        }

        void Describe()
        {
            var owned=OfficerLife.Library(state,hero.person.id);
            int price=OfficerLife.BookCost(owned.Count);
            bool has=owned.ContainsKey(selected);
            title.text="《"+OfficerLife.Title(selected)+"》  "+(has?"보유 중":price+"금 · 지력 경험치 +"+price/10);
            if(has)detail.GetChild(selected).GetComponentInChildren<Text>().color=new Color(.08f,.45f,.32f);
            confirm.GetComponentInChildren<Text>().text=has?"읽기":"구입 후 읽기";
            confirm.interactable=has||state.PersonalGoldOf(hero.person.id)>=price;
            if(!has&&!confirm.interactable)title.text+=" · 잔액 부족";
        }

        void Browse(float dt)
        {
            eye.orthographicSize=Mathf.Max(2.82f,2.85f/eye.aspect);
            eye.transform.localRotation=Quaternion.Euler(10,0,0);
            eye.transform.localPosition=Shelf+V.up*1.65f-eye.transform.forward*15;
            if(selected>=0){
                pull=Mathf.Min(1,pull+dt*3.6f);
                volumes[selected].localPosition=Spine(selected)+new V(0,.065f,-1.15f)*Mathf.SmoothStep(0,1,pull);
            }
            for(int i=0;i<volumes.Count;i++){
                var r=(RectTransform)detail.GetChild(i);
                r.sizeDelta=new Vector2(.45f,.84f)*(panel.rect.height/(2*eye.orthographicSize));
                Tag(r,Spine(i)+new V(0,.37f,-.32f));
                var text=r.GetComponentInChildren<Text>();
                text.rectTransform.anchoredPosition=V.down*(selected==i?Mathf.SmoothStep(0,1,pull)*.135f*panel.rect.height/(2*eye.orthographicSize):0);
            }
        }

        public bool CloseShelf()
        {
            if(!browsing)return false;
            browsing=false;
            hero.root.gameObject.SetActive(true);
            foreach(var a in visitors)a.root.gameObject.SetActive(true);
            if(selected>=0)volumes[selected].localPosition=Spine(selected);
            selected=-1;
            foreach(Transform child in panel)child.gameObject.SetActive(true);
            detail.gameObject.SetActive(false);
            Destroy(detail.gameObject);
            eye.transform.localRotation=Quaternion.Euler(37,0,0);
            eye.transform.localPosition=new V(0,1.3f,0)-eye.transform.forward*22;
            return true;
        }

        static readonly string[] Comments={"좋은 내용이네.","이해하기 어렵군.","지루하군.","재미있군!","흥미롭군.","다시 읽어 봐야겠어."};
        void Read(Actor a,float dt)
        {
            a.time+=dt;
            string id=a.person.id;
            int count=OfficerLife.BooksOf(state,id);
            bool canBuy=!a.purchased && !OfficerLife.ReadThisMonth(state,id) && count<OfficerLife.BookCap &&
                state.PersonalGoldOf(id)>=OfficerLife.BookCost(count);
            V side=a.Chair+V.right*1.32f;
            if(a.phase==Phase.Eating && canBuy && a.time>=0 && shopper==null){
                shopper=a;a.phase=Phase.Leaving;
                a.path.Enqueue(side);a.path.Enqueue(Lane(side));a.path.Enqueue(Lane(Shelf));a.path.Enqueue(Shelf-V.forward*1.7f);
            }
            if(a.phase==Phase.Leaving&&a.seat==0&&Move(a,dt,2.4f)){
                a.phase=Phase.Playing;a.time=0;
            }
            if(a.phase==Phase.Playing && a.time>1.3f){
                int before=state.PersonalGoldOf(id);
                if(OfficerLife.BuyBook(state,id)!=null)Paid(a,before-state.PersonalGoldOf(id));
                a.purchased=true;
                a.phase=Phase.Returning;
                a.path.Enqueue(Lane(Shelf));a.path.Enqueue(Lane(side));a.path.Enqueue(side);a.path.Enqueue(a.Chair);
            }
            if(a.phase==Phase.Returning&&Move(a,dt,2.4f)){
                shopper=null;a.phase=Phase.Eating;a.time=0;
                a.root.localRotation=Quaternion.identity;
            }
            bool reading=a.phase==Phase.Eating;
            a.book.gameObject.SetActive((reading||a.phase==Phase.Returning)&&count>0);
            a.book.localPosition=reading?new V(0,.97f,-.48f):new V(0,1.12f,-.43f);
            a.book.localRotation=Quaternion.Euler(reading?-26:-12,0,0);
            a.bubble.alpha=0;
            if(!reading||count==0||a.time<0)return;
            if(a.time>=1&&!a.rested){
                a.rested=true;
                int gain=OfficerLife.ReadBook(state,id);
                if(gain>0){a.reaction.text="독서 · 기력 +"+gain;a.phrase=1;}
            }
            if(a.time<1)return;
            int phase=Mathf.FloorToInt((a.time-1)/11);
            if(phase>2)return;
            if(a.phrase<=phase){
                string line;
                do line=Comments[random.Next(Comments.Length)];while(line==a.reaction.text);
                a.reaction.text=line;a.phrase=phase+1;
            }
            float t=a.time-1-phase*11;
            a.bubble.alpha=AffinityHearts.Opacity(t);
        }
    }

    internal sealed class AffinityHearts
    {
        readonly CanvasGroup group;
        readonly Image[] hearts;
        public RectTransform Row=> (RectTransform)group.transform;
        public void Change(float from,float to,float elapsed)
        {
            Show(Mathf.SmoothStep(from,to,elapsed/.62f),elapsed);
        }
        public AffinityHearts(RectTransform parent,float height)
        {
            var row=UiFactory.CreatePanel(parent,"Affinity",Color.clear);
            row.sizeDelta=new Vector2(104,24);
            row.anchoredPosition=V.up*height;
            group=row.gameObject.AddComponent<CanvasGroup>();
            group.alpha=0;group.blocksRaycasts=false;
            hearts=new Image[5];
            for(int i=0;i<5;i++){
                var r=UiFactory.CreatePanel(row,"Heart",new Color(.26f,.12f,.1f,.92f));
                r.sizeDelta=Vector2.one*20;
                r.anchoredPosition=new Vector2((i-2)*20,0);
                var bg=r.GetComponent<Image>();
                bg.sprite=CityStick.Shape(true);bg.raycastTarget=false;
                var fill=UiFactory.CreateFullPanel(r,"Fill",new Color(1,.25f,.34f)).GetComponent<Image>();
                fill.sprite=bg.sprite;fill.raycastTarget=false;
                fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;
                hearts[i]=fill;
            }
        }

        public void Show(float value,float elapsed)
        {
            group.alpha=Opacity(elapsed);
            for(int i=0;i<5;i++)hearts[i].fillAmount=Mathf.Clamp01(value/20-i);
        }

        public static float Opacity(float t)=>Mathf.Clamp01((2.45f-t)/.45f);
    }
}
