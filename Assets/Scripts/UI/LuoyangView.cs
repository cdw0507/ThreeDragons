using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ThreeDragons.Data;
using ThreeDragons.Core;
using V = UnityEngine.Vector3;
using System.Collections.Generic;

namespace ThreeDragons.UI
{
    public sealed partial class LuoyangView : MonoBehaviour, IDragHandler, IScrollHandler
    {
        const int Layer=29;
        static readonly V Origin=new V(0,-300,0);
        readonly List<Object> owned=new List<Object>();
        readonly Transform[] walkers=new Transform[24];
        readonly Transform[] shadows=new Transform[24];
        GameObject stage;
        Camera eye;
        RenderTexture target,overscan;
        const int Margin=96;
        Vector2 crop;
        V center;
        float yaw, size;
        float pinch;
        bool dirty;
        float nextFrame;

        public static void Offer(RectTransform parent,GameState state=null,CityState city=null,Officer officer=null,System.Action<QuarterBuilding> visit=null)
        {
            var button=UiFactory.CreateButton(parent,"LuoyangPreview",
                L.IsEnglish?"3D preview":"3D 전경",19,new Color(.09f,.31f,.33f),
                ()=>Open(parent,state,city,officer,visit));
            var rt=(RectTransform)button.transform;
            rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one;
            rt.anchoredPosition=new Vector2(-15,-12);
            rt.sizeDelta=new Vector2(148,42);
        }

        public static LuoyangView Open(RectTransform parent,GameState state,CityState city,Officer officer,System.Action<QuarterBuilding> visit,System.Action<string> mission=null,bool spectator=false)
        {
            var panel=UiFactory.CreatePanel(parent,"Luoyang",Color.black);
            UiFactory.Stretch(panel);
            var viewport=new GameObject("View",typeof(RectTransform),typeof(RawImage));
            viewport.transform.SetParent(panel,false);
            var rect=(RectTransform)viewport.transform;
            UiFactory.Stretch(rect);
            Canvas.ForceUpdateCanvases();
            var view=viewport.AddComponent<LuoyangView>();
            view.spectator=spectator; view.state=state; view.city=city; view.agent=officer;
            view.spy=mission!=null; view.complete=mission; view.visit=visit; view.panel=panel;
            UiFactory.CreateBackButton(panel,()=>view.Finish(false));
            void Control(string text,int slot,UnityEngine.Events.UnityAction action) {
                var b=UiFactory.CreateButton(panel,"ViewControl",text,17,
                    new Color(.08f,.15f,.19f,.91f),action);
                var t=(RectTransform)b.transform;
                t.pivot=t.anchorMin=t.anchorMax=Vector2.one;
                t.anchoredPosition=new Vector2(-16-slot*76,-12);
                t.sizeDelta=new Vector2(72,48);
            }
            Control("+",0,()=>view.Zoom(.8f));
            Control("-",1,()=>view.Zoom(1.25f));
            Control(L.IsEnglish?"Turn":"회전",2,()=>{view.yaw+=45;view.dirty=true;});
            Control(L.IsEnglish?"Reset":"원위치",3,view.Home);
            var label=UiFactory.CreateText(panel,"City",(city==null?T("낙양","Luoyang"):L.Name(city.Def))+(view.spy?T(" · 잠입"," · Infiltration"):""),
                20,Color.white,TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=new Vector2(.5f,1);
            label.rectTransform.anchoredPosition=new Vector2(0,-33);
            label.rectTransform.sizeDelta=new Vector2(240,40);
            label.gameObject.AddComponent<Shadow>();
            int w=Mathf.Clamp(Screen.width,960,1920);
            viewport.GetComponent<RawImage>().texture=view.Build(w,Mathf.Max(360,Mathf.RoundToInt(w*rect.rect.height/Mathf.Max(1,rect.rect.width))));
            if(state!=null){
                view.BuildControls();
                view.RefreshOverlay();
                foreach(var b in panel.GetComponentsInChildren<Button>(true))
                    b.navigation=new Navigation {mode=Navigation.Mode.None};
            }
            return view;
        }

        T Own<T>(T obj) where T:Object { owned.Add(obj); return obj; }
        Transform Place(string id,Mesh mesh,Material mat)
        {
            var prop=new GameObject(id);
            prop.layer=Layer;
            prop.transform.SetParent(stage.transform,false);
            prop.AddComponent<MeshFilter>().sharedMesh=mesh;
            prop.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return prop.transform;
        }

        public RenderTexture Build(int width,int height)
        {
            stage=new GameObject("Luoyang Stage");
            stage.transform.position=Origin;
            var paint=Own(new Material(Resources.Load<Shader>("Luoyang")));
            Place("City",Own(new LuoyangGeometry().City(Capital,city?.Cultivation??70,city?.Commerce??75,(int)(city?.Training??60),city?.Development??70)),paint);
            eye=new GameObject("Quarter camera",typeof(Camera)).GetComponent<Camera>();
            eye.transform.SetParent(stage.transform,false);
            eye.enabled=false;
            eye.orthographic=true;
            eye.cullingMask=1<<Layer;
            eye.allowHDR=false;
            eye.useOcclusionCulling=false;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=Color.black;
            eye.farClipPlane=180;
            // Project static roof heights once along the sunlight direction.
            var heights=Own(new RenderTexture(1536,1536,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear));
            heights.wrapMode=TextureWrapMode.Clamp;
            eye.targetTexture=heights;
            eye.aspect=1;
            eye.orthographicSize=40;
            eye.transform.SetPositionAndRotation(Origin+V.up*60,Quaternion.Euler(90,0,0));
            eye.RenderWithShader(Resources.Load<Shader>("LuoyangSun"),"");
            paint.SetTexture("_Heights",heights);
            var costume=Own(new Material(paint));
            costume.EnableKeyword("CITY_WALK");
            var people=new Mesh[5];
            for(int i=0;i<people.Length;i++) people[i]=Own(new LuoyangGeometry().Person(i));
            PreparePeople(people,costume);
            var shade=Own(new Material(Resources.Load<Shader>("LuoyangGround")));
            var quad=Own(new Mesh());
            quad.vertices=new[]{new V(-1,0,-1),new V(-1,0,1),new V(1,0,1),new V(1,0,-1)};
            quad.triangles=new[]{0,1,2,0,2,3};
            for(int i=0;i<walkers.Length;i++) shadows[i]=Place("Contact",quad,shade);
            target=Own(new RenderTexture(width,height,0));
            int w=width+2*Margin,h=height+2*Margin;
            overscan=Own(new RenderTexture(w,h,24));
            overscan.antiAliasing=SystemInfo.GetRenderTextureSupportedMSAASampleCount(
                new RenderTextureDescriptor(w,h,RenderTextureFormat.ARGB32,24){msaaSamples=4});
            overscan.filterMode=FilterMode.Point;
            eye.targetTexture=overscan;
            eye.aspect=(float)w/h;
            Home();
            Draw(0);
            return target;
        }

        void Home(){ follow=false;center=new V(0,1,-1); yaw=-29; size=18.5f; dirty=true; }
        void Zoom(float factor){ size=Mathf.Clamp(size*factor,6,24); dirty=true; }
        public void OnScroll(PointerEventData e){ Zoom(Mathf.Pow(.9f,e.scrollDelta.y)); }
        public void OnDrag(PointerEventData e)
        {
            if(inCell || Input.touchCount>1 || eye==null) return;
            follow=false;
            float scale=2*size/Mathf.Max(Screen.height,1);
            center-=Quaternion.Euler(0,yaw,0)*new V(e.delta.x,0,e.delta.y/.64f)*scale;
            center.x=Mathf.Clamp(center.x,-24,24);
            center.z=Mathf.Clamp(center.z,-21,15);
            dirty=true;
        }
        void Update()
        {
            if(!eye) return;
            if(inCell){CellFrame();return;}
            if(Input.touchCount==2 && !(stick && stick.Held)){
                float span=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);
                if(pinch>1 && span>1) Zoom(pinch/span);
                pinch=span;
            } else pinch=0;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            clock+=dt;
            Tick(dt);
            if(!dirty && !follow && Time.unscaledTime<nextFrame) return;
            nextFrame=Time.unscaledTime+1f/30;
            Draw(clock);
            if((status || spectator) && !finished) RefreshOverlay();
        }
        void Draw(float time)
        {
            dirty=false;
            DrawPeople(time);
            eye.orthographicSize=size*overscan.height/target.height;
            var rotation=Quaternion.Euler(39,yaw,0);
            // Keep the static scene aligned to texels while the camera follows a walker.
            float pixel=2*size/target.height;
            V local=Quaternion.Inverse(rotation)*center;
            local.z=0; // Orthographic pan must not shift the depth buffer.
            // Pan a pixel-aligned window over a stable render. Moving the camera every
            // frame changes rasterisation of thin roof trim and near-coplanar surfaces.
            var desired=new Vector2(Mathf.Round(local.x/pixel),Mathf.Round(local.y/pixel));
            const int stride=Margin*2;
            var anchor=new Vector2(Mathf.Round(desired.x/stride),Mathf.Round(desired.y/stride))*stride;
            crop=desired-anchor;
            eye.transform.SetPositionAndRotation(Origin+rotation*new V(anchor.x*pixel,anchor.y*pixel,-75),rotation);
            eye.Render();
            var old=RenderTexture.active;
            Graphics.Blit(overscan,target,new Vector2((float)target.width/overscan.width,(float)target.height/overscan.height),
                new Vector2((Margin+crop.x)/overscan.width,(Margin+crop.y)/overscan.height));
            RenderTexture.active=old;
        }
        public bool Matches(GameState current) => current==state && city!=null &&
            spectator==(city.OwnerFactionId!=current.PlayerFactionId);

        public System.Action OnClosed;
        public void CloseView()
        {
            if(!panel) return;
            finished=true;
            panel.gameObject.SetActive(false);
            OnClosed?.Invoke(); OnClosed=null;
            Destroy(panel.gameObject);
        }

        void OnEnable(){ if(stage) stage.SetActive(true); }
        void OnDisable(){ if(stage) stage.SetActive(false); }

        void OnDestroy()
        {
            if(eye) eye.targetTexture=null;
            if(stage) Dispose(stage);
            foreach(var obj in owned) if(obj) Dispose(obj);
        }
        static void Dispose(Object obj)
        {
            if(Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
        }
    }
}
