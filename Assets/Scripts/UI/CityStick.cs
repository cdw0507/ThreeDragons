using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public sealed class CityStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        RectTransform pad, thumb;
        int? owner;
        public bool Held => owner.HasValue;
        public Vector2 Axis { get; private set; }
        const float Radius=56;

        static Sprite disc,heart;
        public static Sprite Shape(bool love=false)
        {
            if(love?heart:disc)return love?heart:disc;
            int size=love?96:384;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=(2*x+1f)/size-1,v=(2*y+1f)/size-1;
                float d=Mathf.Sqrt(u*u+v*v)-.975f;
                if(love){
                    u=Mathf.Abs(u)*1.29f;
                    v=v*1.32f+.115f;
                    float h=u*u+v*v-1;
                    d=h*h*h-u*u*v*v*v;
                }
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(.5f-d*size*.32f));
            }
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.filterMode=FilterMode.Trilinear;
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            if(love)heart=sprite;else disc=sprite;
            return sprite;
        }

        public static CityStick Create(RectTransform parent)
        {
            RectTransform Disc(Transform root,string name,float size,Color color)
            {
                var r=UiFactory.CreatePanel(root,name,color);
                r.sizeDelta=Vector2.one*size;
                var image=r.GetComponent<Image>();
                image.sprite=Shape();
                image.raycastTarget=false;
                return r;
            }
            var basePad=Disc(parent,"CityStick",166,new Color(.04f,.09f,.12f,.32f));
            basePad.anchorMin=basePad.anchorMax=Vector2.zero;
            basePad.anchoredPosition=new Vector2(116,164);
            basePad.GetComponent<Image>().raycastTarget=true;
            for(int i=0;i<4;i++)
                Disc(basePad,"Mark",8,new Color(1,.87f,.55f,.72f)).anchoredPosition=
                    Quaternion.Euler(0,0,i*90)*Vector3.up*71;
            var stick=basePad.gameObject.AddComponent<CityStick>();
            stick.pad=basePad;
            stick.thumb=Disc(basePad,"Thumb",54,new Color(1,.88f,.61f,.7f));
            Disc(stick.thumb,"Center",44,new Color(.15f,.22f,.24f,.65f));
            return stick;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if(Held)return;
            owner=e.pointerId;
            e.useDragThreshold=false;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if(owner!=e.pointerId || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                pad,e.position,e.pressEventCamera,out var p))return;
            thumb.anchoredPosition=Vector2.ClampMagnitude(p,Radius);
            Axis=p.normalized*Mathf.InverseLerp(9,Radius,p.magnitude);
        }

        public void OnPointerUp(PointerEventData e){if(owner==e.pointerId)Release();}
        void OnDisable()=>Release();
        void OnApplicationFocus(bool focused){if(!focused)Release();}
        void OnApplicationPause(bool paused){if(paused)Release();}
        void Release()
        {
            owner=null;
            Axis=Vector2.zero;
            if(thumb)thumb.anchoredPosition=Vector2.zero;
        }
    }
}
