using UnityEngine;
using ThreeDragons.Core;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // The choice runs on real time. Only the active miniature slows down.
    internal sealed class SpinControl
    {
        internal const float Span=.49f;
        readonly RectTransform panel, timer, strength;
        readonly Text title, choice, original, predicted;
        readonly Image[] symbols=new Image[6];
        readonly Image slow;
        int pointer;
        bool braking;
        // Distances are measured backward from the unbraked stop, in detents.
        // Once released the brake latches to the next reachable detent.
        float held, start, target, startFraction, releaseFraction;
        bool latched;
        public float Remaining {get;private set;}
        public bool Engaged=>held>0;
        public static float Duration(int intel)=>.90f+.012f*Mathf.Clamp(intel,0,120);
        const int Keyboard=int.MinValue;
        static readonly Color Blue=new Color(.04f,.36f,.48f);
        static readonly Color Gold=new Color(1,.82f,.36f);

        public int Steps=>-Mathf.FloorToInt(Remaining+.00001f);
        public int Prediction=>Engaged?Steps:0;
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
            title=Caption(panel,"",18,39,420);
            title.rectTransform.anchoredPosition+=Vector2.right*102;
            choice=Caption(panel,"",16,-35,420);
            choice.rectTransform.anchoredPosition+=Vector2.right*102;
            original=Caption(panel,"",25,0,172);
            predicted=Caption(panel,"",27,0,172);
            predicted.color=Gold;
            original.rectTransform.anchoredPosition=Vector2.left*16;
            predicted.rectTransform.anchoredPosition=Vector2.right*221;
            Caption(panel,"→",26,0,46).rectTransform.anchoredPosition=Vector2.right*102;
            for(int i=0;i<6;i++){
                float x=(i<3?-16:221)+(i%3-1)*43;
                symbols[i]=Box(panel,"Symbol",Color.white,x,0,36,36).GetComponent<Image>();
            }
            slow=Pad();
            timer=Box(panel,"Time",UiFactory.Accent,0,62,660,5);
            timer.pivot=new Vector2(0,.5f);
            timer.anchoredPosition=new Vector2(-330,62);
            strength=Box(panel,"Hold",Gold,0,-53,402,5);
            strength.pivot=new Vector2(0,.5f);
            strength.anchoredPosition=new Vector2(-99,-53);
            Hide();
        }

        Image Pad()
        {
            var rect=Box(panel,"Slow",Blue,-227,-2,186,96);
            var image=rect.GetComponent<Image>();
            image.raycastTarget=true;
            Caption(rect,"←  감속",28,12,182);
            Caption(rect,"누르는 동안 작용",16,-21,182);
            var trigger=rect.gameObject.AddComponent<EventTrigger>();
            var down=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown};
            down.callback.AddListener(e=>Begin(((PointerEventData)e).pointerId));
            trigger.triggers.Add(down);
            var up=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp};
            up.callback.AddListener(e=>End(((PointerEventData)e).pointerId));
            trigger.triggers.Add(up);
            return image;
        }

        void Begin(int id)
        {
            if(!Active || braking || latched)return;
            braking=true;
            pointer=id;
        }

        void End(int id)
        {
            if(braking && pointer==id)braking=false;
        }

        public void Hide()
        {
            panel.gameObject.SetActive(false);
            braking=false;
            latched=false;
            held=Remaining=releaseFraction=0;
        }

        public void Tick(float dt,float fraction,float next,float distance,bool wheel,int col,bool perfect)
        {
            if(!Active){
                panel.gameObject.SetActive(true);
                panel.anchoredPosition=Vector2.up*(wheel?-178:-210);
                foreach(var icon in symbols)icon.enabled=!wheel;
                original.enabled=predicted.enabled=wheel;
                SoundManager.Ensure().PlaySfx("chime");
            }
            if(Input.GetKeyDown(KeyCode.LeftArrow))Begin(Keyboard);
            if(pointer==Keyboard && !Input.GetKey(KeyCode.LeftArrow))End(Keyboard);
            if(braking && !Engaged){
                start=distance;
                startFraction=fraction;
                target=Mathf.Floor(distance*.47f);
            }
            if(braking)held+=dt;
            if(Engaged){
                if(!braking && !latched){
                    latched=true;
                    float stop=-Steps;
                    // Quadratic coast. Shorten time in proportion to travel to
                    // preserve speed exactly at release, then decelerate to zero.
                    float ratio=(Remaining-stop)/Mathf.Max(.00001f,Remaining-target);
                    startFraction=fraction*Mathf.Clamp01(ratio);
                    releaseFraction=fraction-startFraction;
                    start=Remaining;
                    target=stop;
                }
                float u=Mathf.Clamp01((next-releaseFraction)/Mathf.Max(.00001f,startFraction));
                Remaining=target+(start-target)*u*u;
            }else Remaining=distance;
            timer.localScale=new Vector3(Mathf.Clamp01(fraction),1,1);
            strength.localScale=new Vector3(Engaged?1-next:0,1,1);
            slow.color=braking?Blue*1.4f:Blue;
            title.text="기본 정지점                     예상 정지점";
            choice.text=(wheel?"룰렛":(col+1)+"열")+(perfect?" · 정밀 패링":"")+
                "   ·   "+held.ToString("0.00")+"초 감속   ·   "+(-Prediction)+"칸 앞";
        }

        public void Pocket(string start,string result)
        {
            original.text=start;
            predicted.text=result;
        }

        public void Symbol(int row,Sprite sprite,Color color)
        {
            symbols[row].sprite=sprite;
            symbols[row].color=color;
        }
    }
}