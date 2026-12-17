using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public partial class CityLifeView
    {
        TavernRoom room;
        RectTransform choices;
        Officer player;
        TavernAccount ledger;
        List<PersonRow> customers;
        bool away;
        readonly List<Officer> guests=new List<Officer>();
        TavernStaffMember Hostess=>OfficerLife.TavernStaffFor(_state,_city.id)[0];

        void BuildInn(RectTransform root,Officer buyer)
        {
            player=buyer;
            ledger=TavernAccount.Get(_state,_cs);
            customers=PeopleHere();
            foreach(var row in customers)
                if(row.Officer!=player && !_state.DeadOfficers.Contains(row.Officer.id)
                    && !_state.PrisonerOf.ContainsKey(row.Officer.id) && !guests.Contains(row.Officer))
                    guests.Add(row.Officer);
            UiFactory.RegisterModal(root);
            gameObject.AddComponent<Image>().color=new Color(.09f,.04f,.03f);
            var scene=new GameObject("Interior",typeof(RectTransform),typeof(RawImage));
            scene.transform.SetParent(root,false);
            UiFactory.Stretch((RectTransform)scene.transform);
            room=scene.AddComponent<TavernRoom>();
            room.Build(_cs,guests,Hostess.Name,()=>away || choices || DialogueScroll.IsOpen,
                Services,Meet,Machine);
            var top=UiFactory.CreatePanel(root,"Header",new Color(.085f,.032f,.027f,.85f));
            top.anchorMin=new Vector2(0,1);top.anchorMax=Vector2.one;top.pivot=new Vector2(.5f,1);
            top.sizeDelta=new Vector2(0,68);
            _title=UiFactory.CreateText(top,"Title","",21,UiFactory.Accent,TextAnchor.MiddleCenter);
            UiFactory.Stretch(_title.rectTransform);
            _title.rectTransform.offsetMin=new Vector2(145,0);
            _title.rectTransform.offsetMax=new Vector2(-145,0);
            var bar=UiFactory.CreatePanel(root,"Message",new Color(.08f,.03f,.026f,.88f));
            bar.anchorMin=Vector2.zero;bar.anchorMax=Vector2.right;bar.pivot=new Vector2(.5f,0);
            bar.sizeDelta=new Vector2(0,45);
            _status=UiFactory.CreateText(bar,"Hint","주모를 눌러 주문하거나 장수와 대화하세요. 슬롯은 빈자리에서 혼자, 이용 중인 자리에서 대결합니다.",16,UiFactory.TextMain,TextAnchor.MiddleCenter);
            UiFactory.Stretch(_status.rectTransform);
            UiFactory.CreateBackButton(root,()=>{
                if(DialogueScroll.IsOpen || away)return;
                if(choices){Dismiss();return;}
                Close();
            });
            RefreshInn();
        }

        void RefreshInn()
        {
            _title.text=L.Name(_city)+" 주점   ·   "+room.TableCount+"상"+
                (player==null?"   ·   둘러보기":"     "+L.Name(player)+"   "+_state.PersonalGoldOf(player.id).ToString("N0")+"금화");
            if(_selectedId!=null && choices){
                ClearRows();
                GuestActions(customers,player.id);
            }
        }

        void Dismiss()
        {
            ClearRows();
            if(choices){choices.gameObject.SetActive(false);Destroy(choices.gameObject);}
            _selectedId=null;
            choices=null;
        }

        void Say(string message)
        {
            var m=Hostess;
            _status.text=message;
            DialogueScroll.Show((RectTransform)transform,new List<DialogueLine>{
                new DialogueLine(m.RoleName+" "+m.Name,message,m.PortraitId)});
        }

        bool Ready()
        {
            if(player!=null)return true;
            Say("주문과 놀이는 이 도시에 장수가 있어야 합니다.");
            return false;
        }

        void Card(string title,string subtitle,Officer visitor=null)
        {
            Dismiss();
            choices=UiFactory.CreateFullPanel(transform,"Choices",new Color(.03f,.012f,.01f,.42f));
            var outside=choices.gameObject.AddComponent<Button>();
            outside.transition=Selectable.Transition.None;
            outside.onClick.AddListener(Dismiss);
            _listRoot=UiFactory.CreatePanel(choices,"Order",new Color(.13f,.055f,.035f,.98f));
            _listRoot.sizeDelta=new Vector2(390,484);
            _listRoot.anchoredPosition=new Vector2(-Mathf.Min(328,choices.rect.width*.24f),0);
            _listRoot.localScale=Vector3.one*Mathf.Min(1f,(choices.rect.height-120)/484);
            var edge=UiFactory.CreateFullPanel(_listRoot,"Trim",Color.white).GetComponent<Image>();
            edge.sprite=UiTheme.FrameSprite();edge.type=Image.Type.Sliced;edge.raycastTarget=false;
            if(visitor!=null){
                var portrait=OfficerPortraits.Create(_listRoot,visitor,76);
                Place((RectTransform)portrait.transform,-133,177,76,76);
            }else{
                var portrait=UiFactory.CreatePanel(_listRoot,"Hostess",Color.white);
                Place(portrait,-133,177,76,76);
                portrait.GetComponent<Image>().sprite=ArtLoader.LoadSprite("Commercial/VirtualPortraits/"+Hostess.PortraitId);
            }
            var heading=UiFactory.CreateText(_listRoot,"Title",title,21,UiFactory.Accent);
            Place(heading.rectTransform,32,199,224,36);
            var note=UiFactory.CreateText(_listRoot,"Description",subtitle,15,UiFactory.TextMain);
            Place(note.rectTransform,32,158,224,49);
            var cancel=UiFactory.CreateButton(_listRoot,"Dismiss","×",22,UiFactory.Panel,Dismiss);
            Place((RectTransform)cancel.transform,157,202,42,42);
        }

        void Meet(Officer o)
        {
            if(!Ready())return;
            var row=customers.Find(p=>p.Officer==o);
            Card(L.Name(o),row.Note+" · 친밀도 "+OfficerLife.Affinity(_state,player.id,o.id),o);
            _selectedId=o.id;
            RefreshInn();
        }

        void Option(string label,int index,Action action)
        {
            AddActionButton(label,94-52*index,()=>{Dismiss();action();});
        }

        void Services()
        {
            if(!Ready())return;
            bool mine=ledger.Owner==player.id;
            Card("주모 · "+Hostess.Name,"어서 오세요. 무엇을 준비할까요?");
            Option(ledger.Owned?(mine?"내 주점":"매입 완료"):"주점 매입",0,()=>{
                if(ledger.Owned || ledger.Pledged){Say("이미 주인이 있거나 담보로 잡힌 주점이에요.");return;}
                int price=TavernAccount.Price(_cs);
                Card("주점 매입","개인금으로 이 가게를 인수하시겠어요?");
                Option("매입 확정 · "+price.ToString("N0")+"금화",0,()=>{
                    Say(ledger.Buy(_state,player.id)?"이제 이 주점의 주인이세요. 매달 한 번은 무료로 연회를 열 수 있어요.":"매입할 개인금과 소유권을 확인해 주세요.");
                    RefreshInn();
                });
                Option("그만두기",1,Services);
            });
            Option("연회 열기 · "+guests.Count+"명",1,Banquet);
            Option("술 한 잔 · "+(mine?"무료":"5금화")+" · 기력 +10",2,()=>{
                string result=ledger.Drink(_state,player.id);
                Say(result.Contains("부족")?result:"따뜻한 술을 데웠어요. 천천히 드세요. "+result);
                RefreshInn();
            });
            Option("전국 주점 · 휴식 · 인연",3,()=>{
                away=true;
                TavernHall.Show(transform.parent,_state,player,ledger,guests,ResumeInn);
            });
            if(!ledger.Owned)Option("주인과 담보전",4,()=>{
                away=true;
                TavernGamblingView.Show((RectTransform)transform.parent,_state,_city,player,msg=>ResumeInn(),true);
            });
        }

        void ResumeInn()
        {
            if(!this)return;
            away=false;
            RefreshInn();
        }

        void Banquet()
        {
            if(guests.Count==0){Say("아직 연회에 모실 손님이 없어요.");return;}
            bool free=ledger.FreeFeast(_state,player.id);
            int wait=OfficerLife.BanquetCooldownLeft(_state,player.id);
            if(!free && wait>0){Say(wait+"개월 뒤에 연회를 다시 열 수 있어요.");return;}
            Card("연회 준비",guests.Count+"분의 자리를 마련할게요. 규모를 정해 주세요.");
            for(int i=0;i<3;i++){
                int tier=i;
                string size=new[]{"소연회","중연회","대연회"}[i];
                Option(size+" · "+(free?"무료":OfficerLife.BanquetCost(i,guests.Count)+"금화"),i,()=>{
                    string result=OfficerLife.HoldBanquet(_state,player.id,_city.id,tier,guests);
                    if(result!=null)room.Toast();
                    Say(result==null?"개인금과 초대할 손님을 확인해 주세요.":size+"상을 차렸어요. "+guests.Count+"분과 함께 건배하세요! 기력 +20 · 친밀도 +"+new[]{6,10,16}[tier]);
                    RefreshInn();
                });
            }
        }

        void Machine(int slot)
        {
            if(!Ready())return;
            Officer opponent=room.Opponent(slot);
            away=true;
            TavernGamblingView.Show((RectTransform)transform.parent,_state,_city,player,msg=>ResumeInn(),
                machineSeat:true,opponent:opponent);
        }
    }
}
