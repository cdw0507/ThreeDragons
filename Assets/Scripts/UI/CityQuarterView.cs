using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 전 도시 공용 쿼터뷰 템플릿.
    ///
    /// 모든 도시(120개)는 도시 id 해시 시드로 결정적으로 레이아웃이
    /// 생성되므로 저장할 필요가 없습니다. 지형·특이점이 없는 도시는
    /// 치안/개간/상업/훈련/개발 수치와 중요도가 건물 종류·크기·
    /// 세부 개수(논밭·점포·민가)와 순찰 수를 결정합니다.
    ///
    /// 기본 템플릿 8종: 평야 대도시 / 강변 / 해안 항구 / 산지 요새 /
    /// 변경 소도시 / 사막 오아시스 / 호수·분지 / 수도 궁궐.
    /// 특이점 있는 도시는 랜드마크 슬롯에 고유 건물이 들어갑니다.
    ///
    /// 재사용처: 첩자 잠입 배경·건물 위치, 도시 진입 화면(건물 클릭
    /// 진입), 치안 타워디펜스 배경 등. Render()는 그림 위주로 그리고
    /// onBuildingClick을 주면 건물 클릭으로 메뉴 진입이 됩니다.
    /// </summary>
    public enum CityTemplate
    {
        PlainMetropolis, Riverbank, CoastalPort, MountainFortress,
        FrontierTown, DesertOasis, LakeBasin, CapitalPalace,
    }

    public enum QuarterBuilding
    {
        Farm, Shops, Office, Palace, Barracks, Warehouse,
        Market, Tavern, Academy, Residence, Houses, Landmark, Gate,
    }

    /// <summary>
    /// 쿼터뷰 사용 맥락. 같은 도시 그림이라도 표현이 갈립니다.
    /// CityLife(내 도시 생활): 플레이어 장수를 방향키/클릭으로
    /// 움직이고 장소에 닿으면 그 장소 명령 UI가 활성화됩니다.
    /// SpyMission(계략·첩보로 타국 잠입): 명령 UI를 절대 띄우지
    /// 않고 조사 구역·순찰·탈출만으로 표현합니다. Background는
    /// 치안 타워디펜스 같은 배경 전용입니다.
    /// </summary>
    public enum QuarterMode
    {
        Background, CityLife, SpyMission,
    }

    /// <summary>도시 전경 계절. 게임 월로 결정됩니다
    /// (3~5월 봄, 6~8월 여름, 9~11월 가을, 12~2월 겨울).</summary>
    public enum QuarterSeason
    {
        Spring, Summer, Autumn, Winter,
    }

    /// <summary>장소에 닿았을 때 활성화되는 명령 하나.</summary>
    public class QuarterPlaceCommand
    {
        public string Label;
        public bool Enabled = true;
        public Action OnClick;
    }

    public class QuarterBuildingLayout
    {
        public QuarterBuilding Kind;
        public Vector2 Pos;          // 아레나 중심 기준 (1180x600)
        public Vector2 Size;
        public string LabelKey;      // Localization 키 (랜드마크는 직접 이름)
        public string LabelOverride; // 비어 있지 않으면 그대로 표시
        public int DetailCount;      // 논밭/점포/민가 등 세부 개수
        public List<Vector2> PatrolRoute = new List<Vector2>();
    }

    public class CityQuarterLayout
    {
        public string CityId;
        public CityTemplate Template;
        public int Seed;
        public bool IsCapital;
        public float WallThickness;  // 치안 비례
        public int PatrolCount;      // 총 순찰 수 (상한 6)
        public int PatrolFarm;       // 농지 순찰 (1~2)
        public int PatrolShops;      // 상가 순찰 (1~2)
        public int PatrolOffice;     // 관청/궁전 순찰 (1~2)
        public int DetailTotal;      // 건물 세부 개수 합계
        public Vector2 GatePos;
        public List<QuarterBuildingLayout> Buildings =
            new List<QuarterBuildingLayout>();
        // 도로 네트워크 그래프 (순찰/추격 경로탐색용)
        public List<Vector2> RoadNodes = new List<Vector2>();
        public List<int[]> RoadEdges = new List<int[]>();
        public List<string> Terrain = new List<string>();

        public QuarterBuildingLayout Find(QuarterBuilding kind)
        {
            foreach (QuarterBuildingLayout b in Buildings)
                if (b.Kind == kind) return b;
            if (kind == QuarterBuilding.Office)
                return Find(QuarterBuilding.Palace);
            if (kind == QuarterBuilding.Palace)
                return Find(QuarterBuilding.Office);
            return null;
        }
    }

    public static class CityQuarterView
    {
        public const float ArenaW = 1180f;
        public const float ArenaH = 600f;

        // 고정 슬롯 (중심, 최대 크기). 슬롯 간격 > 최대 크기 + 지터라
        // 어떤 수치 조합에서도 건물끼리 겹치지 않습니다.
        // tools/validate_city_quarter.py가 같은 규칙으로 120개 도시를
        // 전수 검증합니다. 슬롯을 바꾸면 그 스크립트도 같이 바꾸세요.
        private static readonly Vector2[] SlotPos =
        {
            new Vector2(0, 160),      // 0 관청/궁전
            new Vector2(-402, 160),   // 1 농지
            new Vector2(402, 160),    // 2 상가
            new Vector2(-402, -20),   // 3 병영
            new Vector2(402, -20),    // 4 창고
            new Vector2(-150, -20),   // 5 시장
            new Vector2(150, -20),    // 6 주점
            new Vector2(-402, -160),  // 7 자택
            new Vector2(402, -160),   // 8 민가 A
            new Vector2(-150, -160),  // 9 민가 B
            new Vector2(150, -160),   // 10 랜드마크/민가 C
            new Vector2(0, -256),     // 11 성문/출구
        };
        private static readonly Vector2[] SlotMax =
        {
            new Vector2(280, 170), new Vector2(260, 170),
            new Vector2(260, 170), new Vector2(260, 110),
            new Vector2(260, 110), new Vector2(180, 110),
            new Vector2(180, 110), new Vector2(260, 90),
            new Vector2(260, 90),  new Vector2(180, 90),
            new Vector2(180, 90),  new Vector2(150, 52),
        };
        // 슬롯별 순찰 루프: 전부 도로 회랑 위 (건물 가로지르기 없음).
        // (minX, minY, maxX, maxY)
        private static readonly Vector4[] SlotRoute =
        {
            new Vector4(-256, 55, 256, 262),    // 관청
            new Vector4(-545, 55, -256, 262),   // 농지
            new Vector4(256, 55, 545, 262),     // 상가
            new Vector4(-545, -95, -256, 55),   // 병영
            new Vector4(256, -95, 545, 55),     // 창고
            new Vector4(-256, -95, 0, 55),      // 시장
            new Vector4(0, -95, 256, 55),       // 주점
            new Vector4(-545, -218, -256, -95), // 자택
            new Vector4(256, -218, 545, -95),   // 민가 A
            new Vector4(-256, -218, 0, -95),    // 민가 B
            new Vector4(0, -218, 256, -95),     // 랜드마크
            new Vector4(-256, -218, 256, -218), // 성문 (왕복)
        };

        // 특이점 있는 도시의 고유 랜드마크 (없으면 민가로 채움)
        private static readonly Dictionary<string, string> Landmarks =
            new Dictionary<string, string>
        {
            { "luoyang", "백마사" }, { "changan", "미앙궁" },
            { "xuchang", "허창 궁궐" }, { "ye", "동작대" },
            { "chengdu", "금관성" }, { "jianye", "석두성" },
            { "wuchang", "황학루 터" }, { "xiangyang", "현산" },
            { "hanzhong", "한중 창고" }, { "tongguan", "동관 관문" },
            { "hulao", "호로관" }, { "jiameng", "가맹관" },
            { "jiangling", "강릉 수군기지" }, { "chaisang", "시상 항구" },
            { "beiping", "북평 성벽" }, { "dunhuang", "돈황 석굴" },
            { "nanzhong", "남중 시장" }, { "liaodong", "요동 성벽" },
        };

        private static int HashSeed(string id)
        {
            // FNV-1a (validate 스크립트와 동일)
            uint h = 2166136261u;
            if (id != null)
                foreach (char ch in id)
                {
                    h ^= ch;
                    h *= 16777619u;
                }
            return (int)(h & 0x7fffffff);
        }

        private class Rng
        {
            private long _s;
            public Rng(int seed) { _s = seed; }
            public int Next(int max)
            {
                _s = (_s * 1103515245L + 12345L) & 0x7fffffffL;
                return max <= 0 ? 0 : (int)(_s % max);
            }
        }

        public static CityTemplate TemplateFor(City city, bool isCapital)
        {
            List<string> t = city != null && city.terrain != null
                ? city.terrain : new List<string>();
            if (isCapital || t.Contains("capital"))
                return CityTemplate.CapitalPalace;
            if (t.Contains("desert") || t.Contains("oasis"))
                return CityTemplate.DesertOasis;
            if (t.Contains("coast") || t.Contains("island"))
                return CityTemplate.CoastalPort;
            if (t.Contains("mountain") || t.Contains("pass") ||
                t.Contains("gorge") || t.Contains("plateau"))
                return CityTemplate.MountainFortress;
            if (t.Contains("lake") || t.Contains("basin"))
                return CityTemplate.LakeBasin;
            if (t.Contains("frontier") || t.Contains("steppe") ||
                (city != null && city.importance <= 2))
                return CityTemplate.FrontierTown;
            if (t.Contains("river"))
                return CityTemplate.Riverbank;
            return CityTemplate.PlainMetropolis;
        }

        /// <summary>
        /// 결정적 레이아웃 생성. 같은 도시·같은 수치면 항상 같은 배치.
        /// 수치가 바뀌면 건물 크기/세부 개수만 변하고 슬롯은 유지됩니다.
        /// </summary>
        public static CityQuarterLayout Generate(City city,
            CityState cs, bool isCapital)
        {
            int importance = city != null
                ? Math.Max(1, Math.Min(5, city.importance)) : 3;
            int cultivation = cs != null ? Clamp100(cs.Cultivation) : 50;
            int commerce = cs != null ? Clamp100(cs.Commerce) : 50;
            int security = cs != null ? Clamp100(cs.Security) : 50;
            int training = cs != null
                ? Clamp100((int)cs.Training) : 50;
            int development = cs != null ? Clamp100(cs.Development) : 50;
            int morale = cs != null ? Clamp100(cs.Morale) : 65;
            int troops = cs != null ? cs.Troops : 3000;

            var layout = new CityQuarterLayout
            {
                CityId = city != null ? city.id : "",
                Template = TemplateFor(city, isCapital),
                Seed = HashSeed(city != null ? city.id : ""),
                IsCapital = isCapital,
                WallThickness = 8f + security * 0.14f,
                GatePos = SlotPos[11],
            };
            if (city != null && city.terrain != null)
                layout.Terrain.AddRange(city.terrain);
            int pf, ps, po;
            PatrolPlan(importance, security, development, isCapital,
                out pf, out ps, out po);
            layout.PatrolFarm = pf;
            layout.PatrolShops = ps;
            layout.PatrolOffice = po;
            layout.PatrolCount = pf + ps + po;

            var rng = new Rng(layout.Seed);
            // 템플릿 변형: 강변/해안은 농지·상가 좌우가 시드로 바뀜
            bool swapSides = (layout.Template == CityTemplate.Riverbank ||
                layout.Template == CityTemplate.CoastalPort) &&
                rng.Next(2) == 0;

            Add(layout, rng, 0,
                isCapital ? QuarterBuilding.Palace
                          : QuarterBuilding.Office,
                new Vector2(
                    Math.Min(SlotMax[0].x,
                        (isCapital ? 235 : 195) + importance * 9),
                    Math.Min(SlotMax[0].y,
                        (isCapital ? 140 : 115) + importance * 6)),
                isCapital ? "spy_inf_palace" : "spy_inf_office",
                importance);
            Add(layout, rng, swapSides ? 2 : 1, QuarterBuilding.Farm,
                new Vector2(185 + cultivation * 0.75f,
                    115 + cultivation * 0.55f),
                "spy_inf_farm", 3 + cultivation / 10);
            Add(layout, rng, swapSides ? 1 : 2, QuarterBuilding.Shops,
                new Vector2(185 + commerce * 0.75f,
                    115 + commerce * 0.55f),
                "spy_inf_market", 3 + commerce / 9);
            Add(layout, rng, 3, QuarterBuilding.Barracks,
                new Vector2(175 + training * 0.6f +
                        Math.Min(25, troops / 400),
                    80 + training * 0.3f),
                "quarter_barracks", 2 + training / 30);
            Add(layout, rng, 4, QuarterBuilding.Warehouse,
                new Vector2(170 + (commerce + development) * 0.4f,
                    80 + development * 0.3f),
                "quarter_warehouse", 2 + development / 34);
            Add(layout, rng, 5, QuarterBuilding.Market,
                new Vector2(125 + commerce * 0.55f,
                    75 + commerce * 0.35f),
                "life_market", 3 + commerce / 12);
            Add(layout, rng, 6, QuarterBuilding.Tavern,
                new Vector2(120 + morale * 0.45f + commerce * 0.15f,
                    75 + morale * 0.3f),
                "life_tavern", 2 + morale / 34);
            Add(layout, rng, 7, QuarterBuilding.Residence,
                new Vector2(170 + importance * 14,
                    70 + importance * 4),
                "life_residence", importance);
            // 인구 대용 지표: 중요도+개발+민심 (인구 필드 없음)
            int houses = 3 + development / 12 + importance +
                morale / 25;
            Add(layout, rng, 8, QuarterBuilding.Houses,
                new Vector2(170 + development * 0.8f,
                    68 + development * 0.22f),
                "quarter_houses", houses);
            // 서원: 문관 출몰·책 구입. 개발·상업이 높을수록 큼
            Add(layout, rng, 9, QuarterBuilding.Academy,
                new Vector2(130 + development * 0.5f,
                    62 + development * 0.22f),
                "life_academy",
                3 + development / 14 + commerce / 20);
            string landmark;
            if (city != null &&
                Landmarks.TryGetValue(city.id, out landmark))
                Add(layout, rng, 10, QuarterBuilding.Landmark,
                    new Vector2(150 + importance * 6, 80),
                    "", 1, landmark);
            else
                Add(layout, rng, 10, QuarterBuilding.Houses,
                    new Vector2(130 + development * 0.5f,
                        62 + development * 0.22f),
                    "quarter_houses", Math.Max(2, houses - 3));
            Add(layout, rng, 11, QuarterBuilding.Gate,
                new Vector2(130 + security * 0.2f, 52),
                "quarter_gate", 1);
            foreach (QuarterBuildingLayout b in layout.Buildings)
                layout.DetailTotal += b.DetailCount;
            BuildRoadGraph(layout);
            return layout;
        }

        /// <summary>
        /// 발전도별 순찰 배정. 기본 건물당 1명(총 3명)에서
        /// 치안·중요도·개발·수도 점수가 높을수록 관청→상가→농지
        /// 순으로 1명씩 추가하되 건물당 최대 2명, 총량 상한
        /// 6명으로 캡을 겁니다. 고치안 대도시·수도라도 감시
        /// 부채꼴이 겹쳐 진입 불가 구간이 생기지 않는 상한이며,
        /// tools/validate_city_quarter.py가 전 도시·수치 조합에서
        /// 건물 중심 도달 경로와 안전 조사 시간창을 검증합니다.
        /// 점수 = 치안 + 중요도*6 + 개발/4 + (수도 10)
        /// 추가 인원: 80+ 1명, 105+ 2명, 130+ 3명.
        /// </summary>
        public static void PatrolPlan(int importance, int security,
            int development, bool isCapital,
            out int farm, out int shops, out int office)
        {
            farm = 1; shops = 1;
            office = isCapital ? 2 : 1; // 수도 궁전 순찰 추가
            float score = Clamp100(security) +
                Math.Max(1, Math.Min(5, importance)) * 6f +
                Clamp100(development) * 0.25f +
                (isCapital ? 10f : 0f);
            int extra = score >= 130f ? 3 :
                score >= 105f ? 2 : score >= 80f ? 1 : 0;
            if (isCapital)
            {
                if (extra >= 2) shops = 2;
                if (extra >= 3) farm = 2;
            }
            else
            {
                if (extra >= 1) office = 2;
                if (extra >= 2) shops = 2;
                if (extra >= 3) farm = 2;
            }
        }

        private static int Clamp100(int v)
        {
            return Math.Max(0, Math.Min(100, v));
        }

        private static void Add(CityQuarterLayout layout, Rng rng,
            int slot, QuarterBuilding kind, Vector2 size,
            string labelKey, int detail, string labelOverride = "")
        {
            size.x = Math.Min(size.x, SlotMax[slot].x);
            size.y = Math.Min(size.y, SlotMax[slot].y);
            // 지터는 슬롯 여유 안에서만 (겹침 방지 상한 ±8)
            Vector2 pos = SlotPos[slot] + new Vector2(
                rng.Next(9) - 4, rng.Next(7) - 3);
            var b = new QuarterBuildingLayout
            {
                Kind = kind, Pos = pos, Size = size,
                LabelKey = labelKey, DetailCount = Math.Max(1, detail),
                LabelOverride = labelOverride ?? "",
            };
            Vector4 r = SlotRoute[slot];
            b.PatrolRoute.Add(new Vector2(r.x, r.y));
            b.PatrolRoute.Add(new Vector2(r.z, r.y));
            if (r.w > r.y)
            {
                b.PatrolRoute.Add(new Vector2(r.z, r.w));
                b.PatrolRoute.Add(new Vector2(r.x, r.w));
            }
            layout.Buildings.Add(b);
        }


        /// <summary>
        /// 도로 네트워크: 건물 사이 회랑 교차점이 노드, 회랑이 간선.
        /// 순찰 루프와 추격 경로는 이 그래프 위로만 다닙니다.
        /// </summary>
        private static void BuildRoadGraph(CityQuarterLayout layout)
        {
            float[] xs = { -545f, -256f, 0f, 256f, 545f };
            float[] ys = { 262f, 55f, -95f, -218f };
            var index = new Dictionary<string, int>();
            for (int yi = 0; yi < ys.Length; yi++)
            for (int xi = 0; xi < xs.Length; xi++)
            {
                if (xs[xi] == 0f && ys[yi] > 55f) continue; // 관청 위
                index[xi + "," + yi] = layout.RoadNodes.Count;
                layout.RoadNodes.Add(new Vector2(xs[xi], ys[yi]));
            }
            for (int yi = 0; yi < ys.Length; yi++)
            for (int xi = 0; xi < xs.Length; xi++)
            {
                int a;
                if (!index.TryGetValue(xi + "," + yi, out a)) continue;
                int b;
                if (index.TryGetValue((xi + 1) + "," + yi, out b))
                    layout.RoadEdges.Add(new[] { a, b });
                else if (xs[xi] == -256f && ys[yi] > 55f &&
                         index.TryGetValue("3," + yi, out b))
                    layout.RoadEdges.Add(new[] { a, b }); // 관청 위 우회
                if (index.TryGetValue(xi + "," + (yi + 1), out b))
                    layout.RoadEdges.Add(new[] { a, b });
            }
        }

        /// <summary>조사 구역(농지·상가·관청)은 마당이라 진입 가능,
        /// 나머지 건물은 단단해 통과할 수 없습니다.</summary>
        public static bool IsSolid(QuarterBuilding kind)
        {
            return kind != QuarterBuilding.Farm &&
                   kind != QuarterBuilding.Shops &&
                   kind != QuarterBuilding.Office &&
                   kind != QuarterBuilding.Palace;
        }

        public static bool PointInSolid(CityQuarterLayout layout,
            Vector2 pos, float radius)
        {
            foreach (QuarterBuildingLayout b in layout.Buildings)
            {
                if (!IsSolid(b.Kind)) continue;
                if (Math.Abs(pos.x - b.Pos.x) <
                        b.Size.x / 2f + radius &&
                    Math.Abs(pos.y - b.Pos.y) <
                        b.Size.y / 2f + radius)
                    return true;
            }
            return false;
        }

        /// <summary>선분이 단단한 건물을 가로지르는지 검사.</summary>
        public static bool SegmentBlocked(CityQuarterLayout layout,
            Vector2 a, Vector2 b, float radius,
            bool blockAllBuildings = false)
        {
            foreach (QuarterBuildingLayout bd in layout.Buildings)
            {
                // 잠입 조사 구역은 마당 진입이 가능하지만, 도시
                // 화면에서 활보하는 장수·시민은 농지·상가·관청을
                // 포함해 어떤 건물 위도 지나가지 않습니다.
                if (!blockAllBuildings && !IsSolid(bd.Kind))
                    continue;
                float minX = bd.Pos.x - bd.Size.x / 2f - radius;
                float maxX = bd.Pos.x + bd.Size.x / 2f + radius;
                float minY = bd.Pos.y - bd.Size.y / 2f - radius;
                float maxY = bd.Pos.y + bd.Size.y / 2f + radius;
                if (SegmentIntersectsRect(a, b, minX, minY, maxX, maxY))
                    return true;
            }
            return false;
        }

        private static bool SegmentIntersectsRect(Vector2 a, Vector2 b,
            float minX, float minY, float maxX, float maxY)
        {
            // Liang-Barsky
            Vector2 d = b - a;
            float t0 = 0f, t1 = 1f;
            float[] p = { -d.x, d.x, -d.y, d.y };
            float[] q = { a.x - minX, maxX - a.x,
                          a.y - minY, maxY - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Math.Abs(p[i]) < 0.0001f)
                {
                    if (q[i] < 0f) return false;
                }
                else
                {
                    float t = q[i] / p[i];
                    if (p[i] < 0f)
                    {
                        if (t > t1) return false;
                        if (t > t0) t0 = t;
                    }
                    else
                    {
                        if (t < t0) return false;
                        if (t < t1) t1 = t;
                    }
                }
            }
            return t0 < t1;
        }

        /// <summary>
        /// 도로 그래프 A* 경로. 직선이 건물에 막히지 않으면 직행,
        /// 막히면 도로 노드를 경유합니다. 반환값은 경유점 목록
        /// (마지막이 목표). 순찰 추격이 건물을 가로지르지 않게 합니다.
        /// </summary>
        public static List<Vector2> FindRoadPath(
            CityQuarterLayout layout, Vector2 from, Vector2 to,
            bool blockAllBuildings = false, float radius = 12f)
        {
            var result = new List<Vector2>();
            if (!SegmentBlocked(layout, from, to, radius,
                    blockAllBuildings))
            {
                result.Add(to);
                return result;
            }
            int n = layout.RoadNodes.Count;
            // 시작/목표 가상 노드: n, n+1
            var points = new List<Vector2>(layout.RoadNodes);
            points.Add(from);
            points.Add(to);
            var adj = new List<List<int>>();
            for (int i = 0; i < n + 2; i++) adj.Add(new List<int>());
            foreach (int[] e in layout.RoadEdges)
            {
                adj[e[0]].Add(e[1]);
                adj[e[1]].Add(e[0]);
            }
            for (int i = 0; i < n; i++)
            {
                if (!SegmentBlocked(layout, from, points[i], radius,
                        blockAllBuildings))
                {
                    adj[n].Add(i);
                    adj[i].Add(n);
                }
                if (!SegmentBlocked(layout, to, points[i], radius,
                        blockAllBuildings))
                {
                    adj[n + 1].Add(i);
                    adj[i].Add(n + 1);
                }
            }
            var gScore = new float[n + 2];
            var came = new int[n + 2];
            var closed = new bool[n + 2];
            for (int i = 0; i < n + 2; i++)
            {
                gScore[i] = float.MaxValue;
                came[i] = -1;
            }
            gScore[n] = 0f;
            while (true)
            {
                int cur = -1;
                float best = float.MaxValue;
                for (int i = 0; i < n + 2; i++)
                {
                    if (closed[i] || gScore[i] >= float.MaxValue)
                        continue;
                    float f = gScore[i] +
                        Vector2.Distance(points[i], to);
                    if (f < best) { best = f; cur = i; }
                }
                if (cur < 0) break;
                if (cur == n + 1) break;
                closed[cur] = true;
                foreach (int nb in adj[cur])
                {
                    float g = gScore[cur] +
                        Vector2.Distance(points[cur], points[nb]);
                    if (g < gScore[nb])
                    {
                        gScore[nb] = g;
                        came[nb] = cur;
                    }
                }
            }
            if (came[n + 1] < 0)
            {
                // 도로로 닿을 수 없으면 가장 가까운 노드까지만
                int nearest = 0;
                float nd = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    float d = Vector2.Distance(points[i], to);
                    if (d < nd) { nd = d; nearest = i; }
                }
                result.Add(points[nearest]);
                return result;
            }
            var chain = new List<int>();
            for (int c = n + 1; c != n && c >= 0; c = came[c])
                chain.Add(c);
            chain.Reverse();
            foreach (int c in chain) result.Add(points[c]);
            return result;
        }

        /// <summary>범위/겹침 검사 (개발 검증용).</summary>
        public static bool Validate(CityQuarterLayout layout,
            out string error)
        {
            error = "";
            foreach (QuarterBuildingLayout b in layout.Buildings)
            {
                if (Math.Abs(b.Pos.x) + b.Size.x / 2f > ArenaW / 2f ||
                    Math.Abs(b.Pos.y) + b.Size.y / 2f > ArenaH / 2f)
                {
                    error = "out of bounds: " + b.Kind;
                    return false;
                }
            }
            for (int i = 0; i < layout.Buildings.Count; i++)
            for (int j = i + 1; j < layout.Buildings.Count; j++)
            {
                QuarterBuildingLayout a = layout.Buildings[i];
                QuarterBuildingLayout c = layout.Buildings[j];
                if (Math.Abs(a.Pos.x - c.Pos.x) <
                        (a.Size.x + c.Size.x) / 2f &&
                    Math.Abs(a.Pos.y - c.Pos.y) <
                        (a.Size.y + c.Size.y) / 2f)
                {
                    error = "overlap: " + a.Kind + "/" + c.Kind;
                    return false;
                }
            }
            // 순찰 루프가 어떤 건물도 가로지르면 안 됩니다.
            foreach (QuarterBuildingLayout b in layout.Buildings)
            {
                for (int i = 0; i < b.PatrolRoute.Count; i++)
                {
                    Vector2 a = b.PatrolRoute[i];
                    Vector2 c = b.PatrolRoute[
                        (i + 1) % b.PatrolRoute.Count];
                    foreach (QuarterBuildingLayout bd in
                             layout.Buildings)
                    {
                        if (SegmentIntersectsRect(a, c,
                                bd.Pos.x - bd.Size.x / 2f,
                                bd.Pos.y - bd.Size.y / 2f,
                                bd.Pos.x + bd.Size.x / 2f,
                                bd.Pos.y + bd.Size.y / 2f))
                        {
                            error = "patrol route crosses " + bd.Kind;
                            return false;
                        }
                    }
                }
            }
            return true;
        }

        // -------------------------------------------------- 렌더링

        public class RenderOptions
        {
            public QuarterMode Mode = QuarterMode.Background;
            // CityLife에서 방향키/클릭으로 직접 움직일 플레이어 장수
            public string ControllableOfficerId;
            // 장소(건물)별 명령 목록. CityLife에서만 호출되며
            // SpyMission에서는 참조조차 하지 않습니다.
            public Func<QuarterBuilding,
                List<QuarterPlaceCommand>> PlaceCommands;
            public bool Night;             // 배경용 밤 분위기(첩보는 낮 고정)
            public int Month;              // 1~12, 0이면 State.Month/여름
            public QuarterSeason? Season;  // 지정하면 Month보다 우선
            public bool ShowLabels = true;
            public bool ShowPatrolRoutes;
            // 클릭 가능한 건물만 버튼화 (null이면 전부 비활성 배경)
            public Action<QuarterBuilding> OnBuildingClick;
            public Func<QuarterBuilding, bool> Clickable;
            // 민가↔상가를 오가는 일반 백성 (클릭 약탈)
            public List<CityCommoner> Commoners;
            public Action<CityCommoner, Vector2> OnCommonerClick;
            // 소속 장수 전원 이동 + 자택 여자(자택 안만) 표시용
            public GameState State;
            public string CityId;
            // 약탈 말풍선: watched=true면 일기토 관전,
            // false면 자동 정산 후 결과 말풍선 콜백으로 표시
            public Action<Officer, CityCommoner, Vector2, bool,
                Action<string>> OnOfficerRaid;
        }

        /// <summary>
        /// 쿼터뷰 렌더링. parent는 1180x600 아레나 기준 좌표계를
        /// 쓰는 RectTransform이어야 합니다 (중심 원점).
        /// </summary>
        public static RectTransform Render(RectTransform parent,
            CityQuarterLayout layout, RenderOptions options)
        {
            if (options == null) options = new RenderOptions();
            QuarterSeason season = ResolveSeason(options);
            RectTransform root = UiFactory.CreatePanel(parent,
                "CityQuarter",
                GroundColor(layout, options.Night, season));
            Place(root, 0, 0, ArenaW, ArenaH);
            Image rootImg = root.GetComponent<Image>();
            if (rootImg != null) rootImg.raycastTarget = false;

            DrawTerrain(root, layout, options.Night, season);
            DrawRoads(root, options.Night);
            // 건물과 사람은 한 레이어에서 y 깊이순으로 정렬합니다.
            // 위쪽(먼 곳) 사람·건물이 뒤, 아래쪽(가까운 곳)이
            // 앞이라 건물 뒤를 지나는 사람이 지붕 위로 겹쳐
            // 보이지 않고, 사람끼리도 앞사람이 뒷사람을 가립니다.
            RectTransform entities = Panel(root,
                "QuarterEntities", new Color(0, 0, 0, 0));
            Place(entities, 0, 0, ArenaW, ArenaH);
            Image entitiesImg = entities.GetComponent<Image>();
            if (entitiesImg != null)
                entitiesImg.raycastTarget = false;
            entities.gameObject.AddComponent<
                QuarterDepthSorter>();
            var sorted = new List<QuarterBuildingLayout>(
                layout.Buildings);
            sorted.Sort((a, b) => b.Pos.y.CompareTo(a.Pos.y));
            foreach (QuarterBuildingLayout b in sorted)
                DrawBuilding(entities, b, options, season);
            if (options.Commoners != null &&
                options.Commoners.Count > 0)
                DrawCommoners(entities, layout, options);
            if (options.State != null &&
                !string.IsNullOrEmpty(options.CityId))
            {
                DrawResidenceWomen(entities, layout, options);
                DrawOfficers(entities, layout, options);
            }
            DrawWalls(root, layout, options.Night);
            if (options.ShowPatrolRoutes)
                foreach (QuarterBuildingLayout b in layout.Buildings)
                    DrawRoute(root, b.PatrolRoute);
            if (options.Night)
                MinigameFx.SparkleField(root,
                    new Color(0.8f, 0.85f, 1f), 22);
            return root;
        }

        public static QuarterSeason SeasonForMonth(int month)
        {
            if (month >= 3 && month <= 5) return QuarterSeason.Spring;
            if (month >= 6 && month <= 8) return QuarterSeason.Summer;
            if (month >= 9 && month <= 11) return QuarterSeason.Autumn;
            return QuarterSeason.Winter;
        }

        private static QuarterSeason ResolveSeason(
            RenderOptions options)
        {
            if (options.Season.HasValue) return options.Season.Value;
            int month = options.Month;
            if (month <= 0 && options.State != null)
                month = options.State.Month;
            return month > 0 ? SeasonForMonth(month)
                             : QuarterSeason.Summer;
        }

        private static Color GroundColor(CityQuarterLayout layout,
            bool night, QuarterSeason season)
        {
            Color c;
            switch (layout.Template)
            {
                case CityTemplate.DesertOasis:
                    c = new Color(0.55f, 0.45f, 0.28f); break;
                case CityTemplate.MountainFortress:
                    c = new Color(0.30f, 0.28f, 0.24f); break;
                case CityTemplate.CoastalPort:
                case CityTemplate.LakeBasin:
                    c = new Color(0.24f, 0.36f, 0.30f); break;
                case CityTemplate.FrontierTown:
                    c = new Color(0.38f, 0.36f, 0.26f); break;
                default:
                    c = new Color(0.28f, 0.40f, 0.24f); break;
            }
            switch (season)
            {
                case QuarterSeason.Spring:
                    c = Color.Lerp(c, new Color(0.42f, 0.62f, 0.34f), 0.45f); break;
                case QuarterSeason.Autumn:
                    c = Color.Lerp(c, new Color(0.58f, 0.42f, 0.22f), 0.50f); break;
                case QuarterSeason.Winter:
                    c = Color.Lerp(c, new Color(0.78f, 0.82f, 0.86f),
                        layout.Template == CityTemplate.DesertOasis ? 0.25f : 0.62f); break;
            }
            return night ? c * 0.55f : c;
        }

        private static void DrawTerrain(RectTransform root,
            CityQuarterLayout layout, bool night,
            QuarterSeason season)
        {
            List<string> t = layout.Terrain;
            bool water = t.Contains("river") || t.Contains("coast") ||
                t.Contains("lake") || t.Contains("island");
            if (water)
            {
                RectTransform river = Panel(root, "Water",
                    new Color(0.16f, 0.38f, 0.62f, night ? 0.75f : 0.9f));
                Place(river, 0, -ArenaH / 2f + 10, ArenaW, 20);
                for (int i = 0; i < 14; i++)
                {
                    RectTransform wave = Panel(root, "Wave",
                        new Color(0.6f, 0.85f, 1f, 0.5f));
                    Image wi = wave.GetComponent<Image>();
                    if (wi != null) wi.sprite = MinigameFx.RingSprite();
                    Place(wave, -540 + i * 82,
                        -ArenaH / 2f + 6 + (i % 3) * 6, 44, 10);
                }
            }
            if (t.Contains("mountain") || t.Contains("mountain_foot") ||
                t.Contains("plateau") || t.Contains("pass"))
            {
                for (int i = 0; i < 7; i++)
                {
                    RectTransform peak = Panel(root, "Peak",
                        new Color(0.45f, 0.43f, 0.40f, 0.95f));
                    peak.localRotation = Quaternion.Euler(0, 0, 45);
                    Place(peak, -520 + i * 170, ArenaH / 2f - 46,
                        58, 58);
                }
            }
            if (layout.Template == CityTemplate.DesertOasis)
                for (int i = 0; i < 6; i++)
                {
                    RectTransform dune = Panel(root, "Dune",
                        new Color(0.72f, 0.58f, 0.34f, 0.7f));
                    Image di = dune.GetComponent<Image>();
                    if (di != null) di.sprite = UiFactory.CircleSprite();
                    Place(dune, -480 + i * 190,
                        i % 2 == 0 ? 262 : -282, 180, 34);
                }
            // 숲/나무 점묘 (결정적 위치)
            var rng = new Rng(layout.Seed ^ 0x5f3);
            int trees = layout.Template == CityTemplate.DesertOasis
                ? 4 : 16;
            for (int i = 0; i < trees; i++)
            {
                Color treeColor =
                    season == QuarterSeason.Spring
                        ? new Color(0.92f, 0.62f, 0.72f, 0.92f)
                    : season == QuarterSeason.Autumn
                        ? new Color(0.82f, 0.42f, 0.16f, 0.92f)
                    : season == QuarterSeason.Winter
                        ? new Color(0.45f, 0.38f, 0.34f, 0.92f)
                        : new Color(0.16f, 0.42f, 0.20f, 0.9f);
                RectTransform tree = Panel(root, "Tree", treeColor);
                Image ti = tree.GetComponent<Image>();
                if (ti != null) ti.sprite = MinigameFx.LeafSprite();
                Place(tree, rng.Next(1120) - 560,
                    rng.Next(540) - 270, 30, 30);
            }
            // 계절 입자: 봄 꽃잎, 가을 낙엽, 겨울 눈
            if (season != QuarterSeason.Summer)
            {
                Color particle =
                    season == QuarterSeason.Spring
                        ? new Color(1f, 0.78f, 0.86f, 0.85f)
                    : season == QuarterSeason.Autumn
                        ? new Color(0.95f, 0.55f, 0.18f, 0.85f)
                        : new Color(1f, 1f, 1f, 0.92f);
                for (int i = 0; i < 42; i++)
                {
                    RectTransform dot = Panel(root, "SeasonDot",
                        particle);
                    Image di = dot.GetComponent<Image>();
                    if (di != null) di.sprite = UiFactory.CircleSprite();
                    float sz = season == QuarterSeason.Winter ? 7f : 9f;
                    Place(dot, rng.Next(1140) - 570,
                        rng.Next(560) - 280, sz, sz * 0.7f);
                    dot.localRotation = Quaternion.Euler(0, 0,
                        rng.Next(180));
                }
            }
        }

        private static void DrawRoads(RectTransform root, bool night)
        {
            Color road = new Color(0.52f, 0.44f, 0.31f,
                night ? 0.45f : 0.65f);
            // 가로 회랑 (건물 행 사이)
            foreach (float y in new[] { 262f, 55f, -95f, -218f })
            {
                RectTransform h = Panel(root, "RoadH", road);
                Place(h, 0, y, ArenaW - 40, 30);
            }
            // 세로 회랑 (건물 열 사이). 중앙 도로는 관청 아래부터.
            foreach (float x in new[] { -545f, -256f, 256f, 545f })
            {
                RectTransform v = Panel(root, "RoadV", road);
                Place(v, x, 22, 30, 510);
            }
            RectTransform center = Panel(root, "RoadCenter", road);
            Place(center, 0, -80, 64, 300);
        }

        private static void DrawWalls(RectTransform root,
            CityQuarterLayout layout, bool night)
        {
            float w = layout.WallThickness;
            Color wall = new Color(0.44f, 0.40f, 0.36f,
                night ? 0.85f : 0.95f);
            RectTransform top = Panel(root, "WallTop", wall);
            Place(top, 0, ArenaH / 2f - w / 2f, ArenaW, w);
            RectTransform left = Panel(root, "WallL", wall);
            Place(left, -ArenaW / 2f + w / 2f, 0, w, ArenaH);
            RectTransform right = Panel(root, "WallR", wall);
            Place(right, ArenaW / 2f - w / 2f, 0, w, ArenaH);
            // 성벽 망루 (치안 높을수록 두꺼운 벽 + 망루)
            if (layout.WallThickness >= 14f)
                for (int i = 0; i < 5; i++)
                {
                    RectTransform tower = Panel(root, "Tower",
                        new Color(0.36f, 0.32f, 0.28f));
                    Place(tower, -480 + i * 240, ArenaH / 2f - 14,
                        34, 34);
                }
        }

        private static void DrawRoute(RectTransform root,
            List<Vector2> route)
        {
            for (int i = 0; i < route.Count; i++)
            {
                Vector2 a = route[i];
                Vector2 b = route[(i + 1) % route.Count];
                Vector2 mid = (a + b) * 0.5f;
                RectTransform line = Panel(root, "PatrolRoute",
                    new Color(0.65f, 0.85f, 1f, 0.28f));
                Place(line, mid.x, mid.y, Vector2.Distance(a, b), 5);
                line.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }
        }


        /// <summary>민가와 상가 사이를 오가는 백성 토큰.
        /// 초상화 칩 + 이름표, 클릭하면 약탈 패널이 열립니다.</summary>
        private static void DrawCommoners(RectTransform root,
            CityQuarterLayout layout, RenderOptions options)
        {
            QuarterBuildingLayout houses =
                layout.Find(QuarterBuilding.Houses);
            QuarterBuildingLayout shops =
                layout.Find(QuarterBuilding.Shops);
            QuarterBuildingLayout market =
                layout.Find(QuarterBuilding.Market);
            if (houses == null || shops == null) return;
            int idx = 0;
            foreach (CityCommoner commoner in options.Commoners)
            {
                float lane = (idx % 4 - 1.5f) * 16f;
                // 건물 크기와 무관하게 건물 앞 도로 지점에서
                // 출발·도착합니다(고정 오프셋은 큰 건물에서
                // 출발점이 건물 확장 영역 안에 들어가 경로가
                // 실패하고 대각선으로 건물을 가로질렀습니다).
                // 상인은 상가↔시장, 시민은 민가↔상가를 오갑니다.
                QuarterBuildingLayout startB = commoner.IsMerchant
                    ? shops : houses;
                QuarterBuildingLayout endB = commoner.IsMerchant
                    ? (market ?? shops) : shops;
                Vector2 from = new Vector2(startB.Pos.x + lane,
                    startB.Pos.y + startB.Size.y / 2f + 20f);
                Vector2 to = new Vector2(endB.Pos.x + lane,
                    endB.Pos.y - endB.Size.y / 2f - 20f);
                // 도로 그래프를 따라 이동합니다. 예전 직선 동선은
                // 민가→상가 사이 창고/병영 건물을 가로질렀습니다.
                var pointList = new List<Vector2> { from };
                foreach (Vector2 wp in FindRoadPath(layout,
                             from, to, true, 4f))
                {
                    // 시민끼리 완전히 겹치지 않게 차선만큼만
                    // 비키되 아레나·건물 쪽으로 밀지 않습니다.
                    Vector2 p = wp;
                    if (Math.Abs(p.x) < 540f) p.x += lane * 0.35f;
                    if (Math.Abs(p.y) < 250f) p.y += lane * 0.2f;
                    pointList.Add(p);
                }
                var points = pointList.ToArray();
                RectTransform token = Panel(root,
                    "Commoner_" + idx,
                    // 상인=호박색, 시민 여=분홍, 시민 남=파랑
                    commoner.IsMerchant
                        ? new Color(0.92f, 0.66f, 0.18f, 0.97f)
                        : commoner.Female
                            ? new Color(0.85f, 0.45f, 0.55f, 0.95f)
                            : new Color(0.35f, 0.55f, 0.80f, 0.95f));
                Place(token, from.x, from.y, 58f, 58f);
                Image tokenImg = token.GetComponent<Image>();
                if (tokenImg != null)
                {
                    tokenImg.sprite = UiFactory.CircleSprite();
                    tokenImg.raycastTarget =
                        options.OnCommonerClick != null;
                }
                {
                    // 상인·시민 남녀 모두 가상 포트레잇 풀
                    // (male_01~120 / female_01~120) 실제 얼굴 사용.
                    Sprite sprite = ArtLoader.LoadSprite(
                        "Commercial/VirtualPortraits/" +
                        commoner.PortraitId);
                    if (sprite != null)
                    {
                        RectTransform face = Panel(token, "Face",
                            Color.white);
                        Place(face, 0, 0, 50f, 50f);
                        Image faceImg = face.GetComponent<Image>();
                        if (faceImg != null)
                        {
                            faceImg.sprite = sprite;
                            faceImg.preserveAspect = true;
                            faceImg.raycastTarget = false;
                        }
                    }
                    else
                    {
                        Text glyph = UiFactory.CreateText(token,
                            "Glyph", "👤", 30, Color.white,
                            TextAnchor.MiddleCenter);
                        Place(glyph.rectTransform, 0, 0, 54f, 54f);
                        glyph.raycastTarget = false;
                    }
                    // 역할 배지: 상인=상, 시민=민 (오른쪽 위)
                    RectTransform badge = Panel(token, "RoleBadge",
                        commoner.IsMerchant
                            ? new Color(0.55f, 0.32f, 0.05f, 0.97f)
                            : new Color(0.16f, 0.28f, 0.42f, 0.95f));
                    Place(badge, 24f, 24f, 24f, 24f);
                    Image badgeImg = badge.GetComponent<Image>();
                    if (badgeImg != null)
                    {
                        badgeImg.sprite = UiFactory.CircleSprite();
                        badgeImg.raycastTarget = false;
                    }
                    Text badgeText = UiFactory.CreateText(badge,
                        "Role", L.IsEnglish
                            ? (commoner.IsMerchant ? "M" : "C")
                            : (commoner.IsMerchant ? "상" : "민"),
                        14, Color.white, TextAnchor.MiddleCenter);
                    badgeText.fontStyle = FontStyle.Bold;
                    Place(badgeText.rectTransform, 0, 0, 24f, 24f);
                    badgeText.raycastTarget = false;
                }
                Text name = UiFactory.CreateText(token, "Name",
                    (L.IsEnglish
                        ? (commoner.IsMerchant ? "Merchant " : "Citizen ")
                        : (commoner.IsMerchant ? "상인 " : "시민 ")) +
                    (L.IsEnglish ? commoner.NameEn
                                 : commoner.NameKo),
                    14, Color.white, TextAnchor.MiddleCenter);
                name.fontStyle = FontStyle.Bold;
                Place(name.rectTransform, 0, -40f, 132f, 22f);
                name.raycastTarget = false;
                // 이름표 배경
                RectTransform nameBg = Panel(token, "NameBg",
                    new Color(0f, 0f, 0f, 0.45f));
                Place(nameBg, 0, -40f, 124f, 22f);
                nameBg.SetSiblingIndex(
                    name.rectTransform.GetSiblingIndex());
                name.rectTransform.SetAsLastSibling();

                var mover = token.gameObject
                    .AddComponent<CommonerTokenMover>();
                mover.Commoner = commoner;
                mover.Points = points;
                mover.Phase = commoner.Phase;
                mover.Speed = commoner.Speed;
                if (options.OnCommonerClick != null)
                {
                    Button btn = token.gameObject
                        .AddComponent<Button>();
                    btn.targetGraphic = tokenImg;
                    CityCommoner captured = commoner;
                    RectTransform capturedToken = token;
                    btn.onClick.AddListener(
                        () => options.OnCommonerClick(captured,
                            capturedToken.anchoredPosition));
                }
                idx++;
            }
        }


        /// <summary>업무장소 앞 도로 지점(건물 안으로 들어가지 않음).</summary>
        private static Vector2 FrontPoint(
            QuarterBuildingLayout b, float lane)
        {
            return new Vector2(b.Pos.x + lane,
                b.Pos.y - b.Size.y / 2f - 20f);
        }

        /// <summary>장소 앞 도달 지점(플레이어 조종용).</summary>
        public static Vector2 FrontPointPublic(
            QuarterBuildingLayout b)
        {
            return FrontPoint(b, 0f);
        }

        private static QuarterBuilding PrimaryWorkplace(Officer o)
        {
            if (o == null || o.stats == null)
                return QuarterBuilding.Office;
            OfficerStats st = o.stats;
            int best = Math.Max(st.might, Math.Max(st.intelligence,
                Math.Max(st.politics, Math.Max(st.charm,
                    st.leadership))));
            if (best == st.might) return QuarterBuilding.Farm;
            if (best == st.charm) return QuarterBuilding.Shops;
            if (best == st.politics || best == st.leadership)
                return QuarterBuilding.Office;
            return QuarterBuilding.Office; // 지력: 관청/서원 업무
        }

        /// <summary>
        /// 도시 소속 장수 전원이 업무장소(농장·상업·관청·민가)를
        /// 도로를 따라 오갑니다. 민간인(둥근 분홍/파란 토큰)과
        /// 구별되게 금테 사각 토큰 + 세력색 깃발 + ⚔ 이름표로
        /// 표시하고, 업무장소 도착·약탈 기회 때 말풍선이 뜹니다.
        /// 약탈 기회는 숨은 확률이 아니라 장면으로 보입니다:
        /// 신뢰도가 낮고 무력이 지력보다 높고 처가 없는 장수가
        /// 백성과 마주치면 말풍선으로 드러나고 백성이 도움을
        /// 청합니다(실제 약탈 판정은 기존 AI/수동 규칙 그대로).
        /// </summary>
        private static void DrawOfficers(RectTransform root,
            CityQuarterLayout layout, RenderOptions options)
        {
            // 전 장수가 아니라 이 도시에 배치된 장수만 활보합니다.
            // 사망·수감 장수는 거리에 나오지 않습니다.
            List<Officer> officers =
                options.State.OfficersIn(options.CityId)
                    .FindAll(o => o != null &&
                        !options.State.DeadOfficers.Contains(o.id) &&
                        !options.State.PrisonerOf.ContainsKey(o.id));
            var kinds = new[]
            {
                QuarterBuilding.Farm, QuarterBuilding.Shops,
                QuarterBuilding.Office, QuarterBuilding.Houses,
            };
            string[] workLines =
            {
                L.Get("quarter_work_farm"),
                L.Get("quarter_work_shops"),
                L.Get("quarter_work_office"),
                L.Get("quarter_work_houses"),
            };
            int idx = 0;
            foreach (Officer officer in officers)
            {
                if (officer == null) continue;
                string factionId;
                options.State.OfficerFaction.TryGetValue(
                    officer.id, out factionId);
                Color factionColor = options.State.FactionColor(
                    factionId ?? "");
                float lane = ((idx % 7) - 3) * 17f;
                // 주 업무장소부터 시작해 네 곳을 순환
                int start = Array.IndexOf(kinds,
                    PrimaryWorkplace(officer));
                if (start < 0) start = 2;
                var points = new List<Vector2>();
                var dwell = new List<bool>();
                var dwellLines = new List<string>();
                Vector2 prev = Vector2.zero;
                bool first = true;
                for (int k = 0; k < kinds.Length; k++)
                {
                    int ki = (start + k) % kinds.Length;
                    QuarterBuildingLayout b = layout.Find(kinds[ki]);
                    if (b == null) continue;
                    Vector2 target = FrontPoint(b, lane);
                    if (first)
                    {
                        points.Add(target); dwell.Add(true);
                        dwellLines.Add(workLines[ki]);
                        first = false;
                    }
                    else
                    {
                        foreach (Vector2 wp in
                                 FindRoadPath(layout, prev, target, true, 4f))
                        {
                            points.Add(wp); dwell.Add(false);
                            dwellLines.Add("");
                        }
                        dwell[dwell.Count - 1] = true;
                        dwellLines[dwellLines.Count - 1] =
                            workLines[ki];
                    }
                    prev = target;
                }
                if (points.Count < 2) { idx++; continue; }
                // 순환 복귀 경로
                foreach (Vector2 wp in
                         FindRoadPath(layout, prev, points[0], true, 4f))
                {
                    points.Add(wp); dwell.Add(false);
                    dwellLines.Add("");
                }

                // 장수가 많은 수도에서도 토큰이 서로를 덮지
                // 않도록 인원수에 따라 크기를 줄입니다.
                float tokenSize = officers.Count > 36 ? 38f
                    : officers.Count > 20 ? 46f : 56f;
                RectTransform token = Panel(root,
                    "Officer_" + officer.id, UiFactory.Accent);
                Place(token, points[0].x, points[0].y,
                    tokenSize, tokenSize);
                // 세력색 깃발 (민간인과의 구별)
                RectTransform flag = Panel(token, "Flag",
                    factionColor);
                Place(flag, tokenSize * 0.39f,
                    tokenSize * 0.48f, 24f, 15f);
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(token, officer,
                        tokenSize - 9f);
                Place(portrait.GetComponent<RectTransform>(),
                    0, 2f, tokenSize - 9f, tokenSize - 9f);
                Text name = UiFactory.CreateText(token, "Name",
                    "⚔ " + L.Name(officer),
                    officers.Count > 36 ? 11 : 13,
                    new Color(1f, 0.88f, 0.45f),
                    TextAnchor.MiddleCenter);
                name.fontStyle = FontStyle.Bold;
                Place(name.rectTransform, 0,
                    -tokenSize / 2f - 11f, 120f, 22f);
                name.raycastTarget = false;
                RectTransform nameBg = Panel(token, "NameBg",
                    new Color(0.08f, 0.05f, 0f, 0.72f));
                Place(nameBg, 0, -tokenSize / 2f - 11f,
                    108f, 22f);
                nameBg.SetSiblingIndex(
                    name.rectTransform.GetSiblingIndex());
                name.rectTransform.SetAsLastSibling();

                int trust = options.State.TrustOf(officer.id);
                int spouses = MarriageSystem.SpousesOf(
                    options.State, officer.id).Count;
                int warrior = officer.stats == null ? 0 :
                    officer.stats.might -
                    officer.stats.intelligence;
                // 약탈 성향(장면 표현용): 기존 행위 동기와 같은
                // 방향 — 신뢰도 낮음·무관급·처 없음·소국 압박.
                int propensity = Math.Max(0, 60 - trust) / 4 +
                    Math.Max(0, warrior) / 6 +
                    (spouses == 0 ? 6 : spouses >= 2 ? -4 : 0) +
                    // 직급 낮고 돈 적은 무장의 민간인 선호 유인
                    (options.State.IsLowRankPoorWarrior(officer)
                        ? 4 : 0) +
                    options.State.RaidActionChance(officer,
                        factionId) / 2;
                bool controllable =
                    options.Mode == QuarterMode.CityLife &&
                    !string.IsNullOrEmpty(
                        options.ControllableOfficerId) &&
                    options.ControllableOfficerId == officer.id;
                if (controllable)
                {
                    // 플레이어 장수 표시: 하늘색 링 + ★
                    RectTransform ring = Panel(token, "PlayerRing",
                        new Color(0.45f, 0.85f, 1f, 0.95f));
                    Place(ring, 0, 0, tokenSize + 14f,
                        tokenSize + 14f);
                    Image ringImg = ring.GetComponent<Image>();
                    if (ringImg != null)
                    {
                        ringImg.sprite = MinigameFx.RingSprite();
                        ringImg.raycastTarget = false;
                    }
                    ring.SetAsFirstSibling();
                    Text star = UiFactory.CreateText(token, "Star",
                        "★", 22, new Color(0.55f, 0.90f, 1f),
                        TextAnchor.MiddleCenter);
                    Place(star.rectTransform, -tokenSize / 2f,
                        tokenSize / 2f, 28f, 28f);
                    star.raycastTarget = false;
                    var controller = token.gameObject
                        .AddComponent<PlayerQuarterController>();
                    controller.Layout = layout;
                    controller.Options = options;
                    controller.UiRoot =
                        root.parent as RectTransform ?? root;
                    controller.Officer = officer;
                    idx++;
                    continue;
                }
                var mover = token.gameObject
                    .AddComponent<OfficerTokenMover>();
                mover.Points = points.ToArray();
                mover.Dwell = dwell.ToArray();
                mover.DwellLines = dwellLines.ToArray();
                mover.Phase = (HashSeed(officer.id) % 100) / 100f;
                mover.Speed = 52f + (HashSeed(officer.id) % 29);
                mover.RaidPropensity = propensity;
                mover.RaidLine = (spouses == 0
                    ? L.Get("quarter_raid_think_wife")
                    : L.Get("quarter_raid_think_gold")) +
                    (options.State.OfficerScarcityPressure(
                        factionId) >= 12
                        ? " " + L.Get("quarter_raid_reason_scarce")
                        : trust < 40
                            ? " " + L.F(
                                "quarter_raid_reason_trust", trust)
                            : "");
                mover.Officer = officer;
                mover.OnRaid = options.OnOfficerRaid;
                // 칭왕 이상 + 직급 경쟁구도: 약탈 대신 자제 장면.
                // 사병이 적거나 플레이어 본인이면 실제 약탈 없음.
                FactionState factionState;
                bool kingPlus = factionId != null &&
                    options.State.Factions.TryGetValue(factionId,
                        out factionState) &&
                    factionState != null &&
                    factionState.TitleRank >= 1;
                bool competing = kingPlus &&
                    options.State.HasPromotionCompetition(
                        officer.id);
                mover.Restraining = competing;
                // 숨은 강제 수치가 아니라 유인 구조가 이유
                // 그대로 말풍선에 드러납니다: 직급명·후보 수·
                // 심사 순위·정원·현재 신뢰도.
                mover.RestraintLine = competing
                    ? L.F("quarter_restraint_compete",
                        options.State.MeritRankNameOf(officer.id),
                        options.State.PromotionCandidatesOf(
                            officer.id),
                        options.State.PromotionRankOf(officer.id),
                        options.State.RankSlotsOf(factionId,
                            options.State.MeritTierOf(officer.id)),
                        trust)
                    : L.F("quarter_restraint_king", trust);
                if (kingPlus && !competing)
                    mover.Restraining = propensity < 12;
                if (OfficerLife.PrivateTroopsOf(options.State,
                        officer.id) < 250 ||
                    options.State.IsPlayerOfficer(officer.id) ||
                    (options.State.RulerOf(
                        options.State.PlayerFactionId) != null &&
                     options.State.RulerOf(
                        options.State.PlayerFactionId).id ==
                        officer.id))
                    mover.RaidPropensity = 0;
                // 조우 전 고민 말풍선 대상: 직급 낮고 돈이
                // 적으며 지력보다 무력이 높은 무장형 장수.
                // 실제로 약탈 장면으로 이어질 수 있는 경우에만
                // 띄워, 생각만 하고 사라지는 예고가 됩니다.
                QuarterBuildingLayout officeLayout =
                    layout.Find(QuarterBuilding.Office) ??
                    layout.Find(QuarterBuilding.Palace);
                mover.OfficePos = officeLayout != null
                    ? officeLayout.Pos : new Vector2(0f, 160f);
                mover.ThinkRaid =
                    options.State.IsLowRankPoorWarrior(officer) &&
                    !mover.Restraining &&
                    mover.RaidPropensity >= 8;
                idx++;
            }
        }

        /// <summary>
        /// 본인 자택 여자들은 자택 건물 안에서만 움직입니다.
        /// 도시 거리 백성 토큰이 아니므로 다른 장수의 약탈
        /// 대상이 되지 않습니다(클릭 불가·이름표만).
        /// </summary>
        private static void DrawResidenceWomen(RectTransform root,
            CityQuarterLayout layout, RenderOptions options)
        {
            QuarterBuildingLayout home =
                layout.Find(QuarterBuilding.Residence);
            Officer owner = options.State.PlayerOfficer;
            if (home == null || owner == null) return;
            var spouses = MarriageSystem.SpousesOf(
                options.State, owner.id);
            int idx = 0;
            foreach (SpouseRecord spouse in spouses)
            {
                if (idx >= 6) break; // 자택 안 표시 상한
                RectTransform token = Panel(root,
                    "ResidenceWoman_" + idx,
                    new Color(0.92f, 0.72f, 0.80f, 0.95f));
                float x = home.Pos.x - home.Size.x / 2f + 34f +
                    idx * 38f;
                Place(token, x, home.Pos.y - 6f, 34f, 34f);
                Image img = token.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = UiFactory.CircleSprite();
                    img.raycastTarget = false;
                }
                var profile = new CommonWomanProfile
                {
                    FaceSeed = spouse.FaceSeed,
                    Charm = spouse.Charm,
                    Intelligence = spouse.Intelligence,
                    Politics = spouse.Politics,
                    Housekeeping = spouse.Housekeeping,
                };
                CommonWomanPortraitView portrait =
                    CommonWomanPortraitView.Create(token, 30f,
                        profile);
                Place(portrait.GetComponent<RectTransform>(),
                    0, 0, 30f, 30f);
                Text name = UiFactory.CreateText(token, "Name",
                    MarriageSystem.SpouseDisplayName(
                        options.State, spouse),
                    11, Color.white, TextAnchor.MiddleCenter);
                Place(name.rectTransform, 0, -26f, 80f, 18f);
                name.raycastTarget = false;
                var mover = token.gameObject
                    .AddComponent<ResidenceWomanMover>();
                // 자택 건물 경계 안에서만 왕복
                mover.MinX = home.Pos.x - home.Size.x / 2f + 24f;
                mover.MaxX = home.Pos.x + home.Size.x / 2f - 24f;
                mover.Y = home.Pos.y - 6f;
                mover.Phase = idx * 0.37f;
                idx++;
            }
        }

        private static Color BodyColor(QuarterBuilding kind, bool night)
        {
            Color c;
            switch (kind)
            {
                case QuarterBuilding.Farm:
                    c = new Color(0.32f, 0.52f, 0.22f); break;
                case QuarterBuilding.Shops:
                case QuarterBuilding.Market:
                    c = new Color(0.58f, 0.42f, 0.24f); break;
                case QuarterBuilding.Palace:
                    c = new Color(0.62f, 0.30f, 0.24f); break;
                case QuarterBuilding.Office:
                    c = new Color(0.45f, 0.38f, 0.34f); break;
                case QuarterBuilding.Barracks:
                    c = new Color(0.40f, 0.34f, 0.30f); break;
                case QuarterBuilding.Warehouse:
                    c = new Color(0.50f, 0.40f, 0.26f); break;
                case QuarterBuilding.Tavern:
                    c = new Color(0.52f, 0.32f, 0.30f); break;
                case QuarterBuilding.Academy:
                    c = new Color(0.24f, 0.42f, 0.40f); break;
                case QuarterBuilding.Residence:
                    c = new Color(0.46f, 0.50f, 0.38f); break;
                case QuarterBuilding.Landmark:
                    c = new Color(0.55f, 0.48f, 0.30f); break;
                case QuarterBuilding.Gate:
                    c = new Color(0.38f, 0.46f, 0.34f); break;
                default:
                    c = new Color(0.52f, 0.46f, 0.36f); break;
            }
            return night ? c * 0.7f : c;
        }

        private static void DrawBuilding(RectTransform root,
            QuarterBuildingLayout b, RenderOptions options,
            QuarterSeason season)
        {
            // 그림자 (쿼터뷰 깊이감)
            RectTransform shadow = Panel(root, "Shadow_" + b.Kind,
                new Color(0f, 0f, 0f, 0.28f));
            Place(shadow, b.Pos.x + 10, b.Pos.y - 10,
                b.Size.x, b.Size.y * 0.82f);

            RectTransform body = Panel(root, "B_" + b.Kind,
                BodyColor(b.Kind, options.Night));
            Place(body, b.Pos.x, b.Pos.y, b.Size.x, b.Size.y);

            // 지붕: 위로 어긋난 판 + 기와색 (농지는 논밭 줄무늬)
            if (b.Kind == QuarterBuilding.Farm)
            {
                // 개간수치 비례 논밭: 많을수록 2~3줄 격자로 촘촘히
                int plots = Math.Max(2, Math.Min(15, b.DetailCount));
                int rows = plots <= 5 ? 1 : plots <= 10 ? 2 : 3;
                int cols = (plots + rows - 1) / rows;
                float pw = b.Size.x / cols - 6;
                float ph = (b.Size.y - 52) / rows - 5;
                for (int i = 0; i < plots; i++)
                {
                    int col = i % cols, row = i / cols;
                    Color plotA, plotB;
                    switch (season)
                    {
                        case QuarterSeason.Spring:
                            plotA = new Color(0.55f, 0.78f, 0.38f);
                            plotB = new Color(0.78f, 0.86f, 0.45f); break;
                        case QuarterSeason.Autumn:
                            plotA = new Color(0.82f, 0.62f, 0.20f);
                            plotB = new Color(0.92f, 0.74f, 0.28f); break;
                        case QuarterSeason.Winter:
                            plotA = new Color(0.82f, 0.86f, 0.88f);
                            plotB = new Color(0.68f, 0.74f, 0.76f); break;
                        default:
                            plotA = new Color(0.36f, 0.62f, 0.26f);
                            plotB = new Color(0.62f, 0.70f, 0.30f); break;
                    }
                    RectTransform plot = Panel(body, "Plot",
                        (col + row) % 2 == 0 ? plotA : plotB);
                    Place(plot,
                        -b.Size.x / 2f + pw / 2f + 3 +
                            col * (pw + 6),
                        (b.Size.y - 52) / 2f - ph / 2f - 18 -
                            row * (ph + 5),
                        pw, ph);
                }
            }
            else
            {
                RectTransform roof = Panel(body, "Roof",
                    b.Kind == QuarterBuilding.Palace
                        ? new Color(0.85f, 0.62f, 0.20f)
                        : new Color(0.30f, 0.26f, 0.30f));
                roof.localRotation = Quaternion.Euler(0, 0, 0);
                Place(roof, -8, b.Size.y / 2f - 12,
                    b.Size.x * 0.94f, 30);
                if (season == QuarterSeason.Winter)
                {
                    RectTransform snow = Panel(body, "RoofSnow",
                        new Color(0.96f, 0.98f, 1f, 0.95f));
                    Place(snow, -8, b.Size.y / 2f - 4,
                        b.Size.x * 0.96f, 12);
                }
                // 상업/인구 비례 세부 건물: 점포·민가 유닛을
                // 격자로 촘촘히 (많을수록 작고 빽빽하게)
                bool dense = b.Kind == QuarterBuilding.Shops ||
                    b.Kind == QuarterBuilding.Market ||
                    b.Kind == QuarterBuilding.Houses ||
                    b.Kind == QuarterBuilding.Academy;
                int detail = Math.Min(dense ? 14 : 8,
                    b.DetailCount);
                int drows = !dense ? 1 :
                    detail <= 5 ? 1 : detail <= 10 ? 2 : 3;
                int dcols = (detail + drows - 1) / drows;
                for (int i = 0; i < detail; i++)
                {
                    int col = i % dcols, row = i / dcols;
                    float cellW = (b.Size.x - 24) / dcols;
                    float cellH = (b.Size.y - 56) / drows;
                    float sx = -b.Size.x / 2f + 12 + cellW / 2f +
                        col * cellW;
                    float sy = (b.Size.y - 56) / 2f - cellH / 2f -
                        16 - row * cellH;
                    if (dense)
                    {
                        RectTransform unit = Panel(body, "Unit",
                            i % 3 == 0
                                ? new Color(0.66f, 0.52f, 0.36f)
                                : i % 3 == 1
                                    ? new Color(0.58f, 0.46f, 0.34f)
                                    : new Color(0.72f, 0.58f, 0.40f));
                        Place(unit, sx, sy, cellW - 6, cellH - 8);
                        RectTransform uroof = Panel(unit, "URoof",
                            new Color(0.30f, 0.26f, 0.30f));
                        Place(uroof, 0, (cellH - 8) / 2f - 5,
                            (cellW - 6) * 0.92f, 10);
                    }
                    RectTransform win = Panel(body, "Detail",
                        options.Night
                            ? new Color(1f, 0.85f, 0.45f, 0.95f)
                            : new Color(0.95f, 0.90f, 0.70f, 0.9f));
                    Place(win, sx, dense ? sy - 4 : -b.Size.y / 4f,
                        dense ? 12 : 22, dense ? 14 : 28);
                }
                if (b.Kind == QuarterBuilding.Palace ||
                    b.Kind == QuarterBuilding.Office ||
                    b.Kind == QuarterBuilding.Landmark)
                {
                    RectTransform castle = Panel(body, "Castle",
                        Color.white);
                    Image ci = castle.GetComponent<Image>();
                    if (ci != null)
                    {
                        ci.sprite = UiTheme.CastleSprite();
                        ci.color = b.Kind == QuarterBuilding.Palace
                            ? new Color(1f, 0.92f, 0.70f)
                            : new Color(0.88f, 0.88f, 0.92f);
                    }
                    Place(castle, 0, -8, b.Size.x * 0.55f,
                        b.Size.y * 0.62f);
                }
            }

            if (options.ShowLabels)
            {
                string label = !string.IsNullOrEmpty(b.LabelOverride)
                    ? b.LabelOverride
                    : L.Get(b.LabelKey);
                Text name = UiFactory.CreateText(body, "Name", label,
                    19, UiFactory.Accent, TextAnchor.MiddleCenter);
                Place(name.rectTransform, 0, b.Size.y / 2f - 18,
                    b.Size.x, 30);
                name.raycastTarget = false;
            }

            // SpyMission에서는 건물 클릭으로 명령/메뉴가 열리면
            // 안 됩니다(조사·순찰 표현만). CityLife에서는 건물
            // 클릭이 플레이어 장수의 이동 목표가 됩니다.
            bool clickable = options.Mode != QuarterMode.SpyMission &&
                (options.OnBuildingClick != null ||
                 (options.Mode == QuarterMode.CityLife &&
                  options.PlaceCommands != null)) &&
                (options.Clickable == null || options.Clickable(b.Kind));
            if (clickable)
            {
                Image img = body.GetComponent<Image>();
                if (img != null) img.raycastTarget = true;
                Button btn = body.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                QuarterBuilding kind = b.Kind;
                btn.onClick.AddListener(() =>
                {
                    // CityLife: 먼저 장수가 그 장소까지 걸어가고
                    // 도착하면 명령 UI가 활성화됩니다. 조종 장수가
                    // 없으면 기존 즉시 진입으로 폴백합니다.
                    if (options.Mode == QuarterMode.CityLife &&
                        PlayerQuarterController.Active != null &&
                        PlayerQuarterController.Active
                            .GoToBuilding(kind))
                        return;
                    if (options.OnBuildingClick != null)
                        options.OnBuildingClick(kind);
                });
            }
        }

        private static RectTransform Panel(RectTransform parent,
            string name, Color color)
        {
            RectTransform rt = UiFactory.CreatePanel(parent, name, color);
            Image img = rt.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;
            return rt;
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

    /// <summary>말풍선 공용 표시(토큰 위 작은 풍선+꼬리).</summary>
    public static class TokenBubble
    {
        public static void Show(RectTransform token, string text,
            Color bg, float seconds)
        {
            ShowInternal(token, text, bg, seconds, null, null);
        }

        /// <summary>클릭 가능한 말풍선. 클릭하면 onClick,
        /// 시간 안에 안 누르면 onExpire가 호출됩니다.</summary>
        public static void ShowClickable(RectTransform token,
            string text, Color bg, float seconds,
            Action onClick, Action onExpire)
        {
            ShowInternal(token, text, bg, seconds, onClick,
                onExpire);
        }

        private static void ShowInternal(RectTransform token,
            string text, Color bg, float seconds,
            Action onClick, Action onExpire)
        {
            if (token == null || string.IsNullOrEmpty(text)) return;
            Transform old = token.Find("Bubble");
            if (old != null)
                UnityEngine.Object.Destroy(old.gameObject);
            RectTransform bubble = UiFactory.CreatePanel(token,
                "Bubble", bg);
            bubble.anchorMin = new Vector2(0.5f, 0.5f);
            bubble.anchorMax = new Vector2(0.5f, 0.5f);
            bubble.pivot = new Vector2(0.5f, 0.5f);
            bool longText = text.Length > 24;
            bubble.anchoredPosition = new Vector2(0,
                longText ? 72f : 58f);
            bubble.sizeDelta = longText
                ? new Vector2(340f, 62f)
                : new Vector2(Math.Max(110f,
                    text.Length * 15f + 52f), 36f);
            Image img = bubble.GetComponent<Image>();
            if (img != null)
                img.raycastTarget = onClick != null;
            if (onClick != null)
            {
                // 클릭 유도: 금테 + 👁 표시
                RectTransform frame = UiFactory.CreatePanel(bubble,
                    "ClickFrame", UiFactory.Accent);
                frame.anchorMin = Vector2.zero;
                frame.anchorMax = Vector2.one;
                frame.offsetMin = new Vector2(-3, -3);
                frame.offsetMax = new Vector2(3, 3);
                frame.SetAsFirstSibling();
                Image frameImg = frame.GetComponent<Image>();
                if (frameImg != null)
                    frameImg.raycastTarget = false;
                text = "👁 " + text;
            }
            Text label = UiFactory.CreateText(bubble, "Text", text,
                15, new Color(0.12f, 0.08f, 0.04f),
                TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(6, 2);
            label.rectTransform.offsetMax = new Vector2(-6, -2);
            label.raycastTarget = false;
            RectTransform tail = UiFactory.CreatePanel(bubble,
                "Tail", bg);
            tail.anchorMin = new Vector2(0.5f, 0.5f);
            tail.anchorMax = new Vector2(0.5f, 0.5f);
            tail.pivot = new Vector2(0.5f, 0.5f);
            tail.anchoredPosition = new Vector2(0, -20f);
            tail.sizeDelta = new Vector2(12f, 12f);
            tail.localRotation = Quaternion.Euler(0, 0, 45f);
            Image tailImg = tail.GetComponent<Image>();
            if (tailImg != null) tailImg.raycastTarget = false;
            bubble.SetAsLastSibling();
            var life = bubble.gameObject
                .AddComponent<BubbleLifetime>();
            life.Seconds = seconds;
            life.OnExpire = onExpire;
            if (onClick != null)
            {
                Button btn = bubble.gameObject
                    .AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    life.Clicked = true;
                    UnityEngine.Object.Destroy(bubble.gameObject);
                    onClick();
                });
            }
        }
    }

    /// <summary>
    /// 쿼터뷰 깊이 정렬: 건물·장수·시민을 y좌표 순으로
    /// 재배열합니다. 화면 위쪽(먼 곳)이 뒤, 아래쪽(가까운
    /// 곳)이 앞이라 건물 뒤를 지나는 사람이 지붕 위에
    /// 떠 보이지 않고, 겹친 사람도 앞사람이 자연스럽게
    /// 뒷사람을 가립니다.
    /// </summary>
    public class QuarterDepthSorter : MonoBehaviour
    {
        private float _timer;

        private void Start() { Sort(); }

        private void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = 0.12f;
            Sort();
        }

        private void Sort()
        {
            var children = new List<RectTransform>();
            foreach (Transform child in transform)
            {
                RectTransform rt = child as RectTransform;
                if (rt != null) children.Add(rt);
            }
            children.Sort((a, b) =>
                SortKey(b).CompareTo(SortKey(a)));
            for (int i = 0; i < children.Count; i++)
                children[i].SetSiblingIndex(i);
        }

        private static float SortKey(RectTransform rt)
        {
            float y = rt.anchoredPosition.y;
            string n = rt.name;
            if (n.StartsWith("Shadow_")) return y + 18f;
            if (n.StartsWith("Officer_") ||
                n.StartsWith("Commoner_") ||
                n.StartsWith("ResidenceWoman_"))
                return y - 2f; // 같은 y면 사람이 건물 앞
            return y;
        }
    }

    public class BubbleLifetime : MonoBehaviour
    {
        public float Seconds = 2f;
        public bool Clicked;
        public Action OnExpire;
        private float _elapsed;
        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= Seconds)
            {
                Action expire = Clicked ? null : OnExpire;
                UnityEngine.Object.Destroy(gameObject);
                if (expire != null) expire();
            }
        }
    }

    /// <summary>장수 토큰 이동: 업무장소를 순환하고 도착하면
    /// 머물며 업무 말풍선, 백성과 마주쳐 약탈 기회가 생기면
    /// 약탈 생각 말풍선 + 백성의 도움 요청이 함께 뜹니다.</summary>
    public class OfficerTokenMover : MonoBehaviour
    {
        public Vector2[] Points;
        public bool[] Dwell;
        public string[] DwellLines;
        public float Phase;
        public float Speed = 60f; // px/초
        public int RaidPropensity;
        public string RaidLine = "";
        public Officer Officer;
        public bool Restraining;
        public string RestraintLine = "";
        // 돈 적고 무력>지력인 무장형: 조우 전 "약탈할까..?"
        public bool ThinkRaid;
        public Vector2 OfficePos = new Vector2(0f, 160f);
        public Action<Officer, CityCommoner, Vector2, bool,
            Action<string>> OnRaid;
        private bool _raidPending;
        private float _restraintCooldown;
        private float _thinkCooldown;
        private int _next = 1;
        private float _dwellLeft;
        private float _raidCooldown;
        private bool _started;
        private RectTransform _rt;
        private CommonerTokenMover[] _commoners;

        private void Start()
        {
            _rt = GetComponent<RectTransform>();
            if (Points == null || Points.Length < 2) return;
            // 위상만큼 경로를 앞당겨 장수끼리 겹치지 않게
            int skip = (int)(Phase * Points.Length);
            _next = 1 + skip % (Points.Length - 1);
            _rt.anchoredPosition = Points[_next - 1];
            _started = true;
        }

        private void Update()
        {
            if (!_started || Points == null ||
                Points.Length < 2) return;
            float dt = Time.unscaledDeltaTime;
            _raidCooldown -= dt;
            _restraintCooldown -= dt;
            _thinkCooldown -= dt;
            if (_raidPending) return;
            if (_dwellLeft > 0f)
            {
                _dwellLeft -= dt;
                CheckRaidOpportunity(false);
                return;
            }
            Vector2 target = Points[_next % Points.Length];
            Vector2 pos = _rt.anchoredPosition;
            Vector2 to = target - pos;
            float dist = to.magnitude;
            float step = Speed * dt;
            if (dist <= step)
            {
                _rt.anchoredPosition = target;
                int arrived = _next % Points.Length;
                _next++;
                if (Dwell != null && arrived < Dwell.Length &&
                    Dwell[arrived])
                {
                    _dwellLeft = 1.6f + Phase * 1.4f;
                    if (DwellLines != null &&
                        arrived < DwellLines.Length)
                        TokenBubble.Show(_rt,
                            DwellLines[arrived],
                            new Color(1f, 0.97f, 0.88f, 0.96f),
                            _dwellLeft);
                }
            }
            else
            {
                pos += to / dist * step;
                pos.y += Mathf.Abs(Mathf.Sin(
                    Time.unscaledTime * 7f + Phase * 20f)) * 0.6f;
                _rt.anchoredPosition = pos;
            }
            CheckRaidOpportunity(true);
        }

        private void CheckRaidOpportunity(bool moving)
        {
            if (_raidPending || transform.parent == null) return;
            if (_commoners == null)
                _commoners = transform.parent
                    .GetComponentsInChildren<CommonerTokenMover>();
            foreach (CommonerTokenMover commoner in _commoners)
            {
                if (commoner == null || commoner.Commoner == null)
                    continue;
                RectTransform crt = commoner
                    .GetComponent<RectTransform>();
                float distance = Vector2.Distance(
                    _rt.anchoredPosition, crt.anchoredPosition);
                if (distance > 95f)
                {
                    // 조우 전 예고: 돈 적고 무력>지력인 무장형
                    // 장수의 이동 동선이 관청에서 떨어진 민간인과
                    // 겹치기 시작하면 머리 위에 "약탈할까..?"가
                    // 잠깐 떴다 사라집니다. 실제 조우(95px)보다
                    // 먼저 끝나도록 전방 150~330px 구간에서만
                    // 표시하고, 쿨다운으로 반복 표시를 막습니다.
                    if (moving && ThinkRaid &&
                        _thinkCooldown <= 0f &&
                        _raidCooldown <= 0f &&
                        Vector2.Distance(crt.anchoredPosition,
                            OfficePos) >= 300f &&
                        Vector2.Distance(_rt.anchoredPosition,
                            OfficePos) >= 240f &&
                        Points != null && Points.Length >= 2)
                    {
                        Vector2 heading = Points[
                            _next % Points.Length] -
                            _rt.anchoredPosition;
                        Vector2 relative = crt.anchoredPosition -
                            _rt.anchoredPosition;
                        if (heading.sqrMagnitude > 1f)
                        {
                            heading.Normalize();
                            float ahead = Vector2.Dot(
                                relative, heading);
                            float side = Mathf.Abs(
                                relative.x * heading.y -
                                relative.y * heading.x);
                            if (ahead >= 150f &&
                                ahead <= 330f && side <= 115f)
                            {
                                TokenBubble.Show(_rt,
                                    L.Get(
                                        "quarter_raid_think_maybe"),
                                    new Color(1f, 0.96f, 0.78f,
                                        0.97f), 1.5f);
                                _thinkCooldown = 12f;
                            }
                        }
                    }
                    continue;
                }
                // 칭왕 이상 경쟁구도 장수: 지나치며 자제 장면
                if (Restraining)
                {
                    if (_restraintCooldown > 0f) return;
                    TokenBubble.Show(_rt, RestraintLine,
                        new Color(0.88f, 0.94f, 1f, 0.97f), 2.6f);
                    commoner.ShowBubble(
                        L.Get("quarter_commoner_safe"));
                    // 행동: 순간이동으로 건물·사람 위를 넘지
                    // 않고 잠깐 멈춰 백성이 지나가게 합니다.
                    _dwellLeft = Math.Max(_dwellLeft, 0.8f);
                    _restraintCooldown = 11f;
                    _raidCooldown = 11f;
                    return;
                }
                if (_raidCooldown > 0f || RaidPropensity < 8)
                    return;
                if (UnityEngine.Random.Range(0, 100) >=
                    RaidPropensity) { _raidCooldown = 2.5f; return; }
                // 약탈 기회 발생: 말풍선 클릭=일기토 관전,
                // 안 누르면 자동 정산 결과 말풍선.
                _raidPending = true;
                commoner.Paused = true;
                commoner.ShowHelpBubble();
                CityCommoner captured = commoner.Commoner;
                CommonerTokenMover capturedMover = commoner;
                Vector2 pos = crt.anchoredPosition;
                Action<string> showResult = resultText =>
                {
                    _raidPending = false;
                    _raidCooldown = 14f;
                    if (capturedMover != null)
                        UnityEngine.Object.Destroy(
                            capturedMover.gameObject);
                    TokenBubble.Show(_rt, resultText,
                        new Color(1f, 0.90f, 0.70f, 0.98f), 3.4f);
                };
                TokenBubble.ShowClickable(_rt,
                    RaidLine + " " +
                    L.Get("quarter_raid_watch_hint"),
                    new Color(1f, 0.82f, 0.72f, 0.97f), 5f,
                    () =>
                    {
                        if (OnRaid != null)
                            OnRaid(Officer, captured, pos, true,
                                showResult);
                        else showResult(
                            L.Get("quarter_raid_no_watch"));
                    },
                    () =>
                    {
                        if (OnRaid != null)
                            OnRaid(Officer, captured, pos, false,
                                showResult);
                        else showResult(
                            L.Get("quarter_raid_no_watch"));
                    });
                return;
            }
        }
    }

    /// <summary>
    /// 도시 생활(CityLife) 전용 플레이어 장수 조종.
    ///
    /// 방향키/WASD는 쿼터뷰 대각선 축으로 변환됩니다:
    ///   →/D = 북동(+x,+y/2), ↑/W = 북서(-x,+y/2),
    ///   ←/A = 남서(-x,-y/2), ↓/S = 남동(+x,-y/2).
    /// 두 키를 같이 누르면 합쳐져 화면 상하좌우로 움직입니다.
    /// 건물 클릭 시 도로 경로로 걸어가고, 장소 앞(도달 반경)에
    /// 닿으면 그 장소 명령 패널이 활성화됩니다. 직접 걸어서
    /// 닿아도 마찬가지이고, 멀어지면 패널이 닫힙니다.
    ///
    /// 이 컴포넌트는 CityLife에서만 붙습니다. 계략·첩보
    /// 잠입(SpyMission) 화면에는 생성되지 않으므로 타국에서
    /// 미션을 수행할 때 도시 명령 UI가 나타날 수 없습니다.
    /// </summary>
    public class PlayerQuarterController : MonoBehaviour
    {
        public static PlayerQuarterController Active;
        public CityQuarterLayout Layout;
        public CityQuarterView.RenderOptions Options;
        public RectTransform UiRoot;
        public Officer Officer;

        private RectTransform _rt;
        private readonly List<Vector2> _path =
            new List<Vector2>();
        private QuarterBuilding? _targetBuilding;
        private QuarterBuilding? _nearBuilding;
        private RectTransform _panel;
        private float _hintCooldown;
        private bool _hasMoved;

        private void OnEnable() { Active = this; }
        private void OnDisable()
        {
            if (Active == this) Active = null;
            ClosePanel();
        }
        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        private void Start()
        {
            _rt = GetComponent<RectTransform>();
            TokenBubble.Show(_rt,
                L.Get("quarter_player_control_hint"),
                new Color(0.85f, 0.95f, 1f, 0.97f), 3.2f);
        }

        /// <summary>건물 클릭: 그 장소 앞까지 도로로 걸어갑니다.
        /// 이미 닿아 있으면 명령 패널을 바로 엽니다.</summary>
        public bool GoToBuilding(QuarterBuilding kind)
        {
            if (Layout == null || Options == null ||
                Options.Mode != QuarterMode.CityLife)
                return false;
            QuarterBuildingLayout b = Layout.Find(kind);
            if (b == null) return false;
            if (_rt == null) _rt = GetComponent<RectTransform>();
            Vector2 front = CityQuarterView.FrontPointPublic(b);
            _targetBuilding = b.Kind;
            if (Vector2.Distance(_rt.anchoredPosition, front) <
                46f)
            {
                _path.Clear();
                OpenPanel(b.Kind);
                return true;
            }
            _path.Clear();
            _path.AddRange(CityQuarterView.FindRoadPath(
                Layout, _rt.anchoredPosition, front, true, 6f));
            ClosePanel();
            return true;
        }

        private void Update()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (Layout == null) return;
            float dt = Time.unscaledDeltaTime;
            _hintCooldown -= dt;

            // 쿼터뷰 대각선 축 변환
            Vector2 axis = Vector2.zero;
            if (Input.GetKey(KeyCode.RightArrow) ||
                Input.GetKey(KeyCode.D))
                axis += new Vector2(1f, 0.5f);   // 북동
            if (Input.GetKey(KeyCode.UpArrow) ||
                Input.GetKey(KeyCode.W))
                axis += new Vector2(-1f, 0.5f);  // 북서
            if (Input.GetKey(KeyCode.LeftArrow) ||
                Input.GetKey(KeyCode.A))
                axis += new Vector2(-1f, -0.5f); // 남서
            if (Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.S))
                axis += new Vector2(1f, -0.5f);  // 남동

            if (axis.sqrMagnitude > 0.01f)
            {
                _hasMoved = true;
                _path.Clear();
                _targetBuilding = null;
                float speed = Input.GetKey(KeyCode.LeftShift) ||
                    Input.GetKey(KeyCode.RightShift)
                    ? 300f : 195f;
                TryMove(axis.normalized * speed * dt);
            }
            else if (_path.Count > 0)
            {
                _hasMoved = true;
                Vector2 to = _path[0] - _rt.anchoredPosition;
                float step = 235f * dt;
                if (to.magnitude <= step)
                {
                    _rt.anchoredPosition = _path[0];
                    _path.RemoveAt(0);
                    if (_path.Count == 0 &&
                        _targetBuilding.HasValue)
                    {
                        OpenPanel(_targetBuilding.Value);
                        _targetBuilding = null;
                    }
                }
                else TryMove(to.normalized * step, true);
            }
            UpdateProximity();
        }

        private void TryMove(Vector2 delta, bool pathing = false)
        {
            Vector2 pos = _rt.anchoredPosition;
            // 축 분리 이동: 건물 모서리에 걸려도 미끄러집니다.
            Vector2 nextX = pos + new Vector2(delta.x, 0f);
            if (pathing || !Blocked(nextX)) pos = nextX;
            Vector2 nextY = pos + new Vector2(0f, delta.y);
            if (pathing || !Blocked(nextY)) pos = nextY;
            pos.x = Mathf.Clamp(pos.x,
                -CityQuarterView.ArenaW / 2f + 34f,
                CityQuarterView.ArenaW / 2f - 34f);
            pos.y = Mathf.Clamp(pos.y,
                -CityQuarterView.ArenaH / 2f + 34f,
                CityQuarterView.ArenaH / 2f - 34f);
            pos.y += Mathf.Abs(Mathf.Sin(
                Time.unscaledTime * 9f)) * 0.5f;
            _rt.anchoredPosition = pos;
        }

        private bool Blocked(Vector2 pos)
        {
            // 도시 생활에서는 농지·상가·관청 포함 모든 건물
            // 위로 올라가지 않습니다(장소 앞까지만).
            foreach (QuarterBuildingLayout b in Layout.Buildings)
            {
                if (b.Kind == QuarterBuilding.Gate) continue;
                if (Math.Abs(pos.x - b.Pos.x) <
                        b.Size.x / 2f + 8f &&
                    Math.Abs(pos.y - b.Pos.y) <
                        b.Size.y / 2f + 8f)
                    return true;
            }
            return false;
        }

        private QuarterBuilding? NearestPlace()
        {
            QuarterBuilding? best = null;
            float bestDist = 78f;
            foreach (QuarterBuildingLayout b in Layout.Buildings)
            {
                Vector2 front =
                    CityQuarterView.FrontPointPublic(b);
                float d = Vector2.Distance(
                    _rt.anchoredPosition, front);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = b.Kind;
                }
            }
            return best;
        }

        private void UpdateProximity()
        {
            QuarterBuilding? near = NearestPlace();
            if (near == _nearBuilding) return;
            _nearBuilding = near;
            // 시작 위치가 업무장소 앞이라 처음부터 패널이
            // 열리지 않게, 한 번 움직인 뒤부터 도달로 칩니다.
            if (near.HasValue && _path.Count == 0 && _hasMoved)
                OpenPanel(near.Value);
            else if (!near.HasValue)
                ClosePanel();
        }

        private void OpenPanel(QuarterBuilding kind)
        {
            ClosePanel();
            if (Options == null ||
                Options.Mode != QuarterMode.CityLife ||
                Options.PlaceCommands == null || UiRoot == null)
                return;
            List<QuarterPlaceCommand> commands =
                Options.PlaceCommands(kind);
            if (commands == null || commands.Count == 0)
            {
                if (_hintCooldown <= 0f)
                {
                    TokenBubble.Show(_rt,
                        L.Get("quarter_place_no_command"),
                        new Color(1f, 0.97f, 0.88f, 0.96f),
                        1.8f);
                    _hintCooldown = 4f;
                }
                return;
            }
            QuarterBuildingLayout b = Layout.Find(kind);
            string placeName = b == null ? kind.ToString()
                : !string.IsNullOrEmpty(b.LabelOverride)
                    ? b.LabelOverride : L.Get(b.LabelKey);
            float height = 58f + commands.Count * 48f;
            _panel = UiFactory.CreatePanel(UiRoot,
                "PlaceCommandPanel",
                new Color(0.08f, 0.07f, 0.05f, 0.94f));
            _panel.anchorMin = new Vector2(0.5f, 0.5f);
            _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            // 장소 근처에 띄우되 아레나 밖으로 나가지 않게
            Vector2 anchor = b != null ? b.Pos
                : _rt.anchoredPosition;
            float px = Mathf.Clamp(anchor.x, -400f, 400f);
            float py = Mathf.Clamp(anchor.y - 150f,
                -CityQuarterView.ArenaH / 2f + height / 2f + 6f,
                CityQuarterView.ArenaH / 2f - height / 2f - 6f);
            _panel.anchoredPosition = new Vector2(px, py);
            _panel.sizeDelta = new Vector2(360f, height);
            Text title = UiFactory.CreateText(_panel, "Title",
                "📍 " + placeName + " — " +
                L.Get("quarter_place_commands"),
                18, UiFactory.Accent, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.anchorMin =
                new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition =
                new Vector2(0f, -6f);
            title.rectTransform.sizeDelta =
                new Vector2(344f, 30f);
            title.raycastTarget = false;
            for (int i = 0; i < commands.Count; i++)
            {
                QuarterPlaceCommand cmd = commands[i];
                Button btn = UiFactory.CreateButton(_panel,
                    "PlaceCmd_" + i, cmd.Label, 16,
                    cmd.Enabled ? UiFactory.Accent
                        : UiFactory.PanelLight,
                    () =>
                    {
                        ClosePanel();
                        if (cmd.OnClick != null) cmd.OnClick();
                    });
                btn.interactable = cmd.Enabled;
                RectTransform brt =
                    btn.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.5f, 1f);
                brt.anchorMax = new Vector2(0.5f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.anchoredPosition =
                    new Vector2(0f, -42f - i * 48f);
                brt.sizeDelta = new Vector2(330f, 42f);
            }
            _panel.SetAsLastSibling();
        }

        private void ClosePanel()
        {
            if (_panel != null)
            {
                UnityEngine.Object.Destroy(_panel.gameObject);
                _panel = null;
            }
        }
    }

    /// <summary>자택 여자 이동: 자택 경계 안에서만 왕복.</summary>
    public class ResidenceWomanMover : MonoBehaviour
    {
        public float MinX, MaxX, Y, Phase;
        private void Update()
        {
            float span = Math.Max(1f, MaxX - MinX);
            float u = Mathf.PingPong(
                Time.unscaledTime * 14f + Phase * span, span);
            GetComponent<RectTransform>().anchoredPosition =
                new Vector2(MinX + u, Y +
                    Mathf.Abs(Mathf.Sin(
                        Time.unscaledTime * 5f + Phase * 9f)) * 2f);
        }
    }

    /// <summary>백성 토큰 이동: 경로를 왕복하며 살짝 통통 튑니다.</summary>
    public class CommonerTokenMover : MonoBehaviour
    {
        public Vector2[] Points;
        public float Phase;
        public float Speed = 0.03f;
        public CityCommoner Commoner;
        public bool Paused;

        public void ShowHelpBubble()
        {
            ShowBubble(L.Get("quarter_help_bubble"));
        }

        public void ShowBubble(string text)
        {
            TokenBubble.Show(GetComponent<RectTransform>(), text,
                new Color(1f, 1f, 1f, 0.97f), 2.6f);
        }
        private float _t;
        private bool _started;

        private void Update()
        {
            if (Paused || Points == null ||
                Points.Length < 2) return;
            if (!_started) { _t = Phase; _started = true; }
            _t += Time.unscaledDeltaTime * Speed;
            float cycle = _t % 2f;
            float u = cycle < 1f ? cycle : 2f - cycle;
            float total = 0f;
            for (int i = 1; i < Points.Length; i++)
                total += Vector2.Distance(Points[i - 1], Points[i]);
            float remain = u * total;
            Vector2 pos = Points[Points.Length - 1];
            for (int i = 1; i < Points.Length; i++)
            {
                float seg = Vector2.Distance(
                    Points[i - 1], Points[i]);
                if (remain <= seg)
                {
                    pos = Vector2.Lerp(Points[i - 1], Points[i],
                        seg > 0f ? remain / seg : 0f);
                    break;
                }
                remain -= seg;
            }
            pos.y += Mathf.Abs(Mathf.Sin(
                Time.unscaledTime * 6f + Phase * 20f)) * 3f;
            GetComponent<RectTransform>().anchoredPosition = pos;
        }
    }
}
