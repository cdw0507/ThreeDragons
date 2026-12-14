using System;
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
        private MapView _mapView;
        private GameState _state;

        public void Build(GameData data)
        {
            _data = data;
            Canvas canvas = UiFactory.CreateCanvas();
            RectTransform bg = UiFactory.CreateFullPanel(canvas.transform, "Background",
                UiFactory.Bg);

            Text title = UiFactory.CreateText(bg, "Title", "ThreeDragons", 26,
                UiFactory.Accent);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -8f), new Vector2(220f, 40f));

            _officerTab = UiFactory.CreateButton(bg, "TabOfficers", "장수", 20,
                UiFactory.PanelLight, () => ShowTab(true));
            UiFactory.SetRect(_officerTab.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(244f, -8f),
                new Vector2(100f, 44f));

            _mapTab = UiFactory.CreateButton(bg, "TabMap", "지도", 20,
                UiFactory.PanelLight, () => ShowTab(false));
            UiFactory.SetRect(_mapTab.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(352f, -8f),
                new Vector2(100f, 44f));

            _statusText = UiFactory.CreateText(bg, "Status",
                "장수 " + data.Officers.Count + "명 · 도시 " + data.Cities.Count + "개",
                16, UiFactory.TextSub, TextAnchor.MiddleRight);
            UiFactory.SetRect(_statusText.rectTransform, new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(-170f, -14f), new Vector2(560f, 32f));

            Button endTurn = UiFactory.CreateButton(bg, "EndTurn", "턴 종료", 19,
                UiFactory.Accent, EndTurn);
            UiFactory.SetRect(endTurn.GetComponent<RectTransform>(),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -8f),
                new Vector2(130f, 44f));

            _officerRoot = CreateContentRoot(bg, "OfficerScreen");
            OfficerListView officerView = _officerRoot.gameObject.AddComponent<OfficerListView>();
            officerView.Build(_officerRoot, data);

            _mapRoot = CreateContentRoot(bg, "MapScreen");
            MapView mapView = _mapRoot.gameObject.AddComponent<MapView>();
            _mapView = mapView.Build(_mapRoot, data);

            ShowTab(false);
            ShowScenarioSelect(bg);
        }

        private static RectTransform CreateContentRoot(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = new Vector2(0f, -60f);
            return rt;
        }

        private void ShowTab(bool officers)
        {
            _officerRoot.gameObject.SetActive(officers);
            _mapRoot.gameObject.SetActive(!officers);
            _officerTab.GetComponent<Image>().color =
                officers ? UiFactory.Accent : UiFactory.PanelLight;
            _mapTab.GetComponent<Image>().color =
                officers ? UiFactory.PanelLight : UiFactory.Accent;
        }

        // ---------- 시나리오 / 세력 선택 ----------

        private void ShowScenarioSelect(RectTransform bg)
        {
            _selectRoot = UiFactory.CreateFullPanel(bg, "ScenarioSelect",
                new Color(0.07f, 0.07f, 0.09f, 0.97f));

            Text title = UiFactory.CreateText(_selectRoot, "SelectTitle",
                "시나리오를 선택하세요", 34, UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(700f, 50f));
            title.rectTransform.pivot = new Vector2(0.5f, 1f);

            float y = -170f;
            foreach (Scenario scenario in _data.Scenarios)
            {
                Scenario captured = scenario;
                Button b = UiFactory.CreateButton(_selectRoot, "Scenario_" + scenario.id,
                    scenario.year + "년 " + scenario.name_ko + "\n" + scenario.description_ko,
                    20, UiFactory.PanelLight, () => ShowFactionSelect(captured));
                RectTransform rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(760f, 92f);
                y -= 112f;
            }
        }

        private void ShowFactionSelect(Scenario scenario)
        {
            foreach (Transform child in _selectRoot)
                Destroy(child.gameObject);

            Text title = UiFactory.CreateText(_selectRoot, "SelectTitle",
                scenario.year + "년 " + scenario.name_ko + " — 세력을 선택하세요",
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
                    ? ruler.name_ko : "군주 미정";
                Color color;
                if (!ColorUtility.TryParseHtmlString(def.color, out color))
                    color = UiFactory.PanelLight;
                color = Color.Lerp(color, UiFactory.Panel, 0.45f);

                ScenarioFaction captured = def;
                Button b = UiFactory.CreateButton(content, "Faction_" + def.id,
                    def.name_ko + " (" + rulerName + ") · 도시 " + cityCount + "개",
                    20, color, () => StartGame(scenario, captured.id));
                b.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 52f);
                LayoutElement layout = b.gameObject.AddComponent<LayoutElement>();
                layout.preferredHeight = 52f;
            }
        }

        private void StartGame(Scenario scenario, string factionId)
        {
            _state = GameState.Create(_data, scenario, factionId);
            if (_selectRoot != null) Destroy(_selectRoot.gameObject);
            _mapView.SetGameState(_state, RefreshStatus);
            ShowTab(false);
            RefreshStatus();
        }

        private void EndTurn()
        {
            if (_state == null) return;
            TurnEngine.EndTurn(_state, new System.Random());
            _mapView.RefreshColors();
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (_state == null) return;
            FactionState me = _state.PlayerFaction;
            _statusText.text =
                _state.Year + "년 " + _state.Month + "월 · " + me.Def.name_ko +
                " · 도시 " + _state.CitiesOf(me.Id).Count +
                " · 장수 " + _state.OfficerCountOf(me.Id) +
                " · 병력 " + _state.TotalTroopsOf(me.Id) +
                " · 자금 " + me.Gold;
            _statusText.color = UiFactory.TextMain;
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
