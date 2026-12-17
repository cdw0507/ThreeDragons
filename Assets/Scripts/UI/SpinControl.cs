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
        readonly Text title, choice, original, predicted;
        readonly Image[] symbols=new Image[6];
        readonly Image slow;
        int pointer;
        bool braking;
        // In cells, with linear drag. The projected displacement after coasting is x + v * tau.
        const float Tau=.32f, Force=6.25f;
        float velocity, projected;
        public float Offset=>projected-velocity*Tau;
        public float Velocity=>velocity;
        public static float Duration(int intel)=>.90f+.012f*Mathf.Clamp(intel,0,120);
        const int Keyboard=int.MinValue;
        static readonly Color Blue=new Color(.04f,.36f,.48f);
        static readonly Color Gold=new Color(1,.82f,.36f);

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
            if(!Active || braking)return;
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
            velocity=projected=0;
        }

        public void Tick(float dt,float fraction,bool wheel,int col,bool perfect)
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
            float terminal=braking?-Force*Tau:0;
            velocity=Mathf.Lerp(terminal,velocity,Mathf.Exp(-dt/Tau));
            projected+=terminal*dt;
            timer.localScale=new Vector3(Mathf.Clamp01(fraction),1,1);
            strength.localScale=new Vector3(Mathf.Clamp01(-projected/5f),1,1);
            slow.color=braking?Blue*1.4f:Blue;
            title.text="기본 정지점                     예상 정지점";
            choice.text=(wheel?"룰렛":(col+1)+"열")+(perfect?" · 정밀 패링":"")+
                "   ·   "+(-projected/(Force*Tau)).ToString("0.00")+"초 감속   ·   "+(-Steps)+"칸 이동";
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