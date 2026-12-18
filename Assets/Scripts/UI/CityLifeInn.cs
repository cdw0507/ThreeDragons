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
        Image funds;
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
            if(_tavern)ledger=TavernAccount.Get(_state,_cs);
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
            room.Build(_state,player,_cs,guests,_tavern?Hostess.Name:null,()=>away || choices || DialogueScroll.IsOpen,
                Services,DancerServices,Meet,Machine,Purchase);
            var top=UiFactory.CreatePanel(root,"Header",new Color(.085f,.032f,.027f,.85f));
            top.anchorMin=new Vector2(0,1);top.anchorMax=Vector2.one;top.pivot=new Vector2(.5f,1);
            top.sizeDelta=new Vector2(0,68);
            _title=UiFactory.CreateText(top,"Title","",21,UiFactory.Accent,TextAnchor.MiddleCenter);
            UiFactory.Stretch(_title.rectTransform);
            _title.rectTransform.offsetMin=new Vector2(145,0);
            _title.rectTransform.offsetMax=new Vector2(-145,0);
            funds=UiFactory.CreatePanel(top,"Purse",Color.white).GetComponent<Image>();
            funds.raycastTarget=false;
            funds.rectTransform.sizeDelta=Vector2.one*48;
            var bar=UiFactory.CreatePanel(root,"Message",new Color(.08f,.03f,.026f,.88f));
            bar.anchorMin=Vector2.zero;bar.anchorMax=Vector2.right;bar.pivot=new Vector2(.5f,0);
            bar.sizeDelta=new Vector2(0,45);
            _status=UiFactory.CreateText(bar,"Hint",_venue==2?"책장 앞으로 걸어가 책을 살펴보세요. 장수를 누르면 대화하거나 책을 선물할 수 있습니다.":"주모를 눌러 주문하거나 장수와 대화하세요. 빈 슬롯·룰렛은 혼자 즐기고, 사용 중인 기계를 누르면 대결할 수 있습니다.",16,UiFactory.TextMain,TextAnchor.MiddleCenter);
            UiFactory.Stretch(_status.rectTransform);
            UiFactory.CreateBackButton(root,()=>{
                if(DialogueScroll.IsOpen || away)return;
                if(choices){Dismiss();return;}
                if(room.CloseShelf())return;
                Close();
            });
            RefreshInn();
        }

        void RefreshInn()
        {
            if(_tavern)room.ManagerLabel(ledger.Owned,Hostess.Name);
            _title.text=L.Name(_city)+(_tavern?" 주점   ·   "+room.TableCount+"상":" 서점   ·   "+(player==null?0:OfficerLife.BooksOf(_state,player.id))+"권")+
                (player==null?"   ·   둘러보기":"     "+L.Name(player)+"   기력 "+EconomyUnits.StaminaOf(_state,player.id)+"   소지금 "+_state.PersonalGoldOf(player.id).ToString("N0"));
            funds.gameObject.SetActive(player!=null);
            if(player!=null){
                MoneyArt.Balance(funds,_state.PersonalGoldOf(player.id));
                funds.rectTransform.anchoredPosition=Vector2.right*(_title.preferredWidth/2+30);
            }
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
            message=ledger.Address(player?.id,message);
            _status.text=message;
            DialogueScroll.Show((RectTransform)transform,new List<DialogueLine>{
                new DialogueLine(m.RoleName+" "+m.Name,message,m.PortraitId)});
        }

        bool Ready()
        {
            if(player!=null)return true;
            if(!_tavern){_status.text="이 도시에 장수가 있어야 합니다.";return false;}
            Say("주문과 놀이는 이 도시에 장수가 있어야 합니다.");
            return false;
        }

        void Card(string title,string subtitle,Officer visitor=null,TavernStaffMember staff=null)
        {
            Dismiss();
            choices=UiFactory.CreateFullPanel(transform,"Choices",new Color(.03f,.012f,.01f,.42f));
            var outside=choices.gameObject.AddComponent<Button>();
            outside.transition=Selectable.Transition.None;
            outside.onClick.AddListener(Dismiss);
            _listRoot=UiFactory.CreatePanel(choices,"Order",new Color(.13f,.055f,.035f,.98f));
            _listRoot.sizeDelta=new Vector2(390,staff==null?510:306);
            _listRoot.anchoredPosition=new Vector2(-Mathf.Min(328,choices.rect.width*.24f),0);
            _listRoot.localScale=Vector3.one*Mathf.Min(1f,(choices.rect.height-120)/_listRoot.sizeDelta.y);
            var edge=UiFactory.CreateFullPanel(_listRoot,"Trim",Color.white).GetComponent<Image>();
            edge.sprite=UiTheme.FrameSprite();edge.type=Image.Type.Sliced;edge.raycastTarget=false;
            if(staff!=null){
                var content=UiFactory.CreateFullPanel(_listRoot,"DancerMenu",Color.clear);
                content.anchoredPosition=Vector2.down*102;
                content.GetComponent<Image>().raycastTarget=false;
                _listRoot=content;
            }
            if(visitor!=null){
                ResidenceView.Profile(choices,_state,visitor,-_listRoot.anchoredPosition.x);
                var portrait=OfficerPortraits.Create(_listRoot,visitor,76);
                Place((RectTransform)portrait.transform,-133,177,76,76);
            }else{
                var portrait=UiFactory.CreatePanel(_listRoot,staff==null?"Hostess":"Dancer",Color.white);
                Place(portrait,-133,177,76,76);
                portrait.GetComponent<Image>().sprite=ArtLoader.LoadSprite("Commercial/VirtualPortraits/"+(staff??Hostess).PortraitId);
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
            if(o==player){
                Dismiss();
                choices=UiFactory.CreateFullPanel(transform,"Choices",new Color(0,0,0,.65f));
                choices.gameObject.AddComponent<Button>().onClick.AddListener(Dismiss);
                ResidenceView.Profile(choices,_state,o,0);
                return;
            }
            var row=customers.Find(p=>p.Officer==o);
            Card(L.Name(o),row.Note+" · 친밀도 "+OfficerLife.Affinity(_state,player.id,o.id)+"\n기력 "+EconomyUnits.StaminaOf(_state,o.id)+" · 소지금 "+_state.PersonalGoldOf(o.id).ToString("N0"),o);
            _selectedId=o.id;
            RefreshInn();
        }

        void Option(string label,int index,Action action)
        {
            AddActionButton(label,94-52*index,()=>{Dismiss();action();});
        }

        void DancerServices()
        {
            var dancer=OfficerLife.TavernStaffFor(_state,_city.id)[1];
            if(player==null){
                _status.text="공연을 신청하려면 이 도시에 장수가 있어야 합니다.";
                return;
            }
            bool mine=ledger.Owner==player.id;
            var bond=ledger.Bond(player.id);
            Card("무희 · "+dancer.Name,ledger.Address(player.id,"한 곡 추어 볼까요?")+"\n친밀도 "+bond.DancerAffinity,staff:dancer);
            Option("무희 공연 · "+(mine?"무료":"20금화")+" · 기력 +100",0,()=>{
                away=true;
                TavernInterlude.Prompt((RectTransform)transform,dancer,ledger,_state,player.id,RefreshInn,ResumeInn);
            });
            Option("이야기 나누기",1,()=>{
                string[] lines={"비단 소매가 바람을 타는 순간이 제일 좋아요.","다음엔 북소리에 맞춰 검무를 춰 보고 싶어요.",
                    "오늘은 어느 고을에서 오셨어요? 먼 길을 오셨다면 잠시 쉬어 가세요."};
                string line=ledger.Address(player.id,lines[UnityEngine.Random.Range(0,lines.Length)]);
                DialogueScroll.Show((RectTransform)transform,new List<DialogueLine>{
                    new DialogueLine("무희 "+dancer.Name,line,dancer.PortraitId)});
            });
            Option("인연 살펴보기",2,()=>{
                away=true;
                TavernHall.Show(transform.parent,_state,player,ledger,guests,ResumeInn);
            });
        }

        void Services()
        {
            if(!Ready())return;
            bool mine=ledger.Owner==player.id;
            Card((ledger.Owned?"지점장 · ":"주모 · ")+Hostess.Name,ledger.Address(player.id,"어서 오세요. 무엇을 준비할까요?"));
            Option(ledger.Owned?(mine?"내 주점":"매입 완료"):"주점 매입",0,()=>{
                if(ledger.Owned || ledger.Pledged || ledger.Challenged){Say("이미 주인이 있거나 담보로 잡힌 주점이에요.");return;}
                int price=TavernAccount.Price(_cs);
                Card("주점 매입","개인금으로 이 가게를 인수하시겠어요?");
                Option("매입 확정 · "+price.ToString("N0")+"금화",0,()=>{
                    Say(ledger.Buy(_state,player.id)?"이제 이 주점의 주인이세요. 매달 한 번은 무료로 연회를 열 수 있어요.":"매입할 개인금과 소유권을 확인해 주세요.");
                    RefreshInn();
                });
                Option("그만두기",1,Services);
            });
            Option("연회 열기 · "+guests.Count+"명",1,Banquet);
            Option("술 한 잔 · "+(mine?"무료":"5금화")+" · 기력 +50",2,()=>{
                string result=ledger.Drink(_state,player.id);
                Say(result.Contains("부족")?result:"따뜻한 술을 데웠어요. 천천히 드세요. "+result);
                RefreshInn();
            });
            Option("전국 주점 · 휴식 · 인연",3,()=>{
                away=true;
                TavernHall.Show(transform.parent,_state,player,ledger,guests,ResumeInn);
            });
            Option("주모와 한잔 · "+(mine?"무료":"10금화")+" · 기력 +50",4,()=>{
                if(!mine && _state.PersonalGoldOf(player.id)<TavernAccount.VisitPrice(Hostess)){Say("건배에는 10금화가 필요해요.");return;}
                away=true;
                TavernInterlude.Prompt((RectTransform)transform,Hostess,ledger,_state,player.id,RefreshInn,ResumeInn,true);
            });
            if(ledger.ManagerRival==player.id || ledger.Eligible(_cs,player.id))
                Option(ledger.Challenged?"주모와 대결 계속":"주모의 대결 제안",5,()=>Machine(1,true));
            else if(ledger.Pledged && ledger.Challenger==player.id)Option("기존 담보전 계속",5,()=>{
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

        void Machine(int slot)=>Machine(slot,false);

        void Machine(int slot,bool manager)
        {
            if(!Ready())return;
            Officer opponent=manager?null:room.Opponent(slot);
            void Join(bool wheel){
                away=true;
                TavernGamblingView.Show((RectTransform)transform.parent,_state,_city,player,msg=>ResumeInn(),
                    machineSeat:true,opponent:opponent,challenge:manager,wheel:wheel);
            }
            if(opponent==null){Join(slot>=2);return;}
            Card(L.Name(opponent),(slot>=2?"룰렛 ":"슬롯 ")+(slot%2+1)+" 이용 중\n소지금 "+_state.PersonalGoldOf(opponent.id).ToString("N0"),opponent);
            Option("슬롯 대결",0,()=>Join(false));
            Option("룰렛 대결",1,()=>Join(true));
        }

        string previousLine;
        void SpeakTo(Officer target)
        {
            Dismiss();
            var lines=new List<string>{
                "임무를 꾸준히 맡다 보면 그 일에 필요한 능력도 는다더군.",
                "사람 마음을 얻으려면 서두르지 말고 자주 얼굴을 보이는 게 좋소.",
                "잠입할 땐 순찰병의 시야부터 살피시오. 붙잡히면 옥살이를 할 수도 있소.",
                _tavern?"오늘따라 술맛이 참 좋지 않소?":"책을 읽다 보니 벌써 해가 기울었구려.",
                _tavern?"술은 한 잔이면 족하오. 취기가 오르면 머리가 잘 안 돌아가거든.":"서원에서 새 책을 사면 지력을 기르는 데 도움이 된다오."
            };
            var shared=OfficerLife.SharedBookTitles(_state,player.id,target.id);
            if(shared.Count>0)lines.Add("그대도 《"+shared[0]+"》을 읽었소? 어느 대목이 가장 좋았소?");
            var news=new List<string>();
            foreach(var o in _state.FreeOfficers()){
                if(o==target||o==player||_state.DeadOfficers.Contains(o.id)||_state.PrisonerOf.ContainsKey(o.id))continue;
                string home=OfficerLife.HomeCityOf(_state,o);
                if(string.IsNullOrEmpty(home)||!_state.Data.CityById.TryGetValue(home,out var city))continue;
                int might=_state.EffectiveStat(o,"might"),intel=_state.EffectiveStat(o,"intelligence");
                if(Math.Max(might,intel)>=75)
                    news.Add(L.Name(city)+"에 아직 임관하지 않은 "+L.Name(o)+"이라는 인물이 있다더군. "+
                        (might>intel?"무예가 출중한 호걸이라오.":"지략이 뛰어나 참모로 삼을 만하다오."));
            }
            if(news.Count>0)for(int i=0;i<3;i++)lines.Add(news[_rng.Next(news.Count)]);
            lines.RemoveAll(x=>x==previousLine);
            previousLine=lines[_rng.Next(lines.Count)];
            RefreshInn();
            _status.text=L.Name(target)+" · 친밀도 "+OfficerLife.Affinity(_state,player.id,target.id);
            DialogueScroll.Show((RectTransform)transform,new List<DialogueLine>{new DialogueLine(target,previousLine)});
        }

        void Purchase(int index)
        {
            if(!Ready())return;
            bool owned=OfficerLife.Library(_state,player.id).ContainsKey(index);
            int cost=OfficerLife.BookCost(OfficerLife.BooksOf(_state,player.id));
            if(!owned && OfficerLife.BuyBook(_state,player.id,index)==null){
                _status.text="책을 살 소지금이 부족합니다.";
                return;
            }
            string note="《"+OfficerLife.Title(index)+"》"+(owned?" 다시 읽기":" 구입   −"+cost+"금   ·   지력 경험치 +"+cost/10);
            if(!owned)SoundManager.Ensure().PlaySfx("coin");
            _status.text=note;
            RefreshInn();
            room.Study(gain=>{
                _status.text=note+(gain>0?"   ·   기력 +"+gain:
                    OfficerLife.ReadThisMonth(_state,player.id)?"   ·   이달 독서 회복 완료":"   ·   기력 최대");
                RefreshInn();
            });
        }

        void Gifts(Officer target)
        {
            Card("도서 선물",L.Name(target)+"에게 건넬 책을 고르세요.",target);
            void Section(string heading,float y,float h,bool premium)
            {
                var text=UiFactory.CreateText(_listRoot,"Section",heading,17,UiFactory.Accent);
                Place(text.rectTransform,0,y,338,26);
                var content=UiFactory.CreateScrollList(_listRoot,"Books");
                Place((RectTransform)content.parent.parent,0,y-h/2-16,354,h);
                void Entry(string title,int price,int volume,string item)
                {
                    bool owned=item==null && OfficerLife.Library(_state,target.id).ContainsKey(volume);
                    var row=UiFactory.CreateButton(content,"Gift",title+" · "+price+"금"+(owned?" (보유)":""),15,UiFactory.PanelLight,()=>{
                        if(!OfficerLife.GiveBook(_state,player.id,target.id,volume,item))return;
                        Dismiss();
                        RefreshInn();
                        _status.text=L.Name(target)+" · 친밀도 "+OfficerLife.Affinity(_state,player.id,target.id);
                        DialogueScroll.Show((RectTransform)transform,new List<DialogueLine>{
                            new DialogueLine(target,"《"+title+"》을 내게 주시다니! 두고두고 읽겠소.")});
                    });
                    row.interactable=!owned;
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight=42;
                }
                if(premium){
                    foreach(var item in OfficerLife.ItemsOf(_state,player.id))
                        if(item.Kind=="book")Entry(item.Name,item.Price,-1,item.Id);
                }else foreach(var book in OfficerLife.Library(_state,player.id))
                    Entry(OfficerLife.Title(book.Key),book.Value,book.Key,null);
                if(content.childCount==0)UiFactory.CreateText(content,"Empty","보유한 책이 없습니다",15,UiFactory.TextMain);
            }
            Section("명품 서적 · 시장",111,100,true);
            Section("일반 서적 · 서원",-29,164,false);
        }
    }
}
