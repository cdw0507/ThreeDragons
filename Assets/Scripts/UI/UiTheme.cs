using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 수묵화 + 금테 테마. 생성 그림 없이 코드로 만든 텍스처/스프라이트를
    /// 캐시해 재사용합니다. 단색 회색 박스 대신 그라데이션·노이즈·금테
    /// 프레임이 있는 패널/버튼/배경/성 아이콘을 제공합니다.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color Gold = new Color(0.85f, 0.65f, 0.25f, 1f);
        public static readonly Color GoldBright = new Color(1f, 0.84f, 0.42f, 1f);
        public static readonly Color InkDeep = new Color(0.05f, 0.06f, 0.09f, 1f);

        private static Sprite _panel;
        private static Sprite _button;
        private static Sprite _frame;
        private static Sprite _inkBg;
        private static Sprite _glow;
        private static Sprite _castle;
        private static Sprite _town;
        private static Sprite _banner;
        private static Sprite _divider;
        private static Sprite _statFill;

        private static float Hash(int x, int y)
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        private static Sprite MakeSprite(Texture2D tex, Vector4 border)
        {
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                border);
        }

        /// <summary>금테 프레임이 있는 어두운 수묵 패널 (9-슬라이스).</summary>
        public static Sprite PanelSprite()
        {
            if (_panel != null) return _panel;
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            Color top = new Color(0.16f, 0.18f, 0.24f);
            Color bottom = new Color(0.07f, 0.08f, 0.12f);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float t = y / (float)(S - 1);
                Color c = Color.Lerp(bottom, top, t);
                c *= 0.94f + Hash(x / 3, y / 3) * 0.12f;
                // 은은한 붓결: 가로 줄무늬 노이즈
                c *= 0.98f + Hash(0, y / 5) * 0.04f;
                int edge = Mathf.Min(Mathf.Min(x, S - 1 - x),
                    Mathf.Min(y, S - 1 - y));
                if (edge < 2) c = Gold * 0.85f;
                else if (edge == 3) c = Color.Lerp(c, Gold, 0.45f);
                else if (edge == 6) c = Color.Lerp(c, Gold, 0.22f);
                // 모서리 장식 다이아몬드
                int cx = x < S / 2 ? x : S - 1 - x;
                int cy = y < S / 2 ? y : S - 1 - y;
                if (Mathf.Abs(cx - 10) + Mathf.Abs(cy - 10) <= 4)
                    c = GoldBright;
                tex.SetPixel(x, y, c);
            }
            _panel = MakeSprite(tex, new Vector4(18, 18, 18, 18));
            return _panel;
        }

        /// <summary>틴트로 색을 입히는 버튼 바탕 (밝은 그라데이션 + 테두리).</summary>
        public static Sprite ButtonSprite()
        {
            if (_button != null) return _button;
            const int W = 128, H = 64;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float t = y / (float)(H - 1);
                // 위쪽 하이라이트, 아래쪽 그림자
                float v = 0.62f + t * 0.55f;
                if (t > 0.82f) v += (t - 0.82f) * 0.9f;
                Color c = new Color(v, v * 0.98f, v * 0.94f);
                c *= 0.96f + Hash(x / 4, y / 4) * 0.08f;
                int edge = Mathf.Min(Mathf.Min(x, W - 1 - x),
                    Mathf.Min(y, H - 1 - y));
                if (edge < 2) c = new Color(1.25f, 1.12f, 0.78f);
                else if (edge == 2) c *= 0.55f;
                else if (edge == 5) c = Color.Lerp(c,
                    new Color(1.2f, 1.05f, 0.7f), 0.35f);
                tex.SetPixel(x, y, c);
            }
            _button = MakeSprite(tex, new Vector4(16, 14, 16, 14));
            return _button;
        }

        /// <summary>가운데가 투명한 금테 프레임 (초상화/패널 장식용).</summary>
        public static Sprite FrameSprite()
        {
            if (_frame != null) return _frame;
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, S - 1 - x),
                    Mathf.Min(y, S - 1 - y));
                Color c = Color.clear;
                if (edge < 3) c = Gold;
                else if (edge == 4) c = new Color(Gold.r, Gold.g, Gold.b, 0.55f);
                int cx = x < S / 2 ? x : S - 1 - x;
                int cy = y < S / 2 ? y : S - 1 - y;
                if (Mathf.Abs(cx - 9) + Mathf.Abs(cy - 9) <= 5)
                    c = GoldBright;
                tex.SetPixel(x, y, c);
            }
            _frame = MakeSprite(tex, new Vector4(18, 18, 18, 18));
            return _frame;
        }

        /// <summary>수묵 산수 배경: 그라데이션 하늘, 달빛, 산 능선 겹, 비네트.</summary>
        public static Sprite InkBackgroundSprite()
        {
            if (_inkBg != null) return _inkBg;
            const int W = 640, H = 360;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            Color skyTop = new Color(0.05f, 0.07f, 0.13f);
            Color skyLow = new Color(0.13f, 0.16f, 0.20f);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W;
                float v = y / (float)H;
                Color c = Color.Lerp(skyLow, skyTop, v);
                // 달빛 글로우 (오른쪽 위)
                float md = Vector2.Distance(new Vector2(u, v),
                    new Vector2(0.80f, 0.82f));
                c += new Color(0.45f, 0.42f, 0.30f) *
                     Mathf.Exp(-md * md * 22f);
                if (md < 0.045f) c = Color.Lerp(c,
                    new Color(0.92f, 0.90f, 0.80f), 0.85f);
                // 산 능선 세 겹 (사인 합성)
                for (int layer = 0; layer < 3; layer++)
                {
                    float baseH = 0.16f + layer * 0.13f;
                    float ridge = baseH
                        + 0.10f * Mathf.Sin(u * (5f + layer * 3f) + layer * 2.1f)
                        + 0.05f * Mathf.Sin(u * (13f + layer * 5f) + layer);
                    if (v < ridge)
                    {
                        float depth = 1f - layer * 0.28f;
                        Color mtn = new Color(0.10f, 0.13f, 0.16f) * depth
                            + new Color(0.05f, 0.05f, 0.04f);
                        // 능선 근처 안개
                        float fog = Mathf.Clamp01((ridge - v) * 9f);
                        c = Color.Lerp(
                            Color.Lerp(c, new Color(0.55f, 0.58f, 0.60f),
                                0.35f), mtn, fog);
                    }
                }
                c *= 0.95f + Hash(x / 4, y / 4) * 0.10f;
                // 비네트
                float vd = Vector2.Distance(new Vector2(u, v),
                    new Vector2(0.5f, 0.52f));
                c *= 1f - Mathf.Clamp01((vd - 0.45f) * 0.9f) * 0.55f;
                tex.SetPixel(x, y, c);
            }
            _inkBg = MakeSprite(tex, Vector4.zero);
            return _inkBg;
        }

        /// <summary>방사형 글로우 (제목/당첨/마커 뒤 빛).</summary>
        public static Sprite GlowSprite()
        {
            if (_glow != null) return _glow;
            const int S = 128;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y),
                    new Vector2(S / 2f, S / 2f)) / (S / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            _glow = MakeSprite(tex, Vector4.zero);
            return _glow;
        }

        private static bool InRect(int x, int y, int x0, int y0, int x1, int y1)
        {
            return x >= x0 && x < x1 && y >= y0 && y < y1;
        }

        /// <summary>성 실루엣 아이콘 (흰색, 세력색으로 틴트). 큰 도시용.</summary>
        public static Sprite CastleSprite()
        {
            if (_castle != null) return _castle;
            const int S = 96;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                bool on = false;
                // 성벽 본체
                if (InRect(x, y, 14, 8, 82, 44)) on = true;
                // 좌우 망루
                if (InRect(x, y, 8, 8, 28, 62)) on = true;
                if (InRect(x, y, 68, 8, 88, 62)) on = true;
                // 중앙 누각
                if (InRect(x, y, 38, 44, 58, 68)) on = true;
                // 지붕 (삼각형)
                if (y >= 62 && y < 76 &&
                    Mathf.Abs(x - 18) < (76 - y) * 1.1f) on = true;
                if (y >= 62 && y < 76 &&
                    Mathf.Abs(x - 78) < (76 - y) * 1.1f) on = true;
                if (y >= 68 && y < 84 &&
                    Mathf.Abs(x - 48) < (84 - y) * 1.2f) on = true;
                // 흉벽 톱니
                if (y >= 44 && y < 50 && (x / 7) % 2 == 0 &&
                    x >= 28 && x < 68) on = true;
                // 깃대 + 깃발
                if (InRect(x, y, 47, 84, 49, 95)) on = true;
                if (y >= 86 && y < 94 && x >= 49 &&
                    x < 49 + (94 - y) * 1.6f) on = true;
                // 성문 (뚫린 부분)
                if (InRect(x, y, 41, 8, 55, 28)) on = false;
                if (y >= 28 && y < 34 &&
                    Mathf.Abs(x - 48) < 7 - (y - 28)) on = false;
                // 창문
                if (InRect(x, y, 15, 44, 21, 52)) on = false;
                if (InRect(x, y, 75, 44, 81, 52)) on = false;
                float shade = 0.82f + y / (float)S * 0.28f;
                tex.SetPixel(x, y, on
                    ? new Color(shade, shade, shade, 1f) : Color.clear);
            }
            _castle = MakeSprite(tex, Vector4.zero);
            return _castle;
        }

        /// <summary>마을/작은 도시 아이콘 (집 지붕들).</summary>
        public static Sprite TownSprite()
        {
            if (_town != null) return _town;
            const int S = 96;
            Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                bool on = false;
                // 집 세 채
                if (InRect(x, y, 10, 14, 42, 42)) on = true;
                if (InRect(x, y, 54, 14, 86, 42)) on = true;
                if (InRect(x, y, 32, 30, 64, 58)) on = true;
                if (y >= 42 && y < 56 && Mathf.Abs(x - 26) < (56 - y) * 1.4f)
                    on = true;
                if (y >= 42 && y < 56 && Mathf.Abs(x - 70) < (56 - y) * 1.4f)
                    on = true;
                if (y >= 58 && y < 74 && Mathf.Abs(x - 48) < (74 - y) * 1.3f)
                    on = true;
                // 문
                if (InRect(x, y, 43, 30, 53, 46)) on = false;
                if (InRect(x, y, 21, 14, 31, 28)) on = false;
                if (InRect(x, y, 65, 14, 75, 28)) on = false;
                float shade = 0.82f + y / (float)S * 0.28f;
                tex.SetPixel(x, y, on
                    ? new Color(shade, shade, shade, 1f) : Color.clear);
            }
            _town = MakeSprite(tex, Vector4.zero);
            return _town;
        }

        /// <summary>세력 깃발 (삼각 페넌트, 세력색 틴트).</summary>
        public static Sprite BannerSprite()
        {
            if (_banner != null) return _banner;
            const int W = 64, H = 96;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool pole = x >= 6 && x < 10 && y >= 4 && y < 94;
                bool flag = y >= 58 && y < 92 && x >= 10 &&
                    x < 10 + (1f - Mathf.Abs(y - 75) / 17f) * 48f;
                Color c = Color.clear;
                if (flag) c = new Color(1f, 1f, 1f, 1f);
                if (pole) c = new Color(0.35f, 0.25f, 0.15f, 1f);
                tex.SetPixel(x, y, c);
            }
            _banner = MakeSprite(tex, Vector4.zero);
            return _banner;
        }

        /// <summary>가운데 다이아몬드가 있는 금색 구분선.</summary>
        public static Sprite DividerSprite()
        {
            if (_divider != null) return _divider;
            const int W = 256, H = 16;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = Color.clear;
                float u = x / (float)W;
                float fade = Mathf.Sin(u * Mathf.PI);
                if (y >= 7 && y <= 8)
                    c = new Color(Gold.r, Gold.g, Gold.b, fade * 0.9f);
                if (Mathf.Abs(x - W / 2) + Mathf.Abs(y - H / 2) <= 6)
                    c = GoldBright;
                tex.SetPixel(x, y, c);
            }
            _divider = MakeSprite(tex, new Vector4(24, 0, 24, 0));
            return _divider;
        }

        /// <summary>능력치 바 채움 (위쪽 하이라이트 그라데이션).</summary>
        public static Sprite StatFillSprite()
        {
            if (_statFill != null) return _statFill;
            const int W = 64, H = 32;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float t = y / (float)(H - 1);
                float v = 0.72f + t * 0.45f;
                if (t > 0.78f) v += (t - 0.78f) * 0.8f;
                tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
            _statFill = MakeSprite(tex, new Vector4(6, 4, 6, 4));
            return _statFill;
        }

        // ---------- 적용 헬퍼 ----------

        public static void ApplyPanel(Image img, bool light)
        {
            if (img == null) return;
            img.sprite = PanelSprite();
            img.type = Image.Type.Sliced;
            img.color = light
                ? new Color(1.18f, 1.18f, 1.22f, 1f) : Color.white;
        }

        public static void ApplyBackground(Image img)
        {
            if (img == null) return;
            img.sprite = InkBackgroundSprite();
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }

        /// <summary>부모 전체에 금테 프레임을 얹습니다 (클릭 통과).</summary>
        public static RectTransform AddFrame(Transform parent, Color color)
        {
            GameObject go = new GameObject("GoldFrame", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiFactory.Stretch(rt);
            Image img = go.AddComponent<Image>();
            img.sprite = FrameSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        public static RectTransform AddGlow(Transform parent, Vector2 pos,
            Vector2 size, Color color)
        {
            GameObject go = new GameObject("Glow", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = GlowSprite();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        public static RectTransform AddDivider(Transform parent, float y,
            float left = 16f, float right = -16f)
        {
            GameObject go = new GameObject("Divider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiFactory.SetRect(rt, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(left, y), new Vector2(right, 14f), true);
            Image img = go.AddComponent<Image>();
            img.sprite = DividerSprite();
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>버튼에 테마 스프라이트/상태색/호버 확대를 적용합니다.</summary>
        public static void StyleButton(Button button, Color bgColor)
        {
            if (button == null) return;
            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = ButtonSprite();
                img.type = Image.Type.Sliced;
                img.color = bgColor;
            }
            SetButtonColor(button, bgColor);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontStyle = FontStyle.Bold;
                // 작은 버튼 글자에 진한 그림자는 뭉개져 보여 옅게만 둡니다.
                Shadow shadow = label.gameObject.GetComponent<Shadow>();
                if (shadow == null)
                    shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
                shadow.effectDistance = new Vector2(0.75f, -1f);
            }
            // 호버 시 살짝 커지는 손맛
            EventTrigger trigger =
                button.gameObject.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = button.gameObject.AddComponent<EventTrigger>();
                Transform t = button.transform;
                EventTrigger.Entry enter = new EventTrigger.Entry
                {
                    eventID = EventTriggerType.PointerEnter
                };
                enter.callback.AddListener(_ =>
                {
                    if (button.interactable)
                        t.localScale = new Vector3(1.03f, 1.05f, 1f);
                });
                EventTrigger.Entry exit = new EventTrigger.Entry
                {
                    eventID = EventTriggerType.PointerExit
                };
                exit.callback.AddListener(_ => t.localScale = Vector3.one);
                trigger.triggers.Add(enter);
                trigger.triggers.Add(exit);
            }
        }

        /// <summary>탭/필터처럼 색이 바뀌는 버튼의 상태색을 함께 갱신합니다.</summary>
        public static void SetButtonColor(Button button, Color bgColor)
        {
            if (button == null) return;
            Image img = button.GetComponent<Image>();
            if (img != null) img.color = bgColor;
            ColorBlock colors = button.colors;
            colors.normalColor = bgColor;
            colors.highlightedColor = Color.Lerp(bgColor, Color.white, 0.28f);
            colors.pressedColor = Color.Lerp(bgColor, Gold, 0.55f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(bgColor.r * 0.55f,
                bgColor.g * 0.55f, bgColor.b * 0.55f, 0.75f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            // 금색(강조) 버튼은 어두운 글자가 읽힙니다.
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                float lum = bgColor.r * 0.3f + bgColor.g * 0.59f +
                            bgColor.b * 0.11f;
                label.color = lum > 0.45f
                    ? new Color(0.16f, 0.11f, 0.03f) : UiFactory.TextMain;
            }
        }
    }
}
