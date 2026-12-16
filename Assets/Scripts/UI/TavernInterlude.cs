using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ThreeDragons.Core;

namespace ThreeDragons.UI
{
    public sealed class TavernInterlude : MonoBehaviour
    {
        RectTransform root,card,arrow;
        TavernStaffMember staff;
        Action closed;
        Button yes,no;
        Text details;
        Func<bool> pay;
        bool accept=true,finished;
        TavernPerformance performance;
        float elapsed;
        int opened;
        static readonly Color Gold=new Color(1,.75f,.29f);
        static readonly Color Lacquer=new Color(.21f,.055f,.04f);
        static readonly Color Paper=new Color(1,.905f,.73f);

        static RectTransform Place(Transform item,float x,float y,float w,float h)
        {
            var rt=(RectTransform)item;
            rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);
            rt.anchoredPosition=new Vector2(x,y);
            rt.sizeDelta=new Vector2(w,h);
            return rt;
        }

        static RectTransform Panel(Transform p,string name,Color color,float x,float y,float w,float h)
        {
            var rt=Place(UiFactory.CreatePanel(p,name,color),x,y,w,h);
            rt.GetComponent<Image>().raycastTarget=false;
            return rt;
        }

        static Text Caption(Transform p,string text,int size,Color color,float x,float y,float width)
        {
            var t=UiFactory.CreateText(p,"Label",text,size,color,TextAnchor.MiddleCenter);
            Place(t.transform,x,y,width,size+18);
            t.raycastTarget=false;
            return t;
        }

        public static TavernInterlude Prompt(RectTransform parent,TavernStaffMember member,TavernAccount account,GameState state,string id,Action refresh,Action onClose)
        {
            var dim=UiFactory.CreateFullPanel(parent,"JackpotInvitation",new Color(.035f,.013f,.031f,.66f));
            var view=dim.gameObject.AddComponent<TavernInterlude>();
            view.root=dim;
            view.staff=member;
            view.closed=onClose;
            view.opened=Time.frameCount;
            view.DrawPrompt();
            int score=account.Bond(id).Score(member);
            int price=TavernAccount.VisitPrice(member);
            view.details=Caption(view.card,(member.Role=="dancer"?"공연 ":"건배 ")+price+"금화   ·   친밀도 "+score+" → "+Math.Min(100,score+TavernAccount.VisitGain),17,Gold,120,-109,440);
            view.pay=()=>{
                if(!account.Visit(state,id,member))return false;
                refresh();
                return true;
            };
            return view;
        }

        void DrawPrompt()
        {
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            card=Panel(root,"Invitation",Gold,0,-56,768,286);
            Panel(card,"Wood",Lacquer,0,0,762,280);
            Panel(card,"Trim",Gold,0,0,744,262);
            Panel(card,"Silk",new Color(.09f,.042f,.053f),0,0,740,258);
            Panel(card,"PortraitFrame",Gold,-239,0,218,224);
            var portrait=Panel(card,"Portrait",Color.white,-239,0,212,218).GetComponent<Image>();
            portrait.sprite=ArtLoader.LoadSprite("Commercial/VirtualPortraits/"+staff.PortraitId);
            portrait.preserveAspect=true;
            if(!portrait.sprite)portrait.color=Lacquer;
            Caption(card,staff.RoleName+"  ·  "+staff.Name,20,Gold,120,96,427);
            Panel(card,"Tail",Paper,-98,37,23,23).localRotation=Quaternion.Euler(0,0,45);
            var bubble=Panel(card,"Bubble",Paper,122,32,440,82);
            Caption(bubble,"조금 쉬었다 해요~오빠앙♥",27,Lacquer,0,0,428);
            yes=Choice("Yes",20,true);
            no=Choice("No",228,false);
            arrow=Panel(card,"Arrow",Color.clear,0,0,18,22);
            for(int i=-1;i<=1;i+=2)
                Panel(arrow,"Chevron",Gold,0,i*5,16,5).localRotation=Quaternion.Euler(0,0,-i*42);
            Select(true);
            SoundManager.Ensure().PlaySfx("chime");
        }

        Button Choice(string label,float x,bool positive)
        {
            var b=UiFactory.CreateButton(card,label,label,22,Lacquer,()=>Choose(positive));
            b.transition=Selectable.Transition.None;
            b.image.sprite=null;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            Place(b.transform,x,-67,149,52);
            return b;
        }

        void Select(bool positive)
        {
            accept=positive;
            arrow.anchoredPosition=new Vector2(positive?-73:135,-67);
            foreach(var b in new[]{yes,no}){
                bool focus=(b==yes)==positive;
                b.image.color=focus?Gold:new Color(.26f,.12f,.10f);
                b.image.canvasRenderer.SetColor(Color.white);
                b.GetComponentInChildren<Text>().color=focus?Lacquer:Paper;
            }
        }

        void Choose(bool positive)
        {
            if(finished||performance)return;
            if(!positive){Close();return;}
            if(!pay()){details.text="소지금이 부족하거나 직원이 바뀌었습니다.";return;}
            card.gameObject.SetActive(false);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            var frame=Panel(root,"Screen",Gold,0,8,1006,568);
            var surface=new GameObject("Performance",typeof(RectTransform),typeof(RawImage));
            surface.transform.SetParent(frame,false);
            Place(surface.transform,0,0,1000,562);
            surface.GetComponent<RawImage>().raycastTarget=false;
            performance=surface.AddComponent<TavernPerformance>();
            performance.Build(staff.Role=="dancer");
            var strip=Panel(frame,"Title",new Color(.08f,.025f,.03f,.86f),0,-251,1000,60);
            Caption(strip,staff.RoleName+" "+staff.Name+(staff.Role=="dancer"?"  ·  달빛 아래 춤사위":"  ·  함께 건배"),21,Gold,0,0,560);
            var skip=UiFactory.CreateButton(strip,"Return","돌아가기",16,Lacquer,Close);
            Place(skip.transform,419,0,130,38);
            opened=Time.frameCount;
        }

        void Advance(float seconds)
        {
            elapsed+=seconds;
            if(elapsed>=performance.Duration)Close();
            else performance.Sample(elapsed);
        }

        void Update()
        {
            if(finished||Time.frameCount==opened)return;
            bool confirm=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space);
            if(Input.GetKeyDown(KeyCode.Escape)){Close();return;}
            if(performance){
                if(confirm)Close();
                else Advance(Time.unscaledDeltaTime);
                return;
            }
            if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.A))Select(true);
            if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.D))Select(false);
            if(confirm)Choose(accept);
        }

        void Close()
        {
            if(finished)return;
            finished=true;
            gameObject.SetActive(false);
            Destroy(gameObject);
            closed?.Invoke();
        }
    }
}