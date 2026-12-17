using System;
using System.Collections;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 메인 화면: 시나리오/세력 선택 → 장수 목록·지도 탭.
    /// 게임 시작 후에는 상단에 연/월·내 세력 자원과 턴 종료 버튼이 표시됩니다.
    /// </summary>
    public class MainScreen : MonoBehaviour
    {
        private GameData _data;
        private RectTransform _officerRoot;
        private RectTransform _mapRoot;
        private RectTransform _selectRoot;
        private Button _officerTab;
        private Button _mapTab;
        private Text _statusText;
        private int[] _statusNums;
        private Button _personalChip;
        private Text _personalText;
        private int[] _personalNums;
        private string _fundsTooltip = "";
        private MapView _mapView;
        private OfficerListView _officerView;
        private bool _eventPanelOpen;
        private GameState _state;
        private RectTransform _bg;
        private RectTransform _panelRoot;
        private bool _resultShown;
        private GameObject _canvasRoot;
        // 신무장 등록 메뉴 입력 상태(패널을 다시 그려도 유지)
        private string _customName = "";
        private string _customGender = "male";
        private string _customBirth = "";
        private string _customFactionId = "";
        private readonly int[] _customStats =
            { 70, 60, 60, 60, 60 };
        private string _customPortraitId = "male_01";
        private int _customSlotSpinsLeft = 3;
        private bool _customSlotSpinning;
        private readonly Text[] _customReelTexts = new Text[5];
        private RectTransform _overlayRoot; // 설정/도움말 패널 (ESC 처리용)
        // 시작 방식 선택(군주/장수/신무장)용 미리 만든 게임 상태.
        // 장수 목록이 실제 배정과 같도록 이 상태를 그대로 시작합니다.
        private GameState _pendingState;
        private Scenario _pendingScenario;
        private string _pendingFactionId = "";
        private bool _customForStart; // 신무장 폼을 시작 화면에서 연 경우
        private bool _recruitBannerTab;
        private int _lastPlayerRankTier = -1;
        private CounselAdvice _titleAdvice; // 칭왕/칭제 자문 배지용
        // 외교 조건(세력별): 자금·쌀·명품·혼인과 제안 종류
        private readonly Dictionary<string,
            GameState.DiplomacyOfferTerms> _offerTerms =
            new Dictionary<string, GameState.DiplomacyOfferTerms>();
        private readonly Dictionary<string, DiplomacyKind> _offerKind =
            new Dictionary<string, DiplomacyKind>(); // 승진 대사 감지 // 등용 패널 탭: false=재야 등용, true=거병
        // 상단 메뉴 역할 태그: ""=공통, "nation"=국가 열람 가능자,
        // "ruler"=군주만. 역할에 맞지 않는 메뉴는 숨깁니다.
        private readonly List<Button> _menuButtons = new List<Button>();
        private readonly List<string> _menuRoles = new List<string>();

        private static string T(string ko, string en)
        {
            return L.IsEnglish ? en : ko;
        }

        public void Build(GameData data)
        {
            var steps=BuildStages(data,null);
            while(steps.MoveNext()){}
        }

        public IEnumerator BuildStages(GameData data,Action<int,string> report)
        {
            report?.Invoke(55,L.IsEnglish?"Preparing menus":"메뉴 준비 중");
            yield return null;
            if (data == null)
            {
                ShowMessage(L.F("data_load_failed", "no data"));
                yield break;
            }
            _data = data;
            GameSettings.Load();
            GameSettings.ApplyDisplay();
            SoundManager.Ensure();
            Canvas canvas = UiFactory.CreateCanvas();
            _canvasRoot = canvas.gameObject;
            RectTransform bg = UiFactory.CreateFullPanel(canvas.transform, "Background",
                UiFactory.Bg);
            _bg = bg;

            // 상단 헤더 배너 (수묵 패널 + 금테)
            RectTransform header = UiFactory.CreatePanel(bg, "HeaderBanner",
                UiFactory.Panel);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = Vector2.zero;
            header.sizeDelta = new Vector2(0f, 52f);
            header.GetComponent<Image>().raycastTarget = false;

            var row = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(8,8,4,4);
            row.spacing = 4;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandHeight = true;
            row.childForceExpandWidth = false;
            void AddTool(Button button,float weight=1)
            {
                button.transform.SetParent(header,false);
                var size=button.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth=0;
                size.flexibleWidth=weight;
                var text=button.GetComponentInChildren<Text>();
                text.resizeTextForBestFit=true;
                text.resizeTextMinSize=10;
                text.resizeTextMaxSize=text.fontSize;
                text.horizontalOverflow=HorizontalWrapMode.Wrap;
            }

            _officerTab = UiFactory.CreateIconButton(bg, "TabOfficers",
                MenuIcon.Officers, L.Get("tab_officers"), 18,
                UiFactory.PanelLight, () => ShowTab(true), 26f);
            AddTool(_officerTab);

            _mapTab = UiFactory.CreateIconButton(bg, "TabMap",
                MenuIcon.Map, L.Get("tab_map"), 18,
                UiFactory.PanelLight, () => ShowTab(false), 26f);
            AddTool(_mapTab);

            var footer=UiFactory.CreatePanel(bg,"Summary",UiFactory.Panel);
            footer.anchorMin=Vector2.zero;
            footer.anchorMax=Vector2.right;
            footer.pivot=new Vector2(.5f,0);
            footer.anchoredPosition=Vector2.zero;
            footer.sizeDelta=new Vector2(0,26);
            _statusText = UiFactory.CreateText(footer, "Status",
                L.Get("officer") + " " + data.Officers.Count +
                " · " + L.Get("city") + " " + data.Cities.Count,
                16, UiFactory.TextSub, TextAnchor.MiddleCenter);
            UiFactory.Stretch(_statusText.rectTransform);
            _statusText.resizeTextForBestFit=true;
            _statusText.resizeTextMinSize=11;
            _statusText.resizeTextMaxSize=16;

            _personalChip = UiFactory.CreateIconButton(bg, "PersonalGoldChip",
                MenuIcon.Commerce, L.F("status_personal_chip", "-"), 15,
                UiFactory.PanelLight,
                () => UiPolish.Toast(_bg, _fundsTooltip), 26f);
            _personalText = _personalChip.GetComponentInChildren<Text>();
            _fundsTooltip = L.F("status_funds_tooltip", "-");
            UiPolish.SetTooltip(_personalChip, _fundsTooltip);
            _personalChip.gameObject.SetActive(false);

            Button endTurn = UiFactory.CreateIconButton(bg, "EndTurn",
                MenuIcon.EndTurn, L.Get("end_turn"), 19,
                UiFactory.Accent, EndTurn, 26f);
            // 국가 단위 메뉴(전쟁·외교·내정·등용)는 [국가] 하나로
            // 묶고, 역할에 맞지 않는 메뉴는 RefreshMenuVisibility가
            // 숨깁니다(군주 아닌 장수에게는 국가/신무장 숨김).
            string[] menuLabels =
            {
                L.Get("menu_save"), L.Get("menu_load"),
                T("국가", "Nation"),
                L.Get("menu_new_officer"),
                L.Get("menu_log"), L.Get("menu_settings"),
                L.Get("menu_help"), L.Get("menu_title"),
            };
            Action[] menuActions =
            {
                () => ShowSaveLoad(true),
                () => ShowSaveLoad(false),
                () => ShowNationMenu(),
                ShowCustomOfficer,
                ShowLog,
                ShowSettings,
                ShowHelp,
                () => ShowTitle(_bg),
            };
            MenuIcon[] menuIcons =
            {
                MenuIcon.Save, MenuIcon.Load, MenuIcon.Nation,
                MenuIcon.NewOfficer, MenuIcon.Log, MenuIcon.Settings,
                MenuIcon.Help, MenuIcon.Title,
            };
            string[] menuRoles =
            {
                "", "", "nation", "ruler", "", "", "", "",
            };
            for (int i = 0; i < menuLabels.Length; i++)
            {
                Action captured = menuActions[i];
                // 그림이 메인, 글자는 보조: 큰 아이콘 + 작은 라벨
                Button menu = UiFactory.CreateIconButton(bg,
                    "Menu_" + menuLabels[i], menuIcons[i],
                    menuLabels[i], 15, UiFactory.PanelLight,
                    () => captured(), 26f);
                AddTool(menu);
                _menuButtons.Add(menu);
                _menuRoles.Add(menuRoles[i]);
            }
            AddTool(_personalChip,1.5f);
            AddTool(endTurn,1.25f);
            RefreshMenuVisibility();

            report?.Invoke(65,L.IsEnglish?"Preparing officers":"장수 목록 준비 중");
            yield return null;
            _officerRoot = CreateContentRoot(bg, "OfficerScreen");
            _officerView = _officerRoot.gameObject.AddComponent<OfficerListView>();
            _officerView.Build(_officerRoot, data);

            battleHeaderShield=UiFactory.CreatePanel(bg,"BattleHeaderShield",new Color(0,0,0,.34f));
            battleHeaderShield.anchorMin=header.anchorMin;
            battleHeaderShield.anchorMax=header.anchorMax;
            battleHeaderShield.pivot=header.pivot;
            battleHeaderShield.sizeDelta=header.sizeDelta;
            battleHeaderShield.anchoredPosition=Vector2.zero;
            battleHeaderShield.gameObject.SetActive(false);
            report?.Invoke(75,L.IsEnglish?"Building map":"지도 만드는 중");
            yield return null;
            _mapRoot = CreateContentRoot(bg, "MapScreen");
            MapView mapView = _mapRoot.gameObject.AddComponent<MapView>();
            _mapView = mapView.Build(_mapRoot, data);
            _mapView.OnBattleReport = (report,resume) =>
                BattleResultView.Show(_bg, report, resume);
            _mapView.OnWarMenuRequested = cityId => ShowWarMenu(cityId);

            report?.Invoke(95,L.IsEnglish?"Preparing title":"타이틀 준비 중");
            yield return null;
            ShowTab(false);
            ShowTitleNow(bg);
        }

        private static RectTransform CreateContentRoot(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0,26);
            rt.offsetMax = new Vector2(0,-52);
            return rt;
        }

        private void ShowTab(bool officers)
        {
            _officerRoot.gameObject.SetActive(officers);
            _mapRoot.gameObject.SetActive(!officers);
            // 탭 전환 크로스페이드+슬라이드
            UiTransitions.TabIn(officers ? _officerRoot : _mapRoot);
            UiTheme.SetButtonColor(_officerTab,
                officers ? UiFactory.Accent : UiFactory.PanelLight);
            UiTheme.SetButtonColor(_mapTab,
                officers ? UiFactory.PanelLight : UiFactory.Accent);
            // 선택 탭 밑줄이 미끄러져 이동
        }

        // ---------- 시나리오 / 세력 선택 ----------

        /// <summary>타이틀 화면. 새 게임/불러오기/장수 도감/지도 보기 메뉴.</summary>
        private void ShowTitle(RectTransform bg)
        {
            UiTransitions.Wipe(_bg, () => ShowTitleNow(bg));
        }

        private void ShowTitleNow(RectTransform bg)
        {
            if (_personalChip != null)
                _personalChip.gameObject.SetActive(false);
            if (_selectRoot != null) Destroy(_selectRoot.gameObject);
            ClosePanel();
            SoundManager.Ensure().PlayBgm("title");
            _titleRoot = _selectRoot = UiFactory.CreateFullPanel(bg, "TitleScreen",
                new Color(0.06f, 0.07f, 0.10f, 0.98f));

            // 타이틀 배경 그림 (있으면 표시, 없으면 기존 단색 배경)
            Sprite titleSprite = ArtLoader.LoadSprite("Commercial/Title/title");
            if (titleSprite != null)
            {
                RectTransform titleBg = UiFactory.CreatePanel(_selectRoot,
                    "TitleBackground", Color.white);
                UiFactory.Stretch(titleBg);
                Image titleImage = titleBg.GetComponent<Image>();
                titleImage.sprite = titleSprite;
                titleImage.preserveAspect = true;
                titleImage.raycastTarget = false;
                // 메뉴 글자가 읽히도록 어두운 막을 한 겹 깝니다.
                RectTransform dim = UiFactory.CreatePanel(_selectRoot,
                    "TitleDim", new Color(0f, 0f, 0f, 0.45f));
                UiFactory.Stretch(dim);
                dim.GetComponent<Image>().raycastTarget = false;
            }

            UiTheme.AddGlow(_selectRoot, new Vector2(0f, 245f),
                new Vector2(900f, 360f),
                new Color(0.85f, 0.65f, 0.25f, 0.28f));
            Text title = UiFactory.CreateText(_selectRoot, "GameTitle",
                "ThreeDragons", 72, UiFactory.Accent, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(1000f, 90f);

            Text subtitle = UiFactory.CreateText(_selectRoot, "Subtitle",
                L.F("subtitle",
                    (_data.Officers != null ? _data.Officers.Count : 0)
                        .ToString("N0"),
                    _data.Cities != null ? _data.Cities.Count : 0), 24,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            subtitle.rectTransform.anchorMin = subtitle.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            subtitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, -108f);
            subtitle.rectTransform.sizeDelta = new Vector2(1000f, 36f);

            string[] labels =
            {
                L.Get("new_game"), L.Get("menu_load"), L.Get("officer_codex"),
                L.Get("view_map"), L.Get("menu_settings"), L.Get("menu_help"),
            };
            Action[] actions =
            {
                () => ShowScenarioSelect(_bg),
                () => ShowLoadSelect(_bg),
                () => { Destroy(_selectRoot.gameObject); _selectRoot = null;
                        ShowTab(true); },
                () => { Destroy(_selectRoot.gameObject); _selectRoot = null;
                        ShowTab(false); },
                ShowSettings,
                ShowHelp,
            };
            MenuIcon[] titleIcons =
            {
                MenuIcon.NewGame, MenuIcon.Load, MenuIcon.Codex,
                MenuIcon.Map, MenuIcon.Settings, MenuIcon.Help,
            };
            UiTheme.AddDivider(_selectRoot, -150f, 330f, -330f);
            var menu=UiFactory.CreatePanel(_selectRoot,"TitleActions",Color.clear);
            menu.GetComponent<Image>().raycastTarget=false;
            menu.anchorMin=new Vector2(.5f,0);
            menu.anchorMax=new Vector2(.5f,1);
            menu.offsetMin=new Vector2(-210,26);
            menu.offsetMax=new Vector2(210,-170);
            var layout=menu.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment=TextAnchor.UpperCenter;
            layout.spacing=10;
            layout.childControlWidth=layout.childControlHeight=true;
            layout.childForceExpandHeight=false;
            for (int i = 0; i < labels.Length; i++)
            {
                Action captured = actions[i];
                Button b = UiFactory.CreateIconButton(menu,
                    "TitleMenu_" + labels[i], titleIcons[i],
                    labels[i], 25, i == 0 ? UiFactory.Accent : UiFactory.PanelLight,
                    () => captured(), 48f);
                b.gameObject.AddComponent<LayoutElement>().preferredHeight=60;
            }
            // 타이틀 메뉴 캐스케이드 진입
            UiPolish.Cascade(menu, 0.06f);
        }

                private void ShowLoadSelect(RectTransform bg)
        {
            UiTransitions.Wipe(_bg, () => ShowLoadSelectNow(bg));
        }

        private void ShowLoadSelectNow(RectTransform bg)
        {
            if (_selectRoot != null) Destroy(_selectRoot.gameObject);
            _selectRoot = UiFactory.CreateFullPanel(bg, "LoadSelect",
                new Color(0.07f, 0.07f, 0.09f, 0.97f));
            Text title = UiFactory.CreateText(_selectRoot, "LoadTitle",
                L.Get("load_title"), 34, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -80f);
            title.rectTransform.sizeDelta = new Vector2(900f, 50f);

            float y = -180f;
            for (int slot = 0; slot < SaveGame.SlotCount; slot++)
            {
                int capturedSlot = slot;
                Button b = UiFactory.CreateButton(_selectRoot, "LoadSlot_" + slot,
                    SaveGame.SlotLabel(slot), 20, UiFactory.PanelLight,
                    () => LoadSlot(capturedSlot));
                RectTransform rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(760f, 56f);
                y -= 70f;
            }
            AddBackButton(() => ShowTitle(_bg));
        }

        private void AddBackButton(Action onClick)
        {
            Button back = UiFactory.CreateButton(_selectRoot, "Back", L.Get("back"),
                18, UiFactory.PanelLight, () => onClick());
            UiFactory.SetRect(back.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f),
                new Vector2(110f, 44f));
        }

                private void ShowScenarioSelect(RectTransform bg)
        {
            UiTransitions.Wipe(_bg, () => ShowScenarioSelectNow(bg));
        }

        private void ShowScenarioSelectNow(RectTransform bg)
        {
            if (_selectRoot != null) Destroy(_selectRoot.gameObject);
            _selectRoot = UiFactory.CreateFullPanel(bg, "ScenarioSelect",
                new Color(0.07f, 0.07f, 0.09f, 0.97f));
            AddBackButton(() => ShowTitle(_bg));

            Text title = UiFactory.CreateText(_selectRoot, "SelectTitle",
                L.Get("select_scenario"), 34, UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(700f, 50f));
            title.rectTransform.pivot = new Vector2(0.5f, 1f);

            float y = -170f;
            foreach (Scenario scenario in _data.Scenarios)
            {
                Scenario captured = scenario;
                Button b = UiFactory.CreateButton(_selectRoot, "Scenario_" + scenario.id,
                    L.YearText(scenario.year) + " " + L.Name(scenario) + "\n" +
                    L.Description(scenario),
                    20, UiFactory.PanelLight, () => ShowFactionSelect(captured));
                RectTransform rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(760f, 92f);
                y -= 112f;
            }

        }

        private void LoadSlot(int slot)
        {
            UiPolish.LoadingOverlay(_bg,
                L.Get("loading_load"), () => LoadSlotNow(slot));
        }

        private void LoadSlotNow(int slot)
        {
            GameState loaded = SaveGame.Load(_data, slot);
            if (loaded == null) return;
            _state = loaded;
            _resultShown = false;
            SoundManager.Ensure().PlayBgm("map");
            if (_selectRoot != null) Destroy(_selectRoot.gameObject);
            _selectRoot = null;
            ClosePanel();
            if (_mapView != null) _mapView.SetGameState(_state, RefreshStatus);
            if (_officerView != null) _officerView.SetGameState(_state);
            ShowTab(false);
            RefreshStatus();
        }

        private void ShowFactionSelect(Scenario scenario)
        {
            UiTransitions.Wipe(_bg, () => ShowFactionSelectNow(scenario),
                0.45f);
        }

        private void ShowFactionSelectNow(Scenario scenario)
        {
            foreach (Transform child in _selectRoot)
                Destroy(child.gameObject);
            AddBackButton(() => ShowScenarioSelect(_bg));

            Text title = UiFactory.CreateText(_selectRoot, "SelectTitle",
                L.YearText(scenario.year) + " " + L.Name(scenario) + " — " +
                L.Get("select_faction"),
                30, UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(900f, 46f));
            title.rectTransform.pivot = new Vector2(0.5f, 1f);

            RectTransform content = UiFactory.CreateScrollList(_selectRoot, "FactionList");
            RectTransform listRoot = content.parent.parent.GetComponent<RectTransform>();
            listRoot.anchorMin = new Vector2(0.5f, 0f);
            listRoot.anchorMax = new Vector2(0.5f, 1f);
            listRoot.pivot = new Vector2(0.5f, 0.5f);
            listRoot.offsetMin = new Vector2(-320f, 30f);
            listRoot.offsetMax = new Vector2(320f, -120f);

            foreach (ScenarioFaction def in scenario.factions)
            {
                if (!def.playable) continue;
                int cityCount = 0;
                if (scenario.city_owners != null)
                    foreach (ScenarioCityOwner o in scenario.city_owners)
                        if (o.faction_id == def.id) cityCount++;
                Officer ruler;
                string rulerName = !string.IsNullOrEmpty(def.ruler_officer_id) &&
                    _data.OfficerById.TryGetValue(def.ruler_officer_id, out ruler)
                    ? L.Name(ruler) : L.Get("ruler_unknown");
                Color color;
                if (!ColorUtility.TryParseHtmlString(def.color, out color))
                    color = UiFactory.PanelLight;
                color = Color.Lerp(color, UiFactory.Panel, 0.45f);

                ScenarioFaction captured = def;
                Button b = UiFactory.CreateButton(content, "Faction_" + def.id,
                    L.Name(def) + " (" + rulerName + ") · " + L.Get("city") +
                    " " + cityCount,
                    20, color,
                    () => ShowStartModeSelect(scenario, captured.id));
                b.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 52f);
                LayoutElement layout = b.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 52f;
            }
        }

        /// <summary>
        /// 세력 선택 후 시작 방식 선택: (a) 군주로 시작 (b) 소속
        /// 장수를 골라 장수제 시작 (c) 신무장을 만들어 그 장수로 시작.
        /// 장수 목록은 미리 만든 게임 상태의 실제 배정 그대로입니다.
        /// </summary>
        private void ShowStartModeSelect(Scenario scenario, string factionId)
        {
            UiTransitions.Wipe(_bg,
                () => ShowStartModeSelectNow(scenario, factionId), 0.45f);
        }

        private void ShowStartModeSelectNow(Scenario scenario, string factionId)
        {
            _pendingScenario = scenario;
            _pendingFactionId = factionId;
            _customForStart = false;
            _pendingState = GameState.Create(_data, scenario, factionId);
            foreach (Transform child in _selectRoot)
                Destroy(child.gameObject);
            AddBackButton(() => ShowFactionSelect(scenario));

            Text title = UiFactory.CreateText(_selectRoot, "SelectTitle",
                L.YearText(scenario.year) + " " + L.Name(scenario) +
                " — " + _pendingState.FactionName(factionId) + " — " +
                L.Get("select_start_mode"),
                28, UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -44f),
                new Vector2(1000f, 44f));
            title.rectTransform.pivot = new Vector2(0.5f, 1f);

            Text desc = UiFactory.CreateText(_selectRoot, "StartModeDesc",
                L.Get("start_mode_desc"), 17, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(desc.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -90f),
                new Vector2(1000f, 30f));
            desc.rectTransform.pivot = new Vector2(0.5f, 1f);

            Officer ruler = _pendingState.RulerOf(factionId);
            Button rulerButton = UiFactory.CreateButton(_selectRoot,
                "StartAsRuler",
                L.F("start_as_ruler",
                    ruler != null ? L.Name(ruler)
                        : L.Get("ruler_unknown")),
                21, UiFactory.Accent, () => BeginGame(_pendingState));
            RectTransform rulerRt =
                rulerButton.GetComponent<RectTransform>();
            rulerRt.anchorMin = rulerRt.anchorMax = new Vector2(0.5f, 1f);
            rulerRt.pivot = new Vector2(0.5f, 1f);
            rulerRt.anchoredPosition = new Vector2(-200f, -128f);
            rulerRt.sizeDelta = new Vector2(384f, 54f);

            Button customButton = UiFactory.CreateButton(_selectRoot,
                "StartAsCustomOfficer",
                L.Get("start_as_custom_officer"), 21,
                UiFactory.PanelLight, ShowCustomOfficerForStart);
            RectTransform customRt =
                customButton.GetComponent<RectTransform>();
            customRt.anchorMin = customRt.anchorMax =
                new Vector2(0.5f, 1f);
            customRt.pivot = new Vector2(0.5f, 1f);
            customRt.anchoredPosition = new Vector2(200f, -128f);
            customRt.sizeDelta = new Vector2(384f, 54f);

            Text listTitle = UiFactory.CreateText(_selectRoot,
                "StartOfficerListTitle", L.Get("start_as_officer"), 19,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(listTitle.rectTransform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -190f), new Vector2(800f, 32f));
            listTitle.rectTransform.pivot = new Vector2(0.5f, 1f);

            RectTransform content = UiFactory.CreateScrollList(
                _selectRoot, "StartOfficerList");
            RectTransform listRoot =
                content.parent.parent.GetComponent<RectTransform>();
            listRoot.anchorMin = new Vector2(0.5f, 0f);
            listRoot.anchorMax = new Vector2(0.5f, 1f);
            listRoot.pivot = new Vector2(0.5f, 0.5f);
            listRoot.offsetMin = new Vector2(-400f, 24f);
            listRoot.offsetMax = new Vector2(400f, -226f);

            List<Officer> officers = _pendingState.OfficersOf(factionId);
            if (officers.Count == 0)
            {
                Text empty = UiFactory.CreateText(content, "NoOfficers",
                    L.Get("start_officer_empty"), 18,
                    UiFactory.TextSub, TextAnchor.MiddleCenter);
                empty.GetComponent<RectTransform>().sizeDelta =
                    new Vector2(0f, 48f);
                LayoutElement emptyLayout =
                    empty.gameObject.AddComponent<LayoutElement>();
                emptyLayout.preferredHeight = 48f;
            }
            foreach (Officer officer in officers)
            {
                Officer captured = officer;
                string cityId;
                City city;
                string cityName =
                    _pendingState.OfficerCity.TryGetValue(officer.id,
                        out cityId) &&
                    _data.CityById.TryGetValue(cityId, out city)
                        ? L.Name(city) : "";
                string label = L.Name(officer) +
                    (ruler != null && officer.id == ruler.id
                        ? " (" + L.Get("ruler_badge") + ")" : "") +
                    (string.IsNullOrEmpty(cityName)
                        ? "" : " · " + cityName) +
                    "   " + L.StatLine(officer);
                Button b = UiFactory.CreateButton(content,
                    "StartOfficer_" + officer.id, label, 18,
                    UiFactory.PanelLight, () =>
                    {
                        if (_pendingState.SetPlayerOfficer(captured.id))
                            BeginGame(_pendingState);
                    });
                b.GetComponent<RectTransform>().sizeDelta =
                    new Vector2(0f, 48f);
                LayoutElement layout =
                    b.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 48f;
            }
        }

        /// <summary>미리 만든 상태로 게임을 시작합니다(군주/장수 공통).</summary>
        private void BeginGame(GameState state)
        {
            UiPolish.LoadingOverlay(_bg,
                L.Get("loading_start"), () => BeginGameNow(state));
        }

        private void BeginGameNow(GameState state)
        {
            if (state == null) return;
            _state = state;
            _pendingState = null;
            _customForStart = false;
            _resultShown = false;
            SoundManager.Ensure().PlayBgm("map");
            ClosePanel();
            if (_selectRoot != null) Destroy(_selectRoot.gameObject);
            _selectRoot = null;
            if (_mapView != null) _mapView.SetGameState(_state, RefreshStatus);
            if (_officerView != null) _officerView.SetGameState(_state);
            ShowTab(false);
            RefreshStatus();
        }

        private void EndTurn()
        {
            if (_state == null) return;
            SoundManager.Ensure().PlaySfx("turn");
            if(_state.GameOver || _mapView.InTransit)return;
            if(_state.InCustody){
                TurnEngine.EndTurn(_state,new System.Random());
                _mapView.SyncColumns();
                FinishMonth();
                return;
            }
            ShowTab(false);
            _mapView.LeaveCity();
            TurnEngine.BeginMonth(_state, new System.Random());
            if(_state.OnRoad && !_state.GameOver)_mapView.PlayMonth(FinishMonth);
            else FinishMonth();
        }

        private void FinishMonth()
        {
            _state.Day=Math.Max(1,_state.Day);
            _mapView?.MonthlyCouncil();
            if (_mapView != null) _mapView.RefreshColors();
            RefreshStatus();
            // 턴 종료: 먹 붓질 월 배너 (이벤트 팝업 위에 떠도 입력 무방해)
            if (_state != null)
                UiTransitions.MonthBanner(_bg,
                    L.YearMonthText(_state.Year, _state.Month));
        }

        private void RefreshStatus()
        {
            if (_state == null || _statusText == null) return;
            FactionState me = _state.PlayerFaction;
            if (me == null || me.Def == null) return;
            Officer playerOfficer = _state.PlayerOfficer;
            // 장수제에서는 ★장수가 본인이라 세력명 중복을 빼고,
            // 군주 모드에서는 세력명을 보여줍니다(상단바 폭 확보).
            string statusPrefix =
                L.YearMonthText(_state.Year, _state.Month) + " "+_state.Day+"일" +
                (playerOfficer != null
                    ? " · " + L.F("status_player_officer",
                        L.Name(playerOfficer))
                    : " · " + L.Name(me.Def));
            int[] nums =
            {
                _state.CitiesOf(me.Id).Count,
                _state.OfficerCountOf(me.Id),
                _state.TotalTroopsOf(me.Id),
                me.Gold,
            };
            // 숫자 변화는 카운트업으로 굴러가며 표시.
            // 자금은 개인돈 칩과 구분되게 "국가"로 짧게 표기합니다.
            UiPolish.CountUp(_statusText, _statusNums ?? nums, nums,
                values => statusPrefix +
                    " · " + L.Get("status_city_short") + " " + values[0] +
                    " · " + L.Get("status_officer_short") + " " + values[1] +
                    " · " + L.Get("status_troops_short") + " " + values[2] +
                    " · " + L.Get("status_treasury") + " " + values[3]);
            _statusNums = nums;
            _statusText.color = UiFactory.TextMain;

            RefreshPersonalFunds();
            // 진급·군사 임명·후계로 역할이 바뀌면 메뉴 노출 갱신
            RefreshMenuVisibility();
            // 플레이어 장수 승진 시 축하 대사 (최초 기록 시 제외)
            if (_state.PlayerOfficer != null)
            {
                int tier = _state.RankTierOf(_state.PlayerOfficerId);
                if (_lastPlayerRankTier >= 0 && tier > _lastPlayerRankTier)
                    DialogueScroll.ShowContext(_bg, "promotion",
                        _state.PlayerOfficer);
                _lastPlayerRankTier = tier;
            }
            if (_state.GameOver && !_resultShown) ShowResult();
            else CheckEventPanels();
        }

        private void RefreshPersonalFunds()
        {
            var playerOfficer=_state.PlayerOfficer;
            var me=_state.PlayerFaction;
            string personalOwnerId = playerOfficer != null
                ? playerOfficer.id : me.RulerOfficerId;
            Officer personalOwner = null;
            if (!string.IsNullOrEmpty(personalOwnerId) &&
                _state.Data != null)
                _state.Data.OfficerById.TryGetValue(
                    personalOwnerId, out personalOwner);
            int[] personalNums =
            {
                string.IsNullOrEmpty(personalOwnerId)
                    ? 0 : _state.PersonalGoldOf(personalOwnerId),
            };
            if (_personalChip != null && _personalText != null)
            {
                _personalChip.gameObject.SetActive(true);
                UiPolish.CountUp(_personalText,
                    _personalNums ?? personalNums, personalNums,
                    values => L.F("status_personal_chip", values[0]));
                _fundsTooltip = L.F("status_funds_tooltip",
                    personalOwner != null
                        ? L.Name(personalOwner) : "-");
                UiPolish.SetTooltip(_personalChip, _fundsTooltip);
            }
            _personalNums = personalNums;
            if(_personalChip)MoneyArt.Balance(_personalChip.transform.Find("Icon").GetComponent<Image>(),personalNums[0]);
        }

        // ---------- 역할별 메뉴 / 국가 메뉴 ----------

        /// <summary>역할에 맞지 않는 상단 메뉴를 숨기고 남은 메뉴를
        /// 왼쪽부터 다시 정렬합니다. 군주: 전부 표시. 군사/모사·
        /// 계급 3단계 이상: 국가 메뉴 열람만. 그 아래 장수: 국가와
        /// 신무장(인사) 메뉴 숨김, 개인 행동은 도시 패널에서.</summary>
        private void RefreshMenuVisibility()
        {
            bool canNation = _state != null && _state.PlayerCanViewNation;
            bool canRuler = _state != null && _state.PlayerCanDecideNation;
            for (int i = 0; i < _menuButtons.Count; i++)
            {
                bool visible = _menuRoles[i] == "" ||
                    (_menuRoles[i] == "nation" && canNation) ||
                    (_menuRoles[i] == "ruler" && canRuler);
                _menuButtons[i].gameObject.SetActive(visible);

            }
        }

        /// <summary>국가 메뉴: 직급 단계에 맞는 항목만 보여줍니다.
        /// 모사급(1): 외교·첩보·계략 열람/제안. 군사급(2): 전쟁·
        /// 인사·외교·내정 열람/제안. 군주(3): 전부 결정.</summary>
        private void ShowNationMenu()
        {
            if (_state == null || !_state.PlayerCanViewNation) return;
            int tier = _state.PlayerNationTier;
            bool decide = tier >= 3;
            string tierName = decide ? T("군주", "Ruler")
                : tier >= 2 ? T("군사급", "Strategist tier")
                : T("모사급", "Advisor tier");
            RectTransform content = OpenPanel(T("국가", "Nation") +
                " · " + tierName +
                (decide ? "" : T(" (열람·제안)", " (view & propose)")),
                CommandKind.Nation);
            // 자문 빠른 토글 (설정과 같은 값, 기본 켜짐)
            AddToggleRow(content, "자문 표시 (군사·모사 조언)",
                AdvisorCounsel.Enabled, on =>
                {
                    GameSettings.AdvisorEnabled = on;
                    GameSettings.Save();
                    ShowNationMenu();
                });
            if (!decide)
                AddInfoRow(content, tier >= 2
                    ? T("군사는 전쟁·인사·외교를 열람하고 군주에게 제안할 수 있습니다. 결정은 군주가 내립니다.",
                        "The strategist views war/personnel/diplomacy and proposes; the ruler decides.")
                    : T("모사는 외교·첩보·계략을 열람하고 군주에게 제안할 수 있습니다.",
                        "Advisors view diplomacy/intel/schemes and propose to the ruler."));
            if (tier >= 2)
                AddRow(content, T("전쟁 — 출병·공격 대상 선택",
                        "War — choose attack targets") +
                        (decide ? "" : T(" (열람·제안)", " (view & propose)")),
                    UiFactory.Accent, () => ShowWarMenu(null), 60f);
            AddRow(content, T("외교", "Diplomacy") +
                    (decide ? "" : T(" (현황 열람)", " (view)")),
                UiFactory.PanelLight,
                () => { if (decide) ShowDiplomacy(); else ShowDiplomacyView(); },
                60f);
            if (tier == 1 || decide)
                AddRow(content, T("첩보·계략", "Intel & Schemes"),
                    UiFactory.PanelLight, ShowSpySchemeMenu, 60f);
            if (tier >= 2)
            {
                AddRow(content, T("내정·병종", "Management & Units") +
                        (decide ? "" : T(" (현황 열람)", " (view)")),
                    UiFactory.PanelLight,
                    () => { if (decide) ShowManagement(); else ShowManagementView(); },
                    60f);
                AddRow(content, T("등용·거병 (인사)", "Recruit & Rise") +
                        (decide ? "" : T(" (열람·추천)", " (view & recommend)")),
                    UiFactory.PanelLight,
                    () => { if (decide) ShowRecruit(); else ShowRecruitView(); },
                    60f);
            }
        }

        /// <summary>첩보·계략: 정보 보고서 열람과 군주에게 계략 제안.
        /// 모사급과 군주에게만 보입니다.</summary>
        private void ShowSpySchemeMenu()
        {
            if (_state == null || _state.PlayerNationTier < 1) return;
            RectTransform content = OpenPanel(T("첩보·계략",
                "Intel & Schemes"), CommandKind.Spy);
            string schemeAbsent;
            CounselAdvice schemeAdvice =
                AdvisorCounsel.Scheme(_state, out schemeAbsent);
            AdvisorCounsel.AddChip(content, schemeAdvice, schemeAbsent);
            AdvisorCounsel.Speak(_bg, schemeAdvice, _state, "scheme");
            string spyTargetAbsent;
            CounselAdvice spyTargetAdvice =
                AdvisorCounsel.SpyTarget(_state, out spyTargetAbsent);
            AdvisorCounsel.AddChip(content, spyTargetAdvice,
                spyTargetAbsent);
            bool anyIntel = false;
            foreach (FactionState other in _state.Factions.Values)
            {
                if (other.Id == _state.PlayerFactionId || !other.Alive)
                    continue;
                IntelReport report = _state.BestIntel(
                    _state.PlayerFactionId, other.Id);
                if (report == null) continue;
                anyIntel = true;
                AddInfoRow(content, FactionNameOf(other.Id) + " · " +
                    L.Get(GameState.IntelLevelKey(report.Level)) + " · " +
                    T("만료까지 ", "expires in ") +
                    Math.Max(0, report.ExpireTurn - _state.TurnCount) +
                    T("개월", " months"));
            }
            if (!anyIntel)
                AddInfoRow(content, T("아직 입수한 첩보 보고서가 없습니다.",
                    "No intel reports yet."));
            if (!_state.PlayerCanDecideNation)
            {
                string[] schemes =
                {
                    T("이간계 제안", "Propose discord scheme"),
                    T("동맹 제안", "Propose alliance"),
                    T("첩자 파견 제안", "Propose sending spies"),
                };
                foreach (string scheme in schemes)
                {
                    string captured = scheme;
                    AddRow(content, captured, UiFactory.PanelLight, () =>
                    {
                        Officer me = _state.PlayerOfficer;
                        _state.AddLog((me != null ? L.Name(me) : "") +
                            T("의 ", ": ") + captured);
                        RefreshStatus();
                        ShowNationMenu();
                    }, 48f);
                }
            }
        }

        /// <summary>전쟁 메뉴: 인접한 적 도시 공격과 아군 도시 간
        /// 병력 이동을 여기서 고릅니다. originCityId가 있으면 그
        /// 도시에서 출발하는 것만 보여줍니다(도시 패널 전쟁 버튼).</summary>
        private void ShowWarMenu(string originCityId)
        {
            if (_state == null || _state.PlayerNationTier < 2) return;
            bool decide = _state.PlayerCanDecideNation;
            RectTransform content = OpenPanel(T("전쟁", "War") +
                (decide ? "" : T(" (열람)", " (view only)")),
                CommandKind.War);
            if (!decide)
                AddInfoRow(content, T(
                    "출병 결정은 군주만 내릴 수 있습니다. 국경 현황만 표시합니다.",
                    "Only the ruler can order attacks. Border status only."));
            // 군사 자문: 가장 유리한 공격 대상 기준 (같은 도시 군사만)
            CounselAdvice warAdvice = null;
            string warAbsent = null;
            if (decide)
            {
                CityState bestFrom = null, bestTo = null;
                float bestRatio = -1f;
                foreach (CityState f in
                         _state.CitiesOf(_state.PlayerFactionId))
                {
                    if (!string.IsNullOrEmpty(originCityId) &&
                        f.Id != originCityId) continue;
                    if (f.Def.connections == null) continue;
                    foreach (CityConnection conn in f.Def.connections)
                    {
                        CityState t;
                        if (conn == null ||
                            !_state.Cities.TryGetValue(conn.to, out t))
                            continue;
                        if (t.OwnerFactionId == _state.PlayerFactionId ||
                            _state.AreAllied(_state.PlayerFactionId,
                                t.OwnerFactionId)) continue;
                        float ratio = (float)f.Troops /
                            Math.Max(1, t.Troops);
                        if (ratio > bestRatio)
                        {
                            bestRatio = ratio; bestFrom = f; bestTo = t;
                        }
                    }
                }
                if (bestFrom != null)
                {
                    warAdvice = AdvisorCounsel.War(_state, bestFrom,
                        bestTo, out warAbsent);
                    AdvisorCounsel.AddChip(content, warAdvice, warAbsent);
                    AdvisorCounsel.Speak(_bg, warAdvice, _state,
                        "war_" + bestFrom.Id + "_" + bestTo.Id);
                }
            }
            int attacks = 0;
            int moves = 0;
            foreach (CityState from in _state.CitiesOf(_state.PlayerFactionId))
            {
                if (!string.IsNullOrEmpty(originCityId) &&
                    from.Id != originCityId) continue;
                if (from.Def.connections == null) continue;
                foreach (CityConnection conn in from.Def.connections)
                {
                    CityState to;
                    if (conn == null || string.IsNullOrEmpty(conn.to) ||
                        !_state.Cities.TryGetValue(conn.to, out to)) continue;
                    bool own = to.OwnerFactionId == _state.PlayerFactionId;
                    bool allied = !own && _state.AreAllied(
                        _state.PlayerFactionId, to.OwnerFactionId);
                    if (allied) continue;
                    Officer best = own ? _state.BestOfficerIn(from.Id, _state.PlayerFactionId, true)
                        : SpyDispatch.Commander(_state, from.Id, _state.PlayerFactionId, true);
                    string label = L.Name(from.Def) + " → " +
                        L.Name(to.Def) + " · " + L.Get("troops") + " " +
                        from.Troops + " vs " + to.Troops +
                        (own ? T(" · 병력 이동", " · move troops")
                             : " · " + FactionNameOf(to.OwnerFactionId)) +
                        (best != null
                            ? " · " + L.Name(best) : "");
                    City fromDef = from.Def;
                    City toDef = to.Def;
                    if(!own){
                        var road=CampaignRoad.Get(fromDef,toDef);
                        int grain=Journey.Rations(from.Troops*2/3,road.ArmyDays);
                        label+=$" · {road.km}km / {road.ArmyDays}일 · 군량 {grain}";
                        if(_state.Provisions(from)<grain)label+=" 부족";
                    }
                    if (!decide)
                    {
                        // 군사급: 출병/이동을 군주에게 제안
                        string proposal = label;
                        AddRow(content, label + T(" · 제안하기",
                                " · propose"),
                            UiFactory.PanelLight, () =>
                            {
                                Officer me = _state.PlayerOfficer;
                                _state.AddLog((me != null
                                    ? L.Name(me) : "") +
                                    T("의 출병 제안: ", " proposes: ") +
                                    proposal);
                                RefreshStatus();
                                ShowNationMenu();
                            }, 52f);
                    }
                    else if (own)
                    {
                        moves++;
                        AddRow(content, label, UiFactory.PanelLight, () =>
                        {
                            ClosePanel();
                            ShowTab(false);
                            if (_mapView != null)
                                _mapView.OpenMoveOrder(fromDef, toDef);
                        }, 52f);
                    }
                    else
                    {
                        attacks++;
                        string rowAbsent;
                        CounselAdvice rowAdvice = AdvisorCounsel.War(
                            _state, from, to, out rowAbsent);
                        AddRow(content, AdvisorCounsel.Badge(label,
                            rowAdvice, "attack"), UiFactory.Accent, () =>
                        {
                            ClosePanel();
                            ShowTab(false);
                            if (_mapView != null)
                                _mapView.OpenWarTarget(fromDef, toDef);
                        }, 52f);
                    }
                }
            }
            if (decide && attacks == 0 && moves == 0)
                AddInfoRow(content, T(
                    "출병할 수 있는 인접 도시가 없습니다.",
                    "No adjacent city to march to."));
        }

        private string FactionNameOf(string factionId)
        {
            FactionState f;
            return _state != null &&
                _state.Factions.TryGetValue(factionId, out f) &&
                f.Def != null ? L.Name(f.Def) : factionId;
        }

        private void ShowDiplomacyView()
        {
            if (_state == null || _state.PlayerFaction == null) return;
            RectTransform content = OpenPanel(T("외교 현황 (열람)",
                "Diplomacy (view only)"), CommandKind.Diplomacy);
            foreach (FactionState other in _state.Factions.Values)
            {
                if (other.Id == _state.PlayerFactionId || !other.Alive)
                    continue;
                AddInfoRow(content, FactionNameOf(other.Id) + " · " +
                    _state.RelationLabel(_state.PlayerFactionId, other.Id) +
                    " · " + L.Get("city") + " " +
                    _state.CitiesOf(other.Id).Count);
            }
        }

        private void ShowManagementView()
        {
            if (_state == null || _state.PlayerFaction == null) return;
            FactionState f = _state.PlayerFaction;
            RectTransform content = OpenPanel(T("내정·병종 현황 (열람)",
                "Management (view only)"), CommandKind.Management);
            AddInfoRow(content, L.Get("gold") + " " + f.Gold + " · " +
                L.Get("city") + " " + _state.CitiesOf(f.Id).Count +
                " · " + L.Get("officer") + " " +
                _state.OfficerCountOf(f.Id) + " · " + L.Get("troops") +
                " " + _state.TotalTroopsOf(f.Id));
            AddInfoRow(content, T("병종 프리셋: ", "Unit preset: ") +
                f.UnitPreset);
        }

        private void ShowRecruitView()
        {
            if (_state == null || _state.PlayerFaction == null) return;
            RectTransform content = OpenPanel(T("등용 현황 (열람)",
                "Recruit (view only)"), CommandKind.Recruit);
            AddInfoRow(content, T("소속 장수 ", "Officers ") +
                _state.OfficerCountOf(_state.PlayerFactionId) +
                T("명 · 등용 결정은 군주만 내릴 수 있습니다.",
                  " · Only the ruler can recruit."));
            AddRow(content, T("재야 장수 등용 추천하기",
                    "Recommend recruiting free officers"),
                UiFactory.PanelLight, () =>
                {
                    Officer me = _state.PlayerOfficer;
                    _state.AddLog((me != null ? L.Name(me) : "") +
                        T("의 등용 추천", " recommends recruitment"));
                    RefreshStatus();
                    ShowNationMenu();
                }, 48f);
        }

        // ---------- 공통 패널 ----------

        private RectTransform OpenPanel(string title,
            CommandKind kind = CommandKind.None)
        {
            ClosePanel();
            _panelRoot = UiFactory.CreateFullPanel(_bg, "Panel_" + title,
                UiFactory.Bg);
            Text t = UiFactory.CreateText(_panelRoot, "PanelTitle", title, 30,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            t.fontStyle = FontStyle.Bold;
            UiTheme.AddDivider(_panelRoot, -88f, 240f, -240f);
            UiFactory.SetRect(t.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 44f));
            t.rectTransform.pivot = new Vector2(0.5f, 1f);

            // 닫기는 왼쪽 위 뒤로 버튼 하나로 통일 (닫기 버튼 중복 제거)
            UiFactory.CreateBackButton(_panelRoot, ClosePanel);

            // 모달 열림: 배경 페이드 + 목록 팝인 (이벤트 팝업 포함)
            UiTransitions.FadeIn(_panelRoot, 0.22f);
            RectTransform content = UiFactory.CreateScrollList(_panelRoot, "PanelList");
            RectTransform listRoot = content.parent.parent.GetComponent<RectTransform>();
            listRoot.anchorMin = new Vector2(0.5f, 0f);
            listRoot.anchorMax = new Vector2(0.5f, 1f);
            listRoot.pivot = new Vector2(0.5f, 0.5f);
            listRoot.offsetMin = new Vector2(-430f, 30f);
            listRoot.offsetMax = new Vector2(430f, -100f);
            UiTransitions.PopIn(listRoot, 0.3f);
            // 명령 고유 인트로 (전쟁 깃발, 외교 인장 등)
            CommandIntro.Play(_panelRoot, kind);
            // 행이 채워진 뒤 캐스케이드 진입
            UiPolish.CascadeNextFrame(content);
            return content;
        }

        private void ClosePanel()
        {
            if (_panelRoot != null)
                UiTransitions.PopOutAndDestroy(_panelRoot.gameObject);
            _panelRoot = null;
            _eventPanelOpen = false;
        }

        /// <summary>사망/후계 알림과 포로 처우 패널을 필요하면 띄웁니다.</summary>
        private void CheckEventPanels()
        {
            if (_state == null || _state.GameOver || _eventPanelOpen) return;
            if (_state.PendingMarriageScenes.Count > 0)
            {
                ShowMarriageScene();
            }
            else if (MarriageSystem.PendingNamingChild(_state) != null)
            {
                ShowChildNaming();
            }
            else if (_state.PendingEventIds.Count > 0)
            {
                ShowHistoricalEvent();
            }
            else if (_state.PendingTravelEvents.Count > 0)
            {
                ShowTravelEvent();
            }
            else if (_state.PendingPlunderDecisions.Count > 0)
            {
                ShowPlunderDecision();
            }
            else if (_state.PendingCaptureMarriages.Count > 0)
            {
                ShowCaptureMarriage();
            }
            else if (_state.PendingWidowMarriages.Count > 0)
            {
                ShowWidowMarriage();
            }
            else if (_state.Alerts.Count > 0)
            {
                List<string> alerts = new List<string>(_state.Alerts);
                _state.Alerts.Clear();
                RectTransform content = OpenPanel(L.Get("alert_title"));
                _eventPanelOpen = true;
                foreach (string alert in alerts) AddInfoRow(content, alert);
                if (_state.PendingPlunderDecisions.Count > 0)
                    AddRow(content, L.Get("plunder_decision_title") +
                        " (" + _state.PendingPlunderDecisions.Count + ")",
                        UiFactory.Accent, ShowPlunderDecision, 56f);
                if (_state.PendingCaptureMarriages.Count > 0)
                    AddRow(content, L.Get("capture_marriage_title") +
                        " (" + _state.PendingCaptureMarriages.Count + ")",
                        UiFactory.Accent, ShowCaptureMarriage, 56f);
                if (_state.PendingWidowMarriages.Count > 0)
                    AddRow(content, L.Get("widow_marriage_title") +
                        " (" + _state.PendingWidowMarriages.Count + ")",
                        UiFactory.Accent, ShowWidowMarriage, 56f);
                if (_state.PendingPrisoners.Count > 0)
                    AddRow(content, L.Get("prisoner_title") + " (" +
                        _state.PendingPrisoners.Count + ")", UiFactory.Accent,
                        ShowPrisoners, 56f);
                AddRow(content, L.Get("close"), UiFactory.PanelLight,
                    ClosePanel, 52f);
            }
            else if (_state.PendingPrisoners.Count > 0)
            {
                ShowPrisoners();
            }
        }

        /// <summary>
        /// 유명 여성 혼인 특별 연출 팝업(초상화 눈물 오버레이+대사).
        /// 여성당 한 번만 발생하며, 닫으면 다음 대기 연출/패널을
        /// 이어서 확인합니다.
        /// </summary>
        private void ShowMarriageScene()
        {
            if (_state == null ||
                _state.PendingMarriageScenes.Count == 0) return;
            PendingMarriageScene scene =
                _state.PendingMarriageScenes[0];
            _state.PendingMarriageScenes.RemoveAt(0);
            _eventPanelOpen = true;
            MarriageSceneView.Show(_bg, _state, scene, () =>
            {
                _eventPanelOpen = false;
                RefreshStatus();
            });
        }

        /// <summary>
        /// 출산 이벤트 이름 짓기 패널. 역사적 자식이 아니면 기본
        /// 이름 제안이 함께 표시되고, 유저가 입력한 이름으로
        /// 바꾸거나 기본 이름을 확정하거나 나중에 정할 수 있습니다.
        /// </summary>
        private void ShowChildNaming()
        {
            ChildRecord child =
                MarriageSystem.PendingNamingChild(_state);
            if (_state == null || child == null) return;
            RectTransform content = OpenPanel(
                L.Get("child_naming_title"));
            _eventPanelOpen = true;
            Officer father;
            string fatherName = _state.Data != null &&
                _state.Data.OfficerById.TryGetValue(
                    child.FatherOfficerId ?? "", out father)
                ? L.Name(father) : "";
            string defaultName = L.IsEnglish
                ? child.DefaultNameEn : child.DefaultNameKo;
            AddInfoRow(content, L.F("child_naming_desc", fatherName,
                defaultName, MarriageSystem.ChildGenderName(child),
                MarriageSystem.ChildStatsText(child),
                child.Potential));
            if (!string.IsNullOrEmpty(child.TalentStat))
                AddInfoRow(content, L.F("child_talent",
                    MarriageSystem.ChildStatName(child.TalentStat),
                    MarriageSystem.ChildStatValue(child,
                        child.TalentStat)));
            InputField nameField = UiFactory.CreateInputField(
                content, "ChildNameInput",
                L.Get("child_naming_placeholder"));
            nameField.text = defaultName ?? "";
            nameField.GetComponent<RectTransform>().sizeDelta =
                new Vector2(0f, 52f);
            LayoutElement nameLayout =
                nameField.gameObject.AddComponent<LayoutElement>();
            nameLayout.preferredHeight = 52f;
            AddRow(content, L.F("child_naming_use_default",
                    defaultName), UiFactory.Accent, () =>
                {
                    MarriageSystem.ConfirmChildName(_state, child,
                        "");
                    ClosePanel();
                    RefreshStatus();
                }, 56f);
            AddRow(content, L.Get("child_naming_use_input"),
                UiFactory.Accent, () =>
                {
                    MarriageSystem.ConfirmChildName(_state, child,
                        nameField.text);
                    ClosePanel();
                    RefreshStatus();
                }, 56f);
            AddRow(content, L.Get("child_naming_later"),
                UiFactory.PanelLight, () =>
                {
                    MarriageSystem.ConfirmChildName(_state, child,
                        "");
                    ClosePanel();
                    RefreshStatus();
                }, 56f);
        }

        /// <summary>
        /// 역사 이벤트 팝업: 상업용 게임식 전용 카드.
        /// 배너 일러스트 + 관련 장수 초상화 + 설명 + 선택지.
        /// 내용 크기에 맞는 카드라 빈 공간이 없고, 뒤로/닫기 중복
        /// 없이 선택지로만 진행합니다.
        /// </summary>
        private void ShowHistoricalEvent()
        {
            if (_state == null || _state.PendingEventIds.Count == 0) return;
            HistoricalEvent ev = EventEngine.Find(_state,
                _state.PendingEventIds[0]);
            if (ev == null)
            {
                _state.PendingEventIds.RemoveAt(0);
                CheckEventPanels();
                return;
            }
            ClosePanel();
            _eventPanelOpen = true;
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlaySfx("plateSlide");

            // 관련 장수 수집: 필수 장수 + 관련 세력 군주
            var officerIds = new List<string>();
            if (ev.required_officer_ids != null)
                foreach (string id in ev.required_officer_ids)
                    if (!officerIds.Contains(id)) officerIds.Add(id);
            var factionIds = new List<string>();
            if (ev.related_faction_ids != null)
                factionIds.AddRange(ev.related_faction_ids);
            if (ev.required_faction_ids != null)
                foreach (string id in ev.required_faction_ids)
                    if (!factionIds.Contains(id)) factionIds.Add(id);
            foreach (string factionId in factionIds)
            {
                FactionState faction;
                if (_state.Factions.TryGetValue(factionId, out faction) &&
                    faction != null &&
                    !string.IsNullOrEmpty(faction.RulerOfficerId) &&
                    !officerIds.Contains(faction.RulerOfficerId))
                    officerIds.Add(faction.RulerOfficerId);
            }
            if (officerIds.Count > 5)
                officerIds.RemoveRange(5, officerIds.Count - 5);

            string description = EventEngine.Description(ev);
            if(ev.id=="anti_dong_zhuo_coalition")
                description+=EventEngine.CanChoose(_state,ev)?
                    (L.IsEnglish?" Joining sets relations with Dong Zhuo to 0.":" 참가하면 동탁과의 관계가 0이 됩니다."):
                    (_state.PlayerFactionId=="DongZhuo"?
                        (L.IsEnglish?" The coalition targets your faction.":" 우리 세력이 연합의 토벌 대상입니다."):
                        (L.IsEnglish?" Your ruler decides whether to join.":" 연합 참가는 군주가 결정합니다."));
            Officer eventSpeaker = null;
            if (officerIds.Count > 0)
                _state.Data.OfficerById.TryGetValue(officerIds[0],
                    out eventSpeaker);
            if (eventSpeaker != null)
                DialogueScroll.Show(_bg,
                    new List<DialogueLine>
                    {
                        new DialogueLine(eventSpeaker,
                            EventEngine.Title(ev) + " — " +
                            DialogueLines.Pick("event", eventSpeaker).Text),
                    });
            int choiceCount = EventEngine.CanChoose(_state,ev)
                ? ev.choices.Count : 1;
            int descLines = Mathf.Clamp(
                Mathf.CeilToInt(description.Length / 40f), 2, 6);
            float cardHeight = 196f + 52f + descLines * 27f + 18f +
                               choiceCount * 66f + 30f;
            cardHeight = Mathf.Min(cardHeight, 660f);

            _panelRoot = UiFactory.CreateFullPanel(_bg, "EventPanel",
                new Color(0.03f, 0.03f, 0.05f, 0.78f));
            UiTransitions.FadeIn(_panelRoot, 0.22f);

            RectTransform card = UiFactory.CreatePanel(_panelRoot,
                "EventCard", UiFactory.Panel);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(780f, cardHeight);
            card.GetComponent<Image>().raycastTarget = true;
            UiTheme.AddFrame(card, UiTheme.Gold);

            // 배너 일러스트 (타이틀 아트) + 어두운 그라데이션 막
            RectTransform banner = UiFactory.CreatePanel(card,
                "EventBanner", new Color(0.10f, 0.10f, 0.14f, 1f));
            banner.anchorMin = new Vector2(0f, 1f);
            banner.anchorMax = new Vector2(1f, 1f);
            banner.pivot = new Vector2(0.5f, 1f);
            banner.anchoredPosition = Vector2.zero;
            banner.sizeDelta = new Vector2(-4f, 196f);
            banner.GetComponent<Image>().raycastTarget = false;
            Sprite bannerSprite =
                ArtLoader.LoadSprite("Commercial/Title/title");
            if (bannerSprite != null)
            {
                Image bannerImg = banner.GetComponent<Image>();
                bannerImg.sprite = bannerSprite;
                bannerImg.color = Color.white;
                bannerImg.preserveAspect = false;
            }
            RectTransform bannerDim = UiFactory.CreatePanel(banner,
                "EventBannerDim", new Color(0f, 0f, 0f, 0.38f));
            UiFactory.Stretch(bannerDim);
            bannerDim.GetComponent<Image>().raycastTarget = false;

            Text eyebrow = UiFactory.CreateText(banner, "EventEyebrow",
                L.Get("event_title") + " · " +
                L.YearMonthText(ev.year, ev.month),
                17, UiTheme.GoldBright, TextAnchor.MiddleCenter);
            eyebrow.rectTransform.anchorMin =
                eyebrow.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            eyebrow.rectTransform.pivot = new Vector2(0.5f, 1f);
            eyebrow.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            eyebrow.rectTransform.sizeDelta = new Vector2(700f, 26f);
            eyebrow.raycastTarget = false;

            Text title = UiFactory.CreateText(banner, "EventTitle",
                EventEngine.Title(ev), 38, Color.white,
                TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.anchorMin =
                title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -42f);
            title.rectTransform.sizeDelta = new Vector2(720f, 50f);
            title.raycastTarget = false;

            // 관련 장수 초상화 행 (배너 아래쪽에 겹쳐 배치)
            if (officerIds.Count > 0)
            {
                float portraitSize = 84f;
                float spacing = 104f;
                float startX = -(officerIds.Count - 1) * spacing * 0.5f;
                for (int i = 0; i < officerIds.Count; i++)
                {
                    Officer officer;
                    if (!_data.OfficerById.TryGetValue(officerIds[i],
                            out officer))
                        continue;
                    OfficerPortraitView portrait =
                        OfficerPortraits.Create(banner, officer,
                            portraitSize);
                    RectTransform prt = portrait.Rect;
                    prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
                    prt.pivot = new Vector2(0.5f, 0f);
                    prt.anchoredPosition =
                        new Vector2(startX + i * spacing, 8f);
                    Text name = UiFactory.CreateText(banner,
                        "EventOfficerName", L.Name(officer), 15,
                        Color.white, TextAnchor.MiddleCenter);
                    name.fontStyle = FontStyle.Bold;
                    name.rectTransform.anchorMin =
                        name.rectTransform.anchorMax =
                            new Vector2(0.5f, 0f);
                    name.rectTransform.pivot = new Vector2(0.5f, 0f);
                    name.rectTransform.anchoredPosition =
                        new Vector2(startX + i * spacing, -2f);
                    name.rectTransform.sizeDelta = new Vector2(104f, 22f);
                    name.raycastTarget = false;
                }
            }

            float y = -196f - 18f;
            Text desc = UiFactory.CreateText(card, "EventDescription",
                description, 20, UiFactory.TextMain,
                TextAnchor.UpperCenter);
            desc.rectTransform.anchorMin = new Vector2(0f, 1f);
            desc.rectTransform.anchorMax = new Vector2(1f, 1f);
            desc.rectTransform.pivot = new Vector2(0.5f, 1f);
            desc.rectTransform.anchoredPosition = new Vector2(0f, y);
            desc.rectTransform.sizeDelta =
                new Vector2(-72f, descLines * 27f + 8f);
            desc.lineSpacing = 1.25f;
            desc.raycastTarget = false;
            y -= descLines * 27f + 26f;

            var choiceButtons = new List<Button>();
            if (EventEngine.CanChoose(_state,ev))
            {
                for (int i = 0; i < ev.choices.Count; i++)
                {
                    int captured = i;
                    Button choice = UiFactory.CreateButton(card,
                        "EventChoice_" + i,
                        EventEngine.ChoiceLabel(ev.choices[i]), 21,
                        UiFactory.Accent, () =>
                        {
                            EventEngine.Apply(_state, ev, captured,
                                new System.Random());
                            _mapView.RefreshColors();
                            ClosePanel();
                            RefreshStatus();
                        });
                    RectTransform crt =
                        choice.GetComponent<RectTransform>();
                    crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1f);
                    crt.pivot = new Vector2(0.5f, 1f);
                    crt.anchoredPosition = new Vector2(0f, y);
                    crt.sizeDelta = new Vector2(640f, 56f);
                    choiceButtons.Add(choice);
                    y -= 66f;
                }
            }
            else
            {
                Button confirm = UiFactory.CreateButton(card,
                    "EventConfirm", L.Get("close"), 21,
                    UiFactory.Accent, () =>
                    {
                        EventEngine.Apply(_state, ev, -1,
                            new System.Random());
                        _mapView.RefreshColors();
                        ClosePanel();
                        RefreshStatus();
                    });
                RectTransform crt = confirm.GetComponent<RectTransform>();
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1f);
                crt.pivot = new Vector2(0.5f, 1f);
                crt.anchoredPosition = new Vector2(0f, y);
                crt.sizeDelta = new Vector2(640f, 56f);
                choiceButtons.Add(confirm);
            }

            UiTransitions.PopIn(card, 0.34f);
            UiPolish.Cascade(card, 0.07f);
        }

        /// <summary>이동 중 이벤트 팝업: 설명과 선택지 버튼.</summary>
        private void ShowTravelEvent()
        {
            if (_state == null ||
                _state.PendingTravelEvents.Count == 0) return;
            PendingTravelEvent ev = _state.PendingTravelEvents[0];
            RectTransform content = OpenPanel(
                L.Get(TravelEvents.TitleKey(ev)));
            _eventPanelOpen = true;
            AddInfoRow(content, TravelEvents.Description(_state, ev));
            string[] choices = TravelEvents.ChoiceKeys(ev);
            for (int i = 0; i < choices.Length; i++)
            {
                int captured = i;
                AddRow(content, L.Get(choices[i]),
                    i == 0 ? UiFactory.Accent : UiFactory.PanelLight,
                    () =>
                    {
                        TravelEvents.Resolve(_state, ev, captured,
                            new System.Random());
                        _mapView.RefreshColors();
                        ClosePanel();
                        RefreshStatus();
                    }, 56f);
            }
        }

        /// <summary>플레이어 점령 직후 약탈 커맨드 선택 패널.</summary>
        private void ShowPlunderDecision()
        {
            if (_state == null ||
                _state.PendingPlunderDecisions.Count == 0) return;
            string key = _state.PendingPlunderDecisions[0];
            string cityId = key.Split('|')[0];
            CityState city;
            if (!_state.Cities.TryGetValue(cityId, out city))
            {
                _state.PendingPlunderDecisions.RemoveAt(0);
                CheckEventPanels();
                return;
            }
            RectTransform content = OpenPanel(
                L.Get("plunder_decision_title"));
            _eventPanelOpen = true;
            int loot = 100 + city.Def.importance * 60 +
                city.Development * 2;
            AddInfoRow(content, L.F("plunder_decision_desc",
                L.Name(city.Def), loot));
            AddRow(content, L.Get("plunder_do"), UiFactory.Accent,
                () =>
                {
                    _state.ResolvePlunderDecision(key, "plunder");
                    RefreshStatus();
                    ClosePanel();
                    CheckEventPanels();
                }, 52f);
            AddRow(content, L.Get("plunder_spare"),
                UiFactory.PanelLight, () =>
                {
                    _state.ResolvePlunderDecision(key, "spare");
                    RefreshStatus();
                    ClosePanel();
                    CheckEventPanels();
                }, 52f);
            int stabilizeCost = _state.StabilizeCost(city);
            bool canStabilize = _state.CanStabilize(city,
                _state.PlayerFactionId);
            AddRow(content, canStabilize
                    ? L.F("plunder_stabilize", stabilizeCost)
                    : L.F("plunder_stabilize_no_gold",
                        stabilizeCost),
                canStabilize ? UiFactory.Accent
                    : UiFactory.PanelLight, () =>
                {
                    if (!canStabilize) return;
                    _state.ResolvePlunderDecision(key,
                        "stabilize");
                    RefreshStatus();
                    ClosePanel();
                    CheckEventPanels();
                }, 52f);
        }

        /// <summary>포로/세력 멸망 가문 혼인관계 선택 패널.</summary>
        private void ShowCaptureMarriage()
        {
            if (_state == null ||
                _state.PendingCaptureMarriages.Count == 0) return;
            PendingCaptureMarriage ev =
                _state.PendingCaptureMarriages[0];
            RectTransform content = OpenPanel(
                L.Get("capture_marriage_title"));
            _eventPanelOpen = true;
            AddInfoRow(content,
                MarriageSystem.CaptureEventDescription(_state, ev));
            string collateralAbsent;
            CounselAdvice collateralAdvice = AdvisorCounsel.Collateral(
                _state, null, null, out collateralAbsent);
            AdvisorCounsel.AddChip(content, collateralAdvice,
                collateralAbsent);
            AdvisorCounsel.Speak(_bg, collateralAdvice, _state,
                "collateral_capture");
            string primaryLabel = MarriageSystem.HasPrimary(_state,
                    ev.HolderOfficerId)
                ? L.Get("stake_family_marry_replace")
                : L.Get("stake_family_marry_primary");
            var choices = new[]
            {
                new[] { "marry_primary", primaryLabel },
                new[] { "marry_secondary",
                    L.Get("stake_family_marry_secondary") },
                new[] { "servant", L.Get("stake_family_servant") },
                new[] { "release", L.Get("stake_family_release") },
                new[] { "ransom", L.F("stake_family_ransom",
                    SpyStakeDuel.FamilyRansomAmount(ev.Kind)) },
                new[] { "hold", L.Get("stake_family_hold") },
            };
            foreach (string[] choice in choices)
            {
                string capturedChoice = choice[0];
                AddRow(content, AdvisorCounsel.Badge(choice[1],
                        collateralAdvice, capturedChoice),
                    capturedChoice.StartsWith("marry")
                        ? UiFactory.Accent : UiFactory.PanelLight,
                    () =>
                    {
                        MarriageSystem.ResolveCaptureEvent(_state, ev,
                            capturedChoice, new System.Random());
                        RefreshStatus();
                        if (_state.PendingCaptureMarriages.Contains(ev))
                            ShowCaptureMarriage();
                        else if (_state.PendingCaptureMarriages.Count > 0)
                            ShowCaptureMarriage();
                        else
                        {
                            ClosePanel();
                            CheckEventPanels();
                        }
                    }, 52f);
            }
        }

        /// <summary>
        /// 과부 혼인관계 선택 패널. 같은 세력이므로 석방은 없고,
        /// 군주가 측실/정실로 들이기, 가문으로 돌려보내기, 의탁
        /// 유지, 같은 세력 다른 장수에게 혼인 제안 중 고릅니다.
        /// 여성 무장 본인은 장수로서 계속 활동합니다.
        /// </summary>
        private void ShowWidowMarriage()
        {
            if (_state == null ||
                _state.PendingWidowMarriages.Count == 0) return;
            PendingWidowMarriage ev =
                _state.PendingWidowMarriages[0];
            RectTransform content = OpenPanel(
                L.Get("widow_marriage_title"));
            _eventPanelOpen = true;
            AddInfoRow(content,
                MarriageSystem.WidowEventDescription(_state, ev));
            string primaryLabel = MarriageSystem.HasPrimary(_state,
                    ev.HolderOfficerId)
                ? L.Get("widow_marry_replace")
                : L.Get("widow_marry_primary");
            Officer candidate =
                MarriageSystem.WidowProposalCandidate(_state, ev);
            string proposeLabel = candidate != null
                ? L.F("widow_propose", L.Name(candidate),
                    MarriageSystem.WidowProposalChance(_state, ev,
                        candidate),
                    MarriageSystem.OfficerAbilityScore(candidate))
                : L.Get("widow_propose_none");
            var choices = new[]
            {
                new[] { "marry_secondary",
                    L.Get("widow_marry_secondary") },
                new[] { "marry_primary", primaryLabel },
                new[] { "propose", proposeLabel },
                new[] { "return", L.F("widow_return",
                    MarriageSystem.WidowReturnCost) },
                new[] { "hold", L.Get("widow_hold") },
            };
            foreach (string[] choice in choices)
            {
                string capturedChoice = choice[0];
                AddRow(content, choice[1],
                    capturedChoice.StartsWith("marry")
                        ? UiFactory.Accent : UiFactory.PanelLight,
                    () =>
                    {
                        MarriageSystem.ResolveWidowEvent(_state, ev,
                            capturedChoice, new System.Random());
                        RefreshStatus();
                        if (_state.PendingWidowMarriages.Contains(ev))
                            ShowWidowMarriage();
                        else if (_state.PendingWidowMarriages.Count > 0)
                            ShowWidowMarriage();
                        else
                        {
                            ClosePanel();
                            CheckEventPanels();
                        }
                    }, 52f);
            }
        }

        private void ShowPrisoners()
        {
            if (_state == null) return;
            RectTransform content = OpenPanel(L.Get("prisoner_title"));
            _eventPanelOpen = true;
            List<string> pending = new List<string>(_state.PendingPrisoners);
            foreach (string id in pending)
            {
                Officer o;
                if (!_data.OfficerById.TryGetValue(id, out o)) continue;
                string capturedId = id;
                int chance = _state.PrisonerRecruitChance(
                    _state.PlayerFactionId, o);
                AddInfoRow(content, L.Name(o) + " (" + o.name_hanja + ") " +
                    L.StatLine(o));
                string prisonerAbsent;
                CounselAdvice prisonerAdvice = AdvisorCounsel.Prisoner(
                    _state, o, out prisonerAbsent);
                AdvisorCounsel.AddChip(content, prisonerAdvice,
                    prisonerAbsent);
                AdvisorCounsel.Speak(_bg, prisonerAdvice, _state,
                    "prisoner_" + capturedId);
                // 감옥 정원이 꽉 차면 수감할 수 없어 처형/석방만
                bool prisonFull =
                    !_state.CanImprisonPrisoner(capturedId);
                if (prisonFull)
                    AddInfoRow(content,
                        L.Get("prison_full_notice"));
                string[] prisonerChoices = prisonFull
                    ? new[] { "release", "execute" }
                    : new[] { "recruit", "imprison", "release",
                              "ransom", "execute" };
                string[] prisonerLabels = prisonFull
                    ? new[]
                    {
                        "  " + L.Get("prisoner_release"),
                        "  " + L.Get("prisoner_execute"),
                    }
                    : new[]
                    {
                        "  " + L.Get("prisoner_recruit") + " " +
                            L.F("success_chance", chance),
                        "  " + L.Get("prisoner_imprison"),
                        "  " + L.Get("prisoner_release"),
                        "  " + L.F("prisoner_ransom",
                            _state.PrisonerRansomAmount(o)),
                        "  " + L.Get("prisoner_execute"),
                    };
                for (int ci = 0; ci < prisonerChoices.Length; ci++)
                {
                    string capturedChoice = prisonerChoices[ci];
                    AddRow(content, AdvisorCounsel.Badge(
                            prisonerLabels[ci], prisonerAdvice,
                            capturedChoice),
                        ci == 0 ? UiFactory.Accent
                                : UiFactory.PanelLight, () =>
                        {
                            _state.DecidePrisonerChoice(capturedId,
                                capturedChoice, new System.Random());
                            RefreshStatus();
                            if (_state.PendingPrisoners.Count > 0)
                                ShowPrisoners();
                            else ClosePanel();
                        }, 48f, ci == 0 ? o : null);
                }
            }
            if (pending.Count == 0)
                AddInfoRow(content, L.Get("none"));
        }

        private static Button AddRow(RectTransform content, string label, Color color,
            Action onClick, float height = 52f, Officer portraitOfficer = null)
        {
            Button b = UiFactory.CreateButton(content, "Row", label, 18, color,
                () => { if (onClick != null) onClick(); });
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
            LayoutElement layout = b.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            if (portraitOfficer != null)
            {
                Text text = b.GetComponentInChildren<Text>();
                text.alignment = TextAnchor.MiddleLeft;
                // 오른쪽 여백을 넉넉히 두고 자동 축소를 꺼서
                // 긴 라벨이 오른쪽 끝에서 잘리지 않게 줄바꿈합니다.
                text.rectTransform.offsetMin = new Vector2(height + 8f, 2f);
                text.rectTransform.offsetMax = new Vector2(-14f, -2f);
                text.resizeTextForBestFit = false;
                text.fontSize = 17;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                OfficerPortraitView portrait = OfficerPortraits.Create(
                    b.transform, portraitOfficer, height - 8f);
                RectTransform prt = portrait.Rect;
                prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
                prt.pivot = new Vector2(0f, 0.5f);
                prt.anchoredPosition = new Vector2(4f, 0f);
            }
            return b;
        }

        private static void AddInfoRow(RectTransform content, string label)
        {
            AddRow(content, label, UiFactory.Panel, null, 40f);
        }

        // ---------- 저장 / 불러오기 ----------

        private void ShowSaveLoad(bool saveMode)
        {
            if (saveMode && _state == null) return;
            RectTransform content = OpenPanel(saveMode ? L.Get("save_title") : L.Get("load_title"));
            for (int slot = 0; slot < SaveGame.SlotCount; slot++)
            {
                int captured = slot;
                AddRow(content, SaveGame.SlotLabel(slot), UiFactory.PanelLight, () =>
                {
                    if (saveMode)
                    {
                        SaveGame.Save(_state, captured);
                        ShowSaveLoad(true);
                    }
                    else LoadSlot(captured);
                }, 56f);
            }
        }

        // ---------- 신무장 등록 ----------

        /// <summary>게임 중 상단 [신무장] 메뉴 진입점.</summary>
        private void ShowCustomOfficer()
        {
            if (_state == null || !_state.PlayerCanDecideNation) return;
            _customForStart = false;
            ShowCustomOfficerForm();
        }

        /// <summary>
        /// 시작 화면에서 신무장을 만들어 그 장수로 시작합니다.
        /// 배치 세력은 선택한 세력으로 고정됩니다.
        /// </summary>
        private void ShowCustomOfficerForStart()
        {
            if (_pendingState == null) return;
            _customForStart = true;
            _customFactionId = _pendingFactionId;
            _customBirth = (_pendingState.Year - 20).ToString();
            ShowCustomOfficerForm();
        }

        /// <summary>
        /// 이름·성별·탄생년도·능력치·배치 세력을 설정해 신무장을
        /// 등록하는 폼. 남성/여성 모두 가능합니다. 게임 중 메뉴와
        /// 시작 화면(신무장으로 시작)이 함께 씁니다.
        /// </summary>

        private void AddCustomFaceGrid(RectTransform content,
            string gender)
        {
            AddInfoRow(content, gender == "female"
                ? T("여성 얼굴", "Female faces")
                : T("남성 얼굴", "Male faces"));
            for (int row = 0; row < 18; row++)
            {
                GameObject rowGo = new GameObject("FaceRow",
                    typeof(RectTransform));
                rowGo.transform.SetParent(content, false);
                HorizontalLayoutGroup layout =
                    rowGo.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 4f;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                rowGo.AddComponent<LayoutElement>()
                    .preferredHeight = 72f;
                for (int col = 0; col < 7; col++)
                {
                    int idx = row * 7 + col + 1;
                    if (idx > 120) break;
                    string pid = gender + "_" + idx.ToString("00");
                    string captured = pid;
                    string capturedGender = gender;
                    Button b = UiFactory.CreateButton(rowGo.transform,
                        "Face_" + pid, "", 12,
                        _customPortraitId == pid
                            ? UiFactory.Accent : UiFactory.PanelLight,
                        () =>
                        {
                            _customPortraitId = captured;
                            _customGender = capturedGender;
                            ShowCustomOfficerForm();
                        });
                    b.gameObject.AddComponent<LayoutElement>()
                        .flexibleWidth = 1f;
                    Sprite sprite = ArtLoader.LoadSprite(
                        "Commercial/VirtualPortraits/" + pid);
                    if (sprite != null)
                    {
                        Image img = UiFactory.CreatePanel(b.transform,
                            "FaceImg", Color.white)
                            .GetComponent<Image>();
                        UiFactory.Stretch(img.rectTransform);
                        img.rectTransform.offsetMin =
                            new Vector2(3f, 3f);
                        img.rectTransform.offsetMax =
                            new Vector2(-3f, -3f);
                        img.sprite = sprite;
                        img.preserveAspect = true;
                        img.raycastTarget = false;
                    }
                }
            }
        }

        private IEnumerator SpinCustomStatSlot()
        {
            _customSlotSpinning = true;
            var rng = new System.Random();
            int[] finalStats = new int[5];
            int total = 0;
            for (int i = 0; i < 5; i++)
            {
                // 35~95, 평균 약 65 — 기존 장수와 균형
                finalStats[i] = 35 + rng.Next(61);
                total += finalStats[i];
            }
            if (total > 375)
                for (int i = 0; i < 5; i++)
                    finalStats[i] = Math.Max(30,
                        finalStats[i] * 375 / total);
            else if (total < 265)
                for (int i = 0; i < 5; i++)
                    finalStats[i] = Math.Min(98,
                        finalStats[i] * 265 / Math.Max(1, total));
            float elapsed = 0f;
            while (elapsed < 2.6f)
            {
                elapsed += Time.unscaledDeltaTime;
                for (int i = 0; i < 5; i++)
                {
                    if (_customReelTexts[i] == null) continue;
                    float stopAt = 0.7f + i * 0.45f;
                    _customReelTexts[i].text = elapsed >= stopAt
                        ? finalStats[i].ToString()
                        : (1 + rng.Next(100)).ToString();
                    _customReelTexts[i].color = elapsed >= stopAt
                        ? UiFactory.Accent : Color.white;
                }
                yield return null;
            }
            for (int i = 0; i < 5; i++)
                _customStats[i] = finalStats[i];
            _customSlotSpinning = false;
            ShowCustomOfficerForm();
        }

        private void ShowCustomOfficerForm()
        {
            GameState state = _customForStart ? _pendingState : _state;
            if (state == null) return;
            if (string.IsNullOrEmpty(_customBirth))
                _customBirth = (state.Year - 20).ToString();
            RectTransform content = OpenPanel(
                L.Get(_customForStart
                    ? "custom_officer_start_title"
                    : "custom_officer_title"));
            _eventPanelOpen = true;
            AddInfoRow(content, L.Get(_customForStart
                ? "custom_officer_start_desc"
                : "custom_officer_desc"));

            InputField nameField = UiFactory.CreateInputField(
                content, "CustomOfficerName",
                L.Get("custom_officer_name_placeholder"));
            nameField.text = _customName;
            nameField.GetComponent<RectTransform>().sizeDelta =
                new Vector2(0f, 52f);
            LayoutElement nameLayout =
                nameField.gameObject.AddComponent<LayoutElement>();
            nameLayout.preferredHeight = 52f;
            nameField.onValueChanged.AddListener(
                v => _customName = v ?? "");

            AddRow(content, T("🎲 랜덤 이름", "🎲 Random name"),
                UiFactory.PanelLight, () =>
                {
                    string[] surnames = { "김","이","박","최","정","강","조","윤","장","임","한","오","서","신","권","황","안","송","양","배" };
                    string[] givenM = { "준혁","도현","민준","서준","지호","현우","태양","건우","우진","선우" };
                    string[] givenF = { "서연","지우","하은","수아","예린","다은","채원","유나","소율","지아" };
                    var r = new System.Random();
                    _customName = surnames[r.Next(surnames.Length)] +
                        (_customGender == "female"
                            ? givenF[r.Next(givenF.Length)]
                            : givenM[r.Next(givenM.Length)]);
                    ShowCustomOfficerForm();
                }, 44f);

            // 얼굴 선택이 성별을 결정합니다 (남 120 / 여 120 가상 초상화)
            AddInfoRow(content, T(
                "얼굴 선택 — 고른 얼굴이 성별을 정합니다 (남성 120 · 여성 120)",
                "Pick a face — it sets the gender (120 male · 120 female)"));
            AddCustomFaceGrid(content, "male");
            AddCustomFaceGrid(content, "female");

            AddRow(content, L.F("custom_officer_gender",
                    L.Get(_customGender == "female"
                        ? "child_gender_female"
                        : "child_gender_male")),
                UiFactory.PanelLight, () =>
                {
                    _customGender = _customGender == "female"
                        ? "male" : "female";
                    _customPortraitId = _customGender + "_01";
                    ShowCustomOfficerForm();
                }, 52f);

            AddInfoRow(content, L.Get("custom_officer_birth"));
            InputField birthField = UiFactory.CreateInputField(
                content, "CustomOfficerBirth",
                L.Get("custom_officer_birth_placeholder"));
            birthField.text = _customBirth;
            birthField.GetComponent<RectTransform>().sizeDelta =
                new Vector2(0f, 52f);
            LayoutElement birthLayout =
                birthField.gameObject.AddComponent<LayoutElement>();
            birthLayout.preferredHeight = 52f;
            birthField.onValueChanged.AddListener(
                v => _customBirth = v ?? "");

            string[] statKeys =
            {
                "stat_leadership", "stat_might",
                "stat_intelligence", "stat_politics", "stat_charm",
            };
            // 능력치 슬롯머신: 5개 릴이 차례로 멈추며 확정
            AddInfoRow(content, T(
                "🎰 능력치 슬롯머신 — 레버를 당기면 5개 릴이 차례로 멈춥니다",
                "🎰 Stat slot machine — pull the lever, 5 reels stop in turn"));
            GameObject reelRowGo = new GameObject("StatSlotReels",
                typeof(RectTransform));
            reelRowGo.transform.SetParent(content, false);
            HorizontalLayoutGroup reelLayout =
                reelRowGo.AddComponent<HorizontalLayoutGroup>();
            reelLayout.spacing = 6f;
            reelLayout.childControlWidth = true;
            reelLayout.childControlHeight = true;
            reelRowGo.AddComponent<LayoutElement>().preferredHeight = 110f;
            for (int i = 0; i < 5; i++)
            {
                RectTransform reel = UiFactory.CreatePanel(
                    reelRowGo.transform, "Reel" + i,
                    new Color(0.16f, 0.10f, 0.22f));
                reel.gameObject.AddComponent<LayoutElement>()
                    .flexibleWidth = 1f;
                Text statLabel = UiFactory.CreateText(reel, "Stat",
                    L.Get(statKeys[i]), 17, UiFactory.Accent,
                    TextAnchor.UpperCenter);
                UiFactory.Stretch(statLabel.rectTransform);
                statLabel.rectTransform.offsetMax =
                    new Vector2(-2f, -6f);
                _customReelTexts[i] = UiFactory.CreateText(reel,
                    "Value", _customStats[i].ToString(), 44,
                    Color.white, TextAnchor.MiddleCenter);
                UiFactory.Stretch(_customReelTexts[i].rectTransform);
                _customReelTexts[i].rectTransform.offsetMin =
                    new Vector2(2f, 6f);
            }
            int totalStats = 0;
            foreach (int v in _customStats) totalStats += v;
            AddInfoRow(content, T("합계 ", "Total ") + totalStats +
                T(" · 남은 돌리기 ", " · spins left ") +
                _customSlotSpinsLeft + T("회", ""));
            AddRow(content, _customSlotSpinning
                    ? T("🎰 돌아가는 중…", "🎰 Spinning…")
                    : T("🕹 레버 당기기 (능력치 슬롯)",
                        "🕹 Pull lever (stat slot)"),
                _customSlotSpinsLeft > 0 && !_customSlotSpinning
                    ? UiFactory.Accent : UiFactory.Panel,
                () =>
                {
                    if (_customSlotSpinning ||
                        _customSlotSpinsLeft <= 0) return;
                    _customSlotSpinsLeft--;
                    StartCoroutine(SpinCustomStatSlot());
                }, 56f);

            if (_customForStart)
            {
                // 시작 신무장은 선택한 세력에 배치 고정
                _customFactionId = _pendingFactionId;
                AddInfoRow(content, L.F("custom_officer_faction_fixed",
                    state.FactionName(_pendingFactionId)));
            }
            else
            {
                var factionIds = new List<string> { "" };
                foreach (FactionState f in state.Factions.Values)
                    if (f != null && f.Alive && f.Id != "Neutral")
                        factionIds.Add(f.Id);
                if (!factionIds.Contains(_customFactionId))
                    _customFactionId = "";
                AddRow(content, L.F("custom_officer_faction",
                        string.IsNullOrEmpty(_customFactionId)
                            ? L.Get("custom_officer_free")
                            : state.FactionName(_customFactionId)),
                    UiFactory.PanelLight, () =>
                    {
                        int idx = factionIds.IndexOf(_customFactionId);
                        _customFactionId =
                            factionIds[(idx + 1) % factionIds.Count];
                        ShowCustomOfficerForm();
                    }, 52f);
            }

            AddRow(content, L.Get(_customForStart
                    ? "custom_officer_start_register"
                    : "custom_officer_register"),
                UiFactory.Accent, () =>
                {
                    if (string.IsNullOrEmpty(
                            (_customName ?? "").Trim()))
                    {
                        AddInfoRow(content,
                            L.Get("custom_officer_need_name"));
                        return;
                    }
                    int birthYear;
                    if (!int.TryParse((_customBirth ?? "").Trim(),
                            out birthYear))
                        birthYear = state.Year - 20;
                    if (_customForStart &&
                        state.Year - birthYear < 15)
                    {
                        // 15세 미만은 재야로 등록되어 시작 장수가
                        // 될 수 없으므로 막습니다.
                        AddInfoRow(content,
                            L.Get("custom_officer_start_age"));
                        return;
                    }
                    Officer officer = state.RegisterCustomOfficer(
                        _customName, _customGender, birthYear,
                        new OfficerStats
                        {
                            leadership = _customStats[0],
                            might = _customStats[1],
                            intelligence = _customStats[2],
                            politics = _customStats[3],
                            charm = _customStats[4],
                        }, _customForStart
                            ? _pendingFactionId : _customFactionId,
                        _customPortraitId);
                    if (officer != null) _customName = "";
                    if (_customForStart)
                    {
                        if (officer != null &&
                            state.SetPlayerOfficer(officer.id))
                            BeginGame(state);
                        else
                            AddInfoRow(content,
                                L.Get("custom_officer_start_failed"));
                        return;
                    }
                    ClosePanel();
                    RefreshStatus();
                }, 56f);
            if (_customForStart)
                AddRow(content, L.Get("back"), UiFactory.PanelLight,
                    () =>
                    {
                        ClosePanel();
                        ShowStartModeSelect(_pendingScenario,
                            _pendingFactionId);
                    }, 52f);
            else
                AddRow(content, L.Get("close"), UiFactory.PanelLight,
                    ClosePanel, 52f);
        }

        // ---------- 등용 / 거병 (탭 분리) ----------

        private void ShowRecruit()
        {
            if (_state == null || !_state.PlayerCanDecideNation) return;
            _recruitBannerTab = false;
            ShowRecruitPanel();
        }

        private string RecruitLocationText(Officer o)
        {
            string cityId;
            CityState cs;
            if (_state.OfficerCity.TryGetValue(o.id, out cityId) &&
                _state.Cities.TryGetValue(cityId, out cs))
                return L.Name(cs.Def);
            string homeId = OfficerLife.HomeCityOf(_state, o);
            if (homeId != null && _state.Cities.TryGetValue(homeId, out cs))
                return L.F("recruit_home_city", L.Name(cs.Def));
            return L.Get("strategist_none");
        }

        private void AddRecruitTabs(RectTransform content)
        {
            GameObject rowGo = new GameObject("RecruitTabs",
                typeof(RectTransform));
            rowGo.transform.SetParent(content, false);
            HorizontalLayoutGroup layout =
                rowGo.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            LayoutElement rowLayout =
                rowGo.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = 52f;
            Button recruitTab = UiFactory.CreateIconButton(rowGo.transform,
                "TabRecruit", MenuIcon.Recruit, L.Get("recruit_tab"), 19,
                _recruitBannerTab ? UiFactory.PanelLight
                                  : UiFactory.Accent,
                () => { _recruitBannerTab = false; ShowRecruitPanel(); }, 42f);
            recruitTab.gameObject.AddComponent<LayoutElement>()
                .flexibleWidth = 1f;
            Button bannerTab = UiFactory.CreateIconButton(rowGo.transform,
                "TabRaiseBanner", MenuIcon.Train, L.Get("raise_banner_tab"), 19,
                _recruitBannerTab ? UiFactory.Accent
                                  : UiFactory.PanelLight,
                () => { _recruitBannerTab = true; ShowRecruitPanel(); }, 42f);
            bannerTab.gameObject.AddComponent<LayoutElement>()
                .flexibleWidth = 1f;
        }

        private RectTransform ShowRecruitPanel()
        {
            if (_state == null || _state.PlayerFaction == null) return null;
            string title = _recruitBannerTab
                ? L.Get("raise_banner_title")
                : L.Get("recruit_title") + " (" + L.Get("gold") + " " +
                  _state.PlayerFaction.Gold + ")";
            RectTransform content = OpenPanel(title, CommandKind.Recruit);
            AddRecruitTabs(content);
            if (_recruitBannerTab)
                ShowRaiseBannerTab(content);
            else
                ShowRecruitTab(content);
            return content;
        }

        private void ShowRecruitTab(RectTransform content)
        {
            AddInfoRow(content, L.Get("recruit_note"));
            string recruitAbsent;
            CounselAdvice recruitAdvice =
                AdvisorCounsel.Recruit(_state, out recruitAbsent);
            AdvisorCounsel.AddChip(content, recruitAdvice, recruitAbsent);
            AdvisorCounsel.Speak(_bg, recruitAdvice, _state, "recruit");
            // FA 시장: 방출된 장수 목록과 영입 가능 여부.
            List<Officer> freeAgents = _state.FreeAgents();
            if (freeAgents.Count > 0)
            {
                AddInfoRow(content, L.Get("fa_market_title"));
                AddInfoRow(content, L.Get("fa_market_note"));
                foreach (Officer o in freeAgents)
                {
                    Officer capturedFa = o;
                    int faCost = _state.RecruitCostFor(
                        _state.PlayerFactionId, o);
                    int faChance = _state.RecruitChance(
                        _state.PlayerFactionId, o, faCost);
                    bool affordable =
                        _state.PlayerFaction.Gold >= faCost;
                    string grudgeTarget = _state.GrudgeFactionOf(o.id);
                    string faLabel = L.F("fa_row", L.Name(o),
                        L.StatLine(o), _state.MeritOf(o.id),
                        string.IsNullOrEmpty(grudgeTarget)
                            ? L.Get("strategist_none")
                            : _state.FactionName(grudgeTarget),
                        faCost,
                        faChance <= 0
                            ? L.Get("fa_unavailable_grudge")
                            : !affordable
                                ? L.Get("recruit_unavailable_gold")
                                : L.F("fa_available", faChance)) +
                        " · " + RecruitLocationText(o);
                    Button row = AddRow(content,
                        L.Get("recruit_action_prefix") + faLabel,
                        faChance > 0 && affordable
                            ? UiFactory.Accent : UiFactory.PanelLight,
                        () =>
                        {
                            string result = _state.TryRecruit(
                                _state.PlayerFactionId, capturedFa.id,
                                new System.Random());
                            if (result != null &&
                                _state.OfficerFaction.ContainsKey(
                                    capturedFa.id))
                            {
                                SoundManager.Ensure().PlaySfx("recruit");
                                UiPolish.Toast(_bg, result);
                            }
                            if (result != null)
                                DialogueScroll.ShowContext(_bg,
                                    _state.OfficerFaction.ContainsKey(
                                        capturedFa.id)
                                        ? "recruit_success"
                                        : "recruit_fail",
                                    capturedFa);
                            RefreshStatus();
                            RectTransform newContent = ShowRecruitPanel();
                            if (result == null && newContent != null)
                                AddInfoRow(newContent,
                                    L.Get("not_enough_gold"));
                            else if (result != null && newContent != null)
                                AddInfoRow(newContent, result);
                        }, 56f, capturedFa);
                    row.interactable = faChance > 0 && affordable;
                }
            }
            AddInfoRow(content, L.Get("free_officers_title"));
            List<Officer> free = _state.FreeOfficers();
            int shown = 0;
            foreach (Officer o in free)
            {
                if (_state.IsFreeAgent(o.id)) continue;
                if (shown++ >= 100) break;
                Officer captured = o;
                int cost = _state.RecruitCostFor(
                    _state.PlayerFactionId, o);
                int chance = _state.RecruitChance(
                    _state.PlayerFactionId, o, cost);
                bool affordable = _state.PlayerFaction.Gold >= cost;
                string label = L.Get("recruit_action_prefix") +
                    L.Name(o) + " (" + o.name_hanja + ") " +
                    L.StatLine(o) + " · " + RecruitLocationText(o) +
                    L.F("recruit_row_suffix", cost, chance) +
                    (affordable ? ""
                        : " · " + L.Get("recruit_unavailable_gold"));
                Button row = AddRow(content, AdvisorCounsel.Badge(
                        label, recruitAdvice, o.id),
                    affordable ? UiFactory.PanelLight
                               : UiFactory.Panel, () =>
                {
                    string result = _state.TryRecruit(
                        _state.PlayerFactionId, captured.id,
                        new System.Random());
                    if (result != null &&
                        _state.OfficerFaction.ContainsKey(captured.id))
                    {
                        SoundManager.Ensure().PlaySfx("recruit");
                        UiPolish.Toast(_bg, result);
                    }
                    if (result != null)
                        DialogueScroll.ShowContext(_bg,
                            _state.OfficerFaction.ContainsKey(captured.id)
                                ? "recruit_success" : "recruit_fail",
                            captured);
                    RefreshStatus();
                    RectTransform newContent = ShowRecruitPanel();
                    if (result == null && newContent != null)
                        AddInfoRow(newContent,
                            L.Get("not_enough_gold"));
                    else if (result != null && newContent != null)
                        AddInfoRow(newContent, result);
                }, 56f, captured);
                row.interactable = affordable;
            }
            if (shown == 0)
                AddInfoRow(content, L.Get("no_free_officers"));
        }

        private void ShowRaiseBannerTab(RectTransform content)
        {
            AddInfoRow(content, L.Get("raise_banner_note"));
            string bannerAbsent;
            CounselAdvice bannerAdvice =
                AdvisorCounsel.RaiseBanner(_state, out bannerAbsent);
            AdvisorCounsel.AddChip(content, bannerAdvice, bannerAbsent);
            AdvisorCounsel.Speak(_bg, bannerAdvice, _state,
                "raise_banner");
            // 거병 가능한 빈도시 중 가장 낮은 필요 사병 수 (기준 표시용)
            int minRequired = int.MaxValue;
            foreach (CityState cs in _state.Cities.Values)
                if (cs.OwnerFactionId == "Neutral")
                    minRequired = Math.Min(minRequired,
                        GameState.RaiseBannerRequiredPrivate(cs));
            int bannerShown = 0;
            foreach (Officer o in _state.FreeOfficers())
            {
                if (bannerShown >= 20) break;
                CityState target = _state.BestRaiseBannerCity(o.id);
                int privates = OfficerLife.PrivateTroopsOf(_state, o.id);
                if (target == null && privates <= 0) continue;
                bannerShown++;
                Officer capturedBanner = o;
                CityState capturedTarget = target;
                string bannerLabel = target != null
                    ? L.F("raise_banner_available_row", L.Name(o),
                        L.StatLine(o), privates,
                        GameState.RaiseBannerRequiredPrivate(target),
                        L.Name(target.Def),
                        GameState.MilitiaTroops(target),target.StoredRice)
                    : L.F("raise_banner_unavailable_row", L.Name(o),
                        L.StatLine(o), privates,
                        minRequired == int.MaxValue ? 0 : minRequired);
                Button row = AddRow(content, AdvisorCounsel.Badge(
                        bannerLabel, bannerAdvice, o.id),
                    target != null ? UiFactory.Accent
                                   : UiFactory.Panel, () =>
                    {
                        if (capturedTarget == null) return;
                        string result = _state.RaiseBanner(
                            capturedBanner.id, capturedTarget.Id,
                            new System.Random());
                        RefreshStatus();
                        RectTransform newContent = ShowRecruitPanel();
                        if (result != null && newContent != null)
                            AddInfoRow(newContent, result);
                    }, 56f, capturedBanner);
                row.interactable = target != null;
            }
            if (bannerShown == 0)
                AddInfoRow(content, L.Get("raise_banner_none"));
        }


        // ---------- 내정·병종 (유지보수 구독 / 병종 비율) ----------

        private void ShowManagement()
        {
            if (_state == null || _state.PlayerFaction == null ||
                !_state.PlayerCanDecideNation) return;
            FactionState faction = _state.PlayerFaction;
            RectTransform content = OpenPanel(L.Get("management_title") +
                " (" + L.Get("gold") + " " + faction.Gold + ")",
                CommandKind.Management);
            string managementAbsent;
            CounselAdvice managementAdvice =
                AdvisorCounsel.Management(_state, out managementAbsent);
            AdvisorCounsel.AddChip(content, managementAdvice,
                managementAbsent);
            AdvisorCounsel.Speak(_bg, managementAdvice, _state,
                "management");

            // 구독 토글 8종 (자동개간/자동상업 포함: 켜면 미니게임
            // 없이 자동 유지, 직접 할 때만 미니게임이 열립니다)
            string[] autoKeys = { "auto_scout", "auto_security",
                                  "auto_water", "auto_training",
                                  "auto_cultivation", "auto_search",
                                  "auto_spy", "auto_commerce" };
            bool[] autoOn = { faction.AutoScout, faction.AutoSecurity,
                              faction.AutoWater, faction.AutoTraining,
                              faction.AutoCultivation, faction.AutoSearch,
                              faction.AutoSpy, faction.AutoCommerce };
            for (int i = 0; i < autoKeys.Length; i++)
            {
                int captured = i;
                AddToggleRow(content, L.Get(autoKeys[i]), autoOn[i], on =>
                {
                    if (captured == 0) faction.AutoScout = on;
                    else if (captured == 1) faction.AutoSecurity = on;
                    else if (captured == 2) faction.AutoWater = on;
                    else if (captured == 3) faction.AutoTraining = on;
                    else if (captured == 4) faction.AutoCultivation = on;
                    else if (captured == 5) faction.AutoSearch = on;
                    else if (captured == 6) faction.AutoSpy = on;
                    else faction.AutoCommerce = on;
                    ShowManagement();
                });
            }
            AddInfoRow(content, L.Get("auto_cap_note"));
            AddInfoRow(content, L.F("auto_due",
                (int)EconomyUnits.EstimatedAutoDue(_state, faction),
                _state.CitiesOf(faction.Id).Count));
            if (faction.CavalryDiscount)
                AddInfoRow(content, L.Get("cavalry_discount_note"));

            // 첩자 정보 보고서 (유효 기간 내)
            AddInfoRow(content, L.Get("intel_title"));
            bool anyIntel = false;
            foreach (FactionState other in _state.Factions.Values)
            {
                if (other.Id == faction.Id || other.Id == "Neutral" ||
                    !other.Alive) continue;
                IntelReport report =
                    _state.BestIntel(faction.Id, other.Id);
                if (report == null) continue;
                anyIntel = true;
                AddInfoRow(content, L.F("intel_row",
                    L.Name(other.Def),
                    L.Get(GameState.IntelLevelKey(report.Level)),
                    report.ExpireTurn - _state.TurnCount));
                if (report.Level >= 4)
                    AddInfoRow(content, L.F("intel_treasury",
                        report.Gold, report.Rice));
                if (report.Level >= 3)
                    AddInfoRow(content, L.F("intel_alliances",
                        string.IsNullOrEmpty(report.AllianceIds)
                            ? L.Get("none")
                            : AllianceNames(report.AllianceIds)));
                if (report.Level >= 2)
                    AddInfoRow(content, L.F("intel_officers",
                        OfficerLocationNames(report.OfficerLocations)));
            }
            if (!anyIntel) AddInfoRow(content, L.Get("intel_none"));

            // 프리셋 버튼
            AddInfoRow(content, L.Get("unit_preset") + ": " +
                (faction.UnitPreset == "custom"
                    ? L.Get("preset_custom")
                    : L.Get("preset_" + faction.UnitPreset)));
            for (int i = 0; i < EconomyUnits.PresetIds.Length; i++)
            {
                string presetId = EconomyUnits.PresetIds[i];
                AddRow(content, AdvisorCounsel.Badge(
                    (faction.UnitPreset == presetId ? "● " : "○ ") +
                    L.Get(EconomyUnits.PresetKeys[i]),
                    managementAdvice, presetId),
                    faction.UnitPreset == presetId
                        ? UiFactory.Accent : UiFactory.PanelLight,
                    () =>
                    {
                        faction.UnitPreset = presetId;
                        faction.UnitRatios =
                            EconomyUnits.PresetRatios(presetId);
                        ShowManagement();
                    }, 44f);
            }

            // 병종 비율 슬라이더 (투자 비율 = 구성 비율)
            if (faction.UnitRatios == null ||
                faction.UnitRatios.Length != EconomyUnits.UnitCount)
                faction.UnitRatios =
                    EconomyUnits.PresetRatios(faction.UnitPreset);
            Text[] ratioLabels = new Text[EconomyUnits.UnitCount];
            Slider[] sliders = new Slider[EconomyUnits.UnitCount];
            for (int i = 0; i < EconomyUnits.UnitCount; i++)
            {
                int captured = i;
                AddSliderRow(content,
                    L.F("unit_ratio_row",
                        L.Get(EconomyUnits.UnitKeys[i]),
                        (int)(faction.UnitRatios[i] * 100f)),
                    faction.UnitRatios[i],
                    value =>
                    {
                        // 선택 병종을 바꾸고 나머지를 비례 조정해 합 100% 유지
                        float[] ratios = faction.UnitRatios;
                        float others = 0f;
                        for (int j = 0; j < ratios.Length; j++)
                            if (j != captured) others += ratios[j];
                        float rest = Math.Max(0f, 1f - value);
                        for (int j = 0; j < ratios.Length; j++)
                        {
                            if (j == captured) ratios[j] = value;
                            else ratios[j] = others > 0.001f
                                ? ratios[j] / others * rest
                                : rest / (ratios.Length - 1);
                        }
                        faction.UnitPreset = "custom";
                        for (int j = 0; j < ratios.Length; j++)
                        {
                            if (ratioLabels[j] != null)
                                ratioLabels[j].text = L.F("unit_ratio_row",
                                    L.Get(EconomyUnits.UnitKeys[j]),
                                    (int)(ratios[j] * 100f));
                            if (j != captured && sliders[j] != null)
                                sliders[j].SetValueWithoutNotify(ratios[j]);
                        }
                    },
                    out ratioLabels[i], out sliders[i]);
            }
            AddInfoRow(content, L.F("unit_due",
                (int)EconomyUnits.EstimatedUnitDue(_state, faction)));
            float[] effective = faction.EffectiveUnitRatios ??
                EconomyUnits.PresetRatios(faction.UnitPreset);
            string effectiveText = "";
            for (int i = 0; i < EconomyUnits.UnitCount; i++)
                effectiveText += (i > 0 ? " · " : "") +
                    L.Get(EconomyUnits.UnitKeys[i]) + " " +
                    (int)(effective[i] * 100f) + "%";
            AddInfoRow(content, L.F("unit_effective", effectiveText));

            // 전투용 배 비율 슬라이더 (투자 비율 = 수전 궁병 고지 강화)
            Text warshipLabel;
            Slider warshipSlider;
            AddSliderRow(content,
                L.F("warship_ratio_row",
                    (int)(faction.WarshipRatio * 100f)),
                faction.WarshipRatio,
                value =>
                {
                    faction.WarshipRatio = value;
                },
                out warshipLabel, out warshipSlider);
            // 슬라이더를 놓으면 패널을 새로 그려 예상 유지비를 갱신
            warshipSlider.onValueChanged.AddListener(value =>
            {
                if (warshipLabel != null)
                    warshipLabel.text = L.F("warship_ratio_row",
                        (int)(value * 100f));
            });
            AddInfoRow(content, L.F("warship_due",
                (int)EconomyUnits.EstimatedWarshipDue(_state, faction),
                (int)(faction.EffectiveWarshipRatio * 100f)));
            if (faction.NavalDiscount)
                AddInfoRow(content, L.Get("naval_discount_note"));
        }

        private string AllianceNames(string allianceIds)
        {
            var names = new List<string>();
            foreach (string id in allianceIds.Split(','))
                if (!string.IsNullOrEmpty(id))
                    names.Add(_state.FactionName(id));
            return names.Count > 0 ? string.Join(", ", names.ToArray())
                : L.Get("none");
        }

        private string OfficerLocationNames(string locations)
        {
            var names = new List<string>();
            foreach (string part in (locations ?? "").Split(';'))
            {
                string[] kv = part.Split('@');
                if (kv.Length != 2) continue;
                Officer o;
                City c;
                if (_state.Data.OfficerById.TryGetValue(kv[0], out o) &&
                    _state.Data.CityById.TryGetValue(kv[1], out c))
                    names.Add(L.Name(o) + "@" + L.Name(c));
                if (names.Count >= 12) break;
            }
            return names.Count > 0 ? string.Join(", ", names.ToArray())
                : L.Get("none");
        }

        private static void AddToggleRow(RectTransform content, string label,
            bool isOn, Action<bool> onChanged)
        {
            RectTransform row = UiFactory.CreatePanel(content, "ToggleRow",
                UiFactory.PanelLight);
            row.sizeDelta = new Vector2(0f, 44f);
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 44f;
            Toggle toggle = UiFactory.CreateToggle(row, "Toggle", label,
                isOn, on => { if (onChanged != null) onChanged(on); });
            UiFactory.SetRect(toggle.GetComponent<RectTransform>(),
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(12f, 0f), new Vector2(-12f, 0f), true);
        }

        private static void AddSliderRow(RectTransform content, string label,
            float value, Action<float> onChanged,
            out Text labelText, out Slider slider)
        {
            RectTransform row = UiFactory.CreatePanel(content, "SliderRow",
                UiFactory.PanelLight);
            row.sizeDelta = new Vector2(0f, 44f);
            LayoutElement layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 44f;
            labelText = UiFactory.CreateText(row, "Label", label, 17,
                UiFactory.TextMain);
            UiFactory.SetRect(labelText.rectTransform,
                new Vector2(0f, 0f), new Vector2(0.32f, 1f),
                new Vector2(12f, 0f), new Vector2(0f, 0f), true);
            slider = UiFactory.CreateSlider(row, "Slider", value,
                v => { if (onChanged != null) onChanged(v); });
            UiFactory.SetRect(slider.GetComponent<RectTransform>(),
                new Vector2(0.34f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0f, -13f), new Vector2(-16f, 13f), true);
        }

        // ---------- 외교 ----------

        private void ShowDiplomacy()
        {
            if (_state == null || _state.PlayerFaction == null ||
                !_state.PlayerCanDecideNation) return;
            FactionState faction = _state.PlayerFaction;
            RectTransform content = OpenPanel(L.Get("diplomacy_title") + " (" +
                L.Get("gold") + " " + faction.Gold + ")",
                CommandKind.Diplomacy);
            DialogueScroll.ShowContext(_bg, "diplomacy",
                _state.PlayerOfficer ?? _state.RulerOf(faction.Id));
            string diplomacyAbsent;
            CounselAdvice diplomacyAdvice =
                AdvisorCounsel.Diplomacy(_state, out diplomacyAbsent);
            AdvisorCounsel.AddChip(content, diplomacyAdvice,
                diplomacyAbsent);
            AdvisorCounsel.Speak(_bg, diplomacyAdvice, _state,
                "diplomacy_counsel");

            // 칭왕/칭제와 왕의 혼인 조정 권한
            AddInfoRow(content, L.F("title_status_row",
                _state.TitleName(faction.Id),
                _state.ProvinceCountOf(faction.Id),
                _state.CitiesOf(faction.Id).Count,
                _state.HasSealOrAbdication(faction.Id)
                    ? L.Get("title_seal_yes")
                    : L.Get("title_seal_no"),
                faction.DiplomaticTrust));
            {
                Officer rulerNow = _state.RulerOf(faction.Id);
                AddInfoRow(content, L.F("national_trust_row",
                    _state.NationalTrustOf(faction.Id),
                    rulerNow != null ? _state.TrustOf(rulerNow.id) : 60,
                    rulerNow != null
                        ? _state.BetrayalsOf(rulerNow.id) : 0));
            }
            if (_state.CanClaimKing(faction.Id) ||
                _state.CanClaimEmperor(faction.Id))
            {
                string titleAbsent;
                CounselAdvice titleAdvice = AdvisorCounsel.Title(
                    _state, _state.CanClaimEmperor(faction.Id),
                    out titleAbsent);
                AdvisorCounsel.AddChip(content, titleAdvice, titleAbsent);
                AdvisorCounsel.Speak(_bg, titleAdvice, _state, "title");
                _titleAdvice = titleAdvice;
            }
            if (_state.CanClaimKing(faction.Id))
                AddRow(content, AdvisorCounsel.Badge(
                    L.Get("claim_king_button"), _titleAdvice, "claim"),
                    UiFactory.Accent, () =>
                    {
                        _state.ClaimKing(faction.Id);
                        RefreshStatus();
                        ShowDiplomacy();
                    }, 44f);
            if (_state.CanClaimEmperor(faction.Id))
                AddRow(content, AdvisorCounsel.Badge(
                    L.Get("claim_emperor_button"), _titleAdvice, "claim"),
                    UiFactory.Accent, () =>
                    {
                        _state.ClaimEmperor(faction.Id);
                        RefreshStatus();
                        ShowDiplomacy();
                    }, 44f);
            if (faction.TitleRank >= 1)
            {
                AddInfoRow(content, L.Get("king_marriage_title"));
                Officer ruler = _state.RulerOf(faction.Id);
                foreach (Officer woman in
                         MarriageSystem.UnmarriedFemaleOfficers(
                             _state, faction.Id))
                {
                    Officer capturedWoman = woman;
                    AddRow(content, L.F("king_concubine_button",
                        L.Name(woman)), UiFactory.PanelLight, () =>
                        {
                            MarriageSystem.KingArrangeMarriage(
                                _state, capturedWoman.id, ruler.id,
                                "secondary", new System.Random());
                            ShowDiplomacy();
                        }, 40f, capturedWoman);
                    // 가장 공적 높은 미혼 남성 장수와 혼인
                    Officer groom = null;
                    foreach (KeyValuePair<string, string> kv in
                             _state.OfficerFaction)
                    {
                        if (kv.Value != faction.Id ||
                            MarriageSystem.IsFemaleOfficer(kv.Key) ||
                            kv.Key == ruler.id) continue;
                        if (groom == null ||
                            _state.MeritOf(kv.Key) >
                            _state.MeritOf(groom.id))
                        {
                            Officer cand;
                            if (_state.Data.OfficerById.TryGetValue(
                                    kv.Key, out cand))
                                groom = cand;
                        }
                    }
                    if (groom != null)
                    {
                        Officer capturedGroom = groom;
                        AddRow(content, L.F("king_marriage_button",
                            L.Name(woman), L.Name(groom)),
                            UiFactory.PanelLight, () =>
                            {
                                MarriageSystem.KingArrangeMarriage(
                                    _state, capturedWoman.id,
                                    capturedGroom.id, "primary",
                                    new System.Random());
                                ShowDiplomacy();
                            }, 40f, capturedWoman);
                    }
                }
                foreach (SpouseRecord spouse in
                         new System.Collections.Generic.List<
                             SpouseRecord>(_state.OfficerSpouses))
                {
                    string holderFaction;
                    if (!_state.OfficerFaction.TryGetValue(
                            spouse.HolderOfficerId,
                            out holderFaction) ||
                        holderFaction != faction.Id)
                        continue;
                    SpouseRecord capturedSpouse = spouse;
                    Officer holder;
                    _state.Data.OfficerById.TryGetValue(
                        spouse.HolderOfficerId, out holder);
                    AddRow(content, L.F("king_divorce_button",
                        holder != null ? L.Name(holder) : "",
                        MarriageSystem.SpouseDisplayName(
                            _state, spouse)),
                        UiFactory.PanelLight, () =>
                        {
                            MarriageSystem.KingDivorce(_state,
                                capturedSpouse, new System.Random());
                            ShowDiplomacy();
                        }, 40f);
                }
            }
            // 군사/모사 등록: 지력 높은 장수를 등록하면 자동 운영과
            // 외교 상황 관리가 편해집니다.
            AddInfoRow(content, L.Get("strategist_title"));
            Officer strategist = DiplomacyAdvisor.OfficerById(_state,
                faction.StrategistOfficerId);
            List<Officer> advisors = DiplomacyAdvisor.Advisors(_state, faction);
            string advisorNames = advisors.Count == 0
                ? L.Get("strategist_none")
                : string.Join(", ", advisors.ConvertAll(
                    o => L.Name(o)).ToArray());
            AddInfoRow(content, L.F("strategist_row",
                strategist != null ? L.Name(strategist)
                                   : L.Get("strategist_none"),
                advisorNames,
                (int)DiplomacyAdvisor.AdvisorScore(_state, faction),
                DiplomacyAdvisor.AdvisorAutoBonus(_state, faction.Id)
                    .ToString("0.0")));
            // 군사 부재 시 공적순 대행 상태와 사유 표시
            string absenceKey =
                DiplomacyAdvisor.StrategistAbsenceReasonKey(_state, faction);
            if (absenceKey != null && strategist != null)
            {
                Officer acting =
                    DiplomacyAdvisor.ActingStrategist(_state, faction);
                AddInfoRow(content, acting != null
                    ? L.F("strategist_acting_row", L.Name(strategist),
                        L.Get(absenceKey), L.Name(acting),
                        _state.MeritOf(acting.id),
                        _state.EffectiveIntelligence(acting))
                    : L.F("strategist_absent_row", L.Name(strategist),
                        L.Get(absenceKey)));
            }
            // 방출: 원한을 품고 다른 세력으로 의탁합니다.
            if (strategist != null &&
                DiplomacyAdvisor.Strategist(_state, faction) != null)
            {
                Officer capturedStrategist = strategist;
                AddRow(content, L.F("expel_strategist_button",
                    L.Name(capturedStrategist)),
                    UiFactory.PanelLight, () =>
                    {
                        DiplomacyAdvisor.ExpelOfficer(_state, faction,
                            capturedStrategist.id, new System.Random());
                        RefreshStatus();
                        ShowDiplomacy();
                    }, 40f, capturedStrategist);
            }
            foreach (Officer advisor in advisors)
            {
                Officer capturedAdvisor = advisor;
                AddRow(content, L.F("expel_advisor_button",
                    L.Name(capturedAdvisor),
                    _state.EffectiveIntelligence(capturedAdvisor),
                    _state.MeritOf(capturedAdvisor.id)),
                    UiFactory.PanelLight, () =>
                    {
                        DiplomacyAdvisor.ExpelOfficer(_state, faction,
                            capturedAdvisor.id, new System.Random());
                        RefreshStatus();
                        ShowDiplomacy();
                    }, 40f, capturedAdvisor);
            }
            Officer recommended =
                DiplomacyAdvisor.RecommendedStrategist(_state, faction);
            if (recommended != null)
                AddInfoRow(content, L.F("strategist_recommend",
                    L.Name(recommended),
                    _state.EffectiveIntelligence(recommended)));
            AddInfoRow(content, L.Get("advisor_note"));
            List<Officer> candidates =
                DiplomacyAdvisor.Candidates(_state, faction, 8);
            AddRow(content, L.F("strategist_button",
                strategist != null ? L.Name(strategist)
                                   : L.Get("strategist_none")),
                UiFactory.PanelLight, () =>
                {
                    // 추천 순 후보 + 없음 순환
                    List<string> options = new List<string> { "" };
                    foreach (Officer o in candidates) options.Add(o.id);
                    int idx = options.IndexOf(
                        faction.StrategistOfficerId ?? "");
                    faction.StrategistOfficerId =
                        options[(idx + 1) % options.Count];
                    if (faction.AdvisorOfficerIds != null)
                        faction.AdvisorOfficerIds.Remove(
                            faction.StrategistOfficerId);
                    ShowDiplomacy();
                }, 44f);
            foreach (Officer candidate in candidates)
            {
                Officer capturedOfficer = candidate;
                bool isAdvisor = faction.AdvisorOfficerIds != null &&
                    faction.AdvisorOfficerIds.Contains(candidate.id);
                AddRow(content, L.F("advisor_button",
                    isAdvisor ? "●" : "○", L.Name(candidate),
                    _state.EffectiveIntelligence(candidate),
                    _state.MeritOf(candidate.id)),
                    isAdvisor ? UiFactory.Accent : UiFactory.PanelLight, () =>
                    {
                        if (faction.AdvisorOfficerIds == null)
                            faction.AdvisorOfficerIds = new List<string>();
                        if (faction.AdvisorOfficerIds.Contains(
                                capturedOfficer.id))
                            faction.AdvisorOfficerIds.Remove(
                                capturedOfficer.id);
                        else if (faction.AdvisorOfficerIds.Count <
                                 DiplomacyAdvisor.MaxAdvisors &&
                                 capturedOfficer.id !=
                                     faction.StrategistOfficerId)
                            faction.AdvisorOfficerIds.Add(capturedOfficer.id);
                        ShowDiplomacy();
                    }, 40f, capturedOfficer);
            }
            AddRow(content, L.Get("advisor_placement_button"),
                UiFactory.PanelLight, () =>
                {
                    DiplomacyAdvisor.ApplyPlacementSuggestions(_state,
                        faction);
                    ShowDiplomacy();
                }, 44f);

            // 외교 상황: 전쟁/적대 국경/다면전 위험과 군사 제안
            int wars = DiplomacyAdvisor.WarCount(_state, faction.Id);
            AddInfoRow(content, L.F("diplomacy_situation", wars,
                DiplomacyAdvisor.HostileNeighborCount(_state, faction.Id),
                DiplomacyAdvisor.MultiFrontRisk(_state, faction.Id)));
            if (wars >= 2 ||
                DiplomacyAdvisor.HostileNeighborCount(_state, faction.Id) >= 3)
                AddInfoRow(content, L.Get("diplomacy_multifront_warn"));
            List<DiplomacyRecommendation> recs =
                DiplomacyAdvisor.Recommendations(_state, faction.Id);
            if (recs.Count > 0)
            {
                AddInfoRow(content, L.Get("advisor_recommendations"));
                foreach (DiplomacyRecommendation rec in recs)
                {
                    DiplomacyRecommendation capturedRec = rec;
                    string actionName = rec.IsGift
                        ? L.Get("recommendation_gift")
                        : L.Get(rec.Kind == DiplomacyKind.Alliance
                            ? "diplomacy_kind_alliance"
                            : rec.Kind == DiplomacyKind.NonAggression
                                ? "diplomacy_kind_nonaggression"
                                : "diplomacy_kind_peace");
                    AddRow(content, AdvisorCounsel.Badge(
                        L.F("recommendation_row",
                        _state.FactionName(rec.TargetFactionId), actionName,
                        L.Get(rec.ReasonKey), rec.Chance),
                        diplomacyAdvice, rec.TargetFactionId),
                        UiFactory.Accent, () =>
                        {
                            if (capturedRec.IsGift)
                                _state.SendGift(faction.Id,
                                    capturedRec.TargetFactionId);
                            else
                                _state.ProposeDiplomacy(faction.Id,
                                    capturedRec.TargetFactionId,
                                    capturedRec.Kind, new System.Random());
                            RefreshStatus();
                            ShowDiplomacy();
                        }, 48f);
                }
            }

            foreach (FactionState other in _state.Factions.Values)
            {
                if (other.Id == _state.PlayerFactionId || other.Id == "Neutral" ||
                    !other.Alive) continue;
                FactionState captured = other;
                int relation = _state.GetRelation(_state.PlayerFactionId, other.Id);
                string stateSuffix = "";
                if (DiplomacyAdvisor.AtWar(_state, faction.Id, other.Id))
                    stateSuffix += L.Get("diplomacy_state_war");
                int naMonths = DiplomacyAdvisor.NonAggressionMonthsLeft(
                    _state, faction.Id, other.Id);
                if (naMonths > 0)
                    stateSuffix += L.F("diplomacy_state_nonaggression",
                        naMonths);
                string label = L.F("diplomacy_row", L.Name(other.Def),
                    _state.CitiesOf(other.Id).Count,
                    _state.RelationLabel(_state.PlayerFactionId, other.Id),
                    relation) + stateSuffix;
                AddInfoRow(content, label);
                AddInfoRow(content, L.F("diplomacy_threat_row",
                    DiplomacyAdvisor.ThreatScore(_state, faction.Id,
                        other.Id),
                    DiplomacyAdvisor.Goodwill(_state, faction.Id, other.Id)));
                {
                    Officer otherRuler = _state.RulerOf(other.Id);
                    AddInfoRow(content, L.F("diplomacy_trust_row",
                        _state.NationalTrustOf(other.Id),
                        otherRuler != null ? L.Name(otherRuler) : "-",
                        otherRuler != null
                            ? _state.TrustOf(otherRuler.id) : 60,
                        _state.PlunderChance(otherRuler, null)));
                }
                // 성공률 요인 표시 (동맹/불가침/강화 중 가능한 것)
                DiplomacyKind[] kinds = { DiplomacyKind.Alliance,
                    DiplomacyKind.NonAggression, DiplomacyKind.Peace };
                foreach (DiplomacyKind kind in kinds)
                {
                    DiplomacyFactors f = DiplomacyAdvisor.Evaluate(_state,
                        faction.Id, other.Id, kind);
                    if (f.BlockedKey == "diplomacy_blocked_allied" ||
                        f.BlockedKey == "diplomacy_blocked_covered" ||
                        f.BlockedKey == "diplomacy_blocked_no_war")
                        continue;
                    string kindName = L.Get(kind == DiplomacyKind.Alliance
                        ? "diplomacy_kind_alliance"
                        : kind == DiplomacyKind.NonAggression
                            ? "diplomacy_kind_nonaggression"
                            : "diplomacy_kind_peace");
                    AddInfoRow(content, L.F("diplomacy_factors", kindName,
                        f.Chance, f.Base, f.Relation, f.Envoy, f.Advisor,
                        f.CommonEnemy, f.TheirMultiFront, f.OurMultiFront,
                        f.Goodwill, f.PowerBalance, f.Border, f.Trust,
                        f.Conflict));
                }
                // ---- 조건 걸고 제안: 돈·쌀·명품·혼인 ----
                {
                    GameState.DiplomacyOfferTerms offer;
                    if (!_offerTerms.TryGetValue(other.Id, out offer))
                    {
                        offer = new GameState.DiplomacyOfferTerms();
                        _offerTerms[other.Id] = offer;
                    }
                    DiplomacyKind offerKind;
                    if (!_offerKind.TryGetValue(other.Id, out offerKind))
                        offerKind = DiplomacyAdvisor.AtWar(_state,
                            faction.Id, other.Id)
                            ? DiplomacyKind.Peace
                            : DiplomacyKind.Alliance;
                    string offerKindName = offerKind ==
                            DiplomacyKind.Alliance ? "동맹"
                        : offerKind == DiplomacyKind.NonAggression
                            ? "불가침" : "강화";
                    // 조건을 바꿀 때마다 자문 갱신
                    string offerAbsent;
                    CounselAdvice offerAdvice =
                        AdvisorCounsel.DiplomacyOffer(_state, other.Id,
                            offerKind, offer, out offerAbsent);
                    AdvisorCounsel.AddChip(content, offerAdvice,
                        offerAbsent);
                    AdvisorCounsel.Speak(_bg, offerAdvice, _state,
                        "offer_" + other.Id);
                    AddRow(content, "제안 종류: " + offerKindName +
                        " (눌러서 변경)", UiFactory.PanelLight, () =>
                    {
                        _offerKind[captured.Id] =
                            offerKind == DiplomacyKind.Alliance
                                ? DiplomacyKind.NonAggression
                                : offerKind ==
                                    DiplomacyKind.NonAggression
                                    ? DiplomacyKind.Peace
                                    : DiplomacyKind.Alliance;
                        ShowDiplomacy();
                    }, 40f);
                    int[] goldSteps = { 0, 200, 500, 1000, 2000, 3000 };
                    AddRow(content, "조건 자금: " + offer.Gold +
                        " (보유 " + faction.Gold + ", 눌러서 변경)",
                        UiFactory.PanelLight, () =>
                    {
                        int idx = Array.IndexOf(goldSteps, offer.Gold);
                        offer.Gold =
                            goldSteps[(idx + 1) % goldSteps.Length];
                        ShowDiplomacy();
                    }, 40f);
                    int[] riceSteps = { 0, 1000, 3000, 6000, 10000 };
                    AddRow(content, "조건 쌀: " + offer.Rice +
                        "석 (비축 약 " +
                        _state.RiceStockOf(faction.Id) +
                        ", 눌러서 변경)", UiFactory.PanelLight, () =>
                    {
                        int idx = Array.IndexOf(riceSteps, offer.Rice);
                        offer.Rice =
                            riceSteps[(idx + 1) % riceSteps.Length];
                        ShowDiplomacy();
                    }, 40f);
                    Officer offerRuler = _state.RulerOf(faction.Id);
                    var rulerItems = offerRuler != null
                        ? OfficerLife.ItemsOf(_state, offerRuler.id)
                        : new List<ItemDef>();
                    string itemLabel = "조건 명품: 없음";
                    if (!string.IsNullOrEmpty(offer.ItemId))
                    {
                        ItemDef chosen =
                            OfficerLife.ItemById(offer.ItemId);
                        itemLabel = "조건 명품: " +
                            (chosen != null ? chosen.Name : offer.ItemId);
                    }
                    AddRow(content, itemLabel + " (눌러서 변경)",
                        UiFactory.PanelLight, () =>
                    {
                        var options = new List<string> { "" };
                        foreach (ItemDef item in rulerItems)
                            options.Add(item.Id);
                        int idx = options.IndexOf(offer.ItemId ?? "");
                        offer.ItemId =
                            options[(idx + 1) % options.Count];
                        ShowDiplomacy();
                    }, 40f);
                    var brides = MarriageSystem
                        .UnmarriedFemaleOfficers(_state, faction.Id);
                    string marriageLabel = offer.Marriage == 1
                        ? "조건 혼인: 첩(측실)"
                        : offer.Marriage == 2 ? "조건 혼인: 딸(정실)"
                        : "조건 혼인: 없음";
                    if (brides.Count > 0 && offer.Marriage > 0)
                        marriageLabel += " · " + L.Name(brides[0]);
                    AddRow(content, marriageLabel + " (눌러서 변경)",
                        UiFactory.PanelLight, () =>
                    {
                        offer.Marriage = (offer.Marriage + 1) % 3;
                        ShowDiplomacy();
                    }, 40f);
                    GameState.DiplomacyOfferTerms capturedOffer = offer;
                    DiplomacyKind capturedKind = offerKind;
                    AddRow(content, AdvisorCounsel.Badge(
                        "조건 걸고 " + offerKindName + " 제안하기",
                        offerAdvice, "offer_ok"), UiFactory.Accent, () =>
                    {
                        _state.ProposeDiplomacyWithOffer(faction.Id,
                            captured.Id, capturedKind, capturedOffer,
                            new System.Random());
                        RefreshStatus();
                        ShowDiplomacy();
                    }, 48f);
                }
                if (!_state.AreAllied(_state.PlayerFactionId,
                        other.Id) &&
                    !DiplomacyAdvisor.AtWar(_state, faction.Id,
                        other.Id) &&
                    MarriageSystem.UnmarriedFemaleOfficers(
                        _state, faction.Id).Count > 0)
                {
                    AddRow(content, L.F(
                        "propose_marriage_alliance_button",
                        L.Name(MarriageSystem
                            .UnmarriedFemaleOfficers(
                                _state, faction.Id)[0])),
                        UiFactory.PanelLight, () =>
                        {
                            MarriageSystem.ProposeMarriageAlliance(
                                _state, faction.Id, captured.Id,
                                new System.Random());
                            RefreshStatus();
                            ShowDiplomacy();
                        }, 44f);
                }
                // 계략 이혼: 상대 세력의 혼인(혼인동맹 포함)을
                // 거짓 정보로 파탄 냅니다.
                foreach (SpouseRecord spouse in
                         new System.Collections.Generic.List<
                             SpouseRecord>(_state.OfficerSpouses))
                {
                    string holderFaction;
                    if (!_state.OfficerFaction.TryGetValue(
                            spouse.HolderOfficerId,
                            out holderFaction) ||
                        holderFaction != other.Id)
                        continue;
                    SpouseRecord capturedSpouse = spouse;
                    AddRow(content, L.F("plot_divorce_button",
                        MarriageSystem.SpouseDisplayName(
                            _state, spouse)),
                        UiFactory.PanelLight, () =>
                        {
                            MarriageSystem.PlotDivorce(_state,
                                faction.Id, capturedSpouse,
                                new System.Random());
                            RefreshStatus();
                            ShowDiplomacy();
                        }, 40f);
                    break;
                }
                AddRow(content, L.F("gift_button", GameState.GiftCost),
                    UiFactory.PanelLight, () =>
                {
                    _state.SendGift(_state.PlayerFactionId, captured.Id);
                    RefreshStatus();
                    ShowDiplomacy();
                }, 44f);
                if (_state.AreAllied(_state.PlayerFactionId, other.Id))
                {
                    AddRow(content, L.F("break_alliance_button_months",
                        _state.AllianceMonthsLeft(
                            _state.PlayerFactionId, other.Id)),
                        UiFactory.PanelLight,
                        () =>
                        {
                            _state.BreakAlliance(_state.PlayerFactionId, captured.Id);
                            ShowDiplomacy();
                        }, 44f);
                }
                else
                {
                    if (DiplomacyAdvisor.AtWar(_state, faction.Id, other.Id))
                    {
                        AddRow(content, L.Get("propose_peace_button"),
                            UiFactory.Accent, () =>
                            {
                                _state.ProposeDiplomacy(faction.Id,
                                    captured.Id, DiplomacyKind.Peace,
                                    new System.Random());
                                ShowDiplomacy();
                            }, 44f);
                    }
                    else
                    {
                        DiplomacyFactors allianceF =
                            DiplomacyAdvisor.Evaluate(_state, faction.Id,
                                other.Id, DiplomacyKind.Alliance);
                        AddRow(content, L.F("propose_alliance_button2",
                            allianceF.RequiredRelation),
                            UiFactory.PanelLight, () =>
                            {
                                _state.ProposeDiplomacy(faction.Id,
                                    captured.Id, DiplomacyKind.Alliance,
                                    new System.Random());
                                ShowDiplomacy();
                            }, 44f);
                        if (!DiplomacyAdvisor.HasNonAggression(_state,
                                faction.Id, other.Id))
                            AddRow(content,
                                L.Get("propose_nonaggression_button"),
                                UiFactory.PanelLight, () =>
                                {
                                    _state.ProposeDiplomacy(faction.Id,
                                        captured.Id,
                                        DiplomacyKind.NonAggression,
                                        new System.Random());
                                    ShowDiplomacy();
                                }, 44f);
                    }
                }
            }
        }

        // ---------- 기록 ----------

        private void ShowLog()
        {
            if (_state == null) return;
            RectTransform content = OpenPanel(L.Get("log_title"));
            for (int i = _state.Log.Count - 1; i >= 0; i--)
                AddInfoRow(content, _state.Log[i]);
        }

        // ---------- 결과 ----------

        private void ShowResult()
        {
            if (_state == null) return;
            _resultShown = true;
            RectTransform content = OpenPanel(_state.PlayerWon ? L.Get("victory") : L.Get("defeat"));
            AddInfoRow(content, _state.ResultText);
            AddInfoRow(content, L.F("result_duration", _state.ElapsedText(),
                _state.TurnCount));
            AddInfoRow(content, L.F("result_final",
                _state.CitiesOf(_state.PlayerFactionId).Count,
                _state.OfficerCountOf(_state.PlayerFactionId),
                _state.TotalTroopsOf(_state.PlayerFactionId)));
            AddRow(content, L.Get("restart"), UiFactory.Accent, () =>
            {
                ClosePanel();
                _state = null;
                ShowTitle(_bg);
            }, 60f);
        }

        // ---------- 설정 / 도움말 / 뒤로가기 ----------

        private void ShowSettings()
        {
            _overlayRoot = SettingsView.Show(_bg, () => _overlayRoot = null,
                RebuildForLanguage);
        }

        private void ShowHelp()
        {
            _overlayRoot = HelpView.Show(_bg, () => _overlayRoot = null);
        }

        /// <summary>언어 변경 시 화면 전체를 새 언어로 다시 만듭니다. 게임 상태는 유지.</summary>
        private void RebuildForLanguage()
        {
            _overlayRoot = null;
            _eventPanelOpen = false;
            if (_canvasRoot != null) Destroy(_canvasRoot);
            _canvasRoot = null;
            _panelRoot = null;
            _selectRoot = null;
            Build(_data);
            if (_state != null)
            {
                if (_selectRoot != null) Destroy(_selectRoot.gameObject);
                _selectRoot = null;
                _mapView.SetGameState(_state, RefreshStatus);
                if (_officerView != null) _officerView.SetGameState(_state);
                ShowTab(false);
                RefreshStatus();
            }
        }

        private RectTransform _titleRoot;

        private void ConfirmExit()
        {
            var shade = UiFactory.CreateFullPanel(_titleRoot, "ExitPrompt", new Color(0,0,0,.72f));
            _overlayRoot = shade;
            var box = UiFactory.CreatePanel(shade, "Dialog", UiFactory.Panel);
            box.sizeDelta = new Vector2(480, 208);
            var question = UiFactory.CreateText(box, "Question",
                L.IsEnglish ? "Quit the game?" : "게임을 종료하시겠습니까?",
                25, UiFactory.Accent, TextAnchor.MiddleCenter);
            question.rectTransform.sizeDelta = new Vector2(460, 76);
            question.rectTransform.anchoredPosition = new Vector2(0, 43);
            void Choice(string name, string text, float x, Color color, UnityEngine.Events.UnityAction select)
            {
                var button = UiFactory.CreateButton(box, name, text, 21, color, select);
                var rect = (RectTransform)button.transform;
                rect.sizeDelta = new Vector2(188, 62);
                rect.anchoredPosition = new Vector2(x, -44);
            }
            Choice("Yes", L.IsEnglish ? "Yes" : "예", -104, new Color(.55f,.21f,.15f), () => Application.Quit());
            Choice("No", L.IsEnglish ? "No" : "아니요", 104, new Color(.16f,.32f,.36f), () =>
            {
                Destroy(shade.gameObject);
                _overlayRoot = null;
            });
        }

        private LuoyangView cell;
        private RectTransform battleHeaderShield;
        private void Update()
        {
            if(_state!=null && _personalChip && _personalChip.gameObject.activeInHierarchy &&
                _personalNums!=null && _state.PlayerFaction!=null){
                string owner=_state.PlayerOfficer?.id??_state.PlayerFaction.RulerOfficerId;
                if(!string.IsNullOrEmpty(owner)&&_personalNums[0]!=_state.PersonalGoldOf(owner))
                    RefreshPersonalFunds();
            }
            bool locked=BattleMapOverlay.Showing || (_mapView && _mapView.InTransit);
            if(battleHeaderShield && battleHeaderShield.gameObject.activeSelf!=locked)
                battleHeaderShield.gameObject.SetActive(locked);
            if(locked){
                if(_mapView && _mapView.InTransit && _statusText && _state!=null)
                    _statusText.text=L.YearMonthText(_state.Year,_state.Month)+" "+_mapView.TravelDate+"일";
                return;
            }
            if (_state!=null && _state.InCustody && _selectRoot==null)
            {
                if (!cell || !cell.isActiveAndEnabled)
                {
                    if(_mapView) _mapView.LeaveCity();
                    cell=LuoyangView.OpenCell(_bg,_state,EndTurn,()=>{
                        if(_mapView)_mapView.RefreshColors();
                        RefreshStatus();
                    });
                }
                return;
            }
            if(cell && cell.isActiveAndEnabled)cell.CloseView();
            // ESC(PC)와 안드로이드 뒤로가기는 같은 키로 들어옵니다.
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            HandleBack();
        }

        private void HandleBack()
        {
            // 미니게임/모달 뒤로 버튼이 ESC를 처리합니다 (타이틀로 튀지 않게)
            if (UiFactory.HasModalBack || BattleMapOverlay.Showing) return;
            if (_overlayRoot != null)
            {
                Destroy(_overlayRoot.gameObject);
                _overlayRoot = null;
                return;
            }
            if (_panelRoot != null) { ClosePanel(); return; }
            if (_titleRoot && _selectRoot == _titleRoot) ConfirmExit();
            else if (!_selectRoot) ShowTitle(_bg);
        }

        public static void ShowMessage(string message)
        {
            Canvas canvas = UiFactory.CreateCanvas();
            RectTransform bg = UiFactory.CreateFullPanel(canvas.transform, "Background",
                UiFactory.Bg);
            Text text = UiFactory.CreateText(bg, "Message", message, 22,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.Stretch(text.rectTransform);
        }
    }
}
