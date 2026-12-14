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
    /// 외부 이미지 없이 코드로 그리는 지형 배경:
    /// 바다 바탕 + 육지 다각형 + 황하/장강/회수 + 주요 산맥 띠.
    /// 좌표는 대략적인 지리 윤곽이며 정확한 지도가 아닙니다.
    /// </summary>
    public class ProceduralMapBackgroundProvider : IMapBackgroundProvider
    {
        private static readonly Color Sea = new Color(0.16f, 0.28f, 0.42f);
        private static readonly Color Land = new Color(0.55f, 0.58f, 0.42f);
        private static readonly Color LandNorth = new Color(0.62f, 0.60f, 0.45f);
        private static readonly Color River = new Color(0.30f, 0.50f, 0.80f, 0.9f);
        private static readonly Color Mountain = new Color(0.45f, 0.36f, 0.26f, 0.55f);

        // 육지 윤곽 (경도, 위도) 대략값. 동쪽 해안 → 남쪽 → 서쪽 → 북쪽 순.
        private static readonly float[][] LandOutline =
        {
            new[] { 122.0f, 41.5f }, new[] { 121.8f, 40.8f }, new[] { 119.5f, 39.8f },
            new[] { 117.8f, 39.0f }, new[] { 119.0f, 37.5f }, new[] { 122.5f, 37.4f },
            new[] { 120.9f, 35.4f }, new[] { 119.3f, 34.6f }, new[] { 120.9f, 32.0f },
            new[] { 121.9f, 30.8f }, new[] { 121.5f, 28.9f }, new[] { 119.7f, 26.1f },
            new[] { 118.1f, 24.6f }, new[] { 116.7f, 23.4f }, new[] { 113.8f, 22.0f },
            new[] { 110.2f, 20.9f }, new[] { 108.0f, 21.6f }, new[] { 106.8f, 20.5f },
            new[] { 105.8f, 18.5f }, new[] { 104.5f, 16.5f }, new[] { 102.0f, 16.0f },
            new[] { 100.0f, 18.0f }, new[] { 98.0f, 21.0f }, new[] { 97.5f, 25.0f },
            new[] { 98.5f, 28.5f }, new[] { 96.0f, 31.0f }, new[] { 94.0f, 33.0f },
            new[] { 94.5f, 36.5f }, new[] { 97.0f, 38.5f }, new[] { 100.5f, 39.5f },
            new[] { 104.0f, 40.5f }, new[] { 108.0f, 41.5f }, new[] { 112.0f, 42.0f },
            new[] { 116.0f, 42.3f }, new[] { 120.0f, 42.3f },
        };

        private static readonly float[][] YellowRiver =
        {
            new[] { 96.0f, 35.8f }, new[] { 100.5f, 36.2f }, new[] { 103.8f, 36.1f },
            new[] { 106.8f, 37.5f }, new[] { 110.5f, 39.8f }, new[] { 110.6f, 35.0f },
            new[] { 113.6f, 34.9f }, new[] { 116.5f, 35.4f }, new[] { 118.8f, 37.7f },
        };

        private static readonly float[][] YangtzeRiver =
        {
            new[] { 97.0f, 31.5f }, new[] { 100.0f, 29.0f }, new[] { 103.0f, 28.8f },
            new[] { 106.5f, 29.6f }, new[] { 108.9f, 29.7f }, new[] { 111.3f, 30.7f },
            new[] { 112.2f, 30.3f }, new[] { 114.3f, 30.6f }, new[] { 116.0f, 29.7f },
            new[] { 118.8f, 32.1f }, new[] { 120.2f, 32.2f }, new[] { 121.9f, 31.4f },
        };

        private static readonly float[][] HuaiRiver =
        {
            new[] { 112.5f, 32.9f }, new[] { 114.5f, 32.8f }, new[] { 116.5f, 33.0f },
            new[] { 118.5f, 33.4f }, new[] { 119.8f, 33.8f },
        };

        // 산맥 띠: (시작 경도/위도, 끝 경도/위도)
        private static readonly float[][][] MountainRanges =
        {
            new[] { new[] { 105.0f, 34.2f }, new[] { 112.0f, 33.8f } },  // 진령
            new[] { new[] { 112.0f, 35.0f }, new[] { 114.0f, 39.5f } },  // 태행산
            new[] { new[] { 110.0f, 25.2f }, new[] { 116.0f, 25.6f } },  // 남령
            new[] { new[] { 102.5f, 28.0f }, new[] { 104.5f, 32.5f } },  // 촉 서부 산지
            new[] { new[] { 108.0f, 31.5f }, new[] { 110.5f, 33.5f } },  // 대파산
            new[] { new[] { 117.5f, 40.5f }, new[] { 121.0f, 41.0f } },  // 연산
        };

        public void Build(RectTransform mapRoot, Func<float, float, Vector2> project)
        {
            if (mapRoot == null || project == null) return;
            // 바다 바탕
            RectTransform sea = UiFactory.CreatePanel(mapRoot, "Sea", Sea);
            UiFactory.Stretch(sea);
            sea.GetComponent<Image>().raycastTarget = false;

            // 육지
            PolygonDrawer land = CreateDrawer<PolygonDrawer>(mapRoot, "Land");
            foreach (float[] p in LandOutline)
            {
                land.Points.Add(project(p[0], p[1]));
                land.PointColors.Add(p[1] > 33f ? LandNorth : Land);
            }
            land.SetVerticesDirty();

            // 산맥 (굵은 반투명 선)
            LineDrawer mountains = CreateDrawer<LineDrawer>(mapRoot, "Mountains");
            mountains.LineWidth = 26f;
            foreach (float[][] range in MountainRanges)
            {
                mountains.Segments.Add(project(range[0][0], range[0][1]));
                mountains.Segments.Add(project(range[1][0], range[1][1]));
                mountains.SegmentColors.Add(Mountain);
            }
            mountains.SetVerticesDirty();

            DrawRiver(mapRoot, "YellowRiver", YellowRiver, project, 7f);
            DrawRiver(mapRoot, "YangtzeRiver", YangtzeRiver, project, 8f);
            DrawRiver(mapRoot, "HuaiRiver", HuaiRiver, project, 5f);
        }

        private static void DrawRiver(RectTransform parent, string name,
            float[][] points, Func<float, float, Vector2> project, float width)
        {
            LineDrawer river = CreateDrawer<LineDrawer>(parent, name);
            river.LineWidth = width;
            for (int i = 0; i + 1 < points.Length; i++)
            {
                river.Segments.Add(project(points[i][0], points[i][1]));
                river.Segments.Add(project(points[i + 1][0], points[i + 1][1]));
                river.SegmentColors.Add(River);
            }
            river.SetVerticesDirty();
        }

        private static T CreateDrawer<T>(RectTransform parent, string name)
            where T : Graphic
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiFactory.Stretch(rt);
            T drawer = go.AddComponent<T>();
            drawer.raycastTarget = false;
            return drawer;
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
