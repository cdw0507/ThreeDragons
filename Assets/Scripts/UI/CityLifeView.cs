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
    public class CityLifeView : MonoBehaviour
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
        private string _portraitShownForId;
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
            list.Sort((a, b) =>
                GameState.TotalStats(b).CompareTo(GameState.TotalStats(a)));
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
            UiFactory.FitModal(root, 0.9f, CommandKind.Market);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.09f, 0.07f, 0.98f);

            _title = UiFactory.CreateText(root, "Title", "", 28,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_title.rectTransform, 0, 322, 1000, 38);

            Button marketTab = UiFactory.CreateIconButton(root, "MarketTab",
                MenuIcon.Market, L.Get("life_market"), 18, UiFactory.PanelLight, () =>
                {
                    _venue = 0;
                    _animateRows = true;
                    SoundManager.Ensure().PlaySfx("whoosh");
                    Refresh();
                });
            Place(marketTab.GetComponent<RectTransform>(), -320, 272, 300, 44);
            Button tavernTab = UiFactory.CreateIconButton(root, "TavernTab",
                MenuIcon.Tavern, L.Get("life_tavern"), 18, UiFactory.PanelLight, () =>
                {
                    _venue = 1;
                    _animateRows = true;
                    SoundManager.Ensure().PlaySfx("whoosh");
                    Refresh();
                });
            Place(tavernTab.GetComponent<RectTransform>(), 0, 272, 300, 44);
            Button academyTab = UiFactory.CreateIconButton(root,
                "AcademyTab", MenuIcon.Codex, L.Get("life_academy"),
                18, UiFactory.PanelLight, () =>
                {
                    _venue = 2;
                    _animateRows = true;
                    SoundManager.Ensure().PlaySfx("whoosh");
                    Refresh();
                });
            Place(academyTab.GetComponent<RectTransform>(), 320, 272, 300, 44);

            _status = UiFactory.CreateText(root, "Status", "", 17,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, 228, 1140, 30);

            _listRoot = UiFactory.CreatePanel(root, "List",
                new Color(0f, 0f, 0f, 0f));
            Place(_listRoot, 0, -20, 1140, 450);

            // 뒤로는 왼쪽 위 버튼 하나로 통일 (하단 중복 버튼 제거)
            UiFactory.CreateBackButton(root, Close);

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
            ClearRows();
            _title.text = L.F(_venue == 1 ? "life_tavern_title"
                : _venue == 2 ? "life_academy_title"
                : "life_market_title", L.Name(_city));
            // 주점 헤더에도 개인돈 표시 (시장은 구매자 줄에 표시됨)
            if (_tavern)
            {
                var ownHere = OwnOfficersHere();
                if (ownHere.Count > 0)
                    _title.text += " · " + L.F("status_personal_chip",
                        _state.PersonalGoldOf(ownHere[0].id));
            }
            if (_venue == 1) RefreshTavern();
            else if (_venue == 2) RefreshAcademy();
            else RefreshMarket();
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
                    OfficerLife.PrivateTroopUpkeep(
                        OfficerLife.PrivateTroopsOf(
                            _state, buyer.id)))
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
            foreach (ItemDef item in OfficerLife.MarketStock(_state, _cs))
            {
                ItemDef captured = item;
                float capturedY = y;
                string effect = item.Kind == "horse"
                    ? L.Get("life_item_horse")
                    : L.F("life_item_stat", L.Get("stat_" + item.Stat),
                        item.Bonus);
                string label = L.F("life_item_row",
                    L.Get("life_kind_" + item.Kind), item.Name,
                    item.Price, effect);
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
                Place(row.GetComponent<RectTransform>(), 0, y, 980, 44);
                _rows.Add(row.gameObject);
                y -= 52f;
            }
            // 사병 모집: 개인돈으로 모아 전투·치안에 보탭니다.
            if (_buyerId != null)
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
            // 주점에 방문 중인 장수만 술을 살 수 있습니다.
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

        // 주점 주모/무희 초상화 칩 (상태줄 양쪽 끝)
        private void AddTavernStaffChips(
            TavernStaffMember[] staff)
        {
            for (int i = 0; i < staff.Length; i++)
            {
                TavernStaffMember member = staff[i];
                RectTransform chip = UiFactory.CreatePanel(
                    _listRoot, "TavernStaff_" + member.Role,
                    new Color(0.16f, 0.12f, 0.10f, 0.95f));
                Place(chip, i == 0 ? -495f : 495f, 248f,
                    150f, 64f);
                chip.GetComponent<Image>().raycastTarget = false;
                RectTransform faceRt = UiFactory.CreatePanel(
                    chip, "Face", Color.white);
                Place(faceRt, -44f, 0f, 52f, 52f);
                Image face = faceRt.GetComponent<Image>();
                Sprite sprite = ArtLoader.LoadSprite(
                    "Commercial/VirtualPortraits/" +
                    member.PortraitId);
                if (sprite != null)
                {
                    face.sprite = sprite;
                    face.preserveAspect = true;
                }
                else
                {
                    face.sprite = UiFactory.CircleSprite();
                    face.color = new Color(0.55f, 0.42f, 0.36f);
                }
                face.raycastTarget = false;
                Text label = UiFactory.CreateText(chip, "Label",
                    member.RoleName + "\n" + member.Name, 15,
                    UiFactory.TextMain, TextAnchor.MiddleLeft);
                Place(label.rectTransform, 28f, 0f, 88f, 56f);
                label.raycastTarget = false;
                _rows.Add(chip.gameObject);
            }
        }

        private void RefreshTavern()
        {
            var own = OwnOfficersHere();
            string talkerId = own.Count > 0 ? own[0].id : null;
            // 도시마다 다른 주모/무희 (여자 풀 120종, 도시별 배정)
            var staff = OfficerLife.TavernStaffFor(
                _state, _city != null ? _city.id : null);
            _status.text = L.F("life_tavern_staff_line",
                staff[0].Name, staff[1].Name);
            AddTavernStaffChips(staff);
            float y = 190f;
            var people = PeopleHere();
            // 주점 도박: 개인돈을 벌 만한 할일 (슬롯/룰렛 반복 플레이)
            if (own.Count > 0)
            {
                Officer gambler = own[0];
                AddActionButton(L.Get("life_gambling"), 190f, () =>
                {
                    RectTransform parent =
                        transform.parent as RectTransform ??
                        GetComponent<RectTransform>();
                    TavernGamblingView.Show(parent, _state, _city,
                        gambler, msg => Refresh());
                });
                // 술 사고 구경꾼 모집: 모인 구경꾼 수만큼 사병
                {
                    int crowd = OfficerLife.TavernCrowdSize(
                        _state, _cs);
                    int room = OfficerLife.PrivateTroopCap(
                        _state, gambler) -
                        OfficerLife.PrivateTroopsOf(
                            _state, gambler.id);
                    int gain = Math.Max(0, Math.Min(crowd, room));
                    int crowdCooldown = OfficerLife
                        .GroupDrinkCooldownLeft(_state, gambler.id);
                    AddActionButton(crowdCooldown > 0
                        ? L.F("life_crowd_recruit_cooldown",
                            crowdCooldown)
                        : L.F("life_crowd_recruit", crowd,
                            OfficerLife.TavernCrowdDrinkCost(gain),
                            OfficerLife.PrivateTroopsOf(
                                _state, gambler.id),
                            OfficerLife.PrivateTroopCap(
                                _state, gambler)),
                        165f, () =>
                        {
                            string crowdMsg = OfficerLife
                                .RecruitTavernCrowd(_state,
                                    gambler.id, _city.id);
                            Refresh();
                            _status.text = crowdMsg != null
                                ? L.F("life_crowd_recruit_done",
                                    crowd, gain,
                                    OfficerLife.PrivateTroopsOf(
                                        _state, gambler.id),
                                    OfficerLife.PrivateTroopUpkeep(
                                        OfficerLife.PrivateTroopsOf(
                                            _state, gambler.id)))
                                : L.Get(
                                    "life_crowd_recruit_cannot");
                            if (crowdMsg == null)
                            {
                                SoundManager.Ensure()
                                    .PlaySfx("error");
                                ShakeStatus();
                            }
                        });
                }
                // 단체 술 사기: 주점에 있는 복수 장수 호감작
                var drinkTargets = new List<string>();
                foreach (PersonRow person in people)
                {
                    // 술은 주점에 방문 중인 장수에게만 삽니다.
                    if (!person.IsVisitor ||
                        person.Officer.id == gambler.id) continue;
                    drinkTargets.Add(person.Officer.id);
                    if (drinkTargets.Count >= 8) break;
                }
                int drinkCooldown = OfficerLife
                    .GroupDrinkCooldownLeft(_state, gambler.id);
                AddActionButton(drinkCooldown > 0
                    ? L.F("life_group_drink_cooldown", drinkCooldown)
                    : L.F("life_group_drink", drinkTargets.Count,
                        OfficerLife.GroupDrinkCost(drinkTargets.Count)),
                    140f, () =>
                    {
                        string drinkMsg = OfficerLife.BuyGroupDrinks(
                            _state, gambler.id, _city.id,
                            drinkTargets) != null
                            ? L.Get("life_group_drink_done")
                            : L.Get("life_group_drink_cannot");
                        Refresh();
                        _status.text = drinkMsg;
                    });
                // 연회: 같은 세력 장수 호감작 (규모별 비용/효과)
                var guests = OfficerLife.BanquetGuests(_state,
                    gambler.id, _city.id);
                int banquetCooldown = OfficerLife
                    .BanquetCooldownLeft(_state, gambler.id);
                string[] tierKeys =
                {
                    "life_banquet_small", "life_banquet_medium",
                    "life_banquet_large",
                };
                for (int tier = 0; tier < 3; tier++)
                {
                    int capturedTier = tier;
                    AddActionButton(banquetCooldown > 0
                        ? L.F("life_banquet_cooldown",
                            banquetCooldown)
                        : L.F("life_banquet", L.Get(tierKeys[tier]),
                            guests.Count,
                            OfficerLife.BanquetCost(tier,
                                guests.Count)),
                        90f - tier * 50f, () =>
                        {
                            string banquetMsg = OfficerLife
                                .HoldBanquet(_state, gambler.id,
                                    _city.id, capturedTier) != null
                                ? L.Get("life_banquet_done")
                                : L.Get("life_banquet_cannot");
                            Refresh();
                            _status.text = banquetMsg;
                        });
                }
            }
            if (people.Count == 0)
            {
                Text empty = UiFactory.CreateText(_listRoot, "Empty",
                    L.Get("life_tavern_empty"), 18, UiFactory.TextSub,
                    TextAnchor.MiddleCenter);
                Place(empty.rectTransform, 0, y, 900, 40);
                _rows.Add(empty.gameObject);
                return;
            }
            foreach (PersonRow person in people)
            {
                PersonRow captured = person;
                int affinity = talkerId != null
                    ? OfficerLife.Affinity(_state, talkerId,
                        person.Officer.id) : 0;
                int drunk = OfficerLife.DrunkLevel(_state,
                    person.Officer.id);
                string label = L.F("life_person_row",
                    L.Name(person.Officer), person.Note, affinity) +
                    (drunk > 0
                        ? " " + L.F("gambling_drunk_badge", drunk)
                        : "");
                Button row = UiFactory.CreateButton(_listRoot,
                    "Person_" + person.Officer.id, label, 17,
                    _selectedId == person.Officer.id
                        ? UiFactory.Accent
                        : new Color(0.18f, 0.15f, 0.12f),
                    () =>
                    {
                        _selectedId = captured.Officer.id;
                        Refresh();
                    });
                Place(row.GetComponent<RectTransform>(), -140, y, 700, 42);
                _rows.Add(row.gameObject);
                if (_selectedId == person.Officer.id)
                {
                    // 선택된 장수 초상화가 행 왼쪽으로 미끄러져 등장
                    // (같은 장수 재선택/갱신 때는 다시 애니메이션 안 함)
                    OfficerPortraitView portrait =
                        OfficerPortraits.Create(
                            row.GetComponent<RectTransform>(),
                            person.Officer, 38f);
                    RectTransform portraitRt =
                        portrait.GetComponent<RectTransform>();
                    Place(portraitRt, -322, 0, 38, 38);
                    foreach (Graphic g in portrait
                                 .GetComponentsInChildren<Graphic>())
                        g.raycastTarget = false;
                    if (_portraitShownForId != person.Officer.id)
                    {
                        _portraitShownForId = person.Officer.id;
                        RealFx.SlideFrom(portraitRt,
                            new Vector2(-36f, 0f), 0.42f);
                        RealFx.PopIn(portraitRt, 0f, 0.38f);
                        RealFx.ZoomPulse(
                            row.GetComponent<RectTransform>(),
                            1.05f, 0.30f);
                    }
                }
                y -= 50f;
                if (y < -180f) break;
            }

            if (_selectedId == null || talkerId == null) return;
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
            float by = -62f;
            AddActionButton(L.Get("life_talk"), by, () =>
            {
                OfficerLife.AddAffinity(_state, talkerId, _selectedId, 2);
                _status.text = L.F("life_talked", L.Name(target));
                SoundManager.Ensure().PlaySfx("chime");
                Refresh();
            });
            by -= 48f;
            int targetDrunk = OfficerLife.DrunkLevel(_state,
                _selectedId);
            if (!isVisitor)
            {
                AddActionButton(L.Get("life_drink_visitor_only"),
                    by, () =>
                    {
                        _status.text = L.Get(
                            "life_drink_visitor_only_hint");
                        Refresh();
                    });
                by -= 48f;
            }
            else
            AddActionButton(L.F("life_drink_drunk", targetDrunk),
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


        private void RefreshAcademy()
        {
            var own = OwnOfficersHere();
            // 문관 성향 구매자를 우선합니다.
            own.Sort((a, b) => OfficerLife.MartialLean(_state, a)
                .CompareTo(OfficerLife.MartialLean(_state, b)));
            if (_buyerId == null && own.Count > 0)
                _buyerId = own[0].id;
            Officer buyer = null;
            if (_buyerId != null)
                _state.Data.OfficerById.TryGetValue(_buyerId,
                    out buyer);
            _status.text = L.Get("life_academy_hint");
            float y = 190f;
            if (buyer != null)
            {
                if (own.Count > 1)
                {
                    Button cycle = UiFactory.CreateButton(_listRoot,
                        "AcademyCycle", L.Get("life_change_buyer"),
                        16, UiFactory.PanelLight, () =>
                        {
                            int i = own.FindIndex(
                                o => o.id == _buyerId);
                            _buyerId = own[(i + 1) % own.Count].id;
                            Refresh();
                        });
                    Place(cycle.GetComponent<RectTransform>(),
                        -260, y, 500, 40);
                    _rows.Add(cycle.gameObject);
                    y -= 52f;
                }
                int books = OfficerLife.BooksOf(_state, buyer.id);
                string nextTitle = OfficerLife.NextBookTitle(
                    _state, buyer.id);
                Button buy = UiFactory.CreateButton(_listRoot,
                    "BuyBook",
                    L.F("life_buy_book",
                        OfficerLife.BookCost(books), books,
                        OfficerLife.BookCap,
                        OfficerLife.BookBonusOf(_state, buyer.id),
                        nextTitle) +
                    " · " + L.Name(buyer) + " · " +
                    L.F("status_personal_chip",
                        _state.PersonalGoldOf(buyer.id)),
                    17, new Color(0.16f, 0.24f, 0.24f), () =>
                    {
                        string msg = OfficerLife.BuyBook(
                            _state, buyer.id);
                        Refresh();
                        _status.text = msg != null
                            ? L.F("life_book_bought",
                                OfficerLife.BooksOf(
                                    _state, buyer.id),
                                OfficerLife.BookBonusOf(
                                    _state, buyer.id), nextTitle)
                            : L.Get("life_book_cannot");
                        if (msg != null)
                            CoinFlightTo(new Vector2(0f, 120f));
                        else
                        {
                            SoundManager.Ensure().PlaySfx("error");
                            ShakeStatus();
                        }
                    });
                Place(buy.GetComponent<RectTransform>(), 0, y,
                    980, 46);
                _rows.Add(buy.gameObject);
                y -= 58f;
                var ownedTitles = OfficerLife.BookTitlesOf(
                    _state, buyer.id);
                Text owned = UiFactory.CreateText(_listRoot,
                    "OwnedBooks", ownedTitles.Count > 0
                        ? L.F("life_owned_books", string.Join(
                            ", ", ownedTitles.ToArray()))
                        : L.Get("life_owned_books_none"),
                    15, UiFactory.TextSub, TextAnchor.MiddleCenter);
                Place(owned.rectTransform, 0, y - 14f, 980, 52);
                _rows.Add(owned.gameObject);
                y -= 66f;
            }
            var people = PeopleHere("academy");
            string talkerId = own.Count > 0 ? own[0].id : null;
            if (people.Count == 0)
            {
                Text empty = UiFactory.CreateText(_listRoot,
                    "AcademyEmpty", L.Get("life_academy_empty"),
                    18, UiFactory.TextSub, TextAnchor.MiddleCenter);
                Place(empty.rectTransform, 0, y, 900, 40);
                _rows.Add(empty.gameObject);
                return;
            }
            foreach (PersonRow person in people)
            {
                PersonRow captured = person;
                int affinity = talkerId != null
                    ? OfficerLife.EffectiveAffinity(_state,
                        talkerId, person.Officer.id) : 0;
                var sharedBooks = talkerId != null
                    ? OfficerLife.SharedBookTitles(_state,
                        talkerId, person.Officer.id)
                    : new System.Collections.Generic
                        .List<string>();
                string rowLabel = L.F("life_person_row",
                    L.Name(person.Officer), person.Note,
                    affinity) + (sharedBooks.Count > 0
                        ? " · " + L.F("life_shared_book",
                            sharedBooks[0]) : "");
                Button row = UiFactory.CreateButton(_listRoot,
                    "AcademyPerson_" + person.Officer.id,
                    rowLabel, 17,
                    _selectedId == person.Officer.id
                        ? UiFactory.Accent
                        : new Color(0.14f, 0.20f, 0.20f),
                    () =>
                    {
                        _selectedId = captured.Officer.id;
                        Refresh();
                    });
                Place(row.GetComponent<RectTransform>(), -140, y,
                    700, 42);
                _rows.Add(row.gameObject);
                y -= 50f;
                if (y < -180f) break;
            }
            if (_selectedId == null || talkerId == null) return;
            Officer target;
            if (!_state.Data.OfficerById.TryGetValue(_selectedId,
                    out target)) return;
            float by = -62f;
            AddActionButton(L.Get("life_talk"), by, () =>
            {
                OfficerLife.AddAffinity(_state, talkerId,
                    _selectedId, 2);
                var shared = OfficerLife.SharedBookTitles(
                    _state, talkerId, _selectedId);
                _status.text = shared.Count > 0
                    ? L.F("life_shared_book_talk", shared[0])
                    : L.F("life_talked", L.Name(target));
                if (shared.Count > 0)
                    DialogueScroll.Show(
                        GetComponent<RectTransform>(),
                        new System.Collections.Generic
                            .List<DialogueLine>
                        {
                            new DialogueLine(target,
                                L.F("life_shared_book_talk",
                                    shared[0])),
                        });
                SoundManager.Ensure().PlaySfx("chime");
                Refresh();
            });
            by -= 48f;
            by = AddGrudgeReconcileButton(talkerId, target, by);
            if (people.Exists(p => p.Officer.id == _selectedId &&
                    p.Recruitable))
                AddActionButton(L.F("life_recruit",
                    _state.RecruitCost(target)), by, () =>
                {
                    string msg = OfficerLife.TryTavernRecruit(
                        _state, _state.PlayerFactionId,
                        _selectedId, _city.id, talkerId, _rng);
                    _status.text = msg ??
                        L.Get("life_cannot_recruit");
                    Refresh();
                });
        }

        // 호감도 100이면 원한 한 단계 낮추기 선택지/힌트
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
            Place(b.GetComponent<RectTransform>(), 420, y, 260, 46);
            _rows.Add(b.gameObject);
        }

        private void Close()
        {
            if (_onClose != null) _onClose(null);
            UiTransitions.PopOutAndDestroy(gameObject);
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
