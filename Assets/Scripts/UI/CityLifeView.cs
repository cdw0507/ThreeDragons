using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 도시 생활 화면: 시장(명품 구입)과 주점(장수 만남).
    /// 시장은 개인돈으로 유명 무기/명마/보물을 사는 곳입니다.
    /// 주점에는 실제로 이 도시에 배치된 장수, 정찰/명품 구입으로
    /// 방문 중인 타세력 장수, 연고지가 이 도시인 재야 장수만
    /// 나타납니다. 대화/술 대접으로 친밀도를 올리고 등용을
    /// 시도할 수 있습니다.
    /// </summary>
    public partial class CityLifeView : MonoBehaviour
    {
        private GameState _state;
        private City _city;
        private CityState _cs;
        private Action<string> _onClose;
        private int _venue; // 0 시장 1 주점 2 서원
        private bool _tavern { get { return _venue == 1; } }
        private string _buyerId;
        private string _giftRecipientId; // null이면 본인 구입
        private string _selectedId;
        private readonly System.Random _rng = new System.Random();

        private Text _title;
        private Text _status;
        // 행 캐스케이드는 열기/탭 전환 때만 (Refresh가 잦음)
        private bool _animateRows = true;
        private RectTransform _listRoot;
        private readonly List<GameObject> _rows = new List<GameObject>();

        public static CityLifeView Show(RectTransform parent,
            GameState state, City city, bool tavern,
            Action<string> onClose)
        {
            return ShowVenue(parent, state, city, tavern ? 1 : 0,
                onClose);
        }

        /// <summary>venue: 0 시장 / 1 주점(무장) / 2 서원(문관).</summary>
        public static CityLifeView ShowVenue(RectTransform parent,
            GameState state, City city, int venue,
            Action<string> onClose)
        {
            GameObject go = new GameObject("CityLife",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CityLifeView view = go.AddComponent<CityLifeView>();
            view.Build(state, city, venue, onClose);
            return view;
        }

        private List<Officer> OwnOfficersHere()
        {
            var list = new List<Officer>();
            foreach (KeyValuePair<string, string> kv in _state.OfficerCity)
            {
                string f;
                Officer o;
                if (kv.Value == _city.id &&
                    _state.OfficerFaction.TryGetValue(kv.Key, out f) &&
                    f == _state.PlayerFactionId &&
                    _state.Data.OfficerById.TryGetValue(kv.Key, out o))
                    list.Add(o);
            }
            if(_venue==0)
            {
                var actor=TaxCaravanSystem.RaidActor(_state);
                if(actor!=null)
                {
                    list.Remove(actor);
                    if(OfficerLife.MarketLocation(_state,actor.id)==_city.id &&
                        !_state.PrisonerOf.ContainsKey(actor.id) && !_state.DeadOfficers.Contains(actor.id))list.Insert(0,actor);
                }
            }
            list.Sort((a, b) =>
                GameState.TotalStats(b).CompareTo(GameState.TotalStats(a)));
            var ruler=_state.RulerOf(_state.PlayerFactionId);
            if(ruler!=null && (list.Remove(ruler)||(_venue!=0 && _state.PlayerOfficer==null && !_state.DeadOfficers.Contains(ruler.id) && !_state.PrisonerOf.ContainsKey(ruler.id))))list.Insert(0,ruler);
            if (_state.PlayerOfficer != null && (_venue!=0 || list.Contains(_state.PlayerOfficer)) &&
                !_state.DeadOfficers.Contains(_state.PlayerOfficerId) &&
                !_state.PrisonerOf.ContainsKey(_state.PlayerOfficerId))
            {
                list.Remove(_state.PlayerOfficer);
                list.Insert(0,_state.PlayerOfficer);
            }
            return list;
        }

        private void Build(GameState state, City city, int venue,
            Action<string> onClose)
        {
            _state = state;
            _city = city;
            _venue = venue;
            _onClose = onClose;
            if (_state != null && _city != null)
                _state.Cities.TryGetValue(_city.id, out _cs);
            var own = OwnOfficersHere();
            _buyerId = own.Count > 0 ? own[0].id : null;

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            if (_venue!=0)
            {
                BuildInn(root, own.Count > 0 ? own[0] : null);
                return;
            }
            UiFactory.RegisterModal(root);
            root=TavernRoom.Facility(root,_venue,Close,own.Count>0?own[0]:null,state);
            root.GetComponent<Image>().color = new Color(0.10f, 0.09f, 0.07f, 1f);

            _title = UiFactory.CreateText(root, "Title", "", 28,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_title.rectTransform, 0, 296, 1000, 38);

            _status = UiFactory.CreateText(root, "Status", "", 17,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, 244, 1140, 30);

            _listRoot = UiFactory.CreatePanel(root, "List",
                new Color(0f, 0f, 0f, 0f));
            Place(_listRoot, 0, -20, 1140, 450);

            // 뒤로는 왼쪽 위 버튼 하나로 통일 (하단 중복 버튼 제거)


            Refresh();
        }

        private void ClearRows()
        {
            foreach (GameObject go in _rows)
                if (go != null) Destroy(go);
            _rows.Clear();
        }

        private void Refresh()
        {
            if (_venue!=0) { RefreshInn(); return; }
            ClearRows();
            _title.text = L.F("life_market_title", L.Name(_city));
            RefreshMarket();
            if(!_listRoot.gameObject.activeInHierarchy){_animateRows=false;return;}
            if (_animateRows)
            {
                // 열기/탭 전환 때만 행이 차례로 미끄러져 들어옵니다.
                // 행은 절대 배치라 레이아웃/스크롤에 영향이 없습니다.
                _animateRows = false;
                if (_title != null)
                {
                    _title.rectTransform.localScale = Vector3.one;
                    RealFx.PopIn(_title.rectTransform, 0f, 0.36f);
                }
                int n = Math.Min(_rows.Count, 16);
                for (int i = 0; i < n; i++)
                {
                    if (_rows[i] == null) continue;
                    RectTransform rt = _rows[i]
                        .GetComponent<RectTransform>();
                    if (rt == null) continue;
                    RealFx.SlideFrom(rt, new Vector2(-64f, -12f),
                        0.42f, i * 0.045f);
                    RealFx.PopIn(rt, i * 0.045f, 0.36f);
                }
            }
            // 결과/대사 텍스트 팝인 (스케일 리셋으로 연타 드리프트 방지)
            if (_status != null)
            {
                _status.rectTransform.localScale = Vector3.one;
                RealFx.PopIn(_status.rectTransform, 0f, 0.32f);
            }
        }

        private void ShakeStatus()
        {
            if (_status == null) return;
            _status.rectTransform.anchoredPosition =
                new Vector2(0f, 228f);
            RealFx.Shake(_status.rectTransform, 7f, 0.32f);
        }

        // 구입 동전 비행: 하단에서 해당 행으로 포물선 + 착지 폭발
        private void CoinFlightTo(Vector2 to)
        {
            RectTransform root = GetComponent<RectTransform>();
            RealFx.ArcFlight(root, MinigameFx.CoinSprite(),
                Color.white, new Vector2(-420f, -300f), to,
                38f, 150f, 0.55f, () =>
                {
                    MinigameFx.Burst(root, to,
                        new Color(1f, 0.88f, 0.4f), 18, 240f);
                    SoundManager.Ensure().PlaySfx("coin");
                }, 540f);
        }

        int stockPage;

        void TradeDirectory()
        {
            var choices=new List<(string,Action)>();
            foreach(var town in _state.Cities.Values)
                foreach(var item in OfficerLife.MarketStock(_state,town))
                {
                    string title=L.Name(town.Def)+"   ·   "+item.Name+"   ·   금 "+item.Price;
                    choices.Add((title,()=>ChoiceSheet.Show(transform,title,
                        "원정 구매는 한 달에 한 도시만 가능합니다. 다음 달에는 판매처가 바뀔 수 있습니다.",
                        new List<(string,Action)>{("시장 방문",()=>{
                            if(!OfficerLife.VisitMarket(_state,town.Id))
                            {
                                _status.text="이달의 방문지를 바꿀 수 없거나 장수가 이동 중입니다.";
                                return;
                            }
                            _city=town.Def;
                            _cs=town;
                            _buyerId=TaxCaravanSystem.RaidActor(_state).id;
                            _giftRecipientId=null;
                            stockPage=OfficerLife.MarketStock(_state,town).IndexOf(item)/5;
                            Refresh();
                        })})));
                }
            ChoiceSheet.Show(transform,"이달의 명품 장터",choices.Count==0?"현재 판매 중인 명품이 없습니다.":
                "상업이 발달한 다섯 도시를 중심으로 매달 물건이 이동합니다. 방문할 품목을 선택하세요.",choices);
        }

        void SellMenu(string id)
        {
            var choices=new List<(string,Action)>();
            foreach(var item in OfficerLife.ItemsOf(_state,id))
            {
                if(item.Id=="chuanguo_yuxi")continue;
                choices.Add((item.Name+"   ·   금 "+item.Price/2,()=>
                    ChoiceSheet.Show(transform,item.Name,"이달에는 이곳에서 금 "+item.Price+"에 판매됩니다. 다음 달부터 상인들이 다른 도시로 옮깁니다.",
                        new List<(string,Action)>{("금 "+item.Price/2+"에 판매",()=>{
                            bool sold=OfficerLife.SellItem(_state,id,_cs.Id,item.Id);
                            stockPage=0;
                            Refresh();
                            if(!sold)_status.text="소유자와 위치를 확인하세요.";
                        })})));
            }
            ChoiceSheet.Show(transform,"명품 판매",choices.Count==0?"판매할 명품이 없습니다.":"매입가는 정가의 절반입니다.",choices);
        }

        private void RefreshMarket()
        {
            var own = OwnOfficersHere();
            Officer buyer = null;
            if (_buyerId != null)
                _state.Data.OfficerById.TryGetValue(_buyerId, out buyer);
            _status.text = buyer != null
                ? L.F("life_buyer", L.Name(buyer),
                    _state.PersonalGoldOf(buyer.id),
                    string.Join(", ", OfficerLife.ItemsOf(_state,
                        buyer.id).ConvertAll(i => i.Name).ToArray())) +
                  " · " + L.F("life_private_troops",
                    OfficerLife.PrivateTroopsOf(_state, buyer.id),
                    OfficerLife.PrivateTroopCap(_state, buyer),
                    OfficerLife.MonthlyPrivateCost(_state,buyer.id).ToString("0.###"))
                : L.Get("life_no_officer");

            float y = 190f;
            if (own.Count > 1)
            {
                Button cycle = UiFactory.CreateButton(_listRoot, "Cycle",
                    L.Get("life_change_buyer"), 16, UiFactory.PanelLight,
                    () =>
                    {
                        int i = own.FindIndex(o => o.id == _buyerId);
                        _buyerId = own[(i + 1) % own.Count].id;
                        if (_giftRecipientId == _buyerId)
                            _giftRecipientId = null;
                        Refresh();
                    });
                Place(cycle.GetComponent<RectTransform>(), -260, y,
                    500, 40);
                _rows.Add(cycle.gameObject);
                Officer giftRecipient = null;
                if (_giftRecipientId != null)
                    _state.Data.OfficerById.TryGetValue(
                        _giftRecipientId, out giftRecipient);
                Button giftCycle = UiFactory.CreateButton(_listRoot,
                    "GiftCycle",
                    L.F("life_gift_recipient", giftRecipient != null
                        ? L.Name(giftRecipient)
                        : L.Get("life_gift_self")),
                    16, UiFactory.PanelLight, () =>
                    {
                        // 본인 구입 -> 다른 아군 장수 순환(명품 선물 호감작)
                        var options = new List<string> { null };
                        foreach (Officer o in own)
                            if (o.id != _buyerId) options.Add(o.id);
                        int i = options.IndexOf(_giftRecipientId);
                        _giftRecipientId =
                            options[(i + 1) % options.Count];
                        Refresh();
                    });
                Place(giftCycle.GetComponent<RectTransform>(), 260, y,
                    500, 40);
                _rows.Add(giftCycle.gameObject);
                y -= 52f;
            }
            string seller=_state.IsOfficerMode?_state.PlayerOfficerId:_state.RulerOf(_state.PlayerFactionId)?.id;
            void Header(string label,int x,Action click)
            {
                var button=UiFactory.CreateButton(_listRoot,label,label,16,UiFactory.PanelLight,click.Invoke);
                Place((RectTransform)button.transform,x,316,150,40);
                _rows.Add(button.gameObject);
            }
            Header("명품 장터",-305,TradeDirectory);
            if(seller!=null && OfficerLife.MarketLocation(_state,seller)==_cs.Id)
                Header("내 명품 판매",445,()=>SellMenu(seller));
            var stock=OfficerLife.MarketStock(_state,_cs);
            if(stock.Count==0)
            {
                var empty=UiFactory.CreateButton(_listRoot,"FindGoods","진열된 명품이 없습니다. 다른 도시의 장터 보기",17,UiFactory.PanelLight,TradeDirectory);
                Place((RectTransform)empty.transform,0,y,980,44);
                _rows.Add(empty.gameObject);
                y-=52;
            }
            int pages=Math.Max(1,(stock.Count+4)/5);
            stockPage=Math.Min(stockPage,pages-1);
            if(pages>1) Header($"다음  {stockPage+1} / {pages}",275,()=>{ stockPage=(stockPage+1)%pages; Refresh(); });
            int column=0;
            var page=stock.GetRange(stockPage*5,Math.Min(5,stock.Count-stockPage*5));
            foreach (ItemDef item in page)
            {
                ItemDef captured = item;
                float capturedY = y;
                string effect = item.Kind == "horse"
                    ? L.Get("life_item_horse")
                    : L.F("life_item_stat", L.Get("stat_" + item.Stat),
                        item.Bonus);
                string label=item.Name+"\n"+effect+"\n"+(L.IsEnglish?"Gold ":"금 ")+item.Price;
                Button row = UiFactory.CreateButton(_listRoot,
                    "Item_" + item.Id, label, 17,
                    new Color(0.20f, 0.17f, 0.12f), () =>
                    {
                        if (_buyerId == null) return;
                        Officer recipient = null;
                        bool gift = _giftRecipientId != null &&
                            _giftRecipientId != _buyerId &&
                            _state.Data.OfficerById.TryGetValue(
                                _giftRecipientId, out recipient);
                        bool bought = gift
                            ? OfficerLife.BuyGift(_state, _buyerId,
                                _giftRecipientId, captured.Id)
                            : OfficerLife.BuyItem(_state, _buyerId,
                                captured.Id);
                        string buyMsg = bought
                            ? gift
                                ? L.F("life_gifted", L.Name(recipient),
                                    captured.Name)
                                : L.F("life_bought", captured.Name)
                            : L.Get("life_cannot_buy");
                        Refresh();
                        _status.text = buyMsg;
                        if (bought)
                            // 목록은 _listRoot(0,-20) 기준이라 보정
                            CoinFlightTo(new Vector2(0f,
                                capturedY - 20f));
                        else
                        {
                            SoundManager.Ensure().PlaySfx("error");
                            ShakeStatus();
                        }
                    });
                Place(row.GetComponent<RectTransform>(), (column++-(page.Count-1)*.5f)*213, y-115, 203, 268);
                var caption=row.GetComponentInChildren<Text>();
                caption.rectTransform.anchorMin=caption.rectTransform.anchorMax=new Vector2(.5f,.5f);
                Place(caption.rectTransform,0,-93,197,77);
                caption.resizeTextForBestFit=true;
                caption.resizeTextMinSize=11;
                caption.resizeTextMaxSize=19;
                var art=RelicArt.Picture(row.transform,item.Id);
                art.rectTransform.anchoredPosition=Vector2.up*39;
                _rows.Add(row.gameObject);
            }
            if(stock.Count>0)y-=290;
            // 사병 모집: 개인돈으로 모아 전투·치안에 보탭니다.
            if (_buyerId != null && _state.OfficerCity.TryGetValue(_buyerId,out var baseCity) && baseCity==_cs.Id)
            {
                float recruitY = y;
                for (int tier = 0; tier < 3; tier++)
                {
                    int capturedTier = tier;
                    Button recruit = UiFactory.CreateButton(_listRoot,
                        "PrivateTroops_" + tier,
                        L.F("life_recruit_private",
                            OfficerLife.PrivateTroopGains[tier],
                            OfficerLife.PrivateTroopCosts[tier]),
                        16, UiFactory.PanelLight,
                        () =>
                        {
                            bool recruited = OfficerLife
                                .RecruitPrivateTroops(_state, _buyerId,
                                    capturedTier) != null;
                            string recruitMsg = recruited
                                ? L.Get("life_private_done")
                                : L.Get("life_private_cannot");
                            Refresh();
                            _status.text = recruitMsg;
                            if (recruited)
                                CoinFlightTo(new Vector2(
                                    -340f + capturedTier * 340f,
                                    recruitY - 26f));
                            else
                            {
                                SoundManager.Ensure()
                                    .PlaySfx("error");
                                ShakeStatus();
                            }
                        });
                    Place(recruit.GetComponent<RectTransform>(),
                        -340f + tier * 340f, y - 6f, 320, 42);
                    _rows.Add(recruit.gameObject);
                }
            }
        }

        private class PersonRow
        {
            public Officer Officer;
            public string Note;
            public bool Recruitable;
            public bool IsVisitor;
            public string VisitReason;
            public int VisitExpireTurn;
        }
        private string _visitDialogueShownFor;

        private List<PersonRow> PeopleHere()
        {
            return PeopleHere(_venue == 2 ? "academy" : "tavern");
        }

        private List<PersonRow> PeopleHere(string venue)
        {
            var list = new List<PersonRow>();
            // 실제로 이 도시에 배치된 아군 장수
            foreach (Officer o in OwnOfficersHere())
            {
                if (!_state.OfficerCity.TryGetValue(o.id,out string stationed) || stationed != _city.id)
                    continue;
                if (!OfficerLife.AppearsAtVenue(_state, o, venue))
                    continue;
                list.Add(new PersonRow
                {
                    Officer = o,
                    Note = L.Get("life_here_own"),
                    Recruitable = false,
                });
            }
            // 정찰/명품 구입으로 실제 방문 중인 타세력 장수
            foreach (OfficerVisit v in
                     OfficerLife.VisitorsAt(_state, _city.id))
            {
                Officer o;
                string f;
                if (!_state.Data.OfficerById.TryGetValue(v.OfficerId,
                        out o)) continue;
                if (_state.OfficerFaction.TryGetValue(v.OfficerId, out f) &&
                    f == _state.PlayerFactionId) continue;
                if (!OfficerLife.AppearsAtVenue(_state, o, venue))
                    continue;
                int stay = Math.Max(0,
                    v.ExpireTurn - _state.TurnCount);
                list.Add(new PersonRow
                {
                    Officer = o,
                    Note = L.F("life_here_visitor_stay",
                        _state.FactionName(f),
                        L.Get("life_reason_" + v.Reason), stay),
                    Recruitable = true,
                    IsVisitor = true,
                    VisitReason = v.Reason,
                    VisitExpireTurn = v.ExpireTurn,
                });
            }
            // 연고지가 이 도시인 재야 장수 (목격 확률은 턴마다 결정적)
            foreach (Officer o in _state.FreeOfficers())
            {
                if (OfficerLife.HomeCityOf(_state, o) != _city.id)
                    continue;
                int h = Math.Abs((o.id + _state.TurnCount)
                    .GetHashCode()) % 100;
                if (h >= 45) continue;
                if (!OfficerLife.AppearsAtVenue(_state, o, venue))
                    continue;
                list.Add(new PersonRow
                {
                    Officer = o,
                    Note = L.Get("life_here_free"),
                    Recruitable = true,
                });
            }
            return list;
        }

        private void GuestActions(List<PersonRow> people, string talkerId)
        {
            Officer target;
            if (!_state.Data.OfficerById.TryGetValue(_selectedId,
                    out target)) return;
            bool recruitable = people.Exists(p =>
                p.Officer.id == _selectedId && p.Recruitable);
            PersonRow selectedRow = people.Find(p =>
                p.Officer.id == _selectedId);
            bool isVisitor = selectedRow != null &&
                selectedRow.IsVisitor;
            if (isVisitor &&
                _visitDialogueShownFor != _selectedId)
            {
                _visitDialogueShownFor = _selectedId;
                int stay = Math.Max(0,
                    selectedRow.VisitExpireTurn -
                    _state.TurnCount);
                DialogueScroll.Show(
                    GetComponent<RectTransform>(),
                    new System.Collections.Generic
                        .List<DialogueLine>
                    {
                        new DialogueLine(target,
                            L.F("life_visit_line_" +
                                selectedRow.VisitReason, stay)),
                    });
            }
            float by = 94f;
            AddActionButton(L.Get("life_talk"), by, () =>
            {
                OfficerLife.AddAffinity(_state, talkerId, _selectedId, 2);
                SpeakTo(target);
                SoundManager.Ensure().PlaySfx("chime");
            });
            by -= 48f;
            int targetDrunk = OfficerLife.DrunkLevel(_state,
                _selectedId);
            if(_venue==2)AddActionButton("도서 선물",by,()=>Gifts(target));
            else AddActionButton(L.F("life_drink_drunk", targetDrunk),
                by, () =>
            {
                int level = OfficerLife.BuyDrinkFor(_state,
                    talkerId, _selectedId);
                if (level >= 0)
                {
                    _status.text = L.F("life_drank_drunk",
                        L.Name(target), level,
                        Math.Max(0, _state.EffectiveIntelligence(
                            target) - level * 12));
                    SoundManager.Ensure().PlaySfx("coin");
                    bool martialBonus =
                        OfficerLife.LastDrinkAffinityGain >=
                        OfficerLife.MartialDrinkAffinityBonus;
                    if (martialBonus)
                        _status.text += " " +
                            L.Get("life_martial_drink_done");
                    DialogueScroll.Show(
                        GetComponent<RectTransform>(),
                        new System.Collections.Generic
                            .List<DialogueLine>
                        {
                            new DialogueLine(target,
                                martialBonus
                                    ? L.Get("life_martial_drink_line")
                                    : L.F(level >= 2
                                        ? "life_drink_drunk_line"
                                        : "life_drink_line", level)),
                        });
                }
                else
                {
                    _status.text = L.Get("life_no_personal_gold");
                    SoundManager.Ensure().PlaySfx("error");
                }
                if(level>=0)Dismiss();
                Refresh();
            });
            by -= 48f;
            if (recruitable)
            {
                AddActionButton(L.F("life_recruit",
                    _state.RecruitCost(target)), by, () =>
                {
                    string msg = OfficerLife.TryTavernRecruit(_state,
                        _state.PlayerFactionId, _selectedId, _city.id,
                        talkerId, _rng);
                    _status.text = msg ?? L.Get("life_cannot_recruit");
                    Refresh();
                });
                by -= 48f;
            }
            by = AddGrudgeReconcileButton(talkerId, target, by);
            // 친밀도 혼인 제안: 딸이 있는 무장과 친밀도 100 이상이면
            // 성인 딸에게 혼인을 제안할 수 있습니다(확률 성립).
            // 대화·술 대접으로 친밀도를 쌓는 경로와 연결됩니다.
            if (talkerId != _selectedId &&
                MarriageSystem.HasAdultDaughter(_state, target))
            {
                int affinityNow = OfficerLife.Affinity(_state,
                    talkerId, _selectedId);
                int cooldown = MarriageSystem
                    .MarriageProposalCooldownLeft(_state, talkerId,
                        _selectedId);
                if (MarriageSystem.CanProposeMarriage(_state,
                        talkerId, _selectedId))
                {
                    int chance = MarriageSystem
                        .MarriageProposalChance(_state, talkerId,
                            _selectedId);
                    string daughter = MarriageSystem
                        .DaughterDisplayName(_state, target);
                    AddActionButton(L.F(
                        "affinity_marriage_propose_primary",
                        daughter, chance), by, () =>
                    {
                        _status.text = MarriageSystem
                            .TryProposeMarriage(_state, talkerId,
                                _selectedId, "primary", _rng);
                        Refresh();
                    });
                    by -= 48f;
                    AddActionButton(L.F(
                        "affinity_marriage_propose_secondary",
                        daughter, chance), by, () =>
                    {
                        _status.text = MarriageSystem
                            .TryProposeMarriage(_state, talkerId,
                                _selectedId, "secondary", _rng);
                        Refresh();
                    });
                }
                else
                {
                    AddActionButton(cooldown > 0
                        ? L.F("affinity_marriage_cooldown", cooldown)
                        : L.F("affinity_marriage_need_affinity",
                            affinityNow,
                            MarriageSystem
                                .MarriageProposalThresholdFor(
                                    _state, talkerId,
                                    _selectedId)), by,
                        () => { });
                }
            }
        }


        private float AddGrudgeReconcileButton(string talkerId,
            Officer target, float by)
        {
            int grudge = Math.Max(
                _state.PairGrudgeOf(talkerId, target.id),
                _state.PairGrudgeOf(target.id, talkerId));
            if (grudge <= 0 || talkerId == target.id) return by;
            int affinity = OfficerLife.Affinity(_state, talkerId,
                target.id);
            if (OfficerLife.CanReconcileGrudge(_state, talkerId,
                    target.id))
            {
                string before = _state.PairGrudgeLevelName(
                    target.id, talkerId);
                AddActionButton(L.Get("grudge_reconcile"), by, () =>
                {
                    if (OfficerLife.TryReconcileGrudge(_state,
                            talkerId, target.id))
                    {
                        string after = _state.PairGrudgeLevelName(
                            target.id, talkerId);
                        _status.text = L.F("grudge_reconciled",
                            L.Name(target), before, after);
                        DialogueScroll.Show(
                            GetComponent<RectTransform>(),
                            new System.Collections.Generic
                                .List<DialogueLine>
                            {
                                new DialogueLine(target,
                                    L.Get("grudge_reconcile_line")),
                            });
                        SoundManager.Ensure().PlaySfx("chime");
                    }
                    Refresh();
                });
            }
            else
            {
                AddActionButton(L.F("grudge_reconcile_hint",
                    affinity, _state.PairGrudgeLevelName(
                        target.id, talkerId)), by, () => { });
            }
            return by - 48f;
        }

        private void AddActionButton(string label, float y, Action onClick)
        {
            Button b = UiFactory.CreateButton(_listRoot, "Action_" + y,
                label, 16, UiFactory.PanelLight, () => onClick());
            Place(b.GetComponent<RectTransform>(), _venue!=0 ? 0 : 420, y, _venue!=0 ? 334 : 260, 46);
            _rows.Add(b.gameObject);
        }

        private void Close()
        {
            if (_onClose != null) _onClose(null);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private static void Place(RectTransform rt, float x, float y,
            float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
