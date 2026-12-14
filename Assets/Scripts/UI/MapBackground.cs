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
        private static readonly Color SeaDeep = new Color(0.07f, 0.17f, 0.32f);
        private static readonly Color SeaShallow = new Color(0.16f, 0.34f, 0.50f);
        private static readonly Color LandSouth = new Color(0.38f, 0.52f, 0.30f);
        private static readonly Color LandNorth = new Color(0.68f, 0.60f, 0.40f);
        private static readonly Color Coast = new Color(0.78f, 0.70f, 0.48f);
        private static readonly Color River = new Color(0.25f, 0.48f, 0.82f);
        private static readonly Color Mountain = new Color(0.48f, 0.38f, 0.27f);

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

        public void Build(RectTransform mapRoot, Func<float, float, Vector2> project)
        {
            if (mapRoot == null || project == null) return;
            Texture2D tex = RenderTexture(mapRoot, project);
            RectTransform rt = UiFactory.CreatePanel(mapRoot, "Terrain",
                Color.white);
            UiFactory.Stretch(rt);
            Image img = rt.GetComponent<Image>();
            img.sprite = Sprite.Create(tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
            img.raycastTarget = false;
        }

        private static Texture2D RenderTexture(RectTransform mapRoot,
            Func<float, float, Vector2> project)
        {
            const int W = 1024;
            const int H = 672;
            // project는 선형 변환이므로 역변환 계수를 구합니다.
            Vector2 p0 = project(0f, 0f);
            float perLon = project(1f, 0f).x - p0.x;
            float perLat = project(0f, 1f).y - p0.y;
            float mapW = mapRoot.sizeDelta.x > 0f ? mapRoot.sizeDelta.x : 1600f;
            float mapH = mapRoot.sizeDelta.y > 0f ? mapRoot.sizeDelta.y : 1050f;

            Color[] pixels = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float localY = (y + 0.5f) / H * mapH - mapH * 0.5f;
                float lat = (localY - p0.y) / perLat;
                for (int x = 0; x < W; x++)
                {
                    float localX = (x + 0.5f) / W * mapW - mapW * 0.5f;
                    float lon = (localX - p0.x) / perLon;
                    pixels[y * W + x] = Shade(lon, lat, x, y);
                }
            }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Color Shade(float lon, float lat, int px, int py)
        {
            float noise = Hash(px / 6, py / 6) * 0.06f +
                          Hash(px / 23, py / 23) * 0.08f;
            if (!IsLand(lon, lat))
            {
                float t = Mathf.Clamp01((lat - 15f) / 30f);
                Color sea = Color.Lerp(SeaDeep, SeaShallow, t);
                // 파도 결: 사인 줄무늬 + 노이즈
                float wave = 0.96f + 0.05f *
                    Mathf.Sin((lon * 3.1f + lat * 5.7f) +
                              Hash(px / 31, py / 31) * 4f);
                return sea * (0.92f + noise) * wave;
            }
            // 해안선: 조금 옆이 바다면 어둡게
            if (!IsLand(lon + 0.14f, lat) || !IsLand(lon - 0.14f, lat) ||
                !IsLand(lon, lat + 0.14f) || !IsLand(lon, lat - 0.14f))
                return Coast;
            Color land = Color.Lerp(LandSouth, LandNorth,
                Mathf.Clamp01((lat - 24f) / 16f));
            // 서북 사막/황토, 동남 숲의 지역 색
            float desert = Mathf.Clamp01((104f - lon) / 14f) *
                           Mathf.Clamp01((lat - 34f) / 8f);
            land = Color.Lerp(land, new Color(0.78f, 0.66f, 0.42f),
                desert * 0.65f);
            float forest = Mathf.Clamp01((lon - 108f) / 12f) *
                           Mathf.Clamp01((32f - lat) / 9f);
            land = Color.Lerp(land, new Color(0.24f, 0.44f, 0.26f),
                forest * 0.55f);
            // 숲/풀 얼룩
            float speckle = Hash(px / 3, py / 3);
            if (speckle > 0.86f) land *= 0.88f;
            else if (speckle < 0.10f) land *= 1.07f;
            land *= 0.90f + noise;
            float mountain = MountainAmount(lon, lat);
            if (mountain > 0f)
                land = Color.Lerp(land, Mountain, mountain);
            float riverD = RiverDistance(lon, lat);
            if (riverD < 0.16f) return River;
            if (riverD < 0.30f)
                land = Color.Lerp(land, River, 0.35f);
            return land;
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

        private static float RiverDistance(float lon, float lat)
        {
            float d = PolylineDistance(lon, lat, YellowRiver);
            d = Mathf.Min(d, PolylineDistance(lon, lat, YangtzeRiver));
            d = Mathf.Min(d, PolylineDistance(lon, lat, HuaiRiver));
            return d;
        }

        private static float PolylineDistance(float lon, float lat,
            float[][] line)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Length; i++)
                best = Mathf.Min(best, SegmentDistance(lon, lat,
                    line[i][0], line[i][1], line[i + 1][0], line[i + 1][1]));
            return best;
        }

        private static float MountainAmount(float lon, float lat)
        {
            float best = float.MaxValue;
            foreach (float[][] range in MountainRanges)
                best = Mathf.Min(best, SegmentDistance(lon, lat,
                    range[0][0], range[0][1], range[1][0], range[1][1]));
            // 산맥 중심에서 0.9도 이내면 갈색으로 물들입니다.
            return Mathf.Clamp01(1f - best / 0.9f) * 0.65f;
        }

        private static float SegmentDistance(float px, float py,
            float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float lenSq = dx * dx + dy * dy;
            float t = lenSq <= 0f ? 0f
                : Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / lenSq);
            float cx = ax + dx * t, cy = ay + dy * t;
            float ex = px - cx, ey = py - cy;
            return Mathf.Sqrt(ex * ex + ey * ey);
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
