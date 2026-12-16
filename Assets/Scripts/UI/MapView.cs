using System.Collections.Generic;
using System.Linq;
using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>연결선을 그리는 UI 그래픽.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class LineDrawer : MaskableGraphic
    {
        public LineDrawer(){useLegacyMeshGeneration=false;}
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
    public partial class MapView : MonoBehaviour, IPointerDownHandler, IDragHandler, IScrollHandler
    {
        private GameData _data;
        private RectTransform _viewport;
        private RectTransform _mapRoot;   // 줌/팬 대상
        private RectTransform _detailPanel;
        private Vector2 _dragStartPointer;
        private Vector2 _dragStartPos;
        private float _zoom = 1f;

        private const float MapWidth = 1600f;
        private float MapHeight = 900f;
        private Vector2 _focus;
        private CampaignProjection _planet;
        private float _fit;
        private const float ZoomStep=1.12f, MaxZoom=3.5f/ZoomStep;

        private float _minLon, _maxLon, _minLat, _maxLat;
        private readonly Dictionary<string, Vector2> _cityPos = new Dictionary<string, Vector2>();
        private readonly Dictionary<string, Image> _cityDots = new Dictionary<string, Image>();
        private GameState _state;
        private Action _onStateChanged;
        private City _selected;
        private RectTransform _highlight;
        private readonly Dictionary<string, GameObject> _capitalMarks =
            new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> _playerMarks =
            new Dictionary<string, GameObject>();
        private GameObject _officerMark;
        private RectTransform _detailContent;
        private readonly List<RectTransform> _zoomScaled =
            new List<RectTransform>();
        private float _dotScale = 1f;
        private bool _spyEncounterShowing;
        private CounselAdvice _cmdAdvice; // 도시 명령 자문 배지용
        private Image _territoryImg;
        private bool _territoryOn = true;
        private string _territorySig;
        private Text _territoryBtnText;
        // 조세 상인 행렬 마커 (도시 -> 수도 이동 표시, 클릭 약탈)
        private class CaravanMark
        {
            public GameObject Go;
            public TaxCaravan Caravan;
            public RawImage Cart,Trailer;
            public List<Vector2> Route = new List<Vector2>();
        }
        private readonly Dictionary<string, CaravanMark> _caravanMarks =
            new Dictionary<string, CaravanMark>();
        private string _caravanSig;

        /// <summary>플레이어가 공격했을 때 전투 결과 패널 표시용 콜백.</summary>
        public Action<BattleReport,Action> OnBattleReport;

        /// <summary>도시 패널 전쟁 버튼: 출발 도시 id를 넘겨
        /// 국가 메뉴의 전쟁 화면을 엽니다.</summary>
        public Action<string> OnWarMenuRequested;

        /// <summary>전쟁 메뉴에서 고른 공격 대상의 전투 선택 패널.</summary>
        public void OpenWarTarget(City from, City to)
        {
            if (from == null || to == null || _state == null) return;
            if (!_state.PlayerCanDecideNation) return;
            ShowCity(from);
            ShowBattleChoice(from, to);
        }

        /// <summary>전쟁 메뉴에서 고른 아군 도시 간 병력 이동.</summary>
        public void OpenMoveOrder(City from, City to)
        {
            if (from == null || to == null || _state == null) return;
            if (!_state.PlayerCanDecideNation) return;
            ExecuteOrder(from, to, null);
        }

        /// <summary>게임 시작 후 호출: 도시 점을 소유 세력 색으로 바꾸고 공격 UI를 켭니다.</summary>
        public void SetGameState(GameState state, Action onStateChanged)
        {
            if(_state!=state)_trackedCity=null;
            _state = state;
            _onStateChanged = onStateChanged;
            SyncColumns();
            RefreshColors();
            ShowCity(_selected);
        }

        string _trackedCity;
        Vector2 _playerFocus;
        void TrackOfficer(bool force)
        {
            if(!_planet || _state==null)return;
            string officer=_state.IsOfficerMode?_state.PlayerOfficerId:_state.PlayerFaction?.RulerOfficerId;
            string city=null;
            if(!string.IsNullOrEmpty(officer) && !_state.PrisonerCity.TryGetValue(officer,out city))
                _state.OfficerCity.TryGetValue(officer,out city);
            if(string.IsNullOrEmpty(city) && !string.IsNullOrEmpty(officer))
                city=_state.SpyTrips.Find(trip=>trip.OfficerId==officer && !trip.Returned)?.Home;
            if(string.IsNullOrEmpty(city))city=_state.PlayerFaction?.Def?.capital_city_id;
            if(!force && _trackedCity==city && _playerFocus!=Vector2.zero)return;
            _trackedCity=city;
            _playerFocus=city!=null && _data.CityById.TryGetValue(city,out var c)?
                new Vector2(c.longitude,c.latitude):_focus;
            _zoom=_fit;
            RotateGlobe(_playerFocus);
            ApplyZoomScale();
        }

        private void Recenter(){TrackOfficer(true);RefreshLocator();}

        public void RefreshColors()
        {
            if (_state == null) return;
            TrackOfficer(false);
            foreach (KeyValuePair<string, Image> kv in _cityDots)
            {
                CityState cs;
                if (_state.Cities.TryGetValue(kv.Key, out cs))
                    kv.Value.color = Color.Lerp(
                        MapColor(cs.OwnerFactionId),
                        Color.white, 0.38f);
            }
            // 수도 표시: 시나리오 세력 수도만 ★
            HashSet<string> capitals = new HashSet<string>();
            foreach (FactionState f in _state.Factions.Values)
                if (f.Alive && f.Def != null &&
                    !string.IsNullOrEmpty(f.Def.capital_city_id))
                    capitals.Add(f.Def.capital_city_id);
            foreach (KeyValuePair<string, GameObject> kv in _capitalMarks)
                kv.Value.SetActive(capitals.Contains(kv.Key));
            // 내 도시 표시: 금색 링 + ▼ + 도시 이름 (항상 표시)
            foreach (KeyValuePair<string, GameObject> kv in _playerMarks)
            {
                CityState cs;
                bool mine = _state.Cities.TryGetValue(kv.Key, out cs) &&
                    cs.OwnerFactionId == _state.PlayerFactionId;
                kv.Value.SetActive(mine);
            }
            // 플레이어 장수 현재 도시 표시 (장수제)
            if (_officerMark != null)
            {
                string officerCity = null;
                if (_state.IsOfficerMode)
                    _state.OfficerCity.TryGetValue(
                        _state.PlayerOfficerId, out officerCity);
                Vector2 pos = Vector2.zero;
                bool show = officerCity != null &&
                    _cityPos.TryGetValue(officerCity, out pos);
                _officerMark.SetActive(show);
                if (show)
                    _officerMark.GetComponent<RectTransform>()
                        .anchoredPosition = pos;
            }
            RefreshTerritory();
            RefreshLocator();
            RefreshCaravans();
        }

        /// <summary>조세 행렬 마커를 다시 만듭니다. 행렬은 출발
        /// 도시에서 수도까지 연결 도시 경로를 따라 이동합니다.</summary>
        private void RefreshCaravans()
        {
            if (_state == null || _mapRoot == null) return;
            List<TaxCaravan> caravans =
                TaxCaravanSystem.ActiveCaravans(_state);
            string sig = _state.TurnCount + ":" + caravans.Count +
                ":" + _state.RaidedTaxCaravans.Count;
            if (sig == _caravanSig) return;
            _caravanSig = sig;
            foreach (CaravanMark old in _caravanMarks.Values)
                if (old.Go != null) Destroy(old.Go);
            _caravanMarks.Clear();
            foreach (TaxCaravan caravan in caravans)
            {
                List<Vector2> route = CaravanRoute(caravan);
                if (route.Count < 2) continue;
                GameObject go = new GameObject(
                    "TaxCaravan_" + caravan.OriginCityId,
                    typeof(RectTransform));
                go.transform.SetParent(_mapRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta=new Vector2(29,22);
                var hit=go.AddComponent<Image>();
                hit.color=Color.clear;
                var button=go.AddComponent<Button>();
                button.targetGraphic=hit;
                RawImage Model(string name,float size){
                    var child=new GameObject(name,typeof(RectTransform),typeof(RawImage));
                    child.transform.SetParent(rt,false);
                    var image=child.GetComponent<RawImage>();
                    image.rectTransform.sizeDelta=Vector2.one*size;
                    image.raycastTarget=name=="SecondCart";
                    return image;
                }
                TaxCaravan captured = caravan;
                button.onClick.AddListener(
                    () => ShowCaravan(captured));
                var mark = new CaravanMark
                {
                    Go = go, Caravan = caravan, Route = route,
                    Trailer=Model("SecondCart",29), Cart=Model("OxCart",34),
                };
                // Map labels and city buttons stay in front of passing wagons.
                var roads=_mapRoot.Find("Connections");
                if(roads)rt.SetSiblingIndex(roads.GetSiblingIndex()+1);
                _caravanMarks[caravan.Id] = mark;
                PositionCaravan(mark, 0f);
                go.SetActive(_zoom>=1.05f);
            }
        }

        private List<Vector2> CaravanRoute(TaxCaravan caravan)
        {
            var route = new List<Vector2>();
            // 연결 도시 BFS 경로
            var prev = new Dictionary<string, string>();
            var queue = new Queue<string>();
            queue.Enqueue(caravan.OriginCityId);
            prev[caravan.OriginCityId] = null;
            while (queue.Count > 0)
            {
                string cur = queue.Dequeue();
                if (cur == caravan.CapitalCityId) break;
                City city;
                if (_data == null ||
                    !_data.CityById.TryGetValue(cur, out city) ||
                    city.connections == null) continue;
                foreach (CityConnection conn in city.connections)
                {
                    if (conn == null || prev.ContainsKey(conn.to))
                        continue;
                    prev[conn.to] = cur;
                    queue.Enqueue(conn.to);
                }
            }
            // Keep waypoints in geographic space so rotating the camera cannot
            // change the fraction travelled along a trade route.
            if(!prev.ContainsKey(caravan.CapitalCityId))return route;
            var chain=new Stack<string>();
            for(string id=caravan.CapitalCityId;prev[id]!=null;id=prev[id])chain.Push(id);
            foreach(var id in chain){
                var road=CampaignRoad.Get(_data.CityById[prev[id]],_data.CityById[id]);
                for(int k=route.Count==0?0:1;k<road.Points.Length;k++)route.Add(road.Points[k]);
            }
            return route;
        }

        private void PositionCaravan(CaravanMark mark, float extra)
        {
            if (mark == null || mark.Go == null ||
                mark.Route.Count < 2) return;
            if(_zoom<1.05f || !_mapRoot.gameObject.activeInHierarchy)return;
            float progress = Mathf.Clamp(
                mark.Caravan.Progress + extra, 0f, 0.97f);
            float total=0;
            for(int i=1;i<mark.Route.Count;i++)total+=Vector2.Distance(mark.Route[i-1],mark.Route[i]);
            if(_carts==null)_carts=new CaravanStage();
            _carts.Draw();
            float scale=Mathf.Clamp(_zoom*.72f,.82f,1.16f)/_fit;
            var root=(RectTransform)mark.Go.transform;
            root.localScale=Vector3.one*scale;
            Vector2 Sample(float distance,RawImage model){
                for(int i=1;i<mark.Route.Count;i++){
                    Vector2 delta=mark.Route[i]-mark.Route[i-1];
                    float length=delta.magnitude;
                    if(distance<=length || i==mark.Route.Count-1){
                        var p=mark.Route[i-1]+delta.normalized*Mathf.Clamp(distance,0,length);
                        var pos=_planet.Position(p.x,p.y);
                        var forward=p+delta.normalized*.02f;
                        _carts.Face(model,_planet.Position(forward.x,forward.y)-pos);
                        return pos;
                    }
                    distance-=length;
                }
                return Vector2.zero;
            }
            float traveled=total*progress;
            root.anchoredPosition=Sample(traveled,mark.Cart);
            float interval=.53f*_fit/_zoom;
            bool pair=traveled>=2*interval && total>=6*interval && total-traveled>interval;
            if(pair){
                Vector2 gap=(Sample(traveled-interval,mark.Trailer)-root.anchoredPosition)/scale;
                pair=gap.magnitude>=26 && gap.magnitude<=65;
                mark.Trailer.rectTransform.anchoredPosition=gap;
            }
            if(mark.Trailer.gameObject.activeSelf!=pair)mark.Trailer.gameObject.SetActive(pair);
        }

        /// <summary>행렬 클릭: 정보와 사병 약탈 버튼을 보여줍니다.</summary>
        private void ShowCaravan(TaxCaravan caravan)
        {
            if (_state == null || caravan == null ||
                _detailPanel == null) return;
            RectTransform panel = _detailContent != null
                ? _detailContent : _detailPanel;
            _detailPanel.gameObject.SetActive(true);
            UiTransitions.SlideInFromRight(_detailPanel);
            foreach (Transform child in panel)
                Destroy(child.gameObject);
            City origin = null, capital = null;
            _data.CityById.TryGetValue(caravan.OriginCityId, out origin);
            _data.CityById.TryGetValue(caravan.CapitalCityId, out capital);
            Officer actor = TaxCaravanSystem.RaidActor(_state);
            int privates = actor != null
                ? OfficerLife.PrivateTroopsOf(_state, actor.id) : 0;
            bool own = caravan.FactionId == _state.PlayerFactionId;
            bool enemy = !own && DiplomacyAdvisor.AtWar(_state,
                _state.PlayerFactionId, caravan.FactionId);
            string family = string.IsNullOrEmpty(caravan.FamilyKind)
                ? "" : L.F("tax_caravan_family",
                    L.Get("tax_family_" + caravan.FamilyKind),
                    L.IsEnglish ? caravan.FamilyNameEn
                                : caravan.FamilyNameKo);
            float y = -16f;
            Text title = UiFactory.CreateText(panel, "Title",
                "🐎 " + L.Get("tax_caravan_title"), 28,
                UiFactory.Accent, TextAnchor.UpperLeft);
            title.fontStyle = FontStyle.Bold;
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y),
                new Vector2(-16f, 40f), true);
            y -= 52f;
            Text body = UiFactory.CreateText(panel, "Body",
                L.F("tax_caravan_body",
                    origin != null ? L.Name(origin) : caravan.OriginCityId,
                    capital != null ? L.Name(capital)
                                    : caravan.CapitalCityId,
                    _state.FactionName(caravan.FactionId),
                    L.IsEnglish ? caravan.MerchantNameEn
                                : caravan.MerchantNameKo,
                    caravan.Gold, caravan.Rice,
                    caravan.EscortTroops, family) +
                "\n" + L.Get(own ? "tax_raid_own_warn"
                                  : enemy ? "tax_raid_enemy_note"
                                  : "tax_raid_peaceful_warn"),
                18, UiFactory.TextSub, TextAnchor.UpperLeft);
            UiFactory.SetRect(body.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y),
                new Vector2(-16f, 190f), true);
            y -= 200f;
            Button raid = UiFactory.CreateButton(panel, "TaxRaid",
                privates > 0
                    ? L.F("tax_raid_button", privates)
                    : L.Get("tax_raid_no_troops"),
                18, UiFactory.PanelLight, () =>
                {
                    TaxRaidResult result = TaxCaravanSystem.Raid(
                        _state, caravan, new System.Random());
                    _caravanSig = null;
                    RefreshColors();
                    if (_onStateChanged != null) _onStateChanged();
                    if (result != null) ShowCaravanResult(result);
                });
            raid.interactable = privates > 0;
            UiFactory.SetRect(raid.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 52f), true);
            y -= 64f;
            Button killAll = UiFactory.CreateButton(panel,
                "TaxRaidKillAll", L.Get("tax_raid_kill_all_button"),
                17, UiFactory.PanelLight, () =>
                {
                    TaxRaidResult result = TaxCaravanSystem.Raid(
                        _state, caravan, new System.Random(), true);
                    _caravanSig = null;
                    RefreshColors();
                    if (_onStateChanged != null) _onStateChanged();
                    if (result != null) ShowCaravanResult(result);
                });
            killAll.interactable = privates > 0;
            UiFactory.SetRect(killAll.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 52f), true);
            y -= 64f;
            Button back = UiFactory.CreateButton(panel, "TaxBack",
                L.Get("back"), 17, UiFactory.Panel,
                () => ShowCity(origin));
            UiFactory.SetRect(back.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 44f), true);
            if (_detailContent != null)
                _detailContent.sizeDelta = new Vector2(0f, 640f);
        }

        private void ShowCaravanResult(TaxRaidResult result)
        {
            RectTransform panel = _detailContent != null
                ? _detailContent : _detailPanel;
            foreach (Transform child in panel)
                Destroy(child.gameObject);
            float y = -16f;
            Text body = UiFactory.CreateText(panel, "Body",
                L.F("tax_raid_result", result.Message,
                    result.PrivateBefore, result.PrivateAfter,
                    Mathf.RoundToInt(
                        result.Battle.AttackerHpRatio * 100f)),
                19, UiFactory.TextMain, TextAnchor.UpperLeft);
            UiFactory.SetRect(body.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y),
                new Vector2(-16f, 220f), true);
            y -= 232f;
            City origin = null;
            _data.CityById.TryGetValue(
                result.Caravan.OriginCityId, out origin);
            if (result.Won &&
                !string.IsNullOrEmpty(result.Caravan.FamilyKind))
            {
                // 초상화 + 이름 + 능력치를 보고 빼앗을지 정합니다
                var profile = new CommonWomanProfile
                {
                    FaceSeed = result.Caravan.FaceSeed,
                    Charm = result.Caravan.FamilyCharm,
                    Intelligence = result.Caravan.FamilyIntelligence,
                    Politics = result.Caravan.FamilyPolitics,
                    Housekeeping = result.Caravan.FamilyHousekeeping,
                };
                CommonWomanPortraitView portrait =
                    CommonWomanPortraitView.Create(panel, 150f, profile);
                RectTransform portraitRt =
                    portrait.GetComponent<RectTransform>();
                UiFactory.SetRect(portraitRt, new Vector2(0f, 1f),
                    new Vector2(0f, 1f), new Vector2(16f, y),
                    new Vector2(150f, 150f));
                Text stats = UiFactory.CreateText(panel, "FamilyStats",
                    L.F("common_woman_profile",
                        L.IsEnglish ? result.Caravan.FamilyNameEn
                                    : result.Caravan.FamilyNameKo,
                        L.Get("tax_family_" +
                              result.Caravan.FamilyKind),
                        profile.Charm, profile.Intelligence,
                        profile.Politics, profile.Housekeeping),
                    19, UiFactory.TextMain, TextAnchor.UpperLeft);
                UiFactory.SetRect(stats.rectTransform,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(180f, y), new Vector2(-16f, 150f), true);
                y -= 162f;
                Text choice = UiFactory.CreateText(panel, "Choice",
                    L.F("tax_family_choice",
                        L.Get("tax_family_" +
                              result.Caravan.FamilyKind),
                        L.IsEnglish ? result.Caravan.FamilyNameEn
                                    : result.Caravan.FamilyNameKo),
                    18, UiFactory.Accent, TextAnchor.UpperLeft);
                UiFactory.SetRect(choice.rectTransform,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, y), new Vector2(-16f, 40f), true);
                y -= 50f;
                string[] choices =
                    { "primary", "secondary", "servant", "release" };
                foreach (string c in choices)
                {
                    string capturedChoice = c;
                    Button b = UiFactory.CreateButton(panel,
                        "TaxFamily_" + c,
                        L.Get(c == "release" ? "family_release"
                            : "family_" + c),
                        17, UiFactory.PanelLight, () =>
                        {
                            TaxCaravanSystem.ResolveFamily(
                                _state, result, capturedChoice);
                            if (_onStateChanged != null)
                                _onStateChanged();
                            ShowCity(origin);
                        });
                    UiFactory.SetRect(b.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y),
                        new Vector2(-16f, 46f), true);
                    y -= 56f;
                }
            }
            else
            {
                Button back = UiFactory.CreateButton(panel, "TaxBack",
                    L.Get("back"), 17, UiFactory.Panel,
                    () => ShowCity(origin));
                UiFactory.SetRect(back.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, y), new Vector2(-16f, 44f), true);
            }
            if (_detailContent != null)
                _detailContent.sizeDelta = new Vector2(0f, 860f);
        }

        private Color MapColor(string id)
        {
            // Keep successor factions in the same colour family across scenarios.
            int rgb;
            switch(id){
                case "DongZhuo": rgb=0xb42047; break;
                case "YuanShao": rgb=0xf2be15; break;
                case "HanFu": rgb=0x87bc24; break;
                case "Wei": case "CaoCao": rgb=0x1652de; break;
                case "Shu": case "LiuBei": rgb=0x119648; break;
                case "GongsunZan": rgb=0x92deff; break;
                case "LiuYu": rgb=0xc06ad7; break;
                case "GongsunDu": case "GongsunKang": rgb=0x29466b; break;
                case "KongRong": rgb=0xe26499; break;
                case "TaoQian": rgb=0x24c7b6; break;
                case "YuanShu": rgb=0xff8622; break;
                case "Wu": case "SunJian": case "SunCe": case "SunQuan": rgb=0xf03816; break;
                case "LiuBiao": rgb=0x7731c6; break;
                case "LiuYan": case "LiuZhang": rgb=0x008777; break;
                case "MaTeng": rgb=0xb36325; break;
                case "ShiXie": rgb=0x00a8d4; break;
                case "ZhangLu": rgb=0xc9518b; break;
                case "ZhangXiu": rgb=0x842736; break;
                default:return _state.FactionColor(id);
            }
            return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        }

        /// <summary>영토 오버레이: 소유권이 바뀐 경우에만 다시 그립니다.</summary>
        private void RefreshTerritory()
        {
            if (_territoryImg == null || _state == null ||
                _data == null || _data.Cities == null) return;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            List<ProceduralMapBackgroundProvider.TerritoryCity> list =
                new List<ProceduralMapBackgroundProvider.TerritoryCity>();
            foreach (City c in _data.Cities)
            {
                if (c == null) continue;
                CityState cs;
                string owner = _state.Cities.TryGetValue(c.id, out cs)
                    ? cs.OwnerFactionId : "Neutral";
                sb.Append(owner).Append(';');
                _districtIndex[c.id]=(ushort)(list.Count+1);
                list.Add(new ProceduralMapBackgroundProvider.TerritoryCity
                {
                    Lon = c.longitude,
                    Lat = c.latitude,
                    FactionId = owner,
                    Color = MapColor(owner),
                    IsPlayer = owner == _state.PlayerFactionId,
                    Neutral = owner == "Neutral",
                });
            }
            string sig = _state.PlayerFactionId+"|"+sb.ToString();
            if (sig == _territorySig) return;
            _territorySig = sig;
            Texture2D tex = ProceduralMapBackgroundProvider
                .RenderTerritory(list, Project,
                    new Vector2(MapWidth, MapHeight),out _district);
            _territoryImg.color = Color.white;
            _planet.Territory(tex,_territoryOn);
            Sprite old = _territoryImg.sprite;
            _territoryImg.sprite = Sprite.Create(tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
            if (old != null)
            {
                if (old.texture != null) Destroy(old.texture);
                Destroy(old);
            }
        }

        private void ToggleTerritory()
        {
            _territoryOn = !_territoryOn;
            if (_territoryImg != null)
                _planet.Territory(_territoryImg.sprite?_territoryImg.sprite.texture:null,_territoryOn);
            if (_territoryBtnText != null)
                _territoryBtnText.text = L.Get(_territoryOn
                    ? "territory_on" : "territory_off");
        }

        /// <summary>범례 상자는 지도 위에서 제거했습니다.
        /// 세력별 도시 수는 오른쪽 패널(도시 미선택 시)에 표시합니다.</summary>
        public void RefreshLegend()
        {
        }

        public MapView Build(RectTransform root, GameData data)
        {
            _data = data ?? new GameData();
            ComputeBounds();
            var sites=_data.Cities?.Where(c=>c!=null && !string.IsNullOrEmpty(c.id)).ToList();
            _focus=sites!=null && sites.Count>0?
                new Vector2(sites.Average(c=>c.longitude),sites.Average(c=>c.latitude)):new Vector2(112.68f,33.2f);

            _viewport = UiFactory.CreatePanel(root, "MapViewport",
                new Color(.84f,.79f,.67f,1f));
            _viewport.anchorMin = Vector2.zero;
            _viewport.anchorMax = Vector2.one;
            _viewport.offsetMin = new Vector2(12f, 12f);
            _viewport.offsetMax = new Vector2(-12f, -12f);
            _viewport.gameObject.AddComponent<RectMask2D>();
            // 드래그/줌 이벤트를 받기 위해 이 컴포넌트를 뷰포트에 붙입니다.
            MapView handler = _viewport.gameObject.AddComponent<MapView>();
            Canvas.ForceUpdateCanvases();
            var frame=_viewport.rect;
            if(frame.width>0 && frame.height>0)MapHeight=MapWidth*frame.height/frame.width;
            handler.MapHeight=MapHeight;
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

            MapBackgrounds.Build(_mapRoot, Project);
            var terrain=_mapRoot.Find("Terrain") ?? _mapRoot.Find("MapBackgroundImage");
            terrain.gameObject.SetActive(false); // retain the original geographic sprite for the locator
            var world=new GameObject("World",typeof(RectTransform),typeof(RawImage));
            world.transform.SetParent(_mapRoot,false);
            UiFactory.Stretch((RectTransform)world.transform);
            world.GetComponent<RawImage>().raycastTarget=false;
            handler._planet=world.AddComponent<CampaignProjection>();
            handler._playerFocus=handler._focus=_focus;
            handler._planet.Build(_mapRoot.sizeDelta,_focus,terrain.GetComponent<Image>().sprite.texture);
            foreach (City c in _data.Cities)
                if(c!=null && !string.IsNullOrEmpty(c.id))
                    handler._cityPos[c.id]=_cityPos[c.id]=handler._planet.Position(c.longitude,c.latitude);
            var terrRt=UiFactory.CreatePanel(_mapRoot,"Territory",Color.clear);
            terrRt.gameObject.SetActive(false);
            handler._territoryImg=terrRt.GetComponent<Image>();
            handler.DrawConnections();
            DrawCities(handler);

            Text hint = UiFactory.CreateText(root, "MapHint",
                L.IsEnglish?"Drag to rotate · Zoom for tax routes":"드래그로 회전 · 확대하면 조세 행렬 표시", 15, Color.white);
            hint.gameObject.AddComponent<Shadow>();
            hint.raycastTarget=false;
            UiFactory.SetRect(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -16f), new Vector2(400f, 22f));

            Button terrBtn = UiFactory.CreateButton(root,
                "TerritoryToggle", L.Get("territory_on"), 15,
                UiFactory.Panel, handler.ToggleTerritory);
            RectTransform terrBtnRt =
                terrBtn.GetComponent<RectTransform>();
            terrBtnRt.anchorMin = terrBtnRt.anchorMax =
                Vector2.one;
            terrBtnRt.pivot = new Vector2(1f, 1f);
            terrBtnRt.anchoredPosition = new Vector2(-18f, -24f);
            terrBtnRt.sizeDelta = new Vector2(150f, 36f);
            var reset=UiFactory.CreateButton(root,"Recenter",L.IsEnglish?"Locate":"내 위치",15,UiFactory.Panel,handler.Recenter);
            var resetRt=(RectTransform)reset.transform;
            resetRt.anchorMin=resetRt.anchorMax=resetRt.pivot=Vector2.one;
            resetRt.anchoredPosition=new Vector2(-175,-24);
            resetRt.sizeDelta=new Vector2(70,36);
            var overview=UiFactory.CreateButton(root,"Overview",L.IsEnglish?"All":"전체",15,UiFactory.Panel,()=>{
                handler._zoom=handler._fit*.68f;
                handler.ApplyZoomScale();
            });
            var overviewRt=(RectTransform)overview.transform;
            overviewRt.anchorMin=overviewRt.anchorMax=overviewRt.pivot=Vector2.one;
            overviewRt.anchoredPosition=new Vector2(-252,-24);
            overviewRt.sizeDelta=new Vector2(70,36);
            handler._territoryBtnText =
                terrBtn.GetComponentInChildren<Text>();

            _detailPanel = UiFactory.CreatePanel(root, "CityDetail", UiFactory.Panel);
            _detailPanel.anchorMin = new Vector2(0.71f, 0f);
            _detailPanel.anchorMax = Vector2.one;
            _detailPanel.offsetMin = new Vector2(6f, 12f);
            _detailPanel.offsetMax = new Vector2(-12f, -12f);
            handler._detailPanel = _detailPanel;
            _detailPanel.gameObject.SetActive(false);
            var dismiss=UiFactory.CreateButton(_detailPanel,"Dismiss",L.IsEnglish?"Close":"닫기",16,UiFactory.PanelLight,
                ()=>handler._detailPanel.gameObject.SetActive(false));
            var dr=(RectTransform)dismiss.transform;
            dr.anchorMin=dr.anchorMax=new Vector2(.5f,1);
            dr.sizeDelta=new Vector2(100,36);dr.anchoredPosition=new Vector2(0,-20);
            handler._detailContent = BuildDetailScroll(_detailPanel);
            dr.SetAsLastSibling();
            _detailContent = handler._detailContent;

            handler._cityDots.Clear();
            foreach (KeyValuePair<string, Image> kv in _cityDots)
                handler._cityDots[kv.Key] = kv.Value;
            handler._capitalMarks.Clear();
            foreach (KeyValuePair<string, GameObject> kv in _capitalMarks)
                handler._capitalMarks[kv.Key] = kv.Value;
            handler._playerMarks.Clear();
            foreach (KeyValuePair<string, GameObject> kv in _playerMarks)
                handler._playerMarks[kv.Key] = kv.Value;
            handler._officerMark = CreateOfficerMark(_mapRoot);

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

            handler._zoomScaled.AddRange(_zoomScaled);
            if (handler._officerMark != null)
                handler._zoomScaled.Add(
                    handler._officerMark.GetComponent<RectTransform>());
            ShowCity(null);
            FitToViewport();
            handler._fit=handler._zoom = _zoom; // 스크롤 줌이 초기 배율에서 이어지도록 동기화
            handler.ApplyZoomScale();
            return handler;
        }

        /// <summary>오른쪽 패널을 스크롤 가능하게 만듭니다.
        /// 내용이 길어도 버튼이 잘리지 않고 휠/드래그로 닿습니다.</summary>
        private static RectTransform BuildDetailScroll(RectTransform panel)
        {
            RectTransform viewport = UiFactory.CreatePanel(panel,
                "DetailViewport", new Color(0f, 0f, 0f, 0f));
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = new Vector2(-14f, 0f);
            viewport.gameObject.AddComponent<RectMask2D>();

            GameObject contentGo = new GameObject("DetailContent",
                typeof(RectTransform));
            contentGo.transform.SetParent(viewport, false);
            RectTransform content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 600f);

            // 스크롤바 (항상 표시)
            RectTransform track = UiFactory.CreatePanel(panel,
                "DetailScrollbar", new Color(0.22f, 0.22f, 0.26f, 1f));
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = Vector2.one;
            track.pivot = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(-12f, 4f);
            track.offsetMax = new Vector2(-2f, -4f);
            RectTransform handle = UiFactory.CreatePanel(track,
                "Handle", UiFactory.Accent);
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.one;
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;
            Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();

            ScrollRect scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.Permanent;
            return content;
        }

        /// <summary>줌이 커져도 도시 점·라벨이 화면에서 과하게
        /// 커지지 않도록 부분적으로 역스케일합니다.</summary>
        private void LayoutCityLabels()
        {
            if(!_mapRoot || _data==null)return;
            var placed=new List<Rect>();
            var cities=new List<City>(_data.Cities);
            cities.Sort((a,b)=>b.importance!=a.importance?b.importance.CompareTo(a.importance):string.CompareOrdinal(a.id,b.id));
            foreach(var c in cities){
                if(c.importance<4)continue;
                var plate=_mapRoot.Find("Plate_"+c.id) as RectTransform;
                if(!plate)continue;
                Vector2 origin=_cityPos[c.id]*_fit;
                float half=plate.sizeDelta.x*.32f;
                bool fits=false;
                foreach(float offset in new[]{15f,-32f}){
                    var rect=new Rect(origin.x-half-1,origin.y+offset,half*2+2,17);
                    if(placed.Exists(r=>r.Overlaps(rect)))continue;
                    if(_cityPos.Values.Any(p=>rect.Contains(p*_fit)))continue;
                    placed.Add(rect);
                    plate.anchoredPosition=_cityPos[c.id]+Vector2.up*(offset/_fit);
                    plate.SetAsLastSibling();
                    fits=true;break;
                }
                plate.gameObject.SetActive(fits);
            }
        }

        private void ApplyZoomScale()
        {
            _mapRoot.localScale=Vector3.one*_fit;
            if(_planet){
                Vector2 focus=_planet.Zoom<1?_playerFocus:_planet.Focus;
                if(_zoom<_fit)focus=Vector2.Lerp(_playerFocus,new Vector2(_focus.x,29.5f),
                    Mathf.Clamp01((1-_zoom/_fit)/.32f));
                RotateGlobe(focus);
            }
            LayoutCityLabels();
            foreach(var caravan in _caravanMarks.Values)
                if(caravan.Go) caravan.Go.SetActive(_zoom>=1.05f);
            _dotScale = Mathf.Clamp(.62f/_fit,.42f,1.15f)*Mathf.Clamp(_zoom/_fit,.72f,1.15f);
            foreach (RectTransform rt in _zoomScaled)
                if (rt != null)
                    rt.localScale = Vector3.one * _dotScale;
        }

        private void CopyStateFrom(MapView other)
        {
            _data = other._data;
            _minLon = other._minLon; _maxLon = other._maxLon;
            _minLat = other._minLat; _maxLat = other._maxLat;
        }

        private void ComputeBounds()
        {
            // Geographic extent of ChinaRelief and ChinaCoast (WGS84).
            _minLon=85; _maxLon=137; _minLat=15; _maxLat=44;
        }

        private Vector2 Project(float lon, float lat)
        {
            float x = (lon - _minLon) / (_maxLon - _minLon) * MapWidth - MapWidth * 0.5f;
            float y = (lat - _minLat) / (_maxLat - _minLat) * MapHeight - MapHeight * 0.5f;
            return new Vector2(x, y);
        }

        private void DrawConnections()
        {
            var existing=_mapRoot.Find("Connections");
            LineDrawer drawer;
            if(existing){
                drawer=existing.GetComponent<LineDrawer>();
                drawer.Segments.Clear();
                drawer.SegmentColors.Clear();
            } else {
                var go=new GameObject("Connections",typeof(RectTransform));
                go.transform.SetParent(_mapRoot,false);
                UiFactory.Stretch((RectTransform)go.transform);
                drawer=go.AddComponent<LineDrawer>();
                drawer.raycastTarget=false;
            }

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
                    if(!_data.CityById.TryGetValue(conn.to,out var dest))continue;
                    var previous=_cityPos[c.id];
                    bool active=_state!=null && _state.Journeys.Exists(j=>j.Departure<=_state.TurnCount &&
                        j.Owner==_state.PlayerFactionId && ((j.From==c.id&&j.To==dest.id)||(j.From==dest.id&&j.To==c.id)));
                    var tint=active?new Color(.98f,.67f,.13f,1):CrossingColor(conn.crossing);
                    if(!active)tint.a*=_zoom>1.05f?.7f:.29f;
                    var path=CampaignRoad.Get(c,dest).Points;
                    for(int k=1;k<path.Length;k++){
                        var next=_planet.Position(path[k].x,path[k].y);
                        if(previous.x<MapWidth*4 && next.x<MapWidth*4){
                            drawer.Segments.Add(previous);
                            drawer.Segments.Add(next);
                            drawer.SegmentColors.Add(tint);
                        }
                        previous=next;
                    }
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
                default: return new Color(.34f,.22f,.12f,.69f);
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

        private static Sprite _ringSprite;

        /// <summary>속이 빈 링 스프라이트 (내 도시 표시용).</summary>
        private static Sprite RingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int size = 96;
            Texture2D tex = new Texture2D(size, size);
            Vector2 center = new Vector2(size / 2f, size / 2f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) /
                    (size / 2f);
                tex.SetPixel(x, y,
                    d <= 1f && d >= 0.78f ? Color.white : Color.clear);
            }
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f));
            return _ringSprite;
        }

        /// <summary>플레이어 장수 현재 도시 표시 (하늘색 링 + ★).</summary>
        private static GameObject CreateOfficerMark(RectTransform mapRoot)
        {
            GameObject go = new GameObject("PlayerOfficerMark",
                typeof(RectTransform));
            go.transform.SetParent(mapRoot, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(64f, 64f);
            Image ring = go.AddComponent<Image>();
            ring.sprite = RingSprite();
            ring.color = new Color(0.35f, 0.85f, 1f, 0.95f);
            ring.raycastTarget = false;
            Text star = UiFactory.CreateText(rt, "Star", "★", 26,
                new Color(0.35f, 0.85f, 1f), TextAnchor.MiddleCenter);
            star.raycastTarget = false;
            star.rectTransform.anchorMin = star.rectTransform.anchorMax =
                new Vector2(0.5f, 0.5f);
            star.rectTransform.pivot = new Vector2(0.5f, 0f);
            star.rectTransform.anchoredPosition = new Vector2(0f, 30f);
            star.rectTransform.sizeDelta = new Vector2(40f, 30f);
            go.SetActive(false);
            return go;
        }

        private void DrawCities(MapView handler)
        {
            if (_data.Cities == null) return;
            foreach (City c in _data.Cities)
            {
                if (c == null || string.IsNullOrEmpty(c.id) ||
                    !_cityPos.ContainsKey(c.id)) continue;
                float size = 8f + c.importance * 4f; // 중요도 2~5 → 16~28
                float iconSize = size + (c.importance >= 4 ? 5f : 1f);
                // 어두운 테두리 링 (배경 위에서도 점이 보이게)
                GameObject ringGo = new GameObject("CityRing_" + c.id,
                    typeof(RectTransform));
                ringGo.transform.SetParent(_mapRoot, false);
                RectTransform ringRt = ringGo.GetComponent<RectTransform>();
                ringRt.anchorMin = ringRt.anchorMax = new Vector2(0.5f, 0.5f);
                ringRt.pivot = new Vector2(0.5f, 0.5f);
                ringRt.anchoredPosition = _cityPos[c.id];
                ringRt.sizeDelta = new Vector2(iconSize + 14f, iconSize + 14f);
                Image ringImg = ringGo.AddComponent<Image>();
                ringImg.sprite = UiTheme.GlowSprite();
                ringImg.color = new Color(0.05f, 0.05f, 0.07f, 0.75f);
                ringImg.raycastTarget = false;
                _zoomScaled.Add(ringRt);

                GameObject go = new GameObject("City_" + c.id, typeof(RectTransform));
                go.transform.SetParent(_mapRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = _cityPos[c.id];
                rt.sizeDelta = new Vector2(iconSize, iconSize);

                Image img = go.AddComponent<Image>();
                // 큰 도시는 성, 작은 도시는 마을 아이콘
                img.sprite = c.importance >= 4
                    ? UiTheme.CastleSprite() : UiTheme.TownSprite();
                img.preserveAspect = true;
                img.color = c.importance >= 5 ? UiFactory.Accent
                    : c.importance >= 4 ? new Color(0.9f, 0.85f, 0.7f)
                    : new Color(0.75f, 0.75f, 0.75f);

                _cityDots[c.id] = img;
                _zoomScaled.Add(rt);
                Button button = go.AddComponent<Button>();
                button.targetGraphic = img;
                City captured = c;
                button.onClick.AddListener(() => handler.SelectCity3D(captured));

                // 수도 표시 ★ (게임 시작 전에는 주 수도, 시작 후에는 세력 수도)
                Text capitalMark = UiFactory.CreateText(_mapRoot,
                    "Capital_" + c.id, "★", 18, UiFactory.Accent,
                    TextAnchor.MiddleCenter);
                capitalMark.raycastTarget = false;
                RectTransform cmRt = capitalMark.rectTransform;
                cmRt.anchorMin = cmRt.anchorMax = new Vector2(0.5f, 0.5f);
                cmRt.pivot = new Vector2(0.5f, 0.5f);
                cmRt.anchoredPosition = _cityPos[c.id] +
                    new Vector2(iconSize * 0.5f + 2f, iconSize * 0.5f + 2f);
                cmRt.sizeDelta = new Vector2(22f, 22f);
                Province prov;
                bool isProvinceCapital =
                    !string.IsNullOrEmpty(c.province) &&
                    _data.ProvinceById.TryGetValue(c.province, out prov) &&
                    prov.capital_city_id == c.id;
                capitalMark.gameObject.SetActive(isProvinceCapital);
                _zoomScaled.Add(cmRt);
                _capitalMarks[c.id] = capitalMark.gameObject;

                if (c.importance >= 4)
                {
                    var plate=UiFactory.CreatePanel(_mapRoot,"Plate_"+c.id,new Color(.11f,.09f,.075f,.9f));
                    plate.GetComponent<Image>().raycastTarget=false;
                    plate.anchorMin=plate.anchorMax=Vector2.one*.5f;
                    plate.pivot=new Vector2(.5f,0);
                    plate.sizeDelta=new Vector2(Mathf.Max(48,L.Name(c).Length*(L.IsEnglish?10:18)+10),25);
                    plate.anchoredPosition=_cityPos[c.id]+new Vector2(0,iconSize*.5f+1);
                    _zoomScaled.Add(plate);
                    Text label = UiFactory.CreateText(plate, "Label_" + c.id,
                        L.Name(c), 17, Color.white, TextAnchor.MiddleCenter);
                    label.raycastTarget = false;
                    RectTransform lrt = label.rectTransform;
                    UiFactory.Stretch(lrt);
                    Shadow shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = Color.black;
                    shadow.effectDistance = new Vector2(1f, -1f);
                }

                // 내 도시 표시 (기본 꺼짐, RefreshColors에서 켬):
                // 금색 링 + ▼ + 이름표. 기본 줌에서도 보이게 크게.
                GameObject markGo = new GameObject("PlayerMark_" + c.id,
                    typeof(RectTransform));
                markGo.transform.SetParent(_mapRoot, false);
                RectTransform markRt = markGo.GetComponent<RectTransform>();
                markRt.anchorMin = markRt.anchorMax = new Vector2(0.5f, 0.5f);
                markRt.pivot = new Vector2(0.5f, 0.5f);
                markRt.anchoredPosition = _cityPos[c.id];
                float markSize = size + 13f;
                markRt.sizeDelta = new Vector2(markSize, markSize);
                Image markRing = markGo.AddComponent<Image>();
                markRing.sprite = RingSprite();
                markRing.color = new Color(1f, 0.78f, 0.15f, 0.95f);
                markRing.raycastTarget = false;
                Text arrow = UiFactory.CreateText(markRt, "Arrow", "▼", 24,
                    new Color(1f, 0.78f, 0.15f), TextAnchor.MiddleCenter);
                arrow.raycastTarget = false;
                arrow.gameObject.SetActive(false);
                arrow.rectTransform.anchorMin =
                    arrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                arrow.rectTransform.pivot = new Vector2(0.5f, 0f);
                arrow.rectTransform.anchoredPosition =
                    new Vector2(0f, markSize * 0.5f - 2f);
                arrow.rectTransform.sizeDelta = new Vector2(36f, 28f);
                Text nameLabel = UiFactory.CreateText(markRt, "Name",
                    L.Name(c), 20, new Color(1f, 0.85f, 0.35f),
                    TextAnchor.MiddleCenter);
                nameLabel.gameObject.SetActive(false);
                nameLabel.raycastTarget = false;
                nameLabel.fontStyle = FontStyle.Bold;
                nameLabel.rectTransform.anchorMin =
                    nameLabel.rectTransform.anchorMax =
                    new Vector2(0.5f, 0.5f);
                nameLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
                nameLabel.rectTransform.anchoredPosition =
                    new Vector2(0f, -markSize * 0.5f - 2f);
                nameLabel.rectTransform.sizeDelta = new Vector2(110f, 26f);
                Shadow nameShadow =
                    nameLabel.gameObject.AddComponent<Shadow>();
                nameShadow.effectColor = Color.black;
                nameShadow.effectDistance = new Vector2(1f, -1f);
                markGo.SetActive(false);
                _playerMarks[c.id] = markGo;
                _zoomScaled.Add(markRt);
            }
        }

        private void FitToViewport()
        {
            Canvas.ForceUpdateCanvases();
            float w = _viewport.rect.width;
            float h = _viewport.rect.height;
            if (w <= 0f || h <= 0f) { _zoom = 0.55f; }
            else _zoom = Mathf.Max(w / MapWidth, h / MapHeight);
            _mapRoot.localScale = Vector3.one * _zoom;
            _mapRoot.anchoredPosition=Vector2.zero;
        }

        // --- 팬/줌 (뷰포트에 붙은 인스턴스가 받음) ---

        public void OnPointerDown(PointerEventData eventData)
        {
            _dragStartPointer = eventData.position;
            if(_planet)_dragStartPos=_planet.Focus;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if(InTransit || BattleMapOverlay.Showing || !_planet || !_mapRoot.gameObject.activeInHierarchy || Input.touchCount>1 || _zoom<_fit-.0001f)return;
            Canvas canvas=GetComponentInParent<Canvas>();
            var delta=(eventData.position-_dragStartPointer)/(canvas?canvas.scaleFactor:1)/_zoom;
            RotateGlobe(_dragStartPos-delta*(15f/MapHeight));
        }

        private void RotateGlobe(Vector2 focus)
        {
            focus.x=Mathf.Clamp(focus.x,94,127);
            focus.y=Mathf.Clamp(focus.y,16,42);
            float zoom=_zoom/_fit;
            if(_planet.Focus==focus && Mathf.Approximately(_planet.Zoom,zoom))return;
            _planet.Look(focus,zoom);
            foreach(var c in _data.Cities){
                if(c==null || !_cityDots.TryGetValue(c.id,out var dot))continue;
                var pos=_planet.Position(c.longitude,c.latitude);
                var delta=pos-_cityPos[c.id];
                _cityPos[c.id]=pos;
                dot.rectTransform.anchoredPosition=pos;
                ((RectTransform)_mapRoot.Find("CityRing_"+c.id)).anchoredPosition=pos;
                ((RectTransform)_capitalMarks[c.id].transform).anchoredPosition+=delta;
                ((RectTransform)_playerMarks[c.id].transform).anchoredPosition=pos;
            }
            if(_selected!=null)_highlight.anchoredPosition=_cityPos[_selected.id];
            if(_state!=null && _state.IsOfficerMode && _state.OfficerCity.TryGetValue(_state.PlayerOfficerId,out var home)
                && _cityPos.TryGetValue(home,out var at))((RectTransform)_officerMark.transform).anchoredPosition=at;
            DrawConnections();

            LayoutCityLabels();
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (_mapRoot == null || InTransit || BattleMapOverlay.Showing) return;
            float factor = eventData.scrollDelta.y > 0f ? ZoomStep : 1f / ZoomStep;
                _zoom = Mathf.Clamp(_zoom * factor, _fit*.68f, Mathf.Max(_fit,MaxZoom));
            ApplyZoomScale();
        }

        // --- 도시 정보 패널 ---

        private float _pinchStartDistance;
        private float _pinchStartZoom;

        private void Update()
        {
            if(InTransit)TickTravel(Time.unscaledDeltaTime);
            else if(columns.Count>0 && _mapRoot.gameObject.activeInHierarchy)DrawColumns(0);
            if (_highlight != null && _highlight.gameObject.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.12f;
                _highlight.localScale = Vector3.one * pulse;
            }
            float markPulse = 1f + Mathf.Sin(Time.time * 3f) * 0.07f;
            foreach (GameObject mark in _playerMarks.Values)
                if (mark.activeSelf)
                    mark.transform.localScale =
                        Vector3.one * (_dotScale * markPulse);
            if (_officerMark != null && _officerMark.activeSelf)
                _officerMark.transform.localScale =
                    Vector3.one * (_dotScale *
                        (1f + Mathf.Sin(Time.time * 3f + 1.5f) * 0.07f));
            // 조세 행렬 이동 애니메이션 (수도를 향해 천천히 전진)
            float caravanExtra = (Time.time * 0.006f) % 0.12f;
            if(_zoom>=1.05f && _mapRoot && _mapRoot.gameObject.activeInHierarchy)
                foreach (CaravanMark mark in _caravanMarks.Values)
                    PositionCaravan(mark, caravanExtra);
            if(!InTransit && !BattleMapOverlay.Showing)HandlePinchZoom();
        }

        /// <summary>모바일 두 손가락 핀치 줌. 지도 중심 기준 확대/축소.</summary>
        private void HandlePinchZoom()
        {
            if (_mapRoot == null || Input.touchCount != 2 || (_cityView && _cityView.isActiveAndEnabled)) return;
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
                    _fit*.68f, Mathf.Max(_fit,MaxZoom));
                ApplyZoomScale();
            }
            if (a.phase == TouchPhase.Ended || b.phase == TouchPhase.Ended ||
                a.phase == TouchPhase.Canceled || b.phase == TouchPhase.Canceled)
                _pinchStartDistance = 0f;
        }

        /// <summary>명령 버튼 라벨: 첫 줄 명령·비용, 둘째 줄 담당 장수(작게).
        /// 한 줄에 다 넣으면 좁은 패널에서 줄바꿈이 버튼 밖으로 넘칩니다.</summary>
        private static string CommandLabel(string name, int cost, Officer executor)
        {
            string label = name + " \u00b7 " + cost;
            if (executor != null)
                label += "\n<size=12>" + L.Name(executor) + "</size>";
            return label;
        }

        /// <summary>도시 명령 버튼 라벨: 담당 장수 + 기대 효과 등급,
        /// 완료/담당 없음이면 사유를 표시합니다.</summary>
        private string CommandLabelFor(string name, int cost,
            Officer executor, GameState.CityCommand command, bool done)
        {
            string label = name + " \u00b7 " + cost;
            if (done)
                label += "\n<size=12>" + L.Get("cmd_done") + "</size>";
            else if (executor != null)
                label += "\n<size=12>" + L.Name(executor) + " \u00b7 " +
                    L.F("effect_grade", GameState.CommandEffectGrade(
                        _state.CommandEffectScore(executor, command))) +
                    "</size>";
            else
                label += "\n<size=12>" +
                    L.Get("no_officer_available") + "</size>";
            return label;
        }


        /// <summary>
        /// 도시 쿼터뷰 전경: 템플릿 레이아웃으로 그리고 시장·주점·
        /// 자택 건물을 누르면 해당 화면으로 진입합니다.
        /// </summary>
        private void ShowCityQuarter(City c)
        {
            if (_cityView) _cityView.CloseView();
            RectTransform parent =
                transform.parent as RectTransform ??
                GetComponent<RectTransform>();
            CityState cs;
            _state.Cities.TryGetValue(c.id, out cs);
            bool isCapital = _state.PlayerFaction != null &&
                _state.PlayerFaction.Def != null &&
                _state.PlayerFaction.Def.capital_city_id == c.id;
            CityQuarterLayout layout = CityQuarterView.Generate(
                c, cs, isCapital);

            GameObject go = new GameObject("CityQuarterModal",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform root = go.GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.10f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.Name(c) + " — " + L.Get("quarter_city_view"),
                27, UiFactory.Accent, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition =
                new Vector2(0, 338);
            title.rectTransform.sizeDelta = new Vector2(1150, 38);

            RectTransform arena = UiFactory.CreatePanel(root,
                "QuarterArena", new Color(0, 0, 0, 0));
            arena.anchorMin = new Vector2(0.5f, 0.5f);
            arena.anchorMax = new Vector2(0.5f, 0.5f);
            arena.pivot = new Vector2(0.5f, 0.5f);
            arena.anchoredPosition = new Vector2(0, -16);
            arena.sizeDelta = new Vector2(
                CityQuarterView.ArenaW, CityQuarterView.ArenaH);
            Image arenaImg = arena.GetComponent<Image>();
            if (arenaImg != null) arenaImg.raycastTarget = false;

            City captured = c;
            var quarterCommoners =
                TaxCaravanSystem.CityCommoners(_state, captured.id);
            QuarterBuildingLayout officeLayout =
                layout.Find(QuarterBuilding.Office);
            Vector2 officePos = officeLayout != null
                ? officeLayout.Pos : new Vector2(0f, 160f);
            // 조종 장수: 장수제 본인(같은 도시) 우선, 없으면
            // 이 도시에 있는 플레이어 군주. 둘 다 없으면
            // 건물 클릭 즉시 진입으로 폴백합니다.
            Officer controllable = null;
            if (_state.PlayerOfficer != null &&
                _state.OfficersIn(captured.id).Contains(
                    _state.PlayerOfficer))
                controllable = _state.PlayerOfficer;
            else
            {
                Officer ruler = _state.RulerOf(
                    _state.PlayerFactionId);
                if (ruler != null &&
                    _state.OfficersIn(captured.id).Contains(ruler))
                    controllable = ruler;
            }
            RectTransform capturedParent = parent;
            GameObject capturedGo = go;
            CityQuarterView.Render(arena, layout,
                new CityQuarterView.RenderOptions
                {
                    Mode = QuarterMode.CityLife,
                    ControllableOfficerId = controllable != null
                        ? controllable.id : null,
                    // 플레이어가 사는 도시면 자택을 '내 자택'으로 표시
                    PlayerHomeCity = controllable != null,
                    PlaceCommands = kind => QuarterPlaceCommands(
                        root, capturedParent, capturedGo, captured,
                        kind, quarterCommoners, officePos),
                    ShowLabels = true,
                    Month = _state.Month,
                    State = _state,
                    CityId = captured.id,
                    Commoners = quarterCommoners,
                    OnCommonerClick = (commoner, pos) =>
                        ShowCommonerPanel(root, captured, commoner,
                            pos, false),
                    OnOfficerRaid = (officer, commoner, pos,
                        watched, showResult) =>
                        HandleOfficerRaidBubble(root, captured,
                            officer, commoner, pos, watched,
                            showResult),
                    // 모든 건물이 이동 목표입니다. 도착하면
                    // 장소 명령 패널이 활성화됩니다.
                    Clickable = kind => true,
                    OnBuildingClick = kind =>
                    {
                        // 관청/궁전 건물 앞 약탈: 순찰병 최대 100명
                        if (kind == QuarterBuilding.Office ||
                            kind == QuarterBuilding.Palace)
                        {
                            if (quarterCommoners.Count > 0)
                                ShowCommonerPanel(root, captured,
                                    quarterCommoners[0], officePos,
                                    true);
                            return;
                        }
                        Destroy(go);
                        if (kind == QuarterBuilding.Residence)
                            ResidenceView.Show(parent, _state,
                                captured, msg =>
                                {
                                    if (_onStateChanged != null)
                                        _onStateChanged();
                                    ShowCity(captured);
                                });
                        else
                            CityLifeView.ShowVenue(parent, _state,
                                captured,
                                kind == QuarterBuilding.Tavern ? 1
                                : kind == QuarterBuilding.Academy
                                    ? 2 : 0,
                                msg =>
                                {
                                    RefreshColors();
                                    if (_onStateChanged != null)
                                        _onStateChanged();
                                    ShowCity(captured);
                                });
                    },
                });

            Text hint = UiFactory.CreateText(root, "Hint",
                L.Get("quarter_hint"), 16, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            hint.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            hint.rectTransform.anchoredPosition =
                new Vector2(0, -338);
            hint.rectTransform.sizeDelta = new Vector2(1150, 30);
            LuoyangView.Offer(root, _state, cs, controllable, kind =>
            {
                Destroy(go);
                Action<string> refresh = msg =>
                {
                    RefreshColors();
                    _onStateChanged?.Invoke();
                    ShowCity(captured);
                };
                if (kind == QuarterBuilding.Residence)
                    ResidenceView.Show(parent, _state, captured, refresh);
                else
                    CityLifeView.ShowVenue(parent, _state, captured,
                        kind == QuarterBuilding.Tavern ? 1 : kind == QuarterBuilding.Academy ? 2 : 0, refresh);
            });
            UiFactory.CreateBackButton(root, () => Destroy(go));
        }



        /// <summary>
        /// 도시 생활 장소별 명령. 플레이어 장수가 장소 앞까지
        /// 걸어가 닿거나 건물을 클릭해 도착하면 활성화됩니다.
        /// 첩보 잠입(SpyMission)에서는 이 목록 자체가 호출되지
        /// 않으므로 타국 미션 중 도시 명령이 뜨지 않습니다.
        /// </summary>
        private System.Collections.Generic.List<QuarterPlaceCommand>
            QuarterPlaceCommands(RectTransform quarterRoot,
                RectTransform parent, GameObject quarterGo,
                City city, QuarterBuilding kind,
                System.Collections.Generic.List<CityCommoner>
                    commoners, Vector2 officePos)
        {
            var list =
                new System.Collections.Generic.List<
                    QuarterPlaceCommand>();
            CityState cs;
            _state.Cities.TryGetValue(city.id, out cs);
            bool own = cs != null &&
                cs.OwnerFactionId == _state.PlayerFactionId;
            System.Action<System.Action> openVenue = show =>
            {
                Destroy(quarterGo);
                show();
            };
            System.Action<string, int> venue = (labelKey, venueKind) =>
                list.Add(new QuarterPlaceCommand
                {
                    Label = L.Get(labelKey),
                    OnClick = () => openVenue(() =>
                        CityLifeView.ShowVenue(parent, _state, city,
                            venueKind, msg =>
                            {
                                RefreshColors();
                                if (_onStateChanged != null)
                                    _onStateChanged();
                                ShowCity(city);
                            })),
                });
            // 직접 미니게임 명령 (담당·완료·자금으로 활성 판정)
            System.Action<string, GameState.CityCommand,
                System.Action> manual =
                (labelKey, command, show) =>
            {
                Officer executor = own
                    ? _state.BestOfficerForCommand(city.id,
                        _state.PlayerFactionId, command) : null;
                bool done = cs != null &&
                    _state.CityCommandDoneThisTurn(cs, command);
                list.Add(new QuarterPlaceCommand
                {
                    Label = CommandLabelFor(L.Get(labelKey),
                        GameState.CommandCost(command), executor,
                        command, done),
                    Enabled = own && !done && executor != null &&
                        _state.PlayerFaction != null &&
                        _state.PlayerFaction.Gold >=
                            GameState.CommandCost(command),
                    OnClick = () => openVenue(show),
                });
            };
            System.Action<string, GameState.CityCommand> auto =
                (labelKey, command) =>
            {
                Officer executor = own
                    ? _state.BestOfficerForCommand(city.id,
                        _state.PlayerFactionId, command) : null;
                bool done = cs != null &&
                    _state.CityCommandDoneThisTurn(cs, command);
                list.Add(new QuarterPlaceCommand
                {
                    Label = CommandLabelFor(L.Get(labelKey),
                        GameState.CommandCost(command), executor,
                        command, done),
                    Enabled = own && !done && executor != null &&
                        _state.PlayerFaction != null &&
                        _state.PlayerFaction.Gold >=
                            GameState.CommandCost(command),
                    OnClick = () =>
                    {
                        _state.ExecuteCityCommand(
                            _state.PlayerFactionId, city.id, command,
                            new System.Random());
                        RefreshColors();
                        if (_onStateChanged != null)
                            _onStateChanged();
                        Destroy(quarterGo);
                        ShowCityQuarter(city);
                    },
                });
            };
            System.Action<RectTransform, string> back =
                (par, msg) =>
                {
                    RefreshColors();
                    if (_onStateChanged != null) _onStateChanged();
                    ShowCity(city);
                };

            switch (kind)
            {
                case QuarterBuilding.Farm:
                    manual("cmd_cultivate_manual",
                        GameState.CityCommand.Cultivate, () =>
                            FarmMinigameView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    auto("cmd_cultivate_auto",
                        GameState.CityCommand.Cultivate);
                    break;
                case QuarterBuilding.Shops:
                    manual("cmd_commerce_manual",
                        GameState.CityCommand.Commerce, () =>
                            CommerceRouletteView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    auto("cmd_commerce_auto",
                        GameState.CityCommand.Commerce);
                    break;
                case QuarterBuilding.Market:
                    venue("life_market", 0);
                    manual("cmd_search_manual",
                        GameState.CityCommand.Search, () =>
                            SearchSlotView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    break;
                case QuarterBuilding.Tavern:
                    venue("life_tavern", 1);
                    break;
                case QuarterBuilding.Academy:
                    venue("life_academy", 2);
                    break;
                case QuarterBuilding.Residence:
                    list.Add(new QuarterPlaceCommand
                    {
                        Label = L.Get("life_residence"),
                        OnClick = () => openVenue(() =>
                            ResidenceView.Show(parent, _state, city,
                                msg => back(parent, msg))),
                    });
                    break;
                case QuarterBuilding.Barracks:
                    manual("cmd_train_manual",
                        GameState.CityCommand.Train, () =>
                            TrainingMinigameView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    manual("cmd_train_yabawi",
                        GameState.CityCommand.Train, () =>
                            ShellGameView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    manual("cmd_conscript_manual",
                        GameState.CityCommand.Conscript, () =>
                            GemConscriptView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    auto("cmd_train_auto",
                        GameState.CityCommand.Train);
                    break;
                case QuarterBuilding.Warehouse:
                    manual("cmd_develop_manual",
                        GameState.CityCommand.Develop, () =>
                            JuiceSortView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    auto("cmd_develop",
                        GameState.CityCommand.Develop);
                    break;
                case QuarterBuilding.Office:
                case QuarterBuilding.Palace:
                    manual("cmd_security_manual",
                        GameState.CityCommand.Pacify, () =>
                            SecurityDefenseView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    auto("cmd_pacify",
                        GameState.CityCommand.Pacify);
                    list.Add(new QuarterPlaceCommand
                    {
                        Label = L.Get("prison_title") + " (" +
                            _state.PrisonOccupancyOf(city.id) +
                            "/" + _state.PrisonCapacityOf(city.id) +
                            ")",
                        OnClick = () => openVenue(() =>
                            PrisonView.Show(parent, _state, city,
                                msg => back(parent, msg))),
                    });
                    if (commoners != null && commoners.Count > 0)
                        list.Add(new QuarterPlaceCommand
                        {
                            Label = L.Get(
                                "quarter_office_raid"),
                            OnClick = () => ShowCommonerPanel(
                                quarterRoot, city, commoners[0],
                                officePos, true),
                        });
                    break;
                case QuarterBuilding.Houses:
                    auto("cmd_pacify",
                        GameState.CityCommand.Pacify);
                    manual("cmd_search_manual",
                        GameState.CityCommand.Search, () =>
                            SearchSlotView.Show(parent, _state,
                                city, msg => back(parent, msg)));
                    break;
                default:
                    break; // 랜드마크·성문: 명령 없음
            }
            return list;
        }

        /// <summary>
        /// 도시 전경 장수 약탈 말풍선 처리. 클릭(watched)이면
        /// 순찰 무장과의 실제 일기토를 관전하고 그 결과로
        /// 정산합니다. 안 누르면 자동 정산하고 결과만 말풍선으로
        /// 보여줍니다. 플레이어 세력 장수는 클릭했을 때만
        /// 실행되고, 안 누르면 참은 것으로 처리합니다.
        /// </summary>
        private void HandleOfficerRaidBubble(
            RectTransform quarterRoot, City city, Officer actor,
            CityCommoner commoner, Vector2 pos, bool watched,
            System.Action<string> showResult)
        {
            if (actor == null || commoner == null ||
                showResult == null) return;
            string actorFactionId;
            _state.OfficerFaction.TryGetValue(actor.id,
                out actorFactionId);
            bool playerFaction =
                actorFactionId == _state.PlayerFactionId;
            if (playerFaction && !watched)
            {
                showResult(L.Get("quarter_raid_refrained"));
                return;
            }
            int privates = OfficerLife.PrivateTroopsOf(
                _state, actor.id);
            if (privates <= 0)
            {
                showResult(L.Get("quarter_raid_no_troops"));
                return;
            }
            QuarterBuildingLayout officeB =
                CityQuarterView.Generate(city,
                    _state.Cities.ContainsKey(city.id)
                        ? _state.Cities[city.id] : null, false)
                    .Find(QuarterBuilding.Office);
            Vector2 officePos = officeB != null
                ? officeB.Pos : new Vector2(0f, 160f);
            int patrol = TaxCaravanSystem.PatrolTroopsAt(
                _state, city.id,
                Vector2.Distance(pos, officePos), false);
            commoner.GuardTroops = patrol;
            int participating = Math.Max(1, (privates + 99) / 100);
            System.Func<TaxRaidResult, string> resultText =
                result =>
            {
                if (result == null)
                    return L.Get("quarter_raid_no_troops");
                string family = TaxCaravanSystem
                    .ResolveFamilyAuto(_state, result,
                        new System.Random());
                if (_onStateChanged != null) _onStateChanged();
                RefreshColors();
                if (!result.Won)
                    return result.Imprisoned
                        ? L.Get("quarter_raid_result_prison")
                        : L.F("quarter_raid_result_lose",
                            result.ConfiscatedGold);
                string text = L.F("quarter_raid_result_win",
                    result.GoldLoot);
                if (commoner.Female && family != null)
                    text += " " + L.F(
                        "quarter_raid_result_family",
                        L.IsEnglish ? commoner.NameEn
                                    : commoner.NameKo);
                return text;
            };
            if (!watched)
            {
                TaxRaidResult auto = TaxCaravanSystem
                    .RaidCommonerForActor(_state, commoner, actor,
                        actorFactionId, new System.Random());
                showResult(resultText(auto));
                return;
            }
            Officer patrolOfficer =
                TaxCaravanSystem.PatrolOfficer(_state, commoner);
            var lines = new System.Collections.Generic
                .List<DialogueLine>();
            if (commoner.Female)
                lines.Add(new DialogueLine(
                    L.IsEnglish ? commoner.NameEn
                                : commoner.NameKo,
                    L.Get("commoner_help_line"),
                    new CommonWomanProfile
                    {
                        FaceSeed = commoner.FaceSeed,
                        Charm = commoner.Charm,
                        Intelligence = commoner.Intelligence,
                        Politics = commoner.Politics,
                        Housekeeping = commoner.Housekeeping,
                    }));
            else
                lines.Add(new DialogueLine(
                    L.IsEnglish ? commoner.NameEn
                                : commoner.NameKo,
                    L.Get("commoner_help_line"),
                    "male_" + (commoner.FaceSeed % 120 + 1)
                        .ToString("00")));
            lines.Add(new DialogueLine(patrolOfficer,
                L.Get("commoner_patrol_arrive")));
            DialogueScroll.Show(quarterRoot, lines, () =>
            {
                BattleScreenView.Show(quarterRoot,
                    new ManualBattleSetup
                    {
                        State = _state,
                        CityName = L.Name(city),
                        Attacker = actor,
                        Defender = patrolOfficer,
                        AttackerTroops = participating,
                        DefenderTroops = patrol,
                        AttackerPrivateTroops = participating,
                        DefenderPrivateTroops = 0,
                        DuelOnly = true,
                        Spectate = true,
                        DuelAttackerSoldiers = participating,
                        DuelDefenderSoldiers = patrol,
                        AttackerColor = _state.FactionColor(
                            actorFactionId ?? ""),
                        DefenderColor = new Color(
                            0.35f, 0.45f, 0.75f),
                        OnComplete = battle =>
                        {
                            TaxRaidResult result =
                                TaxCaravanSystem
                                    .RaidCommonerManualForActor(
                                        _state, commoner, actor,
                                        actorFactionId, patrol,
                                        battle, participating,
                                        new System.Random());
                            showResult(resultText(result));
                        },
                    });
            });
        }

        /// <summary>도시 백성 클릭: 초상화·능력치와 약탈 버튼.
        /// 여자면 승리 후 정실/측실/하인/놓아주기 처우 선택.</summary>
        private void ShowCommonerPanel(RectTransform quarterRoot,
            City city, CityCommoner commoner, Vector2 pos,
            bool atOffice)
        {
            GameObject go = new GameObject("CommonerModal",
                typeof(RectTransform));
            go.transform.SetParent(quarterRoot, false);
            RectTransform root = go.GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);

            RectTransform card = UiFactory.CreatePanel(root,
                "Card", UiFactory.PanelLight);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(620f, 560f);

            Officer actor = TaxCaravanSystem.RaidActor(_state);
            int privates = actor != null
                ? OfficerLife.PrivateTroopsOf(_state, actor.id) : 0;
            // 관청에서 가까울수록 순찰병이 많고 관청 앞은 최대 100명
            QuarterBuildingLayout officeB =
                CityQuarterView.Generate(city,
                    _state.Cities.ContainsKey(city.id)
                        ? _state.Cities[city.id] : null, false)
                    .Find(QuarterBuilding.Office);
            Vector2 officePos = officeB != null
                ? officeB.Pos : new Vector2(0f, 160f);
            float officeDistance = Vector2.Distance(pos, officePos);
            int patrol = TaxCaravanSystem.PatrolTroopsAt(
                _state, city.id, officeDistance, atOffice);
            commoner.GuardTroops = patrol;
            commoner.OfficeDistance = officeDistance;
            commoner.AtOffice = atOffice;
            Officer patrolOfficer =
                TaxCaravanSystem.PatrolOfficer(_state, commoner);
            int participating = Math.Max(1,
                (privates + 99) / 100); // 사병 1/100 참여
            bool own = commoner.FactionId == _state.PlayerFactionId;
            bool enemy = !own && commoner.FactionId != "Neutral" &&
                DiplomacyAdvisor.AtWar(_state,
                    _state.PlayerFactionId, commoner.FactionId);

            Text title = UiFactory.CreateText(card, "Title",
                (commoner.IsMerchant ? "🧮 " :
                    commoner.Female ? "👩 " : "👨 ") +
                L.Get(atOffice ? "commoner_office_title"
                    : commoner.IsMerchant
                        ? "commoner_merchant_title"
                        : "commoner_citizen_title"),
                27, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            UiFactory.SetRect(title.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, -14f), new Vector2(-16f, 38f),
                true);

            // 초상화 (여자 120종 / 남자 120종 가상 풀)
            if (commoner.Female)
            {
                var profile = new CommonWomanProfile
                {
                    FaceSeed = commoner.FaceSeed,
                    Charm = commoner.Charm,
                    Intelligence = commoner.Intelligence,
                    Politics = commoner.Politics,
                    Housekeeping = commoner.Housekeeping,
                };
                CommonWomanPortraitView portrait =
                    CommonWomanPortraitView.Create(card, 170f,
                        profile);
                UiFactory.SetRect(
                    portrait.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f, -64f),
                    new Vector2(170f, 170f));
            }
            else
            {
                string pid = "male_" +
                    (commoner.FaceSeed % 120 + 1).ToString("00");
                Sprite sprite = ArtLoader.LoadSprite(
                    "Commercial/VirtualPortraits/" + pid);
                RectTransform face = UiFactory.CreatePanel(card,
                    "Face", Color.white);
                UiFactory.SetRect(face, new Vector2(0f, 1f),
                    new Vector2(0f, 1f), new Vector2(28f, -64f),
                    new Vector2(170f, 170f));
                Image faceImg = face.GetComponent<Image>();
                if (faceImg != null && sprite != null)
                {
                    faceImg.sprite = sprite;
                    faceImg.preserveAspect = true;
                }
            }

            Text body = UiFactory.CreateText(card, "Body",
                L.F("commoner_body",
                    L.IsEnglish ? commoner.NameEn
                                : commoner.NameKo,
                    L.Get(commoner.IsMerchant
                        ? (commoner.Female
                            ? "commoner_merchant_female"
                            : "commoner_merchant_male")
                        : (commoner.Female
                            ? "commoner_female"
                            : "commoner_male")),
                    commoner.Gold, patrol,
                    commoner.Charm, commoner.Intelligence,
                    commoner.Politics, commoner.Housekeeping) +
                "\n" + L.F("commoner_patrol_line",
                    L.Name(patrolOfficer),
                    patrolOfficer.stats.might, patrol,
                    privates, participating) +
                "\n\n" + L.Get(own ? "commoner_own_warn"
                    : enemy ? "commoner_enemy_note"
                    : "commoner_peaceful_warn"),
                19, UiFactory.TextMain, TextAnchor.UpperLeft);
            UiFactory.SetRect(body.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(218f, -70f), new Vector2(-20f, 210f),
                true);

            float y = -292f;
            Button raid = UiFactory.CreateButton(card, "Raid",
                privates > 0
                    ? L.F("commoner_raid_button", participating)
                    : L.Get("tax_raid_no_troops"),
                19, UiFactory.Panel, () =>
                {
                    Destroy(go);
                    // 민간인 "도와주세요" -> 순찰 무장 등장 ->
                    // 유저 무장 vs 순찰 무장 일기토 화면 진행.
                    // 사병은 1/100만 참여하고 순찰병은 전원 투입.
                    var lines = new System.Collections.Generic
                        .List<DialogueLine>();
                    if (commoner.Female)
                        lines.Add(new DialogueLine(
                            L.IsEnglish ? commoner.NameEn
                                        : commoner.NameKo,
                            L.Get("commoner_help_line"),
                            new CommonWomanProfile
                            {
                                FaceSeed = commoner.FaceSeed,
                                Charm = commoner.Charm,
                                Intelligence =
                                    commoner.Intelligence,
                                Politics = commoner.Politics,
                                Housekeeping =
                                    commoner.Housekeeping,
                            }));
                    else
                        lines.Add(new DialogueLine(
                            L.IsEnglish ? commoner.NameEn
                                        : commoner.NameKo,
                            L.Get("commoner_help_line"),
                            "male_" + (commoner.FaceSeed % 120 + 1)
                                .ToString("00")));
                    lines.Add(new DialogueLine(patrolOfficer,
                        L.Get("commoner_patrol_arrive")));
                    DialogueScroll.Show(quarterRoot, lines, () =>
                    {
                        BattleScreenView.Show(quarterRoot,
                            new ManualBattleSetup
                            {
                                State = _state,
                                CityName = L.Name(city),
                                Attacker = actor,
                                Defender = patrolOfficer,
                                AttackerTroops = participating,
                                DefenderTroops = patrol,
                                AttackerPrivateTroops =
                                    participating,
                                DefenderPrivateTroops = 0,
                                DuelOnly = true,
                                DuelAttackerSoldiers =
                                    participating,
                                DuelDefenderSoldiers = patrol,
                                AttackerColor =
                                    _state.FactionColor(
                                        _state.PlayerFactionId),
                                DefenderColor = new Color(
                                    0.35f, 0.45f, 0.75f),
                                OnComplete = battle =>
                                {
                                    TaxRaidResult result =
                                        TaxCaravanSystem
                                            .RaidCommonerManual(
                                                _state, commoner,
                                                patrol, battle,
                                                participating,
                                                new System.Random());
                                    if (_onStateChanged != null)
                                        _onStateChanged();
                                    RefreshColors();
                                    if (result != null)
                                        ShowCommonerResult(
                                            quarterRoot, city,
                                            commoner, result);
                                },
                            });
                    });
                });
            raid.interactable = privates > 0;
            UiFactory.SetRect(raid.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(28f, y), new Vector2(-28f, 54f), true);
            y -= 68f;
            Button close = UiFactory.CreateButton(card, "Close",
                L.Get("back"), 18, UiFactory.Panel,
                () => Destroy(go));
            UiFactory.SetRect(close.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(28f, y), new Vector2(-28f, 48f), true);
        }

        private void ShowCommonerResult(RectTransform quarterRoot,
            City city, CityCommoner commoner,
            TaxRaidResult result)
        {
            GameObject go = new GameObject("CommonerResultModal",
                typeof(RectTransform));
            go.transform.SetParent(quarterRoot, false);
            RectTransform root = go.GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            RectTransform card = UiFactory.CreatePanel(root,
                "Card", UiFactory.PanelLight);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(620f, 600f);

            Text body = UiFactory.CreateText(card, "Body",
                L.F("tax_raid_result", result.Message,
                    result.PrivateBefore, result.PrivateAfter,
                    Mathf.RoundToInt(
                        result.Battle.AttackerHpRatio * 100f)),
                20, UiFactory.TextMain, TextAnchor.UpperLeft);
            UiFactory.SetRect(body.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(28f, -24f), new Vector2(-28f, 150f),
                true);
            float y = -190f;
            System.Action finish = () =>
            {
                Destroy(go);
                Destroy(quarterRoot.gameObject);
                ShowCityQuarter(city);
            };
            if (result.Won && commoner.Female)
            {
                var profile = new CommonWomanProfile
                {
                    FaceSeed = commoner.FaceSeed,
                    Charm = commoner.Charm,
                    Intelligence = commoner.Intelligence,
                    Politics = commoner.Politics,
                    Housekeeping = commoner.Housekeeping,
                };
                CommonWomanPortraitView portrait =
                    CommonWomanPortraitView.Create(card, 130f,
                        profile);
                UiFactory.SetRect(
                    portrait.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f, y), new Vector2(130f, 130f));
                Text choice = UiFactory.CreateText(card, "Choice",
                    L.F("commoner_female_choice",
                        L.IsEnglish ? commoner.NameEn
                                    : commoner.NameKo) +
                    "\n" + L.F("common_woman_profile",
                        L.IsEnglish ? commoner.NameEn
                                    : commoner.NameKo,
                        L.Get("commoner_female"),
                        profile.Charm, profile.Intelligence,
                        profile.Politics, profile.Housekeeping),
                    18, UiFactory.Accent, TextAnchor.UpperLeft);
                UiFactory.SetRect(choice.rectTransform,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(174f, y), new Vector2(-20f, 130f),
                    true);
                y -= 146f;
                string[] choices =
                    { "primary", "secondary", "servant", "release" };
                foreach (string c in choices)
                {
                    string capturedChoice = c;
                    Button b = UiFactory.CreateButton(card,
                        "CommonerFamily_" + c,
                        L.Get(c == "release" ? "family_release"
                            : "family_" + c),
                        18, UiFactory.Panel, () =>
                        {
                            TaxCaravanSystem.ResolveFamily(
                                _state, result, capturedChoice);
                            if (_onStateChanged != null)
                                _onStateChanged();
                            finish();
                        });
                    UiFactory.SetRect(
                        b.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(28f, y),
                        new Vector2(-28f, 46f), true);
                    y -= 56f;
                }
            }
            else
            {
                Button back = UiFactory.CreateButton(card, "Back",
                    L.Get("back"), 18, UiFactory.Panel,
                    () => finish());
                UiFactory.SetRect(back.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(28f, y), new Vector2(-28f, 48f),
                    true);
            }
        }

        private LuoyangView _cityView;
        private ushort[] _district;
        private Texture2D _districtTexture;
        private readonly Dictionary<string,ushort> _districtIndex=new Dictionary<string,ushort>();
        private CaravanStage _carts;
        private void OnDestroy(){
            if(_districtTexture)Destroy(_districtTexture);
            _carts?.Dispose();
        }
        public void LeaveCity()
        {
            if (_cityView) _cityView.CloseView();
            if (_detailPanel) _detailPanel.gameObject.SetActive(false);
        }
        private void CityTools(City c)
        {
            var root=(RectTransform)_cityView.transform.parent;
            var cmd=UiFactory.CreateButton(root,"CityCommands",L.IsEnglish?"Commands":"도시 명령",16,UiFactory.PanelLight,
                ()=>{_detailPanel.gameObject.SetActive(!_detailPanel.gameObject.activeSelf);
                     if(_detailPanel.gameObject.activeSelf)_detailPanel.SetAsLastSibling();});
            var t=(RectTransform)cmd.transform;
            t.anchorMin=t.anchorMax=Vector2.up;
            t.anchoredPosition=new Vector2(208,-36); t.sizeDelta=new Vector2(112,42);
            var locator=CreateLocator(root,LeaveCity);
            locator.texture=DrawLocator(c.id,false);
        }

        private RawImage _mainLocator;
        private string _displayedCity;
        private void RefreshLocator()
        {
            if(!_planet || _district==null || (_mainLocator && _displayedCity==_trackedCity))return;
            if(!_mainLocator)_mainLocator=CreateLocator(_viewport,Recenter);
            _displayedCity=_trackedCity;
            _mainLocator.texture=DrawLocator(_trackedCity,true);
        }

        private static RawImage CreateLocator(RectTransform root,UnityEngine.Events.UnityAction action)
        {
            var globe=UiFactory.CreatePanel(root,"Globe",new Color(.23f,.15f,.09f));
            globe.anchorMin=globe.anchorMax=Vector2.right;
            globe.sizeDelta=new Vector2(156,156);
            globe.anchoredPosition=new Vector2(-88,144);
            globe.GetComponent<Image>().sprite=CityGlobe.Disc;
            var inner=UiFactory.CreatePanel(globe,"Earth",Color.white);
            UiFactory.Stretch(inner);
            inner.offsetMin=Vector2.one*4;inner.offsetMax=-Vector2.one*4;
            inner.GetComponent<Image>().sprite=CityGlobe.Disc;
            inner.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var area=new GameObject("CityArea",typeof(RectTransform),typeof(RawImage));
            area.transform.SetParent(inner,false);
            UiFactory.Stretch((RectTransform)area.transform);
            var raw=area.GetComponent<RawImage>();
            raw.raycastTarget=false;
            var button=globe.gameObject.AddComponent<Button>();
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(action);
            return raw;
        }

        private Texture DrawLocator(string cityId,bool main)
        {
            int w=_territoryImg.sprite.texture.width,h=_territoryImg.sprite.texture.height;
            if(!_districtTexture)_districtTexture=new Texture2D(w,h,TextureFormat.RGBA32,true);
            var pixels=new Color32[_district.Length];
            if(cityId!=null && _districtIndex.TryGetValue(cityId,out ushort index)){
                for(int k=0;k<pixels.Length;k++){
                    if(_district[k]!=index)continue;
                    bool edge=k<w || k>=pixels.Length-w || k%w==0 || k%w==w-1 ||
                        _district[k-1]!=index || _district[k+1]!=index ||
                        _district[k-w]!=index || _district[k+w]!=index;
                    pixels[k]=edge?new Color32(119,19,11,255):new Color32(245,51,18,255);
                }
            }
            _districtTexture.SetPixels32(pixels);
            _districtTexture.Apply();
            return _planet.Locator(_districtTexture,main);
        }

        private void SelectCity3D(City c)
        {
            if (_state!=null && _state.InCustody) return;
            if (_state==null)return;
            LeaveCity();
            ShowCity(c);
            if (!_state.Cities.TryGetValue(c.id, out var cs)) return;
            if (_cityView) _cityView.CloseView();
            var parent = transform.parent as RectTransform;
            bool own = cs.OwnerFactionId == _state.PlayerFactionId;
            Officer visitor = null;
            if (own)
            {
                var officers = _state.OfficersIn(c.id);
                var ruler = _state.RulerOf(_state.PlayerFactionId);
                if (_state.PlayerOfficer != null && officers.Contains(_state.PlayerOfficer))
                    visitor = _state.PlayerOfficer;
                else if (ruler != null && officers.Contains(ruler)) visitor = ruler;
            }
            _cityView = LuoyangView.Open(_viewport, _state, cs, visitor, kind =>
            {
                Action<string> refresh = msg =>
                {
                    RefreshColors();
                    _onStateChanged?.Invoke();
                    ShowCity(c);
                };
                if (kind == QuarterBuilding.Residence)
                    ResidenceView.Show(parent, _state, c, refresh);
                else
                    CityLifeView.ShowVenue(parent, _state, c,
                        kind == QuarterBuilding.Tavern ? 1 : kind == QuarterBuilding.Academy ? 2 : 0, refresh);
            }, spectator: !own);
            _viewport.SetAsLastSibling();
            _mapRoot.gameObject.SetActive(false);
            if(_mainLocator)_mainLocator.transform.parent.parent.gameObject.SetActive(false);
            _cityView.OnClosed=()=>{
                _mapRoot.gameObject.SetActive(true);
                if(_mainLocator)_mainLocator.transform.parent.parent.gameObject.SetActive(true);
                Recenter();
                _viewport.SetAsFirstSibling();
                _detailPanel.gameObject.SetActive(false);
            };
            CityTools(c);
            if(own)RideButton(c);
        }

        private void ShowCity(City c)
        {
            if (_cityView && (_selected != c || !_cityView.Matches(_state))) _cityView.CloseView();
            _selected = c;
            if (_highlight != null)
            {
                Vector2 pos = Vector2.zero;
                bool show = c != null && _cityPos.TryGetValue(c.id, out pos);
                _highlight.gameObject.SetActive(show);
                if (show) _highlight.anchoredPosition = pos;
            }
            if (_detailPanel == null || (_state!=null && _state.InCustody)) return;
            RectTransform panel = _detailContent != null
                ? _detailContent : _detailPanel;
            // 도시 선택: 오른쪽 패널 슬라이드인
            if (c != null && _detailPanel.gameObject.activeSelf)
                UiTransitions.SlideInFromRight(_detailPanel);
            foreach (Transform child in panel)
                Destroy(child.gameObject);

            if (c == null)
            {
                string text = L.Get("select_city_hint");
                if (_state != null)
                {
                    text += "\n\n" + L.Get("my_city_marker") +
                        (_state.IsOfficerMode
                            ? "\n" + L.Get("player_officer_marker") : "") +
                        "\n\n" + L.Get("faction_city_counts");
                    List<FactionState> alive = new List<FactionState>();
                    foreach (FactionState f in _state.Factions.Values)
                        if (f.Alive && _state.CitiesOf(f.Id).Count > 0)
                            alive.Add(f);
                    alive.Sort((a, b) => _state.CitiesOf(b.Id).Count
                        .CompareTo(_state.CitiesOf(a.Id).Count));
                    foreach (FactionState f in alive)
                        text += "\n" +
                            (f.Id == _state.PlayerFactionId ? "▶ " : "· ") +
                            L.Name(f.Def) + " " +
                            _state.CitiesOf(f.Id).Count;
                }
                Text hint = UiFactory.CreateText(panel, "Hint",
                    text, 17, UiFactory.TextSub);
                UiFactory.SetRect(hint.rectTransform, new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(16f, -20f),
                    new Vector2(-16f, 560f), true);
                if (_detailContent != null)
                    _detailContent.sizeDelta = new Vector2(0f, 600f);
                return;
            }

            float y = -50f;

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
                if (intel != null && (intel.DistrictOnly || intel.CityId != c.id)) intel = null;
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
                Text gameInfo = UiFactory.CreateText(panel, "GameInfo",
                    gameInfoText, 17, UiFactory.Accent);
                UiFactory.SetRect(gameInfo.rectTransform, new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(16f, y), new Vector2(-16f, 76f), true);
                y -= 84f;

                var records = _state.DistrictReports.FindAll(r => r.Owner == _state.PlayerFactionId &&
                    !isMine && _state.Cities.ContainsKey(r.CityId) && r.Target == cs.OwnerFactionId && r.Expires > _state.TurnCount);
                if (isMine || records.Count > 0)
                {
                    if (isMine) records.Add(DistrictIntel.Capture(_state, cs, _state.PlayerFactionId, District.All, 0));
                    records.Reverse();
                    foreach (var record in records)
                    {
                        var reportButton = UiFactory.CreateButton(panel, "DistrictReport",
                            (L.IsEnglish ? "District report · " : "도시 조사 보고서 · ") +
                            L.Name(_state.Cities[record.CityId].Def)+" · "+L.YearMonthText(record.Year,record.Month), 16, UiFactory.PanelLight,
                            () => DistrictPanel.Show(transform.parent as RectTransform, _state.Cities[record.CityId], record));
                        UiFactory.SetRect(reportButton.GetComponent<RectTransform>(),
                            new Vector2(0,1), Vector2.one, new Vector2(16,y), new Vector2(-16,44),true);
                        y -= 50;
                    }
                }
                // 자동 담당관과 능력치 비례 상한 표시/지정 (내 도시)
                if (isMine)
                {
                    Officer designated =
                        EconomyUnits.DesignatedAutoOfficer(_state, cs);
                    string officerLabel = designated != null
                        ? L.Name(designated) : L.Get("auto_officer_auto");
                    Text autoInfo = UiFactory.CreateText(panel,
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
                        new Vector2(16f, y), new Vector2(-16f, 60f), true);
                    y -= 64f;
                    City capturedCity2 = c;
                    Button assignButton = UiFactory.CreateIconButton(
                        panel, "Cmd_AutoOfficer", MenuIcon.Auto,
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
                        new Vector2(16f, y), new Vector2(-16f, 36f), true);
                    y -= 42f;
                }

                // 첩자 미션: 적 도시에서 핀볼 미니게임으로 정보 획득
                if (!isMine && cs.OwnerFactionId != "Neutral")
                {
                    string spyAbsent;
                    CounselAdvice spyAdvice = AdvisorCounsel.Spy(
                        _state, cs.Id, cs.OwnerFactionId, out spyAbsent);
                    y -= AdvisorCounsel.AddChipAt(panel, spyAdvice,
                        spyAbsent, y);
                    AdvisorCounsel.Speak(
                        transform.parent as RectTransform ??
                            GetComponent<RectTransform>(),
                        spyAdvice, _state,
                        "spy_" + cs.OwnerFactionId);
                    City capturedCity = c;
                    var activeSpy = _state.SpyTrips.Find(t => !t.Returned &&
                        t.Owner == _state.PlayerFactionId && t.Target == cs.OwnerFactionId);
                    Officer spy = activeSpy == null ? _state.BestSpyOfficer(_state.PlayerFactionId) : null;
                    string label = CommandLabel(
                        L.Get("spy_mission_button"),
                        GameState.SpyMissionCost, spy);
                    if (activeSpy != null)
                        label = L.F("spy_assigned", L.Name(_state.Data.OfficerById[activeSpy.OfficerId]),
                            activeSpy.ReturnDay - _state.TurnCount * SpyDispatch.MonthDays);
                    Button spyButton = UiFactory.CreateIconButton(panel,
                        "Cmd_Spy", MenuIcon.Spy, label, 16,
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
                    spyButton.interactable = spy != null &&
                        _state.PlayerFaction != null &&
                        _state.PlayerFaction.Gold >=
                            GameState.SpyMissionCost;
                    UiFactory.SetRect(spyButton.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 44f), true);
                    y -= 50f;
                    // 첩자 잠입 액션: 직접 들어가 건물 정보를 캐고
                    // 탈출 (핀볼과 선택 가능, 패스는 화면 안에서)
                    string infLabel = CommandLabel(
                        L.Get("spy_mission_inf_button"),
                        GameState.SpyMissionCost, spy);
                    Button infButton = UiFactory.CreateIconButton(panel,
                        "Cmd_SpyInfiltration", MenuIcon.Spy, infLabel,
                        16, new Color(0.22f, 0.42f, 0.34f),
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
                            SpyInfiltrationView.Show(parent, _state,
                                capturedCity, msg =>
                                {
                                    RefreshColors();
                                    if (_onStateChanged != null)
                                        _onStateChanged();
                                    ShowCity(capturedCity);
                                });
                        });
                    var city3D = UiFactory.CreateButton(panel, "Spy3D",
                        L.IsEnglish ? "3D infiltration · 300" : "3D 잠입 · 금 300", 17,
                        new Color(.08f,.36f,.36f), () =>
                        {
                            RectTransform parent = transform.parent as RectTransform;
                            if (_cityView) _cityView.CloseView();
                            LuoyangView.Open(parent, _state, cs, spy, null, msg =>
                            {
                                RefreshColors();
                                _onStateChanged?.Invoke();
                                ShowCity(capturedCity);
                                var report = _state.DistrictReports.FindLast(r => r.Owner == _state.PlayerFactionId &&
                                    r.CityId == cs.Id && r.Turn == _state.TurnCount);
                                if (!_state.InCustody) DistrictPanel.Show(parent, cs, report ?? new DistrictIntel {Year=_state.Year, Month=_state.Month, Text=""}, msg);
                            });
                        });
                    city3D.interactable = spyButton.interactable;
                    UiFactory.SetRect(city3D.GetComponent<RectTransform>(),
                        new Vector2(0,1), Vector2.one, new Vector2(16,y), new Vector2(-16,44),true);
                    y -= 50f;
                    infButton.interactable = spy != null &&
                        _state.PlayerFaction != null &&
                        _state.PlayerFaction.Gold >=
                            GameState.SpyMissionCost;
                    UiFactory.SetRect(
                        infButton.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 44f), true);
                    y -= 50f;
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
                    string label = L.Name(o) +
                        (age >= 0 ? "(" + L.AgeText(age) + ")" : "") +
                        " · " + L.Get("loyalty") + " " +
                        _state.LoyaltyOf(o.id) + " · " + L.Get("stamina") +
                        " " + EconomyUnits.StaminaOf(_state, o.id) +
                        (EconomyUnits.IllnessOf(_state, o.id) > 0
                            ? " · " + EconomyUnits.IllnessLabel(_state, o.id)
                            : "") +
                        (isMine
                            ? " · " + (_state.OfficerActedThisTurn(o.id)
                                ? "✔ " + L.Get("action_done")
                                : "● " + L.Get("action_ready"))
                            : "");
                    Button ob = UiFactory.CreateButton(panel,
                        "Officer_" + o.id, label, 14, UiFactory.PanelLight,
                        () => ShowOfficerActions(capturedOfficer, capturedCity));
                    UiFactory.SetRect(ob.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 34f), true);
                    y -= 40f;
                }

                // 자기 도시 명령 버튼 (개발/징병/수색/민심/개간/상업 자동, 2열)
                // 자동개간/자동상업 구독이 켜져 있으면 미니게임 없이 자동
                // 유지되고, 직접 고를 때만 미니게임이 열립니다.
                if (cs.OwnerFactionId == _state.PlayerFactionId)
                {
                    string cmdAbsent;
                    CounselAdvice cmdAdvice =
                        AdvisorCounsel.CityCommand(_state, cs,
                            out cmdAbsent);
                    y -= AdvisorCounsel.AddChipAt(panel, cmdAdvice,
                        cmdAbsent, y);
                    AdvisorCounsel.Speak(
                        transform.parent as RectTransform ??
                            GetComponent<RectTransform>(),
                        cmdAdvice, _state, "citycmd_" + c.id);
                    _cmdAdvice = cmdAdvice;
                    Text cmdTitle = UiFactory.CreateText(panel, "CmdTitle",
                        L.Get("city_commands"), 17, UiFactory.TextMain);
                    UiFactory.SetRect(cmdTitle.rectTransform, new Vector2(0f, 1f),
                        new Vector2(1f, 1f), new Vector2(16f, y),
                        new Vector2(-16f, 24f), true);
                    y -= 30f;
                    // 담당 배치 계획: 명령마다 서로 다른 장수, 효과 합 최대
                    var cmdPlan = _state.OptimalCommandAssignments(
                        c.id, _state.PlayerFactionId);
                    {
                        City capturedCity = c;
                        Button optButton = UiFactory.CreateIconButton(
                            panel, "Cmd_Optimize", MenuIcon.Auto,
                            L.Get("optimize_assignment"), 15,
                            UiFactory.PanelLight, () =>
                            {
                                _state.ClearCommandOfficers(
                                    capturedCity.id);
                                ShowCity(capturedCity);
                            });
                        UiFactory.SetRect(
                            optButton.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 36f),
                            true);
                        y -= 42f;
                    }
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
                    MenuIcon[] cmdIcons =
                    {
                        MenuIcon.Develop, MenuIcon.Conscript,
                        MenuIcon.Search, MenuIcon.Pacify,
                        MenuIcon.Cultivate, MenuIcon.Commerce,
                        MenuIcon.Train,
                    };
                    for (int i = 0; i < commands.Length; i++)
                    {
                        GameState.CityCommand capturedCmd = commands[i];
                        City capturedCity = c;
                        Officer executor;
                        cmdPlan.TryGetValue(capturedCmd, out executor);
                        bool cmdDone = _state.CityCommandDoneThisTurn(
                            cs, capturedCmd);
                        string label = AdvisorCounsel.Badge(
                            CommandLabelFor(L.Get(cmdKeys[i]),
                            GameState.CommandCost(capturedCmd), executor,
                            capturedCmd, cmdDone),
                            _cmdAdvice, capturedCmd.ToString());
                        Button cb = UiFactory.CreateIconButton(panel,
                            "Cmd_" + capturedCmd, cmdIcons[i], label, 15,
                            UiFactory.Accent,
                            () =>
                            {
                                _state.ExecuteCityCommand(
                                    _state.PlayerFactionId, capturedCity.id,
                                    capturedCmd, new System.Random());
                                RefreshColors();
                                if (_onStateChanged != null) _onStateChanged();
                                ShowCity(capturedCity);
                            }, 40f);
                        cb.interactable = !cmdDone && executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(capturedCmd);
                        RectTransform crt = cb.GetComponent<RectTransform>();
                        crt.anchorMin = new Vector2(i % 2 == 0 ? 0f : 0.5f, 1f);
                        crt.anchorMax = new Vector2(i % 2 == 0 ? 0.5f : 1f, 1f);
                        crt.pivot = new Vector2(0f, 1f);
                        crt.offsetMin = new Vector2(i % 2 == 0 ? 16f : 4f, y - 46f);
                        crt.offsetMax = new Vector2(i % 2 == 0 ? -4f : -16f, y);
                        if (i % 2 == 1) y -= 52f;
                    }
                    if (commands.Length % 2 == 1) y -= 52f;
                    // 직접 도시개발: 색깔 주스 옮겨담기
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            capturedCity.id, _state.PlayerFactionId,
                            GameState.CityCommand.Develop);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Develop);
                        string label = CommandLabelFor(
                            L.Get("cmd_develop_manual"),
                            GameState.CommandCost(
                                GameState.CityCommand.Develop), executor,
                            GameState.CityCommand.Develop, directDone);
                        Button jb = UiFactory.CreateIconButton(panel,
                            "Cmd_JuiceSort", MenuIcon.Develop, label, 16,
                            new Color(0.45f, 0.32f, 0.58f),
                            () =>
                            {
                                CityState juiceState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out juiceState) ||
                                    _state.CityCommandDoneThisTurn(
                                        juiceState,
                                        GameState.CityCommand.Develop) ||
                                    executor == null ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Develop))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                JuiceSortView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        jb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Develop);
                        UiFactory.SetRect(jb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                    // 직접 징병: 보석 슈팅 (떨어진 보석이 병사로 행진)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(
                            capturedCity.id, _state.PlayerFactionId,
                            GameState.CityCommand.Conscript);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Conscript);
                        string label = CommandLabelFor(
                            L.Get("cmd_conscript_manual"),
                            GameState.CommandCost(
                                GameState.CityCommand.Conscript), executor,
                            GameState.CityCommand.Conscript, directDone);
                        Button gb = UiFactory.CreateIconButton(panel,
                            "Cmd_GemConscript", MenuIcon.Conscript, label,
                            16, new Color(0.55f, 0.30f, 0.30f),
                            () =>
                            {
                                CityState gemState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out gemState) ||
                                    _state.CityCommandDoneThisTurn(
                                        gemState,
                                        GameState.CityCommand.Conscript) ||
                                    executor == null ||
                                    _state.PlayerFaction == null ||
                                    _state.PlayerFaction.Gold <
                                        GameState.CommandCost(
                                            GameState.CityCommand.Conscript))
                                {
                                    ShowCity(capturedCity);
                                    return;
                                }
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                GemConscriptView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        RefreshColors();
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        gb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Conscript);
                        UiFactory.SetRect(gb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                    // 직접 개간: 팜 미니게임 (담당 정치 비례 자동 상한을 넘어 95까지)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(

                            capturedCity.id, _state.PlayerFactionId,

                            GameState.CityCommand.Cultivate);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Cultivate);
                        string label = CommandLabelFor(L.Get("cmd_cultivate_manual"),
                            GameState.CommandCost(
                                GameState.CityCommand.Cultivate), executor,
                            GameState.CityCommand.Cultivate, directDone);
                        Button fb = UiFactory.CreateIconButton(panel,
                            "Cmd_Farm", MenuIcon.Cultivate, label, 16,
                            new Color(0.35f, 0.55f, 0.28f),
                            () =>
                            {
                                CityState farmState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out farmState) ||
                                    _state.CityCommandDoneThisTurn(
                                        farmState,
                                        GameState.CityCommand.Cultivate) ||
                                    executor == null ||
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
                        fb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Cultivate);
                        UiFactory.SetRect(fb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                    // 직접 치안: 타워디펜스 (담당 능력 비례 자동 상한을 넘어 상승)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(

                            capturedCity.id, _state.PlayerFactionId,

                            GameState.CityCommand.Pacify);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Pacify);
                        string label = CommandLabelFor(L.Get("cmd_security_manual"),
                            GameState.CommandCost(
                                GameState.CityCommand.Pacify), executor,
                            GameState.CityCommand.Pacify, directDone);
                        Button tb = UiFactory.CreateIconButton(panel,
                            "Cmd_Defense", MenuIcon.Security, label, 16,
                            new Color(0.40f, 0.36f, 0.55f),
                            () =>
                            {
                                CityState defenseState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out defenseState) ||
                                    _state.CityCommandDoneThisTurn(
                                        defenseState,
                                        GameState.CityCommand.Pacify) ||
                                    executor == null ||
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
                        tb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Pacify);
                        UiFactory.SetRect(tb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                    // 도시 전경 (쿼터뷰): 건물 클릭으로 진입
                    {
                        City capturedCity = c;
                        Button qb = UiFactory.CreateIconButton(panel,
                            "Cmd_Quarter", MenuIcon.Map,
                            L.IsEnglish ? "2D view" : "2D 전경", 16,
                            new Color(0.30f, 0.45f, 0.40f),
                            () => ShowCityQuarter(capturedCity));
                        UiFactory.SetRect(qb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(0.5f, 1f),
                            new Vector2(16f, y), new Vector2(-4f, 40f),
                            true);
                        int prisonerCount = _state
                            .PrisonOccupancyOf(capturedCity.id);
                        Button pb = UiFactory.CreateIconButton(panel,
                            "Cmd_Prison", MenuIcon.Security,
                            L.Get("prison_title") + " (" +
                            prisonerCount + "/" +
                            _state.PrisonCapacityOf(
                                capturedCity.id) + ")", 16,
                            new Color(0.32f, 0.30f, 0.38f),
                            () =>
                            {
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                PrisonView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(pb.GetComponent<RectTransform>(),
                            new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                            new Vector2(4f, y), new Vector2(-16f, 40f),
                            true);
                        y -= 46f;
                    }
                    // 시장(명품 구입) / 주점(장수 만남): 장수 생활
                    {
                        City capturedCity = c;
                        Button mb = UiFactory.CreateIconButton(panel,
                            "Cmd_Market", MenuIcon.Market,
                            L.Get("life_market"), 16,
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
                            new Vector2(0f, 1f),
                            new Vector2(0.25f, 1f),
                            new Vector2(16f, y), new Vector2(-4f, 40f),
                            true);
                        Button vb = UiFactory.CreateIconButton(panel,
                            "Cmd_Tavern", MenuIcon.Tavern,
                            L.Get("life_tavern"), 16,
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
                            new Vector2(0.25f, 1f),
                            new Vector2(0.50f, 1f),
                            new Vector2(4f, y), new Vector2(-4f, 40f),
                            true);
                        Button ab = UiFactory.CreateIconButton(panel,
                            "Cmd_Academy", MenuIcon.Codex,
                            L.Get("life_academy"), 16,
                            new Color(0.24f, 0.42f, 0.40f),
                            () =>
                            {
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                CityLifeView.ShowVenue(parent, _state,
                                    capturedCity, 2, msg =>
                                    {
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(ab.GetComponent<RectTransform>(),
                            new Vector2(0.50f, 1f),
                            new Vector2(0.75f, 1f),
                            new Vector2(4f, y), new Vector2(-4f, 40f),
                            true);
                        Button hb = UiFactory.CreateIconButton(panel,
                            "Cmd_Residence", MenuIcon.Residence,
                            L.Get("life_residence"), 16,
                            new Color(0.34f, 0.46f, 0.38f),
                            () =>
                            {
                                RectTransform parent =
                                    transform.parent as RectTransform ??
                                    GetComponent<RectTransform>();
                                ResidenceView.Show(parent, _state,
                                    capturedCity, msg =>
                                    {
                                        if (_onStateChanged != null)
                                            _onStateChanged();
                                        ShowCity(capturedCity);
                                    });
                            });
                        UiFactory.SetRect(hb.GetComponent<RectTransform>(),
                            new Vector2(0.75f, 1f), new Vector2(1f, 1f),
                            new Vector2(4f, y), new Vector2(-16f, 40f),
                            true);
                        y -= 46f;
                    }
                    // 직접 탐색: 슬롯머신 (자동탐색 구독은 수치만)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(

                            capturedCity.id, _state.PlayerFactionId,

                            GameState.CityCommand.Search);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Search);
                        string label = CommandLabelFor(L.Get("cmd_search_manual"),
                            GameState.CommandCost(
                                GameState.CityCommand.Search), executor,
                            GameState.CityCommand.Search, directDone);
                        Button sb = UiFactory.CreateIconButton(panel,
                            "Cmd_Slot", MenuIcon.Slot, label, 16,
                            new Color(0.42f, 0.32f, 0.55f),
                            () =>
                            {
                                CityState slotState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out slotState) ||
                                    _state.CityCommandDoneThisTurn(
                                        slotState,
                                        GameState.CityCommand.Search) ||
                                    executor == null ||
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
                        sb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Search);
                        UiFactory.SetRect(sb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                    // 직접 상업: 룰렛 (자동상업 구독은 성과 제한,
                    // 지력 계열 도박이라 지력 높은 장수가 유리)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(

                            capturedCity.id, _state.PlayerFactionId,

                            GameState.CityCommand.Commerce);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Commerce);
                        string label = CommandLabelFor(L.Get("cmd_commerce_manual"),
                            GameState.CommandCost(
                                GameState.CityCommand.Commerce), executor,
                            GameState.CityCommand.Commerce, directDone);
                        Button rb = UiFactory.CreateIconButton(panel,
                            "Cmd_Roulette", MenuIcon.Roulette, label, 16,
                            new Color(0.55f, 0.30f, 0.20f),
                            () =>
                            {
                                CityState rouletteState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out rouletteState) ||
                                    _state.CityCommandDoneThisTurn(
                                        rouletteState,
                                        GameState.CityCommand.Commerce) ||
                                    executor == null ||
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
                        rb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Commerce);
                        UiFactory.SetRect(rb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                    // 직접 훈련: 부대 지휘 타이밍 미니게임
                    // (자동훈련은 담당 통솔 비례 상한만 유지)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(

                            capturedCity.id, _state.PlayerFactionId,

                            GameState.CityCommand.Train);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Train);
                        string label = CommandLabelFor(L.Get("cmd_train_manual"),
                            GameState.CommandCost(
                                GameState.CityCommand.Train), executor,
                            GameState.CityCommand.Train, directDone);
                        Button trb = UiFactory.CreateIconButton(panel,
                            "Cmd_Training", MenuIcon.Train, label, 16,
                            new Color(0.28f, 0.42f, 0.50f),
                            () =>
                            {
                                CityState trainState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out trainState) ||
                                    _state.CityCommandDoneThisTurn(
                                        trainState,
                                        GameState.CityCommand.Train) ||
                                    executor == null ||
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
                        trb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Train);
                        UiFactory.SetRect(trb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                    // 직접 훈련 대안: 야바위 (통솔 성장용, 잔 속 주사위
                    // 맞히기. 성과는 훈련 결과와 같은 규칙으로 적용)
                    {
                        City capturedCity = c;
                        Officer executor = _state.BestOfficerForCommand(

                            capturedCity.id, _state.PlayerFactionId,

                            GameState.CityCommand.Train);
                        bool directDone = _state.CityCommandDoneThisTurn(
                            cs, GameState.CityCommand.Train);
                        string label = CommandLabelFor(L.Get("cmd_train_yabawi"),
                            GameState.CommandCost(
                                GameState.CityCommand.Train), executor,
                            GameState.CityCommand.Train, directDone);
                        Button yb = UiFactory.CreateIconButton(panel,
                            "Cmd_Yabawi", MenuIcon.Yabawi, label, 16,
                            new Color(0.50f, 0.38f, 0.22f),
                            () =>
                            {
                                CityState yabawiState;
                                if (!_state.Cities.TryGetValue(
                                        capturedCity.id, out yabawiState) ||
                                    _state.CityCommandDoneThisTurn(
                                        yabawiState,
                                        GameState.CityCommand.Train) ||
                                    executor == null ||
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
                        yb.interactable = !directDone &&
                            executor != null &&
                            _state.PlayerFaction != null &&
                            _state.PlayerFaction.Gold >=
                                GameState.CommandCost(
                                    GameState.CityCommand.Train);
                        UiFactory.SetRect(yb.GetComponent<RectTransform>(),
                            new Vector2(0f, 1f), new Vector2(1f, 1f),
                            new Vector2(16f, y), new Vector2(-16f, 46f),
                            true);
                        y -= 52f;
                    }
                }
            }

            // 전쟁·병력 이동은 연결 도시 목록에서 바로 명령하지 않고
            // 국가 메뉴 > 전쟁에서 고릅니다. 여기서는 이 도시를
            // 출발지로 지정한 전쟁 버튼 하나만 둡니다(국가 열람
            // 가능자만 표시, 군주 아닌 장수에게는 숨김).
            CityState ownState;
            bool isOwnCity = _state != null &&
                _state.Cities.TryGetValue(c.id, out ownState) &&
                ownState.OwnerFactionId == _state.PlayerFactionId;
            if (isOwnCity && _state.PlayerNationTier >= 2 &&
                OnWarMenuRequested != null)
            {
                City capturedCity = c;
                Button warButton = UiFactory.CreateIconButton(panel,
                    "Cmd_War", MenuIcon.War,
                    L.IsEnglish ? "War / Move troops" : "전쟁 · 병력 이동",
                    16, new Color(0.62f, 0.24f, 0.18f),
                    () => OnWarMenuRequested(capturedCity.id));
                UiFactory.SetRect(warButton.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, y), new Vector2(-16f, 46f), true);
                y -= 52f;
            }

            if (_detailContent != null)
                _detailContent.sizeDelta =
                    new Vector2(0f, Mathf.Max(600f, -y + 40f));
            MaybeShowSpyEncounter(c);
            MaybeShowGrudgeEncounter(c);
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


        private bool _grudgeEncounterShowing;

        /// <summary>
        /// 악연(원한 60+)인 장수와 같은 도시에서 지나가다 마주치면
        /// 확률로 일기토를 청합니다. 같은 쌍은 3턴 쿨다운입니다.
        /// </summary>
        private void MaybeShowGrudgeEncounter(City c)
        {
            if (_grudgeEncounterShowing || _spyEncounterShowing ||
                _state == null || c == null || _data == null) return;
            Officer me = _state.PlayerOfficer;
            if (me == null)
            {
                FactionState pf;
                if (_state.Factions.TryGetValue(
                        _state.PlayerFactionId ?? "", out pf) &&
                    pf != null)
                    _data.OfficerById.TryGetValue(
                        pf.RulerOfficerId ?? "", out me);
            }
            if (me == null) return;
            string myCity;
            bool meHere = _state.OfficerCity.TryGetValue(me.id,
                              out myCity) && myCity == c.id;
            if (!meHere)
                foreach (OfficerVisit v in _state.OfficerVisits)
                    if (v.OfficerId == me.id && v.CityId == c.id)
                        meHere = true;
            if (!meHere) return;

            Officer enemy = null;
            int grudge = 0;
            foreach (KeyValuePair<string, int> kv in _state.PairGrudge)
            {
                if (kv.Value < 60) continue;
                string[] parts = kv.Key.Split('>');
                if (parts.Length != 2 || parts[1] != me.id) continue;
                string enemyCity;
                bool here = _state.OfficerCity.TryGetValue(parts[0],
                                out enemyCity) && enemyCity == c.id;
                if (!here)
                    foreach (OfficerVisit v in _state.OfficerVisits)
                        if (v.OfficerId == parts[0] &&
                            v.CityId == c.id)
                            here = true;
                if (!here || _state.DeadOfficers.Contains(parts[0]) ||
                    _state.PrisonerOf.ContainsKey(parts[0])) continue;
                int last;
                if (_state.PairGrudgeLastEncounterTurn.TryGetValue(
                        kv.Key, out last) &&
                    _state.TurnCount - last < 3) continue;
                Officer candidate;
                if (!_data.OfficerById.TryGetValue(parts[0],
                        out candidate)) continue;
                // 같은 도시에서 지나가다 마주칠 확률 40%
                int hash = (kv.Key + "|" + _state.TurnCount)
                    .GetHashCode() & int.MaxValue;
                if (hash % 100 >= 40) continue;
                enemy = candidate;
                grudge = kv.Value;
                break;
            }
            if (enemy == null) return;
            _grudgeEncounterShowing = true;
            string pairKey = GameState.PairGrudgeKey(enemy.id, me.id);
            _state.PairGrudgeLastEncounterTurn[pairKey] =
                _state.TurnCount;

            RectTransform root =
                transform.parent as RectTransform ??
                GetComponent<RectTransform>();
            RectTransform dim = UiFactory.CreateFullPanel(root,
                "GrudgeEncounterDim", new Color(0f, 0f, 0f, 0.65f));
            RectTransform panel = UiFactory.CreatePanel(dim,
                "GrudgeEncounter", UiFactory.Panel);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(620f, 520f);
            Text title = UiFactory.CreateText(panel, "Title",
                L.Get("grudge_encounter_title"), 26, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, -24f),
                new Vector2(-16f, 36f), true);
            OfficerPortraitView portrait =
                OfficerPortraits.Create(panel, enemy, 120f);
            if (portrait != null)
                portrait.GetComponent<RectTransform>()
                    .anchoredPosition = new Vector2(0f, 105f);
            Text desc = UiFactory.CreateText(panel, "Desc",
                L.F("grudge_encounter_desc", L.Name(c), L.Name(enemy),
                    grudge) + "\n「" +
                    L.Get("grudge_encounter_line") + "」",
                17, UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(desc.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(24f, -215f),
                new Vector2(-24f, 80f), true);
            Officer capturedMe = me;
            Officer capturedEnemy = enemy;
            City capturedCity = c;
            Action<string> finish = msg =>
            {
                _state.AddLog(msg);
                _state.Alerts.Add(msg);
                Destroy(dim.gameObject);
                _grudgeEncounterShowing = false;
                if (_onStateChanged != null) _onStateChanged();
                ShowCity(capturedCity);
            };
            bool canReconcile = OfficerLife.CanReconcileGrudge(
                _state, me.id, enemy.id);
            string[] labels = canReconcile
                ? new[]
                {
                    L.Get("grudge_duel_accept"),
                    L.Get("grudge_duel_apologize"),
                    L.Get("grudge_reconcile"),
                    L.Get("grudge_duel_avoid"),
                }
                : new[]
                {
                    L.Get("grudge_duel_accept"),
                    L.Get("grudge_duel_apologize"),
                    L.Get("grudge_duel_avoid"),
                };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                Button b = UiFactory.CreateButton(panel,
                    "GrudgeBtn" + i, labels[i], 18,
                    i == 0 ? new Color(0.62f, 0.24f, 0.18f)
                           : UiFactory.PanelLight, () =>
                {
                    if (index == 0)
                    {
                        int myMight =
                            _state.EffectiveMight(capturedMe);
                        int enemyMight =
                            _state.EffectiveMight(capturedEnemy);
                        int chance = Math.Max(10, Math.Min(90,
                            50 + (myMight - enemyMight)));
                        bool win = new System.Random(
                            (pairKey + _state.TurnCount)
                                .GetHashCode()).Next(100) < chance;
                        int now = _state.AddPairGrudge(
                            capturedEnemy.id, capturedMe.id,
                            win ? -20 : 10);
                        if (win) _state.AddMerit(capturedMe.id, 15);
                        else EconomyUnits.SpendStamina(_state,
                            capturedMe, 25,
                            new System.Random());
                        finish(L.F(win ? "grudge_duel_win"
                                       : "grudge_duel_lose",
                            L.Name(capturedMe),
                            L.Name(capturedEnemy), now));
                    }
                    else if (index == 1)
                    {
                        if (_state.PersonalGoldOf(capturedMe.id) < 200)
                        {
                            finish(L.Get("grudge_duel_no_gold"));
                            return;
                        }
                        _state.SpendPersonalGold(capturedMe.id, 200);
                        int now = _state.AddPairGrudge(
                            capturedEnemy.id, capturedMe.id, -30);
                        finish(L.F("grudge_duel_apologized",
                            L.Name(capturedEnemy), now));
                    }
                    else if (canReconcile && index == 2)
                    {
                        string before = _state.PairGrudgeLevelName(
                            capturedEnemy.id, capturedMe.id);
                        OfficerLife.TryReconcileGrudge(_state,
                            capturedMe.id, capturedEnemy.id);
                        string after = _state.PairGrudgeLevelName(
                            capturedEnemy.id, capturedMe.id);
                        DialogueScroll.Show(root,
                            new System.Collections.Generic
                                .List<DialogueLine>
                            {
                                new DialogueLine(capturedEnemy,
                                    L.Get("grudge_reconcile_line")),
                            });
                        finish(L.F("grudge_reconciled",
                            L.Name(capturedEnemy), before, after));
                    }
                    else
                    {
                        int now = _state.PairGrudgeOf(
                            capturedEnemy.id, capturedMe.id);
                        finish(L.F("grudge_duel_avoided",
                            L.Name(capturedEnemy), now));
                    }
                });
                UiFactory.SetRect(b.GetComponent<RectTransform>(),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(40f, -305f - i * 52f),
                    new Vector2(-40f, 46f), true);
            }
            DialogueScroll.Show(root,
                new System.Collections.Generic.List<DialogueLine>
                {
                    new DialogueLine(enemy, L.Get("grudge_encounter_line")),
                });
        }

        bool BlockHungryMarch(City from,City to)
        {
            var origin=_state.Cities[from.id];
            int troops=origin.Troops*2/3;
            var road=CampaignRoad.Get(from,to);
            int need=Journey.Rations(troops,road.ArmyDays);
            int stock=_state.Provisions(origin);
            if(stock>=need)return false;
            LeaveCity();
            var speaker=DiplomacyAdvisor.EffectiveStrategist(_state,_state.PlayerFaction) ??
                DiplomacyAdvisor.Advisors(_state,_state.PlayerFaction).FirstOrDefault(o=>
                    DiplomacyAdvisor.IsValidOfficer(_state,_state.PlayerFaction,o.id) &&
                    !_state.IsOfficerAway(o.id) && EconomyUnits.IllnessOf(_state,o.id)<1);
            string message=AdvisorCounsel.Shortage(to,road.ArmyDays,need,stock);
            var root=(RectTransform)transform;
            if(speaker!=null && AdvisorCounsel.Enabled)
                DialogueScroll.Show(root,new List<DialogueLine>{new DialogueLine(speaker,message)});
            if(!DialogueScroll.IsOpen || speaker==null)
                UiPolish.Toast(root,$"군량 부족 · 필요 {need} / 보유 {stock} · 출진 불가");
            return true;
        }

        private void StartMarch(City from,City to,bool manual)
        {
            if(BlockHungryMarch(from,to))return;
            LeaveCity();
            var trip=_state.PlanAttack(_state.PlayerFactionId,from.id,to.id,_state.Cities[from.id].Troops*2/3,manual);
            UiPolish.Toast((RectTransform)transform,trip==null?"출진 불가 · 병력과 기존 명령을 확인하세요":
                $"{L.Name(to)} · 다음 달 1일 출진 · {trip.Distance}km / {trip.Days}일");
        }

        /// <summary>공격 시 자동전투/직접 지휘(와룡전식) 선택 패널.</summary>
        private void ShowBattleChoice(City from, City to)
        {
            if(BlockHungryMarch(from,to))return;
            var road=CampaignRoad.Get(from,to);
            var source=_state.Cities[from.id];
            int cost=Journey.Rations(source.Troops*2/3,road.ArmyDays);
            string terrain=road.Terrain+(road.Delay>0?$" +{road.Delay}일":"");
            RectTransform root = GetComponent<RectTransform>();
            RectTransform dim = UiFactory.CreateFullPanel(root,
                "BattleChoiceDim", new Color(0f, 0f, 0f, 0.65f));
            RectTransform panel = UiFactory.CreatePanel(dim,
                "BattleChoice", UiFactory.Panel);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(560f, 400f);
            Text title = UiFactory.CreateText(panel, "Title",
                L.Get("battle_choose_title") + " — " + L.Name(to), 24,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, -24f),
                new Vector2(-16f, 36f), true);
            Text hint = UiFactory.CreateText(panel, "Hint",
                $"{terrain} · {road.km}km / {road.ArmyDays}일 · 군량 {cost} / {source.StoredRice}", 16, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(hint.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, -68f),
                new Vector2(-16f, 30f), true);
            // 군사 자문 (출발 도시에 있는 군사·모사만)
            string battleAbsent;
            CounselAdvice battleAdvice = null;
            CityState fromState, toState;
            if (_state != null &&
                _state.Cities.TryGetValue(from.id, out fromState) &&
                _state.Cities.TryGetValue(to.id, out toState))
                battleAdvice = AdvisorCounsel.War(_state, fromState,
                    toState, out battleAbsent);
            else battleAbsent = null;
            float adviceUsed = AdvisorCounsel.AddChipAt(panel,
                battleAdvice, battleAbsent, -104f);
            AdvisorCounsel.Speak(root, battleAdvice, _state,
                "war_" + from.id + "_" + to.id);
            float btnY = -104f - adviceUsed;
            Button auto = UiFactory.CreateButton(panel, "Auto",
                AdvisorCounsel.Badge(L.Get("battle_auto"), battleAdvice,
                    "attack"), 19, UiFactory.PanelLight, () =>
                {
                    Destroy(dim.gameObject);
                    StartMarch(from, to, false);
                });
            UiFactory.SetRect(auto.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, btnY - 8f), new Vector2(-40f, 52f), true);
            Button manual = UiFactory.CreateButton(panel, "Manual",
                L.Get("battle_manual"), 19, UiFactory.Accent, () =>
                {
                    Destroy(dim.gameObject);
                    StartMarch(from, to, true);
                });
            UiFactory.SetRect(manual.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, btnY - 68f), new Vector2(-40f, 52f), true);
            Button cancel = UiFactory.CreateButton(panel, "Cancel",
                AdvisorCounsel.Badge(L.Get("back"), battleAdvice,
                    "wait"), 17, UiFactory.PanelLight,
                () => Destroy(dim.gameObject));
            UiFactory.SetRect(cancel.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, btnY - 128f), new Vector2(-40f, 40f), true);
        }

        /// <summary>와룡전식 전투 화면을 열고 결과를 기존 적용 경로로 넘깁니다.</summary>
        private void StartManualBattle(City from, City to, Journey march, Action resume)
        {
            CityState fromState = _state.Cities[from.id];
            CityState toState = _state.Cities[to.id];
            string defenderId = toState.OwnerFactionId;
            int sent = march.Troops;
            Officer manualAttacker = _state.Traveller(march);
            Officer manualDefender = SpyDispatch.Commander(_state, to.id,
                defenderId, false, from.id,_state.TurnCount*30+_state.Day);
            FactionState atkFaction, defFaction;
            _state.Factions.TryGetValue(_state.PlayerFactionId,
                out atkFaction);
            _state.Factions.TryGetValue(defenderId, out defFaction);
            LeaveCity();
            var battle=BattleScreenView.Show(GetComponent<RectTransform>(),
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
                        ExecuteOrder(from, to, result,march,resume),
                });
            BattleMapOverlay.Attach(battle, L.Name(to),()=>{
                _zoom=_fit;
                RotateGlobe(new Vector2(to.longitude,to.latitude));
                ApplyZoomScale();
            },Recenter);
        }

        /// <summary>이동/공격 실행 + 전투 결과 패널. preset이 있으면
        /// 수동 전투 결과를, 없으면 자동전투 판정을 적용합니다.</summary>
        private void ExecuteOrder(City capturedFrom, City capturedTo,
            BattleResult? preset,Journey march=null,Action resume=null)
        {
            CityState from = _state.Cities[capturedFrom.id];
            CityState to = _state.Cities[capturedTo.id];
            string defenderId = to.OwnerFactionId;
            bool isAttack = defenderId != _state.PlayerFactionId &&
                !_state.AreAllied(_state.PlayerFactionId, defenderId);
            int sent = march?.Troops ?? Math.Max(1, from.Troops * 2 / 3);
            int fromBefore = from.Troops+(march?.Troops??0);
            int defenderBefore = to.Troops;
            Officer atkOfficer = march!=null?_state.Traveller(march):isAttack ? SpyDispatch.Commander(_state,
                capturedFrom.id, _state.PlayerFactionId, true) : _state.BestOfficerIn(capturedFrom.id, _state.PlayerFactionId, true);
            Officer defOfficer = SpyDispatch.Commander(_state,
                capturedTo.id, defenderId, false, capturedFrom.id,march==null?(int?)null:_state.TurnCount*30+_state.Day);
            string message = march!=null?_state.Arrive(march,new System.Random(),preset):preset.HasValue
                ? _state.OrderMoveWithResult(_state.PlayerFactionId,
                    capturedFrom.id, capturedTo.id, sent,
                    new System.Random(), preset.Value)
                : _state.OrderMove(_state.PlayerFactionId,
                    capturedFrom.id, capturedTo.id, sent,
                    new System.Random());
            RefreshColors();
            if(march==null){_onStateChanged?.Invoke();ShowCity(capturedFrom);}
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
                },resume);
            }else resume?.Invoke();
        }

        /// <summary>장수 상세/행동: 나이·충성도 표시, 포상, 자기 도시 간 이동.</summary>
        private void ShowOfficerActions(Officer o, City backCity)
        {
            if (_detailPanel == null || _state == null || o == null ||
                backCity == null) return;
            RectTransform panel = _detailContent != null
                ? _detailContent : _detailPanel;
            foreach (Transform child in panel)
                Destroy(child.gameObject);
            float y = -20f;
            Text title = UiFactory.CreateText(panel, "OfficerTitle",
                L.Name(o) + "  " + o.name_hanja, 30, UiFactory.TextMain,
                TextAnchor.UpperLeft);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y), new Vector2(-16f, 40f), true);
            y -= 48f;

            string factionId;
            _state.OfficerFaction.TryGetValue(o.id, out factionId);
            string cityId;
            _state.OfficerCity.TryGetValue(o.id, out cityId);
            int age = _state.AgeOf(o);
            Text body = UiFactory.CreateText(panel, "OfficerBody",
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
                18, UiFactory.TextSub, TextAnchor.UpperLeft);
            UiFactory.SetRect(body.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y), new Vector2(-16f, 160f), true);
            float bodyHeight = Mathf.Max(66f, body.preferredHeight);
            UiFactory.SetRect(body.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y),
                new Vector2(-16f, bodyHeight), true);
            y -= bodyHeight + 10f;

            bool mine = factionId == _state.PlayerFactionId;
            if (mine)
            {
                Button reward = UiFactory.CreateButton(panel, "Reward",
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

                // 명령 담당 지정: 이 장수를 특정 명령 담당으로 고정.
                // 다른 명령에 지정돼 있으면 담당이 서로 교체됩니다.
                CityState officerCityState;
                if (cityId == backCity.id &&
                    _state.Cities.TryGetValue(backCity.id,
                        out officerCityState) &&
                    officerCityState.OwnerFactionId ==
                        _state.PlayerFactionId)
                {
                    Text assignTitle = UiFactory.CreateText(panel,
                        "AssignTitle",
                        L.Get("assign_command_title") + " · " +
                        (_state.OfficerActedThisTurn(o.id)
                            ? L.Get("action_done")
                            : L.Get("action_ready")),
                        16, UiFactory.TextMain);
                    UiFactory.SetRect(assignTitle.rectTransform,
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 40f),
                        true);
                    y -= 44f;
                    var plan = _state.OptimalCommandAssignments(
                        backCity.id, _state.PlayerFactionId);
                    GameState.CityCommand[] assignCmds =
                    {
                        GameState.CityCommand.Develop,
                        GameState.CityCommand.Conscript,
                        GameState.CityCommand.Search,
                        GameState.CityCommand.Pacify,
                        GameState.CityCommand.Cultivate,
                        GameState.CityCommand.Commerce,
                        GameState.CityCommand.Train,
                    };
                    for (int i = 0; i < assignCmds.Length; i++)
                    {
                        GameState.CityCommand capturedCmd = assignCmds[i];
                        Officer assignee;
                        plan.TryGetValue(capturedCmd, out assignee);
                        bool isMine = assignee != null &&
                            assignee.id == o.id;
                        bool done = _state.CityCommandDoneThisTurn(
                            officerCityState, capturedCmd);
                        string label = (isMine ? "✔ " : "") +
                            GameState.CommandName(capturedCmd) +
                            " · " + L.F("effect_grade",
                                GameState.CommandEffectGrade(
                                    _state.CommandEffectScore(o,
                                        capturedCmd))) +
                            (done ? " · " + L.Get("cmd_done") : "");
                        Button ab = UiFactory.CreateButton(panel,
                            "Assign_" + capturedCmd, label, 15,
                            isMine ? UiFactory.Accent
                                   : UiFactory.PanelLight, () =>
                            {
                                _state.SetCommandOfficer(backCity.id,
                                    capturedCmd, o.id);
                                ShowCity(backCity);
                            });
                        ab.interactable = !done &&
                            !_state.OfficerActedThisTurn(o.id);
                        RectTransform art =
                            ab.GetComponent<RectTransform>();
                        art.anchorMin = new Vector2(
                            i % 2 == 0 ? 0f : 0.5f, 1f);
                        art.anchorMax = new Vector2(
                            i % 2 == 0 ? 0.5f : 1f, 1f);
                        art.pivot = new Vector2(0f, 1f);
                        art.offsetMin = new Vector2(
                            i % 2 == 0 ? 16f : 4f, y - 36f);
                        art.offsetMax = new Vector2(
                            i % 2 == 0 ? -4f : -16f, y);
                        if (i % 2 == 1) y -= 42f;
                    }
                    if (assignCmds.Length % 2 == 1) y -= 42f;
                }

                Text moveTitle = UiFactory.CreateText(panel, "MoveTitle",
                    L.Get("move_officer"), 18, UiFactory.TextMain);
                UiFactory.SetRect(moveTitle.rectTransform, new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(16f, y),
                    new Vector2(-16f, 26f), true);
                y -= 32f;
                int shown = 0;
                foreach (CityState dest in _state.CitiesOf(_state.PlayerFactionId))
                {
                    var plan=_state.RidePlan(o.id,dest.Id);
                    if (plan==null)continue;
                    if (shown++ >= 12) break;
                    CityState capturedDest = dest;
                    Button mb = UiFactory.CreateButton(panel,
                        "MoveTo_" + dest.Id, L.Name(dest.Def)+" · "+plan.Days+"일", 16,
                        UiFactory.PanelLight, () =>
                        {
                            RideTo(o,capturedDest.Def);
                        });
                    UiFactory.SetRect(mb.GetComponent<RectTransform>(),
                        new Vector2(0f, 1f), new Vector2(1f, 1f),
                        new Vector2(16f, y), new Vector2(-16f, 32f), true);
                    y -= 38f;
                }
            }

            Button back = UiFactory.CreateButton(panel, "OfficerBack",
                L.Get("back"), 17, UiFactory.PanelLight, () => ShowCity(backCity));
            UiFactory.SetRect(back.GetComponent<RectTransform>(),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(16f, y), new Vector2(-16f, 36f), true);
            if (_detailContent != null)
                _detailContent.sizeDelta =
                    new Vector2(0f, Mathf.Max(600f, -y + 60f));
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
