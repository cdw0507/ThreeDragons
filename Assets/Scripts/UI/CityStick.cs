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

        public static CityStick Create(RectTransform parent)
        {
            RectTransform Disc(Transform root,string name,float size,Color color)
            {
                var r=UiFactory.CreatePanel(root,name,color);
                r.sizeDelta=Vector2.one*size;
                var image=r.GetComponent<Image>();
                image.sprite=UiFactory.CircleSprite();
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
