using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public sealed class TavernHall : MonoBehaviour
    {
        private GameState _state;
        private Officer _host;
        private TavernAccount _account;
        private List<Officer> _guests;
        private Action _refresh;
        private RectTransform _content;
        private Text _status;
        private bool _invitation;
        private bool _closed;
        private bool _buyConfirm;
        private int _page;

        public static void Show(Transform parent, GameState state, Officer host,
            TavernAccount account, List<Officer> guests, Action refresh)
        {
            var root = UiFactory.CreateFullPanel(parent,"TavernHall",new Color(.10f,.05f,.065f,.99f));
            UiFactory.FitModal(root,.9f);
            var view = root.gameObject.AddComponent<TavernHall>();
            view._state = state;
            view._host = host;
            view._account = account;
            view._guests = guests;
            view._invitation = guests == null;
            view._refresh = refresh;
            view.Draw();
            UiFactory.CreateBackButton(root,view.Close);
        }

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            _refresh?.Invoke();
            UiTransitions.PopOutAndDestroy(gameObject);
        }

        private static void Place(RectTransform rt,float x,float y,float w,float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f,.5f);
            rt.anchoredPosition = new Vector2(x,y);
            rt.sizeDelta = new Vector2(w,h);
        }

        private void Clear()
        {
            if (_content != null)
            {
                _content.gameObject.SetActive(false);
                Destroy(_content.gameObject);
            }
            _content = UiFactory.CreateFullPanel(transform,"Stage",Color.clear);
            _content.GetComponent<Image>().raycastTarget = false;
            _content.SetAsFirstSibling();
        }

        private Text Label(string value,float x,float y,int size,int width)
        {
            Text t = UiFactory.CreateText(_content,"Caption",value,size,UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(t.rectTransform,x,y,width,68);
            return t;
        }

        private void Button(string label,float x,float y,int width,Action action)
        {
            var b = UiFactory.CreateButton(_content,"Service",label,17,UiFactory.PanelLight,
                () => { if (!_closed) action(); });
            Place((RectTransform)b.transform,x,y,width,52);
        }

        private void Draw(string message = "")
        {
            Clear();
            string id = _host.id;
            var city = _state.Cities[_account.CityId];
            var bond = _account.Bond(id);
            bool present = string.IsNullOrEmpty(_account.Joined);
            bool owner = _account.Owner == id;
            int owned = 0;
            foreach (var a in _state.Taverns.Values) if (a.Owner == id) owned++;
            Label(L.Name(city.Def)+" 주점   ·   "+new[]{"하","중","상"}[TavernAccount.Tier(city)]
                +"등급   ·   "+(owner ? "내 가게" : "주인 보유 "+_account.Cash.ToString("N0")+"금화"),
                0,292,26,876);
            Label(L.Name(_host)+"   ·   "+_state.PersonalGoldOf(id)+"금화   ·   기력 "
                +EconomyUnits.StaminaOf(_state,id)+"   ·   "+EconomyUnits.IllnessLabel(_state,id),
                0,240,19,980);
            var staff=OfficerLife.TavernStaffFor(_state,_account.CityId);
            for(int i=0;i<2;i++)
            {
                var m=staff[i];
                int x=-434+i*242;
                Prop(_content,x,56,188,194,UiFactory.Accent);
                var image=Prop(_content,x,56,184,190,Color.white).GetComponent<Image>();
                image.sprite=ArtLoader.LoadSprite("Commercial/VirtualPortraits/"+m.PortraitId);
                image.preserveAspect=true;
                Label(m.RoleName+" · "+m.Name,x,-68,19,232);
                Label("친밀도 "+bond.Score(m)+" / 100",x,-108,17,232);
            }
            Label(_invitation ? "“좀 쉬다가세요. 술과 안주를 준비했어요.”"
                : owner ? "“오늘도 편하게 쉬어 가세요.”" : "“따뜻한 술을 내올까요?”",
                -313,192,20,516);

            if (!_invitation)
            {
                Button("전국 주점 · "+owned+"곳 소유",466,294,284,()=>Directory(_page));
                if (!_account.Owned && !_account.Pledged)
                {
                    int price = TavernAccount.Price(city);
                    Button((_buyConfirm ? "매입 확정 " : "주점 매입 ")+price.ToString("N0")+"금화",
                        -319,-231,358,()=>
                        {
                            if (!_buyConfirm) { _buyConfirm=true; Draw("한 번 더 누르면 개인금으로 매입합니다."); return; }
                            _buyConfirm=false;
                            Draw(_account.Buy(_state,id) ? "주점 매입 완료" : "개인금과 소유권을 확인하세요.");
                        });
                }
                Button("기계 이용",-465,-296,213,OpenGame);
                if (owner)
                {
                    int room = OfficerLife.PrivateTroopCap(_state,_host)-OfficerLife.PrivateTroopsOf(_state,id);
                    int cost = OfficerLife.TavernCrowdDrinkCost(Math.Min(room,OfficerLife.TavernCrowdSize(_state,city)));
                    Button("사병 모집 · "+cost+"금화",-214,-296,212,Recruit);
                }
                bool free = _account.FreeFeast(_state,id);
                int wait = OfficerLife.BanquetCooldownLeft(_state,id);
                Label("연회   ·   초대 장수 "+_guests.Count+"명   ·   "
                    +(free ? "이달 1회 무료" : wait>0 ? wait+"개월 후 가능" : "기력 +20"),
                    243,183,19,608);
                for (int i=0; i<3; i++)
                {
                    int tier=i;
                    Button(new[]{"소연회","중연회","대연회"}[i]+"  "+(free ? "무료" :
                        OfficerLife.BanquetCost(i,_guests.Count)+"금화"),
                        51+i*192,122,184,()=>Feast(tier));
                }
                Button("개인 술 한 잔  ·  기력 +10  ·  "+(owner ? "무료" : "5금화"),
                    243,55,568,()=>Draw(_account.Drink(_state,id)));
            }
            if (owner || (present && bond.Invited))
                Button("함께 쉬기  ·  기력 +30 / 건강 회복  ·  "+(owner ? "무료" : "20금화"),
                    243,-11,568,()=>
                    {
                        string result = _account.Rest(_state,id);
                        if (_invitation && !_account.Bond(id).Invited)
                        {
                            _invitation=false;
                            _guests=Guests(_account.CityId);
                        }
                        Draw(result);
                    });
            else if (present) Label("큰 판돈을 걸거나 크게 이기면 휴식 초대를 받습니다.",243,-11,17,580);
            for(int i=0;i<2;i++)
            {
                var m=staff[i];
                int y=-79-64*i;
                Label(m.RoleName,3,y,18,92);
                if(bond.Score(m)<100)
                {
                    Label("친밀도 100에 데려오기 가능",286,y,17,440);
                    continue;
                }
                if(!MarriageSystem.HasPrimary(_state,id))
                    Button("정실로 맞이",133,y,146,()=>Draw(_account.Invite(_state,id,m,"primary")));
                else Label("정실 있음",133,y,16,146);
                Button("측실로 맞이",290,y,146,()=>Draw(_account.Invite(_state,id,m,"secondary")));
                Button("하녀로 고용",447,y,146,()=>Draw(_account.Invite(_state,id,m,"servant")));
            }
            _status = Label(message,246,-221,17,606);
            Button(_invitation ? "지금은 사양하기" : "돌아가기",242,-294,342,Close);
        }

        private void OpenGame()
        {
            if (_account.Owned)
            {
                _status.text="이미 인수한 가게입니다. 기존 손님 대결은 주점에서 이용하세요.";
                return;
            }
            TavernGamblingView.Show((RectTransform)transform.parent,_state,
                _state.Cities[_account.CityId].Def,_host,msg=>Draw(),true);
        }

        private void Recruit()
        {
            if (_account.Owner != _host.id) { _status.text="내 주점에서 이용할 수 있습니다."; return; }
            int before = OfficerLife.PrivateTroopsOf(_state,_host.id);
            string msg = OfficerLife.RecruitTavernCrowd(_state,_host.id,_account.CityId);
            int after = OfficerLife.PrivateTroopsOf(_state,_host.id);
            Draw(msg == null ? "개인금, 모집 대기 기간과 사병 상한을 확인하세요."
                : "사병 "+(after-before)+"명 합류 · 총 "+after+"명 · 월 유지비 "
                    +OfficerLife.MonthlyPrivateCost(_state,_host.id).ToString("0.###"));
        }

        private List<Officer> Guests(string cityId)
        {
            var result = new List<Officer>();
            foreach (Officer o in _state.OfficersIn(cityId))
                if (o.id != _host.id && OfficerLife.AppearsAtVenue(_state,o,"tavern"))
                    result.Add(o);
            foreach (var visit in OfficerLife.VisitorsAt(_state,cityId))
                if (visit.OfficerId != _host.id && _state.Data.OfficerById.TryGetValue(
                    visit.OfficerId,out Officer o) && !result.Contains(o) &&
                    OfficerLife.AppearsAtVenue(_state,o,"tavern")) result.Add(o);
            return result;
        }

        private void Directory(int page)
        {
            Clear();
            _page = page;
            var cities = _state.Data.Cities;
            Label("전국 주점   ·   "+(page+1)+" / "+((cities.Count+19)/20),0,298,28,860);
            Label("개인금 "+_state.PersonalGoldOf(_host.id)+"금화   ·   장수의 주둔지는 바뀌지 않습니다.",
                0,240,18,940);
            for (int i=0; i<20 && page*20+i<cities.Count;i++)
            {
                var city = cities[page*20+i];
                if (!_state.Cities.TryGetValue(city.id,out CityState cs)) continue;
                _state.Taverns.TryGetValue(city.id,out TavernAccount a);
                string note=a!=null && a.Owned ? (a.Owner==_host.id ?
                    (a.FreeFeast(_state,_host.id) ? "내 가게 · 무료 연회" : "내 가게") : "매각 완료")
                    : a!=null && a.Pledged ? "담보 중" : TavernAccount.Price(cs).ToString("N0")+"금화";
                Button(L.Name(city)+" · "+note,(i%4-1.5f)*289,161-i/4*84,282,()=>
                {
                    _account=TavernAccount.Get(_state,cs);
                    _guests=Guests(city.id);
                    _buyConfirm=false;
                    Draw();
                });
            }
            if (page>0) Button("이전",-313,-268,220,()=>Directory(page-1));
            if ((page+1)*20<cities.Count) Button("다음",313,-268,220,()=>Directory(page+1));
            Button("현재 주점",0,-268,220,()=>Draw());
        }

        private void Feast(int tier)
        {
            string result = OfficerLife.HoldBanquet(_state,_host.id,_account.CityId,tier,_guests);
            if (result == null)
            {
                _status.text = "참석 장수와 개인금, 연회 대기 기간을 확인하세요.";
                return;
            }
            Clear();
            Label("연회  ·  함께 잔을 들어 주오!",0,291,30,900);
            for (int i=-1; i<=1; i++) Dancer(i*260,139,i+2,true);
            var party = new List<Officer> { _host };
            party.AddRange(_guests);
            int count = Math.Min(8,party.Count);
            for (int i=0; i<count; i++)
            {
                float x=(i-(count-1)*.5f)*139;
                var portrait = OfficerPortraits.Create(_content,party[i],103);
                if (portrait!=null) Place((RectTransform)portrait.transform,x,-79,103,103);
                Label(L.Name(party[i]),x,-156,16,137);
                RectTransform cup = Cup(_content,x+44,-109);
                RealFx.Tween(cup,2.6f,i*.06f,t=>{
                    if (cup==null) return false;
                    float lift=Mathf.SmoothStep(0,1,t*4)*Mathf.SmoothStep(0,1,(1-t)*4);
                    cup.anchoredPosition=new Vector2(x+44-18*lift,-109+113*lift);
                    cup.localRotation=Quaternion.Euler(0,0,18*lift);
                    return true;
                });
            }
            Label(_guests.Count+"명과 건배  ·  기본 친밀도 +"+new[]{6,10,16}[tier]
                +"  ·  참석자 기력 +20",0,-218,21,1080);
            Button("연회 마치기",0,-288,300,()=>Draw(result));
            SoundManager.Ensure().PlaySfx("chime");
        }

        private static RectTransform Prop(Transform parent,float x,float y,float w,float h,
            Color paint,float angle=0)
        {
            var p=UiFactory.CreatePanel(parent,"Decoration",paint);
            p.GetComponent<Image>().raycastTarget=false;
            Place(p,x,y,w,h);
            p.localRotation=Quaternion.Euler(0,0,angle);
            return p;
        }

        private static RectTransform Cup(Transform parent,float x,float y)
        {
            var cup=Prop(parent,x,y,32,18,UiFactory.Accent);
            Prop(cup,0,9,38,5,Color.white);
            Prop(cup,0,-12,8,9,UiFactory.Accent);
            Prop(cup,0,-18,24,4,UiFactory.Accent);
            return cup;
        }

        private void Table(float x,float y)
        {
            var table=Prop(_content,x,y,354,19,new Color(.46f,.19f,.09f));
            Prop(table,0,9,362,4,UiFactory.Accent);
            Cup(table,-110,38);
            Prop(table,-54,38,36,54,new Color(.11f,.48f,.41f));
            Prop(table,-54,69,18,16,UiFactory.Accent);
            Prop(table,65,18,133,12,Color.white);
            for (int j=0; j<5; j++)
                Prop(table,15+j*25,33,22,20,j%2==0 ? UiFactory.Accent :
                    new Color(.82f,.27f,.13f)).GetComponent<Image>().sprite=UiFactory.CircleSprite();
        }

        private void Dancer(float x,float y,int variant,bool animate)
        {
            var body=Prop(_content,x,y,84,106,Color.clear);
            Color robe = variant%2==0 ? new Color(.65f,.12f,.17f) : new Color(.04f,.41f,.39f);
            for (int j=-2; j<=2; j++)
                Prop(body,j*18,-82,30,83,robe,j*10);
            Prop(body,0,-24,78,76,robe);
            for (int j=-1; j<=1; j+=2)
            {
                int side=j;
                var sleeve=Prop(body,j*32,-4,40,97,robe,j*50);
                sleeve.pivot=new Vector2(.5f,1);
                Prop(sleeve,0,-83,44,17,UiFactory.Accent);
                Prop(sleeve,0,-104,24,25,new Color(.98f,.79f,.61f));
                Prop(body,j*10,-16,10,65,UiFactory.Accent,-j*31);
                if (animate) RealFx.Tween(sleeve,4.5f,0,t=>{
                    if (sleeve==null) return false;
                    float beat=t*6*Mathf.PI+variant;
                    sleeve.localRotation=Quaternion.Euler(0,0,side*94+48*Mathf.Sin(beat));
                    return true;
                });
            }
            Prop(body,0,-46,88,13,UiFactory.Accent);
            var face=CommonWomanPortraitView.Create(body,106,_account.Profile(variant));
            Place((RectTransform)face.transform,0,58,106,106);
            if (animate) RealFx.Tween(body,4.5f,0,t=>{
                if (body==null) return false;
                float beat=t*6*Mathf.PI+variant;
                body.anchoredPosition=new Vector2(x+31*Mathf.Sin(beat),y+8*Mathf.Sin(beat*2));
                body.localRotation=Quaternion.Euler(0,0,9*Mathf.Sin(beat));
                return true;
            });
        }
    }
}
