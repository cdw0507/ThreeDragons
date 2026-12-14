using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 장수 초상화 제공자 인터페이스.
    /// 실제 그림이 준비되면 이 인터페이스를 구현한 제공자로 교체하면 됩니다.
    /// 기본 제공자는 상용 에셋 폴더의 그림을 먼저 찾고, 없으면 절차적 초상화를 씁니다.
    /// </summary>
    public interface IOfficerPortraitProvider
    {
        /// <summary>parent 아래에 초상화를 만들어 붙입니다. 성공하면 true.</summary>
        bool TryCreate(Transform parent, Officer officer, float size,
            out OfficerPortraitView view);
    }

    /// <summary>
    /// 상용 에셋 폴더에서 초상화를 찾는 제공자.
    /// Assets/Resources/Commercial/Portraits/{장수 id}.png (예: cao_cao.png)
    /// 현재 그림은 저장소에 포함되어 있고, 유료 분리 시점에 다시 분리합니다.
    /// </summary>
    public class CommercialPortraitProvider : IOfficerPortraitProvider
    {
        public bool TryCreate(Transform parent, Officer officer, float size,
            out OfficerPortraitView view)
        {
            view = null;
            if (officer == null || string.IsNullOrEmpty(officer.id)) return false;
            Sprite sprite = ArtLoader.LoadSprite(
                "Commercial/Portraits/" + officer.id);
            if (sprite == null) return false;
            view = OfficerPortraitView.Create(parent, size);
            view.SetSprite(sprite);
            return true;
        }
    }

    /// <summary>
    /// 그림 없이 만드는 절차적 초상화: 세력 색 배경 + 이름 첫 글자 + 능력치 등급.
    /// </summary>
    public class ProceduralPortraitProvider : IOfficerPortraitProvider
    {
        public bool TryCreate(Transform parent, Officer officer, float size,
            out OfficerPortraitView view)
        {
            view = OfficerPortraitView.Create(parent, size);
            view.SetOfficer(officer, null);
            return true;
        }
    }

    public static class OfficerPortraits
    {
        // 교체 지점: 실제 그림 제공자를 앞에 두면 그쪽이 우선합니다.
        private static readonly IOfficerPortraitProvider[] Providers =
        {
            new CommercialPortraitProvider(),
            new ProceduralPortraitProvider(),
        };

        public static OfficerPortraitView Create(Transform parent, Officer officer,
            float size)
        {
            OfficerPortraitView view;
            foreach (IOfficerPortraitProvider p in Providers)
                if (p.TryCreate(parent, officer, size, out view))
                    return view;
            view = OfficerPortraitView.Create(parent, size);
            view.SetOfficer(officer, null);
            return view;
        }

        /// <summary>최고 능력치 기준 등급.</summary>
        public static string GradeOf(Officer officer)
        {
            int best = BestStat(officer);
            if (best >= 95) return "S";
            if (best >= 90) return "A";
            if (best >= 80) return "B";
            if (best >= 70) return "C";
            return "D";
        }

        public static int BestStat(Officer officer)
        {
            if (officer == null || officer.stats == null) return 0;
            OfficerStats s = officer.stats;
            return Mathf.Max(s.leadership,
                Mathf.Max(s.might,
                    Mathf.Max(s.intelligence, Mathf.Max(s.politics, s.charm))));
        }

        /// <summary>officers.json의 세력 값 기준 대표 색상.</summary>
        public static Color FactionColorOf(string faction)
        {
            switch (faction)
            {
                case "Wei": return new Color(0.20f, 0.35f, 0.75f);
                case "Shu": return new Color(0.20f, 0.60f, 0.30f);
                case "Wu": return new Color(0.75f, 0.25f, 0.20f);
                case "Han": return new Color(0.55f, 0.45f, 0.20f);
                case "Jin": return new Color(0.45f, 0.30f, 0.60f);
                case "DongZhuo": return new Color(0.48f, 0.12f, 0.12f);
                case "YuanShao": return new Color(0.79f, 0.64f, 0.15f);
                case "YuanShu": return new Color(0.65f, 0.45f, 0.15f);
                case "LuBu": return new Color(0.55f, 0.20f, 0.35f);
                case "LiuBiao": return new Color(0.30f, 0.55f, 0.55f);
                case "YellowScarves": return new Color(0.85f, 0.75f, 0.20f);
                default: return new Color(0.38f, 0.38f, 0.42f);
            }
        }
    }

    /// <summary>
    /// 초상화 한 개. 목록 풀링에서 재사용할 수 있게 SetOfficer로 내용만 바꿉니다.
    /// </summary>
    public class OfficerPortraitView : MonoBehaviour
    {
        private Image _bg;
        private Image _border;
        private Image _spriteImage;
        private Text _initial;
        private Text _grade;
        private float _size;

        public static OfficerPortraitView Create(Transform parent, float size)
        {
            GameObject go = new GameObject("Portrait", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            OfficerPortraitView view = go.AddComponent<OfficerPortraitView>();
            view.Build(size);
            return view;
        }

        private void Build(float size)
        {
            _size = size;
            _border = gameObject.AddComponent<Image>();
            _border.color = UiFactory.Accent;
            _border.raycastTarget = false;

            RectTransform inner = UiFactory.CreatePanel(transform, "Inner",
                new Color(0.38f, 0.38f, 0.42f));
            UiFactory.Stretch(inner);
            float pad = Mathf.Max(2f, size * 0.06f);
            inner.offsetMin = new Vector2(pad, pad);
            inner.offsetMax = new Vector2(-pad, -pad);
            _bg = inner.GetComponent<Image>();
            _bg.raycastTarget = false;

            _spriteImage = UiFactory.CreatePanel(inner, "Sprite", Color.white)
                .GetComponent<Image>();
            UiFactory.Stretch(_spriteImage.rectTransform);
            _spriteImage.raycastTarget = false;
            _spriteImage.gameObject.SetActive(false);

            _initial = UiFactory.CreateText(inner, "Initial", "?",
                Mathf.RoundToInt(size * 0.52f), Color.white, TextAnchor.MiddleCenter);
            UiFactory.Stretch(_initial.rectTransform);
            _initial.raycastTarget = false;
            Shadow shadow = _initial.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
            shadow.effectDistance = new Vector2(1f, -1f);

            // 등급 배지 (오른쪽 아래)
            RectTransform badge = UiFactory.CreatePanel(transform, "GradeBadge",
                new Color(0.10f, 0.10f, 0.12f, 0.9f));
            float badgeSize = Mathf.Max(14f, size * 0.34f);
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 0f);
            badge.pivot = new Vector2(1f, 0f);
            badge.anchoredPosition = Vector2.zero;
            badge.sizeDelta = new Vector2(badgeSize, badgeSize);
            badge.GetComponent<Image>().raycastTarget = false;
            _grade = UiFactory.CreateText(badge, "Grade", "D",
                Mathf.RoundToInt(badgeSize * 0.8f), UiFactory.Accent,
                TextAnchor.MiddleCenter);
            UiFactory.Stretch(_grade.rectTransform);
            _grade.raycastTarget = false;
        }

        /// <summary>factionColor가 있으면 그 색(시나리오 세력 색)을 배경으로 씁니다.</summary>
        public void SetOfficer(Officer officer, Color? factionColor)
        {
            if (_bg == null || _initial == null || _grade == null ||
                _spriteImage == null || _border == null) return;
            HasSprite = false;
            _spriteImage.gameObject.SetActive(false);
            _initial.gameObject.SetActive(true);
            if (officer == null)
            {
                _initial.text = "?";
                _grade.text = "-";
                _bg.color = new Color(0.30f, 0.30f, 0.33f);
                return;
            }
            Color baseColor = factionColor.HasValue
                ? factionColor.Value
                : OfficerPortraits.FactionColorOf(officer.faction);
            _bg.color = Color.Lerp(baseColor, Color.black, 0.25f);
            string name = !string.IsNullOrEmpty(officer.name_ko)
                ? officer.name_ko : officer.name_en;
            _initial.text = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1);
            _grade.text = OfficerPortraits.GradeOf(officer);
            _border.color = _grade.text == "S" || _grade.text == "A"
                ? UiFactory.Accent
                : new Color(0.55f, 0.55f, 0.58f);
        }

        public void SetSprite(Sprite sprite)
        {
            if (_initial == null || _spriteImage == null) return;
            HasSprite = true;
            _initial.gameObject.SetActive(false);
            _spriteImage.gameObject.SetActive(true);
            _spriteImage.sprite = sprite;
            _spriteImage.preserveAspect = true;
        }

        public bool HasSprite { get; private set; }
        public RectTransform Rect { get { return GetComponent<RectTransform>(); } }
        public float Size { get { return _size; } }
    }

    /// <summary>
    /// 일반 여성 랜덤 얼굴 절차적 초상화. FaceSeed로 얼굴형/피부톤/
    /// 머리 모양·색/눈/볼터치/장식을 조합해 같은 시드면 같은 얼굴을
    /// 재현합니다. 이미지 생성 없이 코드 도형(원/패널)만 씁니다.
    /// </summary>
    public class CommonWomanPortraitView : MonoBehaviour
    {
        public static CommonWomanPortraitView Create(Transform parent,
            float size, CommonWomanProfile profile)
        {
            GameObject go = new GameObject("CommonWomanPortrait",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            CommonWomanPortraitView view =
                go.AddComponent<CommonWomanPortraitView>();
            view.Build(size, profile);
            return view;
        }

        private void Build(float size, CommonWomanProfile profile)
        {
            int seed = profile != null && profile.FaceSeed != 0
                ? profile.FaceSeed : 12345;
            var rng = new System.Random(seed);
            Color[] bgColors =
            {
                new Color(0.35f, 0.22f, 0.28f),
                new Color(0.22f, 0.30f, 0.38f),
                new Color(0.30f, 0.35f, 0.24f),
                new Color(0.38f, 0.30f, 0.20f),
                new Color(0.28f, 0.24f, 0.40f),
            };
            Color[] skinTones =
            {
                new Color(0.96f, 0.80f, 0.66f),
                new Color(0.93f, 0.74f, 0.58f),
                new Color(0.98f, 0.85f, 0.72f),
                new Color(0.88f, 0.68f, 0.52f),
            };
            Color[] hairColors =
            {
                new Color(0.08f, 0.06f, 0.06f),
                new Color(0.16f, 0.10f, 0.07f),
                new Color(0.25f, 0.16f, 0.10f),
                new Color(0.35f, 0.35f, 0.38f),
            };
            Color[] robeColors =
            {
                new Color(0.62f, 0.30f, 0.36f),
                new Color(0.30f, 0.45f, 0.55f),
                new Color(0.40f, 0.55f, 0.38f),
                new Color(0.70f, 0.52f, 0.28f),
                new Color(0.50f, 0.36f, 0.58f),
                new Color(0.55f, 0.48f, 0.42f),
            };
            Color skin = skinTones[rng.Next(skinTones.Length)];
            Color hair = hairColors[rng.Next(hairColors.Length)];
            float faceW = size * (0.52f + rng.Next(4) * 0.045f);
            float faceH = size * (0.62f + rng.Next(4) * 0.04f);
            int hairStyle = rng.Next(3); // 0 쪽머리 1 긴머리 2 양갈래
            int ornament = rng.Next(4);  // 0 없음 1 비녀 2 꽃 3 머리띠
            float eyeGap = faceW * (0.30f + rng.Next(3) * 0.04f);
            bool blush = rng.Next(100) < 60;
            bool mole = rng.Next(100) < 25;

            RectTransform root = GetComponent<RectTransform>();
            Image bg = gameObject.AddComponent<Image>();
            bg.color = bgColors[rng.Next(bgColors.Length)];
            bg.raycastTarget = false;

            // 옷깃(어깨)
            Panel(root, "Robe", robeColors[rng.Next(robeColors.Length)],
                0f, -size * 0.38f, size * 0.92f, size * 0.42f, false);
            Panel(root, "Collar", Color.Lerp(skin, Color.white, 0.35f),
                0f, -size * 0.24f, size * 0.30f, size * 0.18f, true);

            // 긴머리/양갈래는 얼굴 뒤에 먼저
            if (hairStyle == 1)
                Panel(root, "HairBack", hair, 0f, -size * 0.05f,
                    faceW * 1.45f, size * 0.95f, true);
            else if (hairStyle == 2)
            {
                Panel(root, "HairL", hair, -faceW * 0.62f,
                    -size * 0.18f, faceW * 0.42f, size * 0.62f, true);
                Panel(root, "HairR", hair, faceW * 0.62f,
                    -size * 0.18f, faceW * 0.42f, size * 0.62f, true);
            }

            // 얼굴
            Panel(root, "Face", skin, 0f, size * 0.08f, faceW, faceH,
                true);
            // 앞머리
            Panel(root, "HairTop", hair, 0f,
                size * 0.08f + faceH * 0.40f, faceW * 1.04f,
                faceH * 0.34f, true);
            if (hairStyle == 0)
                Panel(root, "Bun", hair, 0f,
                    size * 0.08f + faceH * 0.62f, faceW * 0.42f,
                    faceW * 0.42f, true);

            // 눈썹/눈/코/입
            float eyeY = size * 0.14f;
            Panel(root, "BrowL", hair, -eyeGap, eyeY + size * 0.055f,
                size * 0.11f, size * 0.018f, false);
            Panel(root, "BrowR", hair, eyeGap, eyeY + size * 0.055f,
                size * 0.11f, size * 0.018f, false);
            Panel(root, "EyeL", new Color(0.08f, 0.06f, 0.06f),
                -eyeGap, eyeY, size * 0.045f, size * 0.06f, true);
            Panel(root, "EyeR", new Color(0.08f, 0.06f, 0.06f),
                eyeGap, eyeY, size * 0.045f, size * 0.06f, true);
            Panel(root, "Nose", Color.Lerp(skin, Color.black, 0.18f),
                0f, size * 0.045f, size * 0.03f, size * 0.07f, true);
            Panel(root, "Mouth", new Color(0.72f, 0.32f, 0.34f),
                0f, -size * 0.035f, size * (0.10f + rng.Next(3) * 0.02f),
                size * 0.028f, true);
            if (blush)
            {
                Color blushColor = new Color(0.95f, 0.55f, 0.55f, 0.45f);
                Panel(root, "BlushL", blushColor, -faceW * 0.34f,
                    size * 0.02f, size * 0.13f, size * 0.07f, true);
                Panel(root, "BlushR", blushColor, faceW * 0.34f,
                    size * 0.02f, size * 0.13f, size * 0.07f, true);
            }
            if (mole)
                Panel(root, "Mole", new Color(0.15f, 0.10f, 0.08f),
                    faceW * 0.28f, -size * 0.005f, size * 0.022f,
                    size * 0.022f, true);

            // 장식
            if (ornament == 1)
                Panel(root, "Hairpin", UiFactory.Accent, faceW * 0.42f,
                    size * 0.08f + faceH * 0.58f, size * 0.30f,
                    size * 0.03f, false);
            else if (ornament == 2)
                Panel(root, "Flower", new Color(0.92f, 0.45f, 0.55f),
                    -faceW * 0.48f, size * 0.08f + faceH * 0.42f,
                    size * 0.14f, size * 0.14f, true);
            else if (ornament == 3)
                Panel(root, "Headband", UiFactory.Accent, 0f,
                    size * 0.08f + faceH * 0.50f, faceW * 1.02f,
                    size * 0.045f, false);
        }

        private static void Panel(RectTransform parent, string name,
            Color color, float x, float y, float w, float h, bool circle)
        {
            RectTransform rt = UiFactory.CreatePanel(parent, name, color);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            Image img = rt.GetComponent<Image>();
            img.raycastTarget = false;
            if (circle) img.sprite = UiFactory.CircleSprite();
        }
    }
}
