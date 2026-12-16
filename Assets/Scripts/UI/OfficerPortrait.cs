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
            Sprite sprite = !string.IsNullOrEmpty(officer.portrait_id)
                ? ArtLoader.LoadSprite(
                    "Commercial/VirtualPortraits/" + officer.portrait_id)
                : ArtLoader.LoadSprite(
                    "Commercial/Portraits/" + officer.id);
            if (sprite == null) return false;
            view = OfficerPortraitView.Create(parent, size);
            // 등급 배지·테두리 색을 먼저 맞추고 그림을 얹습니다.
            view.SetOfficer(officer, null);
            view.SetSprite(sprite);
            return true;
        }
    }

    /// <summary>
    /// 그림 없이 만드는 절차적 초상화: 세력 색 배경 + 얼굴 실루엣 + 능력치 등급.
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
        private CommonWomanPortraitView _householdFace;
        private Image _bg;
        private Image _border;
        private Image _spriteImage;
        private Text _initial;
        private Text _grade;
        private float _size;
        // 생성 초상화가 없을 때 쓰는 얼굴 실루엣 부품들
        private RectTransform _silhouette;
        private Image _robe;
        private Image _collar;
        private Image _hairBack;
        private Image _face;
        private Image _hairTop;
        private Image _topknot;
        private Image _beard;
        private Image _helmet;
        private Image _ornament;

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

            BuildSilhouette(inner, size);

            _initial = UiFactory.CreateText(inner, "Initial", "?",
                Mathf.RoundToInt(size * 0.52f), Color.white, TextAnchor.MiddleCenter);
            UiFactory.Stretch(_initial.rectTransform);
            _initial.raycastTarget = false;
            Shadow shadow = _initial.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
            shadow.effectDistance = new Vector2(1f, -1f);
            _initial.gameObject.SetActive(false);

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

        private Image Part(Transform parent, string name, Color color,
            float x, float y, float w, float h, bool circle)
        {
            RectTransform rt = UiFactory.CreatePanel(parent, name, color);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            Image img = rt.GetComponent<Image>();
            img.raycastTarget = false;
            if (circle) img.sprite = UiFactory.CircleSprite();
            return img;
        }

        /// <summary>
        /// 생성 초상화가 없는 장수용 얼굴 실루엣.
        /// 첫 글자 상자 대신 흉상(얼굴·머리·옷깃)이 보이게 코드 도형으로 그립니다.
        /// 색·장식은 SetOfficer에서 장수 id 해시로 바꿉니다.
        /// </summary>
        private void BuildSilhouette(RectTransform inner, float size)
        {
            GameObject go = new GameObject("Silhouette",
                typeof(RectTransform));
            go.transform.SetParent(inner, false);
            _silhouette = go.GetComponent<RectTransform>();
            UiFactory.Stretch(_silhouette);
            float s = size;
            Color skin = new Color(0.90f, 0.72f, 0.56f);
            Color hair = new Color(0.10f, 0.08f, 0.07f);
            // 어깨/옷깃
            _robe = Part(_silhouette, "Robe",
                new Color(0.35f, 0.35f, 0.40f),
                0f, -s * 0.40f, s * 0.96f, s * 0.44f, true);
            _collar = Part(_silhouette, "Collar",
                new Color(0.85f, 0.80f, 0.70f),
                0f, -s * 0.26f, s * 0.34f, s * 0.20f, true);
            // 긴 머리(여성/문관)는 얼굴 뒤
            _hairBack = Part(_silhouette, "HairBack", hair,
                0f, -s * 0.02f, s * 0.66f, s * 0.92f, true);
            // 얼굴
            _face = Part(_silhouette, "Face", skin,
                0f, s * 0.10f, s * 0.46f, s * 0.58f, true);
            // 수염(연장자/무장 일부)
            _beard = Part(_silhouette, "Beard", hair,
                0f, -s * 0.14f, s * 0.34f, s * 0.34f, true);
            // 앞머리
            _hairTop = Part(_silhouette, "HairTop", hair,
                0f, s * 0.34f, s * 0.50f, s * 0.22f, true);
            // 상투/쪽머리
            _topknot = Part(_silhouette, "Topknot", hair,
                0f, s * 0.47f, s * 0.20f, s * 0.20f, true);
            // 투구(무력 높은 장수)
            _helmet = Part(_silhouette, "Helmet",
                new Color(0.55f, 0.48f, 0.35f),
                0f, s * 0.36f, s * 0.58f, s * 0.30f, true);
            // 비녀/장식(여성)
            _ornament = Part(_silhouette, "Ornament", UiFactory.Accent,
                s * 0.20f, s * 0.46f, s * 0.30f, s * 0.045f, false);
            // 눈썹/눈/입 — 작은 크기에서도 얼굴로 읽히게
            Color dark = new Color(0.10f, 0.08f, 0.08f);
            Part(_silhouette, "BrowL", dark, -s * 0.11f, s * 0.17f,
                s * 0.11f, s * 0.022f, false);
            Part(_silhouette, "BrowR", dark, s * 0.11f, s * 0.17f,
                s * 0.11f, s * 0.022f, false);
            Part(_silhouette, "EyeL", dark, -s * 0.11f, s * 0.115f,
                s * 0.045f, s * 0.055f, true);
            Part(_silhouette, "EyeR", dark, s * 0.11f, s * 0.115f,
                s * 0.045f, s * 0.055f, true);
            Part(_silhouette, "Mouth",
                new Color(0.55f, 0.30f, 0.28f), 0f, -s * 0.055f,
                s * 0.11f, s * 0.028f, true);
        }

        private static int StableHash(string text)
        {
            int hash = 5381;
            if (text != null)
                foreach (char c in text) hash = hash * 33 + c;
            return hash & 0x7fffffff;
        }

        private void ConfigureSilhouette(Officer officer, Color baseColor)
        {
            if (_silhouette == null) return;
            _silhouette.gameObject.SetActive(officer != null);
            if (officer == null) return;
            int hash = StableHash(officer.id);
            bool female = MarriageSystem.IsFemaleOfficer(officer.id);
            int might = officer.stats != null ? officer.stats.might : 0;
            int intel = officer.stats != null
                ? officer.stats.intelligence : 0;
            Color[] skins =
            {
                new Color(0.94f, 0.76f, 0.60f),
                new Color(0.90f, 0.70f, 0.54f),
                new Color(0.96f, 0.82f, 0.68f),
                new Color(0.84f, 0.64f, 0.48f),
            };
            Color[] hairs =
            {
                new Color(0.09f, 0.07f, 0.07f),
                new Color(0.16f, 0.11f, 0.08f),
                new Color(0.24f, 0.17f, 0.11f),
                new Color(0.42f, 0.42f, 0.45f), // 백발(일부)
            };
            Color skin = skins[hash % skins.Length];
            // 백발은 해시 일부만 (연장자 느낌)
            Color hair = hash % 7 == 0 ? hairs[3] : hairs[hash % 3];
            _face.color = skin;
            _hairBack.color = hair;
            _hairTop.color = hair;
            _topknot.color = hair;
            _beard.color = hair;
            // 옷은 세력 색을 어둡게, 깃은 밝게
            _robe.color = Color.Lerp(baseColor, Color.black, 0.35f);
            _collar.color = Color.Lerp(baseColor, Color.white, 0.55f);
            // 여성: 긴 머리 + 쪽머리 + 비녀, 수염·투구 없음
            // 무장(무력 85+): 투구, 문관(지력 85+): 긴 머리 없이 상투
            _hairBack.gameObject.SetActive(female);
            _ornament.gameObject.SetActive(female);
            _helmet.gameObject.SetActive(!female && might >= 85);
            _hairTop.gameObject.SetActive(female || might < 85);
            _topknot.gameObject.SetActive(female || might < 85);
            // 수염: 남성 중 해시 절반 정도, 지력형은 적게
            _beard.gameObject.SetActive(!female &&
                (hash % 2 == 0 || (might >= 80 && hash % 3 != 0)) &&
                intel < 92);
            if (_helmet.gameObject.activeSelf)
                _helmet.color = Color.Lerp(baseColor,
                    new Color(0.65f, 0.58f, 0.40f), 0.55f);
        }

        /// <summary>factionColor가 있으면 그 색(시나리오 세력 색)을 배경으로 씁니다.</summary>
        public void SetOfficer(Officer officer, Color? factionColor)
        {
            if (_bg == null || _initial == null || _grade == null ||
                _spriteImage == null || _border == null) return;
            if (_householdFace != null)
            {
                Destroy(_householdFace.gameObject);
                _householdFace=null;
            }
            if (officer != null && officer.household_seed != 0)
            {
                _householdFace=CommonWomanPortraitView.Create(_bg.transform,_size*.88f,
                    new CommonWomanProfile { FaceSeed=officer.household_seed,
                        Charm=officer.stats.charm, Intelligence=officer.stats.intelligence,
                        Politics=officer.stats.politics, Housekeeping=officer.housekeeping });
                _grade.text=OfficerPortraits.GradeOf(officer);
                HasSprite=true;
                return;
            }
            HasSprite = false;
            _spriteImage.gameObject.SetActive(false);
            // 첫 글자 상자 대신 얼굴 실루엣을 보여줍니다.
            _initial.gameObject.SetActive(false);
            if (officer == null)
            {
                _initial.text = "?";
                _initial.gameObject.SetActive(true);
                if (_silhouette != null)
                    _silhouette.gameObject.SetActive(false);
                _grade.text = "-";
                _bg.color = new Color(0.30f, 0.30f, 0.33f);
                return;
            }
            Color baseColor = factionColor.HasValue
                ? factionColor.Value
                : OfficerPortraits.FactionColorOf(officer.faction);
            _bg.color = Color.Lerp(baseColor, Color.black, 0.25f);
            ConfigureSilhouette(officer, baseColor);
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
            if (_silhouette != null)
                _silhouette.gameObject.SetActive(false);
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

        // 생성된 가족 여성 초상화 세트. FaceSeed로 골라 같은 인물은
        // 항상 같은 얼굴을 씁니다. 파일이 없으면 절차적 얼굴로 폴백.
        // 담보 일반인 딸/처·가족 여성은 가상 여성 초상화 120종 풀 사용
        private static string[] FamilyPortraitIds
        {
            get
            {
                var ids = new string[120];
                for (int i = 0; i < 120; i++)
                    ids[i] = "female_" + (i + 1).ToString("00");
                return ids;
            }
        }

        private void Build(float size, CommonWomanProfile profile)
        {
            int seed = profile != null && profile.FaceSeed != 0
                ? profile.FaceSeed : 12345;
            string familyId = FamilyPortraitIds[
                ((seed % FamilyPortraitIds.Length)
                    + FamilyPortraitIds.Length)
                    % FamilyPortraitIds.Length];
            // 주점 인물은 60장 공용 풀 대신 도시 고유 시드로 그린다.
            if(seed>TavernAccount.StaffSeed && seed<=TavernAccount.StaffSeed+120)
                familyId="female_"+(seed-TavernAccount.StaffSeed).ToString("00");
            Sprite familySprite = seed >= 1800000000 && seed < 1910000000
                ? null : ArtLoader.LoadSprite(
                "Commercial/VirtualPortraits/" + familyId)
                ?? ArtLoader.LoadSprite(
                    "Commercial/Portraits/family_wife_1");
            if (familySprite != null)
            {
                Image frameImg = gameObject.AddComponent<Image>();
                frameImg.color = UiFactory.Accent;
                frameImg.raycastTarget = false;
                RectTransform innerRt = UiFactory.CreatePanel(
                    GetComponent<RectTransform>(), "FamilyFace",
                    Color.white);
                UiFactory.Stretch(innerRt);
                float fpad = Mathf.Max(3f, size * 0.035f);
                innerRt.offsetMin = new Vector2(fpad, fpad);
                innerRt.offsetMax = new Vector2(-fpad, -fpad);
                Image faceImg = innerRt.GetComponent<Image>();
                faceImg.sprite = familySprite;
                faceImg.preserveAspect = true;
                faceImg.raycastTarget = false;
                return;
            }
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
            // 금테 프레임: 바깥은 금색, 안쪽 패널에 얼굴을 그립니다.
            Image frame = gameObject.AddComponent<Image>();
            frame.color = UiFactory.Accent;
            frame.raycastTarget = false;
            RectTransform inner = UiFactory.CreatePanel(root,
                "Inner", bgColors[rng.Next(bgColors.Length)]);
            UiFactory.Stretch(inner);
            float pad = Mathf.Max(3f, size * 0.035f);
            inner.offsetMin = new Vector2(pad, pad);
            inner.offsetMax = new Vector2(-pad, -pad);
            inner.GetComponent<Image>().raycastTarget = false;
            root = inner;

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
