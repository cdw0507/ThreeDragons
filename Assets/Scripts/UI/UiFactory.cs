using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 코드만으로 UI를 만드는 헬퍼. 씬 세팅 없이 GameBootstrap 하나로 화면이 뜨게 합니다.
    /// 한글 표시를 위해 TextMeshPro 대신 legacy UI Text(기본 폰트)를 씁니다.
    /// 기본 폰트는 OS 폰트로 대체되어 한글/한자가 보입니다. 전용 한글 폰트로 바꾸려면
    /// 폰트 파일을 Assets에 넣고 UiFactory.Font를 그 폰트로 교체하세요(README 참고).
    /// </summary>
    public static class UiFactory
    {
        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null)
                        _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _font;
            }
        }

        public static readonly Color Bg = new Color(0.09f, 0.09f, 0.11f, 1f);
        public static readonly Color Panel = new Color(0.16f, 0.16f, 0.19f, 1f);
        public static readonly Color PanelLight = new Color(0.23f, 0.23f, 0.27f, 1f);
        public static readonly Color Accent = new Color(0.85f, 0.65f, 0.25f, 1f);
        public static readonly Color TextMain = new Color(0.93f, 0.93f, 0.93f, 1f);
        public static readonly Color TextSub = new Color(0.65f, 0.65f, 0.68f, 1f);

        public static Canvas CreateCanvas()
        {
            GameObject go = new GameObject("Canvas");
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            return canvas;
        }

        private static Sprite _circleSprite;

        /// <summary>절차적 원 스프라이트 (타이틀 장식, 범례 점 등).</summary>
        public static Sprite CircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size);
            Vector2 center = new Vector2(size / 2f, size / 2f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                tex.SetPixel(x, y, d <= 1f ? Color.white : Color.clear);
            }
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f));
            return _circleSprite;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            // 테마 색으로 만든 패널은 수묵+금테 스프라이트를 입힙니다.
            if (color == Panel) UiTheme.ApplyPanel(img, false);
            else if (color == PanelLight) UiTheme.ApplyPanel(img, true);
            else if (color == Bg) UiTheme.ApplyBackground(img);
            return go.GetComponent<RectTransform>();
        }

        /// <summary>부모 전체를 채우는 패널.</summary>
        public static RectTransform CreateFullPanel(Transform parent, string name, Color color)
        {
            RectTransform rt = CreatePanel(parent, name, color);
            Stretch(rt);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static Text CreateText(Transform parent, string name, string content,
            int fontSize, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.text = content ?? "";
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (fontSize >= 20)
            {
                Shadow shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
                shadow.effectDistance = new Vector2(1.5f, -2f);
            }
            return text;
        }

        public static Button CreateButton(Transform parent, string name, string label,
            int fontSize, Color bgColor, UnityAction onClick)
        {
            RectTransform rt = CreatePanel(parent, name, bgColor);
            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>();
            // 음원 파일이 없으면 무음 (SoundManager 참고)
            button.onClick.AddListener(() =>
            {
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlaySfx("click");
            });
            if (onClick != null) button.onClick.AddListener(onClick);

            Text text = CreateText(rt, "Label", label, fontSize, TextMain, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.raycastTarget = false;
            UiTheme.StyleButton(button, bgColor);
            return button;
        }

        public static InputField CreateInputField(Transform parent, string name, string placeholder)
        {
            RectTransform rt = CreatePanel(parent, name, PanelLight);
            InputField field = rt.gameObject.AddComponent<InputField>();

            Text ph = CreateText(rt, "Placeholder", placeholder, 18, TextSub);
            Stretch(ph.rectTransform);
            ph.rectTransform.offsetMin = new Vector2(10f, 0f);
            ph.fontStyle = FontStyle.Italic;

            Text inputText = CreateText(rt, "Text", "", 18, TextMain);
            Stretch(inputText.rectTransform);
            inputText.rectTransform.offsetMin = new Vector2(10f, 0f);
            inputText.supportRichText = false;

            field.textComponent = inputText;
            field.placeholder = ph;
            return field;
        }

        /// <summary>가로 슬라이더 (설정 화면 볼륨 등). 값 0~1.</summary>
        public static Slider CreateSlider(Transform parent, string name, float value,
            UnityAction<float> onChanged)
        {
            RectTransform rt = CreatePanel(parent, name, PanelLight);
            Slider slider = rt.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = Mathf.Clamp01(value);

            RectTransform fillArea = CreatePanel(rt, "Fill Area", PanelLight);
            Stretch(fillArea);
            fillArea.offsetMin = new Vector2(6f, 6f);
            fillArea.offsetMax = new Vector2(-6f, -6f);
            RectTransform fill = CreatePanel(fillArea, "Fill", Accent);
            Stretch(fill);
            slider.fillRect = fill;

            RectTransform handleArea = CreatePanel(rt, "Handle Slide Area",
                new Color(0f, 0f, 0f, 0f));
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            RectTransform handle = CreatePanel(handleArea, "Handle", TextMain);
            handle.anchorMin = handle.anchorMax = new Vector2(0f, 0.5f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.sizeDelta = new Vector2(18f, 26f);
            handle.GetComponent<Image>().sprite = CircleSprite();
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();

            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        /// <summary>체크박스 토글 (음소거/전체화면 등). 라벨 포함.</summary>
        public static Toggle CreateToggle(Transform parent, string name, string label,
            bool isOn, UnityAction<bool> onChanged)
        {
            RectTransform rt = CreatePanel(parent, name, new Color(0f, 0f, 0f, 0f));
            rt.GetComponent<Image>().raycastTarget = false;
            Toggle toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.isOn = isOn;

            RectTransform box = CreatePanel(rt, "Box", PanelLight);
            box.anchorMin = box.anchorMax = new Vector2(0f, 0.5f);
            box.pivot = new Vector2(0f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(28f, 28f);
            toggle.targetGraphic = box.GetComponent<Image>();

            Text check = CreateText(box, "Check", "✓", 22, Accent,
                TextAnchor.MiddleCenter);
            Stretch(check.rectTransform);
            check.raycastTarget = false;
            toggle.graphic = check;

            Text text = CreateText(rt, "Label", label, 19, TextMain);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax =
                new Vector2(0f, 0.5f);
            text.rectTransform.pivot = new Vector2(0f, 0.5f);
            text.rectTransform.anchoredPosition = new Vector2(38f, 0f);
            text.rectTransform.sizeDelta = new Vector2(420f, 32f);
            text.raycastTarget = false;

            if (onChanged != null) toggle.onValueChanged.AddListener(onChanged);
            return toggle;
        }

        /// <summary>세로 스크롤 리스트. content RectTransform을 돌려줍니다.</summary>
        public static RectTransform CreateScrollList(Transform parent, string name)
        {
            RectTransform root = CreatePanel(parent, name, Panel);
            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            RectTransform viewport = CreateFullPanel(root, "Viewport", Panel);
            viewport.gameObject.AddComponent<RectMask2D>();

            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewport, false);
            RectTransform content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            VerticalLayoutGroup layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 5f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>능력치 바 한 줄 (이름 + 바 + 숫자).</summary>
        public static void CreateStatBar(Transform parent, string label, int value, float y)
        {
            Text name = CreateText(parent, "StatName_" + label, label, 17, TextSub);
            SetRect(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, y), new Vector2(66f, 24f));

            RectTransform barBg = CreatePanel(parent, "StatBarBg_" + label,
                new Color(0.08f, 0.09f, 0.12f, 1f));
            SetRect(barBg, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(86f, y - 3f), new Vector2(-56f, 18f), true);
            UiTheme.AddFrame(barBg, new Color(0.85f, 0.65f, 0.25f, 0.55f));

            // 값 구간별 색: 90+ 금색, 70+ 주황, 50+ 청록, 그 아래 회청
            Color barColor = value >= 90 ? new Color(1f, 0.78f, 0.22f)
                : value >= 70 ? new Color(0.95f, 0.55f, 0.25f)
                : value >= 50 ? new Color(0.30f, 0.72f, 0.62f)
                : new Color(0.45f, 0.55f, 0.70f);
            RectTransform bar = CreatePanel(barBg, "StatBar_" + label, barColor);
            Image barImg = bar.GetComponent<Image>();
            barImg.sprite = UiTheme.StatFillSprite();
            barImg.type = Image.Type.Sliced;
            barImg.raycastTarget = false;
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(Mathf.Clamp01(value / 100f), 1f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;

            Text num = CreateText(parent, "StatNum_" + label, value.ToString(), 17, TextMain,
                TextAnchor.MiddleRight);
            SetRect(num.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-52f, y), new Vector2(40f, 24f));
        }

        /// <summary>앵커 기준 위치/크기 지정. stretchX면 size.x를 오른쪽 오프셋으로 씁니다.</summary>
        public static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, bool stretchX = false)
        {
            if (rt == null) return;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x, 1f);
            rt.anchoredPosition = anchoredPos;
            if (stretchX)
            {
                rt.offsetMin = new Vector2(anchoredPos.x, anchoredPos.y - size.y);
                rt.offsetMax = new Vector2(size.x, anchoredPos.y);
            }
            else
            {
                rt.sizeDelta = size;
            }
        }
    }
}
