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
        private bool _tavern;
        private string _buyerId;
        private string _giftRecipientId; // null이면 본인 구입
        private string _selectedId;
        private readonly System.Random _rng = new System.Random();

        private Text _title;
        private Text _status;
        private RectTransform _listRoot;
        private readonly List<GameObject> _rows = new List<GameObject>();

        public static CityLifeView Show(RectTransform parent,
            GameState state, City city, bool tavern,
            Action<string> onClose)
        {
            GameObject go = new GameObject("CityLife",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            CityLifeView view = go.AddComponent<CityLifeView>();
            view.Build(state, city, tavern, onClose);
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

        private void Build(GameState state, City city, bool tavern,
            Action<string> onClose)
        {
            _state = state;
            _city = city;
            _tavern = tavern;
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
                { _tavern = false; Refresh(); });
            Place(marketTab.GetComponent<RectTransform>(), -160, 272, 300, 44);
            Button tavernTab = UiFactory.CreateIconButton(root, "TavernTab",
                MenuIcon.Tavern, L.Get("life_tavern"), 18, UiFactory.PanelLight, () =>
                { _tavern = true; Refresh(); });
            Place(tavernTab.GetComponent<RectTransform>(), 160, 272, 300, 44);

            _status = UiFactory.CreateText(root, "Status", "", 17,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, 228, 1140, 30);

            _listRoot = UiFactory.CreatePanel(root, "List",
                new Color(0f, 0f, 0f, 0f));
            Place(_listRoot, 0, -20, 1140, 450);

            Button close = UiFactory.CreateIconButton(root, "Close",
                MenuIcon.Back, L.Get("back"), 18, UiFactory.Accent, Close);
            Place(close.GetComponent<RectTransform>(), 0, -312, 300, 46);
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
            _title.text = L.F(_tavern ? "life_tavern_title"
                : "life_market_title", L.Name(_city));
            if (_tavern) RefreshTavern();
            else RefreshMarket();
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
                    Math.Max(1, OfficerLife.PrivateTroopsOf(
                        _state, buyer.id) / 200))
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
                    });
                Place(row.GetComponent<RectTransform>(), 0, y, 980, 44);
                _rows.Add(row.gameObject);
                y -= 52f;
            }
            // 사병 모집: 개인돈으로 모아 전투·치안에 보탭니다.
            if (_buyerId != null)
            {
                for (int tier = 0; tier < 3; tier++)
                {
                    int capturedTier = tier;
                    Button recruit = UiFactory.CreateButton(_listRoot,
                        "PrivateTroops_" + tier,
                        L.F("life_recruit_private",
                            OfficerLife.PrivateTroopGains[tier],
                            OfficerLife.PrivateTroopCosts[tier]),
                        16, UiFactory.PanelLight, () =>
                        {
                            string recruitMsg = OfficerLife
                                .RecruitPrivateTroops(_state, _buyerId,
                                    capturedTier) != null
                                ? L.Get("life_private_done")
                                : L.Get("life_private_cannot");
                            Refresh();
                            _status.text = recruitMsg;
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
        }

        private List<PersonRow> PeopleHere()
        {
            var list = new List<PersonRow>();
            // 실제로 이 도시에 배치된 아군 장수
            foreach (Officer o in OwnOfficersHere())
                list.Add(new PersonRow
                {
                    Officer = o,
                    Note = L.Get("life_here_own"),
                    Recruitable = false,
                });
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
                list.Add(new PersonRow
                {
                    Officer = o,
                    Note = L.F("life_here_visitor",
                        _state.FactionName(f),
                        L.Get("life_reason_" + v.Reason)),
                    Recruitable = true,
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
                list.Add(new PersonRow
                {
                    Officer = o,
                    Note = L.Get("life_here_free"),
                    Recruitable = true,
                });
            }
            return list;
        }

        private void RefreshTavern()
        {
            var own = OwnOfficersHere();
            string talkerId = own.Count > 0 ? own[0].id : null;
            _status.text = L.Get("life_tavern_hint");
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
                // 단체 술 사기: 주점에 있는 복수 장수 호감작
                var drinkTargets = new List<string>();
                foreach (PersonRow person in people)
                {
                    if (person.Officer.id == gambler.id) continue;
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
                string label = L.F("life_person_row",
                    L.Name(person.Officer), person.Note, affinity);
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
                y -= 50f;
                if (y < -180f) break;
            }

            if (_selectedId == null || talkerId == null) return;
            Officer target;
            if (!_state.Data.OfficerById.TryGetValue(_selectedId,
                    out target)) return;
            bool recruitable = people.Exists(p =>
                p.Officer.id == _selectedId && p.Recruitable);
            float by = -62f;
            AddActionButton(L.Get("life_talk"), by, () =>
            {
                OfficerLife.AddAffinity(_state, talkerId, _selectedId, 2);
                _status.text = L.F("life_talked", L.Name(target));
                Refresh();
            });
            by -= 48f;
            AddActionButton(L.Get("life_drink"), by, () =>
            {
                if (_state.SpendPersonalGold(talkerId, 10))
                {
                    OfficerLife.AddAffinity(_state, talkerId,
                        _selectedId, 6);
                    _status.text = L.F("life_drank", L.Name(target));
                }
                else _status.text = L.Get("life_no_personal_gold");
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
                                .AffinityMarriageThreshold), by,
                        () => { });
                }
            }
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
