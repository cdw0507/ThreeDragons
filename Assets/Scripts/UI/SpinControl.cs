using UnityEngine;
using ThreeDragons.Core;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // The choice runs on real time. Only the active miniature slows down.
    internal sealed class SpinControl
    {
        internal const float Span=.42f;
        readonly RectTransform panel, timer, strength;
        readonly Text title, choice;
        readonly Image[] symbols=new Image[3];
        readonly Image slow,fast;
        int pointer,direction;
        // In cells, with linear drag. The projected displacement after coasting is x + v * tau.
        const float Tau=.32f, Force=6.25f;
        float velocity, projected;
        public float Offset=>projected-velocity*Tau;
        public float Velocity=>velocity;
        public static float Duration(int intel)=>.90f+.012f*Mathf.Clamp(intel,0,120);
        const int Keyboard=int.MinValue;
        static readonly Color Blue=new Color(.04f,.36f,.48f);
        static readonly Color Red=new Color(.71f,.22f,.10f);

        public int Steps=>Mathf.RoundToInt(projected);
        public bool Active=>panel.gameObject.activeSelf;

        static RectTransform Box(Transform parent,string name,Color color,float x,float y,float w,float h)
        {
            var rect=UiFactory.CreatePanel(parent,name,color);
            rect.sizeDelta=new Vector2(w,h);
            rect.anchoredPosition=new Vector2(x,y);
            rect.GetComponent<Image>().raycastTarget=false;
            return rect;
        }

        static Text Caption(Transform parent,string value,int size,float y,float width)
        {
            var label=UiFactory.CreateText(parent,"Caption",value,size,Color.white,TextAnchor.MiddleCenter);
            label.rectTransform.sizeDelta=new Vector2(width,size+10);
            label.rectTransform.anchoredPosition=Vector2.up*y;
            label.raycastTarget=false;
            return label;
        }

        public SpinControl(Transform parent)
        {
            panel=Box(parent,"SpinControl",new Color(.06f,.035f,.06f,.98f),0,-180,674,128);
            title=Caption(panel,"",19,34,290);
            choice=Caption(panel,"",20,-24,290);
            for(int i=0;i<3;i++)
                symbols[i]=Box(panel,"Symbol",Color.white,(i-1)*40,0,31,31).GetComponent<Image>();
            slow=Pad(-1,Blue);
            fast=Pad(1,Red);
            timer=Box(panel,"Time",UiFactory.Accent,0,62,660,5);
            timer.pivot=new Vector2(0,.5f);
            timer.anchoredPosition=new Vector2(-330,62);
            strength=Box(panel,"Hold",Blue,0,-50,240,8);
            Hide();
        }

        Image Pad(int sign,Color color)
        {
            var rect=Box(panel,sign<0?"Slow":"Fast",color,sign*236,-2,186,96);
            var image=rect.GetComponent<Image>();
            image.raycastTarget=true;
            Caption(rect,sign<0?"◀  감속":"가속  ▶",28,12,182);
            Caption(rect,"누르는 동안 작용",16,-21,182);
            var trigger=rect.gameObject.AddComponent<EventTrigger>();
            var down=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown};
            down.callback.AddListener(e=>Begin(sign,((PointerEventData)e).pointerId));
            trigger.triggers.Add(down);
            var up=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp};
            up.callback.AddListener(e=>End(((PointerEventData)e).pointerId));
            trigger.triggers.Add(up);
            return image;
        }

        void Begin(int sign,int id)
        {
            if(!Active || direction!=0)return;
            direction=sign;
            pointer=id;
        }

        void End(int id)
        {
            if(direction!=0 && pointer==id)direction=0;
        }

        public void Hide()
        {
            panel.gameObject.SetActive(false);
            direction=0;
            velocity=projected=0;
        }

        public void Tick(float dt,float fraction,bool wheel,int col,bool perfect)
        {
            if(!Active){
                panel.gameObject.SetActive(true);
                panel.anchoredPosition=Vector2.up*(wheel?-178:-210);
                foreach(var icon in symbols)icon.enabled=!wheel;
                SoundManager.Ensure().PlaySfx("chime");
            }
            if(Input.GetKeyDown(KeyCode.LeftArrow))Begin(-1,Keyboard);
            if(Input.GetKeyDown(KeyCode.RightArrow))Begin(1,Keyboard);
            if(pointer==Keyboard && !(direction<0 ? Input.GetKey(KeyCode.LeftArrow)
                : Input.GetKey(KeyCode.RightArrow)))End(Keyboard);
            float terminal=direction*Force*Tau;
            velocity=Mathf.Lerp(terminal,velocity,Mathf.Exp(-dt/Tau));
            projected+=terminal*dt;
            timer.localScale=new Vector3(Mathf.Clamp01(fraction),1,1);
            strength.GetComponent<Image>().color=projected<0?Blue:Red;
            strength.localScale=new Vector3(Mathf.Clamp01(Mathf.Abs(projected)/5f),1,1);
            slow.color=direction<0?Blue*1.4f:Blue;
            fast.color=direction>0?Red*1.4f:Red;
            title.text=(wheel?"룰렛":(col+1)+"열")+(perfect?" · 정밀 패링":" · 가감속 제어");
            choice.text=Steps==0?"기본 위치":(Steps<0?"감속 ":"가속 ")+Mathf.Abs(Steps)+"칸";
            choice.rectTransform.anchoredPosition=Vector2.down*(wheel?18:31);
        }

        public void Pocket(string original,string result)
        {
            choice.text+="  "+(Steps==0?original:original+" → "+result);
        }

        public void Symbol(int row,Sprite sprite,Color color)
        {
            symbols[row].sprite=sprite;
            symbols[row].color=color;
        }
    }
}