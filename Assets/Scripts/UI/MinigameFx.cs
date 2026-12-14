using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 미니게임 공용 이펙트. 원칙: 글자가 메인이 되지 말고 그림·이펙트
    /// 위주로 화려하게. 외부 에셋 없이 코드로 그린 스프라이트(글로우,
    /// 별, 보석, 동전, 링)와 UI 이미지 파티클로 구성합니다.
    ///
    /// 사용법: 각 미니게임 루트(RectTransform, 중앙 앵커 좌표계)에서
    /// MinigameFx.Burst(root, pos, color), FloatingText, Flash, RingPulse,
    /// CoinRain, SparkleField 등을 호출하면 됩니다. 이펙트는 레이캐스트를
    /// 막지 않고 스스로 사라지므로 패스/닫기를 방해하지 않습니다.
    /// </summary>
    public static class MinigameFx
    {
        // ---------- 절차적 스프라이트 ----------
        private static Sprite _glow, _star, _diamond, _coin, _ring, _leaf,
            _cup, _dice, _flag;

        private static Sprite MakeSprite(int size,
            System.Func<float, float, Color> pixel)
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

        /// <summary>부드러운 방사형 글로우.</summary>
        public static Sprite GlowSprite()
        {
            if (_glow == null)
                _glow = MakeSprite(64, (x, y) =>
                {
                    float d = Mathf.Sqrt(x * x + y * y);
                    float a = Mathf.Clamp01(1f - d);
                    return new Color(1f, 1f, 1f, a * a);
                });
            return _glow;
        }

        /// <summary>4각 반짝이 별.</summary>
        public static Sprite StarSprite()
        {
            if (_star == null)
                _star = MakeSprite(64, (x, y) =>
                {
                    float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                    float spike = Mathf.Max(
                        Mathf.Clamp01(1f - ax * 6f) *
                        Mathf.Clamp01(1f - ay),
                        Mathf.Clamp01(1f - ay * 6f) *
                        Mathf.Clamp01(1f - ax));
                    float core = Mathf.Clamp01(
                        1f - Mathf.Sqrt(x * x + y * y) * 3f);
                    float a = Mathf.Clamp01(spike + core);
                    return new Color(1f, 1f, 1f, a);
                });
            return _star;
        }

        /// <summary>마름모 보석 (면 분할 음영).</summary>
        public static Sprite DiamondSprite()
        {
            if (_diamond == null)
                _diamond = MakeSprite(64, (x, y) =>
                {
                    if (Mathf.Abs(x) + Mathf.Abs(y) > 0.95f)
                        return Color.clear;
                    float shade = 0.55f + 0.45f *
                        Mathf.Clamp01(0.5f + (x - y) * 0.5f);
                    if (y > 0.25f) shade += 0.25f; // 윗면 하이라이트
                    return new Color(shade, shade, shade, 1f);
                });
            return _diamond;
        }

        /// <summary>금화 (테두리 + 안쪽 원 + 구멍).</summary>
        public static Sprite CoinSprite()
        {
            if (_coin == null)
                _coin = MakeSprite(64, (x, y) =>
                {
                    float d = Mathf.Sqrt(x * x + y * y);
                    if (d > 0.95f) return Color.clear;
                    if (Mathf.Abs(x) < 0.16f && Mathf.Abs(y) < 0.16f)
                        return Color.clear; // 엽전 구멍
                    float shade = d > 0.78f ? 0.75f
                        : 0.9f + 0.1f * Mathf.Clamp01(0.5f - x * 0.5f);
                    return new Color(shade, shade * 0.82f,
                        shade * 0.35f, 1f);
                });
            return _coin;
        }

        /// <summary>얇은 링.</summary>
        public static Sprite RingSprite()
        {
            if (_ring == null)
                _ring = MakeSprite(128, (x, y) =>
                {
                    float d = Mathf.Sqrt(x * x + y * y);
                    float a = Mathf.Clamp01(
                        1f - Mathf.Abs(d - 0.88f) * 14f);
                    return new Color(1f, 1f, 1f, a);
                });
            return _ring;
        }

        /// <summary>잎사귀.</summary>
        public static Sprite LeafSprite()
        {
            if (_leaf == null)
                _leaf = MakeSprite(64, (x, y) =>
                {
                    float rx = (x + y) * 0.7071f;
                    float ry = (y - x) * 0.7071f;
                    float e = (rx * rx) / 0.18f + (ry * ry) / 0.85f;
                    if (e > 1f) return Color.clear;
                    float vein = Mathf.Abs(rx) < 0.05f ? 0.6f : 1f;
                    return new Color(vein, vein, vein, 1f);
                });
            return _leaf;
        }


        /// <summary>엎어진 잔 (사다리꼴 + 테두리 음영).</summary>
        public static Sprite CupSprite()
        {
            if (_cup == null)
                _cup = MakeSprite(96, (x, y) =>
                {
                    // 위가 좁고 아래가 넓은 잔, 바닥 테두리
                    float halfW = 0.42f + (0.5f - y * 0.5f) * 0.42f;
                    if (y < -0.88f || y > 0.78f ||
                        Mathf.Abs(x) > halfW) return Color.clear;
                    float shade = 0.65f + 0.35f *
                        Mathf.Clamp01(0.5f - x * 0.6f);
                    if (y < -0.68f) shade *= 0.7f;      // 입구 테두리
                    if (y > 0.58f) shade *= 1.15f;      // 꼭지 하이라이트
                    if (Mathf.Abs(y - 0.1f) < 0.07f)
                        shade *= 1.25f;                 // 금띠
                    return new Color(shade, shade, shade, 1f);
                });
            return _cup;
        }

        /// <summary>주사위 (둥근 사각 + 눈).</summary>
        public static Sprite DiceSprite()
        {
            if (_dice == null)
                _dice = MakeSprite(64, (x, y) =>
                {
                    float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                    if (ax > 0.92f || ay > 0.92f) return Color.clear;
                    if (ax > 0.72f && ay > 0.72f &&
                        (ax - 0.72f) * (ax - 0.72f) +
                        (ay - 0.72f) * (ay - 0.72f) > 0.04f)
                        return Color.clear;
                    float[,] pips = { { -0.45f, 0.45f },
                        { 0.45f, 0.45f }, { 0f, 0f },
                        { -0.45f, -0.45f }, { 0.45f, -0.45f } };
                    for (int i = 0; i < 5; i++)
                    {
                        float dx = x - pips[i, 0];
                        float dy = y - pips[i, 1];
                        if (dx * dx + dy * dy < 0.035f)
                            return new Color(0.25f, 0.08f, 0.08f, 1f);
                    }
                    float shade = ax > 0.82f || ay > 0.82f
                        ? 0.8f : 1f;
                    return new Color(shade, shade, shade * 0.96f, 1f);
                });
            return _dice;
        }

        /// <summary>군기 깃발 (깃대 + 삼각 깃발).</summary>
        public static Sprite FlagSprite()
        {
            if (_flag == null)
                _flag = MakeSprite(64, (x, y) =>
                {
                    if (Mathf.Abs(x + 0.72f) < 0.07f)
                        return new Color(0.45f, 0.32f, 0.18f, 1f);
                    if (x > -0.65f && y > -0.1f && y < 0.85f &&
                        y < 0.85f - (x + 0.65f) * 0.62f)
                    {
                        float shade = 0.8f + 0.2f *
                            Mathf.Sin(x * 9f);
                        return new Color(shade, shade, shade, 1f);
                    }
                    return Color.clear;
                });
            return _flag;
        }

        // ---------- 이펙트 실행기 ----------
        private class Particle
        {
            public RectTransform Rt;
            public Image Img;
            public Text Txt;
            public Vector2 Vel;
            public float Gravity;
            public float Life, Age;
            public float Spin;
            public float StartScale, EndScale;
            public Color BaseColor;
            public bool FadeIn;
        }

        private class FxRunner : MonoBehaviour
        {
            public readonly List<Particle> Items =
                new List<Particle>();

            private void Update()
            {
                float dt = Time.deltaTime;
                for (int i = Items.Count - 1; i >= 0; i--)
                {
                    Particle p = Items[i];
                    if (p.Rt == null) { Items.RemoveAt(i); continue; }
                    p.Age += dt;
                    float t = p.Life > 0f ? p.Age / p.Life : 1f;
                    if (t >= 1f)
                    {
                        Destroy(p.Rt.gameObject);
                        Items.RemoveAt(i);
                        continue;
                    }
                    p.Vel += new Vector2(0f, p.Gravity * dt);
                    p.Rt.anchoredPosition += p.Vel * dt;
                    if (p.Spin != 0f)
                        p.Rt.Rotate(0f, 0f, p.Spin * dt);
                    float scale = Mathf.Lerp(p.StartScale,
                        p.EndScale, t);
                    p.Rt.localScale = new Vector3(scale, scale, 1f);
                    float alpha = p.FadeIn
                        ? Mathf.Sin(t * Mathf.PI)
                        : 1f - t * t;
                    Color c = p.BaseColor;
                    c.a *= Mathf.Clamp01(alpha);
                    if (p.Img != null) p.Img.color = c;
                    if (p.Txt != null) p.Txt.color = c;
                }
                if (Items.Count == 0) Destroy(gameObject);
            }
        }

        private static FxRunner Runner(RectTransform parent)
        {
            GameObject go = new GameObject("MinigameFx",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiFactory.Stretch(rt);
            return go.AddComponent<FxRunner>();
        }

        private static Image Spawn(RectTransform parent, Sprite sprite,
            Vector2 pos, float size, Color color)
        {
            GameObject go = new GameObject("Fx", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>별·글로우 파티클 폭발.</summary>
        public static void Burst(RectTransform parent, Vector2 pos,
            Color color, int count = 22, float power = 260f)
        {
            if (parent == null) return;
            FxRunner runner = Runner(parent);
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = power * Random.Range(0.35f, 1f);
                bool star = i % 3 == 0;
                Image img = Spawn(runner.GetComponent<RectTransform>(),
                    star ? StarSprite() : GlowSprite(), pos,
                    star ? Random.Range(22f, 40f)
                         : Random.Range(14f, 30f), color);
                runner.Items.Add(new Particle
                {
                    Rt = img.rectTransform, Img = img,
                    Vel = new Vector2(Mathf.Cos(ang) * spd,
                        Mathf.Sin(ang) * spd + 60f),
                    Gravity = -320f,
                    Life = Random.Range(0.55f, 1.0f),
                    Spin = Random.Range(-240f, 240f),
                    StartScale = 1f, EndScale = 0.25f,
                    BaseColor = color,
                });
            }
        }

        /// <summary>위로 떠오르는 점수/보상 팝업.</summary>
        public static void FloatingText(RectTransform parent,
            Vector2 pos, string text, Color color, int fontSize = 30)
        {
            if (parent == null || string.IsNullOrEmpty(text)) return;
            FxRunner runner = Runner(parent);
            Text t = UiFactory.CreateText(
                runner.GetComponent<RectTransform>(), "FxText", text,
                fontSize, color, TextAnchor.MiddleCenter);
            t.fontStyle = FontStyle.Bold;
            t.raycastTarget = false;
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(420f, 48f);
            runner.Items.Add(new Particle
            {
                Rt = rt, Txt = t, Vel = new Vector2(0f, 95f),
                Life = 1.25f, StartScale = 0.7f, EndScale = 1.15f,
                BaseColor = color, FadeIn = true,
            });
        }

        /// <summary>화면 전체 플래시 (성공/피격).</summary>
        public static void Flash(RectTransform parent, Color color,
            float strength = 0.35f)
        {
            if (parent == null) return;
            FxRunner runner = Runner(parent);
            RectTransform rt = UiFactory.CreateFullPanel(
                runner.GetComponent<RectTransform>(), "FxFlash",
                new Color(color.r, color.g, color.b, strength));
            rt.GetComponent<Image>().raycastTarget = false;
            runner.Items.Add(new Particle
            {
                Rt = rt, Img = rt.GetComponent<Image>(),
                Life = 0.45f, StartScale = 1f, EndScale = 1f,
                BaseColor = new Color(color.r, color.g, color.b,
                    strength),
            });
        }

        /// <summary>퍼져나가는 링.</summary>
        public static void RingPulse(RectTransform parent, Vector2 pos,
            Color color, float size = 180f)
        {
            if (parent == null) return;
            FxRunner runner = Runner(parent);
            Image img = Spawn(runner.GetComponent<RectTransform>(),
                RingSprite(), pos, size, color);
            runner.Items.Add(new Particle
            {
                Rt = img.rectTransform, Img = img, Life = 0.6f,
                StartScale = 0.25f, EndScale = 1.6f,
                BaseColor = color,
            });
        }

        /// <summary>금화가 쏟아지는 연출 (대박/승리).</summary>
        public static void CoinRain(RectTransform parent,
            int count = 36)
        {
            if (parent == null) return;
            FxRunner runner = Runner(parent);
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = new Vector2(
                    Random.Range(-520f, 520f),
                    Random.Range(300f, 430f));
                Image img = Spawn(runner.GetComponent<RectTransform>(),
                    CoinSprite(), pos, Random.Range(26f, 46f),
                    Color.white);
                runner.Items.Add(new Particle
                {
                    Rt = img.rectTransform, Img = img,
                    Vel = new Vector2(Random.Range(-30f, 30f),
                        Random.Range(-60f, -10f)),
                    Gravity = -520f,
                    Life = Random.Range(1.1f, 1.7f),
                    Spin = Random.Range(-360f, 360f),
                    StartScale = 1f, EndScale = 0.9f,
                    BaseColor = Color.white,
                });
            }
        }

        /// <summary>배경에 은은히 떠다니는 반짝이 (장식용, 반복 호출 금지).</summary>
        public static void SparkleField(RectTransform parent,
            Color color, int count = 26)
        {
            if (parent == null) return;
            FxRunner runner = Runner(parent);
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = new Vector2(
                    Random.Range(-580f, 580f),
                    Random.Range(-320f, 320f));
                Color c = color;
                c.a = Random.Range(0.25f, 0.7f);
                Image img = Spawn(runner.GetComponent<RectTransform>(),
                    StarSprite(), pos, Random.Range(10f, 26f), c);
                runner.Items.Add(new Particle
                {
                    Rt = img.rectTransform, Img = img,
                    Vel = new Vector2(Random.Range(-14f, 14f),
                        Random.Range(10f, 34f)),
                    Life = Random.Range(2.2f, 4.2f),
                    Spin = Random.Range(-90f, 90f),
                    StartScale = 0.6f, EndScale = 1.2f,
                    BaseColor = c, FadeIn = true,
                });
            }
        }

        /// <summary>잎·물방울이 튀는 연출 (농사/치수).</summary>
        public static void Splash(RectTransform parent, Vector2 pos,
            Color color, bool leaves)
        {
            if (parent == null) return;
            FxRunner runner = Runner(parent);
            for (int i = 0; i < 16; i++)
            {
                float ang = Random.Range(0.15f, Mathf.PI - 0.15f);
                float spd = Random.Range(120f, 300f);
                Image img = Spawn(runner.GetComponent<RectTransform>(),
                    leaves ? LeafSprite() : GlowSprite(), pos,
                    Random.Range(16f, 30f), color);
                runner.Items.Add(new Particle
                {
                    Rt = img.rectTransform, Img = img,
                    Vel = new Vector2(Mathf.Cos(ang) * spd,
                        Mathf.Sin(ang) * spd),
                    Gravity = -560f,
                    Life = Random.Range(0.5f, 0.9f),
                    Spin = Random.Range(-300f, 300f),
                    StartScale = 1f, EndScale = 0.5f,
                    BaseColor = color,
                });
            }
        }
        /// <summary>투사체 궤적 (타워 화살·포탄).</summary>
        public static void Tracer(RectTransform parent, Vector2 from,
            Vector2 to, Color color)
        {
            if (parent == null) return;
            FxRunner runner = Runner(parent);
            float dist = Vector2.Distance(from, to);
            float life = Mathf.Clamp(dist / 900f, 0.08f, 0.35f);
            Image img = Spawn(runner.GetComponent<RectTransform>(),
                GlowSprite(), from, 34f, color);
            runner.Items.Add(new Particle
            {
                Rt = img.rectTransform, Img = img,
                Vel = (to - from) / life, Life = life,
                StartScale = 1f, EndScale = 0.6f,
                BaseColor = color,
            });
            // 잔상 두 개
            for (int i = 1; i <= 2; i++)
            {
                Color c = color; c.a *= 0.45f;
                Image ghost = Spawn(
                    runner.GetComponent<RectTransform>(),
                    GlowSprite(), from, 24f, c);
                runner.Items.Add(new Particle
                {
                    Rt = ghost.rectTransform, Img = ghost,
                    Vel = (to - from) / (life + i * 0.05f),
                    Life = life + i * 0.05f,
                    StartScale = 0.8f, EndScale = 0.3f,
                    BaseColor = c,
                });
            }
        }

    }
}