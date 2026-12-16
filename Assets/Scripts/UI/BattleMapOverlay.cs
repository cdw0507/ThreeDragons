using UnityEngine;
using UnityEngine.UI;
using ThreeDragons.Core;
using V=UnityEngine.Vector3;

namespace ThreeDragons.UI
{
    internal sealed partial class LuoyangGeometry
    {
        public Mesh ClashEmblem()
        {
            // Faceted silver and gold heraldic silhouette.
            V top=P(0,1.7f,0),ridge=P(0,1.18f,-.15f),baseMid=P(0,-.74f,-.15f);
            for(int side=-1;side<=1;side+=2){
                V a=P(side*.19f,-.74f,0),b=P(side*.19f,1.18f,0);
                Face(a,b,ridge,baseMid,side<0?0xfff9da:0x95c7f0);
                Face(b,top,ridge,ridge,0xfff9dd);
                Face(a,b,P(0,1.18f,.14f),P(0,-.74f,.14f),Slate);
            }
            Box(0,-.92f,0,1.15f,.22f,.4f,Gold);
            Box(0,-1.54f,0,.24f,.64f,.28f,0x762021);
            Orb(0,-1.59f,0,.23f,.22f,Gold);
            return Finish();
        }
    }

    public sealed class BattleMapOverlay : MonoBehaviour
    {
        static BattleMapOverlay current;
        public static bool Showing=>current && current.layer && current.layer.gameObject.activeInHierarchy;
        BattleScreenView battle;
        CanvasGroup group;
        RectTransform layer;
        System.Action center,restore;
        string city;
        Camera eye;
        Mesh mesh;
        Material paint;
        RenderTexture target;
        Image glow,flash;
        readonly Transform[] emblems=new Transform[2];
        float nextFrame;

        public static void Attach(BattleScreenView battle,string city,System.Action center,System.Action restore)
        {
            var toggle=battle.gameObject.AddComponent<BattleMapOverlay>();
            toggle.battle=battle;
            toggle.group=battle.gameObject.AddComponent<CanvasGroup>();
            toggle.city=city;toggle.center=center;toggle.restore=restore;
            var b=UiFactory.CreateButton(battle.transform,"BattleMap",L.IsEnglish?"Battle map":"전황 지도",16,
                UiFactory.PanelLight,toggle.Open);
            var r=(RectTransform)b.transform;
            r.anchoredPosition=new Vector2(0,271);
            r.sizeDelta=new Vector2(136,38);
        }

        public static void Mark(RectTransform parent)
        {
            var icon=parent.gameObject.AddComponent<BattleMapOverlay>();
            icon.Build(parent);
            icon.layer.GetComponent<Image>().enabled=false;
            icon.layer.Find("Resume").gameObject.SetActive(false);
            ((RectTransform)icon.layer.Find("Clash")).anchoredPosition=Vector2.up*32;
            icon.flash.rectTransform.anchoredPosition=Vector2.up*32;
            icon.layer.localScale=Vector3.one*.74f;
            icon.LateUpdate();
        }

        void Open()
        {
            if(Showing || !battle || DialogueScroll.IsOpen)return;
            if(!layer)Build();
            current=this;
            center();
            group.alpha=0;
            battle.enabled=false;
            layer.gameObject.SetActive(true);
            layer.SetAsLastSibling();
            nextFrame=0;
            LateUpdate();
        }
        void Close()
        {
            if(!layer || !layer.gameObject.activeSelf)return;
            layer.gameObject.SetActive(false);
            current=null;
            group.alpha=1;
            battle.enabled=true;
            restore();
        }

        void Build(RectTransform marker=null)
        {
            layer=UiFactory.CreateFullPanel(marker ? marker : (RectTransform)transform.parent,"ActiveBattleMap",new Color(0,0,0,.12f));
            glow=Light("Fire",126);
            var raw=new GameObject("Clash",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            raw.transform.SetParent(layer,false);
            raw.rectTransform.sizeDelta=Vector2.one*69;
            raw.raycastTarget=false;
            flash=Light("Impact",46);
            var back=UiFactory.CreateButton(layer,"Resume",city+(L.IsEnglish?" · Resume battle":" · 전투 복귀"),18,
                UiFactory.PanelLight,battle ? (UnityEngine.Events.UnityAction)Close : null);
            var rt=(RectTransform)back.transform;
            rt.anchorMin=rt.anchorMax=new Vector2(.5f,0);
            rt.anchoredPosition=Vector2.up*45;
            rt.sizeDelta=new Vector2(244,46);
            eye=new GameObject("Battle location camera",typeof(Camera)).GetComponent<Camera>();
            eye.enabled=false;eye.orthographic=true;eye.orthographicSize=2.15f;
            eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.clear;
            eye.cullingMask=1<<26;
            eye.transform.position=new V(0,-90,0);
            eye.targetTexture=target=new RenderTexture(192,192,24);
            raw.texture=target;
            mesh=new LuoyangGeometry().ClashEmblem();
            paint=new Material(Resources.Load<Shader>("Luoyang"));
            for(int i=0;i<2;i++){
                var model=new GameObject("Emblem",typeof(MeshFilter),typeof(MeshRenderer));
                model.layer=26;
                model.GetComponent<MeshFilter>().sharedMesh=mesh;
                model.GetComponent<MeshRenderer>().sharedMaterial=paint;
                emblems[i]=model.transform;
                emblems[i].SetParent(eye.transform,false);
            }
        }

        Image Light(string name,float size)
        {
            var r=UiFactory.CreatePanel(layer,name,Color.white);
            r.sizeDelta=Vector2.one*size;
            var image=r.GetComponent<Image>();
            image.sprite=UiTheme.GlowSprite();
            image.raycastTarget=false;
            return image;
        }

        void LateUpdate()
        {
            if(!layer || (battle && (current!=this || !Showing)))return;
            if(battle && Input.GetKeyDown(KeyCode.Escape)){Close();return;}
            float now=Time.unscaledTime;
            if(now<nextFrame)return;
            nextFrame=now+1f/30;
            float t=Mathf.Repeat(now,1.65f);
            float spread=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.22f)/1.1f))*
                (1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-1.32f)/.33f)));
            for(int i=0;i<2;i++){
                int side=i*2-1;
                emblems[i].localPosition=new V(side*spread*.88f,0,8+i*.44f);
                emblems[i].localRotation=Quaternion.Euler(0,side*15,side*(47-39*spread));
            }
            glow.color=new Color(1,.22f,.015f,.84f+.13f*Mathf.Sin(now*11));
            glow.rectTransform.localScale=V.one*(1+.1f*Mathf.Sin(now*9));
            flash.color=new Color(1,.92f,.45f,Mathf.Clamp01(1-t*4));
            foreach(var blade in emblems)blade.gameObject.SetActive(true);
            eye.Render();
            foreach(var blade in emblems)blade.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if(current==this)current=null;
            if(eye){eye.targetTexture=null;Destroy(eye.gameObject);}
            if(mesh)Destroy(mesh);
            if(paint)Destroy(paint);
            if(target)Destroy(target);
            if(layer)Destroy(layer.gameObject);
        }
    }
}
