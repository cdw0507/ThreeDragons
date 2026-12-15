using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 코드만으로 UI를 만드는 헬퍼. 씬 세팅 없이 GameBootstrap 하나로 화면이 뜨게 합니다.
    /// 한글 표시를 위해 TextMeshPro 대신 legacy UI Text를 씁니다.
    /// 폰트는 OS에 설치된 한글 폰트(맑은 고딕 등)를 동적 폰트로 불러 씁니다.
    /// 내장 LegacyRuntime 폰트는 한글 글리프가 없어 OS 대체 폰트로 떨어지는데,
    /// 그 대체가 뭉개져 보이는 원인이었습니다. 출시 빌드에서는 기기마다 폰트가
    /// 달라질 수 있으니 전용 한글 폰트 파일 동봉을 권장합니다(docs/BUILD.md 참고).
    /// </summary>
    public static class UiFactory
    {
        private static Font _font;

        // 선호 순서: Windows 맑은 고딕 → Noto 계열(Android/리눅스) → macOS/iOS.
        // 한자(장수·도시명)도 함께 나오는 폰트만 골랐습니다.
        private static readonly string[] KoreanFontNames =
        {
            "Malgun Gothic", "맑은 고딕",
            "Noto Sans CJK KR", "Noto Sans KR", "Noto Sans CJK",
            "Apple SD Gothic Neo",
            "Microsoft YaHei", "SimHei",
        };

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    // 설치된 폰트만 골라 동적 폰트 생성. 기준 크기 32로 잡아
                    // 글리프 아틀라스가 넉넉한 해상도로 만들어지게 합니다.
                    string[] installed = Font.GetOSInstalledFontNames();
                    var available = new System.Collections.Generic.List<string>();
                    if (installed != null)
                    {
                        foreach (string wanted in KoreanFontNames)
                        {
                            foreach (string name in installed)
                            {
                                if (string.Equals(name, wanted,
                                        System.StringComparison.OrdinalIgnoreCase))
                                {
                                    available.Add(wanted);
                                    break;
                                }
                            }
                        }
                    }
                    if (available.Count > 0)
                        _font = Font.CreateDynamicFontFromOSFont(
                            available.ToArray(), 32);
                    if (_font == null)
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
            // 레이아웃은 1280x720 기준으로 짜여 있어 기준 해상도는 유지합니다.
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            // 1920x1080 화면에서는 캔버스가 1.5배로 확대되는데, 기본값 1이면
            // 글자 비트맵이 원래 크기(예: 17px)로 그려진 뒤 확대되어 뭉개집니다.
            // 동적 비트맵 해상도를 3배로 올려 확대해도 글자가 선명하게 합니다.
            scaler.dynamicPixelsPerUnit = 3f;
            go.AddComponent<GraphicRaycaster>();

            if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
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
            // 작은 글자는 1px 키워 가독성 확보 (행 높이는 대부분 여유가 있음).
            text.fontSize = fontSize <= 16 ? fontSize + 1 : fontSize;
            text.color = color;
            text.alignment = anchor;
            text.text = content ?? "";
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            // 그림자는 큰 제목에만 옅게. 작은 글자에 진한 그림자는 뭉개져 보입니다.
            if (fontSize >= 28)
            {
                Shadow shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
                shadow.effectDistance = new Vector2(1f, -1.5f);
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
                // 눌림 펀치: 상업용 게임식 버튼 피드백
                UiTransitions.Punch(rt);
            });
            if (onClick != null) button.onClick.AddListener(onClick);

            Text text = CreateText(rt, "Label", label, fontSize, TextMain, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            // 버튼 테두리 안쪽 여백 + 자동 축소: 긴 라벨이 줄바꿈되어
            // 버튼 밖으로 흘러넘치지 않게 합니다. 두 줄 라벨은 높이가
            // 충분하면 그대로, 좁으면 글자만 줄어듭니다.
            text.rectTransform.offsetMin = new Vector2(6f, 2f);
            text.rectTransform.offsetMax = new Vector2(-6f, -2f);
            text.lineSpacing = 0.95f;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(11, text.fontSize - 5);
            text.resizeTextMaxSize = text.fontSize;
            text.raycastTarget = false;
            UiTheme.StyleButton(button, bgColor);
            // 프리미엄 피드백: 호버 글로우/샤인/리플/툴팁 (UiPolish)
            UiPolish.Attach(button);
            return button;
        }


        /// <summary>
        /// 그림이 메인인 메뉴 버튼: 왼쪽에 큰 아이콘 메달리온,
        /// 오른쪽에 작은 라벨. 글자만 있는 메뉴가 어설퍼 보인다는
        /// 피드백으로 상단 메뉴/도시 명령/타이틀 메뉴에 씁니다.
        /// iconSize 0이면 버튼 높이에 맞춰 자동(호출부에서 크기 지정 후
        /// FitIconButton으로 다시 맞출 수도 있습니다).
        /// </summary>
        public static Button CreateIconButton(Transform parent, string name,
            MenuIcon icon, string label, int fontSize, Color bgColor,
            UnityAction onClick, float iconSize = 36f)
        {
            Button button = CreateButton(parent, name, label, fontSize,
                bgColor, onClick);
            RectTransform rt = button.GetComponent<RectTransform>();

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(rt, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(4f, 0f);
            iconRt.sizeDelta = new Vector2(iconSize, iconSize);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = MenuIcons.Get(icon);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            // 비활성일 때 아이콘도 함께 어두워지게
            IconDimmer dimmer = iconGo.AddComponent<IconDimmer>();
            dimmer.Button = button;
            dimmer.Image = iconImg;

            Text text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                // 라벨은 아이콘 오른쪽 영역에서 가운데 정렬
                text.rectTransform.offsetMin =
                    new Vector2(iconSize + 6f, 2f);
                text.rectTransform.offsetMax = new Vector2(-4f, -2f);
            }
            return button;
        }

        // ---------- 모달 뒤로가기 (공통) ----------

        private static readonly List<ModalBackHandler> _modalBacks =
            new List<ModalBackHandler>();

        /// <summary>뒤로 버튼이 달린 모달이 열려 있는지 (ESC 중복 처리 방지).</summary>
        public static bool HasModalBack
        {
            get { return _modalBacks.Count > 0; }
        }

        internal static void RegisterModalBack(ModalBackHandler handler)
        {
            if (!_modalBacks.Contains(handler)) _modalBacks.Add(handler);
        }

        internal static void UnregisterModalBack(ModalBackHandler handler)
        {
            _modalBacks.Remove(handler);
        }

        internal static bool IsTopModalBack(ModalBackHandler handler)
        {
            return _modalBacks.Count > 0 &&
                _modalBacks[_modalBacks.Count - 1] == handler;
        }

        /// <summary>
        /// 모든 미니게임/모달 왼쪽 위에 같은 자리에 붙는 "← 뒤로" 버튼.
        /// ESC(안드로이드 뒤로가기)도 같은 동작으로 연결됩니다.
        /// onBack은 패스 자동 처리가 아니라 이전 화면으로 돌아가는 동작이어야
        /// 합니다(시작 전이면 취소, 진행 중이면 정산 후 종료 등 화면별 판단).
        /// </summary>
        public static Button CreateBackButton(Transform parent, Action onBack)
        {
            Button back = CreateIconButton(parent, "BackButton",
                MenuIcon.Back, L.Get("back"),
                18, PanelLight, () => { if (onBack != null) onBack(); }, 34f);
            RectTransform rt = back.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(14f, -12f);
            rt.sizeDelta = new Vector2(124f, 42f);
            ModalBackHandler handler =
                back.gameObject.AddComponent<ModalBackHandler>();
            handler.OnBack = onBack;
            return back;
        }

        /// <summary>
        /// 헤더(106px) 아래 콘텐츠 영역(614px)에 720 기준 레이아웃이
        /// 들어가도록 모달 전체를 살짝 축소합니다. 제목이 상단 메뉴와
        /// 겹치고 아래 버튼이 잘리던 문제 방지.
        /// </summary>
        // 모달 스택: 새 모달이 열리면 아래 모달을 숨겨(알파 0+입력 차단)
        // 두 화면이 겹쳐 보이지 않게 하고, 닫히면 아래 화면을 복원합니다.
        // 주점(CityLife) 위에 도박, 도박 위에 혼인 이벤트가 뜨는 경우 등.
        private static readonly List<ModalStackEntry> _modalStack =
            new List<ModalStackEntry>();

        public static bool HasOpenModal
        {
            get { return _modalStack.Count > 0; }
        }

        internal static void RegisterModal(RectTransform root)
        {
            if (root == null) return;
            if (root.GetComponent<ModalStackEntry>() != null) return;
            ModalStackEntry entry =
                root.gameObject.AddComponent<ModalStackEntry>();
            // 파괴된 잔재 정리
            _modalStack.RemoveAll(e => e == null);
            if (_modalStack.Count > 0)
            {
                ModalStackEntry prev =
                    _modalStack[_modalStack.Count - 1];
                entry.HidePrevious(prev);
            }
            _modalStack.Add(entry);
        }

        internal static void UnregisterModal(ModalStackEntry entry)
        {
            _modalStack.Remove(entry);
            _modalStack.RemoveAll(e => e == null);
            entry.RestorePrevious();
        }

        public static void FitModal(RectTransform root, float scale = 0.9f)
        {
            if (root == null) return;
            RegisterModal(root);
            root.localScale = Vector3.one * scale;
            // 모든 미니게임/모달이 팝인으로 열립니다(기준 크기는 위 축소값).
            UiTransitions.PopIn(root);
        }

        /// <summary>명령 고유 인트로 애니메이션과 함께 모달을 엽니다.</summary>
        public static void FitModal(RectTransform root, float scale,
            CommandKind kind)
        {
            FitModal(root, scale);
            CommandIntro.Play(root, kind);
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
            // 휠 한 칸에 행 하나 이상 움직이게 (30이면 56px 행 기준
            // 반 행도 못 움직여 스크롤이 덜 되는 느낌이었습니다).
            scroll.scrollSensitivity = 120f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.08f;

            RectTransform viewport = CreateFullPanel(root, "Viewport", Panel);
            // 오른쪽 스크롤바 자리만큼 뷰포트를 줄입니다.
            viewport.offsetMax = new Vector2(-16f, 0f);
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
            // 행 높이를 LayoutElement preferredHeight로 강제해
            // 콘텐츠 높이가 실제 행 합과 어긋나지 않게 합니다.
            // (false면 기본 RectTransform 높이 100인 행이 섞여
            //  아래쪽 행에 닿지 않거나 겹쳐 보일 수 있습니다.)
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 보이는 세로 스크롤바 (드래그로도 이동 가능)
            RectTransform barRoot = CreatePanel(root, "Scrollbar",
                new Color(0.10f, 0.10f, 0.13f, 0.9f));
            barRoot.anchorMin = new Vector2(1f, 0f);
            barRoot.anchorMax = new Vector2(1f, 1f);
            barRoot.pivot = new Vector2(1f, 0.5f);
            barRoot.offsetMin = new Vector2(-14f, 4f);
            barRoot.offsetMax = new Vector2(-2f, -4f);
            Scrollbar scrollbar = barRoot.gameObject
                .AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            RectTransform sliding = CreatePanel(barRoot, "SlidingArea",
                new Color(0f, 0f, 0f, 0f));
            sliding.GetComponent<Image>().raycastTarget = false;
            Stretch(sliding);
            sliding.offsetMin = new Vector2(2f, 2f);
            sliding.offsetMax = new Vector2(-2f, -2f);
            RectTransform handle = CreatePanel(sliding, "Handle", Accent);
            Stretch(handle);
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.Permanent;
            return content;
        }

        /// <summary>능력치 바 한 줄. 성장 보너스가 있으면 숫자 뒤에
        /// +N으로 따로 표시합니다 (예: 82+2).</summary>
        public static void CreateStatBar(Transform parent, string label,
            int value, float y, int growth)
        {
            CreateStatBar(parent, label, value, y);
            if (growth <= 0) return;
            Text num = null;
            foreach (Transform child in parent)
                if (child.name == "StatNum_" + label)
                    num = child.GetComponent<Text>();
            if (num == null) return;
            num.text = value + "+" + growth;
            num.color = new Color(0.45f, 0.95f, 0.55f);
            RectTransform rt = num.rectTransform;
            rt.anchoredPosition = new Vector2(-64f, rt.anchoredPosition.y);
            rt.sizeDelta = new Vector2(56f, rt.sizeDelta.y);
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

    /// <summary>버튼 비활성 시 아이콘도 어둡게 (Button 색은 바탕만 바꿉니다).</summary>
    public class IconDimmer : MonoBehaviour
    {
        public Button Button;
        public Image Image;
        private bool _last = true;

        private void Update()
        {
            if (Button == null || Image == null) return;
            bool on = Button.interactable;
            if (on == _last) return;
            _last = on;
            Image.color = on ? Color.white
                : new Color(0.55f, 0.55f, 0.55f, 0.75f);
        }
    }

    /// <summary>모달 뒤로 버튼의 ESC 처리. 가장 위에 열린 모달만 반응합니다.</summary>
    /// <summary>
    /// 모달 스택 항목. 아래 모달을 숨기고, 자신이 파괴되면 복원합니다.
    /// </summary>
    public class ModalStackEntry : MonoBehaviour
    {
        private ModalStackEntry _previous;
        private CanvasGroup _prevGroup;
        private float _prevAlpha = 1f;
        private bool _prevInteractable = true;
        private bool _prevBlocks = true;
        private bool _restored;

        internal void HidePrevious(ModalStackEntry prev)
        {
            _previous = prev;
            if (prev == null) return;
            _prevGroup = prev.GetComponent<CanvasGroup>();
            if (_prevGroup == null)
                _prevGroup = prev.gameObject.AddComponent<CanvasGroup>();
            _prevAlpha = _prevGroup.alpha;
            _prevInteractable = _prevGroup.interactable;
            _prevBlocks = _prevGroup.blocksRaycasts;
            _prevGroup.alpha = 0f;
            _prevGroup.interactable = false;
            _prevGroup.blocksRaycasts = false;
        }

        internal void RestorePrevious()
        {
            if (_restored) return;
            _restored = true;
            if (_prevGroup == null) return;
            _prevGroup.alpha = _prevAlpha > 0.01f ? _prevAlpha : 1f;
            _prevGroup.interactable = _prevInteractable;
            _prevGroup.blocksRaycasts = _prevBlocks;
        }

        private void OnDestroy()
        {
            UiFactory.UnregisterModal(this);
        }
    }

    public class ModalBackHandler : MonoBehaviour
    {
        public Action OnBack;

        private void OnEnable()
        {
            UiFactory.RegisterModalBack(this);
        }

        private void OnDisable()
        {
            UiFactory.UnregisterModalBack(this);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (!UiFactory.IsTopModalBack(this)) return;
            if (OnBack != null) OnBack();
        }
    }
}
