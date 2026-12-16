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

    /// <summary>민가 한 채. 소(0)·중(1)·대(2)가 섞여 있고,
    /// 장수는 직급에 맞는 크기의 민가를 목적지로 삼습니다.
    /// Door는 건물 앞에 도착한 뒤 걸어 들어가는 현관 지점.</summary>
    public class QuarterHouseUnit
    {
        public Vector2 Pos;
        public Vector2 Size;
        public int Tier; // 0 소, 1 중, 2 대
        public Vector2 Door;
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
        public int Development;      // 도시 발전도 0~100 (도로 재질)
        public Vector2 GatePos;
        public List<QuarterBuildingLayout> Buildings =
            new List<QuarterBuildingLayout>();
        // 민가 건물 안의 소·중·대 개별 주택 (목적지용)
        public List<QuarterHouseUnit> HouseUnits =
            new List<QuarterHouseUnit>();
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
                Development = development,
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

            Vector2 officeSize = new Vector2(
                Math.Min(SlotMax[0].x,
                    (isCapital ? 235 : 195) + importance * 9),
                Math.Min(SlotMax[0].y,
                    (isCapital ? 140 : 115) + importance * 6));
            Add(layout, rng, 0,
                isCapital ? QuarterBuilding.Palace
                          : QuarterBuilding.Office,
                officeSize,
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
            // 자택 기본 크기도 관청/궁전보다 작게 캡을 겁니다.
            // 플레이어 자택은 Render에서 직급 크기로 다시
            // 조정되며, 그때도 이 상한을 넘지 않습니다.
            Add(layout, rng, 7, QuarterBuilding.Residence,
                new Vector2(
                    Math.Min(170 + importance * 14,
                        officeSize.x - 28f),
                    Math.Min(70 + importance * 4,
                        officeSize.y - 30f)),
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
            BuildHouseUnits(layout);
            BuildRoadGraph(layout);
            return layout;
        }

        /// <summary>민가 유닛 배치(건물 내부 비율 좌표).
        /// 소·중·대가 섞이도록 폭·높이가 다른 주택을 두 줄로
        /// 채웁니다. 스프라이트(QuarterBuildingSprites)와
        /// 목적지 좌표(BuildHouseUnits)가 같은 배치를 씁니다.
        /// 반환: (x, y, w, h, tier) — x/y는 왼쪽·아래 기준 비율.</summary>
        public static List<Vector4> HouseUnitRects(int detail,
            out List<int> tiers)
        {
            // 유닛이 많으면 전부 작아 보여 소·중·대가 안
            // 갈리므로 최대 7채로 줄이고 크기 차를 키웁니다.
            int units = Math.Max(3, Math.Min(5, detail));
            int[] pattern = { 2, 0, 1, 2, 0 };
            int rows = 1;
            var rects = new List<Vector4>();
            tiers = new List<int>();
            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                int inRow = r == 0
                    ? (units + rows - 1) / rows
                    : units - (units + rows - 1) / rows;
                if (inRow <= 0) continue;
                float weightSum = 0f;
                for (int i = 0; i < inRow; i++)
                {
                    int t = pattern[(idx + i) % pattern.Length];
                    weightSum += t == 0 ? 0.60f
                        : t == 1 ? 1.0f : 1.70f;
                }
                float rowH = 0.80f / rows;
                float rowBottom = 0.08f + (rows - 1 - r) * rowH;
                float x = 0.04f;
                float avail = 0.92f - 0.012f * (inRow - 1);
                for (int i = 0; i < inRow; i++)
                {
                    int t = pattern[idx % pattern.Length];
                    float wgt = t == 0 ? 0.60f
                        : t == 1 ? 1.0f : 1.70f;
                    float w = avail * wgt / weightSum;
                    float h = rowH * (t == 0 ? 0.52f
                        : t == 1 ? 0.78f : 1.08f);
                    rects.Add(new Vector4(x, rowBottom, w, h));
                    tiers.Add(t);
                    x += w + 0.012f;
                    idx++;
                }
            }
            return rects;
        }

        private static void BuildHouseUnits(
            CityQuarterLayout layout)
        {
            layout.HouseUnits.Clear();
            foreach (QuarterBuildingLayout b in layout.Buildings)
            {
                if (b.Kind != QuarterBuilding.Houses) continue;
                List<int> tiers;
                List<Vector4> rects =
                    HouseUnitRects(b.DetailCount, out tiers);
                for (int i = 0; i < rects.Count; i++)
                {
                    Vector4 f = rects[i];
                    var unit = new QuarterHouseUnit
                    {
                        Tier = tiers[i],
                        Pos = new Vector2(
                            b.Pos.x + (f.x + f.z / 2f - 0.5f) *
                                b.Size.x,
                            b.Pos.y + (f.y + f.w / 2f - 0.5f) *
                                b.Size.y),
                        Size = new Vector2(f.z * b.Size.x,
                            f.w * b.Size.y),
                    };
                    unit.Door = new Vector2(unit.Pos.x,
                        b.Pos.y + (f.y - 0.5f) * b.Size.y - 3f);
                    layout.HouseUnits.Add(unit);
                }
            }
        }

        /// <summary>직급에 맞는 민가 크기 단계:
        /// 하위직급 소, 중위 중, 상위·군주 대.</summary>
        public static int HouseTierForRank(int rankTier,
            bool isRuler)
        {
            if (isRuler || rankTier >= 4) return 2;
            if (rankTier >= 2) return 1;
            return 0;
        }

        /// <summary>원하는 크기의 민가 한 채를 결정적으로
        /// 고릅니다(없으면 가장 가까운 크기).</summary>
        public static QuarterHouseUnit PickHouseUnit(
            CityQuarterLayout layout, int wantTier, int seed)
        {
            if (layout == null ||
                layout.HouseUnits.Count == 0) return null;
            for (int diff = 0; diff <= 2; diff++)
            {
                var matches = layout.HouseUnits.FindAll(u =>
                    Math.Abs(u.Tier - wantTier) == diff);
                if (matches.Count > 0)
                    return matches[((seed % matches.Count) +
                        matches.Count) % matches.Count];
            }
            return layout.HouseUnits[0];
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
            // 플레이어(장수제 본인/군주)가 이 도시에 살아
            // 자택을 '내 자택'으로 또렷이 표시할지. 비우면
            // State+CityId로 자동 판정합니다.
            public bool? PlayerHomeCity;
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
            DrawRoads(root, layout, options.Night, season);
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
            Officer homeOwner = PlayerHomeOwner(options);
            bool playerHome = options.PlayerHomeCity.HasValue
                ? options.PlayerHomeCity.Value
                : homeOwner != null;
            if (playerHome && homeOwner != null)
                ApplyResidenceRankSize(layout, options, homeOwner);
            var sorted = new List<QuarterBuildingLayout>(
                layout.Buildings);
            sorted.Sort((a, b) => b.Pos.y.CompareTo(a.Pos.y));
            foreach (QuarterBuildingLayout b in sorted)
                DrawBuilding(entities, b, options, season, playerHome);
            if (options.Commoners != null &&
                options.Commoners.Count > 0)
                DrawCommoners(entities, layout, options);
            if (options.State != null &&
                !string.IsNullOrEmpty(options.CityId))
            {
                DrawResidenceWomen(entities, layout, options, homeOwner);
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

        /// <summary>
        /// 도로는 발전도를 따라 자연스럽게 바뀝니다.
        /// 발전도 35 미만: 좁은 흙길(수레바퀴 자국·자갈·풀 가장자리),
        /// 35~69: 흙길 가운데만 돌을 깐 혼합길,
        /// 70 이상: 연석과 판석 이음새가 있는 돌길.
        /// 겨울에는 어느 재질이든 눈이 얇게 덮입니다.
        /// </summary>
        private static void DrawRoads(RectTransform root,
            CityQuarterLayout layout, bool night,
            QuarterSeason season)
        {
            int dev = layout.Development;
            bool stone = dev >= 70;
            bool mixed = !stone && dev >= 35;
            float alpha = night ? 0.55f : 0.88f;
            Color dirt = new Color(0.55f, 0.43f, 0.28f, alpha);
            Color gravel = new Color(0.54f, 0.44f, 0.30f, alpha);
            Color slab = new Color(0.52f, 0.51f, 0.48f, alpha * 0.82f);
            Color road = stone ? slab : mixed ? gravel : dirt;
            float w = stone ? 34f : mixed ? 30f : 25f;
            float[] hY = { 262f, 55f, -95f, -218f };
            float[] vX = { -545f, -256f, 256f, 545f };
            foreach (float y in hY)
            {
                RectTransform h = Panel(root, "RoadH", road);
                Place(h, 0, y, ArenaW - 40, w);
            }
            foreach (float x in vX)
            {
                RectTransform v = Panel(root, "RoadV", road);
                Place(v, x, 22, w, 510);
            }
            RectTransform center = Panel(root, "RoadCenter", road);
            Place(center, 0, -80, stone ? 68f : 58f, 300);

            if (!stone)
            {
                // 수레바퀴 자국 두 줄 (흙길·혼합길 공통)
                Color rut = new Color(0.36f, 0.27f, 0.16f,
                    night ? 0.35f : 0.55f);
                foreach (float y in hY)
                    foreach (float o in new[] { -7f, 7f })
                    {
                        RectTransform r = Panel(root, "Rut", rut);
                        Place(r, 0, y + o, ArenaW - 60, 3f);
                    }
                foreach (float x in vX)
                    foreach (float o in new[] { -7f, 7f })
                    {
                        RectTransform r = Panel(root, "Rut", rut);
                        Place(r, x + o, 22, 3f, 490);
                    }
                // 자갈·흙덩이 점묘와 가장자리 풀 (결정적 위치)
                var rng = new Rng(layout.Seed ^ 0x72ad);
                for (int i = 0; i < 110; i++)
                {
                    bool horiz = rng.Next(2) == 0;
                    float px = horiz ? rng.Next(1120) - 560
                        : vX[rng.Next(vX.Length)] +
                          rng.Next(19) - 9;
                    float py = horiz
                        ? hY[rng.Next(hY.Length)] +
                          rng.Next(19) - 9
                        : rng.Next(500) - 228;
                    bool grass = rng.Next(4) == 0;
                    RectTransform dot = Panel(root, "RoadDot",
                        grass
                            ? new Color(0.30f, 0.48f, 0.22f, 0.8f)
                            : new Color(0.42f, 0.34f, 0.22f, 0.7f));
                    Image di = dot.GetComponent<Image>();
                    if (di != null)
                        di.sprite = UiFactory.CircleSprite();
                    float sz = grass ? 9f : 5f + rng.Next(5);
                    Place(dot, px, py, sz, sz * 0.7f);
                }
            }
            if (mixed || stone)
            {
                // 판석: 혼합길은 가운데 띠만, 돌길은 전폭.
                // 이음새 선과 연석으로 포장된 느낌을 냅니다.
                float band = stone ? w : 13f;
                Color seam = new Color(0.28f, 0.30f, 0.34f,
                    night ? 0.25f : 0.38f);
                Color curb = new Color(0.64f, 0.62f, 0.58f,
                    night ? 0.35f : 0.55f);
                if (mixed)
                {
                    foreach (float y in hY)
                    {
                        RectTransform b = Panel(root,
                            "RoadBand", slab);
                        Place(b, 0, y, ArenaW - 40, band);
                    }
                    foreach (float x in vX)
                    {
                        RectTransform b = Panel(root,
                            "RoadBand", slab);
                        Place(b, x, 22, band, 510);
                    }
                }
                foreach (float y in hY)
                {
                    for (float x = -560; x <= 560; x += 46f)
                    {
                        RectTransform seamP = Panel(root,
                            "SlabSeam", seam);
                        Place(seamP, x, y, 2f, band);
                    }
                    if (stone)
                        foreach (float o in new[] { -w / 2f, w / 2f })
                        {
                            RectTransform c = Panel(root,
                                "Curb", curb);
                            Place(c, 0, y + o, ArenaW - 40, 3f);
                        }
                }
                foreach (float x in vX)
                {
                    for (float y = -228; y <= 272; y += 46f)
                    {
                        RectTransform seamP = Panel(root,
                            "SlabSeam", seam);
                        Place(seamP, x, y, band, 2f);
                    }
                    if (stone)
                        foreach (float o in new[] { -w / 2f, w / 2f })
                        {
                            RectTransform c = Panel(root,
                                "Curb", curb);
                            Place(c, x + o, 22, 3f, 510);
                        }
                }
            }
            if (season == QuarterSeason.Winter)
            {
                Color snow = new Color(1f, 1f, 1f, 0.28f);
                foreach (float y in hY)
                {
                    RectTransform sn = Panel(root, "RoadSnow", snow);
                    Place(sn, 0, y, ArenaW - 40, w * 0.8f);
                }
                foreach (float x in vX)
                {
                    RectTransform sn = Panel(root, "RoadSnow", snow);
                    Place(sn, x, 22, w * 0.8f, 510);
                }
            }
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



        /// <summary>이 도시에 사는 플레이어(장수제 본인 우선,
        /// 없으면 플레이어 군주). 자택 표시·자택 여자 기준.</summary>
        private static Officer PlayerHomeOwner(
            RenderOptions options)
        {
            if (options.State == null ||
                string.IsNullOrEmpty(options.CityId))
                return null;
            List<Officer> here =
                options.State.OfficersIn(options.CityId);
            if (options.State.PlayerOfficer != null &&
                here.Contains(options.State.PlayerOfficer))
                return options.State.PlayerOfficer;
            Officer ruler = options.State.RulerOf(
                options.State.PlayerFactionId);
            return ruler != null && here.Contains(ruler)
                ? ruler : null;
        }

        /// <summary>
        /// 플레이어 자택 크기 = 직급 크기. 하위직급(계급 0~1)은
        /// 민가 건물과 같은 크기, 직급이 오를수록 조금씩 커지되
        /// 아무리 커져도 관청/궁전보다는 작습니다(폭·높이 모두).
        /// 민가에 장수가 사는 표현이라 자택도 주택 규모를
        /// 벗어나지 않습니다.
        /// </summary>
        private static void ApplyResidenceRankSize(
            CityQuarterLayout layout, RenderOptions options,
            Officer owner)
        {
            QuarterBuildingLayout home =
                layout.Find(QuarterBuilding.Residence);
            QuarterBuildingLayout office =
                layout.Find(QuarterBuilding.Office);
            QuarterBuildingLayout houses =
                layout.Find(QuarterBuilding.Houses);
            if (home == null || options.State == null) return;
            string factionId;
            options.State.OfficerFaction.TryGetValue(
                owner.id, out factionId);
            Officer ruler = factionId != null
                ? options.State.RulerOf(factionId) : null;
            bool isRuler = ruler != null && ruler.id == owner.id;
            int rank = options.State.RankTierOf(owner.id);
            // 군사/모사 보직도 자택 규모에 반영(ResidenceView와 동일)
            if (!isRuler && options.State.PlayerOfficer != null &&
                options.State.PlayerOfficer.id == owner.id)
            {
                if (options.State.PlayerIsStrategist)
                    rank = Math.Max(rank, 5);
                else if (options.State.PlayerIsAdvisor)
                    rank = Math.Max(rank, 3);
            }
            float scale = isRuler ? 1.20f
                : rank <= 1 ? 1.0f
                : rank == 2 ? 1.04f
                : rank == 3 ? 1.08f
                : rank == 4 ? 1.12f : 1.16f;
            Vector2 baseSize = houses != null
                ? houses.Size : home.Size;
            float maxW = office != null
                ? office.Size.x - 28f : SlotMax[7].x;
            float maxH = office != null
                ? office.Size.y - 30f : SlotMax[7].y;
            home.Size = new Vector2(
                Math.Min(SlotMax[7].x,
                    Math.Min(baseSize.x * scale, maxW)),
                Math.Min(SlotMax[7].y,
                    Math.Min(baseSize.y * scale, maxH)));
            // 스프라이트 규모 단계: 하위는 민가 한 채,
            // 상위는 곁채 있는 저택.
            home.DetailCount = isRuler ? 9
                : rank <= 1 ? 2
                : rank == 2 ? 4
                : rank == 3 ? 5
                : rank == 4 ? 7 : 8;
        }

        /// <summary>사람 키는 건물 높이(62~170)의 약 1/3인
        /// 걷는 전신 스프라이트를
        /// 토큰에 붙입니다.
        /// 초상화 칩이 아니라 사람 모습이며, 이동 거리로
        /// 프레임이 넘어가 깜빡임 없이 걷습니다.</summary>
        public static QuarterFigureAnimator CreateFigure(
            RectTransform token, QuarterFigureKind kind,
            Color clothing, float w, float h,
            bool raycast = false)
        {
            RectTransform fig = Panel(token, "Figure",
                Color.white);
            Place(fig, 0, 0, w, h);
            Image img = fig.GetComponent<Image>();
            if (img != null)
            {
                img.preserveAspect = true;
                img.raycastTarget = raycast;
            }
            var anim = fig.gameObject
                .AddComponent<QuarterFigureAnimator>();
            anim.Init(kind, clothing, img, token);
            return anim;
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
                // 시민은 소·중·대 민가 중 한 채의 현관에서
                // 나와 상가로 가고, 돌아오면 그 집으로 들어갑니다.
                QuarterHouseUnit homeUnit = commoner.IsMerchant
                    ? null
                    : PickHouseUnit(layout, idx % 3,
                        HashSeed(commoner.Id) + idx * 7);
                Vector2 from = homeUnit != null
                    ? homeUnit.Door
                    : new Vector2(startB.Pos.x + lane,
                        startB.Pos.y - startB.Size.y / 2f - 20f);
                Vector2 roadFrom = new Vector2(
                    startB.Pos.x + lane,
                    startB.Pos.y - startB.Size.y / 2f - 20f);
                Vector2 to = new Vector2(endB.Pos.x + lane,
                    endB.Pos.y - endB.Size.y / 2f - 20f);
                // 도로 그래프를 따라 이동합니다. 예전 직선 동선은
                // 민가→상가 사이 창고/병영 건물을 가로질렀습니다.
                var pointList = new List<Vector2> { from };
                if (homeUnit != null) pointList.Add(roadFrom);
                foreach (Vector2 wp in FindRoadPath(layout,
                             roadFrom, to, true, 4f))
                {
                    // 시민끼리 완전히 겹치지 않게 차선만큼만
                    // 비키되 아레나·건물 쪽으로 밀지 않습니다.
                    Vector2 p = wp;
                    if (Math.Abs(p.x) < 540f) p.x += lane * 0.35f;
                    if (Math.Abs(p.y) < 250f) p.y += lane * 0.2f;
                    pointList.Add(p);
                }
                var points = pointList.ToArray();
                // 민간인은 초상화 칩이 아니라 걷는 전신
                // 스프라이트: 상인(봇짐·주판·갓/비녀)과
                // 시민 남녀(상투/치마)가 실루엣으로 갈립니다.
                RectTransform token = Panel(root,
                    "Commoner_" + idx, new Color(0, 0, 0, 0));
                Place(token, from.x, from.y, 46f, 58f);
                Image tokenImg = token.GetComponent<Image>();
                if (tokenImg != null)
                    tokenImg.raycastTarget =
                        options.OnCommonerClick != null;
                QuarterFigureKind figKind = commoner.IsMerchant
                    ? (commoner.Female
                        ? QuarterFigureKind.MerchantFemale
                        : QuarterFigureKind.MerchantMale)
                    : (commoner.Female
                        ? QuarterFigureKind.CitizenFemale
                        : QuarterFigureKind.CitizenMale);
                Color figColor = commoner.IsMerchant
                    ? new Color(0.72f, 0.45f, 0.16f)
                    : commoner.Female
                        ? new Color(0.78f, 0.42f, 0.52f)
                        : new Color(0.32f, 0.44f, 0.62f);
                // 사람 키 28: 민가 한 채보다 작게(비율 맞춤).
                // 클릭 영역(토큰 46x58)은 그대로 둡니다.
                CreateFigure(token, figKind, figColor,
                    21f, 28f, options.OnCommonerClick != null);
                {
                    // 역할 배지: 상인=상, 시민=민 (오른쪽 위)
                    RectTransform badge = Panel(token, "RoleBadge",
                        commoner.IsMerchant
                            ? new Color(0.55f, 0.32f, 0.05f, 0.97f)
                            : new Color(0.16f, 0.28f, 0.42f, 0.95f));
                    Place(badge, 12f, 12f, 15f, 15f);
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
                        10, Color.white, TextAnchor.MiddleCenter);
                    badgeText.fontStyle = FontStyle.Bold;
                    Place(badgeText.rectTransform, 0, 0, 15f, 15f);
                    badgeText.raycastTarget = false;
                }
                Text name = UiFactory.CreateText(token, "Name",
                    (L.IsEnglish
                        ? (commoner.IsMerchant ? "Merchant " : "Citizen ")
                        : (commoner.IsMerchant ? "상인 " : "시민 ")) +
                    (L.IsEnglish ? commoner.NameEn
                                 : commoner.NameKo),
                    12, Color.white, TextAnchor.MiddleCenter);
                name.fontStyle = FontStyle.Bold;
                Place(name.rectTransform, 0, -23f, 112f, 20f);
                name.raycastTarget = false;
                // 이름표 배경
                RectTransform nameBg = Panel(token, "NameBg",
                    new Color(0f, 0f, 0f, 0.45f));
                Place(nameBg, 0, -23f, 104f, 20f);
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
                // 민가 목적지는 직급에 맞는 크기: 하위 소,
                // 중위 중, 상위·군주 대 민가 현관으로 갑니다.
                Officer officerRuler = factionId != null
                    ? options.State.RulerOf(factionId) : null;
                QuarterHouseUnit officerHouse = PickHouseUnit(
                    layout,
                    HouseTierForRank(
                        options.State.RankTierOf(officer.id),
                        officerRuler != null &&
                            officerRuler.id == officer.id),
                    HashSeed(officer.id));
                Vector2 prevExit = Vector2.zero;
                Vector2 firstExit = Vector2.zero;
                string firstLine = "";
                bool first = true;
                for (int k = 0; k < kinds.Length; k++)
                {
                    int ki = (start + k) % kinds.Length;
                    QuarterBuildingLayout b = layout.Find(kinds[ki]);
                    if (b == null) continue;
                    bool isHouse =
                        kinds[ki] == QuarterBuilding.Houses &&
                        officerHouse != null;
                    Vector2 front = FrontPoint(b, lane);
                    Vector2 target = isHouse
                        ? officerHouse.Door : front;
                    if (first)
                    {
                        points.Add(target); dwell.Add(true);
                        dwellLines.Add(workLines[ki]);
                        firstExit = front;
                        firstLine = workLines[ki];
                        first = false;
                    }
                    else
                    {
                        // 현관에서 나올 때는 건물 앞 도로까지
                        // 걸어 나온 뒤 도로 경로를 탑니다.
                        if (prevExit != points[points.Count - 1])
                        {
                            points.Add(prevExit);
                            dwell.Add(false);
                            dwellLines.Add("");
                        }
                        foreach (Vector2 wp in FindRoadPath(
                                     layout, prevExit, front,
                                     true, 4f))
                        {
                            points.Add(wp); dwell.Add(false);
                            dwellLines.Add("");
                        }
                        if (isHouse)
                        {
                            points.Add(target);
                            dwell.Add(false);
                            dwellLines.Add("");
                        }
                        dwell[dwell.Count - 1] = true;
                        dwellLines[dwellLines.Count - 1] =
                            workLines[ki];
                    }
                    prevExit = front;
                }
                if (points.Count < 2) { idx++; continue; }
                // 순환 복귀 경로 (현관 출발이면 도로로 나와서)
                if (prevExit != points[points.Count - 1])
                {
                    points.Add(prevExit); dwell.Add(false);
                    dwellLines.Add("");
                }
                foreach (Vector2 wp in FindRoadPath(
                             layout, prevExit, firstExit, true, 4f))
                {
                    points.Add(wp); dwell.Add(false);
                    dwellLines.Add("");
                }
                if (points[0] != firstExit)
                {
                    points.Add(points[0]); dwell.Add(true);
                    dwellLines.Add(firstLine);
                }

                // 장수가 많은 수도에서도 토큰이 서로를 덮지
                // 않도록 인원수에 따라 크기를 줄입니다.
                // 장수는 초상화 칩이 아니라 갑옷·투구·망토·
                // 검을 찬 걷는 전신 스프라이트입니다. 초상화는
                // 대사 말풍선이 뜰 때만 그 안에 들어갑니다.
                // 사람 키 약 30(인원 많으면 24): 민가 한 채
                // 높이보다 작아 건물 비율이 맞습니다.
                float tokenSize = officers.Count > 36 ? 17f
                    : officers.Count > 20 ? 20f : 22f;
                float tokenH = tokenSize * 1.34f;
                RectTransform token = Panel(root,
                    "Officer_" + officer.id, new Color(0, 0, 0, 0));
                Place(token, points[0].x, points[0].y,
                    tokenSize, tokenH);
                Image tokenImg = token.GetComponent<Image>();
                if (tokenImg != null) tokenImg.raycastTarget = false;
                CreateFigure(token, QuarterFigureKind.Officer,
                    factionColor, tokenSize, tokenH);
                // 세력색 깃발 (민간인과의 구별)
                RectTransform flag = Panel(token, "Flag",
                    factionColor);
                Place(flag, tokenSize * 0.42f,
                    tokenH * 0.40f, 13f, 9f);
                Text name = UiFactory.CreateText(token, "Name",
                    "⚔ " + L.Name(officer),
                    officers.Count > 36 ? 11 : 12,
                    new Color(1f, 0.88f, 0.45f),
                    TextAnchor.MiddleCenter);
                name.fontStyle = FontStyle.Bold;
                Place(name.rectTransform, 0,
                    -tokenH / 2f - 10f, 104f, 20f);
                name.raycastTarget = false;
                RectTransform nameBg = Panel(token, "NameBg",
                    new Color(0.08f, 0.05f, 0f, 0.72f));
                Place(nameBg, 0, -tokenH / 2f - 10f,
                    96f, 20f);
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
                    Place(ring, 0, -tokenH / 2f + 5f,
                        tokenSize + 12f, 18f);
                    Image ringImg = ring.GetComponent<Image>();
                    if (ringImg != null)
                    {
                        ringImg.sprite = MinigameFx.RingSprite();
                        ringImg.raycastTarget = false;
                    }
                    ring.SetAsFirstSibling();
                    Text star = UiFactory.CreateText(token, "Star",
                        "★", 17, new Color(0.55f, 0.90f, 1f),
                        TextAnchor.MiddleCenter);
                    Place(star.rectTransform, -tokenSize / 2f,
                        tokenH / 2f, 20f, 20f);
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
            CityQuarterLayout layout, RenderOptions options,
            Officer owner)
        {
            QuarterBuildingLayout home =
                layout.Find(QuarterBuilding.Residence);
            // 플레이어가 사는 도시에서만 자택 여자가 보입니다.
            if (home == null || owner == null) return;
            var spouses = MarriageSystem.SpousesOf(
                options.State, owner.id);
            int idx = 0;
            foreach (SpouseRecord spouse in spouses)
            {
                if (idx >= 6) break; // 자택 안 표시 상한
                RectTransform token = Panel(root,
                    "ResidenceWoman_" + idx, new Color(0, 0, 0, 0));
                float x = home.Pos.x - home.Size.x / 2f + 28f +
                    idx * 30f;
                Place(token, x, home.Pos.y - 10f, 24f, 34f);
                Image img = token.GetComponent<Image>();
                if (img != null) img.raycastTarget = false;
                CreateFigure(token,
                    QuarterFigureKind.ResidenceWoman,
                    new Color(0.80f, 0.48f, 0.58f), 19f, 26f);
                Text name = UiFactory.CreateText(token, "Name",
                    MarriageSystem.SpouseDisplayName(
                        options.State, spouse),
                    10, Color.white, TextAnchor.MiddleCenter);
                Place(name.rectTransform, 0, -21f, 72f, 17f);
                name.raycastTarget = false;
                var mover = token.gameObject
                    .AddComponent<ResidenceWomanMover>();
                // 자택 건물 경계 안에서만 왕복
                mover.MinX = home.Pos.x - home.Size.x / 2f + 24f;
                mover.MaxX = home.Pos.x + home.Size.x / 2f - 24f;
                mover.Y = home.Pos.y - 10f;
                mover.Phase = idx * 0.37f;
                idx++;
            }
        }

        private static void DrawBuilding(RectTransform root,
            QuarterBuildingLayout b, RenderOptions options,
            QuarterSeason season, bool playerHome = false)
        {
            // 그림자 (쿼터뷰 깊이감)
            RectTransform shadow = Panel(root, "Shadow_" + b.Kind,
                new Color(0f, 0f, 0f, 0.28f));
            Place(shadow, b.Pos.x + 10, b.Pos.y - 10,
                b.Size.x, b.Size.y * 0.82f);

            // 당시(후한) 건물 실사풍 절차 스프라이트: 기와
            // 팔작지붕·처마·기둥·창살·석축 기단·현판/깃발을
            // 그리고, 발전도(DetailCount)가 높을수록 곁채·
            // 2층·점포/민가 유닛이 늘며 건물 규모 자체도
            // 레이아웃 크기 공식으로 커집니다.
            bool isPlayerHome = playerHome &&
                b.Kind == QuarterBuilding.Residence;
            RectTransform body = Panel(root, "B_" + b.Kind,
                Color.white);
            Place(body, b.Pos.x, b.Pos.y, b.Size.x, b.Size.y);
            Image bodyImg = body.GetComponent<Image>();
            if (bodyImg != null)
            {
                bodyImg.sprite = QuarterBuildingSprites.Get(
                    b.Kind, b.DetailCount, season,
                    options.Night, isPlayerHome);
                bodyImg.preserveAspect = false;
                bodyImg.raycastTarget = false;
            }
            if (isPlayerHome)
            {
                // 내 자택: 금테 + 등불 글로우로 한눈에 구분
                RectTransform frame = Panel(root, "HomeFrame",
                    new Color(1f, 0.80f, 0.30f, 0.95f));
                Place(frame, b.Pos.x, b.Pos.y,
                    b.Size.x + 10f, b.Size.y + 10f);
                frame.SetSiblingIndex(
                    body.GetSiblingIndex());
                Image frameImg = frame.GetComponent<Image>();
                if (frameImg != null)
                {
                    frameImg.sprite = MinigameFx.RingSprite();
                    frameImg.raycastTarget = false;
                }
            }

            if (options.ShowLabels)
            {
                string label = isPlayerHome
                    ? L.Get("quarter_my_residence")
                    : !string.IsNullOrEmpty(b.LabelOverride)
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

    /// <summary>거리 사람 종류. 실루엣·복장이 서로 다릅니다:
    /// 장수(갑옷·투구·망토·검), 순찰병(투구·창·방패),
    /// 상인 남녀(봇짐·주판/바구니), 시민 남녀(상투/치마),
    /// 자택 여자(긴 치마·비녀).</summary>
    public enum QuarterFigureKind
    {
        Officer, Patrol, MerchantMale, MerchantFemale,
        CitizenMale, CitizenFemale, ResidenceWoman,
    }

    /// <summary>
    /// 걷는 전신 스프라이트 절차 생성 + 캐시. 프레임 4장
    /// (다리·팔 교차, 옷자락 흔들림)을 한 번만 만들어
    /// 재사용하므로 깜빡임이 없습니다. 초상화는 여기 없고
    /// 대사 말풍선에만 들어갑니다.
    /// </summary>
    public static class QuarterFigureSprites
    {
        private static readonly Dictionary<string, Sprite[]> Cache =
            new Dictionary<string, Sprite[]>();

        public static Sprite[] Frames(QuarterFigureKind kind,
            Color clothing)
        {
            string key = kind + "|" +
                Mathf.RoundToInt(clothing.r * 20) + "," +
                Mathf.RoundToInt(clothing.g * 20) + "," +
                Mathf.RoundToInt(clothing.b * 20);
            Sprite[] frames;
            if (Cache.TryGetValue(key, out frames)) return frames;
            frames = new Sprite[4];
            for (int f = 0; f < 4; f++)
                frames[f] = Draw(kind, clothing, f);
            Cache[key] = frames;
            return frames;
        }

        private static Sprite Draw(QuarterFigureKind kind,
            Color cloth, int frame)
        {
            const int W = 96, H = 128;
            var px = new Color[W * H];
            // 걷기 위상: 0·2 중립, 1 왼발, 3 오른발
            float swing = frame == 1 ? 1f : frame == 3 ? -1f : 0f;
            float bob = frame == 1 || frame == 3 ? 2f : 0f;
            bool female = kind == QuarterFigureKind.MerchantFemale ||
                kind == QuarterFigureKind.CitizenFemale ||
                kind == QuarterFigureKind.ResidenceWoman;
            Color skin = new Color(0.96f, 0.80f, 0.62f);
            Color hair = new Color(0.16f, 0.12f, 0.10f);
            Color dark = cloth * 0.62f;
            Color light = Color.Lerp(cloth, Color.white, 0.28f);
            Color pants = kind == QuarterFigureKind.Officer ||
                kind == QuarterFigureKind.Patrol
                ? new Color(0.24f, 0.24f, 0.30f)
                : new Color(0.42f, 0.38f, 0.34f);
            // 그림자
            Ellipse(px, W, H, 48, 8, 30, 7,
                new Color(0, 0, 0, 0.30f));
            float hipY = 52 + bob;
            // 망토(장수) / 봇짐(상인) 뒤쪽
            if (kind == QuarterFigureKind.Officer)
                Poly(px, W, H, new[] {
                    34f, 96 + bob, 62f, 96 + bob,
                    68 + swing * 4, 34f, 28 + swing * 4, 34f },
                    new Color(0.55f, 0.16f, 0.14f));
            if (kind == QuarterFigureKind.MerchantMale)
                Rect(px, W, H, 20, 66 + bob, 18, 30,
                    new Color(0.55f, 0.42f, 0.26f));
            // 다리: 보폭 교차 (치마는 아래로 넓게)
            if (female)
            {
                Poly(px, W, H, new[] {
                    36f, hipY + 16, 60f, hipY + 16,
                    66 + swing * 5, 14f, 30 + swing * 5, 14f },
                    cloth);
                Poly(px, W, H, new[] {
                    44f, hipY + 16, 52f, hipY + 16,
                    56 + swing * 5, 14f, 40 + swing * 5, 14f },
                    light);
                Rect(px, W, H, 34 + swing * 7, 8, 13, 7,
                    new Color(0.30f, 0.20f, 0.16f));
                Rect(px, W, H, 50 - swing * 7, 8, 13, 7,
                    new Color(0.30f, 0.20f, 0.16f));
            }
            else
            {
                Line(px, W, H, 43, hipY, 41 + swing * 7, 32,
                    9, pants);
                Line(px, W, H, 41 + swing * 7, 32,
                    40 + swing * 13, 14, 7, pants);
                Line(px, W, H, 53, hipY, 55 - swing * 7, 32,
                    9, pants * 0.85f);
                Line(px, W, H, 55 - swing * 7, 32,
                    56 - swing * 13, 14, 7, pants * 0.85f);
                Rect(px, W, H, 32 + swing * 13, 7, 16, 8,
                    new Color(0.22f, 0.16f, 0.12f));
                Rect(px, W, H, 48 - swing * 13, 7, 16, 8,
                    new Color(0.22f, 0.16f, 0.12f));
            }
            // 몸통: 옷 + 겹깃 + 허리띠
            Poly(px, W, H, new[] {
                37f, 94 + bob, 59f, 94 + bob,
                58f, hipY, 38f, hipY }, cloth);
            Poly(px, W, H, new[] {
                49f, 94 + bob, 59f, 94 + bob,
                58f, hipY, 49f, hipY }, dark);
            Line(px, W, H, 42, 82 + bob, 41, hipY + 2, 2, dark);
            Line(px, W, H, 54, 82 + bob, 55, hipY + 2, 2,
                dark);
            Line(px, W, H, 42, 92 + bob, 52, 76 + bob, 5,
                light);
            Rect(px, W, H, 35, hipY + 8, 26, 7,
                new Color(0.28f, 0.20f, 0.12f));
            Rect(px, W, H, 45, hipY + 8, 7, 7,
                new Color(0.92f, 0.72f, 0.28f));
            if (kind == QuarterFigureKind.Officer ||
                kind == QuarterFigureKind.Patrol)
            {
                // 갑옷 비늘
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 4; c++)
                        Rect(px, W, H, 37 + c * 6,
                            74 + bob + r * 7, 5, 5,
                            (r + c) % 2 == 0
                                ? new Color(0.62f, 0.64f, 0.68f)
                                : new Color(0.42f, 0.44f, 0.50f));
            }
            // 팔: 다리와 반대로 흔들림
            Line(px, W, H, 38, 90 + bob, 31 - swing * 5,
                72 + bob, 10, cloth);
            Line(px, W, H, 31 - swing * 5, 72 + bob,
                28 - swing * 9, 58 + bob, 6, skin);
            Line(px, W, H, 58, 90 + bob, 65 + swing * 5,
                72 + bob, 10, dark);
            Line(px, W, H, 65 + swing * 5, 72 + bob,
                68 + swing * 9, 58 + bob, 6, skin);
            Ellipse(px, W, H, 28 - swing * 9, 56 + bob, 6, 6,
                skin);
            Ellipse(px, W, H, 68 + swing * 9, 56 + bob, 6, 6,
                skin);
            // 소품
            if (kind == QuarterFigureKind.Patrol)
            {
                Line(px, W, H, 74, 116, 70 + swing * 4, 22, 4,
                    new Color(0.45f, 0.32f, 0.18f));
                Poly(px, W, H, new[] {
                    74f, 126f, 69f, 112f, 79f, 112f },
                    new Color(0.85f, 0.87f, 0.90f));
                Ellipse(px, W, H, 24, 68 + bob, 13, 17,
                    new Color(0.36f, 0.42f, 0.62f));
                Ellipse(px, W, H, 24, 68 + bob, 7, 10,
                    new Color(0.78f, 0.66f, 0.30f));
            }
            if (kind == QuarterFigureKind.Officer)
            {
                Line(px, W, H, 66, hipY + 10,
                    78 + swing * 5, 30, 5,
                    new Color(0.82f, 0.84f, 0.88f));
                Rect(px, W, H, 62, hipY + 10, 10, 5,
                    new Color(0.92f, 0.72f, 0.28f));
            }
            if (kind == QuarterFigureKind.MerchantMale)
            {
                Rect(px, W, H, 62, 52 + bob, 20, 13,
                    new Color(0.48f, 0.32f, 0.16f));
                for (int i = 0; i < 4; i++)
                    Ellipse(px, W, H, 66 + i * 5, 58 + bob,
                        2.4f, 2.4f,
                        new Color(0.95f, 0.80f, 0.35f));
            }
            if (kind == QuarterFigureKind.MerchantFemale)
            {
                Poly(px, W, H, new[] {
                    60f, 62 + bob, 82f, 62 + bob,
                    76f, 42 + bob, 66f, 42 + bob },
                    new Color(0.62f, 0.48f, 0.28f));
                Ellipse(px, W, H, 71, 63 + bob, 10, 5,
                    new Color(0.55f, 0.72f, 0.35f));
            }
            // 머리·머리모양
            Rect(px, W, H, 45, 92 + bob, 6, 8, skin * 0.9f);
            Ellipse(px, W, H, 48, 107 + bob, 9, 11, skin);
            Ellipse(px, W, H, 44.5f, 108 + bob, 1.4f, 2f,
                hair);
            Ellipse(px, W, H, 51.5f, 108 + bob, 1.4f, 2f,
                hair);
            Line(px, W, H, 45.5f, 102 + bob, 50.5f,
                102 + bob, 1.6f, new Color(0.62f, 0.38f,
                0.30f));
            if (kind == QuarterFigureKind.Officer ||
                kind == QuarterFigureKind.Patrol)
            {
                Poly(px, W, H, new[] {
                    33f, 112 + bob, 63f, 112 + bob,
                    58f, 124 + bob, 38f, 124 + bob },
                    kind == QuarterFigureKind.Officer
                        ? new Color(0.55f, 0.48f, 0.30f)
                        : new Color(0.34f, 0.40f, 0.58f));
                Rect(px, W, H, 31, 109 + bob, 34, 6,
                    new Color(0.30f, 0.28f, 0.30f));
                if (kind == QuarterFigureKind.Officer)
                    Line(px, W, H, 48, 124 + bob,
                        56 + swing * 3, 128, 6,
                        new Color(0.80f, 0.20f, 0.16f));
            }
            else if (kind == QuarterFigureKind.MerchantMale)
            {
                Ellipse(px, W, H, 48, 119 + bob, 21, 6,
                    new Color(0.72f, 0.58f, 0.34f));
                Rect(px, W, H, 39, 119 + bob, 18, 9, hair);
                Poly(px, W, H, new[] {
                    42f, 98 + bob, 54f, 98 + bob,
                    48f, 86 + bob }, hair); // 수염
            }
            else if (female)
            {
                Ellipse(px, W, H, 48, 116 + bob, 14, 9, hair);
                Ellipse(px, W, H, 48, 124 + bob, 7, 6, hair);
                Line(px, W, H, 52, 124 + bob, 62, 128, 3,
                    new Color(0.92f, 0.72f, 0.28f));
                Rect(px, W, H, 33, 92 + bob, 6, 22, hair);
                Rect(px, W, H, 57, 92 + bob, 6, 22, hair);
            }
            else
            {
                Ellipse(px, W, H, 48, 117 + bob, 13, 8, hair);
                Ellipse(px, W, H, 48, 124 + bob, 6, 5, hair);
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32,
                false);
            tex.SetPixels(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H),
                new Vector2(0.5f, 0.5f), 100f);
        }

        internal static void Rect(Color[] px, int W, int H,
            float x, float y, float w, float h, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(x));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(x + w));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(y));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(y + h));
            for (int yy = y0; yy <= y1; yy++)
                for (int xx = x0; xx <= x1; xx++)
                    Blend(px, yy * W + xx, c);
        }

        internal static void Ellipse(Color[] px, int W, int H,
            float cx, float cy, float rx, float ry, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + rx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + ry));
            for (int yy = y0; yy <= y1; yy++)
                for (int xx = x0; xx <= x1; xx++)
                {
                    float dx = (xx - cx) / rx;
                    float dy = (yy - cy) / ry;
                    if (dx * dx + dy * dy <= 1f)
                        Blend(px, yy * W + xx, c);
                }
        }

        internal static void Line(Color[] px, int W, int H,
            float x0, float y0, float x1, float y1,
            float width, Color c)
        {
            int steps = Mathf.Max(2,
                Mathf.CeilToInt(Vector2.Distance(
                    new Vector2(x0, y0), new Vector2(x1, y1))));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Ellipse(px, W, H, Mathf.Lerp(x0, x1, t),
                    Mathf.Lerp(y0, y1, t), width / 2f,
                    width / 2f, c);
            }
        }

        internal static void Poly(Color[] px, int W, int H,
            float[] pts, Color c)
        {
            float minX = pts[0], maxX = pts[0];
            float minY = pts[1], maxY = pts[1];
            for (int i = 0; i < pts.Length; i += 2)
            {
                minX = Math.Min(minX, pts[i]);
                maxX = Math.Max(maxX, pts[i]);
                minY = Math.Min(minY, pts[i + 1]);
                maxY = Math.Max(maxY, pts[i + 1]);
            }
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxX));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY));
            int n = pts.Length / 2;
            for (int yy = y0; yy <= y1; yy++)
                for (int xx = x0; xx <= x1; xx++)
                {
                    bool inside = false;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                    {
                        float xi = pts[i * 2], yi = pts[i * 2 + 1];
                        float xj = pts[j * 2], yj = pts[j * 2 + 1];
                        if ((yi > yy) != (yj > yy) &&
                            xx < (xj - xi) * (yy - yi) /
                                (yj - yi) + xi)
                            inside = !inside;
                    }
                    if (inside) Blend(px, yy * W + xx, c);
                }
        }

        internal static void Blend(Color[] px, int i, Color c)
        {
            if (c.a >= 0.999f) { px[i] = c; return; }
            Color d = px[i];
            float a = c.a + d.a * (1f - c.a);
            if (a <= 0f) { px[i] = new Color(0, 0, 0, 0); return; }
            px[i] = new Color(
                (c.r * c.a + d.r * d.a * (1f - c.a)) / a,
                (c.g * c.a + d.g * d.a * (1f - c.a)) / a,
                (c.b * c.a + d.b * d.a * (1f - c.a)) / a, a);
        }
    }

    /// <summary>
    /// 걷기 애니메이션: 토큰이 실제로 이동한 거리로만
    /// 프레임이 넘어갑니다. 멈추면 중립 자세, 방향이
    /// 바뀔 때만 좌우 반전(히스테리시스)이라 깜빡임이
    /// 없습니다. 스프라이트는 캐시를 재사용합니다.
    /// </summary>
    public class QuarterFigureAnimator : MonoBehaviour
    {
        public QuarterFigureKind Kind;
        public Color Clothing = Color.white;
        private Image _img;
        private RectTransform _token;
        private RectTransform _fig;
        private Sprite[] _frames;
        private Vector2 _last;
        private float _phase;
        private int _frame = -1;
        private float _facing = 1f;
        private bool _ready;

        public void Init(QuarterFigureKind kind, Color clothing,
            Image img, RectTransform token)
        {
            Kind = kind;
            Clothing = clothing;
            _img = img;
            _token = token;
            _fig = GetComponent<RectTransform>();
            _frames = QuarterFigureSprites.Frames(kind, clothing);
            _last = token != null
                ? token.anchoredPosition : Vector2.zero;
            _ready = true;
            SetFrame(0);
        }

        public void SetKind(QuarterFigureKind kind, Color clothing)
        {
            if (Kind == kind && Clothing == clothing) return;
            Init(kind, clothing, _img, _token);
        }

        private void SetFrame(int f)
        {
            if (_img == null || _frames == null ||
                f == _frame) return;
            _frame = f;
            _img.sprite = _frames[f];
        }

        private void Update()
        {
            if (!_ready || _token == null) return;
            Vector2 pos = _token.anchoredPosition;
            Vector2 delta = pos - _last;
            _last = pos;
            float dist = delta.magnitude;
            if (dist < 0.02f)
            {
                SetFrame(0);
                return;
            }
            _phase += dist / 13f;
            SetFrame(Mathf.FloorToInt(_phase) % 4);
            if (Mathf.Abs(delta.x) > 0.25f)
            {
                float want = delta.x > 0f ? 1f : -1f;
                if (want != _facing)
                {
                    _facing = want;
                    if (_fig != null)
                        _fig.localScale =
                            new Vector3(_facing, 1f, 1f);
                }
            }
        }
    }

    /// <summary>
    /// 후한 건물 실사풍 절차 스프라이트. 기와 팔작지붕
    /// (처마·용마루·기와줄), 목조 기둥, 창살문, 석축 기단,
    /// 현판·깃발·등불·차양 등 종류별 장식을 그리고,
    /// DetailCount(발전도 등 수치)가 높을수록 곁채·2층·
    /// 유닛이 늘어 규모 차이가 보입니다. 캐시 재사용.
    /// </summary>
    public static class QuarterBuildingSprites
    {
        private static readonly Dictionary<string, Sprite> Cache =
            new Dictionary<string, Sprite>();

        public static Sprite Get(QuarterBuilding kind, int detail,
            QuarterSeason season, bool night, bool playerHome)
        {
            int tier = detail <= 3 ? 0 : detail <= 7 ? 1 : 2;
            string key = kind + "|" + detail + "|" + season +
                "|" + night + "|" + playerHome;
            Sprite sprite;
            if (Cache.TryGetValue(key, out sprite)) return sprite;
            sprite = Draw(kind, detail, tier, season, night,
                playerHome);
            Cache[key] = sprite;
            return sprite;
        }

        private static Sprite Draw(QuarterBuilding kind,
            int detail, int tier, QuarterSeason season,
            bool night, bool playerHome)
        {
            const int W = 384, H = 256;
            var px = new Color[W * H];
            float dim = night ? 0.68f : 1f;
            Color wall = Shade(new Color(0.88f, 0.80f, 0.66f),
                dim);
            Color timber = Shade(new Color(0.38f, 0.26f, 0.16f),
                dim);
            Color roof = Shade(kind == QuarterBuilding.Palace
                ? new Color(0.26f, 0.28f, 0.34f)
                : new Color(0.34f, 0.35f, 0.39f), dim);
            Color roofDark = roof * 0.72f;
            Color stone = Shade(new Color(0.52f, 0.50f, 0.47f),
                dim);
            Color red = Shade(new Color(0.62f, 0.22f, 0.16f),
                dim);
            // 마당/석축 바닥
            QuarterFigureSprites.Ellipse(px, W, H, 192, 26,
                178, 26, new Color(0, 0, 0, 0.25f));
            QuarterFigureSprites.Rect(px, W, H, 24, 18, 336, 22,
                stone);
            for (int i = 0; i < 12; i++)
                QuarterFigureSprites.Rect(px, W, H,
                    30 + i * 28, 20, 2, 18, stone * 0.8f);

            if (kind == QuarterBuilding.Farm)
            {
                DrawFarm(px, W, H, detail, season, dim);
                return Finish(px, W, H);
            }
            if (kind == QuarterBuilding.Houses)
            {
                // 소·중·대 민가가 섞인 동네: 목적지 좌표와
                // 같은 HouseUnitRects 배치를 그립니다.
                List<int> tiers;
                List<Vector4> rects =
                    CityQuarterView.HouseUnitRects(detail,
                        out tiers);
                for (int i = 0; i < rects.Count; i++)
                {
                    Vector4 f = rects[i];
                    Hall(px, W, H, f.x * W, f.y * H,
                        f.z * W - 4, f.w * H - 4,
                        wall, timber, roof, roofDark, season,
                        night, tiers[i] == 2);
                }
                return Finish(px, W, H);
            }
            if (kind == QuarterBuilding.Gate)
            {
                QuarterFigureSprites.Rect(px, W, H, 40, 40,
                    304, 120, stone);
                for (int i = 0; i < 10; i++)
                    QuarterFigureSprites.Rect(px, W, H,
                        48 + i * 30, 146, 18, 18, stone * 0.9f);
                QuarterFigureSprites.Poly(px, W, H, new[] {
                    150f, 40f, 234f, 40f, 234f, 110f,
                    212f, 140f, 172f, 140f, 150f, 110f },
                    Shade(new Color(0.16f, 0.12f, 0.10f), dim));
                QuarterFigureSprites.Rect(px, W, H, 188, 40, 8,
                    96, timber);
                Hall(px, W, H, 110, 158, 164, 76, wall, red,
                    roof, roofDark, season, night, true);
                return Finish(px, W, H);
            }
            if (kind == QuarterBuilding.Landmark)
            {
                // 누각/탑: 층마다 지붕이 겹침
                int floors = 2 + tier;
                for (int f = 0; f < floors; f++)
                {
                    float wdt = 190 - f * 34;
                    Hall(px, W, H, 192 - wdt / 2f,
                        40 + f * 52, wdt, 56, wall, red,
                        roof, roofDark, season, night,
                        f == floors - 1);
                }
                return Finish(px, W, H);
            }

            if (kind == QuarterBuilding.Residence &&
                detail <= 2)
            {
                // 하위직급 자택: 민가 한 채와 같은 모습.
                Hall(px, W, H, 72, 40, 240, 150, wall, timber,
                    roof, roofDark, season, night, playerHome);
                QuarterFigureSprites.Rect(px, W, H, 20, 34,
                    344, 20, wall * 0.92f);
                QuarterFigureSprites.Rect(px, W, H, 16, 52,
                    352, 8, roof);
                Tree(px, W, H, 52, 70, season, dim);
                return Finish(px, W, H);
            }
            bool grand = kind == QuarterBuilding.Palace ||
                kind == QuarterBuilding.Office;
            // 곁채 (발전도 높을수록)
            if (tier >= 1)
            {
                Hall(px, W, H, 18, 40, 96, 104, wall, timber,
                    roof, roofDark, season, night, false);
                Hall(px, W, H, 270, 40, 96, 104, wall, timber,
                    roof, roofDark, season, night, false);
            }
            if (kind == QuarterBuilding.Residence)
            {
                // 담장 + 대문 + 나무
                QuarterFigureSprites.Rect(px, W, H, 20, 34,
                    344, 34, wall * 0.92f);
                QuarterFigureSprites.Rect(px, W, H, 16, 64,
                    352, 10, roof);
                QuarterFigureSprites.Rect(px, W, H, 168, 30,
                    48, 44, playerHome ? red : timber);
                QuarterFigureSprites.Rect(px, W, H, 189, 30,
                    5, 44, timber * 0.7f);
                Tree(px, W, H, 52, 78, season, dim);
                Tree(px, W, H, 332, 78, season, dim);
            }
            float mainW = tier == 0 ? 220 : tier == 1 ? 252 : 276;
            float mainH = grand ? 168 : 138;
            if (tier == 2 && !grand) mainH = 158;
            Hall(px, W, H, 192 - mainW / 2f, 40, mainW, mainH,
                wall, grand || playerHome ? red : timber,
                roof, roofDark, season, night, true);
            if (tier == 2 && (grand ||
                kind == QuarterBuilding.Academy ||
                kind == QuarterBuilding.Tavern))
                Hall(px, W, H, 192 - mainW * 0.32f,
                    40 + mainH - 18, mainW * 0.64f, 62,
                    wall, timber, roof, roofDark, season,
                    night, true);

            // 종류별 장식
            switch (kind)
            {
                case QuarterBuilding.Shops:
                case QuarterBuilding.Market:
                    for (int i = 0; i < 3 + tier * 2; i++)
                    {
                        float ax = 52 + i * (280f / (2 + tier * 2));
                        QuarterFigureSprites.Poly(px, W, H,
                            new[] { ax, 92f, ax + 52, 92f,
                                ax + 44, 70f, ax + 8, 70f },
                            Shade(i % 2 == 0
                                ? new Color(0.72f, 0.30f, 0.22f)
                                : new Color(0.88f, 0.78f, 0.58f),
                                dim));
                        QuarterFigureSprites.Rect(px, W, H,
                            ax + 8, 42, 36, 28,
                            Shade(new Color(0.55f, 0.40f, 0.24f),
                                dim));
                    }
                    break;
                case QuarterBuilding.Tavern:
                    for (int i = 0; i < 4 + tier; i++)
                    {
                        float lx = 70 + i * 58;
                        QuarterFigureSprites.Line(px, W, H,
                            lx, 150, lx, 132, 3, timber);
                        QuarterFigureSprites.Ellipse(px, W, H,
                            lx, 120, 13, 16,
                            new Color(0.92f, 0.30f, 0.18f,
                                night ? 1f : 0.92f));
                        QuarterFigureSprites.Ellipse(px, W, H,
                            lx, 120, 6, 9,
                            new Color(1f, 0.82f, 0.40f));
                    }
                    Banner(px, W, H, 330, 96, red, dim);
                    break;
                case QuarterBuilding.Barracks:
                    for (int i = 0; i < 3 + tier; i++)
                    {
                        float tx = 36 + i * 86;
                        QuarterFigureSprites.Poly(px, W, H,
                            new[] { tx, 40f, tx + 64, 40f,
                                tx + 32, 96f },
                            Shade(new Color(0.62f, 0.58f, 0.46f),
                                dim));
                        QuarterFigureSprites.Line(px, W, H,
                            tx + 32, 96, tx + 32, 118, 3,
                            timber);
                        QuarterFigureSprites.Poly(px, W, H,
                            new[] { tx + 32, 118f, tx + 58, 110f,
                                tx + 32, 102f }, red);
                    }
                    break;
                case QuarterBuilding.Warehouse:
                    for (int i = 0; i < 4 + tier * 2; i++)
                    {
                        float sx = 44 + i * 42;
                        QuarterFigureSprites.Ellipse(px, W, H,
                            sx, 52, 17, 14,
                            Shade(new Color(0.74f, 0.62f, 0.42f),
                                dim));
                        QuarterFigureSprites.Rect(px, W, H,
                            sx - 14, 60, 28, 5,
                            Shade(new Color(0.50f, 0.38f, 0.22f),
                                dim));
                    }
                    break;
                case QuarterBuilding.Academy:
                    Tree(px, W, H, 44, 70, season, dim);
                    Tree(px, W, H, 340, 70, season, dim);
                    Banner(px, W, H, 330, 110,
                        Shade(new Color(0.20f, 0.42f, 0.40f),
                            dim), dim);
                    break;
                case QuarterBuilding.Office:
                case QuarterBuilding.Palace:
                    Banner(px, W, H, 44, 120, red, dim);
                    Banner(px, W, H, 330, 120, red, dim);
                    // 북/계단
                    QuarterFigureSprites.Ellipse(px, W, H,
                        192, 52, 26, 20, red);
                    QuarterFigureSprites.Ellipse(px, W, H,
                        192, 52, 17, 13, wall);
                    break;
                case QuarterBuilding.Residence:
                    if (playerHome)
                        for (int i = 0; i < 2; i++)
                        {
                            float lx = i == 0 ? 150 : 234;
                            QuarterFigureSprites.Ellipse(px, W, H,
                                lx, 92, 14, 17,
                                new Color(0.94f, 0.32f, 0.18f));
                            QuarterFigureSprites.Ellipse(px, W, H,
                                lx, 92, 7, 10,
                                new Color(1f, 0.84f, 0.42f));
                        }
                    break;
            }
            return Finish(px, W, H);
        }

        private static void Hall(Color[] px, int W, int H,
            float x, float y, float w, float h, Color wall,
            Color timber, Color roof, Color roofDark,
            QuarterSeason season, bool night, bool plaque)
        {
            float roofH = Math.Min(h * 0.52f, Math.Max(14f, h * 0.42f));
            float wallTop = y + h - roofH;
            float depthX = w * 0.16f, depthY = h * 0.16f;
            QuarterFigureSprites.Poly(px, W, H, new[] {
                x + w - 8, wallTop, x + w - 8 + depthX,
                wallTop + depthY, x + w - 8 + depthX,
                y + depthY, x + w - 8, y }, wall * 0.78f);
            // 벽 + 기둥
            QuarterFigureSprites.Rect(px, W, H, x + 8, y,
                w - 16, wallTop - y, wall);
            int pillars = Math.Max(1,
                Mathf.RoundToInt(w / 64f));
            for (int i = 0; i <= pillars; i++)
            {
                float pxp = x + 10 + i * (w - 20) / pillars;
                QuarterFigureSprites.Rect(px, W, H, pxp - 4, y,
                    8, wallTop - y, timber);
            }
            // 창살문/창
            int bays = Math.Max(1, pillars);
            for (int i = 0; i < bays; i++)
            {
                float bx = x + 14 + i * (w - 28) / bays;
                float bw = (w - 28) / bays - 8;
                bool door = i == bays / 2;
                QuarterFigureSprites.Rect(px, W, H, bx, y + 4,
                    bw, wallTop - y - 12,
                    door ? timber * 0.8f
                        : new Color(0.96f, 0.88f, 0.68f,
                            night ? 1f : 0.9f));
                for (int g = 1; g < 4; g++)
                {
                    QuarterFigureSprites.Rect(px, W, H,
                        bx + bw * g / 4f, y + 4, 2,
                        wallTop - y - 12, timber);
                    QuarterFigureSprites.Rect(px, W, H, bx,
                        y + 4 + (wallTop - y - 12) * g / 4f,
                        bw, 2, timber);
                }
            }
            // 팔작지붕: 처마 곡선 + 기와줄 + 용마루
            QuarterFigureSprites.Poly(px, W, H, new[] {
                x + w + 6, wallTop, x + w + 6 + depthX,
                wallTop + depthY, x + w * 0.82f + depthX,
                y + h + depthY, x + w * 0.82f, y + h },
                roofDark);
            QuarterFigureSprites.Poly(px, W, H, new[] {
                x - 6, wallTop, x + w + 6, wallTop,
                x + w * 0.82f, y + h, x + w * 0.18f, y + h },
                roof);
            for (int r = 1; r < 5; r++)
            {
                float t = r / 5f;
                float yy = wallTop + roofH * t;
                QuarterFigureSprites.Line(px, W, H,
                    x - 6 + (w * 0.18f + 6) * t, yy,
                    x + w + 6 - (w * 0.18f + 6) * t, yy, 2,
                    roofDark);
            }
            QuarterFigureSprites.Poly(px, W, H, new[] {
                x - 6, wallTop, x + w + 6, wallTop,
                x + w * 0.90f, wallTop + roofH * 0.45f,
                x + w * 0.10f, wallTop + roofH * 0.45f },
                roofDark);
            int tiles = Math.Max(6, Mathf.RoundToInt(w / 16f));
            for (int i = 0; i <= tiles; i++)
            {
                float tx = x + i * w / tiles;
                float topX = x + w * 0.18f +
                    i * w * 0.64f / tiles;
                QuarterFigureSprites.Line(px, W, H, tx, wallTop,
                    topX, y + h, 2, roofDark);
            }
            QuarterFigureSprites.Rect(px, W, H,
                x + w * 0.16f, y + h - 5, w * 0.68f, 9,
                roofDark);
            QuarterFigureSprites.Ellipse(px, W, H,
                x + w * 0.16f, y + h, 8, 7, roofDark);
            QuarterFigureSprites.Ellipse(px, W, H,
                x + w * 0.84f, y + h, 8, 7, roofDark);
            if (season == QuarterSeason.Winter)
                QuarterFigureSprites.Poly(px, W, H, new[] {
                    x + w * 0.14f, y + h - 12,
                    x + w * 0.86f, y + h - 12,
                    x + w * 0.80f, y + h + 2,
                    x + w * 0.20f, y + h + 2 },
                    new Color(0.96f, 0.98f, 1f, 0.95f));
            if (plaque)
            {
                QuarterFigureSprites.Rect(px, W, H,
                    x + w / 2f - 26, wallTop - 24, 52, 18,
                    new Color(0.20f, 0.16f, 0.12f));
                QuarterFigureSprites.Rect(px, W, H,
                    x + w / 2f - 22, wallTop - 20, 44, 10,
                    new Color(0.92f, 0.76f, 0.42f));
            }
        }

        private static void DrawFarm(Color[] px, int W, int H,
            int detail, QuarterSeason season, float dim)
        {
            int plots = Math.Max(2, Math.Min(15, detail));
            int rows = plots <= 5 ? 1 : plots <= 10 ? 2 : 3;
            int cols = (plots + rows - 1) / rows;
            Color a, b;
            switch (season)
            {
                case QuarterSeason.Spring:
                    a = new Color(0.55f, 0.78f, 0.38f);
                    b = new Color(0.78f, 0.86f, 0.45f); break;
                case QuarterSeason.Autumn:
                    a = new Color(0.82f, 0.62f, 0.20f);
                    b = new Color(0.92f, 0.74f, 0.28f); break;
                case QuarterSeason.Winter:
                    a = new Color(0.82f, 0.86f, 0.88f);
                    b = new Color(0.68f, 0.74f, 0.76f); break;
                default:
                    a = new Color(0.36f, 0.62f, 0.26f);
                    b = new Color(0.62f, 0.70f, 0.30f); break;
            }
            for (int i = 0; i < plots; i++)
            {
                int c = i % cols, r = i / cols;
                float pw = 330f / cols, ph = 150f / rows;
                float x = 27 + c * pw, y = 34 + r * ph;
                // 원근 논두렁
                QuarterFigureSprites.Poly(px, W, H, new[] {
                    x + 6, y, x + pw - 6, y,
                    x + pw - 14, y + ph - 6, x + 14, y + ph - 6 },
                    Shade((c + r) % 2 == 0 ? a : b, dim));
                for (int g = 1; g < 5; g++)
                    QuarterFigureSprites.Line(px, W, H,
                        x + 10, y + ph * g / 5f,
                        x + pw - 10, y + ph * g / 5f, 2,
                        Shade(a * 0.75f, dim));
            }
            // 수로 + 초가 오두막 + 허수아비 + 울타리
            QuarterFigureSprites.Rect(px, W, H, 24, 28, 336, 8,
                Shade(new Color(0.30f, 0.52f, 0.72f), dim));
            Hall(px, W, H, 286, 168, 78, 62,
                Shade(new Color(0.86f, 0.78f, 0.62f), dim),
                Shade(new Color(0.38f, 0.26f, 0.16f), dim),
                Shade(new Color(0.72f, 0.58f, 0.32f), dim),
                Shade(new Color(0.55f, 0.42f, 0.22f), dim),
                season, false, false);
            QuarterFigureSprites.Line(px, W, H, 70, 60, 70,
                126, 5, Shade(new Color(0.42f, 0.30f, 0.18f),
                    dim));
            QuarterFigureSprites.Line(px, W, H, 44, 104, 96,
                104, 5, Shade(new Color(0.42f, 0.30f, 0.18f),
                    dim));
            QuarterFigureSprites.Ellipse(px, W, H, 70, 132,
                11, 11, Shade(new Color(0.88f, 0.76f, 0.48f),
                    dim));
            for (int i = 0; i < 12; i++)
                QuarterFigureSprites.Rect(px, W, H,
                    28 + i * 30, 36, 5, 22,
                    Shade(new Color(0.45f, 0.34f, 0.20f), dim));
        }

        private static void Tree(Color[] px, int W, int H,
            float x, float y, QuarterSeason season, float dim)
        {
            QuarterFigureSprites.Rect(px, W, H, x - 4, y, 8,
                44, Shade(new Color(0.36f, 0.26f, 0.18f), dim));
            Color leaf = season == QuarterSeason.Spring
                ? new Color(0.94f, 0.64f, 0.74f)
                : season == QuarterSeason.Autumn
                    ? new Color(0.84f, 0.44f, 0.18f)
                    : season == QuarterSeason.Winter
                        ? new Color(0.50f, 0.44f, 0.40f)
                        : new Color(0.20f, 0.48f, 0.24f);
            QuarterFigureSprites.Ellipse(px, W, H, x, y + 62,
                30, 26, Shade(leaf, dim));
            QuarterFigureSprites.Ellipse(px, W, H, x - 18,
                y + 48, 20, 17, Shade(leaf * 0.85f, dim));
            QuarterFigureSprites.Ellipse(px, W, H, x + 18,
                y + 48, 20, 17, Shade(leaf * 1.08f, dim));
        }

        private static void Banner(Color[] px, int W, int H,
            float x, float y, Color color, float dim)
        {
            QuarterFigureSprites.Line(px, W, H, x, y + 64, x,
                y - 30, 4,
                Shade(new Color(0.36f, 0.26f, 0.18f), dim));
            QuarterFigureSprites.Poly(px, W, H, new[] {
                x, y + 64, x + 34, y + 52, x, y + 38 }, color);
        }

        private static Color Shade(Color c, float dim)
        {
            return new Color(Mathf.Clamp01(c.r * dim),
                Mathf.Clamp01(c.g * dim),
                Mathf.Clamp01(c.b * dim), c.a);
        }

        private static Sprite Finish(Color[] px, int W, int H)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32,
                false);
            tex.SetPixels(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H),
                new Vector2(0.5f, 0.5f), 100f);
        }
    }

    /// <summary>말풍선 공용 표시(토큰 위 작은 풍선+꼬리).</summary>
    public static class TokenBubble
    {
        public static void Show(RectTransform token, string text,
            Color bg, float seconds)
        {
            ShowInternal(token, text, bg, seconds, null, null,
                null);
        }

        /// <summary>장수 대사: 말풍선 안에만 초상화가
        /// 들어갑니다(거리 토큰은 걷는 스프라이트).</summary>
        public static void Show(RectTransform token, string text,
            Color bg, float seconds, Officer speaker)
        {
            ShowInternal(token, text, bg, seconds, null, null,
                speaker);
        }

        /// <summary>클릭 가능한 말풍선. 클릭하면 onClick,
        /// 시간 안에 안 누르면 onExpire가 호출됩니다.</summary>
        public static void ShowClickable(RectTransform token,
            string text, Color bg, float seconds,
            Action onClick, Action onExpire)
        {
            ShowInternal(token, text, bg, seconds, onClick,
                onExpire, null);
        }

        public static void ShowClickable(RectTransform token,
            string text, Color bg, float seconds,
            Action onClick, Action onExpire, Officer speaker)
        {
            ShowInternal(token, text, bg, seconds, onClick,
                onExpire, speaker);
        }

        private static void ShowInternal(RectTransform token,
            string text, Color bg, float seconds,
            Action onClick, Action onExpire, Officer speaker)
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
                longText ? 56f : 44f);
            float portraitW = speaker != null ? 52f : 0f;
            bubble.sizeDelta = longText
                ? new Vector2(340f + portraitW, 64f)
                : new Vector2(Math.Max(110f,
                    text.Length * 15f + 52f) + portraitW, 44f);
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
            label.rectTransform.offsetMin =
                new Vector2(6 + portraitW, 2);
            label.rectTransform.offsetMax = new Vector2(-6, -2);
            if (speaker != null)
            {
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(bubble, speaker, 42f);
                RectTransform prt = portrait
                    .GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0f, 0.5f);
                prt.anchorMax = new Vector2(0f, 0.5f);
                prt.pivot = new Vector2(0f, 0.5f);
                prt.anchoredPosition = new Vector2(5f, 0f);
                prt.sizeDelta = new Vector2(42f, 42f);
            }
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
        // 건물 안: 도착해 말풍선을 띄운 뒤 약 5초간
        // 건물 안에 들어간 것으로 보이지 않다가, 그 건물
        // 현관에서 다시 스폰되어 다음 목적지로 갑니다.
        private float _insideLeft;
        private float _pauseLeft; // 자제 장면 등 제자리 멈춤
        private CanvasGroup _group;
        public bool IsInside { get { return _insideLeft > 0f; } }
        private float _raidCooldown;
        private bool _started;
        private RectTransform _rt;
        private CommonerTokenMover[] _commoners;

        private void Start()
        {
            _rt = GetComponent<RectTransform>();
            _group = GetComponent<CanvasGroup>() ??
                gameObject.AddComponent<CanvasGroup>();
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
            if (_insideLeft > 0f)
            {
                _insideLeft -= dt;
                if (_insideLeft <= 0f && _group != null)
                {
                    // 현관에서 다시 스폰
                    _group.alpha = 1f;
                    _group.blocksRaycasts = true;
                }
                return;
            }
            if (_pauseLeft > 0f)
            {
                _pauseLeft -= dt;
                return;
            }
            if (_dwellLeft > 0f)
            {
                _dwellLeft -= dt;
                if (_dwellLeft <= 0f)
                {
                    // 건물 안으로 들어감: 5초간 보이지 않음
                    _insideLeft = 5f;
                    if (_group != null)
                    {
                        _group.alpha = 0f;
                        _group.blocksRaycasts = false;
                    }
                    return;
                }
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
                    // 현관에서 잠깐 업무 대사 후 건물 안으로
                    _dwellLeft = 0.9f;
                    if (DwellLines != null &&
                        arrived < DwellLines.Length)
                        TokenBubble.Show(_rt,
                            DwellLines[arrived],
                            new Color(1f, 0.97f, 0.88f, 0.96f),
                            _dwellLeft, Officer);
                }
            }
            else
            {
                pos += to / dist * step;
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
                if (commoner == null || commoner.Commoner == null ||
                    commoner.IsInside)
                    continue;
                RectTransform crt = commoner
                    .GetComponent<RectTransform>();
                float distance = Vector2.Distance(
                    _rt.anchoredPosition, crt.anchoredPosition);
                if (distance > 72f)
                {
                    // 조우 전 예고: 돈 적고 무력>지력인 무장형
                    // 장수의 이동 동선이 관청에서 떨어진 민간인과
                    // 겹치기 시작하면 머리 위에 "약탈할까..?"가
                    // 잠깐 떴다 사라집니다. 실제 조우(72px, 가까워져 약탈당할 때 도와주세요)보다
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
                            if (ahead >= 170f &&
                                ahead <= 340f && side <= 115f)
                            {
                                TokenBubble.Show(_rt,
                                    L.Get(
                                        "quarter_raid_think_maybe"),
                                    new Color(1f, 0.96f, 0.78f,
                                        0.97f), 1.5f, Officer);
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
                        new Color(0.88f, 0.94f, 1f, 0.97f), 2.6f,
                        Officer);
                    commoner.ShowBubble(
                        L.Get("quarter_commoner_safe"));
                    // 행동: 순간이동으로 건물·사람 위를 넘지
                    // 않고 잠깐 멈춰 백성이 지나가게 합니다.
                    _pauseLeft = Math.Max(_pauseLeft, 0.8f);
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
                        new Color(1f, 0.90f, 0.70f, 0.98f), 3.4f,
                        Officer);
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
                    }, Officer);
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
                new Color(0.85f, 0.95f, 1f, 0.97f), 3.2f,
                Officer);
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
                        1.8f, Officer);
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
                new Vector2(MinX + u, Y);
        }
    }

    /// <summary>백성 토큰 이동: 경로를 왕복합니다. 양쪽
    /// 건물(민가 현관·상가·시장)에 도착하면 약 5초간 건물
    /// 안에 들어간 것으로 보이지 않다가 그 건물에서 다시
    /// 스폰되어 반대쪽 목적지로 갑니다.</summary>
    public class CommonerTokenMover : MonoBehaviour
    {
        public Vector2[] Points;
        public float Phase;
        public float Speed = 0.03f;
        public CityCommoner Commoner;
        public bool Paused;
        public bool IsInside { get { return _insideLeft > 0f; } }

        public void ShowHelpBubble()
        {
            ShowBubble(L.Get("quarter_help_bubble"));
        }

        public void ShowBubble(string text)
        {
            TokenBubble.Show(GetComponent<RectTransform>(), text,
                new Color(1f, 1f, 1f, 0.97f), 2.6f);
        }

        private RectTransform _rt;
        private CanvasGroup _group;
        private int _next = 1;
        private int _dir = 1;
        private float _insideLeft;
        private bool _started;

        private void Start()
        {
            _rt = GetComponent<RectTransform>();
            _group = GetComponent<CanvasGroup>() ??
                gameObject.AddComponent<CanvasGroup>();
            if (Points == null || Points.Length < 2) return;
            // 위상만큼 경로를 앞당겨 시민끼리 겹치지 않게
            float total = 0f;
            for (int i = 1; i < Points.Length; i++)
                total += Vector2.Distance(Points[i - 1],
                    Points[i]);
            float remain = Phase * total;
            _rt.anchoredPosition = Points[0];
            for (int i = 1; i < Points.Length; i++)
            {
                float seg = Vector2.Distance(Points[i - 1],
                    Points[i]);
                if (remain <= seg)
                {
                    _rt.anchoredPosition = Vector2.Lerp(
                        Points[i - 1], Points[i],
                        seg > 0f ? remain / seg : 0f);
                    _next = i;
                    break;
                }
                remain -= seg;
                _next = i;
            }
            _started = true;
        }

        private void Update()
        {
            if (Paused || !_started || Points == null ||
                Points.Length < 2) return;
            float dt = Time.unscaledDeltaTime;
            if (_insideLeft > 0f)
            {
                _insideLeft -= dt;
                if (_insideLeft <= 0f && _group != null)
                {
                    _group.alpha = 1f;
                    _group.blocksRaycasts = true;
                }
                return;
            }
            // Speed(주기/초)를 px/초로 환산
            float step = (38f + Speed * 700f) * dt;
            Vector2 target = Points[_next];
            Vector2 pos = _rt.anchoredPosition;
            Vector2 to = target - pos;
            if (to.magnitude <= step)
            {
                _rt.anchoredPosition = target;
                bool endpoint = _next == 0 ||
                    _next == Points.Length - 1;
                if (endpoint)
                {
                    // 건물 안으로: 5초간 보이지 않다가 스폰
                    _insideLeft = 5f;
                    if (_group != null)
                    {
                        _group.alpha = 0f;
                        _group.blocksRaycasts = false;
                    }
                    _dir = _next == 0 ? 1 : -1;
                }
                _next += _dir;
                _next = Math.Max(0,
                    Math.Min(Points.Length - 1, _next));
            }
            else
            {
                _rt.anchoredPosition =
                    pos + to.normalized * step;
            }
        }
    }
}
