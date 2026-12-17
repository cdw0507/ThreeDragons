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
        Text details,subtitle;
        Func<bool> pay;
        bool accept,finished,owner;
        TavernPerformance performance;
        float elapsed;
        int before,after;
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

        public static TavernInterlude Prompt(RectTransform parent,TavernStaffMember member,TavernAccount account,GameState state,string id,Action refresh,Action onClose,bool direct=false)
        {
            var dim=UiFactory.CreateFullPanel(parent,"JackpotInvitation",new Color(.035f,.013f,.031f,.66f));
            var view=dim.gameObject.AddComponent<TavernInterlude>();
            view.root=dim;
            view.staff=member;
            view.owner=account.Owned && account.Owner==id;
            view.closed=onClose;
            view.opened=Time.frameCount;
            int score=account.Bond(id).Score(member);
            view.DrawPrompt(score);
            int price=view.owner?0:TavernAccount.VisitPrice(member);
            view.details=Caption(view.card,(member.Role=="dancer"?"공연 ":"건배 ")+(price==0?"무료":price+"금")+" · 기력 +"+(member.Role=="dancer"?100:50)+" · 친밀도 "+score+" → "+Math.Min(100,score+TavernAccount.VisitGain),17,Gold,120,-109,440);
            view.pay=()=>{
                view.before=account.Bond(id).Score(member);
                if(!account.Visit(state,id,member))return false;
                view.after=account.Bond(id).Score(member);
                refresh();
                return true;
            };
            if(direct)view.Choose(true);
            return view;
        }

        string Invitation(int score)
        {
            bool dance=staff.Role=="dancer";
            string address=owner?"주인님, ":"";
            if(score<30)return address+(dance?"달빛 아래 한 곡 올려도 될까요?":"오늘의 행운에 잔을 들까요?");
            if(score<70)return address+(dance?"오늘은 조금 더 가까이서 봐 주세요.":"옆자리를 비워 뒀어요. 한잔하실래요?");
            return address+(dance?"오늘 밤은 제게서 눈을 떼지 마세요.":"오늘은 술보다 그대가 더 기다려졌어요.");
        }

        void DrawPrompt(int score)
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
            Caption(bubble,Invitation(score),20,Lacquer,0,0,420);
            yes=Choice("Yes",20,true);
            no=Choice("No",228,false);
            arrow=Panel(card,"Arrow",Color.clear,0,0,18,22);
            for(int i=-1;i<=1;i+=2)
                Panel(arrow,"Chevron",Gold,0,i*5,16,5).localRotation=Quaternion.Euler(0,0,-i*42);
            Select(false);
            SoundManager.Ensure().PlaySfx("chime");
        }

        Button Choice(string label,float x,bool positive)
        {
            var rt=Place(UiFactory.CreatePanel(card,label,Lacquer),x,-67,149,52);
            var b=rt.gameObject.AddComponent<Button>();
            UiPolish.Attach(b);
            b.targetGraphic=rt.GetComponent<Image>();
            b.transition=Selectable.Transition.None;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            b.onClick.AddListener(()=>Choose(positive));
            var glow=Panel(rt,"Glow",new Color(1,.49f,.04f,.48f),0,0,145,50);
            glow.GetComponent<Image>().sprite=UiTheme.GlowSprite();
            var border=Panel(rt,"Border",Gold,0,0,149,52).GetComponent<Image>();
            border.sprite=UiTheme.FrameSprite();
            border.type=Image.Type.Sliced;
            var text=Caption(rt,label,25,Paper,0,1,138);
            text.fontStyle=FontStyle.Bold;
            var halo=text.gameObject.AddComponent<Outline>();
            halo.effectDistance=new Vector2(2,-2);
            halo.effectColor=new Color(1,.44f,.015f,.34f);
            return b;
        }

        void Select(bool positive)
        {
            accept=positive;
            arrow.anchoredPosition=new Vector2(positive?-73:135,-67);
            Highlight(yes,positive);
            Highlight(no,!positive);
        }

        static void Highlight(Button b,bool focus)
        {
            b.image.color=focus?new Color(.24f,.09f,.025f):new Color(.14f,.065f,.065f);
            b.transform.Find("Glow").gameObject.SetActive(focus);
            b.transform.Find("Border").GetComponent<Image>().color=focus?Gold:new Color(.49f,.32f,.21f);
            var text=b.GetComponentInChildren<Text>();
            text.color=focus?new Color(1,.89f,.39f):Paper;
            text.GetComponent<Outline>().enabled=focus;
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
            performance.Build(staff.Role=="dancer",before,after);
            var strip=Panel(frame,"Title",new Color(.08f,.025f,.03f,.86f),0,-251,1000,60);
            subtitle=Caption(strip,staff.RoleName+" "+staff.Name+(staff.Role=="dancer"?"  ·  달빛 아래 춤사위":"  ·  함께 건배"),21,Gold,0,0,560);
            var skip=UiFactory.CreateButton(strip,"Return","돌아가기",16,Lacquer,Close);
            Place(skip.transform,419,0,130,38);
            opened=Time.frameCount;
        }

        void Advance(float seconds)
        {
            elapsed+=seconds;
            if(elapsed>=performance.Duration)Close();
            else{
                performance.Sample(elapsed);
                bool dance=staff.Role=="dancer";
                if(before>=30 && elapsed>=(dance?4.8f:2.78f)){
                    string line=before>=70
                        ? (dance?"이 춤의 끝은 그대만 보세요.":"이 잔을 비워도… 조금 더 머물러 줘요.")
                        : (dance?"다음 곡도 함께해 주실 거죠?":"오늘은 시간이 참 빨리 가네요.");
                    subtitle.text="“"+(owner?"주인님, ":"")+line+"”";
                }
            }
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