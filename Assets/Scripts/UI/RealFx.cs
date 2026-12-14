using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 실물감 연출 공용 헬퍼. 슬롯/룰렛 수준의 무게감을 나머지
    /// 미니게임에도 주기 위한 물리풍 트윈 모음: 관성·바운스·스쿼시,
    /// 포물선 비행+그림자, 카드 플립, 주사위 텀블, 화면 흔들림,
    /// 슬래시 아크, 구체/그림자 음영 스프라이트.
    /// 전부 unscaled 시간으로 돌고 대상이 사라지면 스스로 정리됩니다.
    /// 로직/패스/뒤로 동작에는 영향을 주지 않습니다.
    /// </summary>
    public static class RealFx
    {
        // ---------- 음영 스프라이트 (입체감) ----------
        private static Sprite _sphere, _shadow, _slash, _gloss;
        private static readonly Sprite[] _diceFaces = new Sprite[6];

        private static Sprite MakeSprite(int size,
            Func<float, float, Color> pixel)
        {
            Texture2D tex = new Texture2D(size, size);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                tex.SetPixel(x, y, pixel(nx, ny));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f));
        }

        /// <summary>광원 음영이 있는 구체 (공/구슬/열매). 색은 Image.color로.</summary>
        public static Sprite SphereSprite()
        {
            if (_sphere == null)
                _sphere = MakeSprite(96, (x, y) =>
                {
                    float d2 = x * x + y * y;
                    if (d2 > 1f) return Color.clear;
                    float z = Mathf.Sqrt(1f - d2);
                    // 좌상단 광원
                    float diff = Mathf.Clamp01(
                        (-x * 0.55f + y * 0.65f + z * 0.75f));
                    float spec = Mathf.Pow(Mathf.Clamp01(
                        (-x * 0.45f + y * 0.55f + z * 0.9f)), 24f);
                    float v = 0.32f + 0.68f * diff;
                    float edge = Mathf.Clamp01((1f - Mathf.Sqrt(d2)) * 14f);
                    return new Color(
                        Mathf.Clamp01(v + spec),
                        Mathf.Clamp01(v + spec),
                        Mathf.Clamp01(v + spec), edge);
                });
            return _sphere;
        }

        /// <summary>바닥 그림자 타원.</summary>
        public static Sprite ShadowSprite()
        {
            if (_shadow == null)
                _shadow = MakeSprite(96, (x, y) =>
                {
                    float d = Mathf.Sqrt(x * x + y * y * 5.2f);
                    float a = Mathf.Clamp01(1f - d);
                    return new Color(0f, 0f, 0f, a * a * 0.55f);
                });
            return _shadow;
        }

        /// <summary>유리/금속 광택 띠 (컵·동전·카드 위에 겹침).</summary>
        public static Sprite GlossSprite()
        {
            if (_gloss == null)
                _gloss = MakeSprite(96, (x, y) =>
                {
                    float band = Mathf.Exp(-Mathf.Pow(
                        (x * 0.8f + y * 0.6f + 0.25f) * 3.2f, 2f));
                    float d = Mathf.Sqrt(x * x + y * y);
                    float edge = Mathf.Clamp01((1f - d) * 10f);
                    return new Color(1f, 1f, 1f, band * 0.5f * edge);
                });
            return _gloss;
        }

        /// <summary>베기 궤적 아크.</summary>
        public static Sprite SlashSprite()
        {
            if (_slash == null)
                _slash = MakeSprite(128, (x, y) =>
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    float ang = Mathf.Atan2(y, x); // -pi..pi
                    float arc = Mathf.Clamp01(
                        1f - Mathf.Abs(ang - 0.5f) / 1.15f);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.72f) * 5.5f, 2f));
                    float a = arc * arc * ring;
                    return new Color(1f, 1f, 1f, a);
                });
            return _slash;
        }

        /// <summary>주사위 눈 1~6 (둥근 모서리+음영+눈).</summary>
        public static Sprite DiceFaceSprite(int face)
        {
            face = Mathf.Clamp(face, 1, 6);
            if (_diceFaces[face - 1] != null) return _diceFaces[face - 1];
            Vector2[] pips;
            switch (face)
            {
                case 1: pips = new[] { Vector2.zero }; break;
                case 2: pips = new[] {
                    new Vector2(-0.45f, 0.45f), new Vector2(0.45f, -0.45f) }; break;
                case 3: pips = new[] {
                    new Vector2(-0.48f, 0.48f), Vector2.zero,
                    new Vector2(0.48f, -0.48f) }; break;
                case 4: pips = new[] {
                    new Vector2(-0.45f, 0.45f), new Vector2(0.45f, 0.45f),
                    new Vector2(-0.45f, -0.45f), new Vector2(0.45f, -0.45f) }; break;
                case 5: pips = new[] {
                    new Vector2(-0.48f, 0.48f), new Vector2(0.48f, 0.48f),
                    Vector2.zero,
                    new Vector2(-0.48f, -0.48f), new Vector2(0.48f, -0.48f) }; break;
                default: pips = new[] {
                    new Vector2(-0.45f, 0.52f), new Vector2(0.45f, 0.52f),
                    new Vector2(-0.45f, 0f), new Vector2(0.45f, 0f),
                    new Vector2(-0.45f, -0.52f), new Vector2(0.45f, -0.52f) }; break;
            }
            _diceFaces[face - 1] = MakeSprite(96, (x, y) =>
            {
                float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                float corner = Mathf.Max(ax, ay) +
                    Mathf.Max(0f, Mathf.Min(ax, ay) - 0.72f) * 0.9f;
                if (corner > 0.98f) return Color.clear;
                float shade = 0.86f + 0.14f * (y * 0.6f - x * 0.3f);
                Color c = new Color(shade, shade * 0.98f, shade * 0.92f, 1f);
                foreach (Vector2 p in pips)
                {
                    float d = Vector2.Distance(new Vector2(x, y), p);
                    if (d < 0.17f)
                    {
                        float inner = Mathf.Clamp01((0.17f - d) * 18f);
                        Color pip = face == 1
                            ? new Color(0.78f, 0.12f, 0.10f)
                            : new Color(0.10f, 0.10f, 0.14f);
                        pip *= 0.75f + 0.25f * inner;
                        c = Color.Lerp(c, pip, inner);
                    }
                }
                return c;
            });
            return _diceFaces[face - 1];
        }

        // ---------- 트윈 러너 ----------
        private sealed class TweenItem
        {
            public float T, Dur, Delay;
            public Func<float, bool> Step; // k 0..1, false면 중단
            public Action Done;
        }

        private sealed class Runner : MonoBehaviour
        {
            public readonly List<TweenItem> Items = new List<TweenItem>();
            private void Update()
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = Items.Count - 1; i >= 0; i--)
                {
                    TweenItem t = Items[i];
                    if (t.Delay > 0f) { t.Delay -= dt; continue; }
                    t.T += dt;
                    float k = t.Dur <= 0f ? 1f : Mathf.Clamp01(t.T / t.Dur);
                    bool alive = true;
                    try { alive = t.Step(k); }
                    catch { alive = false; }
                    if (!alive || k >= 1f)
                    {
                        Items.RemoveAt(i);
                        if (alive && t.Done != null)
                        {
                            try { t.Done(); } catch { }
                        }
                    }
                }
                if (Items.Count == 0) Destroy(gameObject);
            }
        }

        private static Runner Host(Transform near)
        {
            GameObject go = new GameObject("RealFxRunner");
            if (near != null) go.transform.SetParent(near, false);
            return go.AddComponent<Runner>();
        }

        private static void Add(Transform near, float dur, float delay,
            Func<float, bool> step, Action done = null)
        {
            Host(near).Items.Add(new TweenItem
            { Dur = dur, Delay = delay, Step = step, Done = done });
        }

        // ---------- 이징 ----------
        public static float EaseOutCubic(float k) =>
            1f - Mathf.Pow(1f - k, 3f);
        public static float EaseInOut(float k) =>
            k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f;
        public static float EaseOutBack(float k, float s = 1.9f)
        {
            float u = k - 1f;
            return 1f + (s + 1f) * u * u * u + s * u * u;
        }
        public static float EaseOutBounce(float k)
        {
            const float n = 7.5625f, d = 2.75f;
            if (k < 1f / d) return n * k * k;
            if (k < 2f / d) { k -= 1.5f / d; return n * k * k + 0.75f; }
            if (k < 2.5f / d) { k -= 2.25f / d; return n * k * k + 0.9375f; }
            k -= 2.625f / d; return n * k * k + 0.984375f;
        }

        // ---------- 연출 ----------
        /// <summary>화면/패널 흔들림 (피격·착지·폭발).</summary>
        public static void Shake(RectTransform rt, float amplitude = 10f,
            float dur = 0.35f)
        {
            if (rt == null) return;
            Vector2 basePos = rt.anchoredPosition;
            Add(rt, dur, 0f, k =>
            {
                if (rt == null) return false;
                float damp = (1f - k) * (1f - k);
                float t = k * dur;
                rt.anchoredPosition = basePos + new Vector2(
                    Mathf.Sin(t * 91f) * amplitude * damp,
                    Mathf.Cos(t * 113f) * amplitude * 0.7f * damp);
                if (k >= 1f) rt.anchoredPosition = basePos;
                return true;
            });
        }

        /// <summary>살짝 커졌다 돌아오는 줌 펄스 (범퍼·버튼·착지).</summary>
        public static void ZoomPulse(RectTransform rt, float peak = 1.18f,
            float dur = 0.28f)
        {
            if (rt == null) return;
            Vector3 baseScale = rt.localScale;
            Add(rt, dur, 0f, k =>
            {
                if (rt == null) return false;
                float s = 1f + (peak - 1f) * Mathf.Sin(k * Mathf.PI);
                rt.localScale = baseScale * s;
                if (k >= 1f) rt.localScale = baseScale;
                return true;
            });
        }

        /// <summary>착지 스쿼시: 납작해졌다 탄성 복귀 (공·컵·주사위).</summary>
        public static void Squash(RectTransform rt, float amount = 0.28f,
            float dur = 0.34f)
        {
            if (rt == null) return;
            Vector3 b = rt.localScale;
            Add(rt, dur, 0f, k =>
            {
                if (rt == null) return false;
                float w = Mathf.Sin(k * Mathf.PI * 2.2f) * (1f - k);
                rt.localScale = new Vector3(
                    b.x * (1f + amount * w), b.y * (1f - amount * w), b.z);
                if (k >= 1f) rt.localScale = b;
                return true;
            });
        }

        /// <summary>팝인 등장 (카드·말풍선·아이템).</summary>
        public static void PopIn(RectTransform rt, float delay = 0f,
            float dur = 0.38f)
        {
            if (rt == null) return;
            Vector3 b = rt.localScale;
            rt.localScale = b * 0.01f;
            Add(rt, dur, delay, k =>
            {
                if (rt == null) return false;
                rt.localScale = b * Mathf.Max(0.01f, EaseOutBack(k, 2.2f));
                if (k >= 1f) rt.localScale = b;
                return true;
            });
        }

        /// <summary>옆/아래에서 미끄러져 들어오기 (NPC·패널).</summary>
        public static void SlideFrom(RectTransform rt, Vector2 offset,
            float dur = 0.45f, float delay = 0f)
        {
            if (rt == null) return;
            Vector2 target = rt.anchoredPosition;
            rt.anchoredPosition = target + offset;
            Add(rt, dur, delay, k =>
            {
                if (rt == null) return false;
                rt.anchoredPosition = Vector2.Lerp(
                    target + offset, target, EaseOutCubic(k));
                return true;
            });
        }

        /// <summary>카드 뒤집기. 중간(k=0.5)에 onMid에서 앞면 교체.</summary>
        public static void Flip(RectTransform rt, float dur = 0.5f,
            Action onMid = null, float delay = 0f)
        {
            if (rt == null) return;
            Vector3 b = rt.localScale;
            bool fired = false;
            Add(rt, dur, delay, k =>
            {
                if (rt == null) return false;
                float sx = Mathf.Abs(Mathf.Cos(k * Mathf.PI));
                rt.localScale = new Vector3(
                    b.x * Mathf.Max(0.02f, sx),
                    b.y * (1f + 0.06f * Mathf.Sin(k * Mathf.PI)), b.z);
                if (!fired && k >= 0.5f)
                {
                    fired = true;
                    if (onMid != null) onMid();
                }
                if (k >= 1f) rt.localScale = b;
                return true;
            });
        }

        /// <summary>주사위/동전 텀블: 회전+튀며 감속, 끝나면 스쿼시.</summary>
        public static void Tumble(RectTransform rt, float dur = 0.8f,
            float spins = 2.5f, Action done = null)
        {
            if (rt == null) { if (done != null) done(); return; }
            Vector2 basePos = rt.anchoredPosition;
            Vector3 baseScale = rt.localScale;
            Add(rt, dur, 0f, k =>
            {
                if (rt == null) return false;
                float ease = EaseOutCubic(k);
                rt.localRotation = Quaternion.Euler(0f, 0f,
                    spins * 360f * ease);
                float hop = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) *
                    (1f - k) * 46f;
                rt.anchoredPosition = basePos + new Vector2(0f, hop);
                float sq = 1f + 0.10f * Mathf.Sin(k * Mathf.PI * 6f) * (1f - k);
                rt.localScale = new Vector3(baseScale.x * sq,
                    baseScale.y / sq, baseScale.z);
                if (k >= 1f)
                {
                    rt.localRotation = Quaternion.identity;
                    rt.anchoredPosition = basePos;
                    rt.localScale = baseScale;
                }
                return true;
            }, () => { Squash(rt, 0.22f); if (done != null) done(); });
        }

        /// <summary>
        /// 포물선 비행 (씨앗·화살·공). 그림자가 바닥을 따라가고
        /// 높이에 따라 작아지며, 착지 시 콜백.
        /// </summary>
        public static void ArcFlight(RectTransform parent, Sprite sprite,
            Color color, Vector2 from, Vector2 to, float size = 34f,
            float height = 130f, float dur = 0.55f, Action onLand = null,
            float spin = 0f)
        {
            if (parent == null) { if (onLand != null) onLand(); return; }
            GameObject shadowGo = new GameObject("ArcShadow");
            shadowGo.transform.SetParent(parent, false);
            RectTransform shadowRt = shadowGo.AddComponent<RectTransform>();
            shadowRt.anchorMin = shadowRt.anchorMax = new Vector2(0.5f, 0.5f);
            shadowRt.sizeDelta = new Vector2(size * 1.15f, size * 0.42f);
            Image shadowImg = shadowGo.AddComponent<Image>();
            shadowImg.sprite = ShadowSprite();
            shadowImg.raycastTarget = false;

            GameObject go = new GameObject("ArcFlight");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;

            Add(parent, dur, 0f, k =>
            {
                if (rt == null) return false;
                Vector2 ground = Vector2.Lerp(from, to, k);
                float h = Mathf.Sin(k * Mathf.PI) * height;
                rt.anchoredPosition = ground + new Vector2(0f, h);
                if (spin != 0f)
                    rt.localRotation = Quaternion.Euler(0f, 0f, spin * k);
                float shrink = 1f - 0.45f * Mathf.Sin(k * Mathf.PI);
                shadowRt.anchoredPosition = ground + new Vector2(0f, -size * 0.32f);
                shadowRt.localScale = new Vector3(shrink, shrink, 1f);
                Color sc = shadowImg.color;
                sc.a = 0.35f + 0.65f * shrink;
                shadowImg.color = sc;
                return true;
            }, () =>
            {
                if (go != null) UnityEngine.Object.Destroy(go);
                if (shadowGo != null) UnityEngine.Object.Destroy(shadowGo);
                if (onLand != null) onLand();
            });
        }

        /// <summary>걷기/행진 보브: 위아래 튐+좌우 기울기 (duration 동안).</summary>
        public static void Bob(RectTransform rt, float dur = 1f,
            float amp = 7f, float freq = 3.2f)
        {
            if (rt == null) return;
            Vector2 basePos = rt.anchoredPosition;
            Add(rt, dur, 0f, k =>
            {
                if (rt == null) return false;
                float ph = k * dur * freq * Mathf.PI * 2f;
                rt.anchoredPosition = basePos + new Vector2(
                    0f, Mathf.Abs(Mathf.Sin(ph)) * amp);
                rt.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Sin(ph) * 4.5f);
                if (k >= 1f)
                {
                    rt.anchoredPosition = basePos;
                    rt.localRotation = Quaternion.identity;
                }
                return true;
            });
        }

        /// <summary>깃발 펄럭임: 회전+가로 스케일 물결 (duration 동안).</summary>
        public static void Wave(RectTransform rt, float dur = 1.2f,
            float strength = 1f)
        {
            if (rt == null) return;
            Vector3 b = rt.localScale;
            Add(rt, dur, 0f, k =>
            {
                if (rt == null) return false;
                float ph = k * dur * 7f;
                float fade = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                rt.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Sin(ph) * 6f * strength * fade);
                rt.localScale = new Vector3(
                    b.x * (1f - 0.10f * Mathf.Abs(Mathf.Sin(ph + 0.8f)) *
                        strength * fade),
                    b.y * (1f + 0.04f * Mathf.Sin(ph * 1.3f) * fade), b.z);
                if (k >= 1f)
                {
                    rt.localRotation = Quaternion.identity;
                    rt.localScale = b;
                }
                return true;
            });
        }

        /// <summary>베기 아크 표시 (결투/전투 타격).</summary>
        public static void SlashArc(RectTransform parent, Vector2 pos,
            float angleDeg, Color color, float size = 220f)
        {
            if (parent == null) return;
            GameObject go = new GameObject("SlashArc");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.AddComponent<Image>();
            img.sprite = SlashSprite();
            img.color = color;
            img.raycastTarget = false;
            Add(parent, 0.30f, 0f, k =>
            {
                if (rt == null) return false;
                rt.localRotation = Quaternion.Euler(0f, 0f,
                    angleDeg - 55f + 110f * EaseOutCubic(k));
                float s = 0.75f + 0.45f * EaseOutCubic(k);
                rt.localScale = new Vector3(s, s, 1f);
                Color c = color;
                c.a = color.a * (1f - k);
                img.color = c;
                return true;
            }, () => { if (go != null) UnityEngine.Object.Destroy(go); });
        }

        /// <summary>히트스톱: 잠깐 느려졌다 복귀 (타격감). UI 시간은 unscaled라 안전.</summary>
        public static void HitStop(float scale = 0.12f, float dur = 0.09f)
        {
            float prev = Time.timeScale;
            Time.timeScale = scale;
            // 호스트는 씬 루트에 붙여 패널이 닫혀도 복원 보장
            Add(null, dur, 0f, k => true,
                () => { Time.timeScale = prev; });
        }

        /// <summary>범용 트윈 노출 (각 미니게임 맞춤 연출용).</summary>
        public static void Tween(Transform near, float dur, float delay,
            Func<float, bool> step, Action done = null)
        {
            Add(near, dur, delay, step, done);
        }

        /// <summary>기존 이미지에 광택+그림자를 겹쳐 입체감 부여.</summary>
        public static void AddGloss(RectTransform rt)
        {
            if (rt == null) return;
            GameObject go = new GameObject("Gloss");
            go.transform.SetParent(rt, false);
            RectTransform grt = go.AddComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = grt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.sprite = GlossSprite();
            img.raycastTarget = false;
        }

        /// <summary>바닥 그림자 자식 추가 (컵/공/캐릭터).</summary>
        public static RectTransform AddShadow(RectTransform rt, float widthScale = 1.05f)
        {
            if (rt == null) return null;
            GameObject go = new GameObject("GroundShadow");
            go.transform.SetParent(rt, false);
            go.transform.SetAsFirstSibling();
            RectTransform srt = go.AddComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0f, 2f);
            srt.sizeDelta = new Vector2(rt.sizeDelta.x * widthScale,
                rt.sizeDelta.x * 0.30f);
            Image img = go.AddComponent<Image>();
            img.sprite = ShadowSprite();
            img.raycastTarget = false;
            return srt;
        }
    }
}
