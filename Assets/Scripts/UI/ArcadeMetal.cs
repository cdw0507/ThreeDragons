using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 화면 좌표계에서 원통과 회전체의 표면을 만들고 정점마다 두 광원을 계산한다.
    /// UI 기본 재질과 마스크를 유지하며, 겹치는 면은 뒤에서 앞으로 그린다.
    /// </summary>
    public sealed class ArcadeMetal : MaskableGraphic
    {
        private static readonly Color Gold = new Color(0.93f, 0.59f, 0.19f);
        private static readonly Color Jade = new Color(0.045f, 0.36f, 0.31f);
        private static readonly Color Lacquer = new Color(0.65f, 0.085f, 0.055f);
        private static readonly Vector3 Fill = new Vector3(0.8f, -0.6f, 0.5f).normalized;
        private Vector3 _key;
        private Vector3 _half;
        private bool _wheel;
        private bool _trim;
        private RectTransform _strip;
        private float _angle;
        private float _start;
        private float _end;
        private float _elapsed;
        private float _duration;

        public static ArcadeMetal Create(RectTransform parent, bool trim = false,
            RectTransform strip = null)
        {
            var go = new GameObject("ArcadeMetal", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var surface = go.AddComponent<ArcadeMetal>();
            surface.raycastTarget = false;
            surface._wheel = surface._trim = trim;
            surface._strip = strip;
            if (strip != null) rt.SetAsFirstSibling();
            return surface;
        }

        public void SetWheel(bool wheel)
        {
            _wheel = wheel;
            _duration = _angle = 0;
            SetVerticesDirty();
        }

        public void Spin(int column, int pocket)
        {
            _start = Mathf.Repeat(_angle, 360f);
            // 포켓 중심이 위쪽 구슬과 일치한다.
            float target = _wheel ? 90f - pocket * 30f : 0f;
            _end = _start + 720f + Mathf.Repeat(target - _start, 360f);
            _elapsed = 0;
            _duration = _wheel ? 0.90f : 0.69f + column * 0.13f;
        }

        public void SetAngle(float angle)
        {
            if (_angle == angle) return;
            _angle = angle;
            SetVerticesDirty();
        }

        private void LateUpdate()
        {
            if (_strip != null) SetAngle(_strip.anchoredPosition.y * 0.6f);
            if (_duration <= 0) return;
            _elapsed += Time.unscaledDeltaTime;
            float left = Mathf.Clamp01(1f - _elapsed / _duration);
            SetAngle(Mathf.Lerp(_end, _start, left * left));
            if (left == 0) _duration = 0;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 0 || r.height <= 0) return;
            float phase = _angle * Mathf.Deg2Rad;
            _key = new Vector3(-0.48f + 0.45f * Mathf.Sin(phase), 0.72f, 1f).normalized;
            _half = (_key + Vector3.forward).normalized;
            if (_wheel) Wheel(vh, Mathf.Min(r.width, r.height) * 0.5f, phase);
            else Drum(vh, r.width * 0.5f, r.height * 0.5f, phase);
        }

        private Color Shade(Color baseColor, Vector3 normal)
        {
            float diffuse = Mathf.Max(0, Vector3.Dot(normal, _key));
            float rim = Mathf.Max(0, Vector3.Dot(normal, Fill));
            float spec = Mathf.Max(0, Vector3.Dot(normal, _half));
            spec *= spec;
            spec *= spec;
            spec *= spec;
            spec *= spec;
            spec *= spec;
            Color c = baseColor * (0.28f + 0.75f * diffuse)
                + new Color(0.15f, 0.30f, 0.42f) * (rim * rim)
                + new Color(1f, 0.86f, 0.52f) * spec;
            c.a = 1;
            return c;
        }

        private static void Join(VertexHelper vh)
        {
            int i = vh.currentVertCount - 4;
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i + 2, i + 1, i + 3);
        }

        private void Drum(VertexHelper vh, float w, float h, float phase)
        {
            for (int band = -2; band <= 2; band++)
            {
                int edge = Mathf.Abs(band);
                float x = edge == 0 ? 0 : Mathf.Sign(band) * (edge == 1 ? 0.86f : 0.96f);
                float dx = edge == 0 ? 0.80f : edge == 1 ? 0.06f : 0.04f;
                Color paint = edge == 0
                    ? (_strip == null ? new Color(0.055f, 0.20f, 0.22f) : new Color(1f, 0.95f, 0.79f))
                    : edge == 1 ? Gold : Gold * 0.48f;
                for (int i = 0; i <= 40; i++)
                {
                    float a = (i - 20) * 0.065f;
                    float y = Mathf.Sin(a) / Mathf.Sin(1.3f);
                    float z = Mathf.Cos(a);
                    float groove = edge == 1 ? 0.82f + 0.18f * Mathf.Cos(16 * (a - phase)) : 1;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var n = new Vector3(side * (edge == 0 ? 0.12f : 0.48f), Mathf.Sin(a), z);
                        var p = new Vector3((x + side * dx) * w, y * h, -z * 4);
                        vh.AddVert(p, Shade(paint * groove, n.normalized), Vector2.zero);
                    }
                    if (i > 0) Join(vh);
                }
            }
        }

        private void Wheel(VertexHelper vh, float radius, float phase)
        {
            if (!_trim)
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = phase + i * Mathf.PI / 6;
                    Band(vh, radius, 0, 0.87f, 2, 0, i == 0 ? Jade : i % 2 == 0
                        ? new Color(0.08f, 0.09f, 0.15f) : Lacquer, a - Mathf.PI / 12, Mathf.PI / 6, 6);
                    Band(vh, radius, 0.43f, 0.87f, 3, 2, Gold, a - Mathf.PI / 12, 0.032f, 1);
                }
                Band(vh, radius, 0, 0.42f, 5, 1, Jade);
                Lip(vh, radius, 0.42f, 0.055f);
            }
            Lip(vh, radius, 0.93f, 0.07f);
            Lip(vh, radius, _trim ? 0.54f : 0.82f, 0.025f);
            if (!_trim)
            {
                float left = _duration > 0 ? Mathf.Clamp01(1 - _elapsed / _duration) : 0;
                float orbit = 2 * Mathf.PI * left * left;
                Vector2 ball = new Vector2(-Mathf.Sin(orbit), Mathf.Cos(orbit))
                    * (radius * (0.70f + 0.11f * left));
                Band(vh, radius, 0, 0.105f, 6, 2, Color.white, 0, 2 * Mathf.PI, 20, ball);
            }
        }

        private void Lip(VertexHelper vh, float radius, float center, float width)
        {
            Band(vh, radius, center - width, center, 0, 3, Gold);
            Band(vh, radius, center, center + width, 3, 0, Gold);
        }

        private void Band(VertexHelper vh, float radius, float inner, float outer,
            float h0, float h1, Color paint, float start = 0, float arc = 2 * Mathf.PI,
            int steps = 96, Vector2 offset = default)
        {
            float slope = (h0 - h1) / ((outer - inner) * radius);
            for (int i = 0; i <= steps; i++)
            {
                float a = start + arc * i / steps;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var normal = new Vector3(dir.x * slope, dir.y * slope, 1).normalized;
                Color lit = Shade(paint, normal);
                Vector3 p = offset + dir * (inner * radius);
                Vector3 q = offset + dir * (outer * radius);
                p.z = -h0;
                q.z = -h1;
                vh.AddVert(p, lit, Vector2.zero);
                vh.AddVert(q, lit, Vector2.zero);
                if (i > 0) Join(vh);
            }
        }
    }
}
