using System.Collections.Generic;
using UnityEngine;

namespace ThreeDragons.UI
{
    /// <summary>메뉴 아이콘 종류. 글자 메뉴 대신 그림이 메인이 되게 합니다.</summary>
    public enum MenuIcon
    {
        Save, Load, Recruit, NewOfficer, Diplomacy, Management, Log,
        Settings, Help, Title, Officers, Map, EndTurn, NewGame, Codex,
        Develop, Conscript, Search, Pacify, Cultivate, Commerce, Train,
        Security, Water, Slot, Market, Tavern, Spy, Travel, Roulette,
        Yabawi, Auto, Back, Close, Nation, War, Residence,
    }

    /// <summary>
    /// 코드로 그린 메뉴 아이콘 세트. 어두운 원형 메달리온 + 금테 위에
    /// 굵은 실루엣 그림을 얹어 작은 버튼 크기에서도 읽히게 합니다.
    /// 금색 강조 버튼 위에서도 메달리온이 대비를 만들어 줍니다.
    /// 텍스처는 종류별로 한 번만 만들어 캐시합니다.
    /// </summary>
    public static class MenuIcons
    {
        private const int S = 128;
        private static readonly Dictionary<MenuIcon, Sprite> Cache =
            new Dictionary<MenuIcon, Sprite>();

        private static readonly Color Ink = new Color(0.10f, 0.11f, 0.16f, 1f);
        private static readonly Color Gold = new Color(0.92f, 0.70f, 0.28f, 1f);
        private static readonly Color Cream = new Color(0.96f, 0.92f, 0.82f, 1f);
        private static readonly Color Red = new Color(0.78f, 0.26f, 0.20f, 1f);
        private static readonly Color Teal = new Color(0.35f, 0.75f, 0.68f, 1f);
        private static readonly Color Green = new Color(0.45f, 0.78f, 0.38f, 1f);
        private static readonly Color Blue = new Color(0.42f, 0.62f, 0.92f, 1f);

        public static Sprite Get(MenuIcon icon)
        {
            Sprite sprite;
            if (Cache.TryGetValue(icon, out sprite)) return sprite;
            var p = new Painter();
            // 메달리온: 어두운 원 + 금테 + 위쪽 광택
            p.Disc(0.5f, 0.5f, 0.48f, Gold);
            p.Disc(0.5f, 0.5f, 0.43f, Ink);
            p.Disc(0.38f, 0.72f, 0.20f, new Color(1f, 1f, 1f, 0.10f));
            Draw(p, icon);
            sprite = p.ToSprite();
            Cache[icon] = sprite;
            return sprite;
        }

        private static void Draw(Painter p, MenuIcon icon)
        {
            switch (icon)
            {
                case MenuIcon.Save: // 두루마리 + 인장
                    p.Rect(0.30f, 0.30f, 0.70f, 0.72f, Cream);
                    p.Disc(0.30f, 0.51f, 0.09f, Gold);
                    p.Disc(0.70f, 0.51f, 0.09f, Gold);
                    p.Rect(0.40f, 0.58f, 0.62f, 0.63f, Ink);
                    p.Rect(0.40f, 0.47f, 0.56f, 0.52f, Ink);
                    p.Disc(0.60f, 0.36f, 0.07f, Red);
                    break;
                case MenuIcon.Load: // 펼쳐진 두루마리 + 아래 화살표
                    p.Rect(0.24f, 0.38f, 0.76f, 0.74f, Cream);
                    p.Disc(0.24f, 0.56f, 0.08f, Gold);
                    p.Disc(0.76f, 0.56f, 0.08f, Gold);
                    p.Line(0.50f, 0.62f, 0.50f, 0.34f, 0.07f, Red);
                    p.Tri(0.38f, 0.40f, 0.62f, 0.40f, 0.50f, 0.24f, Red);
                    break;
                case MenuIcon.Recruit: // 깃발 + 인물
                    p.Line(0.34f, 0.20f, 0.34f, 0.82f, 0.055f, Cream);
                    p.Tri(0.34f, 0.82f, 0.34f, 0.58f, 0.74f, 0.70f, Red);
                    p.Disc(0.58f, 0.40f, 0.10f, Cream);
                    p.Disc(0.58f, 0.20f, 0.15f, Gold);
                    break;
                case MenuIcon.NewOfficer: // 인물 + 별
                    p.Disc(0.46f, 0.62f, 0.14f, Cream);
                    p.Disc(0.46f, 0.30f, 0.21f, Blue);
                    p.Star(0.72f, 0.72f, 0.15f, Gold);
                    break;
                case MenuIcon.Diplomacy: // 서신 봉투 + 인장
                    p.Rect(0.20f, 0.32f, 0.80f, 0.70f, Cream);
                    p.Tri(0.20f, 0.70f, 0.80f, 0.70f, 0.50f, 0.46f, Gold);
                    p.Disc(0.50f, 0.42f, 0.08f, Red);
                    break;
                case MenuIcon.Management: // 성
                    p.Rect(0.26f, 0.26f, 0.74f, 0.58f, Cream);
                    p.Rect(0.20f, 0.26f, 0.36f, 0.68f, Cream);
                    p.Rect(0.64f, 0.26f, 0.80f, 0.68f, Cream);
                    p.Tri(0.16f, 0.68f, 0.40f, 0.68f, 0.28f, 0.82f, Red);
                    p.Tri(0.60f, 0.68f, 0.84f, 0.68f, 0.72f, 0.82f, Red);
                    p.Rect(0.44f, 0.26f, 0.56f, 0.46f, Ink);
                    break;
                case MenuIcon.Log: // 책
                    p.Rect(0.28f, 0.24f, 0.72f, 0.78f, Blue);
                    p.Rect(0.34f, 0.30f, 0.66f, 0.72f, Cream);
                    p.Rect(0.40f, 0.60f, 0.60f, 0.65f, Ink);
                    p.Rect(0.40f, 0.48f, 0.60f, 0.53f, Ink);
                    p.Rect(0.40f, 0.36f, 0.54f, 0.41f, Ink);
                    break;
                case MenuIcon.Settings: // 톱니
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        p.Line(0.5f + Mathf.Cos(a) * 0.20f,
                            0.5f + Mathf.Sin(a) * 0.20f,
                            0.5f + Mathf.Cos(a) * 0.34f,
                            0.5f + Mathf.Sin(a) * 0.34f, 0.11f, Gold);
                    }
                    p.Disc(0.5f, 0.5f, 0.24f, Gold);
                    p.Disc(0.5f, 0.5f, 0.11f, Ink);
                    break;
                case MenuIcon.Help: // 물음표
                    p.Arc(0.5f, 0.62f, 0.17f, 0.085f, -0.4f, 3.6f, Cream);
                    p.Line(0.5f, 0.50f, 0.5f, 0.40f, 0.085f, Cream);
                    p.Disc(0.5f, 0.26f, 0.065f, Gold);
                    break;
                case MenuIcon.Title: // 집/본진
                    p.Tri(0.18f, 0.56f, 0.82f, 0.56f, 0.5f, 0.84f, Red);
                    p.Rect(0.30f, 0.24f, 0.70f, 0.56f, Cream);
                    p.Rect(0.44f, 0.24f, 0.56f, 0.44f, Ink);
                    break;
                case MenuIcon.Officers: // 투구
                    p.Disc(0.5f, 0.48f, 0.27f, Gold);
                    p.Rect(0.23f, 0.20f, 0.77f, 0.48f, Ink);
                    p.Rect(0.20f, 0.44f, 0.80f, 0.52f, Gold);
                    p.Line(0.5f, 0.75f, 0.5f, 0.88f, 0.06f, Red);
                    p.Disc(0.5f, 0.34f, 0.10f, Cream);
                    break;
                case MenuIcon.Map: // 접힌 지도 + 핀
                    p.Poly(new[] { 0.22f, 0.30f, 0.42f, 0.38f, 0.62f, 0.30f,
                        0.80f, 0.38f, 0.80f, 0.74f, 0.62f, 0.66f, 0.42f,
                        0.74f, 0.22f, 0.66f }, Cream);
                    p.Line(0.42f, 0.38f, 0.42f, 0.74f, 0.03f, Gold);
                    p.Line(0.62f, 0.30f, 0.62f, 0.66f, 0.03f, Gold);
                    p.Disc(0.58f, 0.62f, 0.09f, Red);
                    p.Tri(0.51f, 0.58f, 0.65f, 0.58f, 0.58f, 0.40f, Red);
                    break;
                case MenuIcon.EndTurn: // 해 + 화살표
                    p.Disc(0.42f, 0.58f, 0.17f, Gold);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f + 0.4f;
                        p.Line(0.42f + Mathf.Cos(a) * 0.21f,
                            0.58f + Mathf.Sin(a) * 0.21f,
                            0.42f + Mathf.Cos(a) * 0.29f,
                            0.58f + Mathf.Sin(a) * 0.29f, 0.045f, Gold);
                    }
                    p.Line(0.30f, 0.26f, 0.68f, 0.26f, 0.07f, Cream);
                    p.Tri(0.62f, 0.36f, 0.62f, 0.16f, 0.82f, 0.26f, Cream);
                    break;
                case MenuIcon.NewGame: // 검 + 방패
                    p.Line(0.30f, 0.24f, 0.72f, 0.76f, 0.09f, Cream);
                    p.Tri(0.62f, 0.84f, 0.84f, 0.62f, 0.72f, 0.76f, Cream);
                    p.Line(0.26f, 0.44f, 0.44f, 0.26f, 0.07f, Gold);
                    p.Disc(0.26f, 0.22f, 0.07f, Gold);
                    break;
                case MenuIcon.Codex: // 책 + 인물
                    p.Rect(0.24f, 0.22f, 0.76f, 0.80f, Red);
                    p.Rect(0.31f, 0.29f, 0.69f, 0.73f, Cream);
                    p.Disc(0.5f, 0.60f, 0.10f, Ink);
                    p.Disc(0.5f, 0.38f, 0.14f, Gold);
                    break;
                case MenuIcon.Develop: // 망치
                    p.Line(0.34f, 0.22f, 0.62f, 0.62f, 0.10f, Gold);
                    p.Rect(0.44f, 0.62f, 0.84f, 0.80f, Cream);
                    break;
                case MenuIcon.Conscript: // 창 + 방패
                    p.Line(0.34f, 0.18f, 0.34f, 0.72f, 0.06f, Gold);
                    p.Tri(0.26f, 0.70f, 0.42f, 0.70f, 0.34f, 0.88f, Cream);
                    p.Poly(new[] { 0.52f, 0.78f, 0.82f, 0.78f, 0.82f, 0.46f,
                        0.67f, 0.20f, 0.52f, 0.46f }, Blue);
                    p.Star(0.67f, 0.58f, 0.11f, Cream);
                    break;
                case MenuIcon.Search: // 돋보기
                    p.Ring(0.44f, 0.58f, 0.22f, 0.09f, Cream);
                    p.Line(0.60f, 0.42f, 0.80f, 0.22f, 0.11f, Gold);
                    break;
                case MenuIcon.Pacify: // 하트
                    p.Disc(0.38f, 0.62f, 0.16f, Red);
                    p.Disc(0.62f, 0.62f, 0.16f, Red);
                    p.Tri(0.24f, 0.60f, 0.76f, 0.60f, 0.5f, 0.20f, Red);
                    break;
                case MenuIcon.Cultivate: // 벼 이삭
                    p.Line(0.5f, 0.18f, 0.5f, 0.78f, 0.05f, Green);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 0.42f + i * 0.11f;
                        p.Line(0.5f, y, 0.32f, y + 0.10f, 0.075f, Gold);
                        p.Line(0.5f, y, 0.68f, y + 0.10f, 0.075f, Gold);
                    }
                    break;
                case MenuIcon.Commerce: // 엽전
                    p.Disc(0.5f, 0.5f, 0.30f, Gold);
                    p.Disc(0.5f, 0.5f, 0.24f, new Color(0.78f, 0.55f, 0.18f));
                    p.Rect(0.43f, 0.43f, 0.57f, 0.57f, Ink);
                    break;
                case MenuIcon.Train: // 군기
                    p.Line(0.36f, 0.18f, 0.36f, 0.84f, 0.055f, Cream);
                    p.Rect(0.36f, 0.56f, 0.78f, 0.82f, Red);
                    p.Star(0.57f, 0.69f, 0.11f, Cream);
                    break;
                case MenuIcon.Security: // 방패
                    p.Poly(new[] { 0.28f, 0.80f, 0.72f, 0.80f, 0.72f, 0.46f,
                        0.5f, 0.18f, 0.28f, 0.46f }, Teal);
                    p.Line(0.38f, 0.52f, 0.47f, 0.42f, 0.07f, Cream);
                    p.Line(0.47f, 0.42f, 0.64f, 0.66f, 0.07f, Cream);
                    break;
                case MenuIcon.Water: // 물결
                    for (int r = 0; r < 3; r++)
                    {
                        float y = 0.34f + r * 0.17f;
                        for (int i = 0; i < 16; i++)
                        {
                            float x0 = 0.22f + i * 0.035f;
                            float x1 = x0 + 0.035f;
                            p.Line(x0, y + Mathf.Sin(i * 0.9f) * 0.035f,
                                x1, y + Mathf.Sin((i + 1) * 0.9f) * 0.035f,
                                0.055f, r == 1 ? Teal : Blue);
                        }
                    }
                    break;
                case MenuIcon.Slot: // 슬롯 릴 + 레버
                    p.Rect(0.22f, 0.26f, 0.68f, 0.78f, Cream);
                    p.Rect(0.27f, 0.44f, 0.40f, 0.72f, Ink);
                    p.Rect(0.43f, 0.44f, 0.56f, 0.72f, Ink);
                    p.Star(0.335f, 0.58f, 0.055f, Gold);
                    p.Star(0.495f, 0.58f, 0.055f, Gold);
                    p.Line(0.78f, 0.36f, 0.78f, 0.68f, 0.05f, Cream);
                    p.Disc(0.78f, 0.74f, 0.09f, Red);
                    break;
                case MenuIcon.Market: // 저울
                    p.Line(0.5f, 0.24f, 0.5f, 0.78f, 0.055f, Cream);
                    p.Line(0.24f, 0.72f, 0.76f, 0.72f, 0.055f, Cream);
                    p.Tri(0.14f, 0.48f, 0.36f, 0.48f, 0.25f, 0.72f, Gold);
                    p.Tri(0.64f, 0.48f, 0.86f, 0.48f, 0.75f, 0.72f, Gold);
                    p.Rect(0.36f, 0.20f, 0.64f, 0.27f, Gold);
                    break;
                case MenuIcon.Tavern: // 술잔
                    p.Poly(new[] { 0.30f, 0.78f, 0.70f, 0.78f, 0.62f, 0.48f,
                        0.38f, 0.48f }, Gold);
                    p.Rect(0.32f, 0.70f, 0.68f, 0.78f, Cream);
                    p.Line(0.5f, 0.48f, 0.5f, 0.30f, 0.06f, Cream);
                    p.Rect(0.36f, 0.24f, 0.64f, 0.30f, Cream);
                    break;
                case MenuIcon.Spy: // 눈
                    p.Poly(new[] { 0.16f, 0.5f, 0.36f, 0.70f, 0.64f, 0.70f,
                        0.84f, 0.5f, 0.64f, 0.30f, 0.36f, 0.30f }, Cream);
                    p.Disc(0.5f, 0.5f, 0.15f, Blue);
                    p.Disc(0.5f, 0.5f, 0.07f, Ink);
                    break;
                case MenuIcon.Travel: // 길 + 이정표
                    p.Line(0.38f, 0.18f, 0.38f, 0.82f, 0.06f, Gold);
                    p.Poly(new[] { 0.38f, 0.82f, 0.72f, 0.82f, 0.82f, 0.74f,
                        0.72f, 0.66f, 0.38f, 0.66f }, Cream);
                    p.Poly(new[] { 0.38f, 0.60f, 0.20f, 0.60f, 0.14f, 0.52f,
                        0.20f, 0.44f, 0.38f, 0.44f }, Red);
                    break;
                case MenuIcon.Roulette: // 룰렛 휠
                    p.Disc(0.5f, 0.5f, 0.31f, Red);
                    p.Disc(0.5f, 0.5f, 0.23f, Cream);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        p.Line(0.5f, 0.5f, 0.5f + Mathf.Cos(a) * 0.23f,
                            0.5f + Mathf.Sin(a) * 0.23f, 0.04f, Ink);
                    }
                    p.Disc(0.5f, 0.5f, 0.08f, Gold);
                    p.Disc(0.72f, 0.72f, 0.06f, Cream);
                    break;
                case MenuIcon.Yabawi: // 엎어진 잔
                    p.Poly(new[] { 0.28f, 0.30f, 0.72f, 0.30f, 0.62f, 0.72f,
                        0.38f, 0.72f }, Blue);
                    p.Rect(0.34f, 0.60f, 0.66f, 0.68f, Gold);
                    p.Disc(0.5f, 0.80f, 0.07f, Gold);
                    break;
                case MenuIcon.Auto: // 톱니 + 인물
                    p.Disc(0.42f, 0.60f, 0.12f, Cream);
                    p.Disc(0.42f, 0.34f, 0.17f, Teal);
                    p.Ring(0.68f, 0.68f, 0.13f, 0.07f, Gold);
                    p.Disc(0.68f, 0.68f, 0.045f, Gold);
                    break;
                case MenuIcon.Back: // 뒤로 화살표
                    p.Line(0.72f, 0.5f, 0.34f, 0.5f, 0.09f, Cream);
                    p.Tri(0.42f, 0.68f, 0.42f, 0.32f, 0.20f, 0.5f, Gold);
                    break;
                case MenuIcon.Close: // X
                    p.Line(0.32f, 0.32f, 0.68f, 0.68f, 0.10f, Red);
                    p.Line(0.68f, 0.32f, 0.32f, 0.68f, 0.10f, Red);
                    break;
                case MenuIcon.Nation: // 궁궐 지붕 + 기둥 (국가)
                    p.Poly(new[] { 0.16f, 0.66f, 0.5f, 0.86f, 0.84f, 0.66f,
                        0.74f, 0.60f, 0.26f, 0.60f }, Gold);
                    p.Rect(0.28f, 0.30f, 0.36f, 0.60f, Cream);
                    p.Rect(0.46f, 0.30f, 0.54f, 0.60f, Cream);
                    p.Rect(0.64f, 0.30f, 0.72f, 0.60f, Cream);
                    p.Rect(0.22f, 0.20f, 0.78f, 0.30f, Red);
                    break;
                case MenuIcon.Residence: // 자택 지붕 + 등불 + 하트
                    p.Tri(0.14f, 0.58f, 0.86f, 0.58f, 0.50f, 0.86f, Red);
                    p.Rect(0.26f, 0.22f, 0.74f, 0.58f, Cream);
                    p.Rect(0.43f, 0.22f, 0.57f, 0.42f, Ink);
                    p.Disc(0.50f, 0.50f, 0.09f, Gold);
                    p.Disc(0.72f, 0.72f, 0.07f, Red);
                    break;
                case MenuIcon.War: // 교차한 검 두 자루
                    p.Line(0.28f, 0.24f, 0.70f, 0.76f, 0.09f, Cream);
                    p.Tri(0.60f, 0.84f, 0.82f, 0.62f, 0.70f, 0.76f, Cream);
                    p.Line(0.72f, 0.24f, 0.30f, 0.76f, 0.09f, Gold);
                    p.Tri(0.40f, 0.84f, 0.18f, 0.62f, 0.30f, 0.76f, Gold);
                    p.Disc(0.26f, 0.20f, 0.07f, Red);
                    p.Disc(0.74f, 0.20f, 0.07f, Red);
                    break;
            }
        }

        /// <summary>정규화 좌표(0~1, y 위쪽) 픽셀 페인터.</summary>
        private class Painter
        {
            private readonly Color[] _px = new Color[S * S];

            public Sprite ToSprite()
            {
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
                tex.SetPixels(_px);
                tex.Apply();
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                return Sprite.Create(tex, new Rect(0, 0, S, S),
                    new Vector2(0.5f, 0.5f), 100f);
            }

            private void Blend(int x, int y, Color c)
            {
                if (x < 0 || y < 0 || x >= S || y >= S) return;
                int i = y * S + x;
                Color dst = _px[i];
                float a = c.a + dst.a * (1f - c.a);
                if (a <= 0f) { _px[i] = Color.clear; return; }
                _px[i] = new Color(
                    (c.r * c.a + dst.r * dst.a * (1f - c.a)) / a,
                    (c.g * c.a + dst.g * dst.a * (1f - c.a)) / a,
                    (c.b * c.a + dst.b * dst.a * (1f - c.a)) / a, a);
            }

            private void Each(System.Func<float, float, bool> inside, Color c)
            {
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S;
                    float v = (y + 0.5f) / S;
                    if (inside(u, v)) Blend(x, y, c);
                }
            }

            public void Disc(float cx, float cy, float r, Color c)
            {
                Each((u, v) =>
                {
                    float dx = u - cx, dy = v - cy;
                    return dx * dx + dy * dy <= r * r;
                }, c);
            }

            public void Ring(float cx, float cy, float r, float w, Color c)
            {
                Each((u, v) =>
                {
                    float d = Mathf.Sqrt((u - cx) * (u - cx) +
                                         (v - cy) * (v - cy));
                    return Mathf.Abs(d - r) <= w * 0.5f;
                }, c);
            }

            public void Arc(float cx, float cy, float r, float w,
                float from, float to, Color c)
            {
                Each((u, v) =>
                {
                    float dx = u - cx, dy = v - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (Mathf.Abs(d - r) > w * 0.5f) return false;
                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += Mathf.PI * 2f;
                    float f = from < 0f ? from + Mathf.PI * 2f : from;
                    return f <= to ? ang >= f && ang <= to
                        : ang >= f || ang <= to;
                }, c);
            }

            public void Rect(float x0, float y0, float x1, float y1, Color c)
            {
                Each((u, v) => u >= x0 && u <= x1 && v >= y0 && v <= y1, c);
            }

            public void Line(float x0, float y0, float x1, float y1,
                float w, Color c)
            {
                Each((u, v) =>
                {
                    float dx = x1 - x0, dy = y1 - y0;
                    float len2 = dx * dx + dy * dy;
                    float t = len2 <= 0f ? 0f
                        : Mathf.Clamp01(((u - x0) * dx + (v - y0) * dy) / len2);
                    float px = x0 + dx * t - u, py = y0 + dy * t - v;
                    return px * px + py * py <= w * w * 0.25f;
                }, c);
            }

            public void Tri(float ax, float ay, float bx, float by,
                float cx, float cy, Color c)
            {
                Poly(new[] { ax, ay, bx, by, cx, cy }, c);
            }

            public void Poly(float[] pts, Color c)
            {
                Each((u, v) =>
                {
                    bool inside = false;
                    int n = pts.Length / 2;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                    {
                        float xi = pts[i * 2], yi = pts[i * 2 + 1];
                        float xj = pts[j * 2], yj = pts[j * 2 + 1];
                        if ((yi > v) != (yj > v) &&
                            u < (xj - xi) * (v - yi) / (yj - yi) + xi)
                            inside = !inside;
                    }
                    return inside;
                }, c);
            }

            public void Star(float cx, float cy, float r, Color c)
            {
                var pts = new float[20];
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                    float rad = i % 2 == 0 ? r : r * 0.45f;
                    pts[i * 2] = cx + Mathf.Cos(a) * rad;
                    pts[i * 2 + 1] = cy + Mathf.Sin(a) * rad;
                }
                Poly(pts, c);
            }
        }
    }
}
