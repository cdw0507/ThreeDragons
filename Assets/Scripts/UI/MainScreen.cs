using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>상단 전환 버튼(장수/지도)과 두 화면을 담는 메인 화면.</summary>
    public class MainScreen : MonoBehaviour
    {
        private RectTransform _officerRoot;
        private RectTransform _mapRoot;
        private Button _officerTab;
        private Button _mapTab;

        public void Build(GameData data)
        {
            Canvas canvas = UiFactory.CreateCanvas();
            RectTransform bg = UiFactory.CreateFullPanel(canvas.transform, "Background",
                UiFactory.Bg);

            Text title = UiFactory.CreateText(bg, "Title", "ThreeDragons", 26,
                UiFactory.Accent);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -8f), new Vector2(240f, 40f));

            _officerTab = UiFactory.CreateButton(bg, "TabOfficers", "장수", 20,
                UiFactory.PanelLight, () => ShowTab(true));
            UiFactory.SetRect(_officerTab.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(260f, -8f),
                new Vector2(120f, 44f));

            _mapTab = UiFactory.CreateButton(bg, "TabMap", "지도", 20,
                UiFactory.PanelLight, () => ShowTab(false));
            UiFactory.SetRect(_mapTab.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(392f, -8f),
                new Vector2(120f, 44f));

            Text summary = UiFactory.CreateText(bg, "Summary",
                "장수 " + data.Officers.Count + "명 · 도시 " + data.Cities.Count + "개",
                16, UiFactory.TextSub, TextAnchor.MiddleRight);
            UiFactory.SetRect(summary.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-16f, -14f), new Vector2(300f, 32f));

            _officerRoot = CreateContentRoot(bg, "OfficerScreen");
            OfficerListView officerView = _officerRoot.gameObject.AddComponent<OfficerListView>();
            officerView.Build(_officerRoot, data);

            _mapRoot = CreateContentRoot(bg, "MapScreen");
            MapView mapView = _mapRoot.gameObject.AddComponent<MapView>();
            mapView.Build(_mapRoot, data);

            ShowTab(true);
        }

        private static RectTransform CreateContentRoot(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = new Vector2(0f, -60f); // 상단 바 아래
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
