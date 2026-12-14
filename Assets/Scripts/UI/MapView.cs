using System.Collections.Generic;
using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>연결선을 그리는 UI 그래픽.</summary>
    public class LineDrawer : Graphic
    {
        public List<Vector2> Segments = new List<Vector2>(); // 시작,끝,시작,끝...
        public List<Color> SegmentColors = new List<Color>();
        public float LineWidth = 2f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i + 1 < Segments.Count; i += 2)
            {
                Vector2 a = Segments[i];
                Vector2 b = Segments[i + 1];
                Color c = i / 2 < SegmentColors.Count ? SegmentColors[i / 2] : color;
                Vector2 dir = (b - a).normalized;
                Vector2 normal = new Vector2(-dir.y, dir.x) * (LineWidth * 0.5f);
                int idx = vh.currentVertCount;
                vh.AddVert(a - normal, c, Vector2.zero);
                vh.AddVert(a + normal, c, Vector2.zero);
                vh.AddVert(b + normal, c, Vector2.zero);
                vh.AddVert(b - normal, c, Vector2.zero);
                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx, idx + 2, idx + 3);
            }
        }
    }

    /// <summary>
    /// 지도 화면: 도시 좌표(위도/경도)를 평면으로 투영해 점·이름·연결선을 표시합니다.
    /// 드래그로 이동, 마우스 휠/두 손가락 핀치로 줌, 도시 클릭 시 오른쪽 정보 패널.
    /// </summary>
    public class MapView : MonoBehaviour, IPointerDownHandler, IDragHandler, IScrollHandler
    {
        private GameData _data;
        private RectTransform _viewport;
        private RectTransform _mapRoot;   // 줌/팬 대상
        private RectTransform _detailPanel;
        private Vector2 _dragStartPointer;
        private Vector2 _dragStartPos;
        private float _zoom = 1f;

        private const float MapWidth = 1600f;
        private const float MapHeight = 1050f;

        private float _minLon, _maxLon, _minLat, _maxLat;
        private readonly Dictionary<string, Vector2> _cityPos = new Dictionary<string, Vector2>();
        private readonly Dictionary<string, Image> _cityDots = new Dictionary<string, Image>();
        private GameState _state;
        private Action _onStateChanged;
        private City _selected;
        private RectTransform _highlight;
        private RectTransform _legendRoot;
        private readonly Dictionary<string, GameObject> _capitalMarks =
            new Dictionary<string, GameObject>();
        private bool _spyEncounterShowing;

        /// <summary>플레이어가 공격했을 때 전투 결과 패널 표시용 콜백.</summary>
        public Action<BattleReport> OnBattleReport;

        /// <summary>게임 시작 후 호출: 도시 점을 소유 세력 색으로 바꾸고 공격 UI를 켭니다.</summary>
        public void SetGameState(GameState state, Action onStateChanged)
        {
            _state = state;
            _onStateChanged = onStateChanged;
            RefreshColors();
            RefreshLegend();
            if (_selected != null) ShowCity(_selected);
        }

        public void RefreshColors()
        {
            if (_state == null) return;
            foreach (KeyValuePair<string, Image> kv in _cityDots)
            {
                CityState cs;
                if (_state.Cities.TryGetValue(kv.Key, out cs))
                    kv.Value.color = _state.FactionColor(cs.OwnerFactionId);
            }
            // 수도 표시: 시나리오 세력 수도만 ★
            HashSet<string> capitals = new HashSet<string>();
            foreach (FactionState f in _state.Factions.Values)
                if (f.Alive && f.Def != null &&
                    !string.IsNullOrEmpty(f.Def.capital_city_id))
                    capitals.Add(f.Def.capital_city_id);
            foreach (KeyValuePair<string, GameObject> kv in _capitalMarks)
                kv.Value.SetActive(capitals.Contains(kv.Key));
            RefreshLegend();
        }

        /// <summary>세력 색 범례. 게임 시작 전에는 경로/수도 범례를 보여줍니다.</summary>
        public void RefreshLegend()
        {
            if (_legendRoot == null) return;
            foreach (Transform child in _legendRoot)
                Destroy(child.gameObject);

            List<string[]> rows = new List<string[]>();
            List<Color> colors = new List<Color>();
            if (_state != null)
            {
                List<FactionState> alive = new List<FactionState>();
                foreach (FactionState f in _state.Factions.Values)
                    if (f.Alive && _state.CitiesOf(f.Id).Count > 0) alive.Add(f);
                alive.Sort((a, b) => _state.CitiesOf(b.Id).Count
                    .CompareTo(_state.CitiesOf(a.Id).Count));
                foreach (FactionState f in alive)
                {
                    rows.Add(new[] { L.Name(f.Def) + " " +
                        _state.CitiesOf(f.Id).Count });
                    colors.Add(_state.FactionColor(f.Id));
                }
            }
            else
            {
                rows.Add(new[] { L.Get("capital") }); colors.Add(UiFactory.Accent);
                rows.Add(new[] { L.Get("crossing_yangtze") }); colors.Add(CrossingColor("yangtze"));
                rows.Add(new[] { L.Get("crossing_yellow") }); colors.Add(CrossingColor("yellow_river"));
                rows.Add(new[] { L.Get("crossing_mountain") }); colors.Add(CrossingColor("mountain"));
                rows.Add(new[] { L.Get("crossing_sea") }); colors.Add(CrossingColor("sea"));
            }

            if (rows.Count == 0)
            {
                _legendRoot.sizeDelta = new Vector2(170f, 12f);
                return;
            }
            int columns = rows.Count > 8 ? 2 : 1;
            int perColumn = (rows.Count + columns - 1) / columns;
            _legendRoot.sizeDelta = new Vector2(columns == 2 ? 300f : 170f,
                perColumn * 22f + 12f);
            for (int i = 0; i < rows.Count; i++)
            {
                float x = 8f + (i / perColumn) * 150f;
                float y = -6f - (i % perColumn) * 22f;
                RectTransform dot = UiFactory.CreatePanel(_legendRoot, "LegendDot",
                    colors[i]);
                dot.GetComponent<Image>().sprite = DotSprite();
                dot.GetComponent<Image>().raycastTarget = false;
                UiFactory.SetRect(dot, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, y), new Vector2(14f, 14f));
                Text label = UiFactory.CreateText(_legendRoot, "LegendLabel",
                    rows[i][0], 14, UiFactory.TextMain);
                label.raycastTarget = false;
                UiFactory.SetRect(label.rectTransform, new Vector2(0f, 1f),
                    new Vector2(0f, 1f), new Vector2(x + 20f, y + 2f),
                    new Vector2(124f, 18f));
            }
        }

        public MapView Build(RectTransform root, GameData data)
        {
            _data = data ?? new GameData();
            ComputeBounds();

            _viewport = UiFactory.CreatePanel(root, "MapViewport",
                new Color(0.13f, 0.15f, 0.13f, 1f));
            _viewport.anchorMin = Vector2.zero;
            _viewport.anchorMax = new Vector2(0.74f, 1f);
            _viewport.offsetMin = new Vector2(12f, 12f);
            _viewport.offsetMax = new Vector2(-6f, -12f);
            _viewport.gameObject.AddComponent<RectMask2D>();
            // 드래그/줌 이벤트를 받기 위해 이 컴포넌트를 뷰포트에 붙입니다.
            MapView handler = _viewport.gameObject.AddComponent<MapView>();
            handler.CopyStateFrom(this);

            GameObject mapGo = new GameObject("MapRoot", typeof(RectTransform));
            mapGo.transform.SetParent(_viewport, false);
            _mapRoot = mapGo.GetComponent<RectTransform>();
            _mapRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _mapRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _mapRoot.pivot = new Vector2(0.5f, 0.5f);
            _mapRoot.sizeDelta = new Vector2(MapWidth, MapHeight);
            handler._mapRoot = _mapRoot;
            handler._viewport = _viewport;

            if (_data.Cities != null)
            foreach (City c in _data.Cities)
                if (c != null && !string.IsNullOrEmpty(c.id))
                    _cityPos[c.id] = Project(c.longitude, c.latitude);
            handler._cityPos.Clear();
            foreach (KeyValuePair<string, Vector2> kv in _cityPos)
                handler._cityPos[kv.Key] = kv.Value;

            MapBackgrounds.Build(_mapRoot, Project);
            DrawConnections();
            DrawCities(handler);

            Text hint = UiFactory.CreateText(root, "MapHint",
                L.Get("map_hint"), 15, UiFactory.TextSub);
            UiFactory.SetRect(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -16f), new Vector2(400f, 22f));

            _detailPanel = UiFactory.CreatePanel(root, "CityDetail", UiFactory.Panel);
            _detailPanel.anchorMin = new Vector2(0.74f, 0f);
            _detailPanel.anchorMax = Vector2.one;
            _detailPanel.offsetMin = new Vector2(6f, 12f);
            _detailPanel.offsetMax = new Vector2(-12f, -12f);
            handler._detailPanel = _detailPanel;

            handler._cityDots.Clear();
            foreach (KeyValuePair<string, Image> kv in _cityDots)
                handler._cityDots[kv.Key] = kv.Value;
            handler._capitalMarks.Clear();
            foreach (KeyValuePair<string, GameObject> kv in _capitalMarks)
                handler._capitalMarks[kv.Key] = kv.Value;

            // 선택 도시 하이라이트 링
            GameObject hlGo = new GameObject("SelectionHighlight",
                typeof(RectTransform));
            hlGo.transform.SetParent(_mapRoot, false);
            RectTransform hl = hlGo.GetComponent<RectTransform>();
            hl.anchorMin = hl.anchorMax = new Vector2(0.5f, 0.5f);
            hl.pivot = new Vector2(0.5f, 0.5f);
            hl.sizeDelta = new Vector2(46f, 46f);
            Image hlImg = hlGo.AddComponent<Image>();
            hlImg.sprite = DotSprite();
            hlImg.color = new Color(1f, 0.85f, 0.3f, 0.45f);
            hlImg.raycastTarget = false;
            hlGo.SetActive(false);
            handler._highlight = hl;

            // 세력 색 범례 (뷰포트 왼쪽 아래, 지도와 함께 움직이지 않음)
            _legendRoot = UiFactory.CreatePanel(root, "Legend",
                new Color(0.10f, 0.10f, 0.12f, 0.82f));
            _legendRoot.anchorMin = _legendRoot.anchorMax = Vector2.zero;
            _legendRoot.pivot = Vector2.zero;
            _legendRoot.anchoredPosition = new Vector2(20f, 44f);
            _legendRoot.sizeDelta = new Vector2(170f, 120f);
            _legendRoot.GetComponent<Image>().raycastTarget = false;
            handler._legendRoot = _legendRoot;
            handler.RefreshLegend();

            ShowCity(null);
            FitToViewport();
            handler._zoom = _zoom; // 스크롤 줌이 초기 배율에서 이어지도록 동기화
            return handler;
        }

        private void CopyStateFrom(MapView other)
        {
            _data = other._data;
            _minLon = other._minLon; _maxLon = other._maxLon;
            _minLat = other._minLat; _maxLat = other._maxLat;
        }

        private void ComputeBounds()
        {
            _minLon = float.MaxValue; _maxLon = float.MinValue;
            _minLat = float.MaxValue; _maxLat = float.MinValue;
            if (_data == null || _data.Cities == null || _data.Cities.Count == 0)
            {
                _minLon = 94f; _maxLon = 128f; _minLat = 16f; _maxLat = 43f;
                return;
            }
            foreach (City c in _data.Cities)
            {
                if (c == null) continue;
                _minLon = Mathf.Min(_minLon, c.longitude);
                _maxLon = Mathf.Max(_maxLon, c.longitude);
                _minLat = Mathf.Min(_minLat, c.latitude);
                _maxLat = Mathf.Max(_maxLat, c.latitude);
            }
            float padLon = (_maxLon - _minLon) * 0.04f;
            float padLat = (_maxLat - _minLat) * 0.04f;
            _minLon -= padLon; _maxLon += padLon;
            _minLat -= padLat; _maxLat += padLat;
        }

        private Vector2 Project(float lon, float lat)
        {
            float x = (lon - _minLon) / (_maxLon - _minLon) * MapWidth - MapWidth * 0.5f;
            float y = (lat - _minLat) / (_maxLat - _minLat) * MapHeight - MapHeight * 0.5f;
            return new Vector2(x, y);
        }

        private void DrawConnections()
        {
            GameObject go = new GameObject("Connections", typeof(RectTransform));
            go.transform.SetParent(_mapRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiFactory.Stretch(rt);
            LineDrawer drawer = go.AddComponent<LineDrawer>();
            drawer.raycastTarget = false;

            HashSet<string> drawn = new HashSet<string>();
            if (_data.Cities == null) return;
            foreach (City c in _data.Cities)
            {
                if (c == null || string.IsNullOrEmpty(c.id) ||
                    c.connections == null) continue;
                foreach (CityConnection conn in c.connections)
                {
                    if (conn == null || string.IsNullOrEmpty(conn.to)) continue;
                    string key = c.id.CompareTo(conn.to) < 0
                        ? c.id + "|" + conn.to : conn.to + "|" + c.id;
                    if (!drawn.Add(key)) continue;
                    Vector2 to;
                    if (!_cityPos.TryGetValue(conn.to, out to)) continue;
                    drawer.Segments.Add(_cityPos[c.id]);
                    drawer.Segments.Add(to);
                    drawer.SegmentColors.Add(CrossingColor(conn.crossing));
                }
            }
            drawer.SetVerticesDirty();
        }

        private static Color CrossingColor(string crossing)
        {
            switch (crossing)
            {
                case "yangtze": return new Color(0.35f, 0.55f, 0.85f, 0.8f);
                case "yellow_river": return new Color(0.85f, 0.75f, 0.35f, 0.8f);
                case "huai_river": return new Color(0.4f, 0.7f, 0.7f, 0.8f);
                case "mountain": return new Color(0.6f, 0.45f, 0.35f, 0.8f);
                case "sea": return new Color(0.3f, 0.45f, 0.75f, 0.6f);
                default: return new Color(0.55f, 0.55f, 0.55f, 0.55f);
            }
        }

        private static Sprite _dotSprite;

        private static Sprite DotSprite()
        {
            if (_dotSprite != null) return _dotSprite;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size);
            Vector2 center = new Vector2(size / 2f, size / 2f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                tex.SetPixel(x, y, d <= 1f ? Color.white : Color.clear);
            }
            tex.Apply();
            _dotSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f));
            return _dotSprite;
        }

        private void DrawCities(MapView handler)
        {
            if (_data.Cities == null) return;
            foreach (City c in _data.Cities)
            {
                if (c == null || string.IsNullOrEmpty(c.id) ||
                    !_cityPos.ContainsKey(c.id)) continue;
                float size = 8f + c.importance * 4f; // 중요도 2~5 → 16~28
                // 어두운 테두리 링 (배경 위에서도 점이 보이게)
                GameObject ringGo = new GameObject("CityRing_" + c.id,
                    typeof(RectTransform));
                ringGo.transform.SetParent(_mapRoot, false);
                RectTransform ringRt = ringGo.GetComponent<RectTransform>();
                ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 0.5f);
                ringRt.pivot = new Vector2(0.5f, 0.5f);
                ringRt.anchoredPosition = _cityPos[c.id];
                ringRt.sizeDelta = new Vector2(size + 6f, size + 6f);
                Image ringImg = ringGo.AddComponent<Image>();
                ringImg.sprite = DotSprite();
                ringImg.color = new Color(0.08f, 0.08f, 0.09f, 0.9f);
                ringImg.raycastTarget = false;

                GameObject go = new GameObject("City_" + c.id, typeof(RectTransform));
                go.transform.SetParent(_mapRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = _cityPos[c.id];
                rt.sizeDelta = new Vector2(size, size);

                Image img = go.AddComponent<Image>();
                img.sprite = DotSprite();
                img.color = c.importance >= 5 ? UiFactory.Accent
                    : c.importance >= 4 ? new Color(0.9f, 0.85f, 0.7f)
                    : new Color(0.75f, 0.75f, 0.75f);

                _cityDots[c.id] = img;
                Button button = go.AddComponent<Button>();
                button.targetGraphic = img;
                City captured = c;
                button.onClick.AddListener(() => handler.ShowCity(captured));

                // 수도 표시 ★ (게임 시작 전에는 주 수도, 시작 후에는 세력 수도)
                Text capitalMark = UiFactory.CreateText(_mapRoot,
                    "Capital_" + c.id, "★", 18, UiFactory.Accent,
                    TextAnchor.MiddleCenter);
                capitalMark.raycastTarget = false;
                RectTransform cmRt = capitalMark.rectTransform;
                cmRt.anchorMin = cmRt.anchorMax = new Vector2(0.5f, 0.5f);
                cmRt.pivot = new Vector2(0.5f, 0.5f);
                cmRt.anchoredPosition = _cityPos[c.id] +
                    new Vector2(size * 0.5f + 6f, size * 0.5f + 4f);
                cmRt.sizeDelta = new Vector2(22f, 22f);
                Province prov;
                bool isProvinceCapital =
                    !string.IsNullOrEmpty(c.province) &&
                    _data.ProvinceById.TryGetValue(c.province, out prov) &&
                    prov.capital_city_id == c.id;
                capitalMark.gameObject.SetActive(isProvinceCapital);
                _capitalMarks[c.id] = capitalMark.gameObject;

                if (c.importance >= 4)
                {
                    Text label = UiFactory.CreateText(_mapRoot, "Label_" + c.id,
                        L.Name(c), 17, UiFactory.TextMain, TextAnchor.MiddleCenter);
                    label.raycastTarget = false;
                    RectTransform lrt = label.rectTransform;
                    lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
                    lrt.pivot = new Vector2(0.5f, 0f);
                    lrt.anchoredPosition = _cityPos[c.id] + new Vector2(0f, size * 0.5f + 2f);
                    lrt.sizeDelta = new Vector2(90f, 22f);
                    Shadow shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = Color.black;
                    shadow.effectDistance = new Vector2(1f, -1f);
                }
            }
        }

        private void FitToViewport()
        {
            Canvas.ForceUpdateCanvases();
            float w = _viewport.rect.width;
            float h = _viewport.rect.height;
            if (w <= 0f || h <= 0f) { _zoom = 0.55f; }
            else _zoom = Mathf.Min(w / MapWidth, h / MapHeight) * 0.98f;
            _mapRoot.localScale = Vector3.one * _zoom;
            _mapRoot.anchoredPosition = Vector2.zero;
        }

        // --- 팬/줌 (뷰포트에 붙은 인스턴스가 받음) ---

        public void OnPointerDown(PointerEventData eventData)
        {
            _dragStartPointer = eventData.position;
            _dragStartPos = _mapRoot != null ? _mapRoot.anchoredPosition : Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_mapRoot == null) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            _mapRoot.anchoredPosition = _dragStartPos +
                (eventData.position - _dragStartPointer) / scale;
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (_mapRoot == null) return;
            float factor = eventData.scrollDelta.y > 0f ? 1.12f : 1f / 1.12f;
            _zoom = Mathf.Clamp(_zoom * factor, 0.25f, 3.5f);
            _mapRoot.localScale = Vector3.one * _zoom;
        }

        // --- 도시 정보 패널 ---

        private float _pinchStartDistance;
        private float _pinchStartZoom;

        private void Update()
        {
            if (_highlight != null && _highlight.gameObject.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.12f;
                _highlight.localScale = Vector3.one * pulse;
            }
            HandlePinchZoom();
        }

        /// <summary>모바일 두 손가락 핀치 줌. 지도 중심 기준 확대/축소.</summary>
        private void HandlePinchZoom()
        {
            if (_mapRoot == null || Input.touchCount != 2) return;
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);
            float distance = Vector2.Distance(a.position, b.position);
            if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began ||
                _pinchStartDistance <= 0f)
            {
                _pinchStartDistance = distance;
                _pinchStartZoom = _zoom;
                return;
            }
            if (_pinchStartDistance > 0f)
            {
                _zoom = Mathf.Clamp(_pinchStartZoom * distance / _pinchStartDistance,
                    0.25f, 3.5f);
                _mapRoot.localScale = Vector3.one * _zoom;
            }
            if (a.phase == TouchPhase.Ended || b.phase == TouchPhase.Ended ||
                a.phase == TouchPhase.Canceled || b.phase == TouchPhase.Canceled)
                _pinchStartDistance = 0f;
        }

        private void ShowCity(City c)
        {
            _selected = c;
            if (_highlight != null)
            {
                Vector2 pos = Vector2.zero;
                bool show = c != null && _cityPos.TryGetValue(c.id, out pos);
                _highlight.gameObject.SetActive(show);
                if (show) _highlight.anchoredPosition = pos;
            }
            if (_detailPanel == null) return;
            foreach (Transform child in _detailPanel)
                Destroy(child.gameObject);

            if (c == null)
            {
                Text hint = UiFactory.CreateText(_detailPanel, "Hint",
                    L.Get("select_city_hint"), 18, UiFactory.TextSub,
                    TextAnchor.MiddleCenter);
                UiFactory.Stretch(hint.rectTransform);
                return;
            }

            Province province = null;
            if (_data != null && !string.IsNullOrEmpty(c.province))
                _data.ProvinceById.TryGetValue(c.province, out province);
            string provinceName = province != null
                ? L.Name(province) + " (" + province.name_hanja + ")" : c.province;

            float y = -20f;
            Text title = UiFactory.CreateText(_detailPanel, "Title",
                L.Name(c) + "  " + c.name_hanja, 32, UiFactory.TextMain);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 42f), true);
            y -= 50f;

            string terrain = c.terrain != null ? string.Join(", ", c.terrain.ToArray()) : "";
            Text body = UiFactory.CreateText(_detailPanel, "Body",
                (L.IsEnglish ? c.name_ko : c.name_en) + "\n" +
                L.Get("province") + ": " + provinceName + "\n" +
                L.Get("modern_name") + ": " +
                (L.IsEnglish ? c.modern_name_en : c.modern_name_ko) + "\n" +
                L.Get("importance") + ": " +
                new string('★', Math.Max(0, Math.Min(5, c.importance))) + "\n" +
                L.Get("terrain") + ": " + terrain + "\n" +
                L.Get("coordinates") + ": " + c.latitude.ToString("F2") + ", " +
                c.longitude.ToString("F2"),
                18, UiFactory.TextSub);
            UiFactory.SetRect(body.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 180f), true);
            y -= 190f;

            CityState selectedState = null;
            if (_state != null && !string.IsNullOrEmpty(c.id))
                _state.Cities.TryGetValue(c.id, out selectedState);
            if (selectedState != null)
            {
                CityState cs = selectedState;
                bool isMine = cs.OwnerFactionId == _state.PlayerFactionId;
                // 정탐 자동구독: 국경 인접 1칸 도시 정보까지만.
                // 그 이상은 첩자 미션 정보 보고서가 있어야 보입니다.
                bool scouted = false;
                int scoutRounding = 1000;
                if (!isMine && c.connections != null)
                    foreach (CityConnection conn in c.connections)
                    {
                        CityState mineCity;
                        if (_state.Cities.TryGetValue(conn.to, out mineCity) &&
                            mineCity.OwnerFactionId ==
                                _state.PlayerFactionId &&
                            mineCity.AutoScoutPaid)
                        {
                            scouted = true;
                            // 담당 지력이 높을수록 정탐이 정확합니다
                            scoutRounding = Math.Min(scoutRounding,
                                EconomyUnits.ScoutTroopRounding(_state,
                                    mineCity));
                        }
                    }
                IntelReport intel = isMine ? null
                    : _state.BestIntel(_state.PlayerFactionId,
                        cs.OwnerFactionId);
                bool cityKnown = isMine || scouted ||
                    (intel != null && intel.Level >= 1);
                string gameInfoText = L.Get("owner") + ": " +
                    _state.FactionName(cs.OwnerFactionId);
                if (isMine)
                {
                    gameInfoText +=
                        " · " + L.Get("troops") + " " + cs.Troops +
                        " / " + cs.TroopCap +
                        "\n" + L.Get("development") + " " + cs.Development +
                        " · " + L.Get("morale") + " " + cs.Morale +
                        " · " + L.Get("monthly_income") + " " +
                        cs.EffectiveIncome +
                        "\n" + L.Get("security") + " " + cs.Security +
                        " · " + L.Get("training") + " " + (int)cs.Training +
                        " · " + L.Get("cultivation") + " " + cs.Cultivation +
                        " · " + L.Get("commerce") + " " + cs.Commerce +
                        (cs.WaterDamage > 0
                            ? " · " + L.Get("water_damage") + " " +
                              cs.WaterDamage
                            : "");
                }
                else if (cityKnown)
                {
                    int troopsApprox = (cs.Troops + scoutRounding / 2) /
                        scoutRounding * scoutRounding;
                    gameInfoText += "\n" + L.F("scout_info_approx",
                        troopsApprox, cs.Security, (int)cs.Training,
                        cs.WaterDamage);
                }
                else
                {
                    gameInfoText += "\n" + L.Get("intel_unknown_city");
                }
                if (intel != null)
                {
                    gameInfoText += "\n" + L.F("intel_row",
                        _state.FactionName(cs.OwnerFactionId),
                        L.Get(GameState.IntelLevelKey(intel.Level)),
                        intel.ExpireTurn - _state.TurnCount);
                    if (intel.Level >= 4)
                        gameInfoText += "\n" + L.F("intel_treasury",
                            intel.Gold, intel.Rice);
                }
                Text gameInfo = UiFactory.CreateText(_detailPanel, "GameInfo",
                    gameInfoText, 17, UiFactory.Accent);
                UiFactory.SetRect(gameInfo.rectTransform, new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(16f, y), new Vector2(-16f, 76f), true);
                y -= 84f;

                // 자동 담당관과 능력치 비례 상한 표시/지정 (내 도시)
                if (isMine)
                {
                    Officer designated =
                        EconomyUnits.DesignatedAutoOfficer(_state, cs);
                    string officerLabel = designated != null
                        ? L.Name(designated) : L.Get("auto_officer_auto");
                    Text autoInfo = UiFactory.CreateText(_detailPanel,
                        "AutoOfficerInfo",
                        L.F("auto_officer_row", officerLabel,
                            EconomyUnits.SecurityAutoCapFor(_state, cs),
                            (int)EconomyUnits.TrainingAutoCapFor(_state, cs),
                            EconomyUnits.CultivationAutoCapFor(_state, cs),
                            EconomyUnits.CommerceAutoCapFor(_state, cs),
                            EconomyUnits.WaterRepairFor(_state, cs, true)),
                        15, UiFactory.TextSub);
                    UiFactory.SetRect(autoInfo.rectTransform,
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 44f), true);
                    y -= 48f;
                    City capturedCity2 = c;
                    Button assignButton = UiFactory.CreateButton(
                        _detailPanel, "Cmd_AutoOfficer",
                        L.F("auto_officer_button", officerLabel), 15,
                        UiFactory.PanelLight, () =>
                        {
                            CityState cityState;
                            if (!_state.Cities.TryGetValue(
                                    capturedCity2.id, out cityState)) return;
                            // 자동 선정 -> 도시 내 장수 순환 지정
                            var candidates = new System.Collections.Generic.List<Officer>();
                            foreach (Officer o in _state.OfficersIn(
                                         capturedCity2.id))
                            {
                                string f;
                                if (_state.OfficerFaction.TryGetValue(
                                        o.id, out f) &&
                                    f == cityState.OwnerFactionId)
                                    candidates.Add(o);
                            }
                            int idx = -1;
                            for (int i = 0; i < candidates.Count; i++)
                                if (candidates[i].id ==
                                    cityState.AutoOfficerId) idx = i;
                            cityState.AutoOfficerId =
                                idx + 1 < candidates.Count
                                    ? candidates[idx + 1].id : "";
                            ShowCity(capturedCity2);
                        });
                    UiFactory.SetRect(
                        assignButton.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 32f), true);
                    y -= 38f;
                }

                // 첩자 미션: 적 도시에서 핀볼 미니게임으로 정보 획득
                if (!isMine && cs.OwnerFactionId != "Neutral")
                {
                    City capturedCity = c;
                    Officer spy = _state.BestSpyOfficer(
                        _state.PlayerFactionId);
                    string label = L.Get("spy_mission_button") +
                        " (" + GameState.SpyMissionCost + ")" +
                        (spy != null ? " " + L.Name(spy) : "");
                    Button spyButton = UiFactory.CreateButton(_detailPanel,
                        "Cmd_Spy", label, 16,
                        new Color(0.25f, 0.35f, 0.55f),
                        () =>
                        {
                            if (_state.PlayerFaction == null ||
                                _state.PlayerFaction.Gold <
                                    GameState.SpyMissionCost)
                            {
                                ShowCity(capturedCity);
                                return;
                            }
                            RectTransform parent =
                                transform.parent as RectTransform ??
                                GetComponent<RectTransform>();
                            SpyPinballView.Show(parent, _state,
                                capturedCity, msg =>
                                {
                                    RefreshColors();
                                    if (_onStateChanged != null)
                                        _onStateChanged();
                                    ShowCity(capturedCity);
                                });
                        });
                    UiFactory.SetRect(spyButton.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 34f), true);
                    y -= 40f;
                }

                // 도시 내 장수 버튼: 아군은 항상, 적 장수 위치는
                // 첩자 정보 2단계 이상일 때만 보입니다.
                int shownOfficers = 0;
                if (isMine || (intel != null && intel.Level >= 2))
                foreach (Officer o in _state.OfficersIn(c.id))
                {
                    string f;
                    if (!_state.OfficerFaction.TryGetValue(o.id, out f) ||
                        f != cs.OwnerFactionId) continue;
                    if (shownOfficers++ >= 5) break;
                    Officer capturedOfficer = o;
                    City capturedCity = c;
                    int age = _state.AgeOf(o);
                    string label = L.Name(o) + " · " + L.Get("loyalty") + " " +
                        _state.LoyaltyOf(o.id) + " · " + L.Get("stamina") +
                        " " + EconomyUnits.StaminaOf(_state, o.id) +
                        (EconomyUnits.IllnessOf(_state, o.id) > 0
                            ? " · " + EconomyUnits.IllnessLabel(_state, o.id)
                            : "") +
                        (age >= 0 ? " · " + L.AgeText(age) : "");
                    Button ob = UiFactory.CreateButton(_detailPanel,
                        "Officer_" + o.id, label, 16, UiFactory.PanelLight,
                        () => ShowOfficerActions(capturedOfficer, capturedCity));
                    UiFactory.SetRect(ob.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 32f), true);
                    y -= 38f;
                }

                // 자기 도시 명령 버튼 (개발/징병/수색/민심/개간/상업 자동, 2열)
                // 자동개간/자동상업 구독이 켜져 있으면 미니게임 없이 자동
                // 유지되고, 직접 고를 때만 미니게임이 열립니다.
                if (cs.OwnerFactionId == _state.PlayerFactionId)
                {
                    Text cmdTitle = UiFactory.CreateText(_detailPanel, "CmdTitle",
                        L.Get("city_commands") +
                        (cs.LastCommandTurn == _state.TurnCount
                            ? " — " + L.Get("cmd_done") : ""),
                        17, UiFactory.TextMain);
                    UiFactory.SetRect(cmdTitle.rectTransform, new Vector2(0f, 1f),
                        new Vector2(1f, 1f), new Vector2(16f, y),
                        new Vector2(-16f, 24f), true);
                    y -= 30f;
                    GameState.CityCommand[] commands =
                    {
                        GameState.CityCommand.Develop,
                        GameState.CityCommand.Conscript,
                        GameState.CityCommand.Search,
                        GameState.CityCommand.Pacify,
                        GameState.CityCommand.Cultivate,
                        GameState.CityCommand.Commerce,
                        GameState.CityCommand.Train,
                    };
                    string[] cmdKeys =
                        { "cmd_develop", "cmd_conscript", "cmd_search",
                          "cmd_pacify", "cmd_cultivate_auto",
                          "cmd_commerce_auto", "cmd_train_auto" };
                    for (int i = 0; i < commands.Length; i++)
                    {
                        GameState.CityCommand capturedCmd = commands[i];
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            c.id, _state.PlayerFactionId, capturedCmd);
                        string label = L.Get(cmdKeys[i]) + " (" +
                            GameState.CommandCost(capturedCmd) + ")" +
                            (executor != null ? " " + L.Name(executor) : "");
                        Button cb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_" + capturedCmd, label, 16, UiFactory.Accent,
                            () =>
                            {
                                _state.ExecuteCityCommand(
                                    _state.PlayerFactionId, capturedCity.id,
                                    capturedCmd, new System.Random());
                                RefreshColors();
                                if (_onStateChanged != null) _onStateChanged();
                                ShowCity(capturedCity);
                            });
                        RectTransform crt = cb.GetComponent<RectTransform>();
                        crt.anchorMin = new Vector2(i % 2 == 0 ? 0f : 0.5f, 1f);
                        crt.anchorMax = new Vector2(i % 2 == 0 ? 0.5f : 1f, 1f);
                        crt.pivot = new Vector2(0f, 1f);
                        crt.offsetMin = new Vector2(i % 2 == 0 ? 16f : 4f, y - 34f);
                        crt.offsetMax = new Vector2(i % 2 == 0 ? -4f : -16f, y);
                        if (i % 2 == 1) y -= 40f;
                    }
                    if (commands.Length % 2 == 1) y -= 40f;
                    // 직접 개간: 팜 미니게임 (담당 정치 비례 자동 상한을 넘어 95까지)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            c.id, _state.PlayerFactionId,
                            GameState.CityCommand.Cultivate);
                        string label = L.Get("cmd_cultivate_manual") +
                            " (" + GameState.CommandCost(
                                GameState.CityCommand.Cultivate) + ")" +
                            (executor != null ? " " + L.Name(executor) : "");
                        Button fb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Farm", label, 16,
                            new Color(0.35f, 0.55f, 0.28f),
                            () =>
                            {
                                CityState farmState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out farmState) ||
                                    farmState.LastCommandTurn ==
                                        _state.TurnCount ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Cultivate))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                FarmMinigameView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(fb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 34f),
                            true);
                        y -= 40f;
                    }
                    // 직접 치안: 타워디펜스 (담당 능력 비례 자동 상한을 넘어 상승)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            c.id, _state.PlayerFactionId,
                            GameState.CityCommand.Pacify);
                        string label = L.Get("cmd_security_manual") +
                            " (" + GameState.CommandCost(
                                GameState.CityCommand.Pacify) + ")" +
                            (executor != null ? " " + L.Name(executor) : "");
                        Button tb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Defense", label, 16,
                            new Color(0.40f, 0.36f, 0.55f),
                            () =>
                            {
                                CityState defenseState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out defenseState) ||
                                    defenseState.LastCommandTurn ==
                                        _state.TurnCount ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Pacify))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                SecurityDefenseView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(tb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 34f),
                            true);
                        y -= 40f;
                    }
                    // 시장(명품 구입) / 주점(장수 만남): 장수 생활
                    {
                        City capturedCity = c;
                        Button mb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Market", L.Get("life_market"), 16,
                            new Color(0.55f, 0.42f, 0.20f),
                            () =>
                            {
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                CityLifeView.Show(parent, _state,
                                    capturedCity, false, msg =>
                                    {
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(mb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(0.5f, 1f),
                            new Vector2(16f, y), new Vector2(-4f, 34f),
                            true);
                        Button vb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Tavern", L.Get("life_tavern"), 16,
                            new Color(0.45f, 0.30f, 0.35f),
                            () =>
                            {
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                CityLifeView.Show(parent, _state,
                                    capturedCity, true, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(vb.GetComponent<RectTransform>(),
                            new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                            new Vector2(4f, y), new Vector2(-16f, 34f),
                            true);
                        y -= 40f;
                    }
                    // 직접 탐색: 슬롯머신 (자동탐색 구독은 수치만)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            c.id, _state.PlayerFactionId,
                            GameState.CityCommand.Search);
                        string label = L.Get("cmd_search_manual") +
                            " (" + GameState.CommandCost(
                                GameState.CityCommand.Search) + ")" +
                            (executor != null ? " " + L.Name(executor) : "");
                        Button sb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Slot", label, 16,
                            new Color(0.42f, 0.32f, 0.55f),
                            () =>
                            {
                                CityState slotState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out slotState) ||
                                    slotState.LastCommandTurn ==
                                        _state.TurnCount ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Search))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                SearchSlotView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(sb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 34f),
                            true);
                        y -= 40f;
                    }
                    // 직접 상업: 룰렛 (자동상업 구독은 성과 제한,
                    // 지력 계열 도박이라 지력 높은 장수가 유리)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            c.id, _state.PlayerFactionId,
                            GameState.CityCommand.Commerce);
                        string label = L.Get("cmd_commerce_manual") +
                            " (" + GameState.CommandCost(
                                GameState.CityCommand.Commerce) + ")" +
                            (executor != null ? " " + L.Name(executor) : "");
                        Button rb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Roulette", label, 16,
                            new Color(0.55f, 0.30f, 0.20f),
                            () =>
                            {
                                CityState rouletteState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out rouletteState) ||
                                    rouletteState.LastCommandTurn ==
                                        _state.TurnCount ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Commerce))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                CommerceRouletteView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(rb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 34f),
                            true);
                        y -= 40f;
                    }
                    // 직접 훈련: 부대 지휘 타이밍 미니게임
                    // (자동훈련은 담당 통솔 비례 상한만 유지)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            c.id, _state.PlayerFactionId,
                            GameState.CityCommand.Train);
                        string label = L.Get("cmd_train_manual") +
                            " (" + GameState.CommandCost(
                                GameState.CityCommand.Train) + ")" +
                            (executor != null ? " " + L.Name(executor) : "");
                        Button trb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Training", label, 16,
                            new Color(0.28f, 0.42f, 0.50f),
                            () =>
                            {
                                CityState trainState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out trainState) ||
                                    trainState.LastCommandTurn ==
                                        _state.TurnCount ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Train))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                TrainingMinigameView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(trb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 34f),
                            true);
                        y -= 40f;
                    }
                    // 직접 훈련 대안: 야바위 (통솔 성장용, 잔 속 주사위
                    // 맞히기. 성과는 훈련 결과와 같은 규칙으로 적용)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            c.id, _state.PlayerFactionId,
                            GameState.CityCommand.Train);
                        string label = L.Get("cmd_train_yabawi") +
                            " (" + GameState.CommandCost(
                                GameState.CityCommand.Train) + ")" +
                            (executor != null ? " " + L.Name(executor) : "");
                        Button yb = UiFactory.CreateButton(_detailPanel,
                            "Cmd_Yabawi", label, 16,
                            new Color(0.50f, 0.38f, 0.22f),
                            () =>
                            {
                                CityState yabawiState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out yabawiState) ||
                                    yabawiState.LastCommandTurn ==
                                        _state.TurnCount ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Train))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                ShellGameView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(yb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 34f),
                            true);
                        y -= 40f;
                    }
                }
            }

            Text connTitle = UiFactory.CreateText(_detailPanel, "ConnTitle",
                L.Get("connected_cities"), 19, UiFactory.TextMain);
            UiFactory.SetRect(connTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 26f), true);
            y -= 32f;

            if (c.connections != null)
            {
                foreach (CityConnection conn in c.connections)
                {
                    City other;
                    if (conn == null || string.IsNullOrEmpty(conn.to) ||
                        _data == null ||
                        !_data.CityById.TryGetValue(conn.to, out other)) continue;
                    string crossing = string.IsNullOrEmpty(conn.crossing)
                        ? "" : "  (" + CrossingKorean(conn.crossing) + ")";
                    CityState fromState;
                    bool canOrder = _state != null &&
                        _state.Cities.TryGetValue(c.id, out fromState) &&
                        fromState.OwnerFactionId == _state.PlayerFactionId &&
                        _state.Cities.ContainsKey(other.id);
                    string label = L.Name(other) + crossing;
                    if (canOrder)
                    {
                        string ownerId = _state.Cities[other.id].OwnerFactionId;
                        label += "  " + (ownerId == _state.PlayerFactionId
                            ? L.Get("move")
                            : _state.AreAllied(_state.PlayerFactionId, ownerId)
                                ? L.Get("allied") : L.Get("attack"));
                    }
                    City capturedFrom = c;
                    City capturedTo = other;
                    Button b = UiFactory.CreateButton(_detailPanel, "Conn_" + other.id,
                        label, 17, UiFactory.PanelLight,
                        () =>
                        {
                            if (!canOrder)
                            {
                                ShowCity(capturedTo);
                                return;
                            }
                            CityState toState =
                                _state.Cities[capturedTo.id];
                            string defenderId = toState.OwnerFactionId;
                            bool isAttack = defenderId !=
                                    _state.PlayerFactionId &&
                                !_state.AreAllied(
                                    _state.PlayerFactionId, defenderId);
                            if (isAttack)
                                ShowBattleChoice(capturedFrom, capturedTo);
                            else
                                ExecuteOrder(capturedFrom, capturedTo, null);
                        });
                    UiFactory.SetRect(b.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 34f), true);
                    y -= 40f;
                }
            }
            MaybeShowSpyEncounter(c);
        }


        /// <summary>
        /// 내정 수행으로 발생한 적국 첩자 조우 대기열을 도시 패널
        /// 위에 띄웁니다. ShowCity 재호출로 중복 표시되지 않게
        /// 플래그로 막고, 조우 항목은 화면이 소비합니다.
        /// </summary>
        private void MaybeShowSpyEncounter(City c)
        {
            if (_spyEncounterShowing || _state == null || c == null)
                return;
            PendingSpyEncounter encounter = null;
            foreach (PendingSpyEncounter pending in
                     _state.PendingSpyEncounters)
                if (pending.CityId == c.id)
                {
                    encounter = pending;
                    break;
                }
            if (encounter == null) return;
            _spyEncounterShowing = true;
            City capturedCity = c;
            RectTransform parent =
                transform.parent as RectTransform ??
                GetComponent<RectTransform>();
            SpyStakeDuelView.Show(parent, _state, encounter, msg =>
            {
                _spyEncounterShowing = false;
                RefreshColors();
                if (_onStateChanged != null) _onStateChanged();
                ShowCity(capturedCity);
            });
        }

        /// <summary>공격 시 자동전투/직접 지휘(와룡전식) 선택 패널.</summary>
        private void ShowBattleChoice(City from, City to)
        {
            RectTransform root = GetComponent<RectTransform>();
            RectTransform dim = UiFactory.CreateFullPanel(root,
                "BattleChoiceDim", new Color(0f, 0f, 0f, 0.65f));
            RectTransform panel = UiFactory.CreatePanel(dim,
                "BattleChoice", UiFactory.Panel);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(520f, 300f);
            Text title = UiFactory.CreateText(panel, "Title",
                L.Get("battle_choose_title") + " — " + L.Name(to), 24,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, -24f),
                new Vector2(-16f, 36f), true);
            Text hint = UiFactory.CreateText(panel, "Hint",
                L.Get("battle_manual_hint"), 16, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(hint.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, -68f),
                new Vector2(-16f, 30f), true);
            Button auto = UiFactory.CreateButton(panel, "Auto",
                L.Get("battle_auto"), 19, UiFactory.PanelLight, () =>
                {
                    Destroy(dim.gameObject);
                    ExecuteOrder(from, to, null);
                });
            UiFactory.SetRect(auto.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -120f), new Vector2(-40f, 52f), true);
            Button manual = UiFactory.CreateButton(panel, "Manual",
                L.Get("battle_manual"), 19, UiFactory.Accent, () =>
                {
                    Destroy(dim.gameObject);
                    StartManualBattle(from, to);
                });
            UiFactory.SetRect(manual.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -188f), new Vector2(-40f, 52f), true);
            Button cancel = UiFactory.CreateButton(panel, "Cancel",
                L.Get("back"), 17, UiFactory.PanelLight,
                () => Destroy(dim.gameObject));
            UiFactory.SetRect(cancel.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -252f), new Vector2(-40f, 40f), true);
        }

        /// <summary>와룡전식 전투 화면을 열고 결과를 기존 적용 경로로 넘깁니다.</summary>
        private void StartManualBattle(City from, City to)
        {
            CityState fromState = _state.Cities[from.id];
            CityState toState = _state.Cities[to.id];
            string defenderId = toState.OwnerFactionId;
            int sent = Math.Max(1, fromState.Troops * 2 / 3);
            Officer manualAttacker = _state.BestOfficerIn(from.id,
                _state.PlayerFactionId);
            Officer manualDefender = _state.BestOfficerIn(to.id,
                defenderId);
            FactionState atkFaction, defFaction;
            _state.Factions.TryGetValue(_state.PlayerFactionId,
                out atkFaction);
            _state.Factions.TryGetValue(defenderId, out defFaction);
            BattleScreenView.Show(GetComponent<RectTransform>(),
                new ManualBattleSetup
                {
                    State = _state,
                    CityName = L.Name(to),
                    Attacker = manualAttacker,
                    Defender = manualDefender,
                    // 정예 사병은 기본 편성 총원 안에서 일반
                    // 병사를 대체합니다(총원은 늘지 않음).
                    AttackerTroops = sent,
                    DefenderTroops = Math.Max(1, toState.OwnerFactionId == "Neutral" ? GameState.MilitiaTroops(toState) : toState.Troops),
                    AttackerPrivateTroops = manualAttacker != null
                        ? OfficerLife.PrivateTroopsInFormation(
                            OfficerLife.PrivateTroopsOf(_state,
                                manualAttacker.id), sent) : 0,
                    DefenderPrivateTroops = manualDefender != null
                        ? OfficerLife.PrivateTroopsInFormation(
                            OfficerLife.PrivateTroopsOf(_state,
                                manualDefender.id),
                            Math.Max(1, toState.Troops)) : 0,
                    AttackerComp = atkFaction != null
                        ? atkFaction.EffectiveUnitRatios : null,
                    DefenderComp = defFaction != null
                        ? defFaction.EffectiveUnitRatios : null,
                    AttackerColor =
                        _state.FactionColor(_state.PlayerFactionId),
                    DefenderColor = _state.FactionColor(defenderId),
                    IsNaval = EconomyUnits.IsNavalCrossing(
                        _state.ConnectionCrossing(from.id, to.id)),
                    OnComplete = result =>
                        ExecuteOrder(from, to, result),
                });
        }

        /// <summary>이동/공격 실행 + 전투 결과 패널. preset이 있으면
        /// 수동 전투 결과를, 없으면 자동전투 판정을 적용합니다.</summary>
        private void ExecuteOrder(City capturedFrom, City capturedTo,
            BattleResult? preset)
        {
            CityState from = _state.Cities[capturedFrom.id];
            CityState to = _state.Cities[capturedTo.id];
            string defenderId = to.OwnerFactionId;
            bool isAttack = defenderId != _state.PlayerFactionId &&
                !_state.AreAllied(_state.PlayerFactionId, defenderId);
            int sent = Math.Max(1, from.Troops * 2 / 3);
            int fromBefore = from.Troops;
            int defenderBefore = to.Troops;
            Officer atkOfficer = _state.BestOfficerIn(
                capturedFrom.id, _state.PlayerFactionId);
            Officer defOfficer = _state.BestOfficerIn(
                capturedTo.id, defenderId);
            string message = preset.HasValue
                ? _state.OrderMoveWithResult(_state.PlayerFactionId,
                    capturedFrom.id, capturedTo.id, sent,
                    new System.Random(), preset.Value)
                : _state.OrderMove(_state.PlayerFactionId,
                    capturedFrom.id, capturedTo.id, sent,
                    new System.Random());
            RefreshColors();
            if (_onStateChanged != null) _onStateChanged();
            ShowCity(capturedFrom);
            if (isAttack && message != null && OnBattleReport != null)
            {
                bool won = to.OwnerFactionId == _state.PlayerFactionId;
                OnBattleReport(new BattleReport
                {
                    CityName = L.Name(capturedTo),
                    AttackerOfficer = atkOfficer,
                    DefenderOfficer = defOfficer,
                    AttackerFactionName =
                        _state.FactionName(_state.PlayerFactionId),
                    DefenderFactionName = _state.FactionName(defenderId),
                    AttackerColor =
                        _state.FactionColor(_state.PlayerFactionId),
                    DefenderColor = _state.FactionColor(defenderId),
                    AttackerTroopsBefore = sent,
                    AttackerTroopsAfter = won
                        ? to.Troops
                        : from.Troops - (fromBefore - sent),
                    DefenderTroopsBefore = defenderBefore,
                    DefenderTroopsAfter = won ? 0 : to.Troops,
                    AttackerWon = won,
                    Message = message,
                    SiegeDetail = _state.LastSiegeDetail,
                });
            }
        }

        /// <summary>장수 상세/행동: 나이·충성도 표시, 포상, 자기 도시 간 이동.</summary>
        private void ShowOfficerActions(Officer o, City backCity)
        {
            if (_detailPanel == null || _state == null || o == null ||
                backCity == null) return;
            foreach (Transform child in _detailPanel)
                Destroy(child.gameObject);
            float y = -20f;
            Text title = UiFactory.CreateText(_detailPanel, "OfficerTitle",
                L.Name(o) + "  " + o.name_hanja, 30, UiFactory.TextMain);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y), new Vector2(-16f, 40f), true);
            y -= 48f;

            string factionId;
            _state.OfficerFaction.TryGetValue(o.id, out factionId);
            string cityId;
            _state.OfficerCity.TryGetValue(o.id, out cityId);
            int age = _state.AgeOf(o);
            Text body = UiFactory.CreateText(_detailPanel, "OfficerBody",
                (age >= 0 ? L.AgeText(age) : L.Get("age_unknown")) +
                " · " + L.Get("loyalty") + " " + _state.LoyaltyOf(o.id) +
                " · " + L.Get("stamina") + " " +
                EconomyUnits.StaminaOf(_state, o.id) + " · " +
                EconomyUnits.IllnessLabel(_state, o.id) +
                (EconomyUnits.StatPenaltyOf(_state, o.id) > 0
                    ? " · " + L.F("stat_penalty",
                        EconomyUnits.StatPenaltyOf(_state, o.id))
                    : "") + "\n" +
                L.Get("owner") + ": " +
                (factionId != null ? _state.FactionName(factionId) : L.Get("unaffiliated")) +
                (cityId != null && _data.CityById.ContainsKey(cityId)
                    ? " · " + L.Name(_data.CityById[cityId]) : "") + "\n" +
                L.StatLine(o),
                18, UiFactory.TextSub);
            UiFactory.SetRect(body.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y), new Vector2(-16f, 76f), true);
            y -= 84f;

            bool mine = factionId == _state.PlayerFactionId;
            if (mine)
            {
                Button reward = UiFactory.CreateButton(_detailPanel, "Reward",
                    L.Get("reward") + " (" + GameState.RewardCost + ", " +
                    L.Get("loyalty") + " +12)", 17, UiFactory.Accent, () =>
                    {
                        _state.RewardOfficer(_state.PlayerFactionId, o.id);
                        if (_onStateChanged != null) _onStateChanged();
                        ShowOfficerActions(o, backCity);
                    });
                UiFactory.SetRect(reward.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, y), new Vector2(-16f, 36f), true);
                y -= 44f;

                Text moveTitle = UiFactory.CreateText(_detailPanel, "MoveTitle",
                    L.Get("move_officer"), 18, UiFactory.TextMain);
                UiFactory.SetRect(moveTitle.rectTransform, new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(16f, y),
                    new Vector2(-16f, 26f), true);
                y -= 32f;
                int shown = 0;
                foreach (CityState dest in _state.CitiesOf(_state.PlayerFactionId))
                {
                    if (dest.Id == cityId) continue;
                    if (shown++ >= 12) break;
                    CityState capturedDest = dest;
                    Button mb = UiFactory.CreateButton(_detailPanel,
                        "MoveTo_" + dest.Id, L.Name(dest.Def), 16,
                        UiFactory.PanelLight, () =>
                        {
                            _state.MoveOfficer(_state.PlayerFactionId, o.id,
                                capturedDest.Id);
                            if (_onStateChanged != null) _onStateChanged();
                            ShowCity(_data.CityById[capturedDest.Id]);
                        });
                    UiFactory.SetRect(mb.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 32f), true);
                    y -= 38f;
                }
            }

            Button back = UiFactory.CreateButton(_detailPanel, "OfficerBack",
                L.Get("back"), 17, UiFactory.PanelLight, () => ShowCity(backCity));
            UiFactory.SetRect(back.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 36f), true);
        }

        private static string CrossingKorean(string crossing)
        {
            switch (crossing)
            {
                case "yangtze": return L.Get("crossing_yangtze");
                case "yellow_river": return L.Get("crossing_yellow");
                case "huai_river": return L.Get("crossing_huai");
                case "mountain": return L.Get("crossing_mountain");
                case "sea": return L.Get("crossing_sea");
                default: return crossing;
            }
        }
    }
}
