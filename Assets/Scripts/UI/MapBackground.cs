using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>채워진 다각형(삼각형 부채꼴)을 그리는 UI 그래픽.</summary>
    public class PolygonDrawer : Graphic
    {
        public List<Vector2> Points = new List<Vector2>();
        public List<Color> PointColors = new List<Color>();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Points == null || Points.Count < 3) return;
            // 오목 다각형도 채울 수 있게 귀 자르기(ear clipping)로 삼각분할
            List<int> idx = new List<int>();
            for (int i = 0; i < Points.Count; i++) idx.Add(i);
            float area = 0f;
            for (int i = 0; i < Points.Count; i++)
            {
                Vector2 a = Points[i];
                Vector2 b = Points[(i + 1) % Points.Count];
                area += a.x * b.y - b.x * a.y;
            }
            bool ccw = area > 0f;
            int guard = Points.Count * Points.Count;
            while (idx.Count > 3 && guard-- > 0)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int prev = idx[(i + idx.Count - 1) % idx.Count];
                    int cur = idx[i];
                    int next = idx[(i + 1) % idx.Count];
                    Vector2 a = Points[prev], b = Points[cur], c = Points[next];
                    float cross = (b.x - a.x) * (c.y - b.y) -
                                  (b.y - a.y) * (c.x - b.x);
                    if (ccw ? cross <= 0f : cross >= 0f) continue;
                    bool inside = false;
                    foreach (int j in idx)
                    {
                        if (j == prev || j == cur || j == next) continue;
                        if (PointInTriangle(Points[j], a, b, c))
                        { inside = true; break; }
                    }
                    if (inside) continue;
                    AddTri(vh, prev, cur, next);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) AddTri(vh, idx[0], idx[1], idx[2]);
        }

        private void AddTri(VertexHelper vh, int a, int b, int c)
        {
            int start = vh.currentVertCount;
            vh.AddVert(Points[a], ColorAt(a), Vector2.zero);
            vh.AddVert(Points[b], ColorAt(b), Vector2.zero);
            vh.AddVert(Points[c], ColorAt(c), Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        private static float Sign(Vector2 p, Vector2 a, Vector2 b)
        {
            return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        }

        private Color ColorAt(int i)
        {
            return i < PointColors.Count ? PointColors[i] : color;
        }
    }

    /// <summary>
    /// 지도 배경 제공자. 실제 맵 이미지가 준비되면 이 인터페이스로 교체합니다.
    /// project는 (경도, 위도) → 지도 로컬 좌표 변환입니다.
    /// </summary>
    public interface IMapBackgroundProvider
    {
        void Build(RectTransform mapRoot, Func<float, float, Vector2> project);
    }

    /// <summary>
    /// 비공개 상용 맵 이미지 사용:
    /// Assets/Resources/Commercial/Map/map_background.png
    /// 이미지는 지도 전체 영역(도시 좌표 범위 + 여백)에 맞춰 늘어납니다.
    /// 파일이 없으면 아무것도 그리지 않고 false를 반환하는 대신,
    /// 호출 쪽이 절차적 배경으로 넘어갈 수 있게 HasImage로 확인합니다.
    /// </summary>
    public class CommercialMapBackgroundProvider : IMapBackgroundProvider
    {
        public bool HasImage
        {
            get { return Resources.Load<Sprite>("Commercial/Map/map_background") != null; }
        }

        public void Build(RectTransform mapRoot, Func<float, float, Vector2> project)
        {
            Sprite sprite = Resources.Load<Sprite>("Commercial/Map/map_background");
            if (sprite == null) return;
            RectTransform rt = UiFactory.CreatePanel(mapRoot, "MapBackgroundImage",
                Color.white);
            UiFactory.Stretch(rt);
            Image img = rt.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
        }
    }

    /// <summary>
    /// 외부 이미지 없이 코드로 그리는 지형 배경.
    /// 육지 윤곽(본토+한반도+해남+대만), 황하/장강/회수, 주요 산맥을
    /// Texture2D로 래스터화해 Image로 깝니다. (Graphic 메시 방식은
    /// 실기기에서 그려지지 않아 텍스처 방식으로 교체했습니다.)
    /// 좌표는 대략적인 지리 윤곽이며, 도시 120개가 모두 육지 위에
    /// 오도록 검증했습니다.
    /// </summary>
    public class ProceduralMapBackgroundProvider : IMapBackgroundProvider
    {

        // 육지 윤곽 (경도, 위도). 본토 / 한반도 / 해남 / 대만.
        private static readonly float[][][] LandPolygons =
        {
            new[]
            {
                new[] { 127.5f, 42.7f }, new[] { 125.2f, 42.4f },
                new[] { 124.4f, 40.2f }, new[] { 122.2f, 40.9f },
                new[] { 121.0f, 40.7f }, new[] { 119.8f, 39.9f },
                new[] { 117.8f, 39.1f }, new[] { 118.9f, 38.3f },
                new[] { 119.0f, 37.4f }, new[] { 120.8f, 37.5f },
                new[] { 122.5f, 37.4f }, new[] { 122.0f, 36.9f },
                new[] { 120.9f, 35.4f }, new[] { 119.3f, 34.6f },
                new[] { 120.9f, 32.0f }, new[] { 121.9f, 30.9f },
                new[] { 121.8f, 28.8f }, new[] { 120.8f, 27.2f },
                new[] { 119.7f, 26.1f }, new[] { 118.1f, 24.6f },
                new[] { 116.7f, 23.4f }, new[] { 114.5f, 22.5f },
                new[] { 113.0f, 22.0f }, new[] { 111.0f, 21.2f },
                new[] { 110.0f, 20.3f }, new[] { 109.4f, 21.2f },
                new[] { 108.0f, 21.8f }, new[] { 106.9f, 20.9f },
                new[] { 106.0f, 18.8f }, new[] { 107.8f, 16.2f },
                new[] { 106.5f, 15.8f }, new[] { 104.0f, 16.5f },
                new[] { 102.5f, 17.8f }, new[] { 100.5f, 19.5f },
                new[] { 99.2f, 21.8f }, new[] { 98.6f, 24.8f },
                new[] { 98.3f, 27.5f }, new[] { 96.5f, 29.5f },
                new[] { 94.5f, 31.5f }, new[] { 93.5f, 34.0f },
                new[] { 93.8f, 37.0f }, new[] { 93.6f, 39.2f },
                new[] { 94.2f, 40.9f }, new[] { 99.0f, 40.9f },
                new[] { 103.0f, 40.6f }, new[] { 106.5f, 41.6f },
                new[] { 110.0f, 42.0f }, new[] { 114.0f, 42.2f },
                new[] { 118.0f, 42.3f }, new[] { 122.0f, 42.4f },
            },
            new[]
            {
                new[] { 124.4f, 40.2f }, new[] { 125.8f, 40.6f },
                new[] { 127.2f, 39.8f }, new[] { 128.0f, 38.6f },
                new[] { 128.6f, 37.6f }, new[] { 127.8f, 36.9f },
                new[] { 127.2f, 35.2f }, new[] { 126.3f, 34.8f },
                new[] { 126.2f, 36.6f }, new[] { 125.2f, 37.9f },
                new[] { 124.4f, 39.0f },
            },
            new[]
            {
                new[] { 108.7f, 19.4f }, new[] { 109.3f, 20.3f },
                new[] { 110.4f, 20.4f }, new[] { 111.1f, 19.6f },
                new[] { 110.6f, 18.7f }, new[] { 109.5f, 18.5f },
            },
            new[]
            {
                new[] { 120.0f, 25.3f }, new[] { 121.9f, 25.0f },
                new[] { 121.8f, 23.5f }, new[] { 120.8f, 22.0f },
                new[] { 120.1f, 23.0f },
            },
        };

        private static readonly float[][] YellowRiver =
        {
            new[] { 96.0f, 35.8f }, new[] { 100.5f, 36.2f },
            new[] { 103.8f, 36.1f }, new[] { 106.8f, 37.5f },
            new[] { 110.5f, 39.8f }, new[] { 110.6f, 35.0f },
            new[] { 113.6f, 34.9f }, new[] { 116.5f, 35.4f },
            new[] { 118.8f, 37.7f },
        };

        private static readonly float[][] YangtzeRiver =
        {
            new[] { 97.0f, 31.5f }, new[] { 100.0f, 29.0f },
            new[] { 103.0f, 28.8f }, new[] { 106.5f, 29.6f },
            new[] { 108.9f, 29.7f }, new[] { 111.3f, 30.7f },
            new[] { 112.2f, 30.3f }, new[] { 114.3f, 30.6f },
            new[] { 116.0f, 29.7f }, new[] { 118.8f, 32.1f },
            new[] { 120.2f, 32.2f }, new[] { 121.9f, 31.4f },
        };

        private static readonly float[][] HuaiRiver =
        {
            new[] { 112.5f, 32.9f }, new[] { 114.5f, 32.8f },
            new[] { 116.5f, 33.0f }, new[] { 118.5f, 33.4f },
            new[] { 119.8f, 33.8f },
        };

        private static readonly float[][][] MountainRanges =
        {
            new[] { new[] { 105.0f, 34.2f }, new[] { 112.0f, 33.8f } },
            new[] { new[] { 112.0f, 35.0f }, new[] { 114.0f, 39.5f } },
            new[] { new[] { 110.0f, 25.2f }, new[] { 116.0f, 25.6f } },
            new[] { new[] { 102.5f, 28.0f }, new[] { 104.5f, 32.5f } },
            new[] { new[] { 108.0f, 31.5f }, new[] { 110.5f, 33.5f } },
            new[] { new[] { 117.5f, 40.5f }, new[] { 121.0f, 41.0f } },
            new[] { new[] { 107.0f, 38.5f }, new[] { 110.0f, 37.0f } },
            new[] { new[] { 114.0f, 28.5f }, new[] { 117.0f, 28.0f } },
        };

        // ---- 위성사진풍 지형 + 세력 영토 ----
        // 실제 구글어스 이미지는 라이선스 때문에 쓸 수 없어, 고도 음영·
        // 바이옴 색·노이즈로 위성사진 같은 질감을 절차적으로 만듭니다.

        public struct TerritoryCity
        {
            public float Lon;
            public float Lat;
            public string FactionId;
            public Color Color;
            public bool IsPlayer;
            public bool Neutral;
        }

        private static bool[] _maskCache;
        private static int _maskW, _maskH;
        private static string _maskKey;

        public void Build(RectTransform mapRoot, Func<float, float, Vector2> project)
        {
            if (mapRoot == null || project == null) return;
            Texture2D tex = Resources.Load<Texture2D>("ChinaRelief");
            if (!tex) tex = RenderTexture(mapRoot, project);
            RectTransform rt = UiFactory.CreatePanel(mapRoot, "Terrain",
                Color.white);
            UiFactory.Stretch(rt);
            Image img = rt.GetComponent<Image>();
            img.sprite = Sprite.Create(tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
            img.raycastTarget = false;
        }

        // project(선형 변환)의 역변환 계수: 픽셀 → 경도/위도
        private static void InverseProject(Func<float, float, Vector2> project,
            Vector2 mapSize, int w, int h,
            out float lon0, out float dLon, out float lat0, out float dLat)
        {
            Vector2 p0 = project(0f, 0f);
            float perLon = project(1f, 0f).x - p0.x;
            float perLat = project(0f, 1f).y - p0.y;
            float mapW = mapSize.x > 0f ? mapSize.x : 1600f;
            float mapH = mapSize.y > 0f ? mapSize.y : 1050f;
            lon0 = ((0.5f / w * mapW - mapW * 0.5f) - p0.x) / perLon;
            dLon = (mapW / w) / perLon;
            lat0 = ((0.5f / h * mapH - mapH * 0.5f) - p0.y) / perLat;
            dLat = (mapH / h) / perLat;
        }

        private static Texture2D RenderTexture(RectTransform mapRoot,
            Func<float, float, Vector2> project)
        {
            const int W = 1536;
            const int H = 1008;
            float lon0, dLon, lat0, dLat;
            InverseProject(project, mapRoot.sizeDelta, W, H,
                out lon0, out dLon, out lat0, out dLat);

            bool[] land = RasterizeLand(W, H, lon0, dLon, lat0, dLat);
            float[] seaDist = DistanceField(land, W, H, true);
            bool[] sea = new bool[W * H];
            for (int i = 0; i < sea.Length; i++) sea[i] = !land[i];
            float[] landDist = DistanceField(sea, W, H, true);
            float[] riverDist = DistanceField(
                RasterizeLines(W, H, lon0, dLon, lat0, dLat,
                    new[] { YellowRiver, YangtzeRiver, HuaiRiver }),
                W, H, true);
            float[] mountDist = DistanceField(
                RasterizeLines(W, H, lon0, dLon, lat0, dLat,
                    MountainRanges),
                W, H, true);

            // 고도장: 산맥 근접 + 구릉 노이즈 + 서쪽 고원
            float[] elev = new float[W * H];
            for (int y = 0; y < H; y++)
            {
                float lat = lat0 + y * dLat;
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (!land[i]) continue;
                    float lon = lon0 + x * dLon;
                    float ridge = Mathf.Exp(-mountDist[i] / 26f);
                    float hills = Fbm(lon * 0.55f, lat * 0.55f, 4);
                    float plateau = Mathf.Clamp01((104f - lon) / 10f) * 0.35f;
                    float inland = Mathf.Clamp01(landDist[i] / 40f);
                    elev[i] = ridge * 1.05f + hills * 0.38f * inland +
                              plateau;
                }
            }

            Color[] pixels = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float lat = lat0 + y * dLat;
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    float lon = lon0 + x * dLon;
                    pixels[i] = land[i]
                        ? ShadeLand(lon, lat, x, y, elev, W, H,
                            landDist[i], riverDist[i])
                        : ShadeSea(lon, lat, x, y, seaDist[i]);
                    // 비네트
                    float vx = (x / (float)W - 0.5f) * 2f;
                    float vy = (y / (float)H - 0.5f) * 2f;
                    float vig = 1f - 0.16f *
                        Mathf.Clamp01(vx * vx + vy * vy - 0.55f);
                    // Wash the relief in warm paper tones while preserving the river network.
                    var ink=pixels[i];
                    float paper=.95f+.07f*Hash(x,y)+.03f*Hash(x/6,y/6);
                    Color baseTone=land[i]?new Color(.98f,.92f,.79f):new Color(.87f,.87f,.79f);
                    float wash=land[i] && riverDist[i]<2 ? .25f : .73f;
                    if(land[i]){
                        float contour=Mathf.Abs(Fbm(lon*3,lat*3,4)-.5f);
                        paper*=1-.24f*Mathf.Min(1,elev[i])*Mathf.Exp(-contour*11);
                        if(landDist[i]<2)paper*=.78f;
                    }
                    pixels[i]=Color.Lerp(ink,baseTone,wash)*paper*(.92f+.14f*ink.grayscale)*vig;
                    pixels[i].a = 1f;
                }
            }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Color ShadeSea(float lon, float lat, int x, int y,
            float seaDist)
        {
            float depth = Mathf.Clamp01(seaDist / 70f);
            Color c = Color.Lerp(new Color(0.23f, 0.47f, 0.53f),
                new Color(0.035f, 0.12f, 0.27f),
                Mathf.Pow(depth, 0.6f));
            float sparkle = Fbm(lon * 2.6f, lat * 2.6f, 3);
            c *= 0.94f + sparkle * 0.12f;
            // 해안 포말
            if (seaDist < 2.2f && Hash(x / 2, y / 2) > 0.35f)
                c = Color.Lerp(c, new Color(0.85f, 0.92f, 0.92f),
                    0.55f * (1f - seaDist / 2.2f));
            return c;
        }

        private static Color ShadeLand(float lon, float lat, int x, int y,
            float[] elev, int w, int h, float landDist, float riverDist)
        {
            int i = y * w + x;
            float e = elev[i];
            float moisture = Fbm(lon * 0.33f + 50f, lat * 0.33f, 3);
            // 위도 바이옴: 남쪽 짙은 녹 → 중부 녹황 → 북쪽 황토
            Color c = Color.Lerp(new Color(0.15f, 0.33f, 0.15f),
                new Color(0.34f, 0.47f, 0.23f),
                Mathf.Clamp01((lat - 20f) / 11f));
            c = Color.Lerp(c, new Color(0.60f, 0.53f, 0.33f),
                Mathf.Clamp01((lat - 33f) / 9f));
            // 습윤 얼룩 / 건조 얼룩
            c = Color.Lerp(c, new Color(0.20f, 0.40f, 0.20f),
                Mathf.Clamp01((moisture - 0.55f) * 1.6f) * 0.5f);
            c = Color.Lerp(c, new Color(0.66f, 0.56f, 0.34f),
                Mathf.Clamp01((0.42f - moisture) * 1.8f) * 0.45f);
            // 서북 사막, 황토고원, 동남 숲
            float desert = Mathf.Clamp01((103f - lon) / 12f) *
                           Mathf.Clamp01((lat - 35f) / 7f);
            c = Color.Lerp(c, new Color(0.76f, 0.63f, 0.40f),
                desert * 0.75f);
            float loess = Mathf.Clamp01(1f - Mathf.Abs(lon - 108.5f) / 4.5f) *
                          Mathf.Clamp01(1f - Mathf.Abs(lat - 37f) / 3.5f);
            c = Color.Lerp(c, new Color(0.70f, 0.58f, 0.36f), loess * 0.55f);
            float forest = Mathf.Clamp01((lon - 107f) / 11f) *
                           Mathf.Clamp01((31f - lat) / 9f);
            c = Color.Lerp(c, new Color(0.13f, 0.32f, 0.17f),
                forest * 0.6f);
            // 고도: 암석 → 고봉
            c = Color.Lerp(c, new Color(0.46f, 0.40f, 0.33f),
                Mathf.Clamp01((e - 0.55f) * 1.8f));
            c = Color.Lerp(c, new Color(0.74f, 0.70f, 0.62f),
                Mathf.Clamp01((e - 0.95f) * 2.2f));
            if (e > 1.12f && lat > 35f)
                c = Color.Lerp(c, new Color(0.92f, 0.93f, 0.94f),
                    Mathf.Clamp01((e - 1.12f) * 3f) * 0.8f);
            // 힐셰이드 (북서 광원)
            float gx = elev[y * w + Mathf.Min(x + 2, w - 1)] -
                       elev[y * w + Mathf.Max(x - 2, 0)];
            float gy = elev[Mathf.Min(y + 2, h - 1) * w + x] -
                       elev[Mathf.Max(y - 2, 0) * w + x];
            float shade = Mathf.Clamp(0.86f + (-gx + gy) * 1.15f,
                0.55f, 1.22f);
            c *= shade;
            // 미세 질감 (위성사진 입자)
            float grain = Hash(x, y) * 0.07f + Hash(x / 4, y / 4) * 0.09f;
            c *= 0.93f + grain;
            // 해안 모래
            if (landDist < 3f)
                c = Color.Lerp(new Color(0.78f, 0.70f, 0.50f), c,
                    Mathf.Clamp01(landDist / 3f));
            // 강: 둑 녹지 + 물줄기
            if (riverDist < 4.5f)
                c = Color.Lerp(c, new Color(0.22f, 0.42f, 0.26f),
                    0.45f * (1f - riverDist / 4.5f));
            if (riverDist < 1.7f)
                c = Color.Lerp(new Color(0.12f, 0.31f, 0.54f), c,
                    Mathf.Clamp01((riverDist - 0.9f) / 0.8f));
            return c;
        }

        /// <summary>세력 영토 오버레이 텍스처. 도시 보로노이 영역을
        /// 소유 세력 색으로 반투명하게 칠하고 국경선을 그립니다.
        /// 육지 위에만, 도시에서 너무 먼 곳은 페이드아웃합니다.</summary>
        public static Texture2D RenderTerritory(
            List<TerritoryCity> cities,
            Func<float, float, Vector2> project, Vector2 mapSize, out ushort[] district)
        {
            const int W = 768;
            const int H = 504;
            district=new ushort[W*H];
            float lon0, dLon, lat0, dLat;
            InverseProject(project, mapSize, W, H,
                out lon0, out dLon, out lat0, out dLat);
            bool[] land = LandMask(W, H, lon0, dLon, lat0, dLat);
            Color[] pixels = new Color[W * H];
            const float lonScale = 0.82f; // cos(35°) 근사
            for (int y = 0; y < H; y++)
            {
                float lat = lat0 + y * dLat;
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (!land[i] || cities == null || cities.Count == 0)
                    {
                        pixels[i] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float lon = lon0 + x * dLon;
                    float curveX=(Fbm(lon*2,lat*2,4)-.5f)*.52f;
                    float curveY=(Fbm(lat*2+33,lon*2,4)-.5f)*.52f;
                    int best = -1;
                    float bestD = float.MaxValue, secondD = float.MaxValue;
                    for (int k = 0; k < cities.Count; k++)
                    {
                        float dx = (lon - cities[k].Lon) * lonScale;
                        float dy = lat - cities[k].Lat;
                        float bend=Mathf.Clamp01((dx*dx+dy*dy)*2);
                        dx+=curveX*bend;dy+=curveY*bend;
                        float d = dx * dx + dy * dy;
                        if (d < bestD)
                        {
                            if (best >= 0 &&
                                cities[best].FactionId != cities[k].FactionId)
                                secondD = Mathf.Min(secondD, bestD);
                            bestD = d;
                            best = k;
                        }
                        else if (cities[k].FactionId !=
                                 cities[best].FactionId && d < secondD)
                        {
                            secondD = d;
                        }
                    }
                    TerritoryCity tc = cities[best];
                    float dist = Mathf.Sqrt(bestD);
                    float fade = Mathf.Clamp01((5.5f - dist) / 2.8f);
                    if (fade <= 0f)
                    {
                        pixels[i] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    district[i]=(ushort)(best+1);
                    Color fill = tc.Neutral
                        ? new Color(0.45f, 0.40f, 0.34f)
                        : tc.Color;
                    float alpha = (tc.Neutral ? 0.19f : 0.62f) * fade;
                    // 국경: 다른 세력과의 거리 차가 작으면 경계선
                    float gap = Mathf.Sqrt(secondD) - dist;
                    if (gap < 0.16f)
                    {
                        Color border = tc.IsPlayer
                            ? new Color(1f, 0.82f, 0.30f)
                            : Color.Lerp(fill, Color.black, 0.62f);
                        float t = 1f - gap / 0.16f;
                        fill = Color.Lerp(fill, border, t);
                        alpha = Mathf.Max(alpha,
                            (tc.IsPlayer ? 0.95f : 0.85f) * fade * t);
                    }
                    pixels[i] = new Color(fill.r, fill.g, fill.b, alpha);
                }
            }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static bool[] LandMask(int w, int h,
            float lon0, float dLon, float lat0, float dLat)
        {
            string key = w + "x" + h + ":" + lon0.ToString("F3") + "," +
                         lat0.ToString("F3");
            if (_maskCache != null && _maskKey == key &&
                _maskW == w && _maskH == h)
                return _maskCache;
            var coast=Resources.Load<TextAsset>("ChinaCoast");
            byte[] data=coast?coast.bytes:null;
            if (data!=null && data.Length==w*h){
                _maskCache=new bool[w*h];
                for(int y=0;y<h;y++) for(int x=0;x<w;x++)
                    _maskCache[y*w+x]=data[(h-1-y)*w+x]>=128;
            } else _maskCache = RasterizeLand(w, h, lon0, dLon, lat0, dLat);
            _maskW = w; _maskH = h; _maskKey = key;
            return _maskCache;
        }

        // 스캔라인 다각형 채우기
        private static bool[] RasterizeLand(int w, int h,
            float lon0, float dLon, float lat0, float dLat)
        {
            bool[] mask = new bool[w * h];
            List<float> nodes = new List<float>();
            foreach (float[][] poly in LandPolygons)
            {
                for (int y = 0; y < h; y++)
                {
                    float lat = lat0 + y * dLat;
                    nodes.Clear();
                    for (int i = 0, j = poly.Length - 1;
                         i < poly.Length; j = i++)
                    {
                        float yi = poly[i][1], yj = poly[j][1];
                        if ((yi > lat) == (yj > lat)) continue;
                        float xi = poly[i][0], xj = poly[j][0];
                        nodes.Add(xi + (lat - yi) / (yj - yi) * (xj - xi));
                    }
                    nodes.Sort();
                    for (int n = 0; n + 1 < nodes.Count; n += 2)
                    {
                        int x0 = Mathf.Max(0, Mathf.CeilToInt(
                            (nodes[n] - lon0) / dLon));
                        int x1 = Mathf.Min(w - 1, Mathf.FloorToInt(
                            (nodes[n + 1] - lon0) / dLon));
                        for (int x = x0; x <= x1; x++)
                            mask[y * w + x] = true;
                    }
                }
            }
            var coast=new bool[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float lon=lon0+x*dLon,lat=lat0+y*dLat;
                int u=Mathf.Clamp(x+Mathf.RoundToInt(.39f*(Fbm(lon*3,lat*3,4)-.5f)/dLon),0,w-1);
                int v=Mathf.Clamp(y+Mathf.RoundToInt(.39f*(Fbm(lat*3,lon*3,4)-.5f)/dLat),0,h-1);
                // Continue the mainland beyond the campaign bounds, retaining the coastal inlets.
                float westEdge=106.2f+.45f*Mathf.Max(0,18.8f-lat)+.16f*Mathf.Sin(lat*3);
                coast[y*w+x]=mask[v*w+u] || lon<westEdge || lat>42.1f ||
                    (lon<116 && lat>39);
            }
            return coast;
        }

        private static bool[] RasterizeLines(int w, int h,
            float lon0, float dLon, float lat0, float dLat,
            float[][][] lines)
        {
            bool[] mask = new bool[w * h];
            foreach (float[][] line in lines)
            {
                for (int s = 0; s + 1 < line.Length; s++)
                {
                    float ax = (line[s][0] - lon0) / dLon;
                    float ay = (line[s][1] - lat0) / dLat;
                    float bx = (line[s + 1][0] - lon0) / dLon;
                    float by = (line[s + 1][1] - lat0) / dLat;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(
                        Mathf.Sqrt((bx - ax) * (bx - ax) +
                                   (by - ay) * (by - ay)) * 2f));
                    for (int t = 0; t <= steps; t++)
                    {
                        int x = Mathf.RoundToInt(
                            ax + (bx - ax) * t / steps);
                        int y = Mathf.RoundToInt(
                            ay + (by - ay) * t / steps);
                        if (x >= 0 && x < w && y >= 0 && y < h)
                            mask[y * w + x] = true;
                    }
                }
            }
            return mask;
        }

        // 챔퍼 거리 변환 (픽셀 단위 근사 거리)
        private static float[] DistanceField(bool[] source, int w, int h,
            bool sourceIsZero)
        {
            const float INF = 1e6f;
            float[] d = new float[w * h];
            for (int i = 0; i < d.Length; i++)
                d[i] = (source[i] == sourceIsZero) ? 0f : INF;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (x > 0) d[i] = Mathf.Min(d[i], d[i - 1] + 1f);
                    if (y > 0) d[i] = Mathf.Min(d[i], d[i - w] + 1f);
                    if (x > 0 && y > 0)
                        d[i] = Mathf.Min(d[i], d[i - w - 1] + 1.414f);
                    if (x + 1 < w && y > 0)
                        d[i] = Mathf.Min(d[i], d[i - w + 1] + 1.414f);
                }
            for (int y = h - 1; y >= 0; y--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = y * w + x;
                    if (x + 1 < w) d[i] = Mathf.Min(d[i], d[i + 1] + 1f);
                    if (y + 1 < h) d[i] = Mathf.Min(d[i], d[i + w] + 1f);
                    if (x + 1 < w && y + 1 < h)
                        d[i] = Mathf.Min(d[i], d[i + w + 1] + 1.414f);
                    if (x > 0 && y + 1 < h)
                        d[i] = Mathf.Min(d[i], d[i + w - 1] + 1.414f);
                }
            return d;
        }

        // 값 노이즈 fbm (결정적)
        private static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += ValueNoise(x * freq, y * freq) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return sum / norm;
        }

        private static float ValueNoise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy), b = Hash(ix + 1, iy);
            float c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx),
                Mathf.Lerp(c, d, sx), sy);
        }

        private static float Hash(int x, int y)
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        private static bool IsLand(float lon, float lat)
        {
            foreach (float[][] poly in LandPolygons)
            {
                bool inside = false;
                for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                {
                    float xi = poly[i][0], yi = poly[i][1];
                    float xj = poly[j][0], yj = poly[j][1];
                    if ((yi > lat) != (yj > lat) &&
                        lon < (xj - xi) * (lat - yi) / (yj - yi) + xi)
                        inside = !inside;
                }
                if (inside) return true;
            }
            return false;
        }
    }

    public static class MapBackgrounds
    {
        /// <summary>상용 맵 이미지가 있으면 그걸, 없으면 절차적 배경을 그립니다.</summary>
        public static void Build(RectTransform mapRoot,
            Func<float, float, Vector2> project)
        {
            if (mapRoot == null || project == null) return;
            CommercialMapBackgroundProvider commercial =
                new CommercialMapBackgroundProvider();
            if (commercial.HasImage)
            {
                commercial.Build(mapRoot, project);
                return;
            }
            new ProceduralMapBackgroundProvider().Build(mapRoot, project);
        }
    }
}
