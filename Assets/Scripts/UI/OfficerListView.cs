using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 장수 목록 화면: 세력 필터(전체/위/촉/오/기타), 이름 검색, 능력치 정렬,
    /// 클릭 시 오른쪽 상세 패널. 행 오브젝트는 풀링해서 재사용합니다.
    /// </summary>
    public class OfficerListView : MonoBehaviour
    {
        private GameData _data;
        private GameState _state; // 게임 중이면 나이/충성도 표시
        private RectTransform _listContent;
        private RectTransform _detailPanel;
        private Text _countText;
        private InputField _searchField;

        private string _detailOfficerId = "";
        private int _heirPage;
        private string _proposalServantKey = "";
        private string _proposalRank = "secondary";
        private int _proposalPage;
        private string _factionFilter = ""; // ""=전체, Wei/Shu/Wu, "Other"=그 외
        private string _sortKey = "might";
        private readonly List<GameObject> _rowPool = new List<GameObject>();
        private readonly List<Text> _rowLabels = new List<Text>();
        private readonly List<Button> _filterButtons = new List<Button>();
        private readonly List<Button> _sortButtons = new List<Button>();

        // 두 번째 값은 세력 코드는 그대로, 나머지는 L 키
        private static readonly string[][] FactionOptions =
        {
            new[] { "", "filter_all" }, new[] { "Wei", "Wei" },
            new[] { "Shu", "Shu" }, new[] { "Wu", "Wu" },
            new[] { "Other", "filter_other" },
        };

        private static readonly string[][] SortOptions =
        {
            new[] { "might", "stat_might" }, new[] { "intelligence", "stat_intelligence" },
            new[] { "leadership", "stat_leadership" }, new[] { "politics", "stat_politics" },
            new[] { "charm", "stat_charm" }, new[] { "name", "stat_name" },
        };

        private static string OptionLabel(string[] opt, bool faction)
        {
            if (faction && (opt[0] == "Wei" || opt[0] == "Shu" || opt[0] == "Wu"))
                return L.FactionCodeName(opt[0]);
            return L.Get(opt[1]);
        }

        public void SetGameState(GameState state)
        {
            _state = state;
        }

        public void Build(RectTransform root, GameData data)
        {
            _data = data ?? new GameData();

            // 상단 도구줄: 세력 필터
            float x = 12f;
            foreach (string[] opt in FactionOptions)
            {
                string key = opt[0];
                Button b = UiFactory.CreateButton(root, "Filter_" + (key == "" ? "All" : key),
                    OptionLabel(opt, true), 18, UiFactory.PanelLight, () =>
                    {
                        _factionFilter = key;
                        Refresh();
                    });
                UiFactory.SetRect(b.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -10f),
                    new Vector2(76f, 40f));
                _filterButtons.Add(b);
                x += 84f;
            }

            // 검색창
            _searchField = UiFactory.CreateInputField(root, "Search", L.Get("search_placeholder"));
            UiFactory.SetRect(_searchField.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x + 8f, -10f),
                new Vector2(280f, 40f));
            _searchField.onValueChanged.AddListener(_ => Refresh());

            _countText = UiFactory.CreateText(root, "Count", "", 17, UiFactory.TextSub,
                TextAnchor.MiddleRight);
            UiFactory.SetRect(_countText.rectTransform,
                new Vector2(0f, 1f), new Vector2(0.62f, 1f), new Vector2(0f, -56f),
                new Vector2(-12f, 24f), true);

            // 정렬 버튼
            x = 12f;
            Text sortLabel = UiFactory.CreateText(root, "SortLabel", L.Get("sort"), 17, UiFactory.TextSub);
            UiFactory.SetRect(sortLabel.rectTransform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -58f),
                new Vector2(52f, 24f));
            x += 56f;
            foreach (string[] opt in SortOptions)
            {
                string key = opt[0];
                Button b = UiFactory.CreateButton(root, "Sort_" + key,
                    OptionLabel(opt, false), 16,
                    UiFactory.PanelLight, () =>
                    {
                        _sortKey = key;
                        Refresh();
                    });
                UiFactory.SetRect(b.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -54f),
                    new Vector2(64f, 32f));
                _sortButtons.Add(b);
                x += 70f;
            }

            // 목록 (왼쪽 62%)
            _listContent = UiFactory.CreateScrollList(root, "OfficerList");
            RectTransform listRoot = _listContent.parent.parent.GetComponent<RectTransform>();
            listRoot.anchorMin = new Vector2(0f, 0f);
            listRoot.anchorMax = new Vector2(0.62f, 1f);
            listRoot.offsetMin = new Vector2(12f, 12f);
            listRoot.offsetMax = new Vector2(-6f, -96f);

            // 상세 패널 (오른쪽)
            _detailPanel = UiFactory.CreatePanel(root, "DetailPanel", UiFactory.Panel);
            _detailPanel.anchorMin = new Vector2(0.62f, 0f);
            _detailPanel.anchorMax = new Vector2(1f, 1f);
            _detailPanel.offsetMin = new Vector2(6f, 12f);
            _detailPanel.offsetMax = new Vector2(-12f, -96f);

            ShowDetail(null);
            Refresh();
        }

        private List<Officer> Filtered()
        {
            string query = _searchField != null ? _searchField.text.Trim() : "";
            List<Officer> result = new List<Officer>();
            if (_data == null || _data.Officers == null) return result;
            foreach (Officer o in _data.Officers)
            {
                if (o == null) continue;
                if (_factionFilter == "Wei" || _factionFilter == "Shu" || _factionFilter == "Wu")
                {
                    if (o.faction != _factionFilter) continue;
                }
                else if (_factionFilter == "Other")
                {
                    if (o.faction == "Wei" || o.faction == "Shu" || o.faction == "Wu") continue;
                }
                if (query.Length > 0 &&
                    !Contains(o.name_ko, query) && !Contains(o.name_en, query) &&
                    !Contains(o.name_hanja, query) && !Contains(o.courtesy_ko, query))
                    continue;
                result.Add(o);
            }

            result.Sort((a, b) =>
            {
                if (_sortKey == "name")
                    return string.Compare(a.name_ko, b.name_ko, System.StringComparison.Ordinal);
                int cmp = StatOf(b, _sortKey).CompareTo(StatOf(a, _sortKey));
                if (cmp != 0) return cmp;
                return string.Compare(a.name_ko, b.name_ko, System.StringComparison.Ordinal);
            });
            return result;
        }

        private static bool Contains(string s, string q)
        {
            return s != null && s.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int StatOf(Officer o, string key)
        {
            if (o == null || o.stats == null) return 0;
            switch (key)
            {
                case "leadership": return o.stats.leadership;
                case "might": return o.stats.might;
                case "intelligence": return o.stats.intelligence;
                case "politics": return o.stats.politics;
                case "charm": return o.stats.charm;
                default: return 0;
            }
        }

        private void Refresh()
        {
            HighlightButtons(_filterButtons, FactionOptions, _factionFilter);
            HighlightButtons(_sortButtons, SortOptions, _sortKey);

            List<Officer> list = Filtered();
            _countText.text = list.Count + (L.IsEnglish ? " officers" : "명");

            for (int i = 0; i < list.Count; i++)
            {
                GameObject row = GetRow(i);
                Officer o = list[i];
                row.SetActive(true);
                OfficerPortraitView portrait =
                    row.GetComponentInChildren<OfficerPortraitView>();
                if (portrait != null)
                {
                    // Base64 저장 초상화까지 읽는 로더를 써야 그림이 뜹니다.
                    Sprite sprite = ArtLoader.LoadSprite(
                        "Commercial/Portraits/" + o.id);
                    // 등급·실루엣을 먼저 맞추고 그림이 있으면 얹습니다.
                    portrait.SetOfficer(o, null);
                    if (sprite != null) portrait.SetSprite(sprite);
                }
                Text label = i < _rowLabels.Count ? _rowLabels[i] : null;
                if (label == null) continue;
                label.text = string.Format("{0}  {1}  [{2}]   {3}",
                    L.Name(o), o.name_hanja, L.FactionCodeName(o.faction),
                    L.StatLine(o));
                Button button = row.GetComponent<Button>();
                button.onClick.RemoveAllListeners();
                Officer captured = o;
                button.onClick.AddListener(() =>
                {
                    ShowDetail(captured);
                    foreach (GameObject pooled in _rowPool)
                    {
                        UiHoverFx pooledFx =
                            pooled.GetComponent<UiHoverFx>();
                        if (pooledFx != null)
                            pooledFx.SetSelected(
                                pooled == button.gameObject);
                    }
                });
                UiHoverFx fx = button.GetComponent<UiHoverFx>();
                if (fx != null)
                    fx.SetSelected(o.id == _detailOfficerId);
            }
            for (int i = list.Count; i < _rowPool.Count; i++)
                _rowPool[i].SetActive(false);

            // 스크롤 맨 위로
            ScrollRect scroll = _listContent.parent.parent.GetComponent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        private void HighlightButtons(List<Button> buttons, string[][] options, string current)
        {
            for (int i = 0; i < buttons.Count && i < options.Length; i++)
            {
                UiTheme.SetButtonColor(buttons[i],
                    options[i][0] == current
                        ? UiFactory.Accent : UiFactory.PanelLight);
            }
        }

        private GameObject GetRow(int index)
        {
            while (_rowPool.Count <= index)
            {
                Button b = UiFactory.CreateButton(_listContent, "Row", "", 17,
                    UiFactory.PanelLight, null);
                RectTransform rt = b.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(0f, 58f);
                LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 58f;
                Text label = b.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(64f, 0f);
                // 절차적 초상화 (풀링 재사용 시 SetOfficer로 내용만 교체)
                OfficerPortraitView portrait =
                    OfficerPortraitView.Create(b.transform, 48f);
                RectTransform prt = portrait.Rect;
                prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
                prt.pivot = new Vector2(0f, 0.5f);
                prt.anchoredPosition = new Vector2(6f, 0f);
                _rowPool.Add(b.gameObject);
                _rowLabels.Add(label);
            }
            return _rowPool[index];
        }

        private void ShowDetail(Officer o)
        {
            if (o == null || o.id != _detailOfficerId)
            {
                _detailOfficerId = o != null ? o.id : "";
                _heirPage = 0;
            }
            foreach (Transform child in _detailPanel)
                Destroy(child.gameObject);
            UiTransitions.ContentFade(_detailPanel);

            if (o == null)
            {
                Text hint = UiFactory.CreateText(_detailPanel, "Hint",
                    L.Get("select_officer_hint"), 18, UiFactory.TextSub,
                    TextAnchor.MiddleCenter);
                UiFactory.Stretch(hint.rectTransform);
                return;
            }

            UiTheme.AddGlow(_detailPanel, new Vector2(-150f, 170f),
                new Vector2(280f, 280f),
                new Color(0.85f, 0.65f, 0.25f, 0.20f));
            OfficerPortraitView portrait = OfficerPortraits.Create(
                _detailPanel, o, 132f);
            RectTransform prt = portrait.Rect;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.anchoredPosition = new Vector2(16f, -16f);

            if(_state!=null){
                var profile=UiFactory.CreateButton(prt,"Profile","재산 · 가족",15,UiFactory.PanelLight,
                    ()=>ResidenceView.ShowProfile((RectTransform)_detailPanel.parent,_state,o));
                var button=(RectTransform)profile.transform;
                button.anchorMin=button.anchorMax=button.pivot=new Vector2(.5f,0);
                button.anchoredPosition=Vector2.zero;
                button.sizeDelta=new Vector2(132,30);
            }
            float y = -14f;
            // 한글 이름+한자를 한 줄에 크게, 영문명은 아래 작은 줄로 분리해
            // 서로 겹치지 않게 합니다. (영어 모드에서는 반대)
            Text title = UiFactory.CreateText(_detailPanel, "Title",
                L.Name(o) + "  " + o.name_hanja, 34, UiFactory.TextMain,
                TextAnchor.UpperLeft);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(164f, y), new Vector2(-16f, 42f), true);
            y -= 44f;
            string altName = L.IsEnglish ? o.name_ko : o.name_en;
            if (!string.IsNullOrEmpty(altName))
            {
                Text alt = UiFactory.CreateText(_detailPanel, "AltName",
                    altName, 15, UiFactory.TextSub, TextAnchor.UpperLeft);
                UiFactory.SetRect(alt.rectTransform, new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(164f, y),
                    new Vector2(-16f, 20f), true);
                y -= 24f;
            }

            string courtesy = string.IsNullOrEmpty(o.courtesy_ko)
                ? "" : L.Get("courtesy") + " " +
                  (L.IsEnglish ? o.courtesy_en : o.courtesy_ko) + "   ";
            string years = (o.birth > 0 ? o.birth.ToString() : "?") + " ~ " +
                           (o.death > 0 ? o.death.ToString() : "?");
            string gameLine = "";
            if (_state != null)
            {
                int age = _state.AgeOf(o);
                gameLine = "\n" + (age >= 0
                    ? L.AgeText(age) : L.Get("age_unknown"));
                if (_state.IsPlayerOfficer(o.id))
                    gameLine += " · " + L.Get("player_officer_badge");
                string fid;
                if (_state.DeadOfficers.Contains(o.id))
                    gameLine += " · " + L.Get("dead");
                else if (_state.PrisonerOf.ContainsKey(o.id))
                    gameLine += " · " + L.Get("prisoner");
                else if (_state.OfficerFaction.TryGetValue(o.id, out fid))
                    gameLine += " · " + _state.FactionName(fid) + " · " +
                                L.Get("loyalty") + " " + _state.LoyaltyOf(o.id) +
                                " · " + L.Get("stamina") + " " +
                                EconomyUnits.StaminaOf(_state, o.id) + " · " +
                                EconomyUnits.IllnessLabel(_state, o.id) +
                                "\n" + L.F("officer_career",
                                    _state.RankNameOf(o.id),
                                    _state.MeritOf(o.id),
                                    _state.PersonalGoldOf(o.id)) +
                                " · " + L.F("officer_private_troops",
                                    OfficerLife.PrivateTroopsOf(
                                        _state, o.id)) +
                                " · " + L.F("officer_books",
                                    OfficerLife.BooksOf(_state, o.id),
                                    OfficerLife.BookBonusOf(
                                        _state, o.id)) +
                                " · " + L.F("officer_salary",
                                    EconomyUnits.SalaryOf(
                                        _state, o.id)) +
                                "\n" + L.F("officer_trust",
                                    _state.TrustOf(o.id),
                                    _state.TrustLevelName(o.id),
                                    _state.BetrayalsOf(o.id)) +
                                (_state.HasPromotionCompetition(o.id)
                                    ? "\n" + L.F(
                                        "officer_promotion_competition",
                                        _state.MeritRankNameOf(o.id),
                                        _state.PromotionCandidatesOf(
                                            o.id),
                                        _state.PromotionRankOf(o.id),
                                        _state.RankSlotsOf(fid,
                                            _state.MeritTierOf(o.id)))
                                    : "") +
                                "\n" + (OfficerLife.BookTitlesOf(
                                        _state, o.id).Count > 0
                                    ? L.F("life_owned_books",
                                        string.Join(", ",
                                            OfficerLife.BookTitlesOf(
                                                _state, o.id)
                                                .ToArray()))
                                    : L.Get(
                                        "life_owned_books_none")) +
                                "\n" + L.F("officer_items",
                                    string.Join(", ", OfficerLife
                                        .ItemsOf(_state, o.id)
                                        .ConvertAll(i => i.Name)
                                        .ToArray())) +
                                " · " + L.F("officer_growth",
                                    _state.GrowthOf(o.id, "leadership") +
                                    _state.GrowthOf(o.id, "might") +
                                    _state.GrowthOf(o.id, "intelligence") +
                                    _state.GrowthOf(o.id, "politics") +
                                    _state.GrowthOf(o.id, "charm"));
                else
                    gameLine += " · " + L.Get("unaffiliated") +
                        "\n" + L.F("officer_trust",
                            _state.TrustOf(o.id),
                            _state.TrustLevelName(o.id),
                            _state.BetrayalsOf(o.id));
                var assignment = _state.SpyTrips.Find(t => !t.Returned &&
                    t.Owner == _state.PlayerFactionId && t.OfficerId == o.id);
                if (assignment != null)
                    gameLine += "\n" + L.F("spy_eta",
                        L.Name(_state.Cities[assignment.Destination].Def),
                        L.Name(_state.Cities[assignment.Home].Def),
                        assignment.ReturnDay - _state.TurnCount * SpyDispatch.MonthDays);
                string familyHolder;
                string familyKind;
                if (_state.OfficerFamilyHeldBy.TryGetValue(o.id,
                        out familyHolder) &&
                    _state.OfficerFamilyHostageKind.TryGetValue(o.id,
                        out familyKind))
                    gameLine += "\n" + L.F("stake_family_status",
                        SpyStakeDuel.FamilyKindName(familyKind),
                        _state.FactionName(familyHolder),
                        SpyStakeDuel.FamilyBondOf(_state, o.id));
                string spouseSummary =
                    MarriageSystem.SummaryFor(_state, o.id);
                if (!string.IsNullOrEmpty(spouseSummary))
                    gameLine += "\n" + spouseSummary;
            }
            Text sub = UiFactory.CreateText(_detailPanel, "Sub",
                courtesy +
                L.Get("faction") + " " + L.FactionCodeName(o.faction) +
                "   " + years + gameLine, 17, UiFactory.TextSub,
                TextAnchor.UpperLeft);
            UiFactory.SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(164f, y), new Vector2(-16f, 200f), true);
            // 실제 줄바꿈 높이를 재서 능력치 바와 겹치지 않게 내립니다.
            float subHeight = Mathf.Max(44f, sub.preferredHeight);
            UiFactory.SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(164f, y), new Vector2(-16f, subHeight), true);
            y -= subHeight + 14f;
            y=Mathf.Min(y,MarriageSystem.CanCommand(_state,o.id)?-240f:-164f);
            UiTheme.AddDivider(_detailPanel, y + 8f);

            OfficerStats stats = o.stats ?? new OfficerStats();
            // 경험치로 오른 능력치는 고유값 뒤에 +N으로 따로 표시
            int Growth(string key) => _state != null
                ? _state.GrowthOf(o.id, key) : 0;
            UiFactory.CreateStatBar(_detailPanel, L.Get("stat_leadership"), stats.leadership, y, Growth("leadership")); y -= 34f;
            UiFactory.CreateStatBar(_detailPanel, L.Get("stat_might"), stats.might, y, Growth("might")); y -= 34f;
            UiFactory.CreateStatBar(_detailPanel, L.Get("stat_intelligence"), stats.intelligence, y, Growth("intelligence")); y -= 34f;
            UiFactory.CreateStatBar(_detailPanel, L.Get("stat_politics"), stats.politics, y, Growth("politics")); y -= 34f;
            UiFactory.CreateStatBar(_detailPanel, L.Get("stat_charm"), stats.charm, y, Growth("charm")); y -= 40f;

            OfficerSkill skill = _data != null ? _data.SkillOf(o) : null;
            string skillText = skill == null
                ? L.Get("skill") + ": " + L.Get("skill_none")
                : L.Get("skill") + ": " +
                  (L.IsEnglish ? skill.name_en : skill.name_ko) + "\n" +
                  (L.IsEnglish ? skill.description_en : skill.description_ko);
            Text skillLabel = UiFactory.CreateText(_detailPanel, "Skill",
                skillText, 17, UiFactory.TextSub, TextAnchor.UpperLeft);
            UiFactory.SetRect(skillLabel.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 120f), true);
            float skillHeight = Mathf.Max(44f, skillLabel.preferredHeight);
            UiFactory.SetRect(skillLabel.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, skillHeight), true);
            y -= skillHeight + 10f;
            y = ShowHeirTargets(o, y);
            y = ShowServantMarriageProposals(o, y);
            ShowCommands(o);
        }

        /// <summary>
        /// 플레이어 세력 장수의 배우자/하녀 목록에서 가문 자손 잇기
        /// 대상을 골라 선택합니다. 여러 명이면 페이지로 넘겨 봅니다.
        /// 성적 대화/연출 없이 선택 버튼만 제공합니다.
        /// </summary>
        private float ShowHeirTargets(Officer officer, float y)
        {
            if (_state == null || officer == null) return y;
            string factionId;
            if (!_state.OfficerFaction.TryGetValue(officer.id,
                    out factionId) ||
                factionId != _state.PlayerFactionId ||
                _state.DeadOfficers.Contains(officer.id) ||
                _state.PrisonerOf.ContainsKey(officer.id))
                return y;

            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            foreach (SpouseRecord spouse in
                     MarriageSystem.SpousesOf(_state, officer.id))
            {
                SpouseRecord capturedSpouse = spouse;
                string name = MarriageSystem.SpouseDisplayName(
                    _state, spouse);
                if (string.IsNullOrEmpty(name))
                    name = MarriageSystem.RankName(spouse.Rank);
                else
                    name += " (" +
                        MarriageSystem.RankName(spouse.Rank) + ")";
                bool canStart = MarriageSystem.CanStartHeirAttempt(
                    _state, spouse);
                labels.Add(MarriageSystem.HeirButtonLabel(_state, name,
                    spouse.LastHeirAttemptTurn, spouse.HeirDueTurn,
                    canStart));
                enabled.Add(canStart);
                actions.Add(() =>
                {
                    MarriageSystem.TryStartHeirAttempt(_state,
                        capturedSpouse, new System.Random());
                    ShowDetail(officer);
                });
            }
            foreach (HouseholdServantRecord servant in
                     MarriageSystem.ServantsOf(_state, officer.id))
            {
                HouseholdServantRecord capturedServant = servant;
                string name = MarriageSystem.ServantDisplayName(servant);
                if (string.IsNullOrEmpty(name))
                    name = L.Get("heir_attempt_household");
                name += " (" + L.Get(servant.Duty == "kitchen"
                    ? "servant_duty_kitchen" : "servant_duty_yard") + ")";
                bool canStart = MarriageSystem.CanStartHeirAttempt(
                    _state, servant);
                labels.Add(MarriageSystem.HeirButtonLabel(_state, name,
                    servant.LastHeirAttemptTurn, servant.HeirDueTurn,
                    canStart));
                enabled.Add(canStart);
                actions.Add(() =>
                {
                    MarriageSystem.TryStartHeirAttempt(_state,
                        capturedServant, new System.Random());
                    ShowDetail(officer);
                });
            }
            if (labels.Count == 0) return y;

            Text title = UiFactory.CreateText(_detailPanel,
                "HeirTitle", L.Get("heir_attempt_title"), 17,
                UiFactory.TextMain);
            UiFactory.SetRect(title.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 24f), true);
            y -= 28f;

            const int PageSize = 3;
            int pages = (labels.Count + PageSize - 1) / PageSize;
            _heirPage = Math.Max(0, Math.Min(pages - 1, _heirPage));
            int start = _heirPage * PageSize;
            int end = Math.Min(labels.Count, start + PageSize);
            for (int i = start; i < end; i++)
            {
                int index = i;
                Button button = UiFactory.CreateButton(_detailPanel,
                    "HeirTarget_" + index, labels[index], 15,
                    enabled[index] ? UiFactory.Accent
                        : UiFactory.PanelLight,
                    () => actions[index]());
                button.interactable = enabled[index];
                UiFactory.SetRect(
                    button.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, y), new Vector2(-16f, 32f), true);
                y -= 36f;
            }
            if (pages <= 1) return y;
            Button prev = UiFactory.CreateButton(_detailPanel,
                "HeirPrev", "<", 16, UiFactory.PanelLight, () =>
                {
                    _heirPage = Math.Max(0, _heirPage - 1);
                    ShowDetail(officer);
                });
            prev.interactable = _heirPage > 0;
            UiFactory.SetRect(prev.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, y), new Vector2(44f, 28f));
            Text page = UiFactory.CreateText(_detailPanel,
                "HeirPage", L.F("heir_attempt_page",
                    _heirPage + 1, pages), 15, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(page.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(64f, y), new Vector2(-64f, 28f), true);
            Button next = UiFactory.CreateButton(_detailPanel,
                "HeirNext", ">", 16, UiFactory.PanelLight, () =>
                {
                    _heirPage = Math.Min(pages - 1, _heirPage + 1);
                    ShowDetail(officer);
                });
            next.interactable = _heirPage < pages - 1;
            UiFactory.SetRect(next.GetComponent<RectTransform>(),
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-60f, y), new Vector2(44f, 28f));
            return y - 32f;
        }

        /// <summary>
        /// 내 하녀·측실을 같은 세력 장수에게 혼인 제안합니다. 대상
        /// 여성을 고른 뒤 정실/측실 등급을 전환하고 대상 장수를 골라
        /// 제안하면, 수락 시 그 장수의 배우자가 되고 두 장수 사이에
        /// 인척 관계가 생깁니다. 정실은 제안 대상에서 제외합니다.
        /// 성적 묘사 없이 선택 버튼만 제공합니다.
        /// </summary>
        private float ShowServantMarriageProposals(Officer officer,
            float y)
        {
            if (_state == null || officer == null) return y;
            string factionId;
            if (!_state.OfficerFaction.TryGetValue(officer.id,
                    out factionId) ||
                factionId != _state.PlayerFactionId ||
                _state.DeadOfficers.Contains(officer.id) ||
                _state.PrisonerOf.ContainsKey(officer.id))
                return y;
            List<HouseholdServantRecord> servants =
                MarriageSystem.ServantsOf(_state, officer.id);
            List<SpouseRecord> concubines =
                MarriageSystem.ProposableConcubinesOf(_state,
                    officer.id);
            if (servants.Count == 0 && concubines.Count == 0)
                return y;

            HouseholdServantRecord selected = null;
            foreach (HouseholdServantRecord sv in servants)
                if (ServantKey(sv) == _proposalServantKey)
                    selected = sv;
            SpouseRecord selectedConcubine = null;
            foreach (SpouseRecord sp in concubines)
                if (ConcubineKey(sp) == _proposalServantKey)
                    selectedConcubine = sp;

            Text title = UiFactory.CreateText(_detailPanel,
                "ServantMarriageTitle",
                L.Get("servant_marriage_title"), 17,
                UiFactory.TextMain);
            UiFactory.SetRect(title.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 24f), true);
            y -= 28f;

            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            if (selected == null && selectedConcubine == null)
            {
                foreach (HouseholdServantRecord sv in servants)
                {
                    HouseholdServantRecord captured = sv;
                    labels.Add(L.F("servant_marriage_pick_servant",
                        MarriageSystem.ServantDisplayName(sv),
                        sv.Charm, sv.Housekeeping));
                    enabled.Add(true);
                    actions.Add(() =>
                    {
                        _proposalServantKey = ServantKey(captured);
                        _proposalPage = 0;
                        ShowDetail(officer);
                    });
                }
                foreach (SpouseRecord sp in concubines)
                {
                    SpouseRecord captured = sp;
                    string cname = MarriageSystem
                        .SpouseDisplayName(_state, sp);
                    if (string.IsNullOrEmpty(cname))
                        cname = MarriageSystem.RankName(sp.Rank);
                    labels.Add(L.F("concubine_marriage_pick",
                        cname,
                        MarriageSystem.ConcubineCharm(_state, sp),
                        MarriageSystem.ConcubineHousekeeping(
                            _state, sp),
                        Math.Max(0, sp.Children)));
                    enabled.Add(true);
                    actions.Add(() =>
                    {
                        _proposalServantKey =
                            ConcubineKey(captured);
                        _proposalPage = 0;
                        ShowDetail(officer);
                    });
                }
            }
            else
            {
                HouseholdServantRecord capturedServant = selected;
                SpouseRecord capturedConcubine =
                    selectedConcubine;
                labels.Add(L.Get("servant_marriage_back"));
                enabled.Add(true);
                actions.Add(() =>
                {
                    _proposalServantKey = "";
                    _proposalPage = 0;
                    ShowDetail(officer);
                });
                labels.Add(L.F("servant_marriage_rank_toggle",
                    MarriageSystem.RankName(_proposalRank)));
                enabled.Add(true);
                actions.Add(() =>
                {
                    _proposalRank = _proposalRank == "primary"
                        ? "secondary" : "primary";
                    ShowDetail(officer);
                });
                List<Officer> candidates =
                    MarriageSystem.ServantMarriageCandidates(
                        _state, officer.id);
                if (candidates.Count == 0)
                {
                    labels.Add(L.Get(
                        "servant_marriage_no_candidate"));
                    enabled.Add(false);
                    actions.Add(() => { });
                }
                foreach (Officer candidate in candidates)
                {
                    Officer capturedCandidate = candidate;
                    int cooldown = capturedConcubine != null
                        ? MarriageSystem
                            .ConcubineProposalCooldownLeft(_state,
                                officer.id, candidate.id,
                                capturedConcubine)
                        : MarriageSystem
                            .ServantProposalCooldownLeft(_state,
                                officer.id, candidate.id, selected);
                    bool can = capturedConcubine != null
                        ? MarriageSystem
                            .CanProposeConcubineMarriage(_state,
                                capturedConcubine, candidate.id)
                        : MarriageSystem
                            .CanProposeServantMarriage(_state,
                                selected, candidate.id);
                    labels.Add(cooldown > 0
                        ? L.F("servant_marriage_cooldown",
                            L.Name(candidate), cooldown)
                        : L.F("servant_marriage_propose_to",
                            L.Name(candidate),
                            MarriageSystem.RankName(_proposalRank),
                            capturedConcubine != null
                                ? MarriageSystem
                                    .ConcubineProposalChance(_state,
                                        capturedConcubine,
                                        candidate.id, _proposalRank)
                                : MarriageSystem
                                    .ServantProposalChance(_state,
                                        selected, candidate.id,
                                        _proposalRank),
                            MarriageSystem.OfficerAbilityScore(
                                candidate)));
                    enabled.Add(can);
                    actions.Add(() =>
                    {
                        string rank = _proposalRank;
                        if (capturedConcubine != null)
                        {
                            MarriageSystem
                                .TryProposeConcubineMarriage(
                                    _state, capturedConcubine,
                                    capturedCandidate.id, rank,
                                    new System.Random());
                            if (capturedConcubine
                                    .HolderOfficerId != officer.id)
                                _proposalServantKey = "";
                        }
                        else
                        {
                            MarriageSystem
                                .TryProposeServantMarriage(_state,
                                    capturedServant,
                                    capturedCandidate.id, rank,
                                    new System.Random());
                            if (!_state.OfficerServants.Contains(
                                    capturedServant))
                                _proposalServantKey = "";
                        }
                        ShowDetail(officer);
                    });
                }
            }

            const int PageSize = 3;
            int pages = (labels.Count + PageSize - 1) / PageSize;
            _proposalPage = Math.Max(0,
                Math.Min(pages - 1, _proposalPage));
            int start = _proposalPage * PageSize;
            int end = Math.Min(labels.Count, start + PageSize);
            for (int i = start; i < end; i++)
            {
                int index = i;
                Button button = UiFactory.CreateButton(_detailPanel,
                    "ServantMarriage_" + index, labels[index], 15,
                    enabled[index] ? UiFactory.Accent
                        : UiFactory.PanelLight,
                    () => actions[index]());
                button.interactable = enabled[index];
                UiFactory.SetRect(
                    button.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, y), new Vector2(-16f, 32f),
                    true);
                y -= 36f;
            }
            if (pages <= 1) return y;
            Button prev = UiFactory.CreateButton(_detailPanel,
                "ServantMarriagePrev", "<", 16,
                UiFactory.PanelLight, () =>
                {
                    _proposalPage = Math.Max(0, _proposalPage - 1);
                    ShowDetail(officer);
                });
            prev.interactable = _proposalPage > 0;
            UiFactory.SetRect(prev.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, y), new Vector2(44f, 28f));
            Text page = UiFactory.CreateText(_detailPanel,
                "ServantMarriagePage", L.F("heir_attempt_page",
                    _proposalPage + 1, pages), 15, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(page.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(64f, y), new Vector2(-64f, 28f), true);
            Button next = UiFactory.CreateButton(_detailPanel,
                "ServantMarriageNext", ">", 16,
                UiFactory.PanelLight, () =>
                {
                    _proposalPage = Math.Min(pages - 1,
                        _proposalPage + 1);
                    ShowDetail(officer);
                });
            next.interactable = _proposalPage < pages - 1;
            UiFactory.SetRect(next.GetComponent<RectTransform>(),
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-60f, y), new Vector2(44f, 28f));
            return y - 32f;
        }

        private void ShowCommands(Officer o)
        {
            if(!MarriageSystem.CanCommand(_state,o.id))return;
            var root=_detailPanel.parent;
            void Command(string label,int row,Action run)
            {
                var b=UiFactory.CreateButton(_detailPanel,label,label,16,UiFactory.PanelLight,run.Invoke);
                var rt=(RectTransform)b.transform;
                rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.up;
                rt.anchoredPosition=new Vector2(16,-151-row*38);
                rt.sizeDelta=new Vector2(132,35);
            }
            void Result(string message)
            {
                ShowDetail(o);
                ChoiceSheet.Show(root,L.Name(o),string.IsNullOrEmpty(message)?"대상이나 자택 정원을 확인하세요.":message,
                    new List<(string,Action)>());
            }
            var items=new List<(string,Action)>();
            foreach(var item in OfficerLife.ItemsOf(_state,o.id))
                if(item.Id!="chuanguo_yuxi")items.Add((item.Name,()=>
                    ChoiceSheet.Show(root,item.Name,L.Name(o)+"의 명품을 군주에게 옮깁니다. 친밀도가 0이 되고 원한이 생깁니다.",
                        new List<(string,Action)>{("몰수 확정",()=>Result(MarriageSystem.Confiscate(_state,o.id,item.Id)?
                            item.Name+" 몰수 · 친밀도 0 · 원한":""))})));
            if(items.Count>0)Command("명품 몰수",0,()=>ChoiceSheet.Show(root,L.Name(o),"몰수할 명품을 선택하세요.",items));
            var relatives=new List<(string,Action)>();
            void Add(SpouseRecord sp,bool daughter)
            {
                string name=daughter?"성인 딸 · "+MarriageSystem.DaughterDisplayName(_state,o):
                    MarriageSystem.RankName(sp.Rank)+" · "+MarriageSystem.SpouseDisplayName(_state,sp);
                relatives.Add((name,()=>{
                    var roles=new List<(string,Action)>();
                    foreach(string rank in new[]{"primary","secondary","servant"})
                    {
                        string label=rank=="servant"?"하인":MarriageSystem.RankName(rank);
                        roles.Add((label,()=>ChoiceSheet.Show(root,name+" → "+label,
                            "친밀도 0 · 원한 · 충성도 하락 · 이반 위험 "+MarriageSystem.ForceDivorceDefectChance(_state,sp)+"%"+
                            (rank=="primary"?"\n기존 정실은 측실이 됩니다.":""),
                            new List<(string,Action)>{("확정",()=>Result(MarriageSystem.CommandFamily(_state,sp,rank,daughter,null)))})));
                    }
                    ChoiceSheet.Show(root,name,L.Name(o)+"의 친밀도가 0이 되고 원한이 생깁니다. 충성도와 세력 평판도 내려갑니다.",roles);
                }));
            }
            foreach(var sp in MarriageSystem.SpousesOf(_state,o.id))
                if(MarriageSystem.CanForceDivorce(_state,sp))Add(sp,false);
            var child=MarriageSystem.CommandDaughter(_state,o.id);
            if(child!=null)Add(child,true);
            if(relatives.Count>0)Command("혼인 관계",items.Count>0?1:0,()=>ChoiceSheet.Show(root,L.Name(o)+" · 혼인 관계","대상을 선택하세요.",relatives));
        }

        private static string ServantKey(
            HouseholdServantRecord servant)
        {
            return servant == null ? "" :
                (servant.HolderOfficerId ?? "") + "|" +
                (servant.NameKo ?? "") + "|" + servant.SinceTurn;
        }

        private static string ConcubineKey(SpouseRecord spouse)
        {
            return spouse == null ? "" :
                "concubine|" + (spouse.HolderOfficerId ?? "") +
                "|" + (spouse.SpouseOfficerId ?? "") + "|" +
                (spouse.SpouseNameKo ?? "") + "|" +
                spouse.SinceTurn;
        }
    }
}
